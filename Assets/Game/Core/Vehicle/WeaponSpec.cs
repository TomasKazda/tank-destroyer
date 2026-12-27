using UnityEngine;

namespace TankDestroyer.Core
{
    [CreateAssetMenu(menuName = "Tank Destroyer/Weapon Spec")]
    public sealed class WeaponSpec : ScriptableObject
    {
        public float MuzzleSpeed = 900, ReloadSeconds = 6, SpreadDeg = .05f;
        [Tooltip("Flies where the launcher looks, does not drop")] public bool Guided;
        [Tooltip("AmmoType, at the muzzle")] public float[] PenetrationMm = { 200, 240, 60, 12, 320 };
        [Tooltip("AmmoType, carried at the start")] public int[] Stock = { 30, 8, 8, 1500, 0 };
        public float MgRoundsPerSecond = 10, MgRange = 800, MgSpreadDeg = .25f;
    }
}
