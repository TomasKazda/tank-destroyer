using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class DriveOrdersTests
    {
        DriveOrders _orders;
        static readonly Vector3 A = new(10, 0, 0), B = new(20, 0, 5);

        [SetUp] public void SetUp() => _orders = new DriveOrders();

        [Test] public void Order_given_while_driving_is_not_cancelled_at_once()
        {
            var orders = new DriveOrders();
            for (var i = 0; i < 100; i++) orders.ReportManualDrive(.02f, true);
            orders.Follow(3); orders.ReportManualDrive(.02f, true);
            Assert.AreEqual(DriveOrderKind.Follow, orders.Kind);
        }

        [Test] public void Stopping_for_an_obstacle_leaves_a_reason_every_time()
        {
            var orders = new DriveOrders(); orders.LeaveDriverSeat(Vector3.forward, 1); var before = orders.EndCount;
            orders.EndLastDirection(); Assert.IsNull(orders.LastDirection); Assert.AreEqual(OrderEndReason.ObstacleAhead, orders.LastEnd);
            orders.LeaveDriverSeat(Vector3.forward, 1); orders.EndLastDirection(); Assert.AreEqual(before + 2, orders.EndCount);
        }

        [Test] public void Remembers_what_kind_of_order_ended()
        {
            var orders = new DriveOrders();
            orders.Follow(3); orders.End(OrderEndReason.TargetLost); Assert.AreEqual(DriveOrderKind.Follow, orders.LastEndedKind);
            orders.AddWaypoint(Vector3.one); orders.ClearRoute(); Assert.AreEqual(DriveOrderKind.Route, orders.LastEndedKind);
        }

        [Test] public void New_order_replaces_the_older_one()
        {
            _orders.AddWaypoint(A); _orders.Follow(7);
            Assert.AreEqual(DriveOrderKind.Follow, _orders.Kind); Assert.IsEmpty(_orders.Route); Assert.AreEqual(7, _orders.FollowTargetId);
            _orders.AddWaypoint(B);
            Assert.AreEqual(DriveOrderKind.Route, _orders.Kind); Assert.AreEqual(-1, _orders.FollowTargetId);
            CollectionAssert.AreEqual(new[] { B }, _orders.Route);
        }

        [Test] public void Waypoints_are_kept_in_order_and_last_can_be_removed()
        {
            _orders.AddWaypoint(A); _orders.AddWaypoint(B); _orders.RemoveLastWaypoint();
            CollectionAssert.AreEqual(new[] { A }, _orders.Route);
            _orders.RemoveLastWaypoint();
            Assert.AreEqual(DriveOrderKind.None, _orders.Kind);
            Assert.DoesNotThrow(() => _orders.RemoveLastWaypoint());
        }

        [Test] public void Finishing_the_last_waypoint_completes_the_route()
        {
            _orders.AddWaypoint(A); _orders.AddWaypoint(B);
            _orders.CompleteWaypoint(); CollectionAssert.AreEqual(new[] { B }, _orders.Route);
            _orders.CompleteWaypoint();
            Assert.AreEqual(DriveOrderKind.None, _orders.Kind); Assert.AreEqual(OrderEndReason.Completed, _orders.LastEnd);
        }

        [Test] public void New_order_forgets_why_the_old_one_ended()
        {
            _orders.AddWaypoint(A); _orders.End(OrderEndReason.Blocked); _orders.AddWaypoint(B);
            Assert.AreEqual(OrderEndReason.None, _orders.LastEnd);
        }

        [Test] public void Hold_survives_new_orders_and_end()
        {
            _orders.ToggleHold(); _orders.AddWaypoint(A); _orders.Follow(1); _orders.End(OrderEndReason.TargetLost);
            Assert.IsTrue(_orders.HoldPosition);
        }

        [Test] public void Hold_pauses_follow_and_releasing_it_resumes()
        {
            _orders.AddWaypoint(A); _orders.Follow(3); _orders.ToggleHold(); _orders.ToggleHold();
            Assert.AreEqual(DriveOrderKind.Follow, _orders.Kind); Assert.IsFalse(_orders.HoldPosition);
        }

        [Test] public void Manual_drive_cancels_after_half_a_second()
        {
            _orders.AddWaypoint(A);
            _orders.ReportManualDrive(.4f, true); _orders.ReportManualDrive(.02f, false); _orders.ReportManualDrive(.4f, true);
            Assert.AreEqual(DriveOrderKind.Route, _orders.Kind);
            _orders.ReportManualDrive(.11f, true);
            Assert.AreEqual(DriveOrderKind.None, _orders.Kind); Assert.AreEqual(OrderEndReason.ManualDrive, _orders.LastEnd);
        }

        [Test] public void Manual_drive_without_order_reports_nothing()
        { _orders.ReportManualDrive(2, true); Assert.AreEqual(OrderEndReason.None, _orders.LastEnd); }

        [Test] public void Leaving_seat_while_driving_forward_sets_last_direction()
        { _orders.LeaveDriverSeat(Vector3.right, 1); Assert.AreEqual(Vector3.right, _orders.LastDirection); }

        [TestCase(0f)] [TestCase(-1f)]
        public void Leaving_seat_standing_or_reversing_does_not(float throttle)
        { _orders.LeaveDriverSeat(Vector3.right, throttle); Assert.IsNull(_orders.LastDirection); }

        [Test] public void Leaving_seat_with_active_order_does_not_set_last_direction()
        { _orders.AddWaypoint(A); _orders.LeaveDriverSeat(Vector3.right, 1); Assert.IsNull(_orders.LastDirection); }

        [Test] public void New_order_clears_last_direction()
        {
            _orders.LeaveDriverSeat(Vector3.right, 1); _orders.AddWaypoint(A); Assert.IsNull(_orders.LastDirection);
            _orders.ClearRoute(); _orders.LeaveDriverSeat(Vector3.right, 1); _orders.Follow(2); Assert.IsNull(_orders.LastDirection);
        }
    }
}
