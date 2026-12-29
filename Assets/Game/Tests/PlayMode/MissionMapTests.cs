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
    /// <summary>The rough mission map and both missions on it.</summary>
    public class MissionMapTests : InputTest
    {
        MissionDirector _director; TankChassis _tank; CrewStation _station;
        static MissionDefinition Definition(string name) { var m = AssetDatabase.LoadAssetAtPath<MissionDefinition>($"Assets/Game/Data/Missions/{name}.asset"); Assert.IsNotNull(m, name); return m; }

        IEnumerator Load(string mission)
        {
            GameSession.Reset(); GameSession.NewGame(AssetDatabase.LoadAssetAtPath<EconomyRules>("Assets/Game/Data/EconomyRules.asset"), new[] { 30, 8, 8, 1500, 0 }); SetMission(Definition(mission));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single)); _director = Object.FindAnyObjectByType<MissionDirector>(); _station = Object.FindAnyObjectByType<CrewStation>(); _tank = _station.GetComponent<TankChassis>(); yield return Seconds(1);
        }
        static void SetMission(MissionDefinition m) => typeof(GameSession).GetProperty("Mission").SetValue(null, m);
        static IEnumerator Leave() { GameSession.Reset(); SceneManager.CreateScene("Empty" + Time.frameCount); yield return SceneManager.UnloadSceneAsync("Mission"); }

        static Vector3[] Way(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath(); Assert.IsTrue(NavMesh.SamplePosition(from, out var a, 8, NavMesh.AllAreas), $"start {from}"); Assert.IsTrue(NavMesh.SamplePosition(to, out var b, 8, NavMesh.AllAreas), $"goal {to}");
            NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path); Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"{from} to {to}"); return path.corners;
        }
        static float Length(IReadOnlyList<Vector3> way) => Enumerable.Range(1, way.Count - 1).Sum(i => Vector3.Distance(way[i - 1], way[i]));
        static bool Clear(Vector3 a, Vector3 b) => !Physics.Linecast(a, b, ~LayerMask.GetMask("Enemy"), QueryTriggerInteraction.Ignore);

        [UnityTest] public IEnumerator Every_site_can_be_reached_and_shot_at()
        {
            yield return Load("FindAndDestroy"); var m = _director.Mission; Assert.AreEqual(3, m.SitePlaces.Length); Object.Destroy(_director.Site.gameObject); yield return null;
            foreach (var site in m.SitePlaces)
            {
                Assert.That(Flat(site, m.PlayerStart), Is.InRange(750f, 1100f)); var spots = 0;
                for (var i = 0; i < 48; i++) { var at = site + Quaternion.Euler(0, i * 7.5f, 0) * Vector3.forward * (200 + 60 * (i % 4)); if (NavMesh.SamplePosition(at, out var hit, 6, NavMesh.AllAreas) && Clear(hit.position + Vector3.up * 2, site + Vector3.up * 1.4f)) { Way(m.PlayerStart, hit.position); spots++; } }
                Assert.Greater(spots, 5, $"places to shoot from at {site}");
            }
            yield return Leave();
        }

        /// <summary>A place 5 m behind the bank, on the side away from the goal, and the bank itself.</summary>
        static IEnumerable<(Vector3 place, LowCover bank)> Behind(Vector3 goal)
        {
            foreach (var bank in LowCover.All) { var side = Mathf.Sign(Vector3.Dot(bank.transform.forward, bank.transform.position - goal)); if (NavMesh.SamplePosition(bank.transform.position + bank.transform.forward * side * 5, out var hit, 3, NavMesh.AllAreas)) yield return (hit.position, bank); }
        }

        static bool Covered(Vector3 place, Vector3 goal) => Clear(place + (goal - place).normalized * 1.5f + Vector3.up * 2, goal + Vector3.up * 1.4f) && !Clear(goal + Vector3.up * 2, place + Vector3.up * .9f);

        [UnityTest] public IEnumerator Every_site_can_be_shot_at_with_the_hull_covered()
        {
            yield return Load("FindAndDestroy"); var m = _director.Mission; Object.Destroy(_director.Site.gameObject); yield return null;
            foreach (var site in m.SitePlaces) { var good = Behind(site).Where(b => Flat(b.place, site) is > 130 and < 400 && Covered(b.place, site)).ToArray(); Assert.GreaterOrEqual(good.Length, 2, $"low banks for {site}"); foreach (var b in good) Way(m.PlayerStart, b.place); }
            yield return Leave();
        }

        [UnityTest] public IEnumerator Bridge_can_be_covered_from_the_front_and_from_both_sides()
        {
            yield return Load("HoldTheBridge"); var bridge = _director.Line.transform.position + Vector3.forward * 30; var good = Behind(bridge).Where(b => Flat(b.place, bridge) < 300 && b.place.z < bridge.z && Covered(b.place, bridge)).Select(b => { Way(_director.Mission.PlayerStart, b.place); return Mathf.Atan2(b.place.x - bridge.x, bridge.z - b.place.z) * Mathf.Rad2Deg; }).ToArray();
            Assert.IsTrue(good.Any(a => a < -40), "from the west " + string.Join(", ", good)); Assert.IsTrue(good.Any(a => a > 40), "from the east " + string.Join(", ", good)); Assert.IsTrue(good.Any(a => Mathf.Abs(a) < 30), "from the front " + string.Join(", ", good)); yield return Leave();
        }

        [UnityTest] public IEnumerator Shells_at_a_covered_tank_mostly_end_in_the_bank_and_its_own_fly_over()
        {
            yield return Load("HoldTheBridge"); var bridge = _director.Line.transform.position; var (place, bank) = Behind(bridge).Where(b => Covered(b.place, bridge)).OrderBy(b => Flat(b.place, bridge)).First(); var to = Vector3.ProjectOnPlane(bridge - place, Vector3.up).normalized; var body = _tank.GetComponent<Rigidbody>(); _tank.transform.SetPositionAndRotation(place + Vector3.up * .2f, Quaternion.LookRotation(to)); body.position = _tank.transform.position; body.rotation = _tank.transform.rotation; yield return Seconds(2);
            Assert.Less(Flat(body.position, place), 2); var crew = _station.GetComponent<TankCrew>(); var eye = bridge + Vector3.up * 2; Random.InitState(3); int through = 0, stopped = 0, all = 300; for (var i = 0; i < all; i++) { var aim = crew.PlaceSeenFrom(eye, TankCrew.RandomPlace(), null); var way = Quaternion.Euler(Random.Range(-.15f, .15f), Random.Range(-.15f, .15f), 0) * (aim - eye).normalized; if (Physics.Raycast(eye, way, out var hit, 500, ~0, QueryTriggerInteraction.Ignore)) { if (hit.rigidbody == body) through++; else if (hit.transform == bank.transform) stopped++; } }
            Assert.That(through / (float)all, Is.InRange(.15f, .6f), "some reach the turret"); Assert.Greater(stopped / (float)all, .3f, "ended in the bank"); var gun = _tank.GetComponent<TankSockets>().Gun.position; Assert.IsTrue(Clear(gun, eye)); yield return Leave();
        }

        [UnityTest] public IEnumerator Tank_does_not_climb_over_a_low_bank()
        {
            yield return Load("HoldTheBridge"); var bank = LowCover.All[0]; var body = _tank.GetComponent<Rigidbody>(); var from = bank.transform.position - bank.transform.forward * 12; var chassis = _tank; if (!chassis.Engine.IsOn) chassis.Engine.Toggle(); _tank.transform.SetPositionAndRotation(from + Vector3.up * .5f, bank.transform.rotation); body.position = _tank.transform.position; body.rotation = _tank.transform.rotation;
            _station.GetComponent<TankCrew>().enabled = false; for (var i = 0; i < 40; i++) { chassis.Input = new DriveInput { Throttle = 1 }; yield return Seconds(.2f); } var side = Vector3.Dot(body.position - bank.transform.position, bank.transform.forward); Assert.That(side, Is.InRange(-8f, 0f), "drove up to it and stayed in front"); Assert.Greater(_tank.transform.up.y, .8f); yield return Leave();
        }

        [UnityTest] public IEnumerator River_is_crossed_only_over_the_bridge()
        {
            yield return Load("HoldTheBridge"); var bridge = _director.Line.transform.position; var way = Way(new Vector3(-400, 0, -200), new Vector3(-400, 0, 400)); Assert.IsTrue(way.Any(p => Flat(p, bridge) < 60), "over the bridge"); Assert.Greater(Length(way), 900); yield return Leave();
        }

        [UnityTest] public IEnumerator No_way_leads_through_the_rails_of_the_bridge()
        {
            yield return Load("HoldTheBridge"); var rails = Object.FindObjectsByType<BoxCollider>().Where(b => b.name == "Rail").ToArray(); Assert.AreEqual(2, rails.Length); var open = new List<Vector3>();
            foreach (var rail in rails) for (var z = -25.5f; z <= 25.5f; z += 1.5f) { var place = rail.bounds.center + new Vector3(0, -.4f, z); if (NavMesh.SamplePosition(place, out var hit, 1.5f, NavMesh.AllAreas)) open.Add(place); }
            yield return Leave(); CollectionAssert.IsEmpty(open);
        }

        /// <summary>Over the bridge from its middle and sharply round its corner, at both ends and to both sides.</summary>
        [UnityTest] public IEnumerator Driver_turns_off_only_after_it_has_left_the_bridge()
        {
            yield return Load("HoldTheBridge"); foreach (var e in Object.FindObjectsByType<EnemyVehicle>()) Object.Destroy(e.gameObject); _director.enabled = false; var middle = _director.Line.transform.position + Vector3.forward * 30; var driver = _tank.GetComponent<AutoDriver>(); var body = _tank.GetComponent<Rigidbody>(); if (!_tank.Engine.IsOn) _tank.Engine.Toggle(); _station.SwitchTo(CrewRole.Gunner);
            var touch = _tank.gameObject.AddComponent<RailTouch>(); var wrong = new List<string>(); var all = 0;
            foreach (var end in new[] { 1, -1 }) foreach (var side in new[] { 1, -1 }) foreach (var lane in new[] { -5f, 0, 5 }) foreach (var beyond in new[] { 2f, 10, 22 })
            {
                var from = middle + new Vector3(lane, .2f, -end * 12); _tank.transform.SetPositionAndRotation(from, Quaternion.Euler(0, end > 0 ? 0 : 180, 0)); body.position = from; body.rotation = _tank.transform.rotation; body.linearVelocity = body.angularVelocity = Vector3.zero; yield return Seconds(1); touch.Seconds = 0; all++;
                if (!driver.TryRedirect(middle + new Vector3(side * 34, 0, end * (26 + beyond)))) { wrong.Add($"{end} {side} {lane} {beyond}: no way"); continue; }
                var goal = _station.Orders.Route[0]; var t = 0f; for (; t < 40 && _station.Orders.Kind == DriveOrderKind.Route; t += .2f) yield return Seconds(.2f);
                if (_station.Orders.LastEnd != OrderEndReason.Completed || touch.Seconds > 0) wrong.Add($"end {end} side {side} lane {lane} beyond {beyond}: {_station.Orders.Kind} {_station.Orders.LastEnd} after {t:0} s, touched {touch.Seconds:0.0} s, at {body.position - middle}, goal {goal - middle}");
            }
            yield return Leave(); Assert.IsEmpty(wrong, $"{wrong.Count} of {all}\n" + string.Join("\n", wrong));
        }
        sealed class RailTouch : MonoBehaviour { public float Seconds; void OnCollisionStay(Collision c) { if (c.collider.name == "Rail") Seconds += Time.fixedDeltaTime; } }

        [UnityTest] public IEnumerator Tank_in_the_river_is_put_back()
        {
            yield return Load("HoldTheBridge"); yield return Seconds(4); var body = _tank.GetComponent<Rigidbody>(); var water = Object.FindObjectsByType<Water>(); Assert.Greater(water.Length, 0); var start = body.position; var river = Water.PlaceIn(-300); _tank.transform.position = body.position = river + Vector3.up; yield return Seconds(1.5f); Assert.IsTrue(Water.Covers(body.position), $"{body.position}");
            yield return Until(() => Flat(body.position, start) < 30, 12, "back on land"); for (var i = 0; i < 20; i++) { yield return Seconds(.1f); Assert.Greater(_tank.transform.up.y, .95f, "not spinning"); Assert.Less(body.linearVelocity.magnitude, 4); } yield return Leave();
        }

        [UnityTest] public IEnumerator Safe_route_is_longer_and_out_of_sight()
        {
            yield return Load("FindAndDestroy"); var m = _director.Mission; var points = new List<Vector3> { m.PlayerStart }; foreach (var p in m.SafeRoute) points.AddRange(Way(points[^1], p).Skip(1)); var safe = Length(points); var direct = Length(Way(m.PlayerStart, m.SafeRoute[^1])); Assert.Greater(safe, direct * 1.15f, $"{safe:0} and {direct:0} m");
            for (var i = 1; i < points.Count; i++) for (var t = 0f; t < 1; t += 5 / Mathf.Max(5, Vector3.Distance(points[i - 1], points[i])))
            {
                var at = Vector3.Lerp(points[i - 1], points[i], t) + Vector3.up * 1.5f;
                foreach (var site in m.SitePlaces) { var d = Flat(at, site); Assert.Greater(d, 250, "never at the site itself"); Assert.IsTrue(d > 550 || !Clear(at, site + Vector3.up * 2.3f), $"seen at {at} from {site}, {d:0} m"); }
            }
            yield return Leave();
        }

        [UnityTest] public IEnumerator Every_wave_comes_over_the_bridge([Values] Difficulty difficulty)
        {
            yield return Load("HoldTheBridge"); var m = _director.Mission; var setup = m.At(difficulty); Assert.AreEqual(3, setup.Waves); Assert.AreEqual(new[] { 4, 6, 8 }[(int)difficulty], setup.Enemies.Length); Assert.IsTrue(setup.Enemies.Single(e => e.MainTank).Wave == 3); var bridge = _director.Line;
            foreach (var group in setup.Enemies)
            {
                if (!group.Behind) Assert.IsFalse(bridge.Crossed(group.Path[0])); if (group.Prefab.name == "EnemyMissileCarrier") { foreach (var post in group.Path) { Way(group.Path[0], post); Assert.IsFalse(bridge.Crossed(post)); } continue; }
                if (group.Behind) { Assert.IsTrue(bridge.Crossed(group.Path[0])); Assert.AreNotEqual(Difficulty.Easy, difficulty); Assert.Greater(Flat(group.Path[0], m.PlayerStart), 400); for (var i = 1; i < group.Path.Length; i++) Way(group.Path[i - 1], group.Path[i]); continue; }
                Assert.IsTrue(bridge.Crossed(group.Path[^1]), group.Prefab.name); for (var i = 1; i < group.Path.Length; i++) Way(group.Path[i - 1], group.Path[i]); Assert.Greater(Flat(group.Path[0], m.PlayerStart), 400);
            }
            Assert.Greater(setup.Enemies.Select(e => Mathf.Sign(e.Path[0].x - bridge.transform.position.x)).Distinct().Count(), 1, "two directions"); Assert.AreEqual(new[] { 0, 2, 4 }[(int)difficulty], setup.Enemies.Count(e => e.Behind), "tanks on our bank"); yield return Leave();
        }

        [UnityTest] public IEnumerator Guards_of_the_site_can_go_everywhere_and_start_far_from_the_player([Values] Difficulty difficulty)
        {
            yield return Load("FindAndDestroy"); var m = _director.Mission; var setup = m.At(difficulty); Assert.AreEqual(new[] { 1, 4, 5 }[(int)difficulty], setup.Enemies.Length); foreach (var group in setup.Enemies) for (var i = 0; i < group.Path.Length; i++) { Way(group.Path[i], group.Path[(i + 1) % group.Path.Length]); Assert.Greater(Flat(group.Path[i], m.PlayerStart), 400); foreach (var p in m.SafeRoute) Assert.Greater(Flat(group.Path[i], p), 90, "not on the safe way"); }
            yield return Leave();
        }

        [UnityTest] public IEnumerator Harder_tanks_have_the_armor_and_shells_of_their_difficulty()
        {
            yield return Load("HoldTheBridge"); foreach (var (d, mm) in new[] { (Difficulty.Easy, 120f), (Difficulty.Medium, 150), (Difficulty.Hard, 180) }) { var setup = _director.Mission.At(d); Assert.AreEqual(mm, 120 * setup.TankPenetration, .1f); var main = setup.Enemies.Single(e => e.MainTank); Assert.AreEqual(d == Difficulty.Easy ? 1 : 3, main.Front); Assert.AreEqual(d == Difficulty.Hard, main.Era); } yield return Leave();
        }

        [UnityTest] public IEnumerator Main_tank_gets_across_when_nobody_stops_it()
        {
            yield return Load("HoldTheBridge"); var m = Object.Instantiate(_director.Mission); var main = m.Enemies.Single(e => e.MainTank); main.Wave = 1; m.Enemies = new[] { main }; yield return Leave(); GameSession.NewGame(ScriptableObject.CreateInstance<EconomyRules>(), new[] { 30, 8, 8, 1500, 0 }); SetMission(m);
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single)); _director = Object.FindAnyObjectByType<MissionDirector>(); _station = Object.FindAnyObjectByType<CrewStation>(); yield return Seconds(.2f); _station.GetComponent<Rigidbody>().position = new Vector3(-520, 6, -500);
            var start = Time.fixedTime; yield return Until(() => _director.Result != MissionEnd.None, 300, "crossing"); Assert.AreEqual(MissionEnd.BridgeCrossed, _director.Result); Assert.That(Time.fixedTime - start, Is.InRange(80f, 240f)); yield return Leave();
        }

        [UnityTest] public IEnumerator Wreck_on_the_bridge_does_not_close_it()
        {
            yield return Load("HoldTheBridge"); var bridge = _director.Line.transform.position + Vector3.forward * 30; var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/EnemyTank.prefab"), bridge + Vector3.up * .3f, Quaternion.Euler(0, 90, 0)).GetComponent<EnemyVehicle>(); enemy.Path = new Vector3[0]; yield return Seconds(1); enemy.Health.Parts.Damage(VehiclePart.Cannon, 2); enemy.Health.Parts.Damage(VehiclePart.Engine, 2);
            yield return Seconds(1); Assert.IsFalse(enemy.Alive); yield return Seconds(12); yield return null; Assert.IsTrue(!enemy, "pushed off the bridge"); yield return Seconds(1); Way(new Vector3(40, 0, 160), new Vector3(40, 0, -20)); yield return Leave();
        }

        [UnityTest] public IEnumerator Nobody_sees_the_player_at_the_start([Values("FindAndDestroy", "HoldTheBridge")] string name)
        { yield return Load(name); for (var i = 0; i < 10; i++) { yield return Seconds(1); foreach (var e in Object.FindObjectsByType<EnemyVehicle>()) Assert.IsFalse(e.SeesPlayer, e.name); } Assert.AreEqual(MissionEnd.None, _director.Result); Assert.Greater(_tank.transform.up.y, .98f); yield return Leave(); }

        [UnityTest] public IEnumerator No_gun_points_at_the_start([Values("FindAndDestroy", "HoldTheBridge", "Pursuit")] string name, [Values] Difficulty difficulty)
        {
            yield return Load(name); var m = _director.Mission; var start = m.PlayerStart + Vector3.up * 2; var seen = m.At(difficulty).Enemies.Where(e => e.Wave == 1 && Flat(e.Path[0], start) < 700 && Clear(start + (e.Path[0] - start).normalized * 6, e.Path[0] + Vector3.up * 2)).Select(e => $"{e.Prefab.name} {e.Path[0]}").ToArray(); yield return Leave(); CollectionAssert.IsEmpty(seen);
        }

        [UnityTest] public IEnumerator Damage_comes_along_into_the_mission()
        {
            GameSession.Reset(); var state = new CampaignState(ScriptableObject.CreateInstance<EconomyRules>(), new[] { 30, 8, 8, 1500, 0 }); state.Tank.Ammo[1] = 3; typeof(GameSession).GetProperty("Campaign").SetValue(null, state); SetMission(Definition("FindAndDestroy"));
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single)); yield return Seconds(.5f); Assert.AreEqual(3, Object.FindAnyObjectByType<CrewStation>().GetComponent<TankTurret>().Ammo.Count(AmmoType.Heat)); yield return Leave();
        }
    }
}
