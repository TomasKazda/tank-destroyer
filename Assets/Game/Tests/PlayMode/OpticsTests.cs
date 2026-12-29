using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>What the play test of stage 4 missed in the periscope.</summary>
    public class OpticsTests : EnemyTest
    {
        Hud _hud; CameraRig _rig; AutoNavigator _navigator;

        IEnumerator Periscope()
        { yield return Field(CrewRole.Navigator); _hud = Station.GetComponent<Hud>(); _rig = Station.GetComponent<CameraRig>(); _navigator = Station.GetComponent<AutoNavigator>(); Station.ToggleNavigatorView(); yield return Frame(); }

        IEnumerator LookAt(Vector3 place, float seconds) { for (var i = Mathf.RoundToInt(seconds / Dt); i > 0; i--) { _rig.LookAt(place); yield return new WaitForFixedUpdate(); } yield return Frame(); }

        [Test] public void Periscope_is_the_highest_eye_of_the_crew([Values("PlayerTank", "PlayerTankDetailed")] string name)
        {
            var sockets = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{name}.prefab").GetComponent<TankSockets>(); Assert.AreEqual(4.2f, sockets.Periscope.position.y, .05f); Assert.IsTrue(sockets.Periscope.IsChildOf(sockets.Turret));
            Assert.Less(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/EnemyTank.prefab").GetComponent<TankSockets>().Periscope.position.y, 3, "enemies see as before");
        }

        [Test] public void Mast_stands_on_the_turret_and_carries_the_head_without_a_gap([Values("PlayerTank", "PlayerTankDetailed")] string name)
        {
            var tank = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{name}.prefab"))); var eye = tank.GetComponent<TankSockets>().Periscope; var spans = new List<(float low, float high)>();
            foreach (var part in eye.parent.GetComponentsInChildren<MeshFilter>()) { var points = part.sharedMesh.vertices; var corners = part.sharedMesh.triangles; for (var i = 0; i < corners.Length; i += 3) { float a = part.transform.TransformPoint(points[corners[i]]).y, b = part.transform.TransformPoint(points[corners[i + 1]]).y, c = part.transform.TransformPoint(points[corners[i + 2]]).y; spans.Add((Mathf.Min(a, b, c), Mathf.Max(a, b, c))); } }
            spans.Sort(); Assert.IsNotEmpty(spans); var top = spans[0].high; Assert.Less(spans[0].low, 2.54f, "on the roof"); foreach (var (low, high) in spans) { Assert.Less(low, top + .002f, $"gap at {top:0.00} m"); top = Mathf.Max(top, high); } Assert.Greater(top, eye.position.y);
        }

        [UnityTest] public IEnumerator Periscope_sees_over_a_wall_that_blocks_the_gun()
        {
            yield return Periscope(); var wall = Box("Wall", new Vector3(0, 2.5f, 15), new Vector3(60, 5, 1)); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 200)); yield return LookAt(enemy.AimPoint, 1); Assert.IsFalse(_navigator.IsSpotted(enemy.Id), "5 m is too much");
            wall.transform.localScale = new Vector3(60, 5.4f, 1); wall.transform.position = new Vector3(0, 0, 15); yield return LookAt(enemy.AimPoint, 1); Assert.IsTrue(_navigator.IsSpotted(enemy.Id)); Assert.IsFalse(BattleRegistry.ClearLine(Station.GetComponent<TankSockets>().Gun.position, enemy.AimPoint, enemy, Tank.GetComponent<Rigidbody>()));
        }

        [UnityTest] public IEnumerator Clicking_through_the_periscope_changes_the_gunners_target()
        {
            yield return Periscope(); SetMode(FireMode.Defend); foreach (var type in AmmoBar.Shown) Turret.Ammo.SetPermission(type, CrewUse.Yes); var near = Target(new Vector3(-20, 0, 200)); var far = Target(new Vector3(20, 0, 320)); Turret.Weapons = Object.Instantiate(Turret.Weapons); yield return Seconds(1);
            yield return LookAt(near.AimPoint, 1); yield return Tap(Mouse.leftButton); yield return Seconds(.2f); Assert.AreEqual(near.Id, Gunner.CurrentTarget); yield return LookAt(far.AimPoint, 1); yield return Tap(Mouse.leftButton); yield return Seconds(.2f); yield return Frame(); Assert.AreEqual(far.Id, Gunner.CurrentTarget); Assert.IsTrue(Station.Marks.IsMarked(near.Id));
            Assert.IsTrue(_hud.Targets.Framed(far.Id)); StringAssert.Contains("Střelec sem míří", _hud.Targets.TextOf(far.Id)); yield return LookAt(near.AimPoint, .1f); yield return Tap(Mouse.leftButton); yield return Seconds(.2f); Assert.AreEqual(near.Id, Gunner.CurrentTarget, "and back with one click");
        }

        [UnityTest] public IEnumerator Damage_of_the_enemy_shows_in_the_optics()
        {
            yield return Periscope(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 780)); yield return LookAt(enemy.AimPoint, 1); Assert.IsTrue(_hud.Targets.Shows(enemy.Id)); Assert.AreEqual(Color.white, _hud.Targets.SignColor(enemy.Id)); StringAssert.Contains("Tank, ", _hud.Targets.TextOf(enemy.Id)); StringAssert.Contains("bez poškození", _hud.Targets.TextOf(enemy.Id));
            enemy.Health.Parts.Damage(VehiclePart.Optics, 1); yield return LookAt(enemy.AimPoint, .1f); Assert.AreEqual(DamagePanel.Worse, _hud.Targets.SignColor(enemy.Id)); enemy.Health.Parts.Damage(VehiclePart.LeftTrack, 2); yield return LookAt(enemy.AimPoint, .1f); Assert.AreEqual(DamagePanel.Worse, _hud.Targets.SignColor(enemy.Id), "one more shell would not finish it"); StringAssert.Contains("nejede", _hud.Targets.TextOf(enemy.Id));
            for (var i = 0; i < 3; i++) { ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return LookAt(enemy.AimPoint, .3f); } Assert.IsTrue(enemy.Alive); Assert.AreEqual(DamagePanel.Bad, _hud.Targets.SignColor(enemy.Id));
            Health.Parts.Damage(VehiclePart.Optics, 2); Station.SwitchTo(CrewRole.Gunner); yield return LookAt(enemy.AimPoint, .2f); Assert.IsFalse(_hud.Targets.Shows(enemy.Id), "nothing to read in destroyed optics");
        }

        [UnityTest] public IEnumerator Optics_lost_in_another_seat_do_not_leave_the_periscope_open()
        { yield return Periscope(); Station.SwitchTo(CrewRole.Driver); Health.Parts.Damage(VehiclePart.Optics, 2); Station.SwitchTo(CrewRole.Navigator); yield return Frame(); Assert.IsFalse(Station.OnPeriscope); Assert.IsTrue(Station.OnMap); }

        [UnityTest] public IEnumerator Marked_target_is_framed_even_when_the_gunner_may_not_shoot()
        { yield return Periscope(); var target = Target(new Vector3(0, 0, 250)); yield return LookAt(target.AimPoint, 1); yield return Tap(Mouse.leftButton); yield return LookAt(target.AimPoint, .1f); Assert.AreEqual(FireMode.HoldFire, Gunner.Mode); Assert.IsTrue(_hud.Targets.Framed(target.Id)); StringAssert.Contains("Označený cíl", _hud.Targets.TextOf(target.Id)); }

        [UnityTest] public IEnumerator Gunner_leaves_a_marked_target_behind_an_obstacle_when_another_one_attacks()
        {
            yield return Periscope(); SetMode(FireMode.Defend); Box("Low", new Vector3(0, 1.25f, 30), new Vector3(60, 2.5f, 1)); var marked = Target(new Vector3(0, 0, 200)); yield return LookAt(marked.AimPoint, 1); Assert.IsTrue(_navigator.IsSpotted(marked.Id)); Station.Marks.Toggle(marked.Id); yield return Seconds(3); yield return Frame(); Assert.AreEqual(marked.Id, Gunner.CurrentTarget, "nobody else to deal with"); Assert.AreEqual("Nemůže střílet: cíl je za překážkou", _hud.GunnerText);
            var attacker = Target(new Vector3(200, 0, 0), aims: true); yield return Seconds(1); Assert.AreEqual(attacker.Id, Gunner.CurrentTarget); attacker.Aims = false; yield return Seconds(1); Assert.AreEqual(marked.Id, Gunner.CurrentTarget);
        }

        [UnityTest] public IEnumerator Words_stand_only_where_the_player_looks()
        { yield return Periscope(); var middle = Target(new Vector3(0, 0, 250)); var aside = Target(new Vector3(50, 0, 250)); yield return LookAt(middle.AimPoint, 1); Assert.IsTrue(_hud.Targets.Shows(aside.Id)); Assert.AreEqual("", _hud.Targets.TextOf(aside.Id)); Assert.AreNotEqual("", _hud.Targets.TextOf(middle.Id)); Station.SwitchTo(CrewRole.Driver); yield return Frame(); Assert.IsFalse(_hud.Targets.Shows(middle.Id)); }

        [UnityTest] public IEnumerator Unidentified_enemy_has_no_sign()
        { yield return Periscope(); var enemy = Enemy("EnemyTank", new Vector3(60, 0, 780)); yield return LookAt(new Vector3(0, 1, 780), 1); Assert.IsFalse(_navigator.IsSpotted(enemy.Id)); Assert.IsFalse(_hud.Targets.Shows(enemy.Id)); }

        [UnityTest] public IEnumerator Gunner_reads_which_shell_suits_the_target()
        { yield return Field(CrewRole.Gunner); _hud = Station.GetComponent<Hud>(); _rig = Station.GetComponent<CameraRig>(); var site = Target(new Vector3(0, 0, 250), kind: TargetKind.Structure); yield return LookAt(site.AimPoint, 1); StringAssert.Contains("Vhodná střela: Tříštivá", _hud.Targets.TextOf(site.Id)); }

        [UnityTest] public IEnumerator Small_map_is_open_only_in_the_periscope_and_shows_the_enemies()
        {
            yield return Periscope(); var map = _hud.SmallMap; var enemy = Target(new Vector3(100, 0, 200)); yield return Seconds(1); yield return Frame(); Assert.IsTrue(map.IsOpen); CollectionAssert.Contains(map.ShownEnemies, enemy.Id);
            Station.ToggleNavigatorView(); yield return Frame(); Assert.IsFalse(map.IsOpen); Station.SwitchTo(CrewRole.Driver); yield return Frame(); Assert.IsFalse(map.IsOpen);
        }

        [UnityTest] public IEnumerator G_in_the_periscope_sends_the_driver_to_the_place_in_the_middle()
        {
            yield return Periscope(); var said = new List<string>(); Station.Announced += said.Add; Station.GetComponent<AutoDriver>().TryAddWaypoint(new Vector3(-100, 0, 0)); yield return LookAt(new Vector3(60, 0, 120), .2f); yield return Tap(Keys.gKey);
            Assert.AreEqual(1, Station.Orders.Route.Count, "instead of the old route"); Assert.Less(Flat(Station.Orders.Route[0], new Vector3(60, 0, 120)), 4); StringAssert.StartsWith("Nová trasa na zaměřené místo", said[^1]);
            _rig.LookAt(new Vector3(0, 300, 400)); yield return Frame(); yield return Tap(Keys.gKey); Assert.AreEqual("Tam se nedostaneme", said[^1]); Assert.AreEqual(1, Station.Orders.Route.Count); yield return Tap(Keys.spaceKey); Assert.AreEqual(0, Station.Orders.Route.Count);
        }
    }
}
