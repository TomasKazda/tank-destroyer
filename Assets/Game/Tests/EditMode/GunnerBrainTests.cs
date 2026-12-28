using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class GunnerBrainTests
    {
        static TargetView T(int id, float distance, bool spotted = true, bool marked = false, bool fired = false, bool aiming = false, AmmoType? ammo = AmmoType.ArmorPiercing, bool first = false) =>
            new() { Id = id, Distance = distance, Spotted = spotted, Marked = marked, FiredAtUs = fired, AimingAtUs = aiming, Ammo = ammo, FirstChoice = first };

        static int? Choose(FireMode mode, params TargetView[] targets) => GunnerBrain.Choose(new List<TargetView>(targets), mode, out _);

        [Test] public void Marked_target_comes_first() =>
            Assert.AreEqual(3, Choose(FireMode.Defend, T(1, 50, aiming: true), T(2, 60, fired: true), T(3, 300, marked: true)));

        [Test] public void Target_marked_last_beats_a_nearer_marked_one_until_it_cannot_be_shot_at()
        {
            Assert.AreEqual(2, Choose(FireMode.Defend, T(1, 50, marked: true), T(2, 300, marked: true, first: true)));
            Assert.AreEqual(1, Choose(FireMode.Defend, T(1, 50, marked: true), T(2, 300, spotted: false, marked: true, first: true)));
            Assert.AreEqual(1, Choose(FireMode.Defend, T(1, 50, marked: true), T(2, 300, marked: true, first: true, ammo: null)));
        }

        [Test] public void Blocked_target_waits_for_the_ones_that_can_be_hit()
        {
            var blocked = T(1, 50, marked: true, first: true); blocked.Blocked = true;
            Assert.AreEqual(2, Choose(FireMode.Defend, blocked, T(2, 300, aiming: true))); Assert.AreEqual(1, Choose(FireMode.Defend, blocked, T(2, 300))); Assert.AreEqual(1, Choose(FireMode.FreeFire, blocked, T(2, 30)));
        }

        [Test] public void Then_who_fired_at_us() =>
            Assert.AreEqual(2, Choose(FireMode.Defend, T(1, 50, aiming: true), T(2, 60, fired: true)));

        [Test] public void Then_who_aims_at_us() =>
            Assert.AreEqual(1, Choose(FireMode.FreeFire, T(4, 20), T(1, 50, aiming: true)));

        [Test] public void Nearest_within_the_same_group() =>
            Assert.AreEqual(2, Choose(FireMode.Defend, T(1, 80, fired: true), T(2, 60, fired: true), T(3, 70, fired: true)));

        [Test] public void Hold_fire_ignores_even_marked_targets() => Assert.IsNull(Choose(FireMode.HoldFire, T(1, 50, marked: true, fired: true)));

        [Test] public void Defend_ignores_a_harmless_target() => Assert.IsNull(Choose(FireMode.Defend, T(1, 50)));

        [Test] public void Target_without_usable_ammunition_is_skipped_and_noticed()
        {
            var both = new List<TargetView> { T(1, 50, marked: true, ammo: null), T(2, 80, fired: true) };
            Assert.AreEqual(2, GunnerBrain.Choose(both, FireMode.Defend, out var lacksAmmo)); Assert.IsFalse(lacksAmmo);
            Assert.IsNull(GunnerBrain.Choose(new List<TargetView> { both[0] }, FireMode.Defend, out lacksAmmo)); Assert.IsTrue(lacksAmmo);
            Assert.IsNull(GunnerBrain.Choose(new List<TargetView> { T(3, 50, ammo: null) }, FireMode.Defend, out lacksAmmo)); Assert.IsFalse(lacksAmmo);
        }

        [Test] public void Free_fire_takes_any_spotted_target() => Assert.AreEqual(1, Choose(FireMode.FreeFire, T(1, 50)));

        [Test] public void Unspotted_target_is_never_chosen(
            [Values(FireMode.HoldFire, FireMode.Defend, FireMode.FreeFire)] FireMode mode) =>
            Assert.IsNull(Choose(mode, T(1, 50, false, true, true, true)));
    }
}
