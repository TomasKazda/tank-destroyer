using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>What the speedometer of one particular tank shows. In km/h.</summary>
    public readonly struct SpeedScale
    {
        const float Step = 10, LeastRoom = 1;

        /// <summary>The fastest the undamaged tank goes in each mode, and where the scale ends.</summary>
        public readonly float Quiet, Normal, Power, End;
        /// <summary>The mark of the chosen mode, what the damage leaves of it, and how much of that whoever drives uses.</summary>
        public readonly float Limit, Damaged, Reach;

        SpeedScale(float quiet, float normal, float power, float limit, float damage, float driver)
        {
            (Quiet, Normal, Power) = (quiet, normal, power);
            End = Mathf.Ceil((power + LeastRoom) / Step) * Step;
            Limit = limit;
            Damaged = limit * damage;
            Reach = Damaged * driver;
        }

        /// <param name="damage">Share of the speed the tracks allow, 0 = the tank cannot move.</param>
        /// <param name="driver">Share the driver uses, 1 = the player.</param>
        public static SpeedScale Of(VehicleSpec spec, float massKg, float engineBoost, DriveMode mode, float damage, float driver)
        {
            var top = spec.TopSpeedAt(massKg / engineBoost);
            return new SpeedScale(top * spec.Engine.SpeedLimit(DriveMode.Quiet), top * spec.Engine.SpeedLimit(DriveMode.Normal), top * spec.Engine.SpeedLimit(DriveMode.Power),
                top * spec.Engine.SpeedLimit(mode), damage, driver);
        }

        /// <summary>Place on the scale from 0 to 1, in reverse the same as ahead.</summary>
        public float Share(float speedKmh) => End > 0 ? Mathf.Clamp01(Mathf.Abs(speedKmh) / End) : 0;
    }
}
