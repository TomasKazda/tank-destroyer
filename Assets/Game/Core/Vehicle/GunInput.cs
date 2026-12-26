using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>The only way anyone uses the guns: player, crew and enemies fill in the same values.</summary>
    public struct GunInput
    {
        /// <summary>World point to aim at; null keeps the gun where it is.</summary>
        public Vector3? AimPoint;
        public bool FireCannon, FireMachineGun;
    }
}
