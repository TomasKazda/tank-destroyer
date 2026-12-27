using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class GunnerBrainTests
    {
        static TargetView T(int id, float distance, bool spotted = true, bool marked = false, bool fired = false, bool aiming = false) =>
            new() { Id = id, Distance = distance, Spotted = spotted, Marked = marked, FiredAtUs = fired, AimingAtUs = aiming };

        static int? Choose(FireMode mode, params TargetView[] targets) => GunnerBrain.Choose(new List<TargetView>(targets), mode);

        [Test] public void Marked_target_comes_first() =>
            Assert.AreEqual(3, Choose(FireMode.Defend, T(1, 50, aiming: true), T(2, 60, fired: true), T(3, 300, marked: true)));

        [Test] public void Then_who_fired_at_us() =>
            Assert.AreEqual(2, Choose(FireMode.Defend, T(1, 50, aiming: true), T(2, 60, fired: true)));

        [Test] public void Then_who_aims_at_us() =>
            Assert.AreEqual(1, Choose(FireMode.FreeFire, T(4, 20), T(1, 50, aiming: true)));

        [Test] public void Nearest_within_the_same_group() =>
            Assert.AreEqual(2, Choose(FireMode.Defend, T(1, 80, fired: true), T(2, 60, fired: true), T(3, 70, fired: true)));

        [Test] public void Hold_fire_ignores_even_marked_targets() => Assert.IsNull(Choose(FireMode.HoldFire, T(1, 50, marked: true, fired: true)));

        [Test] public void Defend_ignores_a_harmless_target() => Assert.IsNull(Choose(FireMode.Defend, T(1, 50)));

        [Test] public void Free_fire_takes_any_spotted_target() => Assert.AreEqual(1, Choose(FireMode.FreeFire, T(1, 50)));

        [Test] public void Unspotted_target_is_never_chosen(
            [Values(FireMode.HoldFire, FireMode.Defend, FireMode.FreeFire)] FireMode mode) =>
            Assert.IsNull(Choose(mode, T(1, 50, false, true, true, true)));
    }
}
