using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>All numbers of the combat that get balanced. Arrays are indexed by the enum in their comment.</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Combat Rules")]
    public sealed class CombatRules : ScriptableObject
    {
        public const int Zones = 8, BlocksPerZone = 4;

        [Serializable] public struct MaterialRule
        {
            public float AgainstKinetic, AgainstChemical, Weight, WearPerHit, WearFloor;
        }

        [Serializable] public struct ZoneRule
        {
            [Tooltip("Millimetres at levels 1 to 3")] public float Level1, Level2, Level3;
            public float AreaM2;

            public float Thickness(int level) => level <= 1 ? Level1 : level == 2 ? Level2 : Level3;
        }

        [Header("Armor")]
        [Tooltip("ArmorMaterial")] public MaterialRule[] Materials =
        {
            new() { AgainstKinetic = .5f, AgainstChemical = .5f, Weight = .5f, WearPerHit = .08f, WearFloor = .45f },
            new() { AgainstKinetic = 1, AgainstChemical = 1, Weight = 1, WearPerHit = .05f, WearFloor = .5f },
            new() { AgainstKinetic = 1.3f, AgainstChemical = 2, Weight = 1.15f, WearPerHit = .1f, WearFloor = .4f }
        };

        [Tooltip("ArmorZone")] public ZoneRule[] Thicknesses =
        {
            new() { Level1 = 120, Level2 = 170, Level3 = 220, AreaM2 = 5 },
            new() { Level1 = 40, Level2 = 60, Level3 = 80, AreaM2 = 8 },
            new() { Level1 = 40, Level2 = 60, Level3 = 80, AreaM2 = 8 },
            new() { Level1 = 30, Level2 = 45, Level3 = 60, AreaM2 = 4 },
            new() { Level1 = 20, Level2 = 30, Level3 = 40, AreaM2 = 18 },
            new() { Level1 = 140, Level2 = 190, Level3 = 240, AreaM2 = 3 },
            new() { Level1 = 50, Level2 = 75, Level3 = 100, AreaM2 = 6 },
            new() { Level1 = 30, Level2 = 45, Level3 = 60, AreaM2 = 2 }
        };

        [Tooltip("A hole counts as this many stopped shells")] public float PenetrationWear = 2;

        [Header("Impact")]
        public float BounceAboveDeg = 70, DudAboveDeg = 80;
        [Tooltip("Armor piercing only")] public float LossPer500M = .15f, LeastShare = .6f;

        [Header("Behind the armor")]
        [Tooltip("Metres")] public float ReachInside = 5;
        public float ReachOutside = 2, BlastRadius = 1.2f;
        [Tooltip("Penetration this many times over the armor disables parts at once")] public float Overmatch = 2.5f;
        public int PartsPerPenetration = 2;
        public float MachineGunPenetration = .1f, PenetrationsToKnockOut = 4;
        public float DamagedEnginePower = .6f, DamagedTrackSpeed = .5f, DamagedTurretSpeed = .4f, HandCrankSpeed = .06f, DamagedCannonSpread = 2.5f, DamagedCannonReload = 1.5f;
        [Tooltip("Share of the ammunition lost with a hit in the rack")] public float RackLoss = .3f;

        [Tooltip("AmmoType, shares of a building")] public float[] StructureDamage = { .25f, .34f, .6f, 0, 1 };

        [Header("Add-ons")]
        public int ApsCharges = 3;
        public float ApsRange = 30;
        public float EraAgainstChemical = .35f;
        public float EraAgainstKinetic = .85f, SlatsAgainstMissile = .6f;
        public int SlatHits = 3;

        [Header("Weight")]
        public float BareVehicleKg = 25400;
        public float ArmorKgPerM3 = 7850, EraKg = 250, SlatsKg = 150, ApsKg = 800, CamouflageKg = 200;
        [Tooltip("Armor and add-ons, vehicle levels 1 to 4")] public float[] CapacityKg = { 22000, 30000, 36000, 44000 };

        public MaterialRule Of(ArmorMaterial material) => Materials[(int)material];
        public ZoneRule Of(ArmorZone zone) => Thicknesses[(int)zone];
    }
}
