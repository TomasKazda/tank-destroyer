using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>How easy a vehicle is to notice right now.</summary>
    public struct Visibility
    {
        public bool EngineOn, Camouflage, InFoliage, Hidden;
        public DriveMode Mode;
        public float SpeedKmh, SecondsSinceShot;
    }

    /// <summary>Same rules for the player and for enemies. Part 7 of the design.</summary>
    public static class Detection
    {
        public const float HiddenRange = 150, RevealSeconds = 1.5f, ShotSeconds = 5;
        const float CamouflageSpeedKmh = 30, ShotFactor = 1.5f;

        /// <summary>From how far the observer notices the target, if nothing stands between them.</summary>
        public static float Range(float observerRange, in Visibility target)
        {
            var speed = Mathf.Abs(target.SpeedKmh);
            var justShot = target.SecondsSinceShot < ShotSeconds;
            var factor = speed < 1 ? target.EngineOn ? .7f : .55f
                : !target.EngineOn || target.Mode == DriveMode.Quiet ? .75f
                : target.Mode == DriveMode.Normal ? 1 : 1.25f;
            if (target.InFoliage) factor *= .6f;
            if (target.Camouflage && speed <= CamouflageSpeedKmh) factor *= .75f;
            if (justShot) factor = Mathf.Max(factor, ShotFactor);

            var range = observerRange * factor;
            return target.Hidden && !justShot ? Mathf.Min(range, HiddenRange) : range;
        }
    }
}
