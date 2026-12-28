using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Where an enemy drives in each state. Uses the same inputs and the same paths as the crew driver.</summary>
    public sealed class EnemyDriver
    {
        const float Reached = 6, OrbitStepDeg = 30, NewGoalSeconds = 8, RetreatStep = 120, SearchStop = 30, RetrySeconds = .5f, RetreatTurnDeg = 40, HaltSeconds = 10, MoveSeconds = 12, BoredSeconds = 20, BackOffSeconds = 2.5f,
            FaceBeyondDeg = 30, FaceWithinDeg = 4, FaceAfterSeconds = 2, FleeCorner = 14;

        readonly EnemySpec _spec;
        readonly TankChassis _chassis;
        readonly Transform _transform;
        readonly PathDriver _path;
        readonly ProgressWatch _watch = new();
        Vector3? _goal;
        float _goalAge, _halted, _moved, _idle, _backOff;
        float _sideShownFor, _facedAt = float.NegativeInfinity;
        bool _facing;
        Vector3[] _fleePath;
        int _next, _side = 1, _failed;

        public EnemyDriver(EnemySpec spec, TankChassis chassis)
        {
            _spec = spec;
            _chassis = chassis;
            _transform = chassis.transform;
            _path = new PathDriver(chassis);
        }

        /// <summary>The turret is stuck, the hull has to bring the gun to the target at once.</summary>
        public bool HullAims { get; set; }

        /// <summary>Hit too often in the open: fights on from behind the nearest low bank. Patrol only, the others have a task.</summary>
        public bool WantsCover { get; set; }
        Vector3? _cover;
        bool _coverChosen;
        Vector3 _coverFrom;

        /// <summary>ShootAndMove: time for another place.</summary>
        public void NextPost() => _next++;

        /// <summary>Standing at its post, ready to shoot. One that cannot move shoots from where it is.</summary>
        public bool AtPost(Vector3[] posts) => _spec.Style != EnemyStyle.ShootAndMove || !_chassis.CanMove || _chassis.Stationary && (NoPosts(posts) || Near(posts[_next % posts.Length]));

        /// <param name="player">Last known place of the player.</param>
        public DriveInput Compute(EnemyState state, Vector3? player, Vector3[] path)
        {
            var dt = Time.fixedDeltaTime;
            _goalAge += dt;
            if (_backOff > 0)
            {
                _backOff -= dt;
                return new DriveInput { Throttle = -.7f, Steer = .6f * _side };
            }
            var drive = _spec.Style == EnemyStyle.Fixed ? new DriveInput { Brake = true } : Decide(state, player, path);
            var stuck = _watch.Tick(dt, _transform.position, Mathf.Abs(drive.Throttle) > .1f);
            if (!stuck) return drive;
            _goal = null; // try something else than the same wall
            _side = -_side;
            _watch.Reset();
            _backOff = BackOffSeconds;
            if (_spec.Style == EnemyStyle.Patrol) _next++;
            return new DriveInput { Brake = true };
        }

        /// <summary>To the end of the path at a steady speed, whatever happens around. Stuck, it backs off and tries again.</summary>
        public DriveInput Flee(Vector3[] path, bool halted, float share)
        {
            var dt = Time.fixedDeltaTime;
            if (path != _fleePath) (_fleePath, _next) = (path, 0);
            if (_backOff > 0)
            {
                _backOff -= dt;
                return new DriveInput { Throttle = -.7f, Steer = .6f * _side };
            }
            if (halted || NoPosts(path)) return new DriveInput { Brake = true };
            if (_next < path.Length - 1 && Flat(path[_next] - _transform.position).magnitude < FleeCorner) _next++;
            var drive = DriveTo(path[_next], _next == path.Length - 1, share);
            if (!_watch.Tick(dt, _transform.position, Mathf.Abs(drive.Throttle) > .1f)) return drive;
            _side = -_side;
            _watch.Reset();
            _backOff = BackOffSeconds;
            return new DriveInput { Brake = true };
        }

        DriveInput Decide(EnemyState state, Vector3? player, Vector3[] path)
        {
            if (state == EnemyState.Retreat) return player is { } threat ? Retreat(threat) : new DriveInput { Brake = true };
            if (_spec.Style == EnemyStyle.ShootAndMove)
            {
                if (!NoPosts(path) && !AtPost(path) && !Near(path[_next % path.Length])) return DriveTo(path[_next % path.Length], true, _spec.FightSpeed);
                _idle = state == EnemyState.Patrol ? _idle + Time.fixedDeltaTime : 0; // nothing to shoot at from here
                if (_idle > BoredSeconds)
                {
                    _idle = 0;
                    _next++;
                }
                return state != EnemyState.Patrol && player is { } target ? Face(target) : new DriveInput { Brake = true };
            }
            if (_spec.Style == EnemyStyle.Advance) return Advance(state, player, path);
            if (state == EnemyState.Patrol) WantsCover = false; // the player is gone, back to its duty until the next hit
            if (WantsCover && _spec.Style == EnemyStyle.Patrol && player is { } from && BehindCover(from) is { } cover)
                return Near(cover) ? Face(from) : DriveTo(cover, true, 1);
            if (state == EnemyState.Patrol || player == null) return Patrol(path);
            if (_spec.Style == EnemyStyle.KeepDistance) return Orbit(player.Value);
            if (state != EnemyState.Search) return Face(player.Value);
            return Flat(player.Value - _transform.position).magnitude < SearchStop ? Face(player.Value) : DriveTo(player.Value, false, _spec.FightSpeed);
        }

        /// <summary>The side of the nearest bank turned away from the player, chosen once.</summary>
        Vector3? BehindCover(Vector3 threat)
        {
            const float farthest = 220, behind = 5, tooClose = 80, movedMetres = 60;
            if (_coverChosen && Flat(threat - _coverFrom).magnitude < movedMetres) return _cover;
            (_coverChosen, _coverFrom, _cover) = (true, threat, null); // the player has got around, another bank may be better
            var best = farthest;
            foreach (var bank in LowCover.All)
            {
                var middle = bank.transform.position;
                var side = Mathf.Sign(Vector3.Dot(bank.transform.forward, middle - threat));
                var place = middle + bank.transform.forward * (side * behind);
                var way = Flat(place - _transform.position).magnitude;
                var across = Mathf.Abs(Vector3.Dot(bank.transform.forward, Flat(middle - threat).normalized)); // a bank seen from its end hides nothing
                if (way >= best || across < .6f || Flat(place - threat).magnitude < tooClose || !_path.FindReachable(_transform.position, place, out var reached)) continue;
                best = way;
                _cover = reached;
            }
            return _cover;
        }

        DriveInput Patrol(Vector3[] path)
        {
            if (NoPosts(path)) return new DriveInput { Brake = true };
            if (Near(path[_next % path.Length])) _next++;
            return DriveTo(path[_next % path.Length], path.Length == 1, _spec.PatrolSpeed);
        }

        /// <summary>Its task is the end of the path. It halts to shoot, but never for long.</summary>
        DriveInput Advance(EnemyState state, Vector3? player, Vector3[] path)
        {
            if (NoPosts(path)) return new DriveInput { Brake = true };
            var fights = state is EnemyState.Aim or EnemyState.Fire && player != null;
            if (fights && _halted < HaltSeconds)
            {
                _halted += Time.fixedDeltaTime;
                _moved = 0;
                return Face(player.Value);
            }
            _moved += Time.fixedDeltaTime;
            if (_moved > MoveSeconds) _halted = 0;
            if (_next < path.Length - 1 && Near(path[_next])) _next++;
            return DriveTo(path[_next], _next == path.Length - 1, _spec.PatrolSpeed);
        }

        /// <summary>From one point of a circle around the player to the next, so it is a moving target.</summary>
        DriveInput Orbit(Vector3 player)
        {
            if (_goal == null || Near(_goal.Value) || _goalAge > NewGoalSeconds)
            {
                var spoke = Flat(_transform.position - player).normalized;
                PickGoal(player + Quaternion.Euler(0, OrbitStepDeg * _side, 0) * spoke * _spec.PreferredDistance);
            }
            return _goal is { } goal ? DriveTo(goal, false, _spec.FightSpeed) : Face(player);
        }

        DriveInput Retreat(Vector3 threat)
        {
            if (_goal == null || Near(_goal.Value)) // straight away first, then ever more to the sides
                PickGoal(_transform.position + Quaternion.Euler(0, RetreatTurnDeg * ((_failed + 1) / 2) * _side, 0) * Flat(_transform.position - threat).normalized * RetreatStep);
            return _goal is { } goal ? DriveTo(goal, false, 1) : new DriveInput { Brake = true };
        }

        void PickGoal(Vector3 wanted)
        {
            if (_failed > 0 && _goalAge < RetrySeconds) return; // the search is expensive
            _goalAge = 0;
            if (_path.FindReachable(_transform.position, wanted, out var place))
            {
                _goal = place;
                _failed = 0;
            }
            else
            {
                _failed = (_failed + 1) % 9;
                if (_failed == 0) _failed = 1;
                _goal = null;
                _side = -_side;
            }
        }

        DriveInput DriveTo(Vector3 goal, bool stopThere, float share)
        {
            if (!_path.TryDrive(goal, stopThere, _chassis.TopSpeedKmh, out var drive)) _goal = null;
            drive.Throttle *= share;
            return drive;
        }

        /// <summary>
        /// Turns the front to the threat, but only when it is well to the side and after a while: whoever drives around
        /// gets a chance to hit the side. The turret follows at once.
        /// </summary>
        DriveInput Face(Vector3 place)
        {
            var off = Mathf.Abs(RouteFollower.AngleTo(_transform.forward, place - _transform.position));
            if (Time.fixedTime - _facedAt > 2.5f * Time.fixedDeltaTime) // something else was going on
            {
                _sideShownFor = 0;
                _facing = false;
            }
            _facedAt = Time.fixedTime;
            _sideShownFor = off > FaceBeyondDeg ? _sideShownFor + Time.fixedDeltaTime : 0;
            _facing = HullAims || (_facing ? off > FaceWithinDeg : _sideShownFor > FaceAfterSeconds);
            if (!_facing) return new DriveInput { Brake = true };
            var drive = RouteFollower.TurnTo(_transform.forward, place - _transform.position);
            drive.Brake = true;
            return drive;
        }

        static bool NoPosts(Vector3[] path) => path == null || path.Length == 0;
        bool Near(Vector3 place) => Flat(place - _transform.position).magnitude < Reached;
        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
    }
}
