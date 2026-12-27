using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class TrackPathTests
    {
        static Vector3[] Circles(float thirdWheelLift = 0) // x forward, y up, z radius
        {
            var c = new Vector3[9];
            c[0] = new Vector3(3.12f, .78f, .25f); c[1] = new Vector3(-3.12f, .78f, .25f);
            for (var i = 0; i < 7; i++) c[i + 2] = new Vector3(2.7f - i * .9f, .35f + (i == 2 ? thirdWheelLift : 0), .35f);
            return c;
        }

        [Test] public void Belt_is_closed_and_as_long_as_the_model()
        {
            var path = new TrackPath(); path.Build(Circles());
            Assert.AreEqual(14.59f, path.Length, .1f);
            Assert.Less(Vector2.Distance(path.At(0).point, path.At(path.Length).point), .001f);
        }

        [Test] public void Links_follow_each_other_without_gaps()
        {
            var path = new TrackPath(); path.Build(Circles()); var step = path.Length / 101;
            for (var i = 0; i < 101; i++) Assert.That(Vector2.Distance(path.At(i * step).point, path.At((i + 1) * step).point), Is.InRange(step * .93f, step * 1.001f));
        }

        [Test] public void Belt_starts_in_front_and_climbs()
        {
            var path = new TrackPath(); path.Build(Circles()); var (point, along) = path.At(.02f);
            Assert.AreEqual(3.37f, point.x, .02f); Assert.Greater(along.y, .9f);
        }

        [Test] public void Belt_lies_under_every_wheel([Values(0f, .08f, -.08f)] float lift)
        {
            var circles = Circles(lift); var path = new TrackPath(); path.Build(circles);
            foreach (var wheel in circles[2..])
            {
                var gap = float.MaxValue;
                for (var d = 0f; d < path.Length; d += .01f) if (path.At(d).point.y < .5f) gap = Mathf.Min(gap, Vector2.Distance(path.At(d).point, new Vector2(wheel.x, wheel.y - wheel.z)));
                Assert.Less(gap, .02f);
            }
        }
    }
}
