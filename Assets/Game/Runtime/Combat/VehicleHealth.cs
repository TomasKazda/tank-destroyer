using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    public struct HitReport
    {
        public ArmorResult Armor;
        public ArmorZone Zone;
        /// <summary>Parts that got worse because of this hit.</summary>
        public VehiclePart[] Parts;
        public AmmoType Ammo;
        /// <summary>The rack was hit, a share of the ammunition is gone.</summary>
        public bool AmmoLost;
        public int ShooterId;
    }

    /// <summary>Armor and parts of one vehicle. Judges every hit and tells the hull and the turret what still works.</summary>
    [RequireComponent(typeof(TankChassis), typeof(TankTurret), typeof(TankSockets))]
    public sealed class VehicleHealth : MonoBehaviour, IHittable
    {
        public VehicleBuild Build = new();
        public CombatRules Rules;
        public int Kits = 2;
        [Tooltip("A building has no zones and parts, hits just add up")] public bool Structure;
        [Tooltip("Buildings only, 2 = takes twice as many hits")] public float StructureStrength = 1;
        [Tooltip("Outer hits a track takes for each step of damage, more with side skirts")] public int HitsPerTrackStep = 1;
        [Tooltip("2 = every other hole does no harm behind the armor")] public int HolesPerDamage = 1;
        [Tooltip("Inner walls: no single shell puts a part out")] public bool Compartments;
        [Tooltip("Size compared to the tank the part layout was made for")] public Vector3 LayoutScale = Vector3.one;

        readonly List<VehiclePart> _line = new(), _worse = new();
        readonly int[] _skirtHits = new int[2];
        TankChassis _chassis;
        TankTurret _turret;
        TankSockets _sockets;

        public ArmorState Armor { get; private set; }
        public PartsState Parts { get; private set; }
        public float Penetrations { get; private set; }
        /// <summary>Buildings only: 1 = destroyed.</summary>
        public float StructureDamage { get; private set; }
        public event Action<HitReport> WasHit;
        /// <summary>How the last hit ended.</summary>
        public HitReport LastHit { get; private set; }
        public event Action AmmoRackHit;
        public event Action<VehiclePart> PartChanged;
        public event Action Equipped;

        void Awake()
        {
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
            _sockets = GetComponent<TankSockets>();
            Equip(Build);
        }

        /// <summary>A fresh vehicle with the given armor.</summary>
        public void Equip(VehicleBuild build) => Equip(build, null);

        /// <summary>The same vehicle as when it was captured, damage and all. Add-ons are new.</summary>
        public void Restore(VehicleCondition condition) => Equip(Build, condition);

        public VehicleCondition Capture()
        {
            var condition = VehicleCondition.Fresh(_turret.Weapons.Stock);
            for (var i = 0; i < condition.Zones.Length; i++) condition.Zones[i] = Armor.Condition((ArmorZone)i);
            for (var i = 0; i < condition.Parts.Length; i++) condition.Parts[i] = Parts[(VehiclePart)i];
            for (var i = 0; i < condition.Ammo.Length; i++) condition.Ammo[i] = _turret.Ammo.Count((AmmoType)i);
            return condition;
        }

        /// <summary>Given armor and damage from earlier; null = undamaged. Add-ons are new.</summary>
        public void Equip(VehicleBuild build, VehicleCondition condition)
        {
            Build = build;
            Armor = new ArmorState(build, Rules, condition?.Zones);
            Parts = new PartsState(Rules, condition?.Parts);
            Parts.Changed += part =>
            {
                ApplyParts();
                PartChanged?.Invoke(part);
            };
            Penetrations = StructureDamage = 0;
            _chassis.SetMass(build.MassKg(Rules));
            _turret.Rearm(condition?.Ammo);
            ApplyParts();
            Equipped?.Invoke();
        }

        void ApplyParts()
        {
            _chassis.PowerFactor = Parts.EngineFactor;
            _chassis.SpeedFactor = Parts.SpeedFactor;
            _turret.TurnFactor = Parts.TurretFactor;
            _turret.DamageSpread = Parts.SpreadFactor;
            _turret.DamageReload = Parts.ReloadFactor;
            _turret.CannonWorks = Parts.CannonWorks;
            _turret.MachineGunWorks = Parts.Works(VehiclePart.MachineGun);
        }

        public void OnHit(in HitInfo hit)
        {
            if (Structure)
            {
                StructureDamage = Mathf.Min(1, StructureDamage + Rules.StructureDamage[(int)hit.Shot.Ammo] / StructureStrength);
                if (StructureDamage > .999f) StructureDamage = 1; // rounding of the shares
                WasHit?.Invoke(LastHit = new HitReport { Armor = new ArmorResult { Outcome = hit.MachineGun ? HitOutcome.Stopped : HitOutcome.Penetrated }, Parts = Array.Empty<VehiclePart>(), Ammo = hit.Shot.Ammo, ShooterId = hit.ShooterId });
                return;
            }
            var turret = hit.Part && hit.Part.IsChildOf(_sockets.Turret);
            var frame = turret ? _sockets.Turret : transform;
            var zone = PartLayout.ZoneOf(turret, frame.InverseTransformDirection(hit.Normal));
            var armor = Armor.Hit(hit.Shot, new ZoneHit
            {
                Zone = zone, AngleDeg = Vector3.Angle(-hit.Direction, hit.Normal), Block = PartLayout.BlockOf(turret, zone, Scaled(frame.InverseTransformPoint(hit.Point)))
            });

            _worse.Clear();
            var rackHit = false;
            if (hit.MachineGun)
            {
                if (armor.Outcome == HitOutcome.Penetrated) Penetrations += Rules.MachineGunPenetration;
            }
            else
            {
                HurtOutside(hit);
                if (armor.Outcome == HitOutcome.Penetrated) rackHit = HurtInside(hit, armor);
            }
            WasHit?.Invoke(LastHit = new HitReport { Armor = armor, Zone = zone, Parts = _worse.ToArray(), Ammo = hit.Shot.Ammo, AmmoLost = rackHit, ShooterId = hit.ShooterId });
            if (!rackHit) return;
            _turret.Ammo.Lose(Rules.RackLoss);
            AmmoRackHit?.Invoke();
        }

        void HurtOutside(in HitInfo hit)
        {
            const float throughTheTrack = .3f; // the shell may hit the track itself first
            Line(hit.Point - hit.Direction * Rules.ReachOutside, hit.Direction, Rules.ReachOutside + throughTheTrack, true);
            foreach (var part in _line)
                if (!Skirted(part)) Hurt(part, 1);
            if (hit.Shot.Ammo != AmmoType.HighExplosive) return;
            PartLayout.Near(Scaled(transform.InverseTransformPoint(hit.Point)), Rules.BlastRadius, _turret.TurretYaw, _line);
            foreach (var part in _line)
                if (!_worse.Contains(part) && !Skirted(part)) Hurt(part, 1);
        }

        /// <summary>The skirt takes this one.</summary>
        bool Skirted(VehiclePart part)
        {
            if (HitsPerTrackStep <= 1 || part is not (VehiclePart.LeftTrack or VehiclePart.RightTrack)) return false;
            ref var hits = ref _skirtHits[part == VehiclePart.LeftTrack ? 0 : 1];
            return ++hits % HitsPerTrackStep != 0;
        }

        /// <returns>True when the ammunition was hit.</returns>
        bool HurtInside(in HitInfo hit, ArmorResult armor)
        {
            if (Compartments) armor.PenetrationMm = Mathf.Min(armor.PenetrationMm, armor.EffectiveMm * Rules.Overmatch * .99f);
            Penetrations++;
            if (Mathf.RoundToInt(Penetrations) % HolesPerDamage != 0) return false;
            Line(hit.Point, hit.Direction, Rules.ReachInside, false);
            return Impact.Inside(Rules, armor, _line, Parts.Works, Hurt);
        }

        void Hurt(VehiclePart part, int steps)
        {
            if (part == VehiclePart.Aps && !Build.Aps) return;
            var before = Parts[part];
            Parts.Damage(part, steps);
            if (Parts[part] != before && !_worse.Contains(part)) _worse.Add(part);
        }

        void Line(Vector3 from, Vector3 direction, float length, bool outside)
        {
            var start = Scaled(transform.InverseTransformPoint(from));
            var way = Scaled(transform.InverseTransformPoint(from + direction * length)) - start;
            PartLayout.Along(start, way.normalized, way.magnitude, _turret.TurretYaw, outside, _line);
        }

        Vector3 Scaled(Vector3 local) => new(local.x / LayoutScale.x, local.y / LayoutScale.y, local.z / LayoutScale.z);
    }
}
