using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class NavigatorTests : InputTest
    {
        MapView _map;
        IReadOnlyList<Vector3> Route => Station.Orders.Route;

        IEnumerator Map()
        {
            BuildNavMesh(); yield return Player(CrewRole.Navigator); _map = Station.GetComponent<MapView>(); yield return null;
            SetMode(FireMode.HoldFire); Assert.IsTrue(_map.IsOpen);
        }

        IEnumerator Click(Vector3 world, Vector2 offset = default)
        { Devices.Set(Mouse.position, _map.WorldToScreen(world) + offset); yield return null; yield return Tap(Mouse.leftButton); }

        void SmallGround() => Box("Ground", new Vector3(0, -.5f, 0), new Vector3(500, 1, 500));

        [UnityTest] public IEnumerator Left_click_on_ground_adds_waypoint()
        {
            SmallGround(); yield return Map(); yield return Click(new Vector3(60, 0, 40));
            Assert.AreEqual(1, Route.Count); Assert.Less(Flat(Route[0], new Vector3(60, 0, 40)), 2);
        }

        [UnityTest] public IEnumerator Left_click_on_enemy_marks_and_adds_no_waypoint()
        {
            SmallGround(); yield return Map(); var target = Target(new Vector3(50, 0, 50)); yield return Seconds(.5f);
            yield return Click(target.AimPoint, new Vector2(13, 0));
            Assert.IsTrue(Station.Marks.IsMarked(target.Id)); Assert.AreEqual(0, Route.Count);
            yield return Click(target.AimPoint, new Vector2(60, 0)); Assert.AreEqual(1, Route.Count);
        }

        [UnityTest] public IEnumerator Right_click_removes_last_waypoint_and_space_clears_route()
        {
            SmallGround(); yield return Map();
            yield return Click(new Vector3(60, 0, 40)); yield return Click(new Vector3(60, 0, 60)); yield return Click(new Vector3(-60, 0, 60));
            Assert.AreEqual(3, Route.Count);
            yield return Tap(Mouse.rightButton); Assert.AreEqual(2, Route.Count);
            yield return Tap(Keys.spaceKey); Assert.AreEqual(0, Route.Count);
        }

        IEnumerator ClickOn(string text)
        {
            foreach (var label in Object.FindObjectsByType<TMPro.TMP_Text>()) if (label.text.Contains(text)) { Devices.Set(Mouse.position, (Vector2)label.rectTransform.TransformPoint(label.textBounds.center)); yield return null; yield return Tap(Mouse.leftButton); yield return Frame(); yield break; }
            Assert.Fail(text + " is not on the screen");
        }

        [UnityTest] public IEnumerator Panels_over_the_map_take_the_mouse_and_add_no_waypoint()
        {
            Ground(); yield return Map(); yield return Frame(); var hud = Station.GetComponent<Hud>(); yield return ClickOn("volná"); Assert.AreEqual(FireMode.FreeFire, Gunner.Mode); yield return ClickOn("zakázaná"); Assert.AreEqual(FireMode.HoldFire, Gunner.Mode); yield return Tap(Keys.fKey); Assert.AreEqual(FireMode.Defend, Gunner.Mode); Assert.AreEqual(0, Route.Count); var allowed = Turret.Ammo.Permission(AmmoType.HighExplosive); yield return ClickOn("Tříštivá"); Assert.AreEqual((CrewUse)(((int)allowed + 1) % 3), Turret.Ammo.Permission(AmmoType.HighExplosive)); Assert.IsFalse(hud.Crew.IsOpen); Assert.AreEqual(0, Route.Count); yield return Tap(Keys.cKey); Assert.IsTrue(hud.Crew.IsOpen);
            var panel = GameObject.Find("CrewPanel").GetComponentInChildren<TMPro.TMP_Text>(); panel.ForceMeshUpdate(); var line = panel.textInfo.lineInfo[2]; Devices.Set(Mouse.position, (Vector2)panel.rectTransform.TransformPoint(new Vector3(panel.rectTransform.rect.xMin + 60, (line.ascender + line.descender) / 2))); yield return null; yield return Tap(Mouse.leftButton);
            Assert.AreEqual(CrewUse.No, Turret.Ammo.Permission(AmmoType.Heat)); yield return ClickOn("Stojí, čeká na povel"); Assert.AreEqual(CrewRole.Driver, Station.Role, "the whole row is the seat"); Assert.AreEqual(0, Route.Count); yield return Tap(Keys.digit3Key); yield return Frame(); yield return ClickOn("km/h"); Assert.AreEqual(0, Route.Count); yield return Tap(Keys.f1Key); yield return ClickOn("Tab periskop"); Assert.AreEqual(0, Route.Count); yield return ClickOn("Střelec"); Assert.AreEqual(CrewRole.Gunner, Station.Role); Assert.AreEqual(0, Route.Count);
        }

        Hud Hud => Station.GetComponent<Hud>();
        Rect Area => Hud.Table.AreaPixels;
        IEnumerator ClickAt(Vector2 pixel) { Devices.Set(Mouse.position, pixel); yield return null; yield return Tap(Mouse.leftButton); }

        [UnityTest] public IEnumerator Map_has_its_own_rectangle([Values(1920, 1440, 2560)] int width)
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)width, 1080, "hud"); SmallGround(); yield return Map(); yield return Frame(); yield return Frame(); Assert.AreEqual(width, Screen.width); var start = Tank.transform.position; Assert.Greater(Area.width, width * .35f); Assert.Less(Area.height, 1000);
            Assert.Less(Vector2.Distance(Area.center, _map.WorldToScreen(Tank.transform.position)), 2); Assert.IsTrue(Area.Contains(_map.WorldToScreen(new Vector3(0, 0, 138))), "the goal of the first lesson"); foreach (var panel in Hud.ShownPanels) { var c = new Vector3[4]; panel.GetWorldCorners(c); Assert.IsFalse(new Rect(c[0], c[2] - c[0]).Overlaps(Area), panel.name); }
            yield return Click(new Vector3(30, 0, 40)); Assert.AreEqual(1, Route.Count); Assert.Less(Flat(Route[0], new Vector3(30, 0, 40)), 2); UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "hud"); yield return Frame(); yield return Frame(); Assert.Less(Vector2.Distance(Area.center, _map.WorldToScreen(start)), 2, "a change of the resolution while it is open"); yield return Click(new Vector3(-30, 0, 40)); Assert.Less(Flat(Route[^1], new Vector3(-30, 0, 40)), 2);
        }

        [UnityTest] public IEnumerator Click_outside_the_map_adds_no_waypoint()
        { SmallGround(); yield return Map(); yield return Frame(); var a = Area; foreach (var at in new[] { new Vector2(a.xMin - 6, a.center.y), new Vector2(a.xMax + 6, a.center.y), new Vector2(a.center.x, a.yMin - 6), new Vector2(a.center.x, a.yMax + 6) }) { yield return ClickAt(at); Assert.AreEqual(0, Route.Count, at.ToString()); } yield return ClickAt(new Vector2(a.xMin + 20, a.center.y)); Assert.AreEqual(1, Route.Count); }

        [UnityTest] public IEnumerator List_shows_what_the_map_shows()
        {
            SmallGround(); Box("Wall", new Vector3(0, 4, 40), new Vector3(60, 8, 1)); yield return Map(); var hidden = Target(new Vector3(0, 0, 80)); var far = Target(new Vector3(120, 0, 0)); var near = Target(new Vector3(-50, 0, 0), kind: TargetKind.Light); yield return Seconds(.5f); yield return Frame(); yield return Frame(); var list = Hud.Table.Enemies;
            CollectionAssert.AreEqual(new[] { near.Id, far.Id }, list.Ids, "the nearest first"); CollectionAssert.AreEquivalent(_map.ShownEnemies, list.Ids); StringAssert.Contains("Lehké vozidlo", list.TextOf(near.Id)); StringAssert.IsMatch(@"(49|50) m", list.TextOf(near.Id)); CollectionAssert.DoesNotContain(list.Ids, hidden.Id);
            far.transform.position = new Vector3(0, 1.25f, 60); Physics.SyncTransforms(); yield return Seconds(1); yield return Frame(); yield return Frame(); CollectionAssert.Contains(_map.RememberedEnemies, far.Id); Assert.AreEqual(far.Id, list.Ids[^1]); StringAssert.Contains("naposledy viděný", list.TextOf(far.Id)); StringAssert.DoesNotMatch(@"\d m", list.TextOf(far.Id));
        }

        [UnityTest] public IEnumerator Click_on_a_row_marks_the_target()
        {
            SmallGround(); yield return Map(); var target = Target(new Vector3(50, 0, 50)); yield return Seconds(.5f); yield return Frame(); yield return Frame(); var at = Hud.Table.Enemies.PlaceOf(target.Id); yield return ClickAt(at); Assert.IsTrue(Station.Marks.IsMarked(target.Id)); yield return Frame(); StringAssert.Contains("označený", Hud.Table.Enemies.TextOf(target.Id)); yield return ClickAt(at); Assert.IsFalse(Station.Marks.IsMarked(target.Id)); Assert.AreEqual(0, Route.Count);
        }

        [UnityTest] public IEnumerator Row_of_a_target_gone_in_this_picture_is_harmless()
        { SmallGround(); yield return Map(); var target = Target(new Vector3(50, 0, 50)); yield return Seconds(.5f); yield return Frame(); yield return Frame(); var list = Hud.Table.Enemies; var at = list.PlaceOf(target.Id); var id = target.Id; Object.DestroyImmediate(target.gameObject); Assert.IsTrue(list.TakesClick(at)); Assert.IsFalse(Station.Marks.IsMarked(id)); yield return ClickAt(at); Assert.AreEqual(0, Route.Count); CollectionAssert.DoesNotContain(list.Ids, id); }

        [UnityTest] public IEnumerator Nine_enemies_take_eight_rows()
        { SmallGround(); yield return Map(); Assert.AreEqual("Zatím žádní", Hud.Table.Enemies.Rest); for (var i = 0; i < 9; i++) Target(new Vector3(-80 + i * 20, 0, 60 + i)); yield return Seconds(.5f); yield return Frame(); yield return Frame(); Assert.AreEqual(7, Hud.Table.Enemies.Ids.Count); Assert.AreEqual("a další 2", Hud.Table.Enemies.Rest); }

        [UnityTest] public IEnumerator Heading_switches_to_the_periscope()
        { SmallGround(); yield return Map(); yield return Frame(); yield return ClickOn("Periskop"); Assert.IsTrue(Station.OnPeriscope); yield return Frame(); Assert.IsFalse(Hud.Table.Shown); Assert.AreEqual(0, Route.Count); }

        [UnityTest] public IEnumerator Unspotted_enemy_is_not_on_map()
        {
            SmallGround(); Box("Wall", new Vector3(0, 4, 40), new Vector3(60, 8, 1)); yield return Map();
            var hidden = Target(new Vector3(0, 0, 80)); var seen = Target(new Vector3(80, 0, 0)); yield return Seconds(.5f); yield return Frame();
            CollectionAssert.AreEquivalent(new[] { seen.Id }, _map.ShownEnemies);
            Assert.AreEqual(0, _map.CameraMask & 1 << hidden.gameObject.layer, "the map camera must not draw enemies itself");
        }

        [UnityTest] public IEnumerator Map_is_closed_outside_the_navigator_seat()
        {
            SmallGround(); yield return Map();
            yield return Tap(Keys.tabKey); Assert.IsFalse(_map.IsOpen); yield return Tap(Keys.tabKey); Assert.IsTrue(_map.IsOpen);
            yield return Hold(Keys.leftAltKey); yield return Tap(Keys.tabKey); yield return LetGo(Keys.leftAltKey); Assert.IsTrue(_map.IsOpen, "Alt+Tab belongs to Windows");
            yield return Tap(Keys.digit1Key); Assert.IsFalse(_map.IsOpen);
        }

        [UnityTest] public IEnumerator Zoom_stays_between_150_and_1200_m()
        {
            SmallGround(); yield return Map();
            for (var i = 0; i < 15; i++) { Devices.Set(Mouse.scroll, new Vector2(0, 1)); yield return null; Devices.Set(Mouse.scroll, Vector2.zero); yield return null; }
            Assert.AreEqual(150, _map.MetersPerView, .1f);
            for (var i = 0; i < 15; i++) { Devices.Set(Mouse.scroll, new Vector2(0, -1)); yield return null; Devices.Set(Mouse.scroll, Vector2.zero); yield return null; }
            Assert.AreEqual(1200, _map.MetersPerView, .1f);
        }

        [UnityTest] public IEnumerator Refused_waypoint_shows_message()
        {
            SmallGround(); Box("Factory", new Vector3(80, 3, 0), new Vector3(60, 6, 60)); yield return Map();
            string said = null; Station.Announced += text => said = text;
            yield return Click(new Vector3(80, 0, 0)); Assert.AreEqual(0, Route.Count); Assert.AreEqual("Tam se nedostaneme", said);
        }

        IEnumerator Reports(CrewRole role, float distance, bool periscope, bool expected)
        {
            Ground(); yield return Player(role); if (periscope) Station.ToggleNavigatorView();
            var reports = new List<string>(); Station.GetComponent<AutoNavigator>().Report += text => { if (text.StartsWith("Nepřítel")) reports.Add(text); };
            Target(new Vector3(periscope ? 60 : 0, 0, distance)); yield return Seconds(1); // beside the centre, what is in it gets identified at any distance
            Assert.AreEqual(expected ? 1 : 0, reports.Count);
        }

        [UnityTest] public IEnumerator Level_1_reports_at_450_m() => Reports(CrewRole.Driver, 448, false, true);
        [UnityTest] public IEnumerator Level_1_does_not_identify_at_470_m() => Reports(CrewRole.Driver, 470, false, false);
        [UnityTest] public IEnumerator Movement_is_reported_from_farther_away_but_not_put_on_the_map()
        {
            Ground(); yield return Player(CrewRole.Driver); var navigator = Station.GetComponent<AutoNavigator>(); var said = new List<string>(); navigator.Report += said.Add; var far = Target(new Vector3(0, 0, 660)); var tooFar = Target(new Vector3(0, 0, -700)); var hidden = Target(new Vector3(400, 0, 0)); hidden.Hidden = true; Target(new Vector3(-600, 0, 0));
            far.SpeedKmh = 10; far.Path = new[] { new Vector3(4, 0, 660), new Vector3(0, 0, 660) }; tooFar.SpeedKmh = 10; tooFar.Path = new[] { new Vector3(4, 0, -700), new Vector3(0, 0, -700) }; yield return Seconds(30); CollectionAssert.AreEqual(new[] { "Pohyb vpředu, asi 650 metrů" }, said); Assert.IsFalse(navigator.IsSpotted(far.Id)); Assert.IsNull(navigator.LastSeen(far.Id)); far.SpeedKmh = 0; far.GetComponent<Rigidbody>().position = far.transform.position = far.transform.position + Vector3.back * 300; yield return Seconds(1); Assert.AreEqual("Nepřítel vpředu, 350 metrů", said[^1]); Assert.AreEqual(2, said.Count);
        }

        [UnityTest] public IEnumerator Periscope_spots_at_890_m() => Reports(CrewRole.Navigator, 890, true, true);
        [UnityTest] public IEnumerator Periscope_does_not_spot_at_910_m() => Reports(CrewRole.Navigator, 910, true, false);
        [UnityTest] public IEnumerator Periscope_does_not_see_far_behind_itself() => Reports(CrewRole.Navigator, -700, true, false);

        [UnityTest] public IEnumerator Reports_again_only_after_20_s_out_of_sight()
        {
            Ground(); yield return Player(CrewRole.Driver); SetMode(FireMode.HoldFire); var count = 0; Station.GetComponent<AutoNavigator>().Report += _ => count++;
            var target = Target(new Vector3(0, 0, 100)); yield return Seconds(1); Assert.AreEqual(1, count);
            Vector3 there = target.transform.position, away = there + Vector3.down * 60;
            target.transform.position = away; yield return Seconds(5); target.transform.position = there; yield return Seconds(1); Assert.AreEqual(1, count);
            target.transform.position = away; yield return Seconds(21); target.transform.position = there; yield return Seconds(1); Assert.AreEqual(2, count);
        }

        bool Seen(RangeTarget t) => Station.GetComponent<AutoNavigator>().IsSpotted(t.Id);

        [UnityTest] public IEnumerator Hidden_target_is_revealed_after_1_5_s_in_the_periscope()
        {
            Ground(); yield return Player(CrewRole.Navigator); Station.ToggleNavigatorView(); var target = Target(new Vector3(4, 0, 300)); target.Hidden = true; yield return Seconds(1.2f); Assert.IsFalse(Seen(target));
            yield return Seconds(.7f); Assert.IsTrue(Seen(target)); Station.ToggleNavigatorView(); yield return Seconds(3); Assert.IsTrue(Seen(target), "stays while somebody sees it");
            target.transform.position += Vector3.down * 60; yield return Seconds(.5f); target.transform.position += Vector3.up * 60; yield return Seconds(1); Assert.IsFalse(Seen(target), "has to be found again");
        }

        [UnityTest] public IEnumerator Automatic_navigator_never_reveals_hidden_target()
        {
            Ground(); var target = Target(new Vector3(0, 0, 200)); target.Hidden = true; yield return Player(CrewRole.Driver); yield return Seconds(20); Assert.IsFalse(Seen(target));
            Station.SwitchTo(CrewRole.Navigator); yield return Seconds(5); Assert.IsFalse(Seen(target)); // the map alone does not help either
            Station.ToggleNavigatorView(); Station.GetComponent<CameraRig>().LookAt(new Vector3(60, 1, 200)); yield return Seconds(5); Assert.IsFalse(Seen(target)); // away from the centre
        }

        [UnityTest] public IEnumerator Hidden_target_shows_within_150_m_and_after_its_shot()
        {
            Ground(); var near = Target(new Vector3(0, 0, 145)); var shooter = Target(new Vector3(100, 0, 200)); near.Hidden = shooter.Hidden = true; yield return Player(CrewRole.Driver); SetMode(FireMode.HoldFire);
            yield return Seconds(1); Assert.IsTrue(Seen(near)); Assert.IsFalse(Seen(shooter)); shooter.Shoots = true; yield return Seconds(1.5f); shooter.Shoots = false; Assert.IsTrue(Seen(shooter)); yield return Seconds(6); Assert.IsFalse(Seen(shooter));
        }

        [UnityTest] public IEnumerator Disabled_optics_close_the_periscope_and_leave_the_map()
        {
            Ground(); yield return Player(CrewRole.Navigator); var said = new List<string>(); Station.Announced += said.Add; Station.ToggleNavigatorView(); var parts = Station.GetComponent<VehicleHealth>().Parts;
            parts.Damage(VehiclePart.Optics, 1); Assert.IsTrue(Station.OnPeriscope); parts.Damage(VehiclePart.Optics, 1); Assert.IsTrue(Station.OnMap);
            Station.ToggleNavigatorView(); Assert.IsTrue(Station.OnMap); CollectionAssert.AreEqual(new[] { "Optika je vyřazená, použít jde jen mapu", "Optika je vyřazená, použít jde jen mapu" }, said);
            parts.RepairToDamaged(VehiclePart.Optics); Station.ToggleNavigatorView(); Assert.IsTrue(Station.OnPeriscope);
        }

        [UnityTest] public IEnumerator Own_tank_knows_how_visible_it_is()
        {
            Ground(); yield return Player(CrewRole.Driver); var signature = Station.GetComponent<VehicleSignature>(); var v = signature.Current; Assert.IsTrue(v.EngineOn); Assert.IsFalse(v.InFoliage); Assert.Less(Mathf.Abs(v.SpeedKmh), 1); Assert.Greater(v.SecondsSinceShot, 100);
            Track(new GameObject("Bush")).AddComponent<Foliage>().transform.localScale = new Vector3(10, 4, 10); Assert.IsTrue(signature.Current.InFoliage);
            Turret.Input = default; Station.SwitchTo(CrewRole.Gunner); Station.GetComponent<VehicleHealth>().Build.Camouflage = true; yield return Hold(Mouse.leftButton); yield return Seconds(.2f);
            Assert.Less(signature.Current.SecondsSinceShot, 5); Assert.IsTrue(signature.Current.Camouflage);
        }

        [UnityTest] public IEnumerator Periscope_left_click_marks_target_under_crosshair()
        {
            Ground(); yield return Player(CrewRole.Navigator); Station.ToggleNavigatorView();
            var near = Target(new Vector3(4, 0, 200)); var off = Target(new Vector3(-12, 0, 200)); yield return Seconds(1);
            yield return Tap(Mouse.leftButton);
            Assert.IsTrue(Station.Marks.IsMarked(near.Id)); Assert.IsFalse(Station.Marks.IsMarked(off.Id));
        }

        [UnityTest] public IEnumerator Periscope_measures_distance()
        {
            Ground(); yield return Player(CrewRole.Navigator); Station.ToggleNavigatorView(); Box("Wall", new Vector3(0, 5, 250.5f), new Vector3(20, 10, 1));
            yield return Seconds(1); yield return Frame(); var eye = Station.GetComponent<TankSockets>().Periscope.position.z;
            Assert.AreEqual(250 - eye, Station.GetComponent<CameraRig>().MeasuredDistance.Value, 1);
        }
    }
}
