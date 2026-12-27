using System;

namespace TankDestroyer.Core
{
    /// <summary>Damage and ammunition carried from one mission to the next. Arrays are indexed by ArmorZone, VehiclePart and AmmoType.</summary>
    [Serializable]
    public sealed class VehicleCondition
    {
        public float[] Zones;
        public PartStatus[] Parts;
        public int[] Ammo;

        public static VehicleCondition Fresh(int[] stock)
        {
            var condition = new VehicleCondition
            {
                Zones = new float[CombatRules.Zones], Parts = new PartStatus[Enum.GetValues(typeof(VehiclePart)).Length], Ammo = (int[])stock.Clone()
            };
            Array.Fill(condition.Zones, 1);
            return condition;
        }

        public bool NeedsRepair => Array.Exists(Zones, z => z < .999f) || Array.Exists(Parts, p => p != PartStatus.Ok);
    }
}
