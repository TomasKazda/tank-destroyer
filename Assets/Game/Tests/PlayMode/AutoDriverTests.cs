using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class TouchCounter : MonoBehaviour
    {
        public int Touches;
        void OnCollisionEnter(Collision _) => Touches++;
    }

    public class AutoDriverTests : PlayTest
    {
        CrewStation _station; TankChassis _tank; AutoDriver _driver;
        DriveOrders Orders => _station.Orders;

        IEnumerator Player(Vector3 at = default, float yaw = 0, CrewRole role = CrewRole.Gunner)
        {
            _station = SpawnPlayer(at, yaw); _tank = _station.GetComponent<TankChassis>(); _driver = _station.GetComponent<AutoDriver>();
            _station.SwitchTo(role);
            yield return Seconds(1);
        }

        void SmallGround() => Box("Ground", new Vector3(0, -.5f, 0), new Vector3(300, 1, 300));
        bool Near(Vector3 p, float d = 4.2f) => Flat(_tank.transform.position, p) < d;

        [UnityTest] public IEnumerator Drives_route_around_wall()
        {
            SmallGround(); var wall = Box("Wall", new Vector3(0, 1.5f, 30), new Vector3(40, 3, 1)).AddComponent<TouchCounter>();
            BuildNavMesh(); yield return Player();
            var goal = new Vector3(0, 0, 60);
            Assert.IsTrue(_driver.TryAddWaypoint(goal));
            yield return Until(() => Orders.LastEnd == OrderEndReason.Completed, 60, "arrival behind the wall");
            Assert.IsTrue(Near(goal)); Assert.IsTrue(_tank.Stationary); Assert.AreEqual(0, wall.Touches);
        }

        [UnityTest] public IEnumerator Passes_a_post_and_a_wall_end_without_touching()
        {
            SmallGround(); var post = Box("Post", new Vector3(6, 1, 50), new Vector3(.3f, 2, .3f)).AddComponent<TouchCounter>();
            var wall = Box("Wall", new Vector3(40, 1.5f, 40), new Vector3(60, 3, 1)).AddComponent<TouchCounter>();
            BuildNavMesh(); yield return Player(new Vector3(-29, 0, 28), 340);
            _driver.TryAddWaypoint(new Vector3(60, 0, 80)); _driver.TryAddWaypoint(new Vector3(100, 0, -20));
            yield return Until(() => Orders.Kind == DriveOrderKind.None, 90, "end of the route");
            Assert.AreEqual(OrderEndReason.Completed, Orders.LastEnd); Assert.AreEqual(0, post.Touches); Assert.AreEqual(0, wall.Touches);
        }

        [UnityTest] public IEnumerator Visits_waypoints_in_order()
        {
            SmallGround(); BuildNavMesh(); yield return Player();
            Vector3 a = new(40, 0, 40), b = new(40, 0, -20);
            Assert.IsTrue(_driver.TryAddWaypoint(a)); Assert.IsTrue(_driver.TryAddWaypoint(b));
            yield return Until(() => Orders.Route.Count == 1, 40, "first waypoint"); Assert.IsTrue(Near(a, 6));
            yield return Until(() => Orders.Kind == DriveOrderKind.None, 40, "second waypoint"); Assert.IsTrue(Near(b, 6));
        }

        [UnityTest] public IEnumerator Level_1_driver_stays_at_65_percent()
        {
            SmallGround(); BuildNavMesh(); yield return Player(new Vector3(0, 0, -120));
            _driver.TryAddWaypoint(new Vector3(0, 0, 120));
            var top = 0f;
            for (var i = 0; i < 700; i++) { yield return new WaitForFixedUpdate(); top = Mathf.Max(top, _tank.SpeedKmh); }
            Assert.AreEqual(55 * .75f * .65f, top, 2);
        }

        [UnityTest] public IEnumerator Waypoint_inside_building_snaps_or_is_refused()
        {
            SmallGround();
            Box("House", new Vector3(50, 3, 0), new Vector3(12, 6, 12)); Box("Factory", new Vector3(-80, 3, 0), new Vector3(60, 6, 60));
            BuildNavMesh(); yield return Player();
            Assert.IsTrue(_driver.TryAddWaypoint(new Vector3(50, 6, 0)));
            var snapped = Orders.Route[0]; Assert.Less(Flat(snapped, new Vector3(50, 0, 0)), 15); Assert.Less(snapped.y, 1);
            Assert.IsFalse(_driver.TryAddWaypoint(new Vector3(-80, 6, 0)));
            Assert.AreEqual(1, Orders.Route.Count);
        }

        [UnityTest] public IEnumerator Last_direction_stops_before_wall()
        {
            SmallGround(); Box("Wall", new Vector3(0, 1.5f, 60), new Vector3(40, 3, 1)); BuildNavMesh(); yield return Player();
            Orders.LeaveDriverSeat(Vector3.forward, 1);
            yield return Seconds(4); Assert.Greater(_tank.SpeedKmh, 15);
            yield return Until(() => _tank.Stationary, 20, "stop before the wall"); yield return Seconds(1);
            var gap = 59.5f - (_tank.transform.position.z + 3.5f);
            Assert.That(gap, Is.InRange(2f, 8f)); Assert.IsNull(Orders.LastDirection);
        }

        [UnityTest] public IEnumerator Last_direction_stops_before_a_thin_post([Values(.85f, -.9f, 1.6f)] float x)
        {
            SmallGround(); var post = Box("Post", new Vector3(x, 1, 60), new Vector3(.3f, 2, .3f)).AddComponent<TouchCounter>(); yield return Player();
            Orders.LeaveDriverSeat(Vector3.forward, 1); yield return Seconds(4);
            yield return Until(() => _tank.Stationary, 20, "stop before the post"); yield return Seconds(1);
            Assert.AreEqual(0, post.Touches); Assert.Greater(_tank.transform.position.z, 45); Assert.AreEqual(OrderEndReason.ObstacleAhead, Orders.LastEnd);
        }

        [UnityTest] public IEnumerator Last_direction_stops_before_the_end_of_the_ground()
        {
            SmallGround(); yield return Player(new Vector3(0, 0, 90)); Orders.LeaveDriverSeat(Vector3.forward, 1); yield return Seconds(20);
            Assert.IsTrue(_tank.Stationary); Assert.Greater(_tank.transform.position.y, -.5f); Assert.Greater(_tank.transform.position.z, 130);
        }

        [UnityTest] public IEnumerator Starting_the_engine_never_sends_the_tank_off()
        {
            SmallGround(); yield return Player(); Orders.LeaveDriverSeat(Vector3.forward, 1); yield return Seconds(3);
            _tank.Engine.Toggle(); yield return Seconds(4); Assert.IsTrue(_tank.Stationary);
            _tank.Engine.Toggle(); yield return Seconds(3); Assert.IsTrue(_tank.Stationary); Assert.IsNull(Orders.LastDirection);
        }

        [UnityTest] public IEnumerator Follow_without_a_way_gives_up_instead_of_driving_blindly()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(100, 1, 200)); Box("Island", new Vector3(140, -.5f, 0), new Vector3(60, 1, 200)); BuildNavMesh();
            yield return Player(new Vector3(20, 0, 0));
            var target = Box("Target", new Vector3(140, 1.25f, 0), Vector3.one * 3).AddComponent<RangeTarget>(); yield return Seconds(.5f);
            Orders.Follow(target.Id); yield return Seconds(3);
            Assert.AreEqual(OrderEndReason.Blocked, Orders.LastEnd); Assert.Less(_tank.transform.position.x, 25);
        }

        [UnityTest] public IEnumerator Last_direction_climbs_a_ramp()
        {
            SmallGround(); Box("Ramp", new Vector3(0, 2.2f, 40), new Vector3(12, 1, 20), Quaternion.Euler(-15, 0, 0)); yield return Player();
            Orders.LeaveDriverSeat(Vector3.forward, 1);
            yield return Until(() => _tank.transform.position.y > 3, 20, "drive up the ramp");
        }

        [UnityTest] public IEnumerator Blocked_driver_gives_up_after_5_s()
        {
            SmallGround(); BuildNavMesh(); Box("Surprise", new Vector3(0, 1.5f, 25), new Vector3(60, 3, 2)); yield return Player();
            _driver.TryAddWaypoint(new Vector3(0, 0, 60));
            yield return Until(() => Orders.LastEnd == OrderEndReason.Blocked, 20, "give up"); yield return Seconds(2);
            Assert.IsTrue(_tank.Stationary);
        }

        [UnityTest] public IEnumerator Swaying_on_the_spot_is_being_stuck_too()
        {
            SmallGround(); BuildNavMesh(); yield return Player(); _driver.TryAddWaypoint(new Vector3(0, 0, 60)); var body = _tank.GetComponent<Rigidbody>(); body.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            for (var t = 0f; t < 25 && Orders.LastEnd != OrderEndReason.Blocked; t += Dt) { body.angularVelocity = new Vector3(0, t % 2 < 1 ? .2f : -.2f, 0); yield return new WaitForFixedUpdate(); }
            Assert.AreEqual(OrderEndReason.Blocked, Orders.LastEnd);
        }

        [UnityTest] public IEnumerator New_order_gets_its_whole_time([Values(true, false)] bool route)
        {
            SmallGround(); BuildNavMesh(); yield return Player(); var target = Box("Target", new Vector3(0, 1.25f, -90), Vector3.one * 3).AddComponent<RangeTarget>(); _driver.TryAddWaypoint(new Vector3(0, 0, 60)); var body = _tank.GetComponent<Rigidbody>(); body.constraints = RigidbodyConstraints.FreezePositionX | RigidbodyConstraints.FreezePositionZ;
            for (var t = 0f; t < 13; t += Dt) { body.angularVelocity = new Vector3(0, t % 2 < 1 ? .2f : -.2f, 0); yield return new WaitForFixedUpdate(); }
            Assert.AreEqual(OrderEndReason.None, Orders.LastEnd); if (route) Assert.IsTrue(_driver.TryRedirect(new Vector3(0, 0, -60))); else Orders.Follow(target.Id);
            for (var t = 0f; t < 6; t += Dt) { body.angularVelocity = new Vector3(0, t % 2 < 1 ? .2f : -.2f, 0); yield return new WaitForFixedUpdate(); }
            Assert.AreNotEqual(OrderEndReason.Blocked, Orders.LastEnd);
        }

        [UnityTest] public IEnumerator Turning_round_at_the_start_is_not_being_stuck()
        { SmallGround(); BuildNavMesh(); yield return Player(); var goal = new Vector3(0, 0, -60); _driver.TryAddWaypoint(goal); yield return Until(() => Orders.LastEnd != OrderEndReason.None, 60, "arrival"); Assert.AreEqual(OrderEndReason.Completed, Orders.LastEnd); }

        [UnityTest] public IEnumerator Hold_pauses_and_resumes_route()
        {
            SmallGround(); BuildNavMesh(); yield return Player(); var goal = new Vector3(0, 0, 70); _driver.TryAddWaypoint(goal);
            yield return Seconds(4); Orders.ToggleHold(); yield return Seconds(3);
            Assert.IsTrue(_tank.Stationary); Assert.IsFalse(Near(goal)); Assert.AreEqual(ChassisSource.HoldPosition, _station.GetComponent<TankCrew>().Source);
            Orders.ToggleHold(); yield return Until(() => Near(goal), 40, "resumed route");
        }

        [UnityTest] public IEnumerator Engine_off_keeps_route_waiting()
        {
            SmallGround(); BuildNavMesh(); yield return Player(); var goal = new Vector3(0, 0, 50);
            _tank.Engine.Toggle(); _driver.TryAddWaypoint(goal); yield return Seconds(8);
            Assert.IsFalse(_tank.Engine.IsOn); Assert.Less(Flat(_tank.transform.position, Vector3.zero), .5f); Assert.AreEqual(DriveOrderKind.Route, Orders.Kind);
            _tank.Engine.Toggle(); yield return Until(() => Near(goal), 40, "route after engine start");
        }

        [UnityTest] public IEnumerator Player_sitting_down_pauses_route_and_leaving_resumes_it()
        {
            SmallGround(); BuildNavMesh(); yield return Player(); var goal = new Vector3(0, 0, 80); _driver.TryAddWaypoint(goal);
            yield return Seconds(3); _station.SwitchTo(CrewRole.Driver); yield return Seconds(6);
            Assert.IsTrue(_tank.Stationary); Assert.AreEqual(DriveOrderKind.Route, Orders.Kind);
            _station.SwitchTo(CrewRole.Navigator); yield return Until(() => Near(goal), 40, "resumed route");
        }

        [UnityTest] public IEnumerator Turns_front_to_threat_when_hit_standing()
        {
            SmallGround(); BuildNavMesh(); yield return Player();
            var crew = _station.GetComponent<TankCrew>(); crew.ReportIncomingShot(5, new Vector3(100, 1, 0));
            yield return Until(() => Vector3.Angle(_tank.transform.forward, Vector3.right) < 10, 8, "front to the threat");
        }

        [UnityTest] public IEnumerator Turning_the_front_gives_up_against_a_wall()
        {
            SmallGround(); foreach (var side in new[] { -1, 1 }) Box("Wall", new Vector3(side * 2.6f, 1.5f, 0), new Vector3(1, 3, 40));
            yield return Player(); var crew = _station.GetComponent<TankCrew>();
            for (var i = 0; i < 9; i++) { crew.ReportIncomingShot(5, new Vector3(100, 1, 0)); yield return Seconds(1); }
            Assert.AreEqual(ChassisSource.DefensiveTurn, crew.Source); Assert.AreEqual(0, _tank.Input.Steer);
        }

        [UnityTest] public IEnumerator Does_not_turn_to_threat_with_engine_off_or_on_hold()
        {
            SmallGround(); BuildNavMesh(); yield return Player(); var crew = _station.GetComponent<TankCrew>();
            Orders.ToggleHold(); crew.ReportIncomingShot(5, new Vector3(100, 1, 0)); yield return Seconds(4);
            Orders.ToggleHold(); _tank.Engine.Toggle(); crew.ReportIncomingShot(5, new Vector3(100, 1, 0)); yield return Seconds(4);
            Assert.Less(Vector3.Angle(_tank.transform.forward, Vector3.forward), 1); Assert.IsFalse(_tank.Engine.IsOn);
        }
    }
}
