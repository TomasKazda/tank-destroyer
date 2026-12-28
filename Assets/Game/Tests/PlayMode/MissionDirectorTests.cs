using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class MissionDirectorTests : EnemyTest
    {
        MissionDirector _director; readonly List<MissionEnd> _ends = new();

        static GameObject Prefab(string name) { var p = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{name}.prefab"); Assert.IsNotNull(p, name); return p; }
        static EnemyGroup Group(string prefab, int wave, params Vector3[] path) => new() { Prefab = Prefab(prefab), Wave = wave, Path = path, MainTank = prefab == "EnemyMainTank" };

        IEnumerator Mission(MissionGoal goal, params EnemyGroup[] enemies)
        {
            yield return Field(CrewRole.Gunner); var mission = ScriptableObject.CreateInstance<MissionDefinition>(); mission.TextKey = "mission.test"; mission.Goal = goal; mission.Enemies = enemies; mission.WaveTimeout = 30; mission.WavePause = 3;
            if (goal == MissionGoal.DestroySite) { mission.SitePrefab = Prefab("EnemyLauncher"); mission.SitePlaces = new[] { new Vector3(0, 0, 700), new Vector3(100, 0, 700), new Vector3(-100, 0, 700) }; }
            var line = Track(new GameObject("Line")).AddComponent<BridgeLine>(); line.transform.position = new Vector3(0, 0, -300); line.transform.rotation = Quaternion.Euler(0, 180, 0);
            _ends.Clear(); _director = Track(new GameObject("Director")).AddComponent<MissionDirector>(); _director.Ended += _ends.Add; _director.Begin(mission, Health, line); yield return Seconds(.5f);
        }

        /// <summary>Four shells through the side.</summary>
        static IEnumerator Kill(EnemyVehicle enemy) { for (var i = 0; i < 4; i++) { ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return Seconds(.3f); } Assert.IsFalse(enemy.Alive); }
        static IEnumerator Blow(EnemyVehicle site) { for (var i = 0; i < 2; i++) { ShootAt(site, new Vector3(0, .6f, -20), new Vector3(0, .6f, 0), AmmoType.HighExplosive); yield return Seconds(.2f); } }

        [UnityTest] public IEnumerator Destroyed_site_wins_even_with_others_alive()
        {
            yield return Mission(MissionGoal.DestroySite, Group("EnemyScout", 1, new Vector3(300, 0, 750))); Assert.IsNotNull(_director.Site); Assert.AreEqual(2, BattleRegistry.Active.Targets.Count); Assert.AreEqual(MissionEnd.None, _director.Result);
            yield return Blow(_director.Site); yield return Seconds(1); CollectionAssert.AreEqual(new[] { MissionEnd.Success }, _ends); Assert.AreEqual(1, _director.Report.Knocked); Assert.AreEqual(2, _director.Report.Enemies);
        }

        [UnityTest] public IEnumerator Site_stands_on_one_of_the_places()
        { yield return Mission(MissionGoal.DestroySite); Assert.IsTrue(_director.Mission.SitePlaces.Any(p => Flat(p, _director.Site.transform.position) < .1f)); }

        [UnityTest] public IEnumerator Main_tank_drives_across_and_the_mission_is_lost()
        {
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyMainTank", 1, new Vector3(500, 0, 100), new Vector3(500, 0, -200), new Vector3(500, 0, -400))); Assert.IsNotNull(_director.MainTank); yield return Until(() => _ends.Count > 0, 180, "crossing");
            Assert.AreEqual(MissionEnd.BridgeCrossed, _ends[0]); yield return Seconds(8); Assert.AreEqual(1, _ends.Count);
        }

        [UnityTest] public IEnumerator Main_tank_shoots_at_the_player_and_goes_on()
        {
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyMainTank", 1, new Vector3(40, 0, 150), new Vector3(40, 0, -400))); Health.WasHit += _ => Health.Equip(new VehicleBuild()); /* a new tank after every hit, it must not be given up */ var shots = 0; _director.MainTank.GetComponent<TankTurret>().CannonFired += () => shots++;
            yield return Until(() => _ends.Count > 0, 400, "end"); Assert.AreEqual(MissionEnd.BridgeCrossed, _ends[0]); Assert.Greater(shots, 0);
        }

        [UnityTest] public IEnumerator Immobile_main_tank_wins([Values(VehiclePart.LeftTrack, VehiclePart.Engine)] VehiclePart part)
        { yield return Mission(MissionGoal.HoldBridge, Group("EnemyMainTank", 1, new Vector3(500, 0, 300), new Vector3(500, 0, -400))); yield return Seconds(2); _director.MainTank.Health.Parts.Damage(part, 2); yield return Seconds(.2f); CollectionAssert.AreEqual(new[] { MissionEnd.Success }, _ends); }

        [UnityTest] public IEnumerator Main_tank_without_a_gun_or_overturned_or_gone_wins([Values(0, 1, 2)] int how)
        {
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyMainTank", 1, new Vector3(500, 0, 300), new Vector3(500, 0, -400))); yield return Seconds(1); var tank = _director.MainTank;
            if (how == 0) tank.Health.Parts.Damage(VehiclePart.Cannon, 2); else if (how == 1) { var body = tank.GetComponent<Rigidbody>(); body.position += Vector3.up * 2; body.rotation = Quaternion.Euler(0, 0, 180); } else Object.Destroy(tank.gameObject);
            yield return Seconds(8); CollectionAssert.AreEqual(new[] { MissionEnd.Success }, _ends);
        }

        [UnityTest] public IEnumerator Waves_come_after_the_last_one_or_after_the_limit()
        {
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyTank", 1, new Vector3(0, 0, 600)), Group("EnemyTank", 2, new Vector3(100, 0, 600)), Group("EnemyMainTank", 3, new Vector3(-100, 0, 600), new Vector3(-100, 0, 500))); var said = new List<string>(); Station.Announced += said.Add;
            Assert.AreEqual(1, _director.Wave); Assert.AreEqual(1, BattleRegistry.Active.Targets.Count); Assert.IsNull(_director.MainTank); yield return Kill((EnemyVehicle)BattleRegistry.Active.Targets[0]); yield return Seconds(1); Assert.AreEqual(1, _director.Wave); yield return Seconds(3); Assert.AreEqual(2, _director.Wave);
            CollectionAssert.Contains(said, "Přijíždí vlna 2 ze 3"); yield return Seconds(31); Assert.AreEqual(3, _director.Wave); Assert.IsNotNull(_director.MainTank); CollectionAssert.Contains(said, "Přijíždí hlavní tank"); Assert.AreEqual(0, _ends.Count);
        }

        [UnityTest] public IEnumerator One_shell_into_the_engine_does_not_stop_the_main_tank_of_harder_missions()
        {
            yield return Mission(MissionGoal.DestroySite); Object.Destroy(_director.gameObject); foreach (var e in Object.FindObjectsByType<EnemyVehicle>()) Object.Destroy(e.gameObject); yield return null; var main = Group("EnemyMainTank", 1, new Vector3(500, 0, 300), new Vector3(500, 0, -400)); main.Front = 3; main.Armor = 1.25f; var mission = ScriptableObject.CreateInstance<MissionDefinition>(); mission.TextKey = "mission.test"; mission.Goal = MissionGoal.HoldBridge; mission.Harder = new[] { new DifficultySetup { Enemies = new[] { main }, MainProtected = true } };
            _ends.Clear(); _director = Track(new GameObject("Director")).AddComponent<MissionDirector>(); _director.Ended += _ends.Add; _director.Begin(mission, Health, null, Difficulty.Medium); yield return Seconds(2); ShootAt(_director.MainTank, new Vector3(20, .95f, -2.3f), new Vector3(1, .95f, -2.3f), AmmoType.Heat, 312); yield return Seconds(1); Assert.AreEqual(1, _director.MainTank.Health.Penetrations); Assert.IsEmpty(_ends);
        }

        [UnityTest] public IEnumerator Crew_is_told_about_a_tank_on_our_bank()
        {
            EnemyGroup Behind(EnemyGroup g) { g.Behind = true; return g; } yield return Mission(MissionGoal.HoldBridge, Group("EnemyTank", 1, new Vector3(0, 0, 600)), Behind(Group("EnemyTank", 2, new Vector3(600, 0, 0))), Group("EnemyMainTank", 3, new Vector3(-100, 0, 600), new Vector3(-100, 0, 500)), Behind(Group("EnemyTank", 3, new Vector3(-600, 0, 0)))); var said = new List<string>(); Station.Announced += said.Add;
            yield return Seconds(65); CollectionAssert.Contains(said, "Vlna 2 ze 3, část jede po našem břehu"); CollectionAssert.Contains(said, "Přijíždí hlavní tank, další jedou po našem břehu");
        }

        [UnityTest] public IEnumerator Lost_tank_ends_the_mission_with_the_reason()
        { yield return Mission(MissionGoal.DestroySite); Health.Kits = 0; Health.Parts.Damage(VehiclePart.Engine, 2); yield return Seconds(.2f); CollectionAssert.AreEqual(new[] { MissionEnd.NoMovement }, _ends); }

        [UnityTest] public IEnumerator End_during_a_repair_on_the_map_leaves_everything_in_order()
        {
            yield return Mission(MissionGoal.DestroySite); Station.SwitchTo(CrewRole.Navigator); Health.Parts.Damage(VehiclePart.LeftTrack, 2); Crew.StartRepair(); yield return Seconds(3); var speed = Time.timeScale; yield return Blow(_director.Site); yield return Seconds(1); yield return Frame(); Assert.AreEqual(1, _ends.Count);
            StringAssert.Contains("Cíl splněn", Station.GetComponent<Hud>().EndText); yield return Tap(Keys.digit1Key); Assert.AreEqual(CrewRole.Navigator, Station.Role, "keys are off"); yield return Tap(Keys.escapeKey); Assert.IsFalse(Station.GetComponent<PauseController>().IsPaused); Assert.AreEqual(speed, Time.timeScale);
            yield return Seconds(5); Assert.IsTrue(_director.Finished);
        }

        [UnityTest] public IEnumerator Withdrawal_from_the_pause_asks_twice()
        {
            yield return Mission(MissionGoal.DestroySite); var pause = Station.GetComponent<PauseController>(); yield return Tap(Keys.uKey); Assert.AreEqual(0, _ends.Count); yield return Tap(Keys.escapeKey); yield return Tap(Keys.uKey); yield return Frame(); Assert.IsTrue(pause.IsPaused); StringAssert.Contains("Opravdu", Station.GetComponent<Hud>().Pause.Text);
            yield return Tap(Keys.escapeKey); yield return Tap(Keys.escapeKey); yield return Tap(Keys.uKey); Assert.IsTrue(pause.IsPaused, "a new pause asks again"); yield return Tap(Keys.uKey); yield return Seconds(.2f); Assert.IsFalse(pause.IsPaused); CollectionAssert.AreEqual(new[] { MissionEnd.Withdrawn }, _ends); Assert.Greater(Time.timeScale, 0);
        }

        [UnityTest] public IEnumerator Harder_setup_reaches_the_spawned_enemies_of_every_wave()
        {
            yield return Field(CrewRole.Gunner); EnemyGroup Tank(int wave) { var g = Group("EnemyTank", wave, new Vector3(0, 0, 700 + 60 * wave)); (g.Front, g.Era, g.Armor) = (3, true, 1.2f); return g; } var mission = ScriptableObject.CreateInstance<MissionDefinition>(); mission.TextKey = "mission.test"; mission.Goal = MissionGoal.HoldBridge; mission.WavePause = 1; mission.Enemies = new[] { Group("EnemyTank", 1, new Vector3(0, 0, 700)) };
            mission.Harder = new[] { new DifficultySetup(), new DifficultySetup { Enemies = new[] { Tank(1), Tank(2), Group("EnemyMissileCarrier", 2, new Vector3(100, 0, 760)) }, WaveTimeout = 3, TankPenetration = 1.5f, EnemySight = 1.4f, EnemySkill = 1.5f, TakesCover = true, Flankers = 1, EnemyMemory = 33, Radio = true, KeepSight = 1.4f, RackHits = 2 } };
            _director = Track(new GameObject("Director")).AddComponent<MissionDirector>(); _director.Begin(mission, Health, null, Difficulty.Hard); yield return Seconds(5); var all = Object.FindObjectsByType<EnemyVehicle>(); var tanks = all.Where(e => e.Kind == TargetKind.Tank).ToArray(); Assert.AreEqual(2, tanks.Length); var plain = Prefab("EnemyTank").GetComponent<EnemyVehicle>().Spec;
            foreach (var t in tanks) { Assert.AreEqual(1.5f, t.GetComponent<TankTurret>().PenetrationFactor); Assert.AreEqual(3, t.Health.Build.Thickness[0]); Assert.IsTrue(t.Health.Armor.HasEra(ArmorZone.HullFront, 0)); Assert.IsTrue(t.TakesCover); Assert.AreEqual(2, t.RackHits); Assert.AreEqual(33, t.Spec.SearchSeconds); Assert.IsTrue(t.Spec.SharesContacts); Assert.AreEqual(1.4f, t.Spec.KeepSight); Assert.IsTrue(t.Flanks, "one of each wave"); Assert.AreEqual(1.2f, t.Health.Build.ThicknessScale); Assert.AreEqual(plain.SpotRange * 1.4f, t.Spec.SpotRange, .1f); Assert.AreEqual(plain.AimSeconds / 1.5f, t.Spec.AimSeconds, .01f); Assert.AreEqual(plain.SpreadFactor / 1.5f, t.GetComponent<TankTurret>().SpreadFactor, .01f); }
            var carrier = all.Single(e => e.Kind == TargetKind.Light); Assert.AreEqual(1, carrier.GetComponent<TankTurret>().PenetrationFactor, "missiles stay as they are"); Assert.AreEqual(600, carrier.Spec.SpotRange, 1); Assert.AreEqual(350, plain.SpotRange, "the shared numbers too");
        }

        [UnityTest] public IEnumerator Nobody_starts_on_top_of_another_vehicle()
        {
            var start = new Vector3(0, 0, 600); yield return Mission(MissionGoal.HoldBridge, Group("EnemyScout", 1, start), Group("EnemyTank", 1, start), Group("EnemyTank", 1, start), Group("EnemyMissileCarrier", 1, start)); yield return Seconds(1); var all = Object.FindObjectsByType<EnemyVehicle>(); Assert.AreEqual(4, all.Length);
            foreach (var e in all) { Assert.AreEqual(0, e.transform.position.y, .2f, e.name); Assert.Greater(e.transform.up.y, .99f, e.name); Assert.Less(Flat(e.transform.position, start), 60); foreach (var other in all) if (other != e) Assert.Greater(Flat(e.transform.position, other.transform.position), 8, $"{e.name} and {other.name}"); }
        }

        [UnityTest] public IEnumerator Double_click_does_not_leave_the_mission()
        {
            yield return Mission(MissionGoal.DestroySite); UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; var pause = Station.GetComponent<PauseController>(); yield return Tap(Keys.escapeKey); for (var until = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < until;) yield return null;
            var rect = (RectTransform)GameObject.Find("Leave").transform; Devices.Set(Mouse.position, (Vector2)rect.TransformPoint(rect.rect.center)); yield return Frame(); yield return Tap(Mouse.leftButton); Assert.IsTrue(pause.AsksToLeave); yield return Tap(Mouse.leftButton); Assert.IsTrue(pause.IsPaused); for (var until = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < until;) yield return null; yield return Tap(Mouse.leftButton);
            Assert.IsTrue(pause.IsPaused); Assert.IsFalse(pause.AsksToLeave, "the same place now means no"); Assert.AreEqual(0, _ends.Count);
        }

        [UnityTest] public IEnumerator Last_shell_wins_when_it_hits()
        {
            yield return Mission(MissionGoal.DestroySite); foreach (var type in new[] { AmmoType.ArmorPiercing, AmmoType.Heat, AmmoType.HighExplosive }) while (Turret.Ammo.Count(type) > (type == AmmoType.HighExplosive ? 1 : 0)) Turret.Ammo.TryUse(type); _director.Site.Health.OnHit(new HitInfo { Shot = new Shot { Ammo = AmmoType.HighExplosive } });
            Turret.Weapons = Object.Instantiate(Turret.Weapons); Turret.Weapons.SpreadDeg = 0; var target = _director.Site.AimPoint + Vector3.down * .8f; Station.GetComponent<CameraRig>().LookAt(target); Time.timeScale = 5; yield return Frame(); /* the last frame at 100x may last longer than the wait */ yield return Seconds(8); yield return Hold(Mouse.leftButton); yield return LetGo(Mouse.leftButton); yield return Seconds(3); Assert.AreEqual(1, _ends.Count); Assert.AreEqual(MissionEnd.Success, _ends[0]);
        }

        [UnityTest] public IEnumerator Passing_scout_does_not_make_an_immobile_tank_lose()
        {
            yield return Mission(MissionGoal.DestroySite); _director.Site.transform.position = new Vector3(0, 0, 450); _director.Site.GetComponent<Rigidbody>().position = new Vector3(0, 0, 450); Physics.SyncTransforms(); Health.Kits = 0; Health.Parts.Damage(VehiclePart.Engine, 2); yield return Seconds(1); Assert.AreEqual(0, _ends.Count);
            var scout = Enemy("EnemyTank", new Vector3(0, 0, 200), 90); yield return Seconds(8); Assert.AreEqual(0, _ends.Count); Object.Destroy(scout.gameObject); Box("Hill", new Vector3(0, 5, 100), new Vector3(200, 10, 5)); yield return Seconds(2); Assert.AreEqual(0, _ends.Count, "not at once"); yield return Seconds(5); CollectionAssert.AreEqual(new[] { MissionEnd.NoMovement }, _ends);
        }

        [UnityTest] public IEnumerator Main_tank_that_cannot_get_anywhere_is_stopped()
        {
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyMainTank", 1, new Vector3(500, 0, 300), new Vector3(500, 0, -400))); yield return Seconds(3); for (var side = 0; side < 4; side++) Box("Wall", _director.MainTank.transform.position + Quaternion.Euler(0, side * 90, 0) * new Vector3(0, 2, 8), new Vector3(20, 4, 1), Quaternion.Euler(0, side * 90, 0));
            yield return Seconds(40); Assert.AreEqual(0, _ends.Count); yield return Until(() => _ends.Count > 0, 80, "stuck for good"); Assert.AreEqual(MissionEnd.Success, _ends[0]);
        }

        [UnityTest] public IEnumerator Blocked_main_tank_backs_off_and_goes_around()
        {
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyMainTank", 1, new Vector3(500, 0, 200), new Vector3(500, 0, -290))); yield return Seconds(1); Box("Post", new Vector3(500.5f, 1.5f, 150), new Vector3(3, 3, 1)); // not in the navigation
            yield return Until(() => _director.MainTank.transform.position.z < 100, 90, "past the post");
        }

        [UnityTest] public IEnumerator Help_hides_the_objective()
        { yield return Mission(MissionGoal.DestroySite); var hud = Station.GetComponent<Hud>(); yield return Frame(); Assert.IsTrue(hud.Objective.IsShown); yield return Tap(Keys.f1Key); yield return Frame(); Assert.IsFalse(hud.Objective.IsShown); yield return Tap(Keys.f1Key); yield return Frame(); Assert.IsTrue(hud.Objective.IsShown); }

        [UnityTest] public IEnumerator Map_shows_where_to_search_but_not_the_place()
        {
            yield return Mission(MissionGoal.DestroySite); var area = _director.SearchArea.Value; foreach (var place in _director.Mission.SitePlaces) Assert.Less(Flat(area.centre, place), area.radius - 20); Assert.Greater(Flat(area.centre, _director.Site.transform.position) + area.radius, 60);
            yield return Mission(MissionGoal.HoldBridge); Assert.IsNull(_director.SearchArea);
        }

        [UnityTest] public IEnumerator Clicking_a_target_too_early_says_what_to_do()
        {
            yield return Field(CrewRole.Navigator); Station.ToggleNavigatorView(); Time.timeScale = .2f; yield return Frame(); var site = Enemy("EnemyLauncher", new Vector3(0, 0, 500)); var rig = Station.GetComponent<CameraRig>(); rig.LookAt(site.AimPoint); yield return Seconds(.1f); var said = new List<string>(); Station.Announced += said.Add;
            yield return Tap(Mouse.leftButton); CollectionAssert.Contains(said, "Nejdřív cíl chvíli podrž uprostřed"); said.Clear(); rig.LookAt(new Vector3(500, 2, 0)); yield return Seconds(.1f); yield return Tap(Mouse.leftButton); Assert.IsEmpty(said);
        }

        [UnityTest] public IEnumerator Objective_is_on_the_screen()
        {
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyTank", 1, new Vector3(0, 0, 700)), Group("EnemyMainTank", 2, new Vector3(500, 0, 300), new Vector3(500, 0, -290))); var bar = Station.GetComponent<Hud>().Objective; yield return Frame(); StringAssert.Contains("Zabraň hlavnímu tanku přejet most", bar.Text); StringAssert.Contains("Vlna 1 ze 2", bar.Text); StringAssert.Contains("Hlavní tank ještě nepřijel", bar.Text);
            yield return Kill((EnemyVehicle)BattleRegistry.Active.Targets[0]); yield return Seconds(4); yield return Frame(); StringAssert.Contains("Vlna 2 ze 2", bar.Text); StringAssert.Contains("Hlavní tank se blíží", bar.Text); _director.MainTank.Health.Parts.Damage(VehiclePart.LeftTrack, 2); yield return Seconds(.2f); yield return Frame(); StringAssert.Contains("Hlavní tank stojí", bar.Text);
        }

        [UnityTest] public IEnumerator Tank_brings_its_damage_into_the_mission()
        {
            yield return Mission(MissionGoal.DestroySite); Health.Parts.Damage(VehiclePart.Optics, 1); yield return Blow(_director.Site); yield return Seconds(1); Assert.AreEqual(PartStatus.Damaged, _director.TankAfter.Parts[(int)VehiclePart.Optics]);
        }
    }
}
