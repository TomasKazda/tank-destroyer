using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Wear of each zone, what is left of the add-ons, and the verdict on every hit. Part 5 of the design.</summary>
    public sealed class ArmorState
    {
        readonly VehicleBuild _build;
        readonly CombatRules _rules;
        readonly float[] _condition = new float[CombatRules.Zones];
        readonly bool[] _era = new bool[CombatRules.Zones * CombatRules.BlocksPerZone];
        readonly int[] _slats = new int[CombatRules.Zones];

        /// <param name="condition">Wear from earlier, by zone; null = new armor.</param>
        public ArmorState(VehicleBuild build, CombatRules rules, float[] condition = null)
        {
            _build = build;
            _rules = rules;
            for (var zone = 0; zone < CombatRules.Zones; zone++)
            {
                _condition[zone] = condition?[zone] ?? 1;
                _slats[zone] = build.Slats[zone] ? rules.SlatHits : 0;
                for (var block = 0; block < CombatRules.BlocksPerZone; block++) _era[BlockIndex(zone, block)] = build.Era[zone];
            }
        }

        public float Condition(ArmorZone zone) => _condition[(int)zone];
        public bool HasEra(ArmorZone zone, int block) => _era[BlockIndex((int)zone, block)];
        public int SlatHits(ArmorZone zone) => _slats[(int)zone];

        static int BlockIndex(int zone, int block) => zone * CombatRules.BlocksPerZone + block;

        public ArmorResult Hit(in Shot shot, in ZoneHit where)
        {
            var zone = (int)where.Zone;
            var material = _rules.Of(_build.Material);
            var chemical = shot.Ammo is AmmoType.Heat or AmmoType.Missile;
            var result = new ArmorResult { PenetrationMm = shot.PenetrationMm };
            if (shot.Ammo == AmmoType.ArmorPiercing)
                result.PenetrationMm *= Mathf.Max(_rules.LeastShare, 1 - _rules.LossPer500M * shot.Distance / 500);

            AddOns(shot.Ammo, chemical, zone, where.Block, ref result);

            // Past this limit nothing is divided by the cosine, it would grow without end.
            var cos = Mathf.Cos(Mathf.Min(where.AngleDeg, _rules.DudAboveDeg) * Mathf.Deg2Rad);
            result.EffectiveMm = _build.ThicknessMm(_rules, where.Zone) * (chemical ? material.AgainstChemical : material.AgainstKinetic)
                                 * _condition[zone] / cos;
            result.Outcome = Judge(shot.Ammo, chemical, where.AngleDeg, result);
            if (shot.Ammo != AmmoType.MachineGun && result.Outcome is HitOutcome.Stopped or HitOutcome.Penetrated)
                Wear(zone, material, result.Outcome == HitOutcome.Penetrated ? _rules.PenetrationWear : 1);
            return result;
        }

        void Wear(int zone, in CombatRules.MaterialRule material, float hits) =>
            _condition[zone] = Mathf.Max(material.WearFloor, _condition[zone] - material.WearPerHit * hits);

        /// <summary>Whether a machine gun gets through the unworn zone at this angle. Changes nothing.</summary>
        public bool MachineGunHurts(ArmorZone zone, float angleDeg, float penetrationMm) =>
            _build.Light && angleDeg <= _rules.BounceAboveDeg
            && penetrationMm > _build.ThicknessMm(_rules, zone) * _rules.Of(_build.Material).AgainstKinetic / Mathf.Cos(angleDeg * Mathf.Deg2Rad);

        void AddOns(AmmoType ammo, bool chemical, int zone, int block, ref ArmorResult result)
        {
            if (ammo is AmmoType.MachineGun or AmmoType.HighExplosive) return;
            if (ammo == AmmoType.Missile && _slats[zone] > 0)
            {
                _slats[zone]--;
                result.SlatsHit = true;
                result.PenetrationMm *= _rules.SlatsAgainstMissile;
            }
            ref var era = ref _era[BlockIndex(zone, block)];
            if (!era) return;
            era = false;
            result.EraUsed = true;
            result.PenetrationMm *= chemical ? _rules.EraAgainstChemical : _rules.EraAgainstKinetic;
        }

        HitOutcome Judge(AmmoType ammo, bool chemical, float angle, in ArmorResult result)
        {
            if (chemical && angle > _rules.DudAboveDeg) return HitOutcome.Dud;
            if (ammo is AmmoType.ArmorPiercing or AmmoType.MachineGun && angle > _rules.BounceAboveDeg) return HitOutcome.Bounced;
            if (ammo == AmmoType.MachineGun && !_build.Light) return HitOutcome.Stopped;
            return result.PenetrationMm > result.EffectiveMm ? HitOutcome.Penetrated : HitOutcome.Stopped;
        }
    }
}
