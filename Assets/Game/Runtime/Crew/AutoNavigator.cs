using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Watches the surroundings and remembers where each target was last seen.</summary>
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(CrewStation), typeof(TankSockets))]
    public sealed class AutoNavigator : MonoBehaviour
    {
        public const float BaseSpotRange = 600f;
        const float ScanSeconds = .2f;

        readonly HashSet<int> _spotted = new();
        readonly Dictionary<int, Vector3> _lastSeen = new();
        CrewStation _station;
        TankSockets _sockets;
        Rigidbody _body;
        float _nextScanIn;

        public bool IsSpotted(int id) => _spotted.Contains(id);
        public Vector3? LastSeen(int id) => _lastSeen.TryGetValue(id, out var place) ? place : null;

        float Range => _station.Role == CrewRole.Navigator
            ? BaseSpotRange
            : BaseSpotRange * CrewSkills.At(_station.Skills.NavigatorRange, _station.Skills.NavigatorLevel);

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _sockets = GetComponent<TankSockets>();
            _body = GetComponent<Rigidbody>();
        }

        void FixedUpdate()
        {
            _nextScanIn -= Time.fixedDeltaTime;
            if (_nextScanIn > 0) return;
            _nextScanIn = ScanSeconds;

            _spotted.Clear();
            foreach (var target in BattleRegistry.Active.Targets)
            {
                if (!CanSee(target)) continue;
                _spotted.Add(target.Id);
                _lastSeen[target.Id] = target.AimPoint;
            }
        }

        bool CanSee(IBattleTarget target)
        {
            var eye = _sockets.Periscope.position;
            return Vector3.Distance(eye, target.AimPoint) <= Range && BattleRegistry.ClearLine(eye, target.AimPoint, target, _body);
        }
    }
}
