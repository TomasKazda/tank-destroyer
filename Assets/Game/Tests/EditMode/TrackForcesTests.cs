using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class TrackForcesTests
    {
        VehicleSpec _spec;

        [SetUp] public void SetUp() => _spec = ScriptableObject.CreateInstance<VehicleSpec>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_spec);

        (float left, float right) Forces(DriveInput input, float kmh = 0, float yaw = 0, float power = 1) =>
            TrackForces.Compute(input, kmh, yaw, _spec, power, 1);

        [Test] public void Full_throttle_drives_both_tracks_equally()
        {
            var f = Forces(new DriveInput { Throttle = 1 });
            Assert.Greater(f.left, 0); Assert.AreEqual(f.left, f.right);
            Assert.AreEqual(_spec.DriveForceN, f.left + f.right, 1);
        }

        [Test] public void Pivot_drives_tracks_in_opposite_directions()
        {
            var f = Forces(new DriveInput { Steer = 1 });
            Assert.Greater(f.left, 0); Assert.Less(f.right, 0);
        }

        [Test] public void No_drive_force_above_speed_limit()
        {
            var f = Forces(new DriveInput { Throttle = 1 }, 56);
            Assert.LessOrEqual(f.left + f.right, 0);
        }

        [Test] public void Zero_power_gives_no_drive_force()
        {
            var f = Forces(new DriveInput { Throttle = 1, Steer = 1 }, power: 0);
            Assert.AreEqual(0, f.left, .01f); Assert.AreEqual(0, f.right, .01f);
        }

        [Test] public void Brake_opposes_motion()
        {
            var f = Forces(new DriveInput { Throttle = 1, Brake = true }, 20);
            Assert.Less(f.left, 0); Assert.Less(f.right, 0);
            f = Forces(new DriveInput { Brake = true }, -20);
            Assert.Greater(f.left, 0); Assert.Greater(f.right, 0);
        }

        [Test] public void Steering_stops_pushing_at_pivot_rate()
        {
            var f = Forces(new DriveInput { Steer = 1 }, yaw: _spec.PivotDegPerSec);
            Assert.AreEqual(0, f.left - f.right, 1);
        }
    }
}
