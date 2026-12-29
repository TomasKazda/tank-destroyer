using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    public struct HitInfo
    {
        public Vector3 Point, Normal, Direction;
        public Shot Shot;
        public int ShooterId;
        /// <summary>What exactly was hit, a hull and its turret are one body.</summary>
        public Transform Part;

        public bool MachineGun => Shot.Ammo == AmmoType.MachineGun;
    }

    public interface IHittable
    {
        void OnHit(in HitInfo hit);
    }

    public static class Ballistics
    {
        static RaycastHit[] Buffer = new RaycastHit[16];

        /// <summary>Everything on the line, in no order. A full buffer may have left out the nearest one, so it grows and asks again.</summary>
        static int Cast(Vector3 from, Vector3 direction, float distance)
        {
            var count = Physics.RaycastNonAlloc(from, direction, Buffer, distance, ~0, QueryTriggerInteraction.Ignore);
            while (count == Buffer.Length)
            {
                Buffer = new RaycastHit[Buffer.Length * 2];
                count = Physics.RaycastNonAlloc(from, direction, Buffer, distance, ~0, QueryTriggerInteraction.Ignore);
            }
            return count;
        }

        /// <summary>First thing on the line that does not belong to the ignored body.</summary>
        public static bool Raycast(Vector3 from, Vector3 direction, float distance, Rigidbody ignore, out RaycastHit best)
        {
            best = default;
            var found = false;
            var count = Cast(from, direction, distance);
            for (var i = 0; i < count; i++)
            {
                if (ignore && Buffer[i].rigidbody == ignore || found && Buffer[i].distance >= best.distance) continue;
                best = Buffer[i];
                found = true;
            }
            return found;
        }

        /// <summary>Ground or a building in the way; vehicles do not count, nor does the target itself.</summary>
        public static bool LandBetween(Vector3 from, Vector3 to, Transform target)
        {
            var count = Cast(from, (to - from).normalized, Vector3.Distance(from, to));
            for (var i = 0; i < count; i++)
                if (!Buffer[i].rigidbody && !Buffer[i].transform.IsChildOf(target)) return true;
            return false;
        }

        public static void Report(in RaycastHit hit, Vector3 direction, in Shot shot, int shooterId) =>
            hit.collider.GetComponentInParent<IHittable>()?.OnHit(new HitInfo
            {
                Point = hit.point, Normal = hit.normal, Direction = direction, Shot = shot, ShooterId = shooterId, Part = hit.collider.transform
            });
    }
}
