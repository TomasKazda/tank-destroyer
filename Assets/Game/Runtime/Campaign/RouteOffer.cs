using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The navigator's safe way towards the goal. Offered as long as the player has no route of their own.</summary>
    public sealed class RouteOffer : MonoBehaviour
    {
        const float SayAfterSeconds = 3, ArrivedMetres = 40;

        readonly List<Vector3> _points = new();
        Vector3[] _route;
        CrewStation _station;
        AutoDriver _driver;
        TankInput _input;
        float _sayIn = SayAfterSeconds;

        /// <summary>What is left of the way; empty = no offer now.</summary>
        public IReadOnlyList<Vector3> Points
        {
            get
            {
                _points.Clear();
                if (_station.Orders.Kind != DriveOrderKind.None || Distance(_route[^1]) < ArrivedMetres) return _points;
                var next = 0;
                while (next < _route.Length - 1 && Distance(_route[next + 1]) < Vector3.Distance(_route[next], _route[next + 1])) next++; // already past it
                for (; next < _route.Length; next++) _points.Add(_route[next]);
                return _points;
            }
        }

        float Distance(Vector3 place) => Vector3.ProjectOnPlane(place - transform.position, Vector3.up).magnitude;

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
            if (_sayIn <= 0 || (_sayIn -= Time.fixedDeltaTime) > 0) return;
            if (Points.Count > 0) _station.Announce("route.offer");
        }
    }
}
