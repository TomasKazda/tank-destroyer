using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Keeps the barrel out of walls, trees and other vehicles. A turning turret stops at them; when the hull carries the
    /// barrel into something, the barrel is lifted over it or pushed aside. It never holds the hull back, so nobody gets stuck by the gun.
    /// </summary>
    public sealed class GunClearance
    {
        const float Radius = .1f, LiftStep = 1, MostLift = 12, SideStep = 3, PushDegPerSec = 150;

        static readonly RaycastHit[] Hits = new RaycastHit[16];
        readonly TankSockets _sockets;
        readonly Rigidbody _body;
        readonly Vector3 _gunAt;
        readonly float _length;

        public GunClearance(TankSockets sockets, Rigidbody body)
        {
            _sockets = sockets;
            _body = body;
            _gunAt = sockets.Turret.InverseTransformPoint(sockets.Gun.position);
            _length = Vector3.Distance(sockets.Gun.position, sockets.Muzzle.position);
        }

        /// <param name="yaw">In: where the turret is. Out: where it may go.</param>
        /// <param name="wantedYaw">Where the drive would turn it in this step.</param>
        /// <returns>True when something was in the way.</returns>
        public bool Resolve(ref float yaw, ref float elevation, float wantedYaw, float wantedElevation, float highest, float liftDegPerSec, float dt)
        {
            if (Free(wantedYaw, wantedElevation))
            {
                (yaw, elevation) = (wantedYaw, wantedElevation);
                return false;
            }
            if (Free(wantedYaw, elevation)) // it is over the obstacle already
            {
                yaw = wantedYaw;
                return true;
            }
            for (var lift = LiftStep; lift <= MostLift && wantedElevation + lift <= highest; lift += LiftStep)
            {
                if (!Free(wantedYaw, wantedElevation + lift)) continue;
                elevation = Mathf.MoveTowards(elevation, wantedElevation + lift, liftDegPerSec * dt);
                if (Free(wantedYaw, elevation)) yaw = wantedYaw;
                return true;
            }
            if (Free(yaw, wantedElevation))
            {
                elevation = wantedElevation;
                return true;
            }
            if (Free(yaw, elevation)) return true;
            for (var aside = SideStep; aside <= 180; aside += SideStep)
                foreach (var side in new[] { 1, -1 })
                {
                    if (!Free(yaw + side * aside, elevation)) continue;
                    yaw = Mathf.MoveTowardsAngle(yaw, yaw + side * aside, PushDegPerSec * dt);
                    return true;
                }
            return true;
        }

        /// <summary>Nothing solid where the barrel would be.</summary>
        public bool Free(float yaw, float elevation)
        {
            var turret = _sockets.Turret.parent.rotation * Quaternion.Euler(0, yaw, 0);
            var from = _sockets.Turret.position + turret * _gunAt;
            var count = Physics.SphereCastNonAlloc(from, Radius, turret * Quaternion.Euler(-elevation, 0, 0) * Vector3.forward, Hits, _length - Radius, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (Hits[i].rigidbody != _body) return false;
            return true;
        }
    }
}
