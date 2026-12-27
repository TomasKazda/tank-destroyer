using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using static TankDestroyer.Core.VehiclePart;

namespace TankDestroyer.Tests
{
    public class FieldRepairTests
    {
        const float Dt = .1f;
        CombatRules _rules; PartsState _parts; FieldRepair _repair;
        [SetUp] public void SetUp() { _rules = ScriptableObject.CreateInstance<CombatRules>(); _parts = new PartsState(_rules); _repair = new FieldRepair(); }
        [TearDown] public void TearDown() => Object.DestroyImmediate(_rules);

        bool Run(float seconds, bool stationary = true, bool key = false)
        { var done = false; for (var i = Mathf.RoundToInt(seconds / Dt); i > 0; i--) done |= _repair.Tick(Dt, stationary, key); return done; }

        [Test] public void Track_takes_15_s_and_no_kit()
        { _parts.Damage(LeftTrack, 2); Assert.IsTrue(_repair.Start(LeftTrack, _parts, 0)); Assert.IsFalse(Run(14.8f)); Assert.IsTrue(_repair.Running); Assert.IsTrue(Run(.3f)); Assert.IsFalse(_repair.Requested); Assert.IsFalse(FieldRepair.NeedsKit(LeftTrack)); }

        [Test] public void Engine_takes_25_s_and_a_kit()
        {
            _parts.Damage(Engine, 2); Assert.IsFalse(_repair.Start(Engine, _parts, 0)); Assert.IsTrue(_repair.Start(Engine, _parts, 1));
            Assert.IsFalse(Run(24.8f)); Assert.IsTrue(Run(.3f)); Assert.IsTrue(FieldRepair.NeedsKit(Engine));
        }

        [Test] public void Only_a_disabled_part_can_be_repaired() { _parts.Damage(Engine, 1); Assert.IsFalse(_repair.Start(Engine, _parts, 2)); }

        [Test] public void Waits_for_the_tank_to_stop()
        { _parts.Damage(LeftTrack, 2); _repair.Start(LeftTrack, _parts, 0); Assert.IsFalse(Run(20, stationary: false)); Assert.IsFalse(_repair.Running); Assert.AreEqual(15, _repair.SecondsLeft, .01f); }

        [Test] public void Short_key_press_does_not_interrupt_and_half_a_second_does()
        {
            _parts.Damage(LeftTrack, 2); _repair.Start(LeftTrack, _parts, 0); Run(5); Run(.4f, key: true); Assert.IsTrue(_repair.Requested); Run(.1f); Run(.4f, key: true); Assert.IsTrue(_repair.Requested);
            Run(.1f, key: true); Assert.IsFalse(_repair.Requested); Assert.IsNull(_repair.Part);
            Assert.IsTrue(_repair.Start(LeftTrack, _parts, 0)); Assert.AreEqual(9, _repair.SecondsLeft, .3f); // what was done stays done
        }

        [Test] public void Penetration_costs_5_s_of_work_and_the_repair_goes_on()
        { _parts.Damage(LeftTrack, 2); _repair.Start(LeftTrack, _parts, 0); Run(10); _repair.OnPenetrated(); Assert.IsTrue(_repair.Requested); Assert.AreEqual(10, _repair.SecondsLeft, .15f); _repair.OnPenetrated(); _repair.OnPenetrated(); Assert.AreEqual(15, _repair.SecondsLeft, .01f); }

        [Test] public void Second_repair_of_the_same_part_starts_from_zero()
        { _parts.Damage(LeftTrack, 2); _repair.Start(LeftTrack, _parts, 0); Run(15.1f); _repair.Start(LeftTrack, _parts, 0); Assert.AreEqual(15, _repair.SecondsLeft, .01f); }

        [Test] public void Most_important_part_comes_first()
        {
            foreach (var part in new[] { Optics, TurretDrive, Cannon, Engine, RightTrack, MachineGun, VehiclePart.AmmoRack }) _parts.Damage(part, 2);
            foreach (var expected in new[] { RightTrack, Engine, Cannon, TurretDrive, Optics, MachineGun })
            { Assert.AreEqual(expected, FieldRepair.MostImportant(_parts, 2)); _parts.RepairToDamaged(expected); }
            Assert.IsNull(FieldRepair.MostImportant(_parts, 2));
        }

        [Test] public void Without_kits_only_tracks_are_offered()
        { _parts.Damage(Engine, 2); Assert.IsNull(FieldRepair.MostImportant(_parts, 0)); _parts.Damage(LeftTrack, 2); Assert.AreEqual(LeftTrack, FieldRepair.MostImportant(_parts, 0)); }
    }
}
