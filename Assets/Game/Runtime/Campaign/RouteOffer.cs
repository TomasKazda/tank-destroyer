using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The navigator's safe way towards the goal. Offered while the player has no route of their own, until the tank gets there.</summary>
    public sealed class RouteOffer : MonoBehaviour
    {
        const float SayAfterSeconds = 3, ArrivedMetres = 40;

        readonly List<Vector3> _points = new();
        Vector3[] _route;
        CrewStation _station;
        AutoDriver _driver;
        TankInput _input;
        float _sayIn = SayAfterSeconds;
        int _next;
        bool _done;

        /// <summary>What the way leads towards. Once the tank is closer to it than the end of the way, the offer makes no sense.</summary>
        public Vector3? Goal { get; set; }

        /// <summary>What is left of the way; empty = no offer now.</summary>
        public IReadOnlyList<Vector3> Points
        {
            get
            {
                _points.Clear();
                Watch();
                if (_done || _station.Orders.Kind != DriveOrderKind.None) return _points;
                for (var i = _next; i < _route.Length; i++) _points.Add(_route[i]);
                return _points;
            }
        }

        /// <summary>Goes on from the nearest part of the way and never back.</summary>
        void Watch()
        {
            _done |= Distance(_route[^1]) < ArrivedMetres || Goal is { } goal && Distance(goal) < Flat(_route[^1] - goal).magnitude;
            if (_done) return;
            var nearest = Distance(_route[_next]);
            for (var i = Mathf.Max(1, _next); i < _route.Length; i++)
            {
                Vector3 from = _route[i - 1], way = Flat(_route[i] - from);
                var along = Vector3.Dot(Flat(transform.position - from), way) / way.sqrMagnitude;
                if (along <= 0) continue;
                var distance = Distance(from + way * Mathf.Min(1, along));
                if (distance >= nearest) continue;
                nearest = distance;
                _next = i;
            }
        }

        float Distance(Vector3 place) => Flat(place - transform.position).magnitude;
        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);

        public void Begin(Vector3[] route)
        {
            _route = route;
            _station = GetComponent<CrewStation>();
            _driver = GetComponent<AutoDriver>();
            _input = GetComponent<TankInput>();
            _input.MapAcceptPressed += Accept;
        }

        void OnDestroy()
        {
            if (_input) _input.MapAcceptPressed -= Accept;
        }

        void Accept()
        {
            foreach (var point in new List<Vector3>(Points)) _driver.TryAddWaypoint(point);
        }

        void FixedUpdate()
        {
            Watch();
            if (_sayIn <= 0 || (_sayIn -= Time.fixedDeltaTime) > 0) return;
            if (Points.Count > 0) _station.Announce("route.offer");
        }
    }
}
