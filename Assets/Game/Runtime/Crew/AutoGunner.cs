using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Works the cannon while the player sits elsewhere.</summary>
    [RequireComponent(typeof(CrewStation), typeof(TankTurret), typeof(AutoNavigator))]
    public sealed class AutoGunner : MonoBehaviour
    {
        const float FireWithinDeg = .3f, MachineGunWithinDeg = .6f, BlockedAfterSeconds = 2, BarrelStuckSeconds = 3, ForgetStuckMetres = 1, ForgetStuckDeg = 5;

        readonly List<TargetView> _views = new();
        readonly Dictionary<int, float> _hiddenFor = new();
        CrewStation _station;
        TankInput _input;
        TankTurret _turret;
        TankSockets _sockets;
        TankCrew _crew;
        AutoNavigator _navigator;
        VehicleHealth _health;
        Rigidbody _body;
        readonly HashSet<int> _stuck = new(); // from where the tank stands now
        Pose _stuckAt;
        bool _changedSinceShot;
        float _barrelStuckFor;
        GunnerBlock _announced;

        public FireMode Mode { get; private set; } = FireMode.Defend;
        public int? CurrentTarget { get; private set; }
        public GunnerBlock Block { get; private set; }

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            _turret = GetComponent<TankTurret>();
            _sockets = GetComponent<TankSockets>();
            _crew = GetComponent<TankCrew>();
            _navigator = GetComponent<AutoNavigator>();
            _health = GetComponent<VehicleHealth>();
            _body = GetComponent<Rigidbody>();
        }

        void OnEnable()
        {
            _input.FireModePressed += CycleMode;
            _turret.CannonFired += OnFired;
        }

        void OnDisable()
        {
            _input.FireModePressed -= CycleMode;
            _turret.CannonFired -= OnFired;
        }

        void OnFired() => _changedSinceShot = false;

        public void Choose(FireMode mode) => Mode = mode;
        public void CycleMode() => Mode = (FireMode)(((int)Mode + 1) % 3);

        /// <summary>The player took the seat.</summary>
        public void StandDown()
        {
            CurrentTarget = null;
            SetBlock(GunnerBlock.None);
        }

        public GunInput Compute()
        {
            _views.Clear();
            if (_stuck.Count > 0 && (Vector3.Distance(_stuckAt.position, transform.position) > ForgetStuckMetres || Quaternion.Angle(_stuckAt.rotation, transform.rotation) > ForgetStuckDeg)) _stuck.Clear();
            var cannonNeeded = false;
            foreach (var t in BattleRegistry.Active.Targets)
            {
                var distance = Vector3.Distance(transform.position, t.AimPoint);
                var marked = _station.Marks.IsMarked(t.Id);
                var ammo = _turret.Ammo.BestFor(t.Kind, marked, distance,
                    _turret.MachineGunWorks && t.MachineGunHurts(_sockets.Gun.position, _turret.Weapons.PenetrationMm[(int)AmmoType.MachineGun]));
                if (ammo is { } shell && shell != AmmoType.MachineGun && !_health.Parts.CannonWorks)
                {
                    ammo = null;
                    cannonNeeded = true;
                }
                _views.Add(new TargetView
                {
                    Id = t.Id, Position = t.AimPoint, Distance = distance, Ammo = ammo,
                    Spotted = _navigator.IsSpotted(t.Id), Marked = marked, FirstChoice = _station.Marks.Last == t.Id, Blocked = IsBlocked(t) || IsStuck(t.Id),
                    FiredAtUs = _crew.HasFiredAtUs(t.Id), AimingAtUs = t.AimingAtPlayer
                });
            }

            var chosen = GunnerBrain.Choose(_views, Mode, out var lacksAmmo);
            SetBlock(!lacksAmmo ? GunnerBlock.None : cannonNeeded ? GunnerBlock.CannonBroken
                : _turret.Ammo.SavesReserve ? GunnerBlock.SavingReserve : GunnerBlock.NoAllowedAmmo);
            var alreadyAiming = chosen.HasValue && chosen == CurrentTarget; // the aim error still belongs to the old target
            CurrentTarget = chosen;
            if (chosen == null) return default;

            var target = BattleRegistry.Active.Find(chosen.Value);
            var eye = _sockets.Gun.position;
            var flight = Vector3.Distance(eye, target.AimPoint) / _turret.Weapons.MuzzleSpeed;
            var aim = target.AimPoint + target.Velocity * flight;
            if (!_health.Parts.Works(VehiclePart.TurretDrive) && _turret.AimErrorDeg > MachineGunWithinDeg) SetBlock(
                _health.Kits <= 0 ? GunnerBlock.TurretStuckForGood
                : FieldRepair.MostImportant(_health.Parts, _health.Kits - (_health.Parts.Works(VehiclePart.Engine) ? 0 : 1), false) == VehiclePart.TurretDrive ? GunnerBlock.TurretStuck : GunnerBlock.TurretStuckChoose);
            var view = _views.Find(v => v.Id == chosen);
            _barrelStuckFor = alreadyAiming && _turret.BarrelBlocked && _turret.AimErrorDeg > (view.Ammo == AmmoType.MachineGun ? MachineGunWithinDeg : FireWithinDeg) ? _barrelStuckFor + Time.fixedDeltaTime : 0;
            if (_barrelStuckFor > BarrelStuckSeconds && _stuck.Add(chosen.Value)) _stuckAt = new Pose(transform.position, transform.rotation);
            if (alreadyAiming && !_turret.BarrelBlocked && _turret.AimErrorDeg < FireWithinDeg) _stuck.Remove(chosen.Value);
            if (view.Blocked) SetBlock(IsStuck(chosen.Value) ? GunnerBlock.BarrelStuck : GunnerBlock.NoClearShot);
            var machineGun = view.Ammo == AmmoType.MachineGun;
            if (!machineGun) Load(view.Ammo.Value, view.Marked);
            var clear = alreadyAiming && _turret.AimErrorDeg < (machineGun ? MachineGunWithinDeg : FireWithinDeg)
                                      && BattleRegistry.ClearLine(eye, aim, target, _body);
            return new GunInput { AimPoint = aim, FireMachineGun = clear && machineGun, FireCannon = clear && !machineGun && _turret.Ammo.MayUse(_turret.Ammo.Loaded, view.Marked) };
        }

        /// <summary>A tree or a wall beside the tank keeps the barrel from getting there.</summary>
        bool IsStuck(int id) => _stuck.Contains(id);

        /// <summary>The periscope sees over what stops a shell. A moment behind something does not count.</summary>
        bool IsBlocked(IBattleTarget target)
        {
            if (!_navigator.IsSpotted(target.Id) || BattleRegistry.ClearLine(_sockets.Gun.position, target.AimPoint, target, _body)) return _hiddenFor.Remove(target.Id) && false;
            _hiddenFor.TryGetValue(target.Id, out var before);
            return (_hiddenFor[target.Id] = before + Time.fixedDeltaTime) > BlockedAfterSeconds;
        }

        /// <summary>
        /// A shell that is ready and allowed goes out first, the better type is loaded after it. One change
        /// per shot is enough, unless what is in the gun may not be used on this target.
        /// </summary>
        void Load(AmmoType wanted, bool marked)
        {
            if (_turret.Ammo.Loaded == wanted) return;
            if (_turret.Ammo.MayUse(_turret.Ammo.Loaded, marked) && (_changedSinceShot || _turret.ReloadRemaining <= 0)) return;
            _turret.SelectAmmo(wanted);
            _changedSinceShot = true;
        }

        /// <summary>Each reason is said once, until something changes.</summary>
        void SetBlock(GunnerBlock block)
        {
            Block = block;
            if (block == _announced) return;
            _announced = block;
            if (block == GunnerBlock.SavingReserve) _station.Announce("crew.saves_reserve");
            else if (block == GunnerBlock.NoAllowedAmmo) _station.Announce("crew.no_ammo");
        }
    }
}
