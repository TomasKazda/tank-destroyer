using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The only place that hands commands to the hull and the guns of the player's tank.</summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(CrewStation), typeof(TankInput), typeof(AutoDriver))]
    public sealed class TankCrew : MonoBehaviour
    {
        const float UnderFireSeconds = 5;

        CrewStation _station;
        TankInput _input;
        AutoDriver _driver;
        TankChassis _chassis;
        TankTurret _turret;
        float _lastShotAt = float.NegativeInfinity;

        public ChassisSource Source { get; private set; }
        public bool UnderFire => Time.time - _lastShotAt < UnderFireSeconds;
        public Vector3 ThreatPosition { get; private set; }
        public int ThreatId { get; private set; } = -1;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            _driver = GetComponent<AutoDriver>();
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
        }

        public void ReportIncomingShot(int shooterId, Vector3 from)
        {
            _lastShotAt = Time.time;
            ThreatId = shooterId;
            ThreatPosition = from;
        }

        void FixedUpdate()
        {
            var orders = _station.Orders;
            if (_station.Role == CrewRole.Driver)
                orders.ReportManualDrive(Time.fixedDeltaTime, _input.PlayerDrive.Throttle != 0 || _input.PlayerDrive.Steer != 0);

            Source = ChassisArbiter.Resolve(new ChassisContext
            {
                PlayerRole = _station.Role,
                EngineOn = _chassis.Engine.IsOn,
                ElectricDrive = _chassis.ElectricDrive,
                HoldPosition = orders.HoldPosition,
                Order = orders.Kind,
                HasLastDirection = orders.LastDirection.HasValue,
                Stationary = _chassis.Stationary,
                UnderFire = UnderFire
            });
            _chassis.Input = Source == ChassisSource.Player ? _input.PlayerDrive : _driver.Compute(Source);

            _turret.SpreadFactor = _turret.DelayFactor = 1;
            _turret.Input = _station.Role == CrewRole.Gunner ? _input.PlayerGun : default;
        }
    }
}
