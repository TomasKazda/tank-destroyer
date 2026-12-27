using System;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using static TankDestroyer.Core.PartStatus;
using static TankDestroyer.Core.VehiclePart;

namespace TankDestroyer.Tests
{
    public class PartsTests
    {
        CombatRules _rules;
        PartsState _parts;
        [SetUp] public void SetUp() { _rules = ScriptableObject.CreateInstance<CombatRules>(); _parts = new PartsState(_rules); }
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_rules);

        static List<VehiclePart> Along(Vector3 from, Vector3 direction, float length = 3, float yaw = 0, bool outside = false)
        { var found = new List<VehiclePart>(); PartLayout.Along(from, direction, length, yaw, outside, found); return found; }

        [Test] public void Every_direction_has_a_zone()
        {
            var random = new System.Random(1); float R() => (float)random.NextDouble() * 2 - 1;
            for (var i = 0; i < 1000; i++) foreach (var turret in new[] { true, false })
            {
                var zone = PartLayout.ZoneOf(turret, new Vector3(R(), R(), R())); Assert.IsTrue(Enum.IsDefined(typeof(ArmorZone), zone));
                Assert.That(PartLayout.BlockOf(turret, zone, new Vector3(R() * 5, R() * 5, R() * 5)), Is.InRange(0, 3));
            }
            Assert.IsTrue(Enum.IsDefined(typeof(ArmorZone), PartLayout.ZoneOf(false, Vector3.zero)));
        }

        [Test] public void Each_side_is_its_own_zone()
        {
            Assert.AreEqual(ArmorZone.HullFront, PartLayout.ZoneOf(false, Vector3.forward)); Assert.AreEqual(ArmorZone.HullRear, PartLayout.ZoneOf(false, Vector3.back));
            Assert.AreEqual(ArmorZone.HullLeft, PartLayout.ZoneOf(false, Vector3.left)); Assert.AreEqual(ArmorZone.HullRight, PartLayout.ZoneOf(false, Vector3.right));
            Assert.AreEqual(ArmorZone.Roof, PartLayout.ZoneOf(false, Vector3.down)); Assert.AreEqual(ArmorZone.Roof, PartLayout.ZoneOf(true, Vector3.up));
            Assert.AreEqual(ArmorZone.TurretFront, PartLayout.ZoneOf(true, Vector3.forward)); Assert.AreEqual(ArmorZone.TurretRear, PartLayout.ZoneOf(true, Vector3.back));
            Assert.AreEqual(ArmorZone.TurretSides, PartLayout.ZoneOf(true, Vector3.left)); Assert.AreEqual(ArmorZone.TurretSides, PartLayout.ZoneOf(true, Vector3.right));
        }

        [Test] public void Shot_from_behind_reaches_the_engine() => Assert.AreEqual(Engine, Along(new Vector3(0, 1, -3.2f), Vector3.forward)[0]);
        [Test] public void Shot_from_the_front_reaches_the_turret_ring_or_the_engine() { Assert.AreEqual(TurretDrive, Along(new Vector3(0, 1.4f, 3.5f), Vector3.back, 5)[0]); Assert.AreEqual(Engine, Along(new Vector3(0, .8f, 3.2f), Vector3.back, 5)[0]); }
        [Test] public void Shot_from_the_left_passes_the_left_track()
        {
            CollectionAssert.AreEqual(new[] { LeftTrack }, Along(new Vector3(-3.2f, .8f, 0), Vector3.right, 2, outside: true));
            CollectionAssert.DoesNotContain(Along(new Vector3(-1.2f, .8f, 0), Vector3.right), RightTrack);
        }
        [Test] public void Shot_into_the_turret_rear_reaches_the_ammunition() => Assert.AreEqual(VehiclePart.AmmoRack, Along(new Vector3(0, 1.9f, -1.8f), Vector3.forward)[0]);
        [Test] public void Turret_parts_turn_with_the_turret()
        {
            Assert.AreEqual(VehiclePart.AmmoRack, Along(new Vector3(0, 1.9f, 1.8f), Vector3.back, yaw: 180)[0]);
            CollectionAssert.DoesNotContain(Along(new Vector3(0, 1.9f, 1.8f), Vector3.back), VehiclePart.AmmoRack);
            Assert.AreEqual(VehiclePart.AmmoRack, Along(new Vector3(-1.8f, 1.9f, 0), Vector3.right, yaw: 90)[0]);
        }
        [Test] public void Barrel_counts_as_the_cannon() => CollectionAssert.Contains(Along(new Vector3(-1, 1.95f, 4), Vector3.right, 2, outside: true), Cannon);

        [TestCase(300, Disabled)] [TestCase(200, Damaged)]
        public void Second_part_on_the_way_is_never_disabled_at_once(float mm, PartStatus first)
        {
            var armor = new ArmorResult { Outcome = HitOutcome.Penetrated, PenetrationMm = mm, EffectiveMm = 100 }; var line = new List<VehiclePart> { TurretDrive, Engine, Cannon };
            Assert.IsFalse(Impact.Inside(_rules, armor, line, _parts.Works, _parts.Damage)); Assert.AreEqual(first, _parts[TurretDrive]); Assert.AreEqual(Damaged, _parts[Engine]); Assert.AreEqual(Ok, _parts[Cannon]);
            Assert.IsTrue(Impact.Inside(_rules, armor, new List<VehiclePart> { Cannon, VehiclePart.AmmoRack }, _ => true, _parts.Damage)); Assert.IsFalse(Impact.Inside(_rules, armor, new List<VehiclePart> { Cannon, Engine, VehiclePart.AmmoRack }, _ => true, _parts.Damage)); Assert.IsFalse(Impact.Inside(_rules, armor, new List<VehiclePart>(), _ => true, _parts.Damage));
        }

        [Test] public void Shell_goes_on_through_parts_that_are_already_out()
        {
            _parts.Damage(Engine, 2); _parts.Damage(TurretDrive, 2); var armor = new ArmorResult { Outcome = HitOutcome.Penetrated, PenetrationMm = 300, EffectiveMm = 30 };
            Assert.IsTrue(Impact.Inside(_rules, armor, new List<VehiclePart> { Engine, TurretDrive, Cannon, VehiclePart.AmmoRack }, _parts.Works, _parts.Damage)); Assert.AreEqual(Disabled, _parts[Cannon]);
        }

        [Test] public void Tank_is_helpless_without_gun_and_movement()
        { _parts.Damage(Engine, 2); _parts.Damage(TurretDrive, 2); Assert.IsFalse(KnockOut.Helpless(_parts)); _parts.Damage(Cannon, 2); Assert.IsTrue(KnockOut.Helpless(_parts)); }

        [Test] public void Damage_stops_at_disabled()
        { _parts.Damage(Engine, 1); Assert.AreEqual(Damaged, _parts[Engine]); _parts.Damage(Engine, 5); _parts.Damage(Engine, 1); Assert.AreEqual(Disabled, _parts[Engine]); }

        [Test] public void Repair_ends_at_damaged()
        {
            _parts.Damage(Engine, 2); _parts.RepairToDamaged(Engine); Assert.AreEqual(Damaged, _parts[Engine]);
            _parts.RepairToDamaged(Optics); Assert.AreEqual(Ok, _parts[Optics]);
        }

        [Test] public void Only_a_real_change_is_reported()
        { var changes = 0; _parts.Changed += _ => changes++; _parts.Damage(Engine, 2); _parts.Damage(Engine, 1); _parts.RepairToDamaged(Engine); Assert.AreEqual(2, changes); }

        [Test] public void Damage_slows_down_and_disabling_stops()
        {
            _parts.Damage(Engine, 1); Assert.AreEqual(.6f, _parts.EngineFactor); Assert.IsTrue(_parts.CanDrive);
            _parts.Damage(LeftTrack, 1); Assert.AreEqual(.5f, _parts.SpeedFactor); _parts.Damage(LeftTrack, 1); Assert.IsFalse(_parts.CanDrive);
            _parts.Damage(TurretDrive, 1); Assert.AreEqual(.4f, _parts.TurretFactor); _parts.Damage(TurretDrive, 1); Assert.AreEqual(.06f, _parts.TurretFactor); // the hand crank
            _parts.Damage(Cannon, 1); Assert.AreEqual(2.5f, _parts.SpreadFactor); Assert.AreEqual(1.5f, _parts.ReloadFactor); Assert.IsTrue(_parts.CannonWorks);
            _parts.Damage(Cannon, 1); Assert.IsFalse(_parts.CannonWorks);
        }

        [Test] public void Enemy_is_out_without_gun_and_movement()
        {
            _parts.Damage(Cannon, 2); Assert.IsFalse(KnockOut.EnemyIsOut(_parts, 0, false, 3));
            _parts.Damage(RightTrack, 2); Assert.IsTrue(KnockOut.EnemyIsOut(_parts, 0, false, 3));
        }
        [Test] public void Enemy_without_movement_only_fights_on() { _parts.Damage(Engine, 2); Assert.IsFalse(KnockOut.EnemyIsOut(_parts, 0, false, 3)); }
        [Test] public void Ammunition_or_three_penetrations_put_the_enemy_out()
        {
            Assert.IsTrue(KnockOut.EnemyIsOut(_parts, 1, true, 3)); Assert.IsFalse(KnockOut.EnemyIsOut(_parts, 2.9f, false, 3));
            var tenths = 0f; for (var i = 0; i < 30; i++) tenths += .1f; Assert.IsTrue(KnockOut.EnemyIsOut(_parts, tenths, false, 3));
        }
        [Test] public void Mobility_is_lost_for_good_only_without_engine_and_kits()
        {
            _parts.Damage(LeftTrack, 2); Assert.IsFalse(KnockOut.MobilityLostForGood(_parts, 0));
            _parts.Damage(Engine, 2); Assert.IsFalse(KnockOut.MobilityLostForGood(_parts, 1)); Assert.IsTrue(KnockOut.MobilityLostForGood(_parts, 0));
        }
    }
}
