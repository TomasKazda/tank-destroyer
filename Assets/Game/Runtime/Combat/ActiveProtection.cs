using System;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Shoots down incoming missiles as long as it has charges. Shells are too fast for it.</summary>
    [RequireComponent(typeof(VehicleHealth), typeof(TankTurret))]
    public sealed class ActiveProtection : MonoBehaviour
    {
        const float WithinDeg = 25;

        VehicleHealth _health;
        TankTurret _turret;

        public int Charges { get; private set; }
        public event Action Intercepted;

        void Awake()
        {
            _health = GetComponent<VehicleHealth>();
            _turret = GetComponent<TankTurret>();
            _health.Equipped += Refill;
            Refill();
        }

        void Refill() => Charges = _health.Build.Aps ? _health.Rules.ApsCharges : 0;

        void FixedUpdate()
        {
            if (Charges == 0 || !_health.Parts.Works(VehiclePart.Aps)) return;
            var middle = transform.position + Vector3.up * 1.3f;
            for (var i = Missile.InFlight.Count - 1; i >= 0 && Charges > 0; i--)
            {
                var missile = Missile.InFlight[i];
                var way = middle - missile.transform.position;
                if (missile.ShooterId == _turret.OwnerId || way.magnitude > _health.Rules.ApsRange || Vector3.Angle(missile.transform.forward, way) > WithinDeg) continue;
                missile.ShootDown();
                Charges--;
                Intercepted?.Invoke();
            }
        }
    }
}
