using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Steers a tracked vehicle to a point: turns on the spot when far off course, slows down in time.</summary>
    public static class RouteFollower
    {
        public const float ArriveRadius = 4f;
        const float PivotAngle = 35f, FullSteerAngle = 20f;
        const float Deceleration = 5f, CornerSpeed = 3.5f; // m/s2, m/s

        public static DriveInput Steer(Vector3 position, Vector3 forward, float speedKmh, Vector3 corner, bool isLast, float maxSpeedKmh)
        {
            var way = Vector3.ProjectOnPlane(corner - position, Vector3.up);
            var distance = way.magnitude;
            if (isLast && distance <= ArriveRadius) return new DriveInput { Brake = true };

            var angle = AngleTo(forward, way);
            if (Mathf.Abs(angle) > PivotAngle)
                return new DriveInput { Steer = Mathf.Sign(angle), Brake = Mathf.Abs(speedKmh) > 10 };

            var endSpeed = isLast ? 0 : CornerSpeed;
            var remaining = isLast ? distance - ArriveRadius / 2 : distance;
            var wantedKmh = Mathf.Min(maxSpeedKmh, Mathf.Sqrt(endSpeed * endSpeed + 2 * Deceleration * remaining) * 3.6f);
            return new DriveInput
            {
                Throttle = wantedKmh / maxSpeedKmh * Mathf.Cos(angle * Mathf.Deg2Rad),
                Steer = Mathf.Clamp(angle / FullSteerAngle, -1, 1),
                Brake = isLast && speedKmh > wantedKmh + 3
            };
        }

        /// <summary>Signed horizontal angle in degrees, positive to the right.</summary>
        public static float AngleTo(Vector3 forward, Vector3 way) =>
            Vector3.SignedAngle(Vector3.ProjectOnPlane(forward, Vector3.up), Vector3.ProjectOnPlane(way, Vector3.up), Vector3.up);
    }
}
