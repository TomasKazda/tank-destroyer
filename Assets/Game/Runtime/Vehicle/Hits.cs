using UnityEngine;

namespace TankDestroyer.Game
{
    public struct HitInfo
    {
        public Vector3 Point, Normal, Direction;
        public bool MachineGun;
        public int ShooterId;
    }

    public interface IHittable
    {
        void OnHit(in HitInfo hit);
    }

    public static class Ballistics
    {
        static readonly RaycastHit[] Buffer = new RaycastHit[16];

        /// <summary>First thing on the line that does not belong to the ignored body.</summary>
        public static bool Raycast(Vector3 from, Vector3 direction, float distance, Rigidbody ignore, out RaycastHit best)
        {
            best = default;
            var found = false;
            var count = Physics.RaycastNonAlloc(from, direction, Buffer, distance, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (ignore && Buffer[i].rigidbody == ignore || found && Buffer[i].distance >= best.distance) continue;
                best = Buffer[i];
                found = true;
            }
            return found;
        }

        public static void Report(in RaycastHit hit, Vector3 direction, bool machineGun, int shooterId) =>
            hit.collider.GetComponentInParent<IHittable>()?.OnHit(new HitInfo
            {
                Point = hit.point, Normal = hit.normal, Direction = direction, MachineGun = machineGun, ShooterId = shooterId
            });
    }
}
