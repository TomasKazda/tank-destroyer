using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>
    /// Not a test but a measurement: the crew plays missions with a stand-in for the player who only looks around, marks
    /// everything he sees and repairs. Lines of Temp/measure.txt: mission;runs;difficulty;vehicle level;training;hand;trace. A higher level comes with steel fronts of 220 and 240 mm.
    /// "hand" stands for a player who shoots himself: aims at the turrets, which show above every bank, and has the sides armored too. "hand;trace" also writes every five seconds what everybody does to Temp/trace.txt. Results in Temp/missions.txt, with the missiles of the site and of the carrier where there is a site.
    /// Start it with AgentScripts/measure.sh.
    /// </summary>
    [Explicit]
    public class MissionPlaythrough : PlayTest
    {
        const int LimitSeconds = 900;

        MissionDirector _director; CrewStation _station; TankChassis _tank; VehicleHealth _health; TankCrew _crew;
        AutoNavigator _navigator; AutoGunner _gunner; AutoDriver _driver; CameraRig _rig;

        [UnityTest, Timeout(1000000)] public IEnumerator Measure()
        {
            File.Delete("Temp/missions.txt");
            File.Delete("Temp/trace.txt");
            foreach (var line in File.ReadAllLines("Temp/measure.txt").Where(l => l.Trim() != ""))
            {
                var words = line.Split(';');
                for (var run = 0; run < int.Parse(words[1]); run++) yield return Play(words[0], run, words.Length > 2 ? System.Enum.Parse<Difficulty>(words[2]) : Difficulty.Easy, words.Length > 3 ? int.Parse(words[3]) : 1, words.Length > 4 ? int.Parse(words[4]) : 1, words.Length > 5, words.Length > 6);
            }
        }

        IEnumerator Play(string name, int run, Difficulty difficulty, int level, int training, bool hand, bool trace)
        {
            _hand = hand;
            GameSession.Reset();
            GameSession.NewGame(AssetDatabase.LoadAssetAtPath<EconomyRules>("Assets/Game/Data/EconomyRules.asset"), new[] { 30, 8, 8, 1500, 0 });
            var garage = GameSession.Campaign.Garage.Data;
            garage.Level = garage.HighestLevel = level;
            garage.Training = new[] { training, training, training };
            if (level > 1) garage.Thickness[(int)ArmorZone.HullFront] = garage.Build.Thickness[(int)ArmorZone.HullFront] = garage.Thickness[(int)ArmorZone.TurretFront] = garage.Build.Thickness[(int)ArmorZone.TurretFront] = level > 2 ? 3 : 2;
            if (hand && level > 1)
                foreach (var zone in new[] { ArmorZone.HullFront, ArmorZone.HullLeft, ArmorZone.HullRight })
                {
                    garage.Era[(int)zone] = garage.Build.Era[(int)zone] = true;
                    if (level > 2 && zone != ArmorZone.HullFront) garage.Thickness[(int)zone] = garage.Build.Thickness[(int)zone] = 3;
                }
            typeof(GameSession).GetProperty("Difficulty").SetValue(null, difficulty);
            var chosen = typeof(GameSession).GetProperty("Mission");
            chosen.SetValue(null, AssetDatabase.LoadAssetAtPath<MissionDefinition>($"Assets/Game/Data/Missions/{name}.asset"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single));
            Find();
            _director.Ended += _ => chosen.SetValue(null, null); // the scene of the base stays closed
            yield return Seconds(.5f);

            int hits = 0, holes = 0;
            _health.WasHit += h =>
            {
                if (h.Ammo == AmmoType.MachineGun) return;
                hits++;
                if (h.Armor.Outcome == HitOutcome.Penetrated) holes++;
            };
            int fromCarrier = 0, fromSite = 0;
            var sitePlace = _director.Site ? $"{_director.Site.transform.position:0}" : "";
            if (_director.Site)
                foreach (var enemy in Object.FindObjectsByType<EnemyVehicle>())
                    if (enemy == _director.Site) enemy.GetComponent<TankTurret>().CannonFired += () => fromSite++;
                    else if (enemy.Spec.Style == EnemyStyle.ShootAndMove) enemy.GetComponent<TankTurret>().CannonFired += () => fromCarrier++;
            _tank.Engine.Toggle();
            _station.SwitchTo(CrewRole.Navigator);
            _station.ToggleNavigatorView();
            while (_gunner.Mode != FireMode.FreeFire) _gunner.CycleMode();
            Depart(run);

            var underFireAt = -100f;
            for (var t = 0; t < LimitSeconds && _director.Result == MissionEnd.None; t++)
            {
                if (_crew.UnderFire) underFireAt = Time.time;
                if (trace && t % 5 == 0) Trace(t, $"own hits {hits}, holes {holes}");
                yield return Second(Time.time - underFireAt > 13);
            }

            var report = _director.Report;
            var repair = Economy.RepairCost(_health.Capture(), 1000, !report.Success, _health ? AssetDatabase.LoadAssetAtPath<EconomyRules>("Assets/Game/Data/EconomyRules.asset") : null);
            File.AppendAllText("Temp/missions.txt", $"{name} {difficulty} L{level} T{training}{(hand ? " hand" : "")} {run + 1}: {_director.Result} after {report.Seconds:0} s, knocked {report.Knocked}/{report.Enemies}, hits {report.Hits}/{report.Shots}, own hits {hits}, holes {holes}, kits left {_health.Kits}, repair {repair}{(sitePlace != "" ? $", site {sitePlace} fired {fromSite}, carrier {fromCarrier}" : "")}{(_director.Result == MissionEnd.None ? Stuck() : "")}\n");
            GameSession.Reset();
            SceneManager.CreateScene("Empty" + Time.frameCount);
            yield return SceneManager.UnloadSceneAsync("Mission");
        }

        /// <summary>Why nothing has happened for so long.</summary>
        string Stuck() => $"; broken {string.Join(",", FieldRepair.Repairable.Where(p => !_health.Parts.Works(p)))}, order {_station.Orders.Kind} {_station.Orders.LastEnd}, target {_gunner.CurrentTarget} block {_gunner.Block}, shells {string.Join(",", AmmoBar.Shown.Select(a => _station.GetComponent<TankTurret>().Ammo.Count(a)))}, repairs {_crew.Repair.Part} {_crew.TurretRepair.Part}, at {_tank.transform.position:0}, up {_tank.transform.up.y:0.0}, site {_director.Site?.transform.position:0}, under fire {_crew.UnderFire}, spotted {BattleRegistry.Active.Targets.Count(t => _navigator.IsSpotted(t.Id))}/{BattleRegistry.Active.Targets.Count}";

        void Trace(int second, string player)
        {
            var place = _tank.transform.position;
            var lines = Object.FindObjectsByType<EnemyVehicle>().Select(e => $"   {e.name.Replace("Enemy", "").Replace("(Clone)", "")} {e.Id} {e.State}{(e.SeesPlayer ? " sees" : "")} {Vector3.Distance(e.transform.position, place):0} m, off front {Vector3.Angle(_tank.transform.forward, e.transform.position - place):0}, at {e.transform.position:0}, {e.Velocity.magnitude * 3.6f:0} km/h, holes {e.Health.Penetrations}{(e.FlankPlace is { } f ? $", to {f:0}" : "")}{(_navigator.IsSpotted(e.Id) ? ", spotted" : "")}");
            File.AppendAllText("Temp/trace.txt", $"{second} s wave {_director.Wave}, player {place:0}, {player}, target {_gunner.CurrentTarget} {_gunner.Block}\n{string.Join("\n", lines)}\n");
        }

        void Find()
        {
            _director = Object.FindAnyObjectByType<MissionDirector>();
            _station = Object.FindAnyObjectByType<CrewStation>();
            _tank = _station.GetComponent<TankChassis>(); _health = _station.GetComponent<VehicleHealth>(); _crew = _station.GetComponent<TankCrew>();
            _navigator = _station.GetComponent<AutoNavigator>(); _gunner = _station.GetComponent<AutoGunner>(); _driver = _station.GetComponent<AutoDriver>(); _rig = _station.GetComponent<CameraRig>();
        }

        /// <summary>The bridge is watched from a different bank each time.</summary>
        void Depart(int run)
        {
            if (_director.Mission.Goal == MissionGoal.HoldBridge) _driver.TryAddWaypoint(new[] { new Vector3(80, 0, -74), new Vector3(-140, 0, -20), new Vector3(220, 0, -20) }[run % 3]);
            else if (_director.Mission.Goal == MissionGoal.Pursuit) _driver.TryAddWaypoint(run % 2 == 0 ? new Vector3(20, 0, -115) : new Vector3(150, 0, -150)); // it has to come back over the junction
            else foreach (var point in _director.Mission.SafeRoute) _driver.TryAddWaypoint(point);
        }

        bool _hand;
        static readonly System.Reflection.FieldInfo AimHeight = typeof(EnemyVehicle).GetField("_aimHeight", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

        IEnumerator Second(bool calm)
        {
            if (_hand)
                foreach (var target in BattleRegistry.Active.Targets)
                    if (target is EnemyVehicle { Kind: TargetKind.Tank } tank) AimHeight.SetValue(tank, 1.95f);
            foreach (var target in BattleRegistry.Active.Targets.ToArray())
                if (_navigator.IsSpotted(target.Id) && !_station.Marks.IsMarked(target.Id)) _station.Marks.Toggle(target.Id);
            if (_director.Mission.Goal == MissionGoal.DestroySite)
            {
                if (_gunner.CurrentTarget.HasValue && _gunner.Block != GunnerBlock.NoClearShot) _station.Orders.ClearRoute(); // stands to shoot
                else if (_station.Orders.Kind == DriveOrderKind.None && _director.Site && !_crew.Repair.Requested) _driver.TryAddWaypoint(_director.Site.transform.position);
            }
            if (_director.Pursuit && _director.Pursuit.Leg == 3 && _station.Orders.Kind == DriveOrderKind.None) _driver.TryAddWaypoint(new Vector3(-150, 0, 330)); // it has slipped away
            var helpless = !_health.Parts.CannonWorks || !_health.Parts.CanDrive; // cannot wait for calm
            if ((calm || helpless) && !_crew.Repair.Requested && !_crew.TurretRepair.Requested && FieldRepair.MostImportant(_health.Parts, _health.Kits) != null) _crew.StartRepair();
            var place = _tank.transform.position;
            var look = BattleRegistry.Active.Targets.Where(t => Vector3.Distance(t.AimPoint, place) < 700 && BattleRegistry.ClearLine(_rig.SightOrigin, t.AimPoint, t, _tank.GetComponent<Rigidbody>()))
                .OrderBy(t => Vector3.Distance(t.AimPoint, place)).FirstOrDefault();
            for (var i = 0; i < 10; i++)
            {
                if (look is { Alive: true } && look as Object && _station.OnPeriscope) _rig.LookAt(look.AimPoint);
                yield return Seconds(.1f);
            }
        }
    }
}
