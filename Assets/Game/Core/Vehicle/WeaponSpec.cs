using UnityEngine;

namespace TankDestroyer.Core
{
    [CreateAssetMenu(menuName = "Tank Destroyer/Weapon Spec")]
    public sealed class WeaponSpec : ScriptableObject
    {
        public float MuzzleSpeed = 900, ReloadSeconds = 6, SpreadDeg = .05f;
        public float MgRoundsPerSecond = 10, MgRange = 800, MgSpreadDeg = .25f;
    }
}
