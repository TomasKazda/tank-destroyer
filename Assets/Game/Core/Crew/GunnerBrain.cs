using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Core
{
    public enum FireMode { HoldFire, Defend, FreeFire }

    public struct TargetView
    {
        public int Id;
        public Vector3 Position;
        public float Distance;
        /// <summary>What the crew may use on it; null = nothing.</summary>
        public AmmoType? Ammo;
        public bool Spotted, Marked, FiredAtUs, AimingAtUs;
    }

    /// <summary>Which target the crew gunner engages: marked by the player, then who shot, then who aims, nearest first.</summary>
    public static class GunnerBrain
    {
        const int Harmless = 3;

        /// <param name="lacksAmmo">True when somebody should be shot at, but there is nothing to do it with.</param>
        public static int? Choose(IReadOnlyList<TargetView> targets, FireMode mode, out bool lacksAmmo)
        {
            lacksAmmo = false;
            if (mode == FireMode.HoldFire) return null;

            int? best = null;
            var bestGroup = mode == FireMode.FreeFire ? Harmless : Harmless - 1;
            var bestDistance = float.PositiveInfinity;
            foreach (var target in targets)
            {
                var group = Group(target);
                if (!target.Spotted || group > (mode == FireMode.FreeFire ? Harmless : Harmless - 1)) continue;
                if (target.Ammo == null)
                {
                    lacksAmmo = true;
                    continue;
                }
                if (group > bestGroup || group == bestGroup && target.Distance >= bestDistance) continue;
                best = target.Id;
                bestGroup = group;
                bestDistance = target.Distance;
            }
            lacksAmmo &= best == null;
            return best;
        }

        static int Group(in TargetView t) => t.Marked ? 0 : t.FiredAtUs ? 1 : t.AimingAtUs ? 2 : Harmless;
    }
}
