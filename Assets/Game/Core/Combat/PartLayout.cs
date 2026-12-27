using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>
    /// Where the parts are, as boxes in hull coordinates (metres, z forward, y up from the ground).
    /// Turret parts are given in turret coordinates and turn with it.
    /// </summary>
    public static class PartLayout
    {
        public static readonly Vector3 TurretPivot = new(0, 1.5f, 0);

        readonly struct Box
        {
            public readonly VehiclePart Part;
            public readonly bool OnTurret, Outside;
            public readonly Vector3 Min, Max;

            public Box(VehiclePart part, bool onTurret, bool outside, Vector3 center, Vector3 size)
            {
                Part = part;
                OnTurret = onTurret;
                Outside = outside;
                Min = center - size / 2;
                Max = center + size / 2;
            }
        }

        static readonly Box[] Boxes =
        {
            new(VehiclePart.Engine, false, false, new Vector3(0, .95f, -2.3f), new Vector3(2, .8f, 1.6f)),
            new(VehiclePart.TurretDrive, false, false, new Vector3(0, 1.4f, 0), new Vector3(1.5f, .4f, 1.5f)), // the ring only, or every hit would end there
            new(VehiclePart.LeftTrack, false, true, new Vector3(-1.5f, .55f, 0), new Vector3(.5f, .9f, 6.6f)),
            new(VehiclePart.RightTrack, false, true, new Vector3(1.5f, .55f, 0), new Vector3(.5f, .9f, 6.6f)),
            new(VehiclePart.Cannon, true, false, new Vector3(0, .45f, .9f), new Vector3(.6f, .5f, 1.3f)), // breech
            new(VehiclePart.Cannon, true, true, new Vector3(0, .45f, 4.1f), new Vector3(.3f, .3f, 5)), // barrel
            new(VehiclePart.MachineGun, true, true, new Vector3(.35f, .5f, 1.8f), new Vector3(.3f, .3f, .5f)),
            new(VehiclePart.Optics, true, true, new Vector3(.6f, 1, -.5f), new Vector3(.4f, .3f, .4f)), // periscope
            new(VehiclePart.Optics, true, true, new Vector3(-.5f, .55f, 1.7f), new Vector3(.4f, .3f, .3f)), // gun sight
            new(VehiclePart.Aps, true, true, new Vector3(-1.3f, .6f, .3f), new Vector3(.3f, .4f, .8f)),
            new(VehiclePart.Aps, true, true, new Vector3(1.3f, .6f, .3f), new Vector3(.3f, .4f, .8f)),
            new(VehiclePart.AmmoRack, true, false, new Vector3(0, .4f, -1.6f), new Vector3(1.8f, .6f, .36f))
        };

        /// <summary>The normal is in hull or turret coordinates. Whatever hits the bottom counts as the roof, both are thin.</summary>
        public static ArmorZone ZoneOf(bool turret, Vector3 normal)
        {
            var size = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
            if (size.y >= size.x && size.y >= size.z) return ArmorZone.Roof;
            if (size.x > size.z) return turret ? ArmorZone.TurretSides : normal.x < 0 ? ArmorZone.HullLeft : ArmorZone.HullRight;
            if (normal.z > 0) return turret ? ArmorZone.TurretFront : ArmorZone.HullFront;
            return turret ? ArmorZone.TurretRear : ArmorZone.HullRear;
        }

        /// <summary>Which quarter of the zone, 0 to 3. The two turret sides have two quarters each.</summary>
        public static int BlockOf(bool turret, ArmorZone zone, Vector3 point)
        {
            if (zone == ArmorZone.TurretSides) return (point.x > 0 ? 2 : 0) + (point.z > 0 ? 1 : 0);
            var side = zone is ArmorZone.HullLeft or ArmorZone.HullRight;
            var along = side ? point.z / 7f : point.x / (turret ? 2.4f : 3.6f);
            return Mathf.Clamp(Mathf.FloorToInt((along + .5f) * CombatRules.BlocksPerZone), 0, CombatRules.BlocksPerZone - 1);
        }

        /// <summary>Parts on the line, nearest first, each once.</summary>
        public static void Along(Vector3 from, Vector3 direction, float length, float turretYaw, bool outside, List<VehiclePart> result)
        {
            result.Clear();
            var toTurret = Quaternion.Euler(0, -turretYaw, 0);
            var last = -1f;
            while (true) // picks the next nearest box each time, there are only a few
            {
                var nearest = length;
                VehiclePart? next = null;
                foreach (var box in Boxes)
                {
                    if (box.Outside != outside || result.Contains(box.Part)) continue;
                    var start = box.OnTurret ? toTurret * (from - TurretPivot) : from;
                    var way = box.OnTurret ? toTurret * direction : direction;
                    if (!Enters(box, start, way, out var at) || at < last || at > nearest) continue;
                    nearest = at;
                    next = box.Part;
                }
                if (next == null) return;
                result.Add(next.Value);
                last = nearest;
            }
        }

        /// <summary>Outer parts closer than the radius, for explosions.</summary>
        public static void Near(Vector3 point, float radius, float turretYaw, List<VehiclePart> result)
        {
            result.Clear();
            var onTurret = Quaternion.Euler(0, -turretYaw, 0) * (point - TurretPivot);
            foreach (var box in Boxes)
            {
                if (!box.Outside || result.Contains(box.Part)) continue;
                var p = box.OnTurret ? onTurret : point;
                if ((Vector3.Max(box.Min, Vector3.Min(box.Max, p)) - p).sqrMagnitude <= radius * radius) result.Add(box.Part);
            }
        }

        static bool Enters(in Box box, Vector3 from, Vector3 way, out float at)
        {
            at = 0;
            var leave = float.PositiveInfinity;
            for (var axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(way[axis]) < 1e-6f)
                {
                    if (from[axis] < box.Min[axis] || from[axis] > box.Max[axis]) return false;
                    continue;
                }
                var a = (box.Min[axis] - from[axis]) / way[axis];
                var b = (box.Max[axis] - from[axis]) / way[axis];
                at = Mathf.Max(at, Mathf.Min(a, b));
                leave = Mathf.Min(leave, Mathf.Max(a, b));
            }
            return at <= leave;
        }
    }
}
