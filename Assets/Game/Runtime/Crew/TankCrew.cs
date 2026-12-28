using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The only place that hands commands to the hull and the guns of the player's tank.</summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(CrewStation), typeof(AutoDriver), typeof(AutoGunner))]
    public sealed class TankCrew : MonoBehaviour
    {
        readonly Dictionary<int, float> _shooters = new();

        CrewStation _station;
        TankInput _input;
        AutoDriver _driver;
        AutoGunner _gunner;
        TankChassis _chassis;
        TankTurret _turret;
        Rigidbody _chassisBody;
        VehicleHealth _health;
        VehicleSignature _signature;
        AutoNavigator _navigator;
        ActiveProtection _protection;
        bool _warned;
        float _lastShotAt = float.NegativeInfinity, _cannonAt = float.NegativeInfinity, _directionAt = float.NegativeInfinity;

        public FieldRepair Repair { get; } = new();
        /// <summary>The gunner's job, runs beside the driver's.</summary>
        public FieldRepair TurretRepair { get; } = new();
        /// <summary>The battle is lost, the tank stands where it is.</summary>
        public bool Abandoned { get; private set; }
        public ChassisSource Source { get; private set; }
        public bool UnderFire => Time.time - _lastShotAt < _station.Skills.UnderFireSeconds;
        public Vector3 ThreatPosition { get; private set; }
        public int ThreatId { get; private set; } = -1;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            _driver = GetComponent<AutoDriver>();
            _gunner = GetComponent<AutoGunner>();
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
            _chassisBody = GetComponent<Rigidbody>();
            _health = GetComponent<VehicleHealth>();
            _navigator = GetComponent<AutoNavigator>();
            _signature = GetComponent<VehicleSignature>();
            _protection = GetComponent<ActiveProtection>();
        }

        void OnEnable()
        {
            BattleRegistry.Active.Player = this;
            BattleRegistry.Active.Removed += OnTargetRemoved;
            _station.Marks.Unmarked += OnUnmarked;
            _input.FollowPressed += ToggleFollow;
            _input.RepairPressed += StartRepair;
            _health.WasHit += OnHit;
            _protection.Intercepted += OnIntercepted;
        }

        void OnDisable()
        {
            if (BattleRegistry.Exists) BattleRegistry.Active.Removed -= OnTargetRemoved;
            _station.Marks.Unmarked -= OnUnmarked;
            _input.FollowPressed -= ToggleFollow;
            _input.RepairPressed -= StartRepair;
            _health.WasHit -= OnHit;
            _protection.Intercepted -= OnIntercepted;
        }

        public int OwnerId => _turret.OwnerId;
        public Vector3 AimPoint => transform.position + transform.up * 1.3f;
        /// <summary>A random place on the tank, in its own coordinates: hull, tracks or turret.</summary>
        public static Vector3 RandomPlace() => UnityEngine.Random.value < .65f
            ? new Vector3(UnityEngine.Random.Range(-1.6f, 1.6f), UnityEngine.Random.Range(.45f, 1.4f), UnityEngine.Random.Range(-3f, 3f))
            : new Vector3(UnityEngine.Random.Range(-1.1f, 1.1f), UnityEngine.Random.Range(1.6f, 2.25f), UnityEngine.Random.Range(-1.6f, 1.4f));

        /// <summary>That place in the world, or the middle of the tank when something covers it.</summary>
        public Vector3 PlaceSeenFrom(Vector3 eye, Vector3 local, Rigidbody ignore)
        {
            var place = transform.TransformPoint(local);
            return Ballistics.Raycast(eye, (place - eye).normalized, Vector3.Distance(eye, place), ignore, out var hit) && hit.rigidbody != _chassisBody ? AimPoint : place;
        }

        public Vector3 Velocity => _chassisBody.linearVelocity;
        public Visibility Visibility => _signature.Current;

        void OnIntercepted() => _station.Announce("aps.intercepted", _protection.Charges);

        /// <summary>Follow the target marked last; the same order again cancels it.</summary>
        public void ToggleFollow()
        {
            var orders = _station.Orders;
            var marked = _station.Marks.Last;
            if (orders.Kind == DriveOrderKind.Follow && (marked == null || marked == orders.FollowTargetId))
                orders.End(OrderEndReason.Cancelled);
            else if (marked is { } id) orders.Follow(id);
            else _station.Announce("follow.no_mark");
        }

        /// <summary>The most important disabled part. The tank stops first, driving straight on is forgotten.</summary>
        public void StartRepair()
        {
            if (Abandoned) return;
            var parts = _health.Parts;
            if (!Repair.Requested && FieldRepair.MostImportant(parts, FreeKits(true), true) is { } onHull) StartRepair(onHull);
            if (!TurretRepair.Requested)
            {
                // The gunner helps with what the fight needs and never takes the kit the engine will want. The rest is for the menu.
                var engineWaits = !parts.Works(VehiclePart.Engine) && Repair.Part != VehiclePart.Engine;
                var kits = FreeKits(false) - (engineWaits ? 1 : 0);
                if (FieldRepair.MostImportant(parts, kits, false) is { } onTurret
                    && (!Repair.Requested || onTurret is VehiclePart.Cannon or VehiclePart.TurretDrive)) StartRepair(onTurret);
            }
            if (!Repairing) _station.Announce(FieldRepair.MostImportant(_health.Parts, 1) == null ? CrewStatus.NothingToRepair(_health.Parts) : "repair.no_kit");
        }

        /// <returns>False when it cannot be repaired, usually because the last kit is taken.</returns>
        public bool StartRepair(VehiclePart part)
        {
            var hull = FieldRepair.OnHull(part);
            if (Abandoned || !Job(hull).Start(part, _health.Parts, FreeKits(hull))) return false;
            _station.Orders.ClearLastDirection();
            return true;
        }

        public int FreeKitsFor(VehiclePart part) => FreeKits(FieldRepair.OnHull(part));

        bool Repairing => Repair.Requested || TurretRepair.Requested;
        FieldRepair Job(bool hull) => hull ? Repair : TurretRepair;

        /// <summary>Kits not yet promised to the other job.</summary>
        int FreeKits(bool hull) => _health.Kits - (Job(!hull).Part is { } other && FieldRepair.NeedsKit(other) ? 1 : 0);

        void OnHit(HitReport hit)
        {
            if (hit.Armor.Outcome != HitOutcome.Penetrated || hit.Ammo == AmmoType.MachineGun || Abandoned) return;
            if (Repairing && !Repair.Delayed && !TurretRepair.Delayed) _station.Announce("repair.delayed"); // then the driver's line says it
            Repair.OnPenetrated();
            TurretRepair.OnPenetrated();
            if (!KnockOut.Helpless(_health.Parts))
            {
                _warned = false;
                return;
            }
            if (_warned && !BattleRegistry.Active.Won) Abandon();
            else _station.Announce("crew.helpless");
            _warned = true;
        }

        /// <summary>The same end as for enemies: a tank that can neither shoot nor move is given up.</summary>
        void Abandon()
        {
            Abandoned = true;
            Repair.Stop();
            _gunner.StandDown();
            TurretRepair.Stop();
            if (_chassis.Engine.IsOn) _chassis.Engine.Toggle();
        }

        /// <summary>The lesson goes on with a mended tank.</summary>
        public void TakeBack()
        {
            Abandoned = _warned = false;
            Repair.Stop();
            TurretRepair.Stop();
            if (!_chassis.Engine.IsOn) _chassis.Engine.Toggle();
        }

        void TickRepair(FieldRepair job)
        {
            if (job.Part is not { } part) return;
            var driving = _station.Role == CrewRole.Driver && _chassis.Engine.IsOn && (_input.PlayerDrive.Throttle != 0 || _input.PlayerDrive.Steer != 0);
            if (!job.Tick(Time.fixedDeltaTime, _chassis.Stationary, driving)) return;
            _health.Parts.RepairToDamaged(part);
            if (FieldRepair.NeedsKit(part)) _health.Kits--;
            _station.Announce("repair.done", CrewStatus.PartName(part, null, _station.Texts));
        }

        /// <summary>With the turret drive out the hull has to carry the gun there; null = no need.</summary>
        public Vector3? GunAim =>
            _health.Parts.Works(VehiclePart.TurretDrive) || !_health.Parts.CannonWorks || _station.Orders.HoldPosition ? null
            : _station.Role == CrewRole.Gunner ? _input.PlayerGun.AimPoint
            : _gunner.CurrentTarget is { } id ? BattleRegistry.Active.Find(id)?.AimPoint : null;

        /// <summary>What keeps the hull from moving, the engine last because it needs a kit.</summary>
        public RepairView RepairState
        {
            get
            {
                var parts = _health.Parts;
                VehiclePart? broken = !parts.Works(VehiclePart.LeftTrack) ? VehiclePart.LeftTrack
                    : !parts.Works(VehiclePart.RightTrack) ? VehiclePart.RightTrack
                    : !parts.Works(VehiclePart.Engine) ? VehiclePart.Engine : null;
                return new RepairView
                {
                    Repairing = Repair.Part ?? TurretRepair.Part, Delayed = Repair.Requested ? Repair.Delayed : TurretRepair.Delayed, Running = _chassis.Stationary, SecondsLeft = Repair.Requested ? Repair.SecondsLeft : TurretRepair.SecondsLeft,
                    Broken = broken, CanFix = broken is { } part && FieldRepair.CanRepair(part, parts, _health.Kits)
                };
            }
        }

        void OnTargetRemoved(int id)
        {
            EndFollowOf(id, OrderEndReason.TargetDestroyed);
            _station.Marks.Remove(id);
            _shooters.Remove(id);
        }

        void OnUnmarked(int id) => EndFollowOf(id, OrderEndReason.Unmarked);

        void EndFollowOf(int id, OrderEndReason reason)
        {
            if (_station.Orders.Kind == DriveOrderKind.Follow && _station.Orders.FollowTargetId == id) _station.Orders.End(reason);
        }

        public bool HasFiredAtUs(int id) => _shooters.TryGetValue(id, out var time) && Time.time - time < _station.Skills.RememberShooterSeconds;

        public bool CanBeSeenFrom(Vector3 eye, Rigidbody ignore)
        {
            var way = transform.position + Vector3.up * 1.5f - eye;
            return !Ballistics.Raycast(eye, way.normalized, way.magnitude, ignore, out var hit) || hit.rigidbody == _chassisBody;
        }

        public void ReportIncomingShot(int shooterId, Vector3 from, bool machineGun = false, bool missile = false)
        {
            if (Abandoned) return;
            Say(missile ? ContactReport.Missile(transform.position, transform.forward, from, _station.Texts) : Direction(shooterId, from), missile);
            _lastShotAt = _shooters[shooterId] = Time.time;
            // Nobody turns the side to a cannon because of a machine gun.
            if (machineGun && Time.time - _cannonAt < _station.Skills.RememberCannonSeconds) return;
            if (!machineGun) _cannonAt = Time.time;
            ThreatId = shooterId;
            ThreatPosition = from;
        }

        /// <summary>Somebody nobody has spotted shoots: at least the direction is known.</summary>
        string Direction(int shooterId, Vector3 from)
        {
            const float again = 8;
            if (_navigator.IsSpotted(shooterId) || BattleRegistry.Active.Find(shooterId) == null || Time.time - _directionAt < again) return null;
            _directionAt = Time.time;
            return ContactReport.Fire(transform.position, transform.forward, from, _station.Texts);
        }

        /// <summary>One message for both, the screen has room for one.</summary>
        void Say(string direction, bool important)
        {
            var remindEngine = !UnderFire && !_chassis.Engine.IsOn;
            if (direction != null) _station.Say(remindEngine ? $"{direction}, {_station.Texts.Get("crew.engine_off")}" : direction, important);
            else if (remindEngine) _station.Announce("crew.under_fire_engine_off");
        }

        void FixedUpdate()
        {
            if (Abandoned)
            {
                if (_chassis.Engine.IsOn) _chassis.Engine.Toggle(); // nobody is left to start it
                _chassis.Input = new DriveInput { Brake = true };
                _turret.Input = default;
                return;
            }
            _warned &= KnockOut.Helpless(_health.Parts);
            var orders = _station.Orders;
            if (!_chassis.Engine.IsOn) orders.ClearLastDirection(); // starting it later must not send the tank off
            else if (_station.Role == CrewRole.Driver)
                orders.ReportManualDrive(Time.fixedDeltaTime, _input.PlayerDrive.Throttle != 0 || _input.PlayerDrive.Steer != 0);

            TickRepair(Repair);
            TickRepair(TurretRepair);

            Source = ChassisArbiter.Resolve(new ChassisContext
            {
                Repairing = Repairing,
                GunNeedsHull = GunAim != null,
                Broken = !_health.Parts.CanDrive,
                PlayerRole = _station.Role,
                EngineOn = _chassis.Engine.IsOn,
                ElectricDrive = _chassis.ElectricDrive,
                HoldPosition = orders.HoldPosition,
                Order = orders.Kind,
                HasLastDirection = orders.LastDirection.HasValue,
                Stationary = _chassis.Stationary,
                UnderFire = UnderFire
            });
            _chassis.Input = Source == ChassisSource.Player ? _input.PlayerDrive : _driver.Compute(Source);

            if (_station.Role == CrewRole.Gunner)
            {
                _gunner.StandDown();
                _turret.SpreadFactor = _turret.DelayFactor = 1;
                _turret.Input = _input.TakeGun();
                return;
            }
            _turret.Input = _gunner.Compute();
            var skills = _station.Skills;
            var spread = CrewSkills.At(skills.GunnerSpread, skills.GunnerLevel);
            var precise = _gunner.CurrentTarget is { } target && _navigator.PreciseAim.Has(target); // the navigator's periscope helps
            _turret.SpreadFactor = precise ? 1 + (spread - 1) / 2 : spread;
            _turret.DelayFactor = precise ? 1 : CrewSkills.At(skills.GunnerDelay, skills.GunnerLevel);
        }
    }
}
