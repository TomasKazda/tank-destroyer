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
        const float IdentifyRange = 1500, IdentifySeconds = .5f, GlimpseFactor = 1.5f, HiddenShare = .6f, GlimpseAgainSeconds = 60, TrackSeconds = 20, RememberSeconds = 60;

        readonly HashSet<int> _spotted = new(), _revealed = new();
        readonly Dictionary<int, Vector3> _lastSeen = new();
        readonly Dictionary<int, float> _seenAt = new(), _trackedUntil = new(), _glimpsedAt = new();
        CrewStation _station;
        TankSockets _sockets;
        TankInput _input;
        CameraRig _rig;
        AutoDriver _driver;
        Rigidbody _body;
        float _nextScanIn, _heldFor;
        int _held = -1;

        /// <summary>Contact report for the player, once per sighting.</summary>
        public event Action<string> Report;

        public PreciseAim PreciseAim { get; } = new();

        public bool IsSpotted(int id) => _spotted.Contains(id);
        /// <summary>Out of sight now, but its last place is worth showing.</summary>
        public bool Remembers(int id) => !IsSpotted(id) && _seenAt.TryGetValue(id, out var at) && Time.time - at < RememberSeconds;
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
            _driver = GetComponent<AutoDriver>();
            _body = GetComponent<Rigidbody>();
        }

        void OnEnable()
        {
            _input.MarkPressed += MarkUnderCrosshair;
            _input.DriveTherePressed += DriveThere;
            _station.Marks.Unmarked += PreciseAim.Forget;
        }

        void OnDisable()
        {
            _input.MarkPressed -= MarkUnderCrosshair;
            _input.DriveTherePressed -= DriveThere;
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
                    if (_revealed.Remove(target.Id)) _trackedUntil.Remove(target.Id); // out of sight, a hidden one has to be found again
                    Glimpse(target);
                    continue;
                }
                _spotted.Add(target.Id);
                _lastSeen[target.Id] = target.AimPoint;
                if (!_seenAt.TryGetValue(target.Id, out var before) || Time.time - before > ReportAgainSeconds)
                    Report?.Invoke(ContactReport.Format(transform.position, transform.forward, target.AimPoint, _station.Texts));
                _seenAt[target.Id] = Time.time;
            }
        }

        /// <summary>Something moves far away: said, not put on the map. The periscope is there to find out more.</summary>
        void Glimpse(IBattleTarget target)
        {
            const float moving = 1;
            if (target.Visibility.Hidden || target.Velocity.magnitude < moving || _seenAt.TryGetValue(target.Id, out var seen) && Time.time - seen < GlimpseAgainSeconds
                || _glimpsedAt.TryGetValue(target.Id, out var before) && Time.time - before < GlimpseAgainSeconds
                || !ClearTo(target, Detection.Range(Range * GlimpseFactor, target.Visibility))) return;
            _glimpsedAt[target.Id] = Time.time;
            Report?.Invoke(ContactReport.Glimpse(transform.position, transform.forward, target.AimPoint, _station.Texts));
        }

        /// <summary>
        /// What the player keeps in the middle of the periscope is identified at any distance and watched for a while.
        /// Hidden targets take longer and nobody else finds them.
        /// </summary>
        void LookForHidden(float dt)
        {
            IBattleTarget centre = null;
            var nearest = MarkWithinDeg;
            if (_station.OnPeriscope)
                foreach (var target in BattleRegistry.Active.Targets)
                {
                    var angle = Vector3.Angle(_rig.SightDirection, target.AimPoint - _rig.SightOrigin);
                    if (angle > nearest || !ClearTo(target, IdentifyRange)) continue;
                    nearest = angle;
                    centre = target;
                }
            _heldFor = centre != null && centre.Id == _held ? _heldFor + dt : 0;
            _held = centre?.Id ?? -1;
            if (centre == null || _heldFor < (centre.Visibility.Hidden && !_revealed.Contains(centre.Id) ? Detection.RevealSeconds : IdentifySeconds)) return;
            if (centre.Visibility.Hidden) _revealed.Add(centre.Id);
            _trackedUntil[centre.Id] = Time.time + TrackSeconds;
        }

        bool Tracked(int id) => PreciseAim.Has(id) || _trackedUntil.TryGetValue(id, out var until) && Time.time < until;

        bool ClearTo(IBattleTarget target, float range)
        {
            var eye = _sockets.Periscope.position;
            return Vector3.Distance(eye, target.AimPoint) <= range && BattleRegistry.ClearLine(eye, target.AimPoint, target, _body);
        }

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
            else if (_held >= 0) _station.Announce("periscope.hold_first"); // something is in the middle, but not identified yet
        }

        /// <summary>The driver goes to the place in the middle of the periscope instead of the old route.</summary>
        void DriveThere()
        {
            if (_rig.MeasuredDistance is not { } metres || !_driver.TryRedirect(_rig.SightOrigin + _rig.SightDirection * metres)) _station.Announce("map.unreachable");
            else _station.Announce("periscope.drive_there", metres);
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

        bool CanSee(IBattleTarget target)
        {
            if (Tracked(target.Id)) return ClearTo(target, IdentifyRange); // the crew keeps an eye on what the periscope has shown it
            var range = Range;
            var way = target.AimPoint - _sockets.Periscope.position;
            if (_station.OnPeriscope && Vector3.Angle(_rig.SightDirection, way) <= _rig.FieldOfView) range *= PeriscopeFactor;
            var visibility = target.Visibility;
            visibility.Hidden &= !_revealed.Contains(target.Id);
            if (visibility.Hidden && _station.Role != CrewRole.Navigator) range = Mathf.Min(range, BaseSpotRange * HiddenShare); // finding it is the player's job, its shot must not give it away from afar
            return ClearTo(target, Detection.Range(range, visibility));
        }
    }
}
