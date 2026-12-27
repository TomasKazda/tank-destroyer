using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TankDestroyer.Game
{
    /// <summary>Drives when the player sits elsewhere: along a route, straight on, or turning the front to a threat.</summary>
    [RequireComponent(typeof(CrewStation), typeof(TankChassis))]
    public sealed class AutoDriver : MonoBehaviour
    {
        const float SnapDistance = 15, StartSnap = 6, RepathSeconds = .5f, CornerReached = 1.5f;
        const float CornerClearance = 2.5f, GoalClearance = 1.8f, FollowGap = 60, FollowEase = 15, NoseLength = 3.5f, StopGap = 4, MaxDrop = 4, Deceleration = 5;

        readonly ProgressWatch _watch = new();
        static readonly RaycastHit[] Hits = new RaycastHit[16];
        CrewStation _station;
        TankChassis _chassis;
        TankCrew _crew;
        AutoNavigator _navigator;
        Rigidbody _body;
        NavMeshPath _path;
        Vector3 _pathGoal;
        float _repathIn;
        int _corner;
        Vector3[] _corners = System.Array.Empty<Vector3>();

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _chassis = GetComponent<TankChassis>();
            _crew = GetComponent<TankCrew>();
            _navigator = GetComponent<AutoNavigator>();
            _body = GetComponent<Rigidbody>();
            _path = new NavMeshPath();
        }

        float SpeedLimitKmh => _chassis.Spec.MaxSpeedKmh * _chassis.Engine.SpeedLimitFactor;

        /// <summary>Adds the closest reachable place within 15 m. When there is none, the route stays as it was.</summary>
        public bool TryAddWaypoint(Vector3 world)
        {
            var route = _station.Orders.Route;
            var from = route.Count > 0 ? route[^1] : transform.position;
            if (!FindReachable(from, world, out var place)) return false;
            _station.Orders.AddWaypoint(place);
            return true;
        }

        public DriveInput Compute(ChassisSource source)
        {
            var drive = source switch
            {
                ChassisSource.Order when _station.Orders.Kind == DriveOrderKind.Route => FollowRoute(),
                ChassisSource.Order => FollowTarget(),
                ChassisSource.LastDirection => KeepDirection(),
                ChassisSource.DefensiveTurn => TurnTo(_crew.ThreatPosition),
                _ => new DriveInput { Brake = true }
            };

            var turning = Mathf.Abs(_body.angularVelocity.y) * Mathf.Rad2Deg > 3;
            var wants = source is ChassisSource.Order or ChassisSource.LastDirection
                        && !turning && (drive.Throttle > .1f || Mathf.Abs(drive.Steer) > .5f);
            if (_watch.Tick(Time.fixedDeltaTime, transform.position, wants))
            {
                if (source == ChassisSource.Order) _station.Orders.End(OrderEndReason.Blocked);
                else _station.Orders.EndLastDirection();
                return new DriveInput { Brake = true };
            }

            drive.Throttle *= CrewSkills.At(_station.Skills.DriverSpeed, _station.Skills.DriverLevel);
            return drive;
        }

        DriveInput FollowRoute()
        {
            var goal = _station.Orders.Route[0];
            var last = _station.Orders.Route.Count == 1;
            var distance = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up).magnitude;
            if (distance <= RouteFollower.ArriveRadius && (!last || _chassis.Stationary))
            {
                _station.Orders.CompleteWaypoint();
                return new DriveInput { Brake = last };
            }
            return DriveTo(goal, last);
        }

        DriveInput FollowTarget()
        {
            var id = _station.Orders.FollowTargetId;
            if (_navigator.LastSeen(id) is not { } place) return GiveUp();
            var distance = Flat(place - transform.position).magnitude;
            if (_navigator.IsSpotted(id))
            {
                if (distance <= FollowGap) return new DriveInput { Brake = true };
                var drive = DriveTo(place, false);
                drive.Throttle *= Mathf.Clamp((distance - FollowGap) / FollowEase, .1f, 1);
                return drive;
            }
            return distance <= RouteFollower.ArriveRadius && _chassis.Stationary ? GiveUp() : DriveTo(place, true);

            DriveInput GiveUp()
            {
                _station.Orders.End(OrderEndReason.TargetLost);
                return new DriveInput { Brake = true };
            }
        }

        DriveInput DriveTo(Vector3 goal, bool stopThere)
        {
            _repathIn -= Time.fixedDeltaTime;
            if (_repathIn <= 0 || goal != _pathGoal)
            {
                _repathIn = RepathSeconds;
                _pathGoal = goal;
                if (!FindPath(transform.position, goal))
                {
                    _station.Orders.End(OrderEndReason.Blocked);
                    return new DriveInput { Brake = true };
                }
                _corners = KeepClear(_path.corners);
                _corner = 1;
            }

            while (_corner < _corners.Length - 1 && Flat(_corners[_corner] - transform.position).magnitude < CornerReached) _corner++;
            var final = _corner >= _corners.Length - 1;
            var target = final ? goal : _corners[_corner];
            return RouteFollower.Steer(transform.position, transform.forward, _chassis.SpeedKmh, target, final && stopThere, SpeedLimitKmh);
        }

        /// <summary>Path corners hug the walls. The hull is long, so it goes around the outside of each one.</summary>
        static Vector3[] KeepClear(Vector3[] corners)
        {
            var wide = (Vector3[])corners.Clone();
            for (var i = 1; i < corners.Length - 1; i++)
            {
                var outward = Flat(corners[i] - corners[i - 1]).normalized - Flat(corners[i + 1] - corners[i]).normalized;
                if (outward.sqrMagnitude < .001f) continue;
                var target = corners[i] + outward.normalized * CornerClearance;
                wide[i] = NavMesh.Raycast(corners[i], target, out var blocked, NavMesh.AllAreas)
                    ? (corners[i] + blocked.position) / 2
                    : target;
            }
            return wide;
        }

        DriveInput KeepDirection()
        {
            var ahead = StopGap + Mathf.Pow(_chassis.SpeedKmh / 3.6f, 2) / (2 * Deceleration);
            if (SomethingAhead(ahead) || GroundEndsWithin(ahead))
            {
                _station.Orders.EndLastDirection();
                return new DriveInput { Brake = true };
            }
            var heading = _station.Orders.LastDirection.GetValueOrDefault(transform.forward);
            return RouteFollower.Steer(transform.position, transform.forward, _chassis.SpeedKmh,
                transform.position + heading * 100, false, SpeedLimitKmh);
        }

        /// <summary>As wide as the hull, so even a thin post counts. Slopes do not.</summary>
        bool SomethingAhead(float distance)
        {
            var count = Physics.BoxCastNonAlloc(transform.TransformPoint(0, 1.1f, NoseLength - .2f), new Vector3(1.85f, .4f, .1f),
                transform.forward, Hits, transform.rotation, distance + .2f, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
                if (Hits[i].rigidbody != _body && Hits[i].normal.y < .5f) return true;
            return false;
        }

        bool GroundEndsWithin(float distance)
        {
            for (var step = 1; step <= 3; step++)
            {
                var from = transform.TransformPoint(0, 1.5f, NoseLength + distance * step / 3);
                if (!Ballistics.Raycast(from, Vector3.down, 1.5f + MaxDrop, _body, out _)) return true;
            }
            return false;
        }

        DriveInput TurnTo(Vector3 point)
        {
            var angle = RouteFollower.AngleTo(transform.forward, point - transform.position);
            return new DriveInput { Steer = Mathf.Abs(angle) < 2 ? 0 : Mathf.Clamp(angle / 15, -1, 1) };
        }

        bool FindReachable(Vector3 from, Vector3 wanted, out Vector3 place)
        {
            // Rings instead of one big search: the closest mesh may be a roof nobody can drive to.
            for (var radius = 0f; radius <= SnapDistance - 1; radius += 2)
            for (var i = 0; i < (radius == 0 ? 1 : 16); i++)
            {
                var probe = wanted + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.forward * radius;
                if (Ballistics.Raycast(probe + Vector3.up * 30, Vector3.down, 200, _body, out var ground)) probe = ground.point;
                if (!NavMesh.SamplePosition(probe, out var hit, 1.5f, NavMesh.AllAreas) || !FindPath(from, hit.position)) continue;
                place = AwayFromWalls(hit.position);
                return true;
            }
            place = default;
            return false;
        }

        /// <summary>Leaves room to turn on the spot, the hull is longer than wide.</summary>
        static Vector3 AwayFromWalls(Vector3 place)
        {
            if (!NavMesh.FindClosestEdge(place, out var edge, NavMesh.AllAreas) || edge.distance >= GoalClearance) return place;
            var roomier = place + Flat(edge.normal) * (GoalClearance - edge.distance);
            return NavMesh.Raycast(place, roomier, out var blocked, NavMesh.AllAreas) ? (place + blocked.position) / 2 : roomier;
        }

        bool FindPath(Vector3 from, Vector3 to) =>
            NavMesh.SamplePosition(from, out var start, StartSnap, NavMesh.AllAreas)
            && NavMesh.SamplePosition(to, out var end, StartSnap, NavMesh.AllAreas)
            && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, _path)
            && _path.status == NavMeshPathStatus.PathComplete;

        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
    }
}
