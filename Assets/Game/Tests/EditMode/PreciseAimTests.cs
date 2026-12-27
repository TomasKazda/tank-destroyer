using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class PreciseAimTests
    {
        const float Dt = .1f;
        static void Run(PreciseAim aim, float seconds, int? target) { for (var i = Mathf.RoundToInt(seconds / Dt); i > 0; i--) aim.Tick(Dt, target); }

        [Test] public void Needs_1_5_s_in_the_centre() { var a = new PreciseAim(); Run(a, 1.4f, 7); Assert.IsFalse(a.Has(7)); Run(a, .1f, 7); Assert.IsTrue(a.Has(7)); Assert.IsFalse(a.Has(8)); }
        [Test] public void Leaving_the_centre_starts_again() { var a = new PreciseAim(); Run(a, 1, 7); Run(a, .1f, null); Run(a, 1, 7); Assert.IsFalse(a.Has(7)); Run(a, .1f, 8); Run(a, 1, 7); Assert.IsFalse(a.Has(7)); }
        [Test] public void Lasts_20_s_after_leaving()
        {
            var a = new PreciseAim(); Run(a, 30, 7); Assert.AreEqual(20, a.SecondsLeft(7), .01f); Run(a, 19.8f, null); Assert.IsTrue(a.Has(7)); Run(a, .3f, null); Assert.IsFalse(a.Has(7)); Assert.AreEqual(0, a.SecondsLeft(7));
        }
        [Test] public void A_glance_renews_it_and_two_targets_can_be_held() { var a = new PreciseAim(); Run(a, 2, 7); Run(a, 2, 8); Assert.IsTrue(a.Has(7) && a.Has(8)); Run(a, 10, null); Run(a, .1f, 7); Assert.AreEqual(20, a.SecondsLeft(7), .01f); Assert.Less(a.SecondsLeft(8), 11); }
        [Test] public void Forgotten_target_is_gone() { var a = new PreciseAim(); Run(a, 2, 7); a.Forget(7); Assert.IsFalse(a.Has(7)); a.Forget(99); }

        [Test] public void Losing_the_last_target_leaves_the_other_one()
        { var a = new PreciseAim(); Run(a, 2, 7); Run(a, 2, 8); Assert.AreEqual(8, a.Last); a.Forget(8); Assert.AreEqual(7, a.Last); a.Forget(7); Assert.IsNull(a.Last); }

        [Test] public void Magnification_is_real()
        {
            Assert.AreEqual(40, Magnifier.FieldOfView(1), .01f); Assert.AreEqual(Mathf.Tan(20 * Mathf.Deg2Rad) / 16, Mathf.Tan(Magnifier.FieldOfView(16) / 2 * Mathf.Deg2Rad), 1e-5f);
            CollectionAssert.AreEqual(new[] { 1, 2 }, Magnifier.Gunner(0)); CollectionAssert.AreEqual(new[] { 1, 2, 4 }, Magnifier.Gunner(1)); CollectionAssert.AreEqual(new[] { 1, 2, 4, 8 }, Magnifier.Gunner(2)); CollectionAssert.AreEqual(new[] { 1, 2, 4, 8 }, Magnifier.Gunner(9)); CollectionAssert.AreEqual(new[] { 1, 2, 4, 8, 16 }, Magnifier.Periscope);
        }
    }
}
