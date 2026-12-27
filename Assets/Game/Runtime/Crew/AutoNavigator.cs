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

        readonly HashSet<int> _spotted = new(), _revealed = new();
        readonly Dictionary<int, Vector3> _lastSeen = new();
        readonly Dictionary<int, float> _seenAt = new();
        CrewStation _station;
        TankSockets _sockets;
        TankInput _input;
        CameraRig _rig;
        Rigidbody _body;
        float _nextScanIn, _heldFor;
        int _held = -1;

        /// <summary>Contact report for the player, once per sighting.</summary>
        public event Action<string> Report;

        public PreciseAim PreciseAim { get; } = new();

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

        void OnEnable()
        {
            _input.MarkPressed += MarkUnderCrosshair;
            _station.Marks.Unmarked += PreciseAim.Forget;
        }

        void OnDisable()
        {
            _input.MarkPressed -= MarkUnderCrosshair;
            _station.Marks.Unmarked -= PreciseAim.Forget;
        }

        void FixedUpdate()
        {
            LookForHidden(Time.fixedDeltaTime);
            PreciseAim.Tick(Time.fixedDeltaTime, _station.OnPeriscope ? UnderCrosshair(true)?.Id : null);
            _nextScanIn -= Time.fixedDeltaTime;
            if (_nextScanIn > 0) return;
            _nextScanIn = ScanSeconds;

            _spotted.Clear();
            foreach (var target in BattleRegistry.Active.Targets)
            {
                if (!CanSee(target))
                {
                    _revealed.Remove(target.Id);
                    continue;
                }
                _spotted.Add(target.Id);
                _lastSeen[target.Id] = target.AimPoint;
                if (!_seenAt.TryGetValue(target.Id, out var before) || Time.time - before > ReportAgainSeconds)
                    Report?.Invoke(ContactReport.Format(transform.position, transform.forward, target.AimPoint, _station.Texts));
                _seenAt[target.Id] = Time.time;
            }
        }

        /// <summary>Only the player with the periscope finds hidden targets, by keeping one in the middle for a while.</summary>
        void LookForHidden(float dt)
        {
            var id = -1;
            if (_station.OnPeriscope)
                foreach (var target in BattleRegistry.Active.Targets)
                    if (target.Visibility.Hidden && !_revealed.Contains(target.Id) && InCentre(target) && CanSee(target, true)) id = target.Id;
            _heldFor = id >= 0 && id == _held ? _heldFor + dt : 0;
            _held = id;
            if (_heldFor >= Detection.RevealSeconds) _revealed.Add(id);
        }

        bool InCentre(IBattleTarget target) => Vector3.Angle(_rig.SightDirection, target.AimPoint - _rig.SightOrigin) <= MarkWithinDeg;

        /// <summary>Where a shell has to go to meet the precisely aimed target.</summary>
        public bool TryLead(Vector3 from, float muzzleSpeed, out Vector3 point, out float distance)
        {
            point = default;
            distance = 0;
            if (PreciseAim.Last is not { } id || !IsSpotted(id) || BattleRegistry.Active.Find(id) is not { } target) return false;
            distance = Vector3.Distance(from, target.AimPoint);
            point = target.AimPoint + target.Velocity * (distance / muzzleSpeed);
            return true;
        }

        void MarkUnderCrosshair()
        {
            if (UnderCrosshair(false) is { } target) _station.Marks.Toggle(target.Id);
        }

        /// <summary>The spotted target closest to the middle of the periscope.</summary>
        IBattleTarget UnderCrosshair(bool markedOnly)
        {
            IBattleTarget best = null;
            var nearest = MarkWithinDeg;
            foreach (var target in BattleRegistry.Active.Targets)
            {
                var angle = Vector3.Angle(_rig.SightDirection, target.AimPoint - _rig.SightOrigin);
                if (!IsSpotted(target.Id) || angle > nearest || markedOnly && !_station.Marks.IsMarked(target.Id)) continue;
                nearest = angle;
                best = target;
            }
            return best;
        }

        bool CanSee(IBattleTarget target) => CanSee(target, _revealed.Contains(target.Id));

        bool CanSee(IBattleTarget target, bool revealed)
        {
            var eye = _sockets.Periscope.position;
            var way = target.AimPoint - eye;
            var range = Range;
            if (PreciseAim.Has(target.Id)) range = BaseSpotRange * PeriscopeFactor; // the crew keeps an eye on what the periscope has shown it
            else if (_station.OnPeriscope && Vector3.Angle(_rig.SightDirection, way) <= _rig.FieldOfView) range *= PeriscopeFactor;
            var visibility = target.Visibility;
            visibility.Hidden &= !revealed;
            return way.magnitude <= Detection.Range(range, visibility) && BattleRegistry.ClearLine(eye, target.AimPoint, target, _body);
        }
    }
}
