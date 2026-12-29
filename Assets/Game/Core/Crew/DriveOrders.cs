using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Core
{
    public enum DriveOrderKind { None, Route, Follow }

    public enum OrderEndReason { None, ManualDrive, Completed, Blocked, TargetLost, TargetDestroyed, Unmarked, Cancelled, ObstacleAhead }

    /// <summary>What the crew driver was told to do. Only one of route and follow is active, the newer one wins.</summary>
    public sealed class DriveOrders
    {
        public const float ManualCancelSeconds = .5f;

        readonly List<Vector3> _route = new();
        float _manualSeconds;

        public DriveOrderKind Kind { get; private set; }
        public IReadOnlyList<Vector3> Route => _route;
        public int FollowTargetId { get; private set; } = -1;
        public bool HoldPosition { get; private set; }
        public Vector3? LastDirection { get; private set; }
        public OrderEndReason LastEnd { get; private set; }
        public DriveOrderKind LastEndedKind { get; private set; }
        /// <summary>Grows with every end, so the same reason twice in a row is still noticed.</summary>
        public int EndCount { get; private set; }

        /// <summary>Grows with every new order, also when it replaces another one.</summary>
        public int BeginCount { get; private set; }

        public void AddWaypoint(Vector3 point)
        {
            if (Kind != DriveOrderKind.Route) Begin(DriveOrderKind.Route);
            _route.Add(point);
        }

        /// <summary>A new route instead of whatever was going on.</summary>
        public void StartRoute(Vector3 point)
        {
            Begin(DriveOrderKind.Route);
            _route.Add(point);
        }

        public void RemoveLastWaypoint()
        {
            if (Kind != DriveOrderKind.Route) return;
            _route.RemoveAt(_route.Count - 1);
            if (_route.Count == 0) End(OrderEndReason.Cancelled);
        }

        public void ClearRoute()
        {
            if (Kind == DriveOrderKind.Route) End(OrderEndReason.Cancelled);
        }

        public void CompleteWaypoint()
        {
            if (Kind != DriveOrderKind.Route) return;
            _route.RemoveAt(0);
            if (_route.Count == 0) End(OrderEndReason.Completed);
        }

        public void Follow(int targetId)
        {
            Begin(DriveOrderKind.Follow);
            FollowTargetId = targetId;
        }

        /// <summary>Ends the active order. HoldPosition is a separate switch and stays as it is.</summary>
        public void End(OrderEndReason reason)
        {
            LastEndedKind = Kind;
            Clear();
            LastEnd = reason;
            EndCount++;
        }

        public void ToggleHold() => HoldPosition = !HoldPosition;

        public void ReportManualDrive(float dt, bool driving)
        {
            _manualSeconds = driving ? _manualSeconds + dt : 0;
            if (_manualSeconds >= ManualCancelSeconds && Kind != DriveOrderKind.None) End(OrderEndReason.ManualDrive);
        }

        /// <summary>The tank keeps rolling the way the player was driving, unless an order takes over.</summary>
        public void LeaveDriverSeat(Vector3 heading, float throttle)
        {
            _manualSeconds = 0;
            LastDirection = Kind == DriveOrderKind.None && throttle > .1f ? heading : null;
        }

        /// <summary>The way straight on is not passable.</summary>
        public void EndLastDirection()
        {
            LastDirection = null;
            End(OrderEndReason.ObstacleAhead);
        }

        public void ClearLastDirection() => LastDirection = null;

        void Begin(DriveOrderKind kind)
        {
            Clear();
            LastDirection = null;
            LastEnd = OrderEndReason.None;
            _manualSeconds = 0;
            BeginCount++;
            Kind = kind;
        }

        void Clear()
        {
            Kind = DriveOrderKind.None;
            FollowTargetId = -1;
            _route.Clear();
        }
    }
}
