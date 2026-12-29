using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Drives when the player sits elsewhere: along a route, straight on, or turning the front to a threat.</summary>
    [RequireComponent(typeof(CrewStation), typeof(TankChassis))]
    public sealed class AutoDriver : MonoBehaviour
    {
        const float FollowEase = 15, NoseLength = 3.5f, StopGap = 4, MaxDrop = 4, Deceleration = 5;

        const float DegreesPerUnit = 57.3f, TryAgainDeg = 10, TurnRoundSeconds = 15; // turning round where it stands takes about 6 s

        readonly ProgressWatch _watch = new(), _swayWatch = new(TurnRoundSeconds), _turnWatch = new(5, 5); // the last one counts degrees
        static readonly RaycastHit[] Hits = new RaycastHit[16];
        CrewStation _station;
        TankChassis _chassis;
        TankCrew _crew;
        TankTurret _turret;
        AutoNavigator _navigator;
        Rigidbody _body;
        PathDriver _path;
        bool _turnGivenUp;
        int _order;
        Vector3 _gaveUpOn;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _chassis = GetComponent<TankChassis>();
            _crew = GetComponent<TankCrew>();
            _turret = GetComponent<TankTurret>();
            _navigator = GetComponent<AutoNavigator>();
            _body = GetComponent<Rigidbody>();
            _path = new PathDriver(_chassis);
        }

        /// <summary>Adds the closest reachable place within 15 m. When there is none, the route stays as it was.</summary>
        public bool TryAddWaypoint(Vector3 world)
        {
            var route = _station.Orders.Route;
            var from = route.Count > 0 ? route[^1] : transform.position;
            if (!_path.FindReachable(from, world, out var place)) return false;
            _station.Orders.AddWaypoint(place);
            return true;
        }

        /// <summary>Straight to one place, the old order is forgotten. False = there is no way.</summary>
        public bool TryRedirect(Vector3 world)
        {
            if (!_path.FindReachable(transform.position, world, out var place)) return false;
            _station.Orders.StartRoute(place);
            return true;
        }

        public DriveInput Compute(ChassisSource source)
        {
            var drive = source switch
            {
                ChassisSource.Order when _station.Orders.Kind == DriveOrderKind.Route => FollowRoute(),
                ChassisSource.Order => FollowTarget(),
                ChassisSource.LastDirection => KeepDirection(),
                ChassisSource.DefensiveTurn => TurnTo(_crew.ThreatPosition, 0),
                ChassisSource.AimHull => TurnTo(_crew.GunAim ?? _crew.ThreatPosition, _turret.TurretYaw), // the hull carries the gun
                _ => new DriveInput { Brake = true }
            };

            if (source is not (ChassisSource.DefensiveTurn or ChassisSource.AimHull)) _turnGivenUp = false;
            var turning = Mathf.Abs(_body.angularVelocity.y) * Mathf.Rad2Deg > 3;
            var wants = source is ChassisSource.Order or ChassisSource.LastDirection && (drive.Throttle > .1f || Mathf.Abs(drive.Steer) > .5f);
            if (_station.Orders.BeginCount != _order)
            {
                _order = _station.Orders.BeginCount; // a new order has its whole time
                _watch.Reset();
                _swayWatch.Reset();
            }
            var stuck = _watch.Tick(Time.fixedDeltaTime, transform.position, wants && !turning);
            if (_swayWatch.Tick(Time.fixedDeltaTime, transform.position, wants) || stuck)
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
                var gap = _station.Skills.FollowGap;
                if (distance <= gap) return new DriveInput { Brake = true };
                var drive = DriveTo(place, false);
                drive.Throttle *= Mathf.Clamp((distance - gap) / FollowEase, .1f, 1);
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
            if (_path.TryDrive(goal, stopThere, _chassis.TopSpeedKmh, out var drive)) return drive;
            _station.Orders.End(OrderEndReason.Blocked);
            return new DriveInput { Brake = true };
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
                transform.position + heading * 100, false, _chassis.TopSpeedKmh);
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

        /// <summary>Gives up when the hull is jammed, until the next attack or another direction.</summary>
        /// <param name="gunYaw">Angle of the gun to the hull when the gun should point there.</param>
        DriveInput TurnTo(Vector3 point, float gunYaw)
        {
            var way = Quaternion.Euler(0, -gunYaw, 0) * (point - transform.position);
            var angle = RouteFollower.AngleTo(transform.forward, way);
            if (_turnGivenUp && Vector3.Angle(Flat(way), _gaveUpOn) > TryAgainDeg) _turnGivenUp = false; // another direction may be free
            var wants = !_turnGivenUp && Mathf.Abs(angle) >= 2;
            if (_turnWatch.Tick(Time.fixedDeltaTime, transform.forward * DegreesPerUnit, wants)) // the hull itself has to turn, the goal may be moving too
            {
                _turnGivenUp = true;
                _gaveUpOn = Flat(way);
            }
            return wants && !_turnGivenUp ? RouteFollower.TurnTo(transform.forward, way) : default;
        }

        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
    }
}
