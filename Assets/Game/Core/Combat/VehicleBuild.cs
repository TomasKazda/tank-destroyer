using System;

namespace TankDestroyer.Core
{
    /// <summary>What a vehicle is armored with. Arrays are indexed by ArmorZone.</summary>
    [Serializable]
    public sealed class VehicleBuild
    {
        public ArmorMaterial Material = ArmorMaterial.Steel;
        public int[] Thickness = { 1, 1, 1, 1, 1, 1, 1, 1 };
        /// <summary>Weight without armor; 0 = a tank, see the rules.</summary>
        public float BareKg;
        /// <summary>1 = tank. Anything thinner counts as a light vehicle, which a machine gun can hurt.</summary>
        public float ThicknessScale = 1;
        public bool[] Era = new bool[CombatRules.Zones], Slats = new bool[CombatRules.Zones];
        public bool Aps, Camouflage;

        public VehicleBuild Copy()
        {
            var copy = (VehicleBuild)MemberwiseClone();
            copy.Thickness = (int[])Thickness.Clone();
            copy.Era = (bool[])Era.Clone();
            copy.Slats = (bool[])Slats.Clone();
            return copy;
        }

        public bool Light => ThicknessScale < 1;

        public float ThicknessMm(CombatRules rules, ArmorZone zone) => rules.Of(zone).Thickness(Thickness[(int)zone]) * ThicknessScale;

        /// <summary>Armor and add-ons, the part the chassis limits.</summary>
        public float LoadKg(CombatRules rules)
        {
            var kg = (Aps ? rules.ApsKg : 0) + (Camouflage ? rules.CamouflageKg : 0);
            for (var i = 0; i < CombatRules.Zones; i++)
            {
                var zone = (ArmorZone)i;
                kg += rules.Of(zone).AreaM2 * ThicknessMm(rules, zone) / 1000 * rules.ArmorKgPerM3 * rules.Of(Material).Weight;
                if (Era[i]) kg += rules.EraKg;
                if (Slats[i]) kg += rules.SlatsKg;
            }
            return kg;
        }

        public float MassKg(CombatRules rules) => (BareKg > 0 ? BareKg : rules.BareVehicleKg) + LoadKg(rules);

        public bool Fits(CombatRules rules, int level) => LoadKg(rules) <= rules.CapacityKg[level - 1];
    }
}
