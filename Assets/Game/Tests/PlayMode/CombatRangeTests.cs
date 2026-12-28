using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>The real battlefield.</summary>
    public class CombatRangeTests : InputTest
    {
        const string Range = "Assets/Game/Scenes/CombatRange.unity";
        EnemyVehicle[] _enemies; TankChassis _tank; CrewStation _station;

        [SetUp] public void FirstPreset() => BattleSetup.Selected = 0;

        IEnumerator Load() { yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Range, new LoadSceneParameters(LoadSceneMode.Single)); Find(); }
        void Find() { _enemies = Object.FindObjectsByType<EnemyVehicle>(); _station = Object.FindAnyObjectByType<CrewStation>(); _tank = _station.GetComponent<TankChassis>(); }
        static IEnumerator Leave() { SceneManager.CreateScene("Empty" + Time.frameCount); yield return SceneManager.UnloadSceneAsync("CombatRange"); }

        [UnityTest] public IEnumerator Enemies_are_reachable_and_do_not_see_the_start()
        {
            yield return Load(); Assert.AreEqual(2, _enemies.Count(e => e.Kind == TargetKind.Tank)); Assert.AreEqual(2, _enemies.Count(e => e.Kind == TargetKind.Light)); Assert.AreEqual(1, _enemies.Count(e => e.Kind == TargetKind.Structure && e.Visibility.Hidden));
            foreach (var e in _enemies)
            {
                Assert.Greater(Flat(e.transform.position, _tank.transform.position), 300, e.name);
                Assert.IsTrue(new PathDriver(_tank).FindReachable(_tank.transform.position, e.transform.position + Vector3.back * 8, out var place), e.name); Assert.Less(Flat(place, e.transform.position), 25, e.name);
                foreach (var point in e.Path) Assert.IsTrue(new PathDriver(e.GetComponent<TankChassis>()).FindReachable(e.transform.position, point, out _), $"{e.name} {point}");
            }
            for (var i = 0; i < 20; i++) { yield return Seconds(1); foreach (var e in _enemies) { Assert.IsFalse(e.SeesPlayer, e.name); Assert.IsTrue(e.Alive); } }
            foreach (var e in _enemies.Where(e => e.Path.Length > 1 && e.Kind == TargetKind.Tank)) Assert.Greater(e.Velocity.magnitude + e.GetComponent<TankChassis>().Input.Throttle, .1f, "patrols");
            yield return Leave();
        }

        [UnityTest] public IEnumerator Chosen_build_is_used_after_a_restart_from_the_pause()
        {
            yield return Load(); var speed = Time.timeScale; Assert.AreEqual(ArmorMaterial.Steel, _station.GetComponent<VehicleHealth>().Build.Material); yield return Tap(Keys.nKey); Assert.IsNotNull(_station, "N works only in the pause");
            yield return Tap(Keys.escapeKey); yield return Tap(Keys.downArrowKey); Assert.AreEqual(1, BattleSetup.Selected); yield return Frame(); StringAssert.Contains("Slitina", _station.GetComponent<Hud>().Pause.Text);
            var old = _station; yield return Tap(Keys.nKey); for (var i = 0; i < 100 && old; i++) yield return null; yield return Frame(); Find(); Assert.AreNotSame(old, _station);
            Assert.AreEqual(ArmorMaterial.Alloy, _station.GetComponent<VehicleHealth>().Build.Material); Assert.AreEqual(speed, Time.timeScale); Assert.AreEqual(5, _enemies.Length); Assert.AreEqual(5, BattleRegistry.Active.Targets.Count);
            Assert.Less(_tank.MassKg, 45000); Assert.IsFalse(_station.GetComponent<PauseController>().IsPaused); yield return Leave();
        }

        [UnityTest] public IEnumerator Add_ons_are_visible_only_when_fitted()
        {
            yield return Load(); var health = _station.GetComponent<VehicleHealth>(); var parts = _station.GetComponentsInChildren<Renderer>(true); Renderer Part(string n) => parts.First(p => p.name == n);
            Assert.IsFalse(Part("ERA_03").enabled); Assert.IsFalse(Part("Slat_Turret").enabled); Assert.IsFalse(Part("APS_L").enabled);
            var build = new VehicleBuild { Aps = true }; build.Era[(int)ArmorZone.HullFront] = build.Slats[(int)ArmorZone.TurretRear] = true; health.Equip(build); yield return Frame();
            Assert.IsTrue(Part("ERA_03").enabled); Assert.IsFalse(Part("ERA_14").enabled); Assert.IsTrue(Part("Slat_Turret").enabled); Assert.IsTrue(Part("APS_L").enabled);
            health.OnHit(new HitInfo { Point = _tank.transform.TransformPoint(.3f, 1.3f, 3.5f), Normal = _tank.transform.forward, Direction = -_tank.transform.forward, Shot = new Shot { PenetrationMm = 10 } }); yield return Frame();
            Assert.IsFalse(Part("ERA_03").enabled, "used up"); Assert.IsTrue(Part("ERA_06").enabled); yield return Leave();
        }

        [UnityTest] public IEnumerator Tank_of_every_preset_stands_level_and_holds_a_20_degree_slope()
        {
            Ground(); Box("Slope", new Vector3(0, 5, 100), new Vector3(300, 1, 60), Quaternion.Euler(-20, 0, 0)); var n = 0;
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:BuildPreset"))
            {
                var preset = UnityEditor.AssetDatabase.LoadAssetAtPath<BuildPreset>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid)); var level = SpawnTank(new Vector3(n * 12, 0, 0)); level.GetComponent<VehicleHealth>().Equip(preset.Build.Copy());
                var slope = SpawnTank(new Vector3(n++ * 12, 5.6f, 100)); slope.GetComponent<VehicleHealth>().Equip(preset.Build.Copy()); slope.transform.rotation = Quaternion.Euler(-20, 0, 0); yield return Seconds(2);
                var place = slope.transform.position; yield return Seconds(5); Assert.Greater(level.transform.up.y, .9995f, preset.name); Assert.AreEqual(0, level.transform.position.y, .06f, preset.name); Assert.Less(Vector3.Distance(place, slope.transform.position), .1f, preset.name);
            }
            Assert.AreEqual(6, n);
        }
    }
}
