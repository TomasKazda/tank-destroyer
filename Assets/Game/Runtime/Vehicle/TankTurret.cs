using System;
using TankDestroyer.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TankDestroyer.Game
{
    /// <summary>Turns the turret, raises the gun and fires. Compensates shell drop, leading a moving target is up to the gunner.</summary>
    [RequireComponent(typeof(TankChassis))]
    public sealed class TankTurret : MonoBehaviour
    {
        const float MgTracerSeconds = .05f, DetourAfterSeconds = 1;

        public WeaponSpec Weapons;
        public GunInput Input;
        [Tooltip("Better shells of a higher vehicle level")] public float PenetrationFactor = 1;
        [Tooltip("1 = player")] public float SpreadFactor = 1, DelayFactor = 1;
        [Tooltip("1 = undamaged, 0 = does not work")] public float TurnFactor = 1, DamageSpread = 1, DamageReload = 1;
        public bool CannonWorks = true, MachineGunWorks = true;
        public int OwnerId;

        TankChassis _chassis;
        TankSockets _sockets;
        Rigidbody _body;
        LineRenderer _mgTracer;
        AmmoRack _ammo;
        GunClearance _clearance;
        float _detour, _detourTo, _stuckFor; // which way round the turret goes when something stops it on the shorter way
        (Vector3 place, float yaw)? _deadEnd; // neither way leads there from here
        float _yawBefore, _elevationBefore; // one step ago
        float _elevation, _lift, _nextMgRound, _mgTracerFor, _wantedYaw;

        public event Action CannonFired;
        public AmmoType LastFired { get; private set; }
        public AmmoRack Ammo => _ammo ??= new AmmoRack(Weapons.Stock);
        public float ReloadRemaining { get; private set; }
        /// <summary>How much of the loading is done, 1 = ready.</summary>
        public float ReloadShare => ReloadRemaining > 0 && _reloadWhole > 0 ? 1 - ReloadRemaining / _reloadWhole : 1;
        float _reloadWhole;
        /// <summary>Angle between the barrel and where it should point; 180 when nothing is aimed at.</summary>
        public float AimErrorDeg { get; private set; } = 180;
        /// <summary>Something solid keeps the barrel from pointing where it should.</summary>
        public bool BarrelBlocked { get; private set; }
        /// <summary>Turret angle relative to the hull.</summary>
        public float TurretYaw { get; private set; }

        void Awake()
        {
            _chassis = GetComponent<TankChassis>();
            _sockets = GetComponent<TankSockets>();
            _body = GetComponent<Rigidbody>();

            _clearance = new GunClearance(_sockets, _body);
            gameObject.AddComponent<TurretSmoothing>();

            _mgTracer = new GameObject("MachineGunTracer").AddComponent<LineRenderer>();
            _mgTracer.transform.SetParent(transform, false);
            _mgTracer.sharedMaterial = Projectile.TracerMaterial;
            _mgTracer.startWidth = .03f;
            _mgTracer.endWidth = .08f;
            _mgTracer.startColor = new Color(1f, .8f, .4f, .2f);
            _mgTracer.endColor = new Color(1f, .8f, .4f, .9f);
            _mgTracer.enabled = false;
        }

        /// <param name="stock">By AmmoType; null = the full load of the weapon.</param>
        public void Rearm(int[] stock = null)
        {
            var old = _ammo;
            _ammo = new AmmoRack(stock ?? Weapons.Stock);
            if (old != null) _ammo.Keep(old); // new shells, not new orders for the crew
        }

        /// <summary>More of everything; what is loaded and what the crew may use stays.</summary>
        public void Resupply() => Ammo.Fill(Weapons.Stock);

        public void SelectAmmo(AmmoType type) => Reload(() => Ammo.Select(type));
        public void CycleAmmo(int step) => Reload(() => Ammo.SelectNext(step));

        /// <summary>Another shell has to be loaded from the start.</summary>
        void Reload(Action change)
        {
            var before = Ammo.Loaded;
            change();
            if (Ammo.Loaded != before) ReloadRemaining = _reloadWhole = ReloadSeconds;
        }

        float ReloadSeconds => Weapons.ReloadSeconds * DelayFactor * DamageReload;

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            ReloadRemaining = Mathf.Max(0, ReloadRemaining - dt);
            Turn(Input.AimPoint, dt);

            if (Input.FireCannon && CannonWorks && ReloadRemaining <= 0 && Ammo.Loaded is var shell && Ammo.TryUse(shell)) FireCannon(Shot(shell));
            _mgTracerFor -= dt;
            if (_mgTracerFor <= 0) _mgTracer.enabled = false;
            _nextMgRound -= dt; // keeps the fraction of a step, otherwise the rate of fire drops
            if (_nextMgRound > dt * .01f) return;
            if (Input.FireMachineGun && MachineGunWorks && Ammo.TryUse(AmmoType.MachineGun)) FireMachineGun();
            else _nextMgRound = 0;
        }

        void Turn(Vector3? point, float dt)
        {
            float yaw = TurretYaw, elevation = _elevation;
            var rate = _chassis.Powered || _chassis.ElectricDrive ? _chassis.Spec.TurretDegPerSec : _chassis.Spec.TurretDegPerSecEngineOff;
            var wanted = point is { } target ? Aim(target, rate, dt, ref yaw, ref elevation) : null;
            float before = TurretYaw, turret = before;
            (_yawBefore, _elevationBefore) = (TurretYaw, _elevation);
            BarrelBlocked = _clearance.Resolve(ref turret, ref _elevation, yaw, elevation, _chassis.Spec.GunMaxDeg, rate, dt);
            TurretYaw = turret;
            Detour(dt, Mathf.Abs(Mathf.DeltaAngle(before, turret)) > .001f);

            Pose(1);
            if (wanted is { } way) AimErrorDeg = Vector3.Angle(_sockets.Gun.forward, way);
            else if (point == null) AimErrorDeg = 180;
        }

        /// <summary>Puts the turret between its last two positions, 1 = the last one, which is the only one for the rules.</summary>
        internal void Pose(float share)
        {
            _sockets.Turret.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(_yawBefore, TurretYaw, share), 0);
            _sockets.Gun.localRotation = Quaternion.Euler(-Mathf.Lerp(_elevationBefore, _elevation, share), 0, 0);
        }

        /// <summary>Stopped by a tree or a corner, the turret tries it the other way round, but not again and again.</summary>
        void Detour(float dt, bool turns)
        {
            const float there = 3, moved = 1, turned = 10;
            var left = Input.AimPoint == null ? 0 : Mathf.DeltaAngle(TurretYaw, _wantedYaw);
            if (_detour != 0)
            {
                var other = Mathf.Abs(Mathf.DeltaAngle(_detourTo, _wantedYaw)) > turned; // somebody wants something else now
                if (turns && !other && Mathf.Abs(left) > there) return;
                if (!turns) _deadEnd = (transform.position, _wantedYaw);
                _detour = 0;
                return;
            }
            _stuckFor = BarrelBlocked && Mathf.Abs(left) > there ? _stuckFor + dt : 0;
            if (_deadEnd is { } end && (Vector3.Distance(end.place, transform.position) > moved || Mathf.Abs(Mathf.DeltaAngle(end.yaw, _wantedYaw)) > turned)) _deadEnd = null;
            if (_stuckFor < DetourAfterSeconds || _deadEnd != null || !_clearance.Free(_wantedYaw, _elevation)) return;
            _detour = -Mathf.Sign(left);
            _detourTo = _wantedYaw;
            _stuckFor = 0;
        }

        /// <summary>One step of the drives towards the target.</summary>
        /// <returns>Where the barrel should point; null = the target is at the gun itself.</returns>
        Vector3? Aim(Vector3 point, float rate, float dt, ref float yaw, ref float elevation)
        {
            var toTarget = point - _sockets.Gun.position;
            if (toTarget.sqrMagnitude < 1) return null;
            var flat = Vector3.ProjectOnPlane(toTarget, Vector3.up);
            _lift = Weapons.Guided ? 0 : TurretMath.DropCompensationDeg(toTarget.magnitude, Weapons.MuzzleSpeed);
            var wanted = Quaternion.AngleAxis(-_lift, Vector3.Cross(Vector3.up, flat).normalized) * toTarget.normalized;

            var local = transform.InverseTransformDirection(wanted);
            _wantedYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            yaw = _detour != 0 ? TurretYaw + _detour * rate * TurnFactor * dt : TurretMath.StepAngle(TurretYaw, _wantedYaw, rate * TurnFactor, dt);
            var up = TurretMath.ClampElevation(Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg, _chassis.Spec);
            elevation = TurretMath.StepAngle(_elevation, up, rate, dt);
            return wanted;
        }

        void FireCannon(in Shot shot)
        {
            ReloadRemaining = _reloadWhole = ReloadSeconds;
            LastFired = shot.Ammo;
            var direction = Scatter(Weapons.SpreadDeg * DamageSpread);
            var barrel = _sockets.Muzzle.position - _sockets.Gun.position;
            if (Ballistics.Raycast(_sockets.Gun.position, barrel.normalized, barrel.magnitude, _body, out var hit))
            {
                Ballistics.Report(hit, direction, shot, OwnerId); // the barrel already reaches into it
                BattleEvents.Land(hit, direction, shot.Ammo);
            }
            else if (shot.Ammo == AmmoType.Missile) Missile.Launch(_sockets.Muzzle.position, direction * Weapons.MuzzleSpeed, _body, OwnerId, shot);
            else Projectile.Launch(_sockets.Muzzle.position, direction * Weapons.MuzzleSpeed, _body, OwnerId, shot);
            BattleEvents.Fire(this, _sockets.Muzzle.position, direction, shot.Ammo);
            CannonFired?.Invoke();
        }

        void FireMachineGun()
        {
            _nextMgRound += 1 / Weapons.MgRoundsPerSecond;
            // The gun is raised for the drop of a shell, the ray of a bullet has none.
            var direction = Quaternion.AngleAxis(_lift, _sockets.Gun.right) * Scatter(Weapons.MgSpreadDeg);
            var from = _sockets.CoaxMuzzle.position;
            var found = Ballistics.Raycast(from, direction, Weapons.MgRange, _body, out var hit);
            BattleEvents.Fire(this, from, direction, AmmoType.MachineGun);
            if (found)
            {
                Ballistics.Report(hit, direction, Shot(AmmoType.MachineGun, hit.distance), OwnerId);
                BattleEvents.Land(hit, direction, AmmoType.MachineGun);
            }

            _mgTracer.SetPosition(0, from);
            _mgTracer.SetPosition(1, found ? hit.point : from + direction * Weapons.MgRange);
            _mgTracer.enabled = true;
            _mgTracerFor = MgTracerSeconds;
        }

        Shot Shot(AmmoType ammo, float distance = 0) => new() { Ammo = ammo, PenetrationMm = Weapons.PenetrationMm[(int)ammo] * PenetrationFactor, Distance = distance };

        Vector3 Scatter(float degrees)
        {
            var offset = Random.insideUnitCircle * (degrees * SpreadFactor);
            return _sockets.Gun.rotation * Quaternion.Euler(offset.y, offset.x, 0) * Vector3.forward;
        }
    }
}
