using System;
using System.Collections.Generic;

namespace TankDestroyer.Core
{
    public enum ItemKind { Level, Material, Thickness, Era, Slats, Aps, Camouflage, Training }

    /// <summary>Something the workshop sells. The index is a material, a zone or a crew role; thickness and training mean the next step.</summary>
    public readonly struct Item : IEquatable<Item>
    {
        public readonly ItemKind Kind;
        public readonly int Index;
        public Item(ItemKind kind, int index = 0) => (Kind, Index) = (kind, index);
        public bool Equals(Item other) => Kind == other.Kind && Index == other.Index;
        public override bool Equals(object other) => other is Item item && Equals(item);
        public override int GetHashCode() => ((int)Kind, Index).GetHashCode();
        public override string ToString() => $"{Kind} {Index}";
    }

    public enum UseResult { Ok, NotOwned, LevelTooLow, TooHeavy }

    /// <summary>What the player owns, survives the game being closed.</summary>
    [Serializable]
    public sealed class GarageData
    {
        public int Level = 1, HighestLevel = 1;
        public bool[] Materials = { false, true, false };
        public int[] Thickness = { 1, 1, 1, 1, 1, 1, 1, 1 }, Training = { 1, 1, 1 };
        public bool[] Era = new bool[CombatRules.Zones], Slats = new bool[CombatRules.Zones];
        public bool Aps, Camouflage;
        public VehicleBuild Build = new();
    }

    /// <summary>
    /// What the player owns and what the tank wears. A bought thing is never lost: what the vehicle cannot carry waits in the store.
    /// Knows nothing about money.
    /// </summary>
    public sealed class Garage
    {
        /// <summary>Zones with a place for the add-on.</summary>
        public static readonly ArmorZone[] EraZones = { ArmorZone.HullFront, ArmorZone.HullLeft, ArmorZone.HullRight },
            SlatZones = { ArmorZone.HullLeft, ArmorZone.HullRight, ArmorZone.HullRear, ArmorZone.TurretRear };
        static readonly ArmorZone[] ThinnedFirst =
        {
            ArmorZone.HullRear, ArmorZone.Roof, ArmorZone.TurretRear, ArmorZone.HullLeft, ArmorZone.HullRight, ArmorZone.TurretSides, ArmorZone.HullFront, ArmorZone.TurretFront
        };

        readonly GarageRules _rules;
        readonly CombatRules _combat;

        public Garage(GarageRules rules, CombatRules combat, GarageData data = null)
        {
            _rules = rules;
            _combat = combat;
            Data = data ?? new GarageData();
        }

        /// <summary>The same rules with other contents. A build that is not allowed any more is replaced by the basic one.</summary>
        internal Garage With(GarageData data)
        {
            var garage = new Garage(_rules, _combat, data);
            if (garage.Check(data.Build) == UseResult.Ok) return garage;
            data.Build = new VehicleBuild();
            return garage;
        }

        public GarageRules Rules => _rules;
        public GarageData Data { get; }
        public int Level => Data.Level;
        /// <summary>A copy, wear it with <see cref="TryUse"/>.</summary>
        public VehicleBuild Build => Data.Build.Copy();
        public float CapacityKg => _combat.CapacityKg[Level - 1];

        public bool Owns(Item item) => item.Kind switch
        {
            ItemKind.Level => Level >= GarageRules.TopLevel,
            ItemKind.Material => Data.Materials[item.Index],
            ItemKind.Thickness => Data.Thickness[item.Index] >= GarageRules.TopThickness,
            ItemKind.Era => Data.Era[item.Index],
            ItemKind.Slats => Data.Slats[item.Index],
            ItemKind.Aps => Data.Aps,
            ItemKind.Camouflage => Data.Camouflage,
            _ => Data.Training[item.Index] >= GarageRules.TopTraining
        };

        /// <summary>The vehicle level it needs.</summary>
        public int NeededLevel(Item item) => item.Kind switch
        {
            ItemKind.Material when item.Index == (int)ArmorMaterial.Composite => _rules.CompositeLevel,
            ItemKind.Era => _rules.EraLevel,
            ItemKind.Aps => _rules.ApsLevel,
            _ => 1
        };

        public int Price(Item item)
        {
            if (Owns(item)) return 0;
            return item.Kind switch
            {
                ItemKind.Level => (int)Math.Round(_rules.LevelPrice[Level] * (Level < Data.HighestLevel ? _rules.ReturnShare : 1)),
                ItemKind.Material => _rules.MaterialPrice[item.Index],
                ItemKind.Thickness => _rules.ThicknessPrice[item.Index],
                ItemKind.Era => _rules.EraPrice,
                ItemKind.Slats => _rules.SlatsPrice,
                ItemKind.Aps => _rules.ApsPrice,
                ItemKind.Camouflage => _rules.CamouflagePrice,
                _ => _rules.TrainingPrice[Data.Training[item.Index] - 1]
            };
        }

        /// <summary>The build with that thing on, as it would be right after the purchase.</summary>
        public VehicleBuild With(Item item)
        {
            var build = Build;
            switch (item.Kind)
            {
                case ItemKind.Material: build.Material = (ArmorMaterial)item.Index; break;
                case ItemKind.Thickness: build.Thickness[item.Index] = Math.Min(GarageRules.TopThickness, Data.Thickness[item.Index] + 1); break;
                case ItemKind.Era: build.Era[item.Index] = true; break;
                case ItemKind.Slats: build.Slats[item.Index] = true; break;
                case ItemKind.Aps: build.Aps = true; break;
                case ItemKind.Camouflage: build.Camouflage = true; break;
            }
            return build;
        }

        /// <summary>Takes the thing into the garage and puts it on. The caller has checked the price and the weight.</summary>
        internal void Add(Item item)
        {
            var build = With(item);
            switch (item.Kind)
            {
                case ItemKind.Level:
                    Data.Level++;
                    Data.HighestLevel = Math.Max(Data.HighestLevel, Data.Level);
                    return;
                case ItemKind.Training: Data.Training[item.Index]++; return;
                case ItemKind.Material: Data.Materials[item.Index] = true; break;
                case ItemKind.Thickness: Data.Thickness[item.Index]++; break;
                case ItemKind.Era: Data.Era[item.Index] = true; break;
                case ItemKind.Slats: Data.Slats[item.Index] = true; break;
                case ItemKind.Aps: Data.Aps = true; break;
                case ItemKind.Camouflage: Data.Camouflage = true; break;
            }
            Data.Build = build;
        }

        /// <summary>Owned, but not on the tank. Thickness stands for its highest step.</summary>
        public IReadOnlyList<Item> Stored
        {
            get
            {
                var stored = new List<Item>();
                for (var i = 0; i < Data.Materials.Length; i++)
                    if (Data.Materials[i] && i != (int)Data.Build.Material && i != (int)ArmorMaterial.Steel) stored.Add(new Item(ItemKind.Material, i));
                for (var i = 0; i < CombatRules.Zones; i++)
                {
                    if (Data.Thickness[i] > Data.Build.Thickness[i]) stored.Add(new Item(ItemKind.Thickness, i));
                    if (Data.Era[i] && !Data.Build.Era[i]) stored.Add(new Item(ItemKind.Era, i));
                    if (Data.Slats[i] && !Data.Build.Slats[i]) stored.Add(new Item(ItemKind.Slats, i));
                }
                if (Data.Aps && !Data.Build.Aps) stored.Add(new Item(ItemKind.Aps));
                if (Data.Camouflage && !Data.Build.Camouflage) stored.Add(new Item(ItemKind.Camouflage));
                return stored;
            }
        }

        public int SellPrice(Item item) => (int)(_rules.SellShare * item.Kind switch
        {
            ItemKind.Material => _rules.MaterialPrice[item.Index],
            ItemKind.Thickness => _rules.ThicknessPrice[item.Index],
            ItemKind.Era => _rules.EraPrice,
            ItemKind.Slats => _rules.SlatsPrice,
            ItemKind.Aps => _rules.ApsPrice,
            ItemKind.Camouflage => _rules.CamouflagePrice,
            _ => 0
        });

        internal bool Remove(Item item)
        {
            var stored = false;
            foreach (var other in Stored) stored |= other.Equals(item);
            if (!stored) return false;
            switch (item.Kind)
            {
                case ItemKind.Material: Data.Materials[item.Index] = false; break;
                case ItemKind.Thickness: Data.Thickness[item.Index]--; break;
                case ItemKind.Era: Data.Era[item.Index] = false; break;
                case ItemKind.Slats: Data.Slats[item.Index] = false; break;
                case ItemKind.Aps: Data.Aps = false; break;
                case ItemKind.Camouflage: Data.Camouflage = false; break;
            }
            return true;
        }

        public bool Fits(VehicleBuild build) => build.Fits(_combat, Level);

        public UseResult Check(VehicleBuild build)
        {
            var level = Level;
            if (build.Material == ArmorMaterial.Composite && level < _rules.CompositeLevel || build.Aps && level < _rules.ApsLevel) return UseResult.LevelTooLow;
            if (!Data.Materials[(int)build.Material] || build.Aps && !Data.Aps || build.Camouflage && !Data.Camouflage) return UseResult.NotOwned;
            for (var i = 0; i < CombatRules.Zones; i++)
            {
                if (build.Era[i] && level < _rules.EraLevel) return UseResult.LevelTooLow;
                if (build.Thickness[i] < 1 || build.Thickness[i] > Data.Thickness[i] || build.Era[i] && !Data.Era[i] || build.Slats[i] && !Data.Slats[i]) return UseResult.NotOwned;
            }
            return build.Fits(_combat, level) ? UseResult.Ok : UseResult.TooHeavy;
        }

        internal UseResult TryUse(VehicleBuild build)
        {
            var result = Check(build);
            if (result == UseResult.Ok) Data.Build = build.Copy();
            return result;
        }

        /// <summary>One level lower. What the vehicle may not have or cannot carry goes to the store, always in the same order.</summary>
        internal void Downgrade()
        {
            if (Level <= 1) return;
            Data.Level--;
            Data.Build = Fitted(Level);
        }

        /// <summary>What coming back to the present level will cost.</summary>
        public int ReturnPrice => (int)Math.Round(_rules.LevelPrice[Level - 1] * _rules.ReturnShare);

        /// <summary>What the tank would have to take off. Thickness: the zone gets thinner.</summary>
        public IReadOnlyList<Item> LostByDowngrade
        {
            get
            {
                VehicleBuild now = Data.Build, then = AfterDowngrade;
                var lost = new List<Item>();
                if (then.Material != now.Material) lost.Add(new Item(ItemKind.Material, (int)now.Material));
                for (var i = 0; i < CombatRules.Zones; i++)
                {
                    if (then.Thickness[i] < now.Thickness[i]) lost.Add(new Item(ItemKind.Thickness, i));
                    if (now.Era[i] && !then.Era[i]) lost.Add(new Item(ItemKind.Era, i));
                    if (now.Slats[i] && !then.Slats[i]) lost.Add(new Item(ItemKind.Slats, i));
                }
                if (now.Aps && !then.Aps) lost.Add(new Item(ItemKind.Aps));
                if (now.Camouflage && !then.Camouflage) lost.Add(new Item(ItemKind.Camouflage));
                return lost;
            }
        }

        /// <summary>The tank after a downgrade, to show it before the player agrees.</summary>
        public VehicleBuild AfterDowngrade => Fitted(Math.Max(1, Level - 1));

        VehicleBuild Fitted(int level)
        {
            var build = Build;
            if (level < _rules.CompositeLevel && build.Material == ArmorMaterial.Composite) build.Material = ArmorMaterial.Steel;
            if (level < _rules.EraLevel) Array.Clear(build.Era, 0, build.Era.Length);
            if (level < _rules.ApsLevel) build.Aps = false;
            if (!build.Fits(_combat, level)) build.Aps = false;
            if (!build.Fits(_combat, level)) Array.Clear(build.Era, 0, build.Era.Length);
            if (!build.Fits(_combat, level)) Array.Clear(build.Slats, 0, build.Slats.Length);
            if (!build.Fits(_combat, level)) build.Camouflage = false;
            for (var step = 1; step < GarageRules.TopThickness; step++)
                foreach (var zone in ThinnedFirst)
                {
                    if (build.Fits(_combat, level)) return build;
                    if (build.Thickness[(int)zone] > 1) build.Thickness[(int)zone]--;
                }
            return build;
        }
    }
}
