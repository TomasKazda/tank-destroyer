using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Turns driver input into a push on each track, in newtons. Positive pushes the tank forward.</summary>
    public static class TrackForces
    {
        const float SpeedBandKmh = 4f;        // throttle eases off over this band below the target speed
        const float SteerGainN = 9000f;       // per track and per missing deg/s
        const float SteerMaxShare = .5f;      // of the full drive force, per track
        const float TurnRateAtTopSpeed = .55f;
        const float CoastShare = .2f;         // of the brake force, when the driver lets go

        public static (float left, float right) Compute(DriveInput input, float forwardSpeedKmh, float yawRateDeg,
            VehicleSpec spec, float powerFactor, float speedLimitFactor)
        {
            var push = LongitudinalPerTrack(input, forwardSpeedKmh, spec, powerFactor, speedLimitFactor);
            var speedShare = Mathf.Clamp01(Mathf.Abs(forwardSpeedKmh) / spec.MaxSpeedKmh);
            var wantedYaw = powerFactor > 0
                ? Mathf.Clamp(input.Steer, -1, 1) * spec.PivotDegPerSec * Mathf.Lerp(1, TurnRateAtTopSpeed, speedShare)
                : 0;
            var turn = SteerPerTrack(wantedYaw, yawRateDeg, spec);
            return (push + turn, push - turn);
        }

        /// <summary>Difference needed to reach the wanted turn rate; zero wanted rate makes the tracks resist turning.</summary>
        public static float SteerPerTrack(float wantedYawDeg, float yawRateDeg, VehicleSpec spec)
        {
            var max = spec.DriveForceN * SteerMaxShare;
            return Mathf.Clamp((wantedYawDeg - yawRateDeg) * SteerGainN, -max, max);
        }

        static float LongitudinalPerTrack(DriveInput input, float kmh, VehicleSpec spec, float power, float speedLimit)
        {
            if (input.Brake) return -spec.BrakeForceN / 2 * Mathf.Clamp(kmh / 2, -1, 1);

            var throttle = power > 0 ? Mathf.Clamp(input.Throttle, -1, 1) : 0;
            if (Mathf.Abs(throttle) < .01f) return -spec.BrakeForceN * CoastShare / 2 * Mathf.Clamp(kmh / 2, -1, 1);

            var target = throttle * speedLimit * (throttle > 0 ? spec.MaxSpeedKmh : spec.ReverseSpeedKmh);
            return spec.DriveForceN / 2 * power * Mathf.Clamp((target - kmh) / SpeedBandKmh, -1, 1);
        }
    }
}
