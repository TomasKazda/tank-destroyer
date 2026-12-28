using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class PursuitTests : EnemyTest
    {
        MissionDirector _director; readonly List<MissionEnd> _ends = new(); readonly List<string> _said = new();
        PursuitWatch Watch => _director.Pursuit; EnemyVehicle Target => _director.MainTank;

        /// <summary>The real map without the escort, the player parked out of the way.</summary>
        IEnumerator RealMap(Difficulty difficulty)
        {
            GameSession.Reset(); GameSession.NewGame(ScriptableObject.CreateInstance<EconomyRules>(), new[] { 30, 8, 8, 1500, 0 }); var mission = Object.Instantiate(AssetDatabase.LoadAssetAtPath<MissionDefinition>("Assets/Game/Data/Missions/Pursuit.asset")); mission.Enemies = mission.Enemies.Where(e => e.MainTank).ToArray(); foreach (var setup in mission.Harder) setup.Enemies = setup.Enemies.Where(e => e.MainTank).ToArray();
            typeof(GameSession).GetProperty("Mission").SetValue(null, mission); typeof(GameSession).GetProperty("Difficulty").SetValue(null, difficulty); yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single)); Attach(); yield return Seconds(.2f);
        }
        void Attach() { _ends.Clear(); _said.Clear(); _director = Object.FindAnyObjectByType<MissionDirector>(); _director.Ended += _ends.Add; Station = Object.FindAnyObjectByType<CrewStation>(); Station.Announced += _said.Add; Tank = Station.GetComponent<TankChassis>(); Gunner = Station.GetComponent<AutoGunner>(); SetMode(FireMode.HoldFire); }
        static IEnumerator Leave() { GameSession.Reset(); SceneManager.CreateScene("Empty" + Time.frameCount); yield return SceneManager.UnloadSceneAsync("Mission"); }

        [UnityTest] public IEnumerator Target_drives_all_three_legs_and_escapes([Values] Difficulty difficulty)
        {
            yield return RealMap(difficulty); var start = Time.fixedTime; Assert.AreEqual(1, Watch.Leg); yield return Until(() => Watch.HaltLeft > 0, 200, "first halt"); Assert.IsNull(_ends.Cast<object>().FirstOrDefault()); yield return Until(() => Watch.Leg == 2, 45, "leaves"); yield return Until(() => Watch.HaltLeft > 0, 250, "second halt"); Assert.Greater(Target.transform.position.z, 250, "over the bridge"); yield return Until(() => _ends.Count > 0, 250, "escape");
            Assert.AreEqual(MissionEnd.TargetEscaped, _ends[0]); var took = Time.fixedTime - start; var expected = new[] { 330f, 270, 245 }[(int)difficulty]; Assert.That(took, Is.InRange(expected * .75f, expected * 1.3f), $"{took:0} s"); CollectionAssert.IsSubsetOf(new[] { "Velitelské vozidlo zastavilo", "Velitelské vozidlo se znovu rozjelo", "Velitelské vozidlo míří k okraji mapy" }, _said); yield return Leave();
        }

        [UnityTest] public IEnumerator Target_cannot_be_shot_at_from_the_start()
        {
            yield return RealMap(Difficulty.Easy); var eye = Tank.GetComponent<TankSockets>().Periscope; while (Watch.HaltLeft <= 0) { yield return Seconds(2); Assert.IsFalse(BattleRegistry.ClearLine(eye.position, Target.AimPoint, Target, Tank.GetComponent<Rigidbody>()), $"seen at {Target.transform.position}"); } yield return Leave();
        }

        [UnityTest] public IEnumerator Untrained_driver_gets_to_the_junction_before_the_target_returns([Values] Difficulty difficulty)
        {
            yield return RealMap(difficulty); var junction = new Vector3(20, 0, -115); Tank.Engine.Toggle(); Station.SwitchTo(CrewRole.Navigator); Assert.IsTrue(Station.GetComponent<AutoDriver>().TryAddWaypoint(junction)); var waited = 0f; yield return Until(() => Flat(Tank.transform.position, junction) < 15, 200, "at the junction"); Assert.IsTrue(Watch.Leg == 1 || Flat(Target.transform.position, junction) > 150, "in time"); for (; Flat(Target.transform.position, junction) > 120 || Watch.Leg == 1; waited += 1) { Assert.Less(waited, 200); yield return Seconds(1); } Assert.Greater(waited, difficulty == Difficulty.Hard ? 5 : 15, "time to choose a place"); yield return Leave();
        }

        Difficulty _difficulty;
        IEnumerator Flat3(params Vector3[] path)
        {
            yield return Field(CrewRole.Gunner); var mission = ScriptableObject.CreateInstance<MissionDefinition>(); mission.TextKey = "mission.test"; mission.Goal = MissionGoal.Pursuit; mission.Halts = new[] { 1, 2 }; mission.Enemies = new[] { new EnemyGroup { Prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/EnemyCommand.prefab"), MainTank = true, Path = path } };
            _ends.Clear(); _said.Clear(); Station.Announced += _said.Add; _director = Track(new GameObject("Director")).AddComponent<MissionDirector>(); _director.Ended += _ends.Add; mission.Harder = new[] { new DifficultySetup { Enemies = mission.Enemies, MainProtected = true } }; _director.Begin(mission, Health, null, _difficulty); _difficulty = Difficulty.Easy; yield return Seconds(.5f);
        }
        static readonly Vector3[] Way = { new(-200, 0, 400), new(0, 0, 400), new(200, 0, 400), new(400, 0, 400) };

        [UnityTest] public IEnumerator Target_is_whole_and_unarmed_and_a_broken_track_ends_it()
        { yield return Flat3(Way); yield return Seconds(3); Assert.AreEqual(TargetShape.Intact, Target.Condition.Shape); Assert.IsFalse(Target.Condition.Unarmed); Assert.Greater(Target.Velocity.magnitude, 3); Target.Health.Parts.Damage(VehiclePart.LeftTrack, 2); yield return Seconds(.5f); CollectionAssert.AreEqual(new[] { MissionEnd.Success }, _ends); }

        [UnityTest] public IEnumerator Two_shells_do_not_stop_it_but_four_through_the_side_do()
        { yield return Flat3(Way); yield return Seconds(2); for (var i = 0; i < 4; i++) { Assert.IsTrue(Target.Alive, $"after {i}"); if (i == 2) Assert.IsTrue(Target.Health.Parts.Works(VehiclePart.RightTrack)); ShootAt(Target, new Vector3(20, .7f, 1.5f), new Vector3(1, .7f, 1.5f)); yield return Seconds(.4f); } yield return Seconds(.5f); CollectionAssert.AreEqual(new[] { MissionEnd.Success }, _ends); }

        [UnityTest] public IEnumerator No_single_shell_stops_it([Values(-2.2f, -1f, 0f, 1.5f)] float along)
        { yield return Flat3(Way); yield return Seconds(2); ShootAt(Target, new Vector3(20, 1.1f, along), new Vector3(1, 1.1f, along), AmmoType.Heat, 312); yield return Seconds(.6f); Assert.AreEqual(1, Target.Health.Penetrations); Assert.IsTrue(Target.Alive); Assert.IsTrue(Target.Health.Parts.CanDrive); }

        [UnityTest] public IEnumerator Two_shells_from_behind_stop_it_only_on_easy([Values(Difficulty.Easy, Difficulty.Medium)] Difficulty difficulty)
        { _difficulty = difficulty; yield return Flat3(Way); yield return Seconds(2); for (var i = 0; i < 2; i++) { ShootAt(Target, new Vector3(0, 1.1f, -20), new Vector3(0, 1.1f, -2.9f), AmmoType.Heat, 312); yield return Seconds(.4f); } Assert.AreEqual(2, Target.Health.Penetrations); Assert.AreEqual(difficulty != Difficulty.Easy, Target.Health.Parts.CanDrive); }

        [UnityTest] public IEnumerator There_is_no_ammunition_to_explode_in_the_cabin()
        { yield return Flat3(Way); yield return Seconds(2); foreach (var height in new[] { 1.8f, 2.1f, 2.4f }) { ShootAt(Target, new Vector3(20, height, -.8f), new Vector3(1, height, -.8f)); yield return Seconds(.4f); } Assert.Greater(Target.Health.Penetrations, 1); Assert.IsTrue(Target.Alive); Assert.IsEmpty(_ends); }

        [UnityTest] public IEnumerator Hit_during_a_halt_makes_it_leave_soon()
        { yield return Flat3(Way); yield return Until(() => Watch.HaltLeft > 0, 60, "halt"); yield return Seconds(2); Assert.Greater(Watch.HaltLeft, 30); ShootAt(Target, new Vector3(20, 1.1f, 2.6f), new Vector3(1, 1.1f, 2.6f), mm: 1); yield return Seconds(1); Assert.LessOrEqual(Watch.HaltLeft, 6); yield return Seconds(7); Assert.AreEqual(2, Watch.Leg); Assert.Greater(Target.Velocity.magnitude, 1); }

        [UnityTest] public IEnumerator Blocked_road_is_driven_around()
        { yield return Flat3(Way); var wall = Box("Wreck", new Vector3(-90, 1.5f, 400), new Vector3(4, 3, 30)); var obstacle = wall.AddComponent<NavMeshObstacle>(); obstacle.carving = true; yield return Until(() => Watch.HaltLeft > 0, 120, "gets around it"); Assert.IsEmpty(_ends); }

        [UnityTest] public IEnumerator Walled_in_target_counts_as_stopped()
        { yield return Flat3(Way); yield return Seconds(4); var at = Target.transform.position; foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right }) Box("Wall", at + side * 7 + Vector3.up * 1.5f, side.x == 0 ? new Vector3(16, 3, 1) : new Vector3(1, 3, 16)); yield return Until(() => _ends.Count > 0, 90, "given up"); Assert.AreEqual(MissionEnd.Success, _ends[0]); }

        [UnityTest] public IEnumerator Overturned_target_is_success()
        { yield return Flat3(Way); yield return Seconds(2); var body = Target.GetComponent<Rigidbody>(); body.rotation = Quaternion.Euler(0, 90, 180); body.position += Vector3.up * 2; yield return Until(() => _ends.Count > 0, 20, "out"); Assert.AreEqual(MissionEnd.Success, _ends[0]); }

        [UnityTest] public IEnumerator Screen_tells_the_leg_and_the_halt()
        { yield return Flat3(Way); Time.timeScale = 20; yield return Frame(); var bar = Station.GetComponent<Hud>().Objective; StringAssert.Contains("Dostihni velitelské vozidlo", bar.Text); StringAssert.Contains("Úsek 1 ze 3", bar.Text); StringAssert.Contains("Ujíždí", bar.Text); yield return Until(() => Watch.HaltLeft > 0, 60, "halt"); yield return Frame(); StringAssert.IsMatch(@"Stojí ještě asi \d+ s", bar.Text); Station.SwitchTo(CrewRole.Navigator); yield return Frame(); Assert.IsTrue(Station.GetComponent<MapView>().IsOpen); }
    }
}
