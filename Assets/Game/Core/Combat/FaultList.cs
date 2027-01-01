using System;
using System.Collections.Generic;

namespace TankDestroyer.Core
{
    public enum FaultKind { Part, EngineOverheated, EngineHot, Armor }

    public struct Fault
    {
        public FaultKind Kind;
        /// <summary>Out, not only damaged.</summary>
        public bool Severe;
        public VehiclePart Part;
        public ArmorZone Zone;
    }

    /// <summary>What is wrong with the tank, the worst first, so a short list never hides something red behind something orange.</summary>
    public static class FaultList
    {
        public const int Rows = 5;
        public const float HotFrom = .8f, WeakBelow = .8f, BadBelow = .6f;

        /// <summary>In the order they matter to the crew.</summary>
        public static readonly VehiclePart[] Parts =
        {
            VehiclePart.LeftTrack, VehiclePart.RightTrack, VehiclePart.Engine, VehiclePart.Cannon, VehiclePart.TurretDrive,
            VehiclePart.Optics, VehiclePart.MachineGun, VehiclePart.Aps, VehiclePart.AmmoRack
        };

        static readonly ArmorZone[] Zones = (ArmorZone[])Enum.GetValues(typeof(ArmorZone));

        /// <param name="aps">Whether the tank has active protection at all.</param>
        public static void Collect(PartsState parts, Func<ArmorZone, float> condition, bool aps, float heat, bool overheated, List<Fault> into)
        {
            into.Clear();
            foreach (var severe in new[] { true, false })
            {
                foreach (var part in Parts)
                    if (parts[part] == (severe ? PartStatus.Disabled : PartStatus.Damaged) && (aps || part != VehiclePart.Aps))
                        into.Add(new Fault { Kind = FaultKind.Part, Severe = severe, Part = part });
                if (severe && overheated) into.Add(new Fault { Kind = FaultKind.EngineOverheated, Severe = true });
                if (!severe && !overheated && heat > HotFrom) into.Add(new Fault { Kind = FaultKind.EngineHot });
                foreach (var zone in Zones)
                    if (severe ? condition(zone) <= BadBelow : condition(zone) > BadBelow && condition(zone) <= WeakBelow)
                        into.Add(new Fault { Kind = FaultKind.Armor, Severe = severe, Zone = zone });
            }
        }

        /// <summary>How many of them are written out; when not all, the last row says how many more there are.</summary>
        public static int Shown(int count) => count <= Rows ? count : Rows - 1;
    }
}
