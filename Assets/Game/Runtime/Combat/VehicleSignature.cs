using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Collects what makes this vehicle visible. The player and enemies have the same one.</summary>
    [RequireComponent(typeof(TankChassis), typeof(TankTurret), typeof(VehicleHealth))]
    public sealed class VehicleSignature : MonoBehaviour
    {
        const float MiddleHeight = 1;

        public bool Hidden;

        TankChassis _chassis;
        TankTurret _turret;
        VehicleHealth _health;
        float _shotAt = float.NegativeInfinity;

        void Awake()
        {
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
            _health = GetComponent<VehicleHealth>();
        }

        void OnEnable() => _turret.CannonFired += OnFired;
        void OnDisable() => _turret.CannonFired -= OnFired;
        void OnFired() => _shotAt = Time.time;

        public Visibility Current => new()
        {
            EngineOn = _chassis.Engine.IsOn, Mode = _chassis.Engine.Mode, SpeedKmh = _chassis.SpeedKmh,
            Camouflage = _health.Build.Camouflage, InFoliage = Foliage.Covers(transform.position + Vector3.up * MiddleHeight),
            Hidden = Hidden, SecondsSinceShot = Time.time - _shotAt
        };
    }
}
