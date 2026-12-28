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
        const float MgTracerSeconds = .05f;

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
        float _elevation, _lift, _nextMgRound, _mgTracerFor;

        public event Action CannonFired;
        public AmmoType LastFired { get; private set; }
        public AmmoRack Ammo => _ammo ??= new AmmoRack(Weapons.Stock);
        public float ReloadRemaining { get; private set; }
        /// <summary>Angle between the barrel and where it should point; 180 when nothing is aimed at.</summary>
        public float AimErrorDeg { get; private set; } = 180;
        /// <summary>Turret angle relative to the hull.</summary>
        public float TurretYaw { get; private set; }

        void Awake()
        {
            _chassis = GetComponent<TankChassis>();
            _sockets = GetComponent<TankSockets>();
            _body = GetComponent<Rigidbody>();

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
        public void Rearm(int[] stock = null) => _ammo = new AmmoRack(stock ?? Weapons.Stock);

        public void SelectAmmo(AmmoType type) => Reload(() => Ammo.Select(type));
        public void CycleAmmo(int step) => Reload(() => Ammo.SelectNext(step));

        /// <summary>Another shell has to be loaded from the start.</summary>
        void Reload(Action change)
        {
            var before = Ammo.Loaded;
            change();
            if (Ammo.Loaded != before) ReloadRemaining = ReloadSeconds;
        }

        float ReloadSeconds => Weapons.ReloadSeconds * DelayFactor * DamageReload;

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            ReloadRemaining = Mathf.Max(0, ReloadRemaining - dt);
            if (Input.AimPoint is { } point) TurnTo(point, dt);
            else AimErrorDeg = 180;

            if (Input.FireCannon && CannonWorks && ReloadRemaining <= 0 && Ammo.Loaded is var shell && Ammo.TryUse(shell)) FireCannon(Shot(shell));
            _mgTracerFor -= dt;
            if (_mgTracerFor <= 0) _mgTracer.enabled = false;
            _nextMgRound -= dt; // keeps the fraction of a step, otherwise the rate of fire drops
            if (_nextMgRound > dt * .01f) return;
            if (Input.FireMachineGun && MachineGunWorks && Ammo.TryUse(AmmoType.MachineGun)) FireMachineGun();
            else _nextMgRound = 0;
        }

        void TurnTo(Vector3 point, float dt)
        {
            var toTarget = point - _sockets.Gun.position;
            if (toTarget.sqrMagnitude < 1) return;
            var flat = Vector3.ProjectOnPlane(toTarget, Vector3.up);
            _lift = Weapons.Guided ? 0 : TurretMath.DropCompensationDeg(toTarget.magnitude, Weapons.MuzzleSpeed);
            var wanted = Quaternion.AngleAxis(-_lift, Vector3.Cross(Vector3.up, flat).normalized) * toTarget.normalized;

            var local = transform.InverseTransformDirection(wanted);
            var rate = _chassis.Powered || _chassis.ElectricDrive ? _chassis.Spec.TurretDegPerSec : _chassis.Spec.TurretDegPerSecEngineOff;
            TurretYaw = TurretMath.StepAngle(TurretYaw, Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, rate * TurnFactor, dt);
            var elevation = TurretMath.ClampElevation(Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg, _chassis.Spec);
            _elevation = TurretMath.StepAngle(_elevation, elevation, rate, dt);

            _sockets.Turret.localRotation = Quaternion.Euler(0, TurretYaw, 0);
            _sockets.Gun.localRotation = Quaternion.Euler(-_elevation, 0, 0);
            AimErrorDeg = Vector3.Angle(_sockets.Gun.forward, wanted);
        }

        void FireCannon(in Shot shot)
        {
            ReloadRemaining = ReloadSeconds;
            LastFired = shot.Ammo;
            var direction = Scatter(Weapons.SpreadDeg * DamageSpread);
            var barrel = _sockets.Muzzle.position - _sockets.Gun.position;
            if (Ballistics.Raycast(_sockets.Gun.position, barrel.normalized, barrel.magnitude, _body, out var hit))
                Ballistics.Report(hit, direction, shot, OwnerId); // the barrel already reaches into it
            else if (shot.Ammo == AmmoType.Missile) Missile.Launch(_sockets.Muzzle.position, direction * Weapons.MuzzleSpeed, _body, OwnerId, shot);
            else Projectile.Launch(_sockets.Muzzle.position, direction * Weapons.MuzzleSpeed, _body, OwnerId, shot);
            CannonFired?.Invoke();
        }

        void FireMachineGun()
        {
            _nextMgRound += 1 / Weapons.MgRoundsPerSecond;
            // The gun is raised for the drop of a shell, the ray of a bullet has none.
            var direction = Quaternion.AngleAxis(_lift, _sockets.Gun.right) * Scatter(Weapons.MgSpreadDeg);
            var from = _sockets.CoaxMuzzle.position;
            var found = Ballistics.Raycast(from, direction, Weapons.MgRange, _body, out var hit);
            if (found) Ballistics.Report(hit, direction, Shot(AmmoType.MachineGun, hit.distance), OwnerId);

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
