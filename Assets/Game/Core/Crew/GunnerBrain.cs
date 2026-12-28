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
        /// <summary>Marked last of all.</summary>
        public bool FirstChoice;
        /// <summary>Something has stood in the line of fire for a while.</summary>
        public bool Blocked;
    }

    /// <summary>Which target the crew gunner engages: the one the player marked last, other marked ones, then who shot, then who aims, nearest first.</summary>
    public static class GunnerBrain
    {
        const int OutOfReach = 4, Harmless = 5, HarmlessOutOfReach = 6;

        /// <param name="lacksAmmo">True when somebody should be shot at, but there is nothing to do it with.</param>
        public static int? Choose(IReadOnlyList<TargetView> targets, FireMode mode, out bool lacksAmmo)
        {
            lacksAmmo = false;
            if (mode == FireMode.HoldFire) return null;

            int? best = null;
            var worst = mode == FireMode.FreeFire ? HarmlessOutOfReach : Harmless - 1;
            var bestGroup = worst;
            var bestDistance = float.PositiveInfinity;
            foreach (var target in targets)
            {
                var group = Group(target);
                if (!target.Spotted || group > worst) continue;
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

        /// <summary>One behind an obstacle has to wait for those that can be hit.</summary>
        static int Group(in TargetView t) => Importance(t) is var group && !t.Blocked ? group : group < OutOfReach ? OutOfReach : HarmlessOutOfReach;

        static int Importance(in TargetView t) => t.FirstChoice ? 0 : t.Marked ? 1 : t.FiredAtUs ? 2 : t.AimingAtUs ? 3 : Harmless;
    }
}
