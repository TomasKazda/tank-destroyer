using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Magnification steps of both optical devices.</summary>
    public static class Magnifier
    {
        const float NakedEyeDeg = 40;

        /// <summary>Everything from the start.</summary>
        public static readonly int[] Periscope = { 1, 2, 4, 8, 16 };
        static readonly int[][] GunnerByLevel = { new[] { 1, 2 }, new[] { 1, 2, 4 }, new[] { 1, 2, 4, 8 } };

        /// <summary>Level 0 to 2, higher ones are bought later.</summary>
        public static int[] Gunner(int level) => GunnerByLevel[Math.Clamp(level, 0, GunnerByLevel.Length - 1)];

        public static float FieldOfView(int magnification) =>
            2 * Mathf.Atan(Mathf.Tan(NakedEyeDeg / 2 * Mathf.Deg2Rad) / magnification) * Mathf.Rad2Deg;
    }
}
