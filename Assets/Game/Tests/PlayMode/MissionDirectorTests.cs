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
            yield return Mission(MissionGoal.HoldBridge, Group("EnemyMainTank", 1, new Vector3(40, 0, 150), new Vector3(40, 0, -400))); Health.Rules = Object.Instantiate(Health.Rules); var shots = 0; _director.MainTank.GetComponent<TankTurret>().CannonFired += () => shots++; Health.Build.Thickness = new[] { 3, 3, 3, 3, 3, 3, 3, 3 };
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
            yield return Mission(MissionGoal.DestroySite); var pause = Station.GetComponent<PauseController>(); yield return Tap(Keys.uKey); Assert.AreEqual(0, _ends.Count); yield return Tap(Keys.escapeKey); yield return Tap(Keys.uKey); yield return Frame(); Assert.IsTrue(pause.IsPaused); StringAssert.Contains("Opravdu", Station.GetComponent<Hud>().PauseText);
            yield return Tap(Keys.escapeKey); yield return Tap(Keys.escapeKey); yield return Tap(Keys.uKey); Assert.IsTrue(pause.IsPaused, "a new pause asks again"); yield return Tap(Keys.uKey); yield return Seconds(.2f); Assert.IsFalse(pause.IsPaused); CollectionAssert.AreEqual(new[] { MissionEnd.Withdrawn }, _ends); Assert.Greater(Time.timeScale, 0);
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
