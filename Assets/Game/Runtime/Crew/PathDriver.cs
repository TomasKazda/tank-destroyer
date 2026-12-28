using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TankDestroyer.Game
{
    /// <summary>Drives a tracked vehicle along the navigation mesh. Used by the crew driver and by enemies.</summary>
    public sealed class PathDriver
    {
        const float SnapDistance = 15, StartSnap = 6, RepathSeconds = .5f, CornerReached = 1.5f, CornerClearance = 2.5f, GoalClearance = 1.8f;

        readonly TankChassis _chassis;
        readonly Transform _transform;
        readonly Rigidbody _body;
        readonly NavMeshPath _path = new();
        Vector3 _pathGoal;
        float _repathIn;
        int _corner;
        bool _reachable;
        Vector3[] _corners = System.Array.Empty<Vector3>();

        public PathDriver(TankChassis chassis)
        {
            _chassis = chassis;
            _transform = chassis.transform;
            _body = chassis.GetComponent<Rigidbody>();
        }

        /// <summary>One physics step towards the goal; false = no way leads there.</summary>
        public bool TryDrive(Vector3 goal, bool stopThere, float speedLimitKmh, out DriveInput drive)
        {
            _repathIn -= Time.fixedDeltaTime;
            if (_repathIn <= 0 || goal != _pathGoal)
            {
                _repathIn = RepathSeconds;
                _pathGoal = goal;
                _reachable = FindPath(_transform.position, goal);
                if (_reachable) _corners = KeepClear(_path.corners);
                _corner = 1;
            }
            if (!_reachable)
            {
                drive = new DriveInput { Brake = true };
                return false;
            }

            while (_corner < _corners.Length - 1 && Flat(_corners[_corner] - _transform.position).magnitude < CornerReached) _corner++;
            var final = _corner >= _corners.Length - 1;
            var target = final ? goal : _corners[_corner];
            drive = RouteFollower.Steer(_transform.position, _transform.forward, _chassis.SpeedKmh, target, final && stopThere, speedLimitKmh);
            return true;
        }

        /// <summary>The closest place within 15 m that can be driven to.</summary>
        public bool FindReachable(Vector3 from, Vector3 wanted, out Vector3 place)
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

        /// <summary>Metres to drive to a place on the mesh; null = there is no way.</summary>
        /// <param name="reached">The end of that way, on the mesh.</param>
        public float? WayTo(Vector3 place, out Vector3 reached)
        {
            reached = place;
            if (!FindPath(_transform.position, place)) return null;
            _repathIn = 0; // the path now belongs to somebody else
            var corners = _path.corners;
            var length = 0f;
            reached = corners[^1];
            for (var i = 1; i < corners.Length; i++) length += Vector3.Distance(corners[i - 1], corners[i]);
            return length;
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
