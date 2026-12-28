using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace TankDestroyer.Game
{
    /// <summary>Sets up a mission from its definition, sends the waves and notices the end. Ends exactly once.</summary>
    [DefaultExecutionOrder(100)] // after the vehicles have acted
    public sealed class MissionDirector : MonoBehaviour
    {
        const float SecondsAfterEnd = 4, DropHeight = .3f, WreckOnBridgeSeconds = 8, StuckSeconds = 75, StuckMetres = 5, HiddenSeconds = 5, SettleSeconds = .5f, AreaMargin = 60, Apart = 12;

        [Tooltip("Played when the scene is started directly")] public MissionDefinition Default;
        public VehicleHealth Player;
        public BridgeLine Line;

        readonly Dictionary<EnemyVehicle, int> _waveOf = new();
        WaveSchedule _waves;
        CrewStation _station;
        TankCrew _crew;
        TankTurret _turret;
        TankSockets _sockets;
        readonly Dictionary<Transform, float> _onBridge = new();
        bool _hadMainTank, _withdrawn, _mainTankStuck;
        float _siteHiddenFor, _mainTankLeft = float.PositiveInfinity, _mainTankIdle, _shellFlewAt = float.NegativeInfinity;
        float _started, _endedAt;

        public MissionDefinition Mission { get; private set; }
        /// <summary>Enemies and numbers of the chosen difficulty.</summary>
        public DifficultySetup Setup { get; private set; }
        public MissionEnd Result { get; private set; }
        public MissionResult Report { get; private set; }
        /// <summary>The player's tank at the end of the mission.</summary>
        public VehicleCondition TankAfter { get; private set; }
        /// <summary>The last seconds are over, the debriefing comes.</summary>
        public bool Finished { get; private set; }
        public EnemyVehicle Site { get; private set; }
        public EnemyVehicle MainTank { get; private set; }
        /// <summary>Null in the other missions.</summary>
        public PursuitWatch Pursuit { get; private set; }
        public int Wave => _waves?.Current ?? 0;
        public event Action<MissionEnd> Ended;

        /// <summary>Where the hidden site may be, for the map; never where it is.</summary>
        public (Vector3 centre, float radius)? SearchArea
        {
            get
            {
                if (!Mission || Mission.SitePlaces.Length == 0) return null;
                var centre = Vector3.zero;
                foreach (var place in Mission.SitePlaces) centre += place / Mission.SitePlaces.Length;
                var radius = 0f;
                foreach (var place in Mission.SitePlaces) radius = Mathf.Max(radius, Vector3.Distance(centre, place));
                return (centre, radius + AreaMargin);
            }
        }

        void Start()
        {
            var chosen = GameSession.Mission ? GameSession.Mission : Default;
            if (Mission || !chosen || GameSession.Lesson) return;
            PutPlayer(Player, chosen.PlayerStart, chosen.PlayerYaw);
            if (GameSession.Mission) Loadout.Apply(Player, GameSession.Campaign.Garage, GameSession.Campaign.Tank, GameSession.Campaign.Garage.Rules);
            Begin(chosen, Player, Line, GameSession.Difficulty);
        }

        internal static void PutPlayer(VehicleHealth player, Vector3 start, float yaw)
        {
            var body = player.GetComponent<Rigidbody>();
            var place = Ground(start, body);
            var turn = Quaternion.Euler(0, yaw, 0);
            player.transform.SetPositionAndRotation(place, turn);
            body.position = place;
            body.rotation = turn;
        }

        public void Begin(MissionDefinition mission, VehicleHealth player, BridgeLine line, Difficulty difficulty = Difficulty.Easy)
        {
            Mission = mission;
            Setup = mission.At(difficulty);
            Player = player;
            Line = line;
            _station = player.GetComponent<CrewStation>();
            _crew = player.GetComponent<TankCrew>();
            _turret = player.GetComponent<TankTurret>();
            _sockets = player.GetComponent<TankSockets>();
            _waves = new WaveSchedule(Setup.Waves, Setup.WaveTimeout, mission.WavePause);
            _started = Time.time;
            Report = new MissionResult { Enemies = Setup.Enemies.Length + (mission.SitePrefab ? 1 : 0) };
            _turret.CannonFired += CountShot;
            BattleRegistry.Active.TargetHit += CountHit;
            BattleRegistry.Active.TargetKnockedOut += CountKnockOut;

            if (mission.SitePrefab)
            {
                Site = Spawn(mission.SitePrefab, new[] { mission.SitePlaces[Random.Range(0, mission.SitePlaces.Length)] });
                Teach(Site);
                Site.Health.StructureStrength = Setup.SiteStrength;
                Site.GetComponent<TankTurret>().DelayFactor = Setup.SiteReload;
            }
            if (mission.SafeRoute.Length > 0)
            {
                var offer = player.gameObject.AddComponent<RouteOffer>();
                offer.Begin(mission.SafeRoute);
                offer.Goal = SearchArea?.centre;
            }
            SendWave(1);
        }

        void OnDestroy()
        {
            if (_turret) _turret.CannonFired -= CountShot;
            if (!BattleRegistry.Exists) return;
            BattleRegistry.Active.TargetHit -= CountHit;
            BattleRegistry.Active.TargetKnockedOut -= CountKnockOut;
        }

        void CountShot() => Report.Shots++;
        void CountKnockOut(IBattleTarget target) => Report.Knocked++;

        void CountHit(IBattleTarget target, HitReport hit)
        {
            if (hit.ShooterId == _turret.OwnerId && hit.Ammo != AmmoType.MachineGun) Report.Hits++;
        }

        /// <summary>The player gives the mission up.</summary>
        public void Withdraw() => _withdrawn = true;

        void SendWave(int wave)
        {
            bool main = false, behind = false;
            var flankers = Setup.Flankers;
            foreach (var group in Setup.Enemies)
            {
                if (group.Wave != wave) continue;
                var enemy = Spawn(group.Prefab, group.Path);
                Arm(enemy, group);
                enemy.Flanks = enemy.Kind == TargetKind.Tank && enemy.Spec.Style == EnemyStyle.Patrol && flankers-- > 0;
                _waveOf[enemy] = wave;
                behind |= group.Behind;
                enemy.GetComponent<TankTurret>().DelayFactor = group.ReloadFactor;
                if (!group.MainTank) continue;
                enemy.Health.Compartments |= Setup.MainProtected;
                if (Setup.MainProtected && Mission.Goal == MissionGoal.Pursuit) enemy.Health.HolesPerDamage = 2; // it is seen from behind most of the time
                MainTank = enemy;
                main = _hadMainTank = true;
                if (Mission.Goal != MissionGoal.Pursuit) continue;
                enemy.FleeShare = Setup.FleeKmh / enemy.GetComponent<TankChassis>().TopSpeedKmh;
                Pursuit = enemy.gameObject.AddComponent<PursuitWatch>();
                Pursuit.Begin(enemy, Mission.Halts);
                Pursuit.Said += key => _station.Announce(key);
            }
            if (wave == 1) return;
            if (main && behind) _station.Announce("mission.main_tank.behind");
            else if (main) _station.Announce("mission.main_tank");
            else if (behind) _station.Announce("mission.wave.behind", wave, Setup.Waves);
            else _station.Announce("mission.wave", wave, Setup.Waves);
        }

        void Teach(EnemyVehicle enemy)
        {
            const float farthest = 600;
            if (Setup.EnemySight == 1 && Setup.EnemySkill == 1) return;
            var spec = enemy.Learn();
            spec.SearchSeconds = Setup.EnemyMemory;
            spec.SharesContacts |= Setup.Radio;
            if (spec.Style != EnemyStyle.Fixed) spec.KeepSight = Setup.KeepSight; // whoever backs off from the site must be able to get away
            spec.SpotRange = Mathf.Min(farthest, spec.SpotRange * Setup.EnemySight);
            spec.AimSeconds /= Setup.EnemySkill;
            enemy.GetComponent<TankTurret>().SpreadFactor = spec.SpreadFactor /= Setup.EnemySkill;
        }

        /// <summary>Tanks of the harder difficulties have better guns and fronts and know what cover is for.</summary>
        void Arm(EnemyVehicle enemy, EnemyGroup group)
        {
            Teach(enemy);
            if (enemy.Kind != TargetKind.Tank) return;
            enemy.GetComponent<TankTurret>().PenetrationFactor = Setup.TankPenetration;
            enemy.TakesCover = Setup.TakesCover;
            enemy.WeakSpots = Setup.WeakSpots;
            enemy.RackHits = Setup.RackHits + (group.MainTank && Setup.RackHits > 1 ? 1 : 0);
            if (group.Front <= 1 && !group.Era && group.Armor == 1) return;
            var build = enemy.Health.Build.Copy();
            build.ThicknessScale = group.Armor;
            build.Thickness[(int)ArmorZone.HullFront] = build.Thickness[(int)ArmorZone.TurretFront] = group.Front;
            build.Era[(int)ArmorZone.HullFront] = group.Era;
            enemy.Health.Equip(build);
        }

        EnemyVehicle Spawn(GameObject prefab, Vector3[] path)
        {
            var way = path.Length > 1 ? Vector3.ProjectOnPlane(path[1] - path[0], Vector3.up) : Vector3.back;
            var enemy = Instantiate(prefab, Ground(FreePlace(path[0]), null), Quaternion.LookRotation(way), transform).GetComponent<EnemyVehicle>();
            enemy.Path = path.Length > 1 ? path : Array.Empty<Vector3>();
            return enemy;
        }

        /// <summary>Two groups may come the same way, and a wreck may stand there: the next one starts beside them.</summary>
        Vector3 FreePlace(Vector3 wanted)
        {
            if (Free(wanted)) return wanted;
            for (var ring = Apart; ring <= 4 * Apart; ring += Apart)
                for (var angle = 0; angle < 360; angle += 45)
                {
                    var place = wanted + Quaternion.Euler(0, angle, 0) * Vector3.forward * ring;
                    if (NavMesh.SamplePosition(Ground(place, null), out var hit, 2, NavMesh.AllAreas) && Free(hit.position)) return hit.position;
                }
            return wanted;

            bool Free(Vector3 place)
            {
                foreach (var enemy in FindObjectsByType<EnemyVehicle>())
                    if (Vector3.ProjectOnPlane(enemy.transform.position - place, Vector3.up).magnitude < Apart - 1) return false;
                return Vector3.ProjectOnPlane(Player.transform.position - place, Vector3.up).magnitude >= Apart - 1;
            }
        }

        static Vector3 Ground(Vector3 place, Rigidbody ignore) =>
            Ballistics.Raycast(place + Vector3.up * 100, Vector3.down, 300, ignore, out var hit) ? hit.point + Vector3.up * DropHeight : place;

        void FixedUpdate()
        {
            if (!Mission) return;
            if (Result != MissionEnd.None)
            {
                if (!Finished && Time.time - _endedAt >= SecondsAfterEnd) Leave();
                return;
            }
            if (_waves.Tick(Time.fixedDeltaTime, AliveInWave(_waves.Current))) SendWave(_waves.Current);
            ClearBridge();
            WatchMainTank();
            var end = MissionRules.Evaluate(Mission.Goal, Look());
            if (end != MissionEnd.None) End(end);
        }

        /// <summary>A wreck in the middle of the only bridge falls into the river, or nobody could cross any more.</summary>
        void ClearBridge()
        {
            if (!Line) return;
            foreach (var wreck in BattleRegistry.Active.Wrecks)
            {
                if (!wreck || !Line.OnDeck(wreck.position)) continue;
                _onBridge.TryGetValue(wreck, out var since);
                _onBridge[wreck] = since + Time.fixedDeltaTime;
                if (_onBridge[wreck] > WreckOnBridgeSeconds) Destroy(wreck.gameObject);
            }
        }

        /// <summary>Moving to and fro in one place is not getting anywhere either, only coming closer to its goal is.</summary>
        void WatchMainTank()
        {
            if (Pursuit || !MainTank || MainTank.Path.Length == 0) return;
            var left = Vector3.Distance(MainTank.transform.position, MainTank.Path[^1]);
            _mainTankIdle = left < _mainTankLeft - StuckMetres ? 0 : _mainTankIdle + Time.fixedDeltaTime;
            if (_mainTankIdle == 0) _mainTankLeft = left;
            _mainTankStuck = _mainTankIdle > StuckSeconds;
        }

        int AliveInWave(int wave)
        {
            var alive = 0;
            foreach (var (enemy, itsWave) in _waveOf)
                if (enemy && enemy.Alive && itsWave == wave) alive++;
            return alive;
        }

        MissionView Look()
        {
            var ammo = _turret.Ammo;
            if (Projectile.InFlight(_turret.OwnerId)) _shellFlewAt = Time.time; // what it hit needs a moment to notice
            var view = new MissionView
            {
                ShellInFlight = Time.time - _shellFlewAt < SettleSeconds,
                Abandoned = _crew.Abandoned, Withdrawn = _withdrawn, Kits = Player.Kits,
                EngineWorks = Player.Parts.Works(VehiclePart.Engine), CannonWorks = Player.Parts.CannonWorks,
                Shells = ammo.Count(AmmoType.ArmorPiercing) + ammo.Count(AmmoType.Heat) + ammo.Count(AmmoType.HighExplosive)
            };
            if (Mission.Goal == MissionGoal.DestroySite)
            {
                view.SiteDestroyed = !Site || !Site.Alive;
                if (view.SiteDestroyed) return view;
                view.DistanceToSite = Vector3.Distance(_sockets.Gun.position, Site.AimPoint);
                var hidden = Ballistics.LandBetween(_sockets.Gun.position, Site.AimPoint, Site.transform); // other vehicles come and go
                _siteHiddenFor = hidden ? _siteHiddenFor + Time.fixedDeltaTime : 0;
                view.SiteInSight = _siteHiddenFor < HiddenSeconds;
                return view;
            }
            if (!_hadMainTank) return view;
            view.MainTankOut = !MainTank || !MainTank.Alive;
            if (!MainTank) return view;
            view.MainTankImmobile = !MainTank.Health.Parts.CanDrive || _mainTankStuck || Pursuit && Pursuit.Stuck;
            view.MainTankRetreats = MainTank.State == EnemyState.Retreat;
            view.MainTankCrossed = Pursuit ? Pursuit.Escaped : Line && Line.Crossed(MainTank.transform.position);
            return view;
        }

        void End(MissionEnd end)
        {
            Result = Report.End = end;
            Report.Seconds = Time.time - _started;
            _endedAt = Time.time;
            TankAfter = Player.Capture();
            _station.GetComponent<PauseController>().Lock();
            GameSession.BookResult(Report, TankAfter);
            Ended?.Invoke(end);
        }

        void Leave()
        {
            Finished = true;
            GameSession.ReturnToBase();
        }
    }
}
