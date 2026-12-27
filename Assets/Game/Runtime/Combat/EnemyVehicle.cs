using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>One enemy: what it sees, whom it tells, when it shoots and when it is out. Everything else it shares with the player's tank.</summary>
    [DefaultExecutionOrder(-55)]
    [RequireComponent(typeof(TankChassis), typeof(TankTurret), typeof(VehicleHealth))]
    [RequireComponent(typeof(VehicleSignature), typeof(TankSockets))]
    public sealed class EnemyVehicle : MonoBehaviour, IBattleTarget, IMissileGuide
    {
        const float ScanSeconds = .2f, TellRange = 600, RememberTold = 5, OverturnedSeconds = 4, MachineGunReportSeconds = 1;
        const float FireWithinDeg = .3f, WideFireWithinDeg = .8f;

        public EnemySpec Spec;
        [Tooltip("Patrol circuit, or posts to shoot from")] public Vector3[] Path;
        [SerializeField] float _aimHeight = 1.3f;

        TankChassis _chassis;
        TankTurret _turret;
        TankSockets _sockets;
        VehicleSignature _signature;
        Rigidbody _body;
        EnemyDriver _driver;
        float _nextScanIn, _aiming, _overturned, _machineGunReportIn;
        float _seenAt = float.NegativeInfinity, _toldAt = float.NegativeInfinity;
        int _shotsHere;
        bool _exploded;

        public int Id { get; private set; }
        public VehicleHealth Health { get; private set; }
        public EnemyState State { get; private set; }
        public bool SeesPlayer { get; private set; }
        /// <summary>Where the player was last seen or heard of.</summary>
        public Vector3? KnownPlace { get; private set; }

        public TargetKind Kind => Spec.Kind;
        public Visibility Visibility => _signature.Current;
        public Vector3 AimPoint => transform.position + transform.up * _aimHeight;
        public Vector3 Velocity => _body.linearVelocity;
        public bool AimingAtPlayer => SeesPlayer && State is EnemyState.Aim or EnemyState.Fire;
        public bool Alive => State != EnemyState.Out;
        public Vector3? GuidePoint => Alive && SeesPlayer && Player ? Player.AimPoint : null;
        static TankCrew Player => BattleRegistry.Active.Player;

        void Awake()
        {
            Id = BattleRegistry.NewId();
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
            _sockets = GetComponent<TankSockets>();
            _signature = GetComponent<VehicleSignature>();
            _body = GetComponent<Rigidbody>();
            Health = GetComponent<VehicleHealth>();
            _driver = new EnemyDriver(Spec, _chassis);
            _turret.OwnerId = Id;
            _turret.SpreadFactor = Spec.SpreadFactor;
            if (!_chassis.Engine.IsOn) _chassis.Engine.Toggle();
            foreach (var part in GetComponentsInChildren<Transform>(true)) part.gameObject.layer = LayerMask.NameToLayer("Enemy");
        }

        void OnEnable()
        {
            if (Alive) BattleRegistry.Active.Register(this);
            _turret.CannonFired += OnFired;
            Health.WasHit += OnHit;
            Health.AmmoRackHit += OnAmmoRackHit;
        }

        void OnDisable()
        {
            if (BattleRegistry.Exists) BattleRegistry.Active.Unregister(this);
            _turret.CannonFired -= OnFired;
            Health.WasHit -= OnHit;
            Health.AmmoRackHit -= OnAmmoRackHit;
        }

        /// <summary>Somebody else knows where the player is.</summary>
        public void Tell(Vector3 place)
        {
            _toldAt = Time.time;
            if (!SeesPlayer) KnownPlace = place;
        }

        void OnHit(HitReport hit)
        {
            BattleRegistry.Active.ReportHit(this, hit);
            if (Player && hit.ShooterId == Player.OwnerId) Tell(Player.transform.position);
        }

        void OnAmmoRackHit() => _exploded = true;

        void OnFired()
        {
            if (!Player) return;
            Player.ReportIncomingShot(Id, AimPoint);
            if (_turret.LastFired == AmmoType.Missile) Player.ReportMissile(AimPoint);
            if (Spec.Style == EnemyStyle.ShootAndMove && ++_shotsHere >= Spec.ShotsPerPost)
            {
                _shotsHere = 0;
                _driver.NextPost();
            }
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            Look(dt);
            _aiming = SeesPlayer ? _aiming + dt : 0;
            _overturned = transform.up.y < .3f ? _overturned + dt : 0;
            State = EnemyBrain.Next(State, new EnemyView
            {
                SeesPlayer = SeesPlayer, ToldAboutPlayer = Time.time - _toldAt < RememberTold, WeaponWorks = WeaponWorks,
                CanMove = Spec.Style == EnemyStyle.Fixed || Health.Parts.CanDrive, Out = IsOut,
                SecondsAiming = _aiming, SecondsSinceSeen = Time.time - _seenAt
            }, Spec);
            if (State == EnemyState.Out)
            {
                GiveUp();
                return;
            }
            _chassis.Input = _driver.Compute(State, KnownPlace, Path);
            _turret.Input = Aim(dt);
        }

        bool WeaponWorks => Health.Parts.CannonWorks && (Spec.UsesMachineGun
            ? _turret.MachineGunWorks && _turret.Ammo.Count(AmmoType.MachineGun) > 0
            : _turret.Ammo.Count(_turret.Ammo.Loaded) > 0);

        bool IsOut => _overturned > OverturnedSeconds || (Spec.Kind == TargetKind.Structure
            ? Health.StructureDamage >= 1
            : KnockOut.EnemyIsOut(Health.Parts, Health.Penetrations, _exploded, Health.Rules.PenetrationsToKnockOut));

        void Look(float dt)
        {
            _nextScanIn -= dt;
            if (_nextScanIn > 0) return;
            _nextScanIn = ScanSeconds;
            var eye = _sockets.Periscope.position;
            SeesPlayer = Player && Vector3.Distance(eye, Player.AimPoint) <= Detection.Range(Spec.SpotRange, Player.Visibility) && Player.CanBeSeenFrom(eye, _body);
            if (!SeesPlayer) return;
            _seenAt = Time.time;
            KnownPlace = Player.transform.position;
            if (!Spec.SharesContacts) return;
            foreach (var target in BattleRegistry.Active.Targets)
                if (target is EnemyVehicle friend && friend != this && Vector3.Distance(friend.transform.position, transform.position) <= TellRange)
                    friend.Tell(Player.transform.position);
        }

        GunInput Aim(float dt)
        {
            if (State is EnemyState.Patrol or EnemyState.Retreat || KnownPlace is not { } place) return default;
            if (!SeesPlayer) return new GunInput { AimPoint = place + Vector3.up };

            var eye = _sockets.Gun.position;
            var target = Player.AimPoint;
            var guided = _turret.Weapons.Guided;
            if (!Spec.UsesMachineGun && !guided) target += Player.Velocity * (Vector3.Distance(eye, target) / _turret.Weapons.MuzzleSpeed);
            var fire = State == EnemyState.Fire && _driver.AtPost(Path) && Player.CanBeSeenFrom(eye, _body)
                       && _turret.AimErrorDeg < (guided || Spec.UsesMachineGun ? WideFireWithinDeg : FireWithinDeg);
            if (fire && Spec.UsesMachineGun) ReportMachineGun(dt);
            return new GunInput { AimPoint = target, FireCannon = fire && !Spec.UsesMachineGun, FireMachineGun = fire && Spec.UsesMachineGun };
        }

        void ReportMachineGun(float dt)
        {
            _machineGunReportIn -= dt;
            if (_machineGunReportIn > 0) return;
            _machineGunReportIn = MachineGunReportSeconds;
            Player.ReportIncomingShot(Id, AimPoint);
        }

        /// <summary>The wreck stays where it is, as an obstacle and as cover.</summary>
        void GiveUp()
        {
            _chassis.Input = new DriveInput { Brake = true };
            _turret.Input = default;
            if (_chassis.Engine.IsOn) _chassis.Engine.Toggle();
            var burnt = new MaterialPropertyBlock();
            burnt.SetColor("_BaseColor", new Color(.06f, .06f, .06f));
            foreach (var part in GetComponentsInChildren<Renderer>()) part.SetPropertyBlock(burnt);
            Flash.Show(AimPoint, _exploded || Spec.Kind == TargetKind.Structure ? 6 : 2.5f, new Color(1f, .6f, .2f, .9f));
            BattleRegistry.Active.ReportKnockOut(this);
            enabled = false;
        }
    }
}
