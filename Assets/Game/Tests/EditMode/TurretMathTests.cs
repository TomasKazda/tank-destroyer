using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class TurretMathTests
    {
        [Test] public void Turns_the_short_way_over_zero() =>
            Assert.AreEqual(353.6f, TurretMath.StepAngle(350, 10, 36, .1f), .001f);

        [Test] public void Does_not_overshoot() => Assert.AreEqual(2, TurretMath.StepAngle(0, 2, 36, 1), .001f);

        [Test] public void Elevation_is_limited()
        {
            var spec = ScriptableObject.CreateInstance<VehicleSpec>();
            Assert.AreEqual(20, TurretMath.ClampElevation(30, spec));
            Assert.AreEqual(-8, TurretMath.ClampElevation(-15, spec));
            Object.DestroyImmediate(spec);
        }

        [Test] public void Drop_compensation_matches_ballistics() =>
            Assert.AreEqual(.347f, TurretMath.DropCompensationDeg(1000, 900), .001f);

        [Test] public void Drop_compensation_survives_unreachable_distance() =>
            Assert.AreEqual(45, TurretMath.DropCompensationDeg(1000000, 900), .001f);
    }
}
