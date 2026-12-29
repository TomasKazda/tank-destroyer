using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class RouteFollowerTests
    {
        static DriveInput Steer(Vector3 corner, float kmh = 0, bool last = false) =>
            RouteFollower.Steer(Vector3.zero, Vector3.forward, kmh, corner, last, 41);

        [Test] public void Corner_straight_ahead_means_full_throttle()
        { var d = Steer(new Vector3(0, 0, 50)); Assert.Greater(d.Throttle, .9f); Assert.Less(Mathf.Abs(d.Steer), .05f); }

        [Test] public void Corner_to_the_right_means_turn_on_the_spot()
        { var d = Steer(new Vector3(50, 0, 0)); Assert.AreEqual(0, d.Throttle); Assert.AreEqual(1, d.Steer); }

        [Test] public void Corner_to_the_left_turns_left() => Assert.AreEqual(-1, Steer(new Vector3(-50, 0, 0)).Steer);

        [Test] public void Height_difference_is_ignored()
        { var d = Steer(new Vector3(0, 20, 50)); Assert.Greater(d.Throttle, .9f); Assert.AreEqual(0, d.Steer, .01f); }

        [Test] public void Brakes_before_the_last_point() => Assert.IsTrue(Steer(new Vector3(0, 0, 8), 40, true).Brake);

        [Test] public void Does_not_brake_for_a_corner_passed_through() => Assert.IsFalse(Steer(new Vector3(0, 0, 8), 40).Brake);

        [Test] public void Stops_within_4_m_of_the_last_point()
        { var d = Steer(new Vector3(0, 0, 3.9f), 0, true); Assert.IsTrue(d.Brake); Assert.AreEqual(0, d.Throttle); Assert.AreEqual(0, d.Steer); }

        [Test] public void Vehicle_that_cannot_move_brakes_instead_of_dividing_by_its_speed()
        { var d = RouteFollower.Steer(Vector3.zero, Vector3.forward, 0, new Vector3(0, 0, 50), false, 0); Assert.AreEqual(0, d.Throttle); Assert.IsTrue(d.Brake); }

        [Test] public void Watch_reports_a_stuck_tank_after_5_s()
        {
            var watch = new ProgressWatch(); var stuck = false; var t = 0f;
            while (!stuck && t < 10) { t += .02f; stuck = watch.Tick(.02f, new Vector3(0, 0, .1f * Mathf.Sin(t)), true); }
            Assert.AreEqual(5, t, .1f);
        }

        [Test] public void Watch_ignores_a_tank_that_moves_or_does_not_want_to()
        {
            var watch = new ProgressWatch();
            for (var t = 0f; t < 20; t += .02f) Assert.IsFalse(watch.Tick(.02f, new Vector3(0, 0, t), true));
            for (var t = 0f; t < 20; t += .02f) Assert.IsFalse(watch.Tick(.02f, Vector3.zero, false));
        }

        [TestCase(1, .65f)] [TestCase(2, .78f)] [TestCase(3, .9f)] [TestCase(0, .65f)] [TestCase(4, .9f)]
        public void Driver_skill_by_level(int level, float expected)
        {
            var skills = ScriptableObject.CreateInstance<CrewSkills>();
            Assert.AreEqual(expected, CrewSkills.At(skills.DriverSpeed, level));
            Object.DestroyImmediate(skills);
        }
    }
}
