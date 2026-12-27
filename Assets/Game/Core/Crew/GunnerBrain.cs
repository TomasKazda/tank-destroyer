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
        public bool Spotted, Marked, FiredAtUs, AimingAtUs;
    }

    /// <summary>Which target the crew gunner engages: marked by the player, then who shot, then who aims, nearest first.</summary>
    public static class GunnerBrain
    {
        const int Harmless = 3;

        public static int? Choose(IReadOnlyList<TargetView> targets, FireMode mode)
        {
            if (mode == FireMode.HoldFire) return null;

            int? best = null;
            var bestGroup = mode == FireMode.FreeFire ? Harmless : Harmless - 1;
            var bestDistance = float.PositiveInfinity;
            foreach (var target in targets)
            {
                var group = Group(target);
                if (!target.Spotted || group > bestGroup || group == bestGroup && target.Distance >= bestDistance) continue;
                best = target.Id;
                bestGroup = group;
                bestDistance = target.Distance;
            }
            return best;
        }

        static int Group(in TargetView t) => t.Marked ? 0 : t.FiredAtUs ? 1 : t.AimingAtUs ? 2 : Harmless;
    }
}
