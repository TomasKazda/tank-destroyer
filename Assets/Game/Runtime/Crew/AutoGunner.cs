using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Works the cannon while the player sits elsewhere.</summary>
    [RequireComponent(typeof(CrewStation), typeof(TankTurret), typeof(AutoNavigator))]
    public sealed class AutoGunner : MonoBehaviour
    {
        const float FireWithinDeg = .3f;

        readonly List<TargetView> _views = new();
        CrewStation _station;
        TankInput _input;
        TankTurret _turret;
        TankSockets _sockets;
        TankCrew _crew;
        AutoNavigator _navigator;
        Rigidbody _body;

        public FireMode Mode { get; private set; } = FireMode.Defend;
        public int? CurrentTarget { get; private set; }

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            _turret = GetComponent<TankTurret>();
            _sockets = GetComponent<TankSockets>();
            _crew = GetComponent<TankCrew>();
            _navigator = GetComponent<AutoNavigator>();
            _body = GetComponent<Rigidbody>();
        }

        void OnEnable() => _input.FireModePressed += CycleMode;
        void OnDisable() => _input.FireModePressed -= CycleMode;

        public void CycleMode() => Mode = (FireMode)(((int)Mode + 1) % 3);

        /// <summary>The player took the seat.</summary>
        public void StandDown() => CurrentTarget = null;

        public GunInput Compute()
        {
            _views.Clear();
            foreach (var t in BattleRegistry.Active.Targets)
                _views.Add(new TargetView
                {
                    Id = t.Id, Position = t.AimPoint, Distance = Vector3.Distance(transform.position, t.AimPoint),
                    Spotted = _navigator.IsSpotted(t.Id), Marked = _station.Marks.IsMarked(t.Id),
                    FiredAtUs = _crew.HasFiredAtUs(t.Id), AimingAtUs = t.AimingAtPlayer
                });

            var chosen = GunnerBrain.Choose(_views, Mode);
            var alreadyAiming = chosen.HasValue && chosen == CurrentTarget; // the aim error still belongs to the old target
            CurrentTarget = chosen;
            if (chosen == null) return default;

            var target = BattleRegistry.Active.Find(chosen.Value);
            var eye = _sockets.Gun.position;
            var flight = Vector3.Distance(eye, target.AimPoint) / _turret.Weapons.MuzzleSpeed;
            var aim = target.AimPoint + target.Velocity * flight;
            return new GunInput
            {
                AimPoint = aim,
                FireCannon = alreadyAiming && _turret.AimErrorDeg < FireWithinDeg && BattleRegistry.ClearLine(eye, aim, target, _body)
            };
        }
    }
}
