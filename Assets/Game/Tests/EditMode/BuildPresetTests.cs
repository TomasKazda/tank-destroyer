using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class BuildPresetTests
    {
        static CombatRules Rules => AssetDatabase.LoadAssetAtPath<CombatRules>("Assets/Game/Data/CombatRules.asset");
        static BuildPreset Preset(string name) { var p = AssetDatabase.LoadAssetAtPath<BuildPreset>($"Assets/Game/Data/Builds/{name}.asset"); Assert.IsNotNull(p, name); return p; }
        static readonly string[] Names = { "1_Basic", "2_Alloy", "3_Steel", "4_Composite", "5_SteelEra", "6_CompositeAps" };

        [Test] public void Every_preset_fits_its_level([ValueSource(nameof(Names))] string name) { var p = Preset(name); Assert.IsTrue(p.Build.Fits(Rules, p.Level), $"{p.Build.LoadKg(Rules):0} kg at level {p.Level}"); }

        [Test] public void Compared_presets_fit_level_3_and_weigh_as_planned()
        {
            foreach (var (name, kg) in new[] { ("2_Alloy", 13000), ("3_Steel", 32000), ("4_Composite", 27000) }) { var p = Preset(name); Assert.AreEqual(3, p.Level); Assert.AreEqual(kg, p.Build.LoadKg(Rules), 1000, name); }
        }

        [Test] public void Alloy_is_the_lightest_and_steel_the_heaviest() =>
            Assert.That(new[] { "2_Alloy", "4_Composite", "3_Steel" }.Select(n => Preset(n).Build.MassKg(Rules)), Is.Ordered);

        [Test] public void Alloy_is_clearly_faster_than_steel()
        { var tank = AssetDatabase.LoadAssetAtPath<VehicleSpec>("Assets/Game/Data/PlayerTank.asset"); Assert.Greater(tank.TopSpeedAt(Preset("2_Alloy").Build.MassKg(Rules)), tank.TopSpeedAt(Preset("3_Steel").Build.MassKg(Rules)) + 8); }

        [Test] public void Enemy_shells_stay_in_the_front_and_go_through_the_side()
        {
            var gun = AssetDatabase.LoadAssetAtPath<WeaponSpec>("Assets/Game/Data/Enemies/EnemyTankGun.asset"); HitOutcome At(string preset, ArmorZone zone) => new ArmorState(Preset(preset).Build, Rules).Hit(new Shot { Ammo = AmmoType.ArmorPiercing, PenetrationMm = gun.PenetrationMm[0], Distance = 200 }, new ZoneHit { Zone = zone }).Outcome;
            foreach (var name in new[] { "1_Basic", "3_Steel", "4_Composite" }) { Assert.AreEqual(HitOutcome.Stopped, At(name, ArmorZone.HullFront), name); Assert.AreEqual(HitOutcome.Penetrated, At(name, ArmorZone.HullLeft), name); }
        }

        [Test] public void Copy_does_not_change_the_preset()
        { var p = Preset("5_SteelEra"); var copy = p.Build.Copy(); Assert.IsTrue(copy.Era[0]); copy.Era[0] = false; copy.Thickness[0] = 9; copy.Camouflage = true; Assert.IsTrue(p.Build.Era[0]); Assert.AreEqual(1, p.Build.Thickness[0]); Assert.IsFalse(p.Build.Camouflage); }

        [Test] public void Every_enemy_can_be_beaten_with_free_shells_from_the_side()
        {
            var gun = AssetDatabase.LoadAssetAtPath<WeaponSpec>("Assets/Game/Data/PlayerWeapons.asset"); var shells = gun.Stock[(int)AmmoType.ArmorPiercing];
            foreach (var name in new[] { "EnemyTank", "EnemyScout", "EnemyMissileCarrier" })
            {
                var health = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{name}.prefab").GetComponent<VehicleHealth>(); var armor = new ArmorState(health.Build, health.Rules);
                foreach (var angle in new[] { 0, 45 }) Assert.AreEqual(HitOutcome.Penetrated, armor.Hit(new Shot { Ammo = AmmoType.ArmorPiercing, PenetrationMm = gun.PenetrationMm[0], Distance = 800 }, new ZoneHit { Zone = ArmorZone.HullLeft, AngleDeg = angle }).Outcome, name);
            }
            Assert.GreaterOrEqual(shells * Rules.StructureDamage[(int)AmmoType.ArmorPiercing], 1); Assert.GreaterOrEqual(shells, 5 * Rules.PenetrationsToKnockOut);
        }
    }
}
