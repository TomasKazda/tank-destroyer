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
        public WeaponSpec Weapons;
        public GunInput Input;
        [Tooltip("1 = player")] public float SpreadFactor = 1, DelayFactor = 1;
        public int OwnerId;

        TankChassis _chassis;
        TankSockets _sockets;
        Rigidbody _body;
        float _elevation, _nextMgRound;

        public event Action CannonFired;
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
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            ReloadRemaining = Mathf.Max(0, ReloadRemaining - dt);
            if (Input.AimPoint is { } point) TurnTo(point, dt);
            else AimErrorDeg = 180;

            if (Input.FireCannon && ReloadRemaining <= 0) FireCannon();
            _nextMgRound -= dt; // keeps the fraction of a step, otherwise the rate of fire drops
            if (_nextMgRound > dt * .01f) return;
            if (Input.FireMachineGun) FireMachineGun();
            else _nextMgRound = 0;
        }

        void TurnTo(Vector3 point, float dt)
        {
            var toTarget = point - _sockets.Gun.position;
            if (toTarget.sqrMagnitude < 1) return;
            var flat = Vector3.ProjectOnPlane(toTarget, Vector3.up);
            var lift = TurretMath.DropCompensationDeg(toTarget.magnitude, Weapons.MuzzleSpeed);
            var wanted = Quaternion.AngleAxis(-lift, Vector3.Cross(Vector3.up, flat).normalized) * toTarget.normalized;

            var local = transform.InverseTransformDirection(wanted);
            var rate = _chassis.Engine.IsOn || _chassis.ElectricDrive ? _chassis.Spec.TurretDegPerSec : _chassis.Spec.TurretDegPerSecEngineOff;
            TurretYaw = TurretMath.StepAngle(TurretYaw, Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, rate, dt);
            var elevation = TurretMath.ClampElevation(Mathf.Asin(Mathf.Clamp(local.y, -1, 1)) * Mathf.Rad2Deg, _chassis.Spec);
            _elevation = TurretMath.StepAngle(_elevation, elevation, rate, dt);

            _sockets.Turret.localRotation = Quaternion.Euler(0, TurretYaw, 0);
            _sockets.Gun.localRotation = Quaternion.Euler(-_elevation, 0, 0);
            AimErrorDeg = Vector3.Angle(_sockets.Gun.forward, wanted);
        }

        void FireCannon()
        {
            ReloadRemaining = Weapons.ReloadSeconds * DelayFactor;
            var direction = Scatter(Weapons.SpreadDeg);
            Projectile.Launch(_sockets.Muzzle.position, direction * Weapons.MuzzleSpeed, _body, OwnerId);
            CannonFired?.Invoke();
        }

        void FireMachineGun()
        {
            _nextMgRound += 1 / Weapons.MgRoundsPerSecond;
            var direction = Scatter(Weapons.MgSpreadDeg);
            if (Ballistics.Raycast(_sockets.CoaxMuzzle.position, direction, Weapons.MgRange, _body, out var hit))
                Ballistics.Report(hit, direction, true, OwnerId);
        }

        Vector3 Scatter(float degrees)
        {
            var offset = Random.insideUnitCircle * (degrees * SpreadFactor);
            return _sockets.Gun.rotation * Quaternion.Euler(offset.y, offset.x, 0) * Vector3.forward;
        }
    }
}
