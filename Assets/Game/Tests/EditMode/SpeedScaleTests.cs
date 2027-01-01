using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class SpeedScaleTests
    {
        VehicleSpec _spec;
        [SetUp] public void SetUp() => _spec = ScriptableObject.CreateInstance<VehicleSpec>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_spec);

        SpeedScale Of(DriveMode mode = DriveMode.Normal, float damage = 1, float driver = 1, float kg = 45000, float boost = 1) => SpeedScale.Of(_spec, kg, boost, mode, damage, driver);

        [TestCase(45000, 19.25f, 41.25f, 55f, 60f)] [TestCase(60000, 16.67f, 35.72f, 47.63f, 50f)] [TestCase(20000, 22.14f, 47.44f, 63.25f, 70f)]
        public void Marks_follow_the_weight(float kg, float quiet, float normal, float power, float end)
        { var s = Of(kg: kg); Assert.AreEqual(quiet, s.Quiet, .05f); Assert.AreEqual(normal, s.Normal, .05f); Assert.AreEqual(power, s.Power, .05f); Assert.AreEqual(end, s.End); }

        [Test] public void Marks_do_not_move_with_the_mode()
        { foreach (var (mode, limit) in new[] { (DriveMode.Quiet, 19.25f), (DriveMode.Normal, 41.25f), (DriveMode.Power, 55f) }) { var s = Of(mode); Assert.AreEqual(limit, s.Limit, .05f); Assert.AreEqual(19.25f, s.Quiet, .05f); Assert.AreEqual(55, s.Power, .05f); Assert.AreEqual(60, s.End); } }

        [Test] public void Stronger_engine_moves_the_marks() { var s = Of(boost: 1.25f); Assert.AreEqual(61.49f, s.Power, .05f); Assert.AreEqual(70, s.End); }
        [Test] public void Damaged_track_halves_the_limit() { var s = Of(damage: .5f); Assert.AreEqual(41.25f, s.Limit, .05f); Assert.AreEqual(20.63f, s.Damaged, .05f); Assert.AreEqual(20.63f, s.Reach, .05f); }
        [Test] public void Lost_track_leaves_nothing() { var s = Of(damage: 0); Assert.AreEqual(0, s.Damaged); Assert.AreEqual(0, s.Reach); Assert.AreEqual(60, s.End); }
        [Test] public void Untrained_driver_reaches_less() { var s = Of(driver: .65f); Assert.AreEqual(26.81f, s.Reach, .05f); Assert.AreEqual(41.25f, s.Damaged, .05f); }
        [Test] public void Needle_stops_at_the_end() { var s = Of(); Assert.AreEqual(1, s.Share(80)); Assert.AreEqual(1 / 3f, s.Share(-20), .001f); Assert.AreEqual(0, s.Share(0)); Assert.AreEqual(0, default(SpeedScale).Share(10)); }
    }
}
