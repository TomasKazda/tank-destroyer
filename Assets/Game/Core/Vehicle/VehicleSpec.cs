using UnityEngine;

namespace TankDestroyer.Core
{
    [CreateAssetMenu(menuName = "Tank Destroyer/Vehicle Spec")]
    public sealed class VehicleSpec : ScriptableObject
    {
        public float MassKg = 45000, MaxSpeedKmh = 55, ReverseSpeedKmh = 20;
        public float DriveForceN = 270000, BrakeForceN = 320000, PivotDegPerSec = 32, ElectricPivotDegPerSec = 6;
        public float TurretDegPerSec = 36, TurretDegPerSecEngineOff = 9, GunMinDeg = -8, GunMaxDeg = 20;
        [Tooltip("Share of the weight the tracks can push with; .7 holds up to 35 degrees")] public float TrackGrip = .7f;
        [Tooltip("Falling with plain gravity looks weightless at this scale")] public float FallGravity = 1.5f;
        public EngineTuning Engine = new();

        /// <summary>Full power on a flat road; MassKg is what the engine was made for. Lighter vehicles gain up to 15 %.</summary>
        public float TopSpeedAt(float massKg) => MaxSpeedKmh * Mathf.Min(1.15f, Mathf.Sqrt(MassKg / massKg));
    }
}
