using System;

namespace TankDestroyer.Core
{
    public enum CrewUse { Yes, MarkedOnly, No }
    public enum TargetKind { Tank, Light, Structure }

    /// <summary>Ammunition on board and what the crew gunner may take from it. Part 4 and 5 of the design.</summary>
    public sealed class AmmoRack
    {
        /// <summary>Free shells the crew leaves for targets the player marked.</summary>
        public const int Reserve = 15;
        const float MachineGunRange = 500;

        static readonly int Types = Enum.GetValues(typeof(AmmoType)).Length;
        readonly int[] _count = new int[Types];
        readonly CrewUse[] _permission = new CrewUse[Types];

        /// <param name="stock">Indexed by AmmoType.</param>
        public AmmoRack(int[] stock)
        {
            Array.Copy(stock, _count, Math.Min(stock.Length, Types));
            _permission[(int)AmmoType.Heat] = _permission[(int)AmmoType.HighExplosive] = CrewUse.MarkedOnly;
            if (Count(Loaded) == 0) SelectNext(1);
        }

        /// <summary>What is in the cannon. The machine gun has its own belt.</summary>
        public AmmoType Loaded { get; private set; } = AmmoType.ArmorPiercing;

        public int Count(AmmoType type) => _count[(int)type];
        public CrewUse Permission(AmmoType type) => _permission[(int)type];
        public void SetPermission(AmmoType type, CrewUse use) => _permission[(int)type] = use;

        /// <summary>What the crew may use and what is loaded stay as on the rack this one replaces.</summary>
        public void Keep(AmmoRack old)
        {
            Array.Copy(old._permission, _permission, Types);
            Select(old.Loaded);
        }

        public void Select(AmmoType type)
        {
            if (type != AmmoType.MachineGun && Count(type) > 0) Loaded = type;
        }

        /// <summary>Next type of shell that is not used up; with none left the choice stays.</summary>
        public void SelectNext(int step)
        {
            for (var i = 1; i < Types; i++)
            {
                var type = (AmmoType)(((int)Loaded + i * Math.Sign(step) + Types) % Types);
                if (type == AmmoType.MachineGun || Count(type) == 0) continue;
                Loaded = type;
                return;
            }
        }

        public bool TryUse(AmmoType type)
        {
            if (Count(type) <= 0) return false;
            _count[(int)type]--;
            if (type == Loaded && Count(type) == 0) FirstLeft();
            return true;
        }

        void FirstLeft()
        {
            Loaded = AmmoType.ArmorPiercing;
            if (Count(Loaded) == 0) SelectNext(1);
        }

        public void Fill(int[] stock)
        {
            for (var i = 0; i < Types && i < stock.Length; i++) _count[i] = Math.Max(_count[i], stock[i]);
            if (Count(Loaded) == 0) FirstLeft();
        }

        /// <summary>A hit in the rack destroys a share of everything.</summary>
        public void Lose(float share)
        {
            for (var i = 0; i < Types; i++) _count[i] = (int)Math.Floor(_count[i] * (1 - (double)share) + 1e-4);
            if (Count(Loaded) == 0) FirstLeft();
        }

        /// <summary>What the crew gunner would shoot at such a target; null = nothing allowed or nothing left.</summary>
        public AmmoType? BestFor(TargetKind kind, bool marked, float distance, bool machineGunWorks = true)
        {
            if (kind == TargetKind.Light && machineGunWorks && distance <= MachineGunRange && MayUse(AmmoType.MachineGun, marked)) return AmmoType.MachineGun;
            if (kind == TargetKind.Tank && MayUse(AmmoType.Heat, marked)) return AmmoType.Heat;
            if (kind == TargetKind.Structure && MayUse(AmmoType.HighExplosive, marked)) return AmmoType.HighExplosive;
            return MayUse(AmmoType.ArmorPiercing, marked) ? AmmoType.ArmorPiercing : null;
        }

        /// <summary>Shell to advise the player at the gun: the best one that is left. Null = the magazine is empty.</summary>
        public AmmoType? BestShell(TargetKind kind)
        {
            var best = kind == TargetKind.Tank ? AmmoType.Heat : kind == TargetKind.Structure ? AmmoType.HighExplosive : AmmoType.ArmorPiercing;
            if (Count(best) > 0) return best;
            return Count(AmmoType.ArmorPiercing) > 0 ? AmmoType.ArmorPiercing : Count(Loaded) > 0 ? Loaded : null;
        }

        /// <summary>Only the reserve keeps the crew from shooting.</summary>
        public bool SavesReserve => Permission(AmmoType.ArmorPiercing) == CrewUse.Yes && Count(AmmoType.ArmorPiercing) is > 0 and <= Reserve;

        public bool MayUse(AmmoType type, bool marked)
        {
            var permission = Permission(type);
            var kept = type == AmmoType.ArmorPiercing && !marked ? Reserve : 0;
            return Count(type) > kept && (permission == CrewUse.Yes || permission == CrewUse.MarkedOnly && marked);
        }
    }
}
