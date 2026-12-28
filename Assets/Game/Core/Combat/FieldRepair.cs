using System;

namespace TankDestroyer.Core
{
    /// <summary>Mends one disabled part of a standing tank. Part 6 of the design.</summary>
    public sealed class FieldRepair
    {
        public const float TrackSeconds = 15, PartSeconds = 25, CancelSeconds = .5f, PenetrationSetback = 5;

        static readonly VehiclePart[] ByImportance =
        {
            VehiclePart.LeftTrack, VehiclePart.RightTrack, VehiclePart.Engine, VehiclePart.Cannon, VehiclePart.TurretDrive,
            VehiclePart.Optics, VehiclePart.MachineGun, VehiclePart.Aps // a hit rack only loses ammunition, there is nothing to mend
        };

        /// <summary>In the order of importance.</summary>
        public static System.Collections.Generic.IReadOnlyList<VehiclePart> Repairable => ByImportance;

        readonly float[] _done = new float[Enum.GetValues(typeof(VehiclePart)).Length];
        float _keyHeld;

        /// <summary>What is being repaired; null when nothing is.</summary>
        public VehiclePart? Part { get; private set; }
        public bool Requested => Part != null;
        /// <summary>False while the tank is still stopping.</summary>
        public bool Running { get; private set; }
        public float SecondsLeft => Part is { } part ? Duration(part) - _done[(int)part] : 0;

        public static bool NeedsKit(VehiclePart part) => !IsTrack(part);
        static bool IsTrack(VehiclePart part) => part is VehiclePart.LeftTrack or VehiclePart.RightTrack;
        static float Duration(VehiclePart part) => IsTrack(part) ? TrackSeconds : PartSeconds;

        public static bool CanRepair(VehiclePart part, PartsState parts, int kits) =>
            Array.IndexOf(ByImportance, part) >= 0 && !parts.Works(part) && (!NeedsKit(part) || kits > 0);

        public static VehiclePart? MostImportant(PartsState parts, int kits) => MostImportant(parts, kits, true) ?? MostImportant(parts, kits, false);

        /// <param name="hull">Tracks and engine are the driver's job, the rest is the gunner's.</param>
        public static VehiclePart? MostImportant(PartsState parts, int kits, bool hull)
        {
            foreach (var part in ByImportance)
                if (OnHull(part) == hull && CanRepair(part, parts, kits)) return part;
            return null;
        }

        public static bool OnHull(VehiclePart part) => IsTrack(part) || part == VehiclePart.Engine;

        /// <summary>Work done before an interruption counts.</summary>
        public bool Start(VehiclePart part, PartsState parts, int kits)
        {
            if (!CanRepair(part, parts, kits)) return false;
            Part = part;
            Running = false;
            _keyHeld = _delayedFor = 0;
            return true;
        }

        /// <returns>True at the moment the part is finished. The caller mends it and pays the kit.</returns>
        public bool Tick(float dt, bool stationary, bool driverKeyHeld)
        {
            if (Part is not { } part) return false;
            _delayedFor -= dt;
            _keyHeld = driverKeyHeld ? _keyHeld + dt : 0;
            if (_keyHeld >= CancelSeconds - dt / 2)
            {
                Stop();
                return false;
            }
            Running = stationary;
            if (!stationary) return false;
            _done[(int)part] += dt;
            if (_done[(int)part] < Duration(part)) return false;
            _done[(int)part] = 0;
            Stop();
            return true;
        }

        const float DelayedSeconds = 10;
        float _delayedFor;

        /// <summary>Shells coming through keep taking the work back.</summary>
        public bool Delayed => Requested && _delayedFor > 0;

        /// <summary>Some of the work is lost, but it goes on.</summary>
        public void OnPenetrated()
        {
            _delayedFor = DelayedSeconds;
            if (Part is { } part) _done[(int)part] = Math.Max(0, _done[(int)part] - PenetrationSetback);
        }

        public void Stop()
        {
            Part = null;
            Running = false;
        }
    }
}
