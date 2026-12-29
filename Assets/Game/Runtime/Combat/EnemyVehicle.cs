using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.AI;

namespace TankDestroyer.Game
{
    /// <summary>One enemy: what it sees, whom it tells, when it shoots and when it is out. Everything else it shares with the player's tank.</summary>
    [DefaultExecutionOrder(-55)]
    [RequireComponent(typeof(TankChassis), typeof(TankTurret), typeof(VehicleHealth))]
    [RequireComponent(typeof(VehicleSignature), typeof(TankSockets))]
    public sealed class EnemyVehicle : MonoBehaviour, IBattleTarget, IMissileGuide
    {
        const float ScanSeconds = .2f, TellRange = 600, RememberTold = 5, OverturnedSeconds = 4, MachineGunReportSeconds = 1, FarthestKept = 700, OtherSideDeg = 35;
        static readonly Vector3 TankCrewCentre = new(0, 1.3f, 0);
        const float FireWithinDeg = .3f, WideFireWithinDeg = .8f;

        public EnemySpec Spec;
        [Tooltip("Patrol circuit, or posts to shoot from")] public Vector3[] Path;
        [Tooltip("Practice target: stands or drives along its path, sees nobody and never shoots")] public bool Passive;
        [Tooltip("After two hits it fights on from behind a low bank")] public bool TakesCover;
        [Tooltip("Drives around the player to shoot at his sides, a shot or two from each place")] public bool Flanks;
        [Tooltip("Hits in the ammunition it survives, and one more")] public int RackHits = 1;
        [Range(0, 1), Tooltip("Share of shots aimed at the tracks from the front and at the hull from the side")] public float WeakSpots;
        [Tooltip("Flee only: waits where it is")] public bool Halted;
        [Tooltip("Flee only, share of the top speed")] public float FleeShare = .5f;
        [SerializeField] float _aimHeight = 1.3f;

        TankChassis _chassis;
        TankTurret _turret;
        TankSockets _sockets;
        VehicleSignature _signature;
        Rigidbody _body;
        EnemyDriver _driver;
        EnemySpec _own;
        float _nextScanIn, _aiming, _overturned, _machineGunReportIn;
        float _seenAt = float.NegativeInfinity, _toldAt = float.NegativeInfinity;
        int _shotsHere, _hitsTaken, _rackHits;
        bool _exploded;
        Vector3 _aimsAt = TankCrewCentre, _aimsFrom;

        public int Id { get; private set; }
        public VehicleHealth Health { get; private set; }
        public EnemyState State { get; private set; }
        public bool SeesPlayer { get; private set; }
        /// <summary>Where it is heading to get at the player's side.</summary>
        public Vector3? FlankPlace => Alive ? _driver.FlankPlace : null;
        /// <summary>Where the player was last seen or heard of.</summary>
        public Vector3? KnownPlace { get; private set; }

        public TargetKind Kind => Spec.Kind;
        public Visibility Visibility => _signature.Current;

        public bool MachineGunHurts(Vector3 from, float penetrationMm)
        {
            var way = transform.InverseTransformDirection(Vector3.ProjectOnPlane(from - transform.position, transform.up));
            var side = way.x < 0 ? Vector3.left : Vector3.right;
            var end = way.z < 0 ? Vector3.back : Vector3.forward;
            return Hurts(side) || Hurts(end);

            bool Hurts(Vector3 normal) => Health.Armor.MachineGunHurts(PartLayout.ZoneOf(false, normal), Vector3.Angle(normal, way), penetrationMm);
        }

        public Vector3 AimPoint => transform.position + transform.up * _aimHeight;
        public Vector3 Velocity => _body.linearVelocity;
        public bool AimingAtPlayer => SeesPlayer && State is EnemyState.Aim or EnemyState.Fire;
        public bool Alive => State != EnemyState.Out;
        public TargetCondition Condition => Spec.Kind == TargetKind.Structure ? TargetCondition.OfBuilding(Health.StructureDamage) : TargetCondition.Of(Health.Parts, Health.Penetrations, Health.Rules.PenetrationsToKnockOut, WeaponWorks || Spec.Style == EnemyStyle.Flee);
        public Vector3? GuidePoint => Alive && SeesPlayer && Player ? Player.PlaceSeenFrom(_sockets.Gun.position, _aimsAt, _body) : null;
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
            _aimsAt = TankCrew.RandomPlace();
            _driver = new EnemyDriver(Spec, _chassis);
            _turret.OwnerId = Id;
            _turret.SpreadFactor = Spec.SpreadFactor;
            if (!_chassis.Engine.IsOn) _chassis.Engine.Toggle();
            foreach (var part in GetComponentsInChildren<Transform>(true)) part.gameObject.layer = LayerMask.NameToLayer("Enemy");
            if (Spec.Style == EnemyStyle.Fixed) // a mission puts it on the map after the navigation was made
            {
                var banks = gameObject.AddComponent<NavMeshObstacle>();
                banks.center = Vector3.up;
                banks.size = new Vector3(5.4f, 2, 5.4f);
                banks.carving = true;
            }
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

        /// <summary>Numbers of its own that may be changed without touching the others.</summary>
        public EnemySpec Learn()
        {
            if (_own) return _own;
            Spec = _own = Instantiate(Spec);
            _driver = new EnemyDriver(Spec, _chassis);
            return _own;
        }

        void OnDestroy()
        {
            if (_own) Destroy(_own);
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
            if (hit.Ammo != AmmoType.MachineGun)
            {
                if (_driver.InCover) Flanks = true; // the player shoots over it, no use digging in
                if (++_hitsTaken >= 2 && TakesCover) _driver.WantsCover = true;
                _driver.Leave();
            }
            if (Player && hit.ShooterId == Player.OwnerId) Tell(Player.transform.position);
        }

        /// <summary>An unarmed vehicle carries nothing that could explode.</summary>
        void OnAmmoRackHit() => _exploded = ++_rackHits >= RackHits && Spec.Style != EnemyStyle.Flee;

        void OnFired()
        {
            if (!Player) return;
            Player.ReportIncomingShot(Id, AimPoint, missile: _turret.LastFired == AmmoType.Missile);
            _driver.Leave();
            _aimsAt = NextPlace();
            if (Spec.Style == EnemyStyle.ShootAndMove && ++_shotsHere >= Spec.ShotsPerPost)
            {
                _shotsHere = 0;
                _driver.NextPost();
            }
        }

        /// <summary>From where it sees the player, in the coordinates of his hull.</summary>
        Vector3 FromPlayer => Vector3.ProjectOnPlane(Player.transform.InverseTransformDirection(transform.position - Player.transform.position), Vector3.up);

        /// <summary>Always the same spot would always break the same parts. A good gunner goes for the tracks when he sees only the strong front.</summary>
        Vector3 NextPlace()
        {
            var way = _aimsFrom = FromPlayer;
            if (Random.value >= WeakSpots) return TankCrew.RandomPlace();
            if (Vector3.Angle(Vector3.forward, way) < 40) return new Vector3(Random.value < .5f ? -1.5f : 1.5f, .55f, 3.2f);
            return Mathf.Abs(way.x) < Mathf.Abs(way.z) * .5f ? new Vector3(0, 1.2f, -3.4f) : new Vector3(Mathf.Sign(way.x) * 1.7f, 1.25f, Random.Range(-2.8f, 2.8f));
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            if (Passive) SeesPlayer = false;
            else Look(dt);
            _aiming = SeesPlayer ? _aiming + dt : 0;
            _overturned = transform.up.y < .3f ? _overturned + dt : 0;
            State = EnemyBrain.Next(State, new EnemyView
            {
                SeesPlayer = SeesPlayer, ToldAboutPlayer = !Passive && Time.time - _toldAt < RememberTold, WeaponWorks = WeaponWorks,
                CanMove = Spec.Style == EnemyStyle.Fixed || Health.Parts.CanDrive, Out = IsOut,
                SecondsAiming = _aiming, SecondsSinceSeen = Time.time - _seenAt
            }, Spec);
            if (State == EnemyState.Out)
            {
                GiveUp();
                return;
            }
            if (Spec.Style == EnemyStyle.Flee)
            {
                _chassis.Input = _driver.Flee(Path, Halted, FleeShare);
                _turret.Input = default;
                return;
            }
            if (Passive)
            {
                _chassis.Input = _driver.Compute(EnemyState.Patrol, null, Path);
                _turret.Input = default;
                return;
            }
            _driver.Flanks = Flanks;
            _driver.SeesPlayer = SeesPlayer;
            if (SeesPlayer && Player) _driver.PlayerFront = Player.transform.forward;
            _driver.GunYaw = _turret.TurretYaw;
            _driver.HullAims = !Health.Parts.Works(VehiclePart.TurretDrive);
            _chassis.Input = _driver.Compute(State, KnownPlace, Path);
            _turret.Input = Aim(dt);
        }

        bool WeaponWorks => Health.Parts.CannonWorks && (Spec.UsesMachineGun
            ? _turret.MachineGunWorks && _turret.Ammo.Count(AmmoType.MachineGun) > 0
            : _turret.Ammo.Count(_turret.Ammo.Loaded) > 0);

        bool IsOut => _overturned > OverturnedSeconds || (Spec.Kind == TargetKind.Structure
            ? Health.StructureDamage >= 1
            : KnockOut.EnemyIsOut(Health.Parts, Health.Penetrations, _exploded, Health.Rules.PenetrationsToKnockOut));

        float SightRange()
        {
            var range = Detection.Range(Spec.SpotRange, Player.Visibility);
            return SeesPlayer ? Mathf.Max(range, Mathf.Min(range * Spec.KeepSight, FarthestKept)) : range;
        }

        void Look(float dt)
        {
            _nextScanIn -= dt;
            if (_nextScanIn > 0) return;
            _nextScanIn = ScanSeconds;
            var eye = _sockets.Periscope.position;
            SeesPlayer = Player && !Player.Abandoned && Vector3.Distance(eye, Player.AimPoint) <= SightRange() && Player.CanBeSeenFrom(eye, _body);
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

            if (WeakSpots > 0 && Vector3.Angle(_aimsFrom, FromPlayer) > OtherSideDeg) _aimsAt = NextPlace(); // chosen for another side
            var eye = _sockets.Gun.position;
            var target = Spec.UsesMachineGun ? Player.AimPoint : Player.PlaceSeenFrom(eye, _aimsAt, _body);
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
            Player.ReportIncomingShot(Id, AimPoint, true);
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
            BattleEvents.Destroy(this, _exploded || Spec.Kind == TargetKind.Structure);
            if (Spec.Style != EnemyStyle.Fixed) // the launcher's banks have been cut out of the navigation since it appeared
            {
                var obstacle = gameObject.AddComponent<NavMeshObstacle>();
                obstacle.center = Vector3.up;
                obstacle.size = Vector3.Scale(new Vector3(3.6f, 2, 7), Health.LayoutScale);
                obstacle.carving = true;
            }
            BattleRegistry.Active.ReportKnockOut(this);
            enabled = false;
        }
    }
}
