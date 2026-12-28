using System;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using static TankDestroyer.Core.ArmorZone;

namespace TankDestroyer.Tests
{
    public class ArmorTests
    {
        static readonly ArmorZone[] Zones = (ArmorZone[])Enum.GetValues(typeof(ArmorZone));
        static readonly ArmorMaterial[] Materials = (ArmorMaterial[])Enum.GetValues(typeof(ArmorMaterial));
        CombatRules _rules;
        WeaponSpec _gun;

        [SetUp] public void SetUp() { _rules = ScriptableObject.CreateInstance<CombatRules>(); _gun = ScriptableObject.CreateInstance<WeaponSpec>(); }
        [TearDown] public void TearDown() { UnityEngine.Object.DestroyImmediate(_rules); UnityEngine.Object.DestroyImmediate(_gun); }

        ArmorState Armor(ArmorMaterial material = ArmorMaterial.Steel, Action<VehicleBuild> change = null)
        {
            var build = new VehicleBuild { Material = material }; change?.Invoke(build);
            return new ArmorState(build, _rules);
        }

        ArmorResult Hit(ArmorState armor, AmmoType ammo, float angle = 0, ArmorZone zone = HullFront, float distance = 0, int block = 0) =>
            armor.Hit(new Shot { Ammo = ammo, PenetrationMm = _gun.PenetrationMm[(int)ammo], Distance = distance }, new ZoneHit { Zone = zone, AngleDeg = angle, Block = block });

        [TestCase(69.9f, HitOutcome.Stopped)] [TestCase(70.1f, HitOutcome.Bounced)]
        public void Armor_piercing_bounces_above_70(float angle, HitOutcome expected) => Assert.AreEqual(expected, Hit(Armor(), AmmoType.ArmorPiercing, angle).Outcome);

        [TestCase(79.9f, HitOutcome.Stopped)] [TestCase(80.1f, HitOutcome.Dud)] [TestCase(90f, HitOutcome.Dud)]
        public void Heat_is_a_dud_above_80(float angle, HitOutcome expected) => Assert.AreEqual(expected, Hit(Armor(), AmmoType.Heat, angle).Outcome);

        [Test] public void High_explosive_at_any_angle_gives_a_finite_result([Values(80f, 89.9f, 90f)] float angle)
        { var r = Hit(Armor(), AmmoType.HighExplosive, angle); Assert.AreEqual(HitOutcome.Stopped, r.Outcome); Assert.Less(r.EffectiveMm, 1000); }

        [TestCase(0, 200)] [TestCase(500, 170)] [TestCase(1000, 140)] [TestCase(1400, 120)] [TestCase(3000, 120)]
        public void Armor_piercing_weakens_to_60_percent(float metres, float mm) =>
            Assert.AreEqual(mm, Hit(Armor(), AmmoType.ArmorPiercing, distance: metres).PenetrationMm, .1f);

        [Test] public void Heat_does_not_weaken_with_distance()
        { foreach (var d in new[] { 0, 2000 }) Assert.AreEqual(240, Hit(Armor(), AmmoType.Heat, distance: d).PenetrationMm, .1f); }

        [Test] public void Effective_thickness_is_thickness_times_material_times_condition_over_cos()
        {
            Assert.AreEqual(240, Hit(Armor(), AmmoType.ArmorPiercing, 60).EffectiveMm, .1f);
            Assert.AreEqual(240, Hit(Armor(ArmorMaterial.Composite), AmmoType.Heat).EffectiveMm, .1f);
            Assert.AreEqual(156, Hit(Armor(ArmorMaterial.Composite), AmmoType.ArmorPiercing).EffectiveMm, .1f);
            Assert.AreEqual(60, Hit(Armor(ArmorMaterial.Alloy), AmmoType.ArmorPiercing).EffectiveMm, .1f);
            var worn = Armor(); Hit(worn, AmmoType.ArmorPiercing, 60); Assert.AreEqual(240 * .95f, Hit(worn, AmmoType.ArmorPiercing, 60).EffectiveMm, .1f);
        }

        [TestCase(200f, 119f, HitOutcome.Stopped)] [TestCase(200f, 121f, HitOutcome.Penetrated)]
        public void Goes_through_when_stronger_than_the_armor(float _, float mm, HitOutcome expected) =>
            Assert.AreEqual(expected, Armor().Hit(new Shot { Ammo = AmmoType.ArmorPiercing, PenetrationMm = mm }, new ZoneHit { Zone = HullFront }).Outcome);

        [Test] public void Equal_weight_alloy_and_steel_protect_the_same()
        {
            var steel = new VehicleBuild(); var alloy = new VehicleBuild { Material = ArmorMaterial.Alloy, ThicknessScale = 2 };
            Assert.AreEqual(steel.LoadKg(_rules), alloy.LoadKg(_rules), 1);
            foreach (var zone in Zones) foreach (var ammo in new[] { AmmoType.ArmorPiercing, AmmoType.Heat })
                Assert.AreEqual(Hit(new ArmorState(steel, _rules), ammo, 30, zone).EffectiveMm, Hit(new ArmorState(alloy, _rules), ammo, 30, zone).EffectiveMm, .1f);
        }

        [TestCase(ArmorMaterial.Alloy, .08f, .45f)] [TestCase(ArmorMaterial.Steel, .05f, .5f)] [TestCase(ArmorMaterial.Composite, .1f, .4f)]
        public void Stopped_shell_wears_the_zone_down_to_its_floor(ArmorMaterial m, float loss, float floor)
        {
            var armor = Armor(m); Hit(armor, AmmoType.HighExplosive, 60); Assert.AreEqual(1 - loss, armor.Condition(HullFront), .001f);
            Assert.AreEqual(1, armor.Condition(HullLeft));
            for (var i = 0; i < 30; i++) armor.Hit(new Shot { Ammo = AmmoType.HighExplosive, PenetrationMm = 1 }, new ZoneHit { Zone = HullFront });
            Assert.AreEqual(floor, armor.Condition(HullFront), .001f);
        }

        [TestCase(ArmorMaterial.Alloy, .16f, .45f)] [TestCase(ArmorMaterial.Steel, .1f, .5f)] [TestCase(ArmorMaterial.Composite, .2f, .4f)]
        public void Penetration_wears_the_zone_twice_as_much_as_a_stopped_shell(ArmorMaterial m, float loss, float floor)
        {
            var armor = Armor(m); void Through() => Assert.AreEqual(HitOutcome.Penetrated, armor.Hit(new Shot { Ammo = AmmoType.ArmorPiercing, PenetrationMm = 900 }, new ZoneHit { Zone = HullFront }).Outcome);
            Through(); Assert.AreEqual(1 - loss, armor.Condition(HullFront), .001f); for (var i = 0; i < 20; i++) Through(); Assert.AreEqual(floor, armor.Condition(HullFront), .001f);
        }

        [Test] public void Tank_with_a_hole_and_no_broken_part_needs_a_repair()
        {
            var armor = Armor(); armor.Hit(new Shot { Ammo = AmmoType.Missile, PenetrationMm = 240 }, new ZoneHit { Zone = HullFront }); var tank = VehicleCondition.Fresh(new[] { 30, 8, 8, 1500, 0 }); for (var i = 0; i < tank.Zones.Length; i++) tank.Zones[i] = armor.Condition((ArmorZone)i); Assert.IsTrue(tank.NeedsRepair);
        }

        [Test] public void Bounce_does_not_wear_the_zone()
        { var a = Armor(); Hit(a, AmmoType.ArmorPiercing, 75); Hit(a, AmmoType.Heat, 85); Assert.AreEqual(1, a.Condition(HullFront)); }

        [Test] public void Machine_gun_never_wears_or_penetrates_a_tank()
        {
            foreach (var m in Materials) foreach (var zone in Zones)
            {
                var armor = Armor(m); for (var i = 0; i < 30; i++) armor.Hit(new Shot { Ammo = AmmoType.HighExplosive, PenetrationMm = 1 }, new ZoneHit { Zone = zone });
                var before = armor.Condition(zone); Assert.AreNotEqual(HitOutcome.Penetrated, Hit(armor, AmmoType.MachineGun, 0, zone).Outcome, $"{m} {zone}");
                Assert.AreEqual(before, armor.Condition(zone));
            }
        }

        [Test] public void Machine_gun_penetrates_a_light_vehicle_from_the_side()
        {
            var light = Armor(ArmorMaterial.Alloy, b => b.ThicknessScale = 1 / 3f);
            Assert.AreEqual(HitOutcome.Penetrated, Hit(light, AmmoType.MachineGun, 0, HullLeft).Outcome);
            Assert.AreEqual(HitOutcome.Stopped, Hit(light, AmmoType.MachineGun, 0, HullFront).Outcome); Assert.AreEqual(1, light.Condition(HullFront));
        }

        [Test] public void Era_block_works_once_and_only_where_it_is()
        {
            var a = Armor(change: b => b.Era[(int)HullFront] = true); Assert.IsTrue(a.HasEra(HullFront, 0)); Assert.IsFalse(a.HasEra(HullLeft, 0));
            var first = Hit(a, AmmoType.Heat); Assert.IsTrue(first.EraUsed); Assert.AreEqual(84, first.PenetrationMm, .1f);
            var second = Hit(a, AmmoType.Heat); Assert.IsFalse(second.EraUsed); Assert.AreEqual(240, second.PenetrationMm, .1f);
            Assert.AreEqual(170, Hit(a, AmmoType.ArmorPiercing, block: 1).PenetrationMm, .1f); // another block of the same zone
            Hit(a, AmmoType.MachineGun, block: 2); Assert.IsTrue(a.HasEra(HullFront, 2));
        }

        [Test] public void Era_stops_a_missile_on_basic_front_and_slats_alone_do_not()
        {
            Assert.AreEqual(HitOutcome.Stopped, Hit(Armor(change: b => b.Era[(int)HullFront] = true), AmmoType.Missile).Outcome);
            var slats = Hit(Armor(change: b => b.Slats[(int)HullFront] = true), AmmoType.Missile);
            Assert.AreEqual(HitOutcome.Penetrated, slats.Outcome); Assert.IsTrue(slats.SlatsHit); Assert.AreEqual(192, slats.PenetrationMm, .1f);
        }

        [Test] public void Slats_ignore_shells_and_fall_off_after_three_missiles()
        {
            var a = Armor(change: b => b.Slats[(int)HullLeft] = true); Assert.AreEqual(3, a.SlatHits(HullLeft));
            Assert.AreEqual(200, Hit(a, AmmoType.ArmorPiercing, 0, HullLeft).PenetrationMm, .1f); Assert.AreEqual(3, a.SlatHits(HullLeft));
            for (var i = 0; i < 3; i++) Assert.AreEqual(192, Hit(a, AmmoType.Missile, 0, HullLeft).PenetrationMm, .1f);
            Assert.AreEqual(320, Hit(a, AmmoType.Missile, 0, HullLeft).PenetrationMm, .1f); Assert.AreEqual(0, a.SlatHits(HullLeft));
        }
    }
}
