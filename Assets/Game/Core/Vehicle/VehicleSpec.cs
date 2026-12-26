using UnityEngine;

namespace TankDestroyer.Core
{
    [CreateAssetMenu(menuName = "Tank Destroyer/Vehicle Spec")]
    public sealed class VehicleSpec : ScriptableObject
    {
        public float MassKg = 45000, MaxSpeedKmh = 55, ReverseSpeedKmh = 20;
        public float DriveForceN = 270000, BrakeForceN = 320000, PivotDegPerSec = 32, ElectricPivotDegPerSec = 6;
        public float TurretDegPerSec = 36, TurretDegPerSecEngineOff = 9, GunMinDeg = -8, GunMaxDeg = 20;
        public EngineTuning Engine = new();
    }
}
