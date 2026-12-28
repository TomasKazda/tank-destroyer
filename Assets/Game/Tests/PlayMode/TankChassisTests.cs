using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class TankChassisTests : PlayTest
    {
        static readonly Quaternion Slope20 = Quaternion.Euler(-20, 0, 0); // rises towards +Z

        [UnityTest] public IEnumerator Settles_within_3_s()
        {
            Ground(); var tank = SpawnTank(); yield return Seconds(3);
            Assert.AreEqual(14, tank.GroundedWheels); Assert.Less(Mathf.Abs(tank.SpeedKmh), .1f);
            Assert.AreEqual(0, tank.transform.position.y, .05f);
        }

        [UnityTest] public IEnumerator Reaches_35_kmh_in_10_s()
        {
            Ground(); var tank = SpawnTank(); yield return Seconds(1);
            tank.Input = new DriveInput { Throttle = 1 }; yield return Seconds(10);
            Assert.GreaterOrEqual(tank.SpeedKmh, 35);
        }

        [UnityTest] public IEnumerator Never_exceeds_mode_limit()
        {
            Ground(); var tank = SpawnTank(); yield return Seconds(1);
            tank.Input = new DriveInput { Throttle = 1 };
            var top = 0f;
            for (var i = 0; i < 1000; i++) { yield return new WaitForFixedUpdate(); top = Mathf.Max(top, tank.SpeedKmh); }
            Assert.LessOrEqual(top, .75f * 55 + 1);
        }

        [UnityTest] public IEnumerator Pivots_90_deg_within_6_s()
        {
            Ground(); var tank = SpawnTank(); yield return Seconds(1);
            var start = tank.transform.position;
            tank.Input = new DriveInput { Steer = 1 };
            yield return Until(() => Vector3.SignedAngle(Vector3.forward, tank.transform.forward, Vector3.up) >= 90, 6, "turn right by 90 deg");
            Assert.Less(Flat(start, tank.transform.position), 1.5f);
        }

        [UnityTest] public IEnumerator Stops_turning_when_steering_is_released()
        {
            Ground(); var tank = SpawnTank(); yield return Seconds(1);
            tank.Input = new DriveInput { Steer = 1 }; yield return Seconds(2);
            tank.Input = default; yield return Seconds(1);
            var yaw = tank.transform.eulerAngles.y; yield return Seconds(1);
            Assert.AreEqual(0, Mathf.DeltaAngle(yaw, tank.transform.eulerAngles.y), .5f);
        }

        [UnityTest] public IEnumerator Holds_on_20_deg_slope()
        {
            Box("Slope", Vector3.zero, new Vector3(60, 1, 200), Slope20);
            var tank = SpawnTank(new Vector3(0, .6f, 0)); tank.transform.rotation = Slope20; yield return Seconds(3);
            var start = tank.transform.position; yield return Seconds(5);
            Assert.Less(Vector3.Distance(start, tank.transform.position), .3f);
        }

        [UnityTest] public IEnumerator Climbs_20_deg_slope()
        {
            Box("Slope", Vector3.zero, new Vector3(60, 1, 200), Slope20);
            var tank = SpawnTank(new Vector3(0, .6f, 0)); tank.transform.rotation = Slope20; yield return Seconds(2);
            var y = tank.transform.position.y;
            tank.Input = new DriveInput { Throttle = 1 };
            yield return Until(() => tank.transform.position.y - y >= 3, 15, "climb 3 m");
        }

        [UnityTest] public IEnumerator Engine_off_ignores_throttle()
        {
            Ground(); var tank = SpawnTank(engineOn: false); yield return Seconds(2);
            var start = tank.transform.position;
            tank.Input = new DriveInput { Throttle = 1, Steer = 1 }; yield return Seconds(3);
            Assert.Less(Flat(start, tank.transform.position), .1f);
            Assert.AreEqual(0, Mathf.DeltaAngle(0, tank.transform.eulerAngles.y), .5f);
        }

        [UnityTest] public IEnumerator Electric_drive_turns_with_engine_off()
        {
            Ground(); var tank = SpawnTank(engineOn: false); tank.ElectricDrive = true; yield return Seconds(2);
            var start = tank.transform.position;
            tank.Input = new DriveInput { Throttle = 1, Steer = 1 }; yield return Seconds(3);
            Assert.That(tank.transform.eulerAngles.y, Is.InRange(15f, 21f));
            Assert.Less(Flat(start, tank.transform.position), .3f);
        }

        [UnityTest] public IEnumerator Brake_stops_from_top_speed_within_20_m()
        {
            Ground(); var tank = SpawnTank(); yield return Seconds(1);
            tank.Input = new DriveInput { Throttle = 1 }; yield return Seconds(8);
            var start = tank.transform.position;
            tank.Input = new DriveInput { Brake = true };
            yield return Until(() => tank.Stationary, 6, "standstill");
            Assert.Less(Flat(start, tank.transform.position), 20);
        }

        [UnityTest] public IEnumerator Slides_down_a_slope_too_steep_for_the_tracks([Values(0, 90)] int heading)
        {
            var slope = Quaternion.Euler(50, 0, 0); Box("Slope", Vector3.zero, new Vector3(200, 1, 400), slope);
            var tank = SpawnTank(); var body = tank.GetComponent<Rigidbody>();
            tank.transform.SetPositionAndRotation(slope * new Vector3(0, .55f, -100), slope * Quaternion.Euler(0, heading, 0));
            body.position = tank.transform.position; body.rotation = tank.transform.rotation; yield return Seconds(2);
            Assert.Greater(body.linearVelocity.magnitude, 5);
        }

        /// <summary>Drives across a slope and adds up how far the tank slips sideways.</summary>
        IEnumerator Slip(float slopeDeg, bool power, bool brake)
        {
            var slope = Quaternion.Euler(0, 0, slopeDeg); Box("Slope", Vector3.zero, new Vector3(200, 1, 600), slope);
            var tank = SpawnTank(); var body = tank.GetComponent<Rigidbody>();
            tank.transform.SetPositionAndRotation(slope * new Vector3(0, .55f, -250), slope);
            body.position = tank.transform.position; body.rotation = slope; yield return Seconds(2);
            if (power) tank.Engine.ShiftMode(1);
            var slip = 0f; tank.Input = new DriveInput { Throttle = 1 };
            for (var i = 0; i < 400; i++) { yield return new WaitForFixedUpdate(); if (!brake) Add(); }
            if (brake)
            {
                tank.Input = new DriveInput { Brake = true };
                for (var i = 0; i < 250; i++) { yield return new WaitForFixedUpdate(); Add(); }
                Assert.IsTrue(tank.Stationary);
            }
            Assert.Less(slip, .5f, "metres sideways");
            void Add() => slip += Mathf.Abs(Vector3.Dot(body.linearVelocity, tank.transform.right)) * Dt;
        }

        [UnityTest] public IEnumerator Brakes_across_a_20_deg_slope_without_slipping() => Slip(20, false, true);
        [UnityTest] public IEnumerator Accelerates_across_a_15_deg_slope_without_slipping() => Slip(15, true, false);

        [UnityTest] public IEnumerator Parked_over_a_ditch_on_a_slope_stays_put()
        {
            var slope = Quaternion.Euler(20, 0, 0);
            foreach (var z in new[] { -11.3f, 11.3f }) Box("Slope", slope * new Vector3(0, 0, z), new Vector3(60, 1, 20), slope);
            var tank = SpawnTank(); var body = tank.GetComponent<Rigidbody>();
            tank.transform.SetPositionAndRotation(slope * new Vector3(0, .55f, 0), slope);
            body.position = tank.transform.position; body.rotation = slope; yield return Seconds(4);
            Assert.That(tank.GroundedWheels, Is.InRange(6, 12), "some wheels must hang");
            var start = body.position; yield return Seconds(10);
            Assert.Less(Vector3.Distance(start, body.position), .1f);
        }

        [UnityTest] public IEnumerator Falls_5_m_with_weight()
        {
            Ground(); var tank = SpawnTank(new Vector3(0, 5, 0)); var steps = 0;
            while (tank.GroundedWheels == 0 && steps++ < 100) yield return new WaitForFixedUpdate();
            Assert.That(steps * Dt, Is.InRange(.7f, .85f));
        }

        [UnityTest] public IEnumerator Survives_ramp_jump()
        {
            Ground(); Box("Ramp", new Vector3(0, .9f, 50), new Vector3(10, 1, 20), Quaternion.Euler(-10, 0, 0));
            var tank = SpawnTank(); yield return Seconds(1);
            tank.Engine.ShiftMode(1); tank.Input = new DriveInput { Throttle = 1 };
            yield return Until(() => tank.transform.position.z > 62, 20, "clear the ramp");
            tank.Input = default; yield return Seconds(5);
            Assert.Greater(tank.transform.up.y, .7f);
        }

        [UnityTest] public IEnumerator Tank_stops_when_the_engine_gives_up_at_speed([Values(false, true)] bool electricDrive, [Values(false, true)] bool brakes, [Values(false, true)] bool switchedOff)
        {
            Ground(); var tank = SpawnTank(); tank.ElectricDrive = electricDrive; yield return Seconds(1); tank.Input = new DriveInput { Throttle = 1 }; yield return Until(() => tank.SpeedKmh > 35, 30, "speed");
            if (switchedOff) tank.Engine.Toggle(); else tank.PowerFactor = 0; tank.Input = new DriveInput { Brake = brakes, Throttle = brakes ? 0 : 1 }; yield return Until(() => tank.Stationary, brakes ? 4 : 15, "standing"); yield return Seconds(1); Assert.IsTrue(tank.Stationary);
        }

        [UnityTest] public IEnumerator Electric_drive_still_turns_a_standing_tank()
        { Ground(); var tank = SpawnTank(engineOn: false); tank.ElectricDrive = true; yield return Seconds(1); tank.Input = new DriveInput { Steer = 1 }; yield return Seconds(5); Assert.That(tank.transform.eulerAngles.y, Is.InRange(20f, 32f)); Assert.Less(tank.transform.position.magnitude, .5f); }
    }
}
