using System;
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
        public const float BaseSpotRange = 600f, PeriscopeFactor = 1.5f;
        const float ScanSeconds = .2f, ReportAgainSeconds = 20, MarkWithinDeg = 1.5f;

        readonly HashSet<int> _spotted = new();
        readonly Dictionary<int, Vector3> _lastSeen = new();
        readonly Dictionary<int, float> _seenAt = new();
        CrewStation _station;
        TankSockets _sockets;
        TankInput _input;
        CameraRig _rig;
        Rigidbody _body;
        float _nextScanIn;

        /// <summary>Contact report for the player, once per sighting.</summary>
        public event Action<string> Report;

        public bool IsSpotted(int id) => _spotted.Contains(id);
        public Vector3? LastSeen(int id) => _lastSeen.TryGetValue(id, out var place) ? place : null;

        float Range => _station.Role == CrewRole.Navigator
            ? BaseSpotRange
            : BaseSpotRange * CrewSkills.At(_station.Skills.NavigatorRange, _station.Skills.NavigatorLevel);

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _sockets = GetComponent<TankSockets>();
            _input = GetComponent<TankInput>();
            _rig = GetComponent<CameraRig>();
            _body = GetComponent<Rigidbody>();
        }

        void OnEnable() => _input.MarkPressed += MarkUnderCrosshair;
        void OnDisable() => _input.MarkPressed -= MarkUnderCrosshair;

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
                if (!_seenAt.TryGetValue(target.Id, out var before) || Time.time - before > ReportAgainSeconds)
                    Report?.Invoke(ContactReport.Format(transform.position, transform.forward, target.AimPoint, _station.Texts));
                _seenAt[target.Id] = Time.time;
            }
        }

        void MarkUnderCrosshair()
        {
            IBattleTarget best = null;
            var nearest = MarkWithinDeg;
            foreach (var target in BattleRegistry.Active.Targets)
            {
                var angle = Vector3.Angle(_rig.SightDirection, target.AimPoint - _rig.SightOrigin);
                if (!IsSpotted(target.Id) || angle > nearest) continue;
                nearest = angle;
                best = target;
            }
            if (best != null) _station.Marks.Toggle(best.Id);
        }

        bool CanSee(IBattleTarget target)
        {
            var eye = _sockets.Periscope.position;
            var way = target.AimPoint - eye;
            var range = Range;
            if (_station.OnPeriscope && Vector3.Angle(_rig.SightDirection, way) <= _rig.FieldOfView) range *= PeriscopeFactor;
            return way.magnitude <= range && BattleRegistry.ClearLine(eye, target.AimPoint, target, _body);
        }
    }
}
