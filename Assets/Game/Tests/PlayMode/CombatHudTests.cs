using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class CombatHudTests : EnemyTest
    {
        Hud _hud; readonly List<string> _said = new();

        IEnumerator Screen(CrewRole role = CrewRole.Driver) { Ground(); yield return PlayerOnly(role); _hud = Station.GetComponent<Hud>(); _said.Clear(); Station.Announced += _said.Add; yield return Frame(); /* the first picture after a compilation is longer than a message lasts */ }

        HitInfo Hit(Vector3 place, Vector3 normal, float mm, float angle = 0, int shooter = 5) => new()
        {
            Point = Tank.transform.TransformPoint(place), Normal = Tank.transform.TransformDirection(normal), ShooterId = shooter, Part = Tank.transform,
            Direction = Quaternion.AngleAxis(angle, Vector3.up) * -Tank.transform.TransformDirection(normal), Shot = new Shot { PenetrationMm = mm }
        };

        [UnityTest] public IEnumerator Every_hit_is_explained()
        {
            yield return Screen();
            Health.OnHit(Hit(new Vector3(0, 1.3f, 3.5f), Vector3.forward, 200, 75)); yield return Frame(); Assert.AreEqual("Odraz, čelo", _hud.HitText);
            Health.OnHit(Hit(new Vector3(-1.8f, 1.3f, 0), Vector3.left, 10)); yield return Frame(); Assert.AreEqual("Bez průrazu, levý bok", _hud.HitText);
            Health.OnHit(Hit(new Vector3(1.8f, 1.3f, -2.3f), Vector3.right, 45)); yield return Frame(); Assert.AreEqual("Průraz, pravý bok, motor poškozen", _hud.HitText);
            yield return Seconds(10); yield return Frame(); Assert.AreEqual("", _hud.HitText);
        }

        [UnityTest] public IEnumerator Grain_of_damaged_optics_does_not_touch_the_random_numbers_of_the_rules()
        {
            yield return Screen(CrewRole.Gunner); Health.Parts.Damage(VehiclePart.Optics, 1); yield return Tap(Mouse.rightButton); yield return Frame(); Assert.IsTrue(_hud.NoiseVisible);
            Random.InitState(5); var expected = Random.value; Random.InitState(5); yield return Frame(); Assert.AreEqual(expected, Random.value);
        }

        [UnityTest] public IEnumerator Hits_on_the_enemy_are_reported_too()
        {
            yield return Screen(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 900)); yield return Frame(); yield return Seconds(1); // the screen has to see it alive, one slow picture is longer than the whole fight
            ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3), mm: 10); yield return Seconds(.3f); Assert.AreEqual("Zásah: bez průrazu", _hud.HitText); // no waiting for a frame, the first one after a compilation is longer than the message lasts
            ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return Seconds(.3f); Assert.AreEqual("Zásah: průraz, cíl už má poškození", _hud.HitText);
            for (var i = 0; i < 3; i++) { ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return Seconds(.3f); if (i == 1) Assert.AreEqual("Zásah: průraz, cíl těsně před vyřazením", _hud.HitText); }
            Assert.AreEqual("Cíl vyřazen", _hud.HitText); yield return Frame(); StringAssert.Contains("Bojiště vyčištěno", _hud.EndText); StringAssert.Contains("Esc, potom N: nová bitva", _hud.EndText);
        }

        [UnityTest] public IEnumerator Every_announcement_fits_its_banner()
        {
            yield return Screen(); Station.Announce("route.offer"); yield return Frame(); var label = GameObject.Find("Message").GetComponentInChildren<TMPro.TMP_Text>();
            foreach (var file in System.IO.Directory.GetFiles("Assets/Game/Runtime", "*.cs", System.IO.SearchOption.AllDirectories)) foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(System.IO.File.ReadAllText(file), "Announce\\(\"([a-z0-9_.]+)\""))
                Assert.LessOrEqual(label.GetPreferredValues(Station.Texts.Get(m.Groups[1].Value)).x, label.rectTransform.rect.width, m.Groups[1].Value);
        }

        [UnityTest] public IEnumerator Silhouette_shows_zones_and_parts()
        {
            yield return Screen(); var panel = _hud.Damage; Assert.AreEqual(DamagePanel.Good, panel.ColorOf(ArmorZone.HullLeft)); Assert.AreEqual(DamagePanel.Good, panel.ColorOf(VehiclePart.Engine));
            for (var i = 0; i < 5; i++) Health.OnHit(Hit(new Vector3(-1.8f, 1.3f, 0), Vector3.left, 10)); yield return Frame(); Assert.AreEqual(DamagePanel.Worse, panel.ColorOf(ArmorZone.HullLeft)); // 75 %
            for (var i = 0; i < 5; i++) Health.OnHit(Hit(new Vector3(-1.8f, 1.3f, 0), Vector3.left, 10)); yield return Frame(); Assert.AreEqual(DamagePanel.Bad, panel.ColorOf(ArmorZone.HullLeft));
            Health.Parts.Damage(VehiclePart.Engine, 1); Health.Parts.Damage(VehiclePart.Optics, 2); yield return Frame(); Assert.AreEqual(DamagePanel.Worse, panel.ColorOf(VehiclePart.Engine)); Assert.AreEqual(DamagePanel.Bad, panel.ColorOf(VehiclePart.Optics));
            StringAssert.Contains("Motor poškozen", panel.Text); StringAssert.Contains("Optika vyřazena", panel.Text); StringAssert.Contains("Sady 2", panel.Text);
        }

        [UnityTest] public IEnumerator Every_seat_says_what_it_does()
        {
            yield return Screen(); yield return Frame(); StringAssert.Contains("Řidič – ty", _hud.Seats.Text); StringAssert.DoesNotContain("Střelec – ty", _hud.Seats.Text); Assert.AreEqual("Hlídá okolí", _hud.Seats.LineOf(CrewRole.Navigator)); Assert.AreEqual(_hud.DriverText, _hud.Seats.LineOf(CrewRole.Driver));
            Enemy("EnemyTank", new Vector3(0, 0, 200)).Passive = true; Enemy("EnemyTank", new Vector3(20, 0, 200)).Passive = true; yield return Seconds(1); yield return Frame(); Assert.AreEqual("Hlásí nepřátele: 2", _hud.Seats.LineOf(CrewRole.Navigator)); yield return Tap(Keys.digit2Key); yield return Frame(); StringAssert.Contains("Střelec – ty", _hud.Seats.Text);
        }

        [UnityTest] public IEnumerator Speed_bar_follows_the_mode_and_the_damage()
        {
            yield return Screen(CrewRole.Gunner); yield return Frame(); var bar = _hud.Damage.Speed; Assert.AreEqual(.75f * .65f * 55 / 60, bar.Reach, .01f); Assert.AreEqual(0, bar.Lost); Assert.AreEqual(0, bar.Filled, .02f);
            Health.Parts.Damage(VehiclePart.LeftTrack, 1); yield return Frame(); Assert.AreEqual(.75f * .65f * 55 / 60 / 2, bar.Reach, .01f); Assert.AreEqual(.75f * 55 / 60 / 2, bar.Lost, .01f); Health.Parts.Damage(VehiclePart.LeftTrack, 1); yield return Frame(); Assert.AreEqual(0, bar.Reach); Assert.AreEqual(.75f * 55 / 60, bar.Lost, .01f);
        }

        [UnityTest] public IEnumerator Player_at_the_wheel_is_not_held_back_by_training() { yield return Screen(); Assert.AreEqual(41.25f, _hud.Speed.Reach, .1f); yield return Tap(Keys.digit3Key); yield return Frame(); Assert.Less(_hud.Speed.Reach, 41); }

        [UnityTest] public IEnumerator Dial_points_at_the_speed()
        {
            yield return Screen(); var dial = _hud.Gauges.Dial; yield return Frame(); Assert.AreEqual(-125, dial.NeedleDeg, 1); dial.Show(_hud.Speed, DriveMode.Normal, 30); Assert.AreEqual(0, dial.NeedleDeg, .1f); dial.Show(_hud.Speed, DriveMode.Normal, -30); Assert.AreEqual(0, dial.NeedleDeg, .1f); dial.Show(_hud.Speed, DriveMode.Normal, 99); Assert.AreEqual(125, dial.NeedleDeg, .1f);
            StringAssert.Contains("99", dial.Text);
        }

        [UnityTest] public IEnumerator Dial_keeps_its_scale_when_the_mode_changes()
        { yield return Screen(); yield return Frame(); var dial = _hud.Gauges.Dial; var numbers = dial.Numbers; CollectionAssert.AreEqual(new[] { "0", "10", "20", "30", "40", "50", "60" }, numbers); Assert.AreEqual("N", dial.Chosen); yield return Tap(Keys.eKey); yield return Frame(); CollectionAssert.AreEqual(numbers, dial.Numbers); Assert.AreEqual("V", dial.Chosen); Assert.AreEqual("Výkon", _hud.Gauges.ModeText); }

        [UnityTest] public IEnumerator Dial_of_a_lighter_tank_ends_elsewhere()
        { Ground(); var light = new VehicleBuild { Material = ArmorMaterial.Alloy }; yield return PlayerOnly(CrewRole.Driver, light); _hud = Station.GetComponent<Hud>(); yield return Frame(); Assert.Greater(_hud.Speed.Power, 56); Assert.AreEqual("70", _hud.Gauges.Dial.Numbers[^1]); }

        [UnityTest] public IEnumerator Engine_off_and_overheated_replace_the_mode()
        { yield return Screen(); yield return Frame(); Assert.AreEqual("Normální", _hud.Gauges.ModeText); Tank.Engine.Toggle(); yield return Frame(); Assert.AreEqual("Motor vypnutý", _hud.Gauges.ModeText); Tank.Engine.Toggle(); Tank.Engine.ShiftMode(1); Tank.Engine.Tick(30, 1); yield return Frame(); Assert.AreEqual("Motor přehřátý", _hud.Gauges.ModeText); CollectionAssert.Contains(_hud.Damage.Faults, "Motor přehřátý"); }

        [UnityTest] public IEnumerator Only_the_driver_has_dials_and_only_the_others_the_bar()
        { yield return Screen(); foreach (var role in new[] { CrewRole.Driver, CrewRole.Gunner, CrewRole.Navigator }) { Station.SwitchTo(role); yield return Frame(); Assert.AreEqual(role == CrewRole.Driver, _hud.Gauges.Panel.gameObject.activeInHierarchy); Assert.AreEqual(role != CrewRole.Driver, _hud.Damage.Speed.gameObject.activeInHierarchy); Assert.AreEqual(role == CrewRole.Gunner, _hud.Ammo.Panel.gameObject.activeInHierarchy); } }

        [UnityTest] public IEnumerator Thin_lines_do_not_vanish_on_a_small_screen()
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1280, 720, "hud"); yield return Screen(CrewRole.Gunner); yield return Frame(); Assert.AreEqual(720, UnityEngine.Screen.height); var lines = _hud.Seats.Panel.GetComponentsInChildren<UnityEngine.UI.Image>().Concat(_hud.Ammo.Panel.GetComponentsInChildren<UnityEngine.UI.Image>()).Concat(_hud.Sight.ReadoutPanel.GetComponentsInChildren<UnityEngine.UI.Image>()).Where(l => Mathf.Min(l.rectTransform.rect.width, l.rectTransform.rect.height) < 4).ToArray(); Assert.AreEqual(3, lines.Count(l => l.transform.parent == _hud.Sight.ReadoutPanel && l.rectTransform.anchorMin == l.rectTransform.anchorMax), "dividers of the readout"); Assert.Greater(lines.Length, 20);
            foreach (var line in lines) { var box = Of(line.rectTransform); Assert.GreaterOrEqual(Mathf.Min(box.width, box.height), .99f, line.transform.parent.name); } UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "hud"); yield return Frame(); yield return Frame(); foreach (var line in lines) { var box = Of(line.rectTransform); Assert.AreEqual(line.transform.parent.name == "Sign" ? 2 : 1, Mathf.Min(box.width, box.height), .05f, "back to the original width"); }
        }

        [UnityTest] public IEnumerator Shapes_are_drawn_again_for_another_size_of_a_pixel()
        {
            yield return Screen(); yield return Frame(); var shapes = _hud.Damage.Panel.GetComponentsInChildren<ShapeGraphic>(); var drawn = new HashSet<ShapeGraphic>(); foreach (var shape in shapes) shape.RegisterDirtyVerticesCallback(() => drawn.Add(shape)); yield return Frame(); Assert.Less(drawn.Count, shapes.Length / 2, "not without a reason");
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1280, 720, "hud"); yield return Frame(); yield return Frame(); Assert.AreEqual(shapes.Length, drawn.Count, "the soft edge is one pixel wide"); UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "hud"); yield return Frame();
        }

        [UnityTest] public IEnumerator Gunner_has_a_thin_frame_and_a_full_view()
        {
            yield return Screen(CrewRole.Gunner); Assert.IsTrue(_hud.Sight.FrameShown); Assert.IsFalse(_hud.Periscope.IsOpen); Assert.LessOrEqual(SightView.Rim, 12);
            Station.SwitchTo(CrewRole.Navigator); yield return Frame(); Assert.IsFalse(_hud.Sight.FrameShown); Station.ToggleNavigatorView(); yield return Frame(); Assert.IsFalse(_hud.Sight.FrameShown); Assert.IsTrue(_hud.Periscope.IsOpen); Station.SwitchTo(CrewRole.Driver); yield return Frame(); Assert.IsFalse(_hud.Sight.FrameShown);
        }

        [UnityTest] public IEnumerator Readout_says_whether_the_gun_can_fire()
        {
            yield return Screen(CrewRole.Gunner); yield return Frame(); Assert.AreEqual(GunSign.Ready, _hud.Sight.Sign); StringAssert.StartsWith("Nabito", _hud.Sight.ReadoutText); Assert.AreEqual(1, _hud.Ammo.Loaded);
            Time.timeScale = 1; Devices.Press(Mouse.leftButton); yield return Until(() => Turret.ReloadRemaining > 0, 1, "a shot"); Devices.Release(Mouse.leftButton); yield return Frame(); Assert.AreEqual(GunSign.Loading, _hud.Sight.Sign); StringAssert.StartsWith("Nabíjení", _hud.Sight.ReadoutText); Assert.Less(_hud.Ammo.Loaded, .5f); Time.timeScale = 100; yield return Seconds(Turret.ReloadRemaining + .5f); yield return Frame(); Assert.AreEqual(GunSign.Ready, _hud.Sight.Sign); Assert.AreEqual(1, _hud.Ammo.Loaded);
            Health.Parts.Damage(VehiclePart.Cannon, 2); yield return Frame(); Assert.AreEqual(GunSign.Out, _hud.Sight.Sign); StringAssert.StartsWith("Kanón vyřazen", _hud.Sight.ReadoutText); Assert.AreEqual(0, _hud.Ammo.Loaded);
        }

        [UnityTest] public IEnumerator Readout_has_distance_shell_and_zoom()
        {
            yield return Screen(CrewRole.Gunner); var rig = Station.GetComponent<CameraRig>(); rig.LookAt(new Vector3(0, 0, 100)); yield return Frame(); StringAssert.IsMatch(@"\d+ m \| Průbojná \| 1×$", _hud.Sight.ReadoutText); yield return Tap(Keys.eKey); yield return Frame(); StringAssert.Contains("| Kumulativní |", _hud.Sight.ReadoutText);
            rig.LookAt(new Vector3(0, 500, 100)); yield return Frame(); StringAssert.Contains("| ---- |", _hud.Sight.ReadoutText);
        }

        [UnityTest] public IEnumerator Faults_are_listed_worst_first()
        {
            yield return Screen(); yield return Frame(); Assert.AreEqual("Bez závad", _hud.Damage.Faults[0]); foreach (var part in new[] { VehiclePart.LeftTrack, VehiclePart.RightTrack, VehiclePart.Engine, VehiclePart.TurretDrive, VehiclePart.MachineGun }) Health.Parts.Damage(part, 1); Health.Parts.Damage(VehiclePart.Optics, 2); yield return Frame();
            CollectionAssert.AreEqual(new[] { "Optika vyřazena", "Levý pás poškozen", "Pravý pás poškozen", "Motor poškozen", "a další 2" }, _hud.Damage.Faults);
        }

        [UnityTest] public IEnumerator Worn_armor_is_named()
        { yield return Screen(); for (var i = 0; i < 5; i++) Health.OnHit(Hit(new Vector3(-1.8f, 1.3f, 0), Vector3.left, 10)); yield return Frame(); CollectionAssert.Contains(_hud.Damage.Faults, "Pancíř zeslaben: levý bok"); for (var i = 0; i < 5; i++) Health.OnHit(Hit(new Vector3(-1.8f, 1.3f, 0), Vector3.left, 10)); yield return Frame(); CollectionAssert.Contains(_hud.Damage.Faults, "Pancíř velmi slabý: levý bok"); }

        static Rect Of(RectTransform r) { var c = new Vector3[4]; r.GetWorldCorners(c); return new Rect(c[0], c[2] - c[0]); }

        [UnityTest] public IEnumerator Picture_and_list_stay_in_place()
        { yield return Screen(); Vector3? place = null; foreach (var role in new[] { CrewRole.Driver, CrewRole.Gunner, CrewRole.Navigator }) { Station.SwitchTo(role); yield return Frame(); place ??= _hud.Damage.PicturePlace; Assert.Less(Vector3.Distance(place.Value, _hud.Damage.PicturePlace), .1f, role.ToString()); } }

        [UnityTest] public IEnumerator Panels_do_not_overlap([Values(1920, 1728, 1440, 2560)] int width)
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)width, 1080, "hud"); yield return Screen();
            foreach (var role in new[] { CrewRole.Driver, CrewRole.Gunner, CrewRole.Navigator }) { Station.SwitchTo(role); yield return Frame(); yield return Frame(); Assert.AreEqual(width, UnityEngine.Screen.width); var panels = _hud.ShownPanels.ToArray(); Assert.GreaterOrEqual(panels.Length, 2); foreach (var a in panels) { var box = Of(a); Assert.GreaterOrEqual(box.xMin, 0); Assert.LessOrEqual(box.xMax, width); foreach (var b in panels) if (a != b) Assert.IsFalse(box.Overlaps(Of(b)), $"{role}: {a.name} {b.name}"); } }
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "hud"); yield return Frame();
        }

        [UnityTest] public IEnumerator Ammunition_row_shows_type_and_count()
        {
            yield return Screen(CrewRole.Gunner); StringAssert.Contains("Průbojná<size=28>\n<b>30", _hud.Ammo.Text); Assert.AreEqual(AmmoType.ArmorPiercing, _hud.Ammo.Highlighted); yield return Tap(Keys.eKey); Assert.AreEqual(AmmoType.Heat, _hud.Ammo.Highlighted);
            Turret.Ammo.TryUse(AmmoType.Heat); yield return Frame(); StringAssert.Contains("Kumulativní<size=28>\n<b>7", _hud.Ammo.Text); StringAssert.Contains("Kulomet<size=28>\n<b>1500", _hud.Ammo.Text);
        }

        [UnityTest] public IEnumerator Every_ammunition_says_what_it_is_for()
        {
            yield return Screen(CrewRole.Gunner); yield return Frame(); foreach (var use in new[] { "tanky a vozidla", "silný pancíř", "stavby, pásy", "lehká vozidla" }) StringAssert.Contains(use, _hud.Ammo.Text);
            yield return Tap(Keys.eKey); Assert.AreEqual("Kumulativní: na silný pancíř, proráží nejvíc, a to na každou vzdálenost", _said[^1]); yield return Tap(Keys.eKey); Assert.AreEqual("Tříštivá: na stavby, pásy a optiku, silný pancíř neprorazí", _said[^1]);
            yield return Tap(Keys.cKey); yield return Frame(); StringAssert.Contains("základní střela na tanky i vozidla, s rostoucí vzdáleností slábne", _hud.Crew.Text); yield return Tap(Keys.downArrowKey); yield return Frame(); StringAssert.Contains("proráží nejvíc, a to na každou vzdálenost", _hud.Crew.Text);
            yield return Tap(Keys.f1Key); yield return Frame(); var help = GameObject.Find("Help").GetComponentInChildren<TMPro.TMP_Text>(); StringAssert.Contains("Tříštivá: na stavby", help.text); help.ForceMeshUpdate(); Assert.LessOrEqual(help.preferredHeight, help.rectTransform.rect.height + 1);
        }

        [UnityTest] public IEnumerator Help_of_every_seat_fits([Values(CrewRole.Driver, CrewRole.Gunner, CrewRole.Navigator)] CrewRole role, [Values(Language.Czech, Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            Speak(language);
            yield return Screen(role); yield return Tap(Keys.f1Key); for (var i = 0; i < 2; i++) { yield return Frame(); var help = GameObject.Find("Help").GetComponentInChildren<TMPro.TMP_Text>(); help.ForceMeshUpdate(); Assert.LessOrEqual(help.preferredHeight, help.rectTransform.rect.height + 1); Assert.LessOrEqual(((RectTransform)help.transform.parent).rect.height, 800); Station.ToggleNavigatorView(); }
        }

        [UnityTest] public IEnumerator Panel_C_changes_what_the_crew_may_use_while_the_game_runs()
        {
            yield return Screen(); yield return Tap(Keys.rightArrowKey); Assert.AreEqual(CrewUse.Yes, Turret.Ammo.Permission(AmmoType.ArmorPiercing), "closed panel ignores arrows");
            yield return Tap(Keys.cKey); Assert.IsTrue(_hud.Crew.IsOpen); Assert.Greater(Time.timeScale, 0); yield return Tap(Keys.rightArrowKey); Assert.AreEqual(CrewUse.MarkedOnly, Turret.Ammo.Permission(AmmoType.ArmorPiercing));
            yield return Tap(Keys.downArrowKey); yield return Tap(Keys.leftArrowKey); Assert.AreEqual(CrewUse.Yes, Turret.Ammo.Permission(AmmoType.Heat)); StringAssert.Contains("Kumulativní", _hud.Crew.Text);
            yield return Tap(Keys.digit3Key); Assert.AreEqual(CrewRole.Navigator, Station.Role); Assert.IsTrue(_hud.Crew.IsOpen); yield return Tap(Keys.cKey); Assert.IsFalse(_hud.Crew.IsOpen);
        }

        IEnumerator HoldR() { Devices.Press(Keys.rKey); for (var until = Time.realtimeSinceStartup + .5f; Time.realtimeSinceStartup < until;) yield return null; }

        [UnityTest] public IEnumerator Holding_R_offers_a_choice_and_release_confirms()
        {
            yield return Screen(); Health.Parts.Damage(VehiclePart.LeftTrack, 2); Health.Parts.Damage(VehiclePart.Optics, 2); yield return HoldR(); Assert.IsTrue(_hud.Repair.IsOpen); Assert.IsFalse(Crew.Repair.Requested);
            StringAssert.Contains("Levý pás", _hud.Repair.Text); yield return Tap(Keys.downArrowKey); Devices.Release(Keys.rKey); yield return Frame(); Assert.IsFalse(_hud.Repair.IsOpen); Assert.AreEqual(VehiclePart.Optics, Crew.TurretRepair.Part); Assert.IsFalse(Crew.Repair.Requested);
        }

        [UnityTest] public IEnumerator Repair_menu_explains_a_missing_kit()
        {
            yield return Screen(); Health.Kits = 0; Health.Parts.Damage(VehiclePart.Optics, 2); yield return HoldR(); Assert.IsTrue(_hud.Repair.Text.Contains("chybí sada")); // StringAssert compares by culture and Czech "ch" is one letter
            Devices.Release(Keys.rKey); yield return Frame();
            Assert.IsFalse(Crew.TurretRepair.Requested); CollectionAssert.Contains(_said, "Chybí opravná sada");
        }

        [UnityTest] public IEnumerator Repair_menu_says_when_the_last_kit_is_taken()
        {
            yield return Screen(); Time.timeScale = 1; Health.Kits = 1; Health.Parts.Damage(VehiclePart.TurretDrive, 2); Crew.StartRepair(); Health.Parts.Damage(VehiclePart.Engine, 2); yield return HoldR(); Assert.IsTrue(_hud.Repair.Text.Contains("chybí sada")); Devices.Release(Keys.rKey); yield return Frame();
            Assert.IsFalse(Crew.Repair.Requested); CollectionAssert.Contains(_said, "Chybí opravná sada");
        }

        [UnityTest] public IEnumerator Pause_during_the_repair_menu_repairs_nothing()
        {
            yield return Screen(); Health.Parts.Damage(VehiclePart.LeftTrack, 2); yield return HoldR(); yield return Tap(Keys.escapeKey); Assert.IsFalse(_hud.Repair.IsOpen); Assert.IsFalse(Crew.Repair.Requested);
            Devices.Release(Keys.rKey); yield return Frame(); yield return Tap(Keys.escapeKey); yield return Frame(); Assert.IsFalse(Crew.Repair.Requested);
        }

        [UnityTest] public IEnumerator Damaged_optics_disturb_the_picture()
        {
            yield return Screen(CrewRole.Navigator); Station.ToggleNavigatorView(); yield return Frame(); Assert.IsFalse(_hud.NoiseVisible); Health.Parts.Damage(VehiclePart.Optics, 1); yield return Frame(); Assert.IsTrue(_hud.NoiseVisible, "the periscope is a device at any magnification"); Assert.AreEqual(1, Station.GetComponent<CameraRig>().Magnification);
            Station.SwitchTo(CrewRole.Driver); yield return Frame(); Assert.IsFalse(_hud.NoiseVisible);
        }

        [UnityTest] public IEnumerator Gunner_sees_the_grain_only_when_magnified()
        {
            yield return Screen(CrewRole.Gunner); Health.Parts.Damage(VehiclePart.Optics, 1); yield return Frame(); Assert.AreEqual(1, Station.GetComponent<CameraRig>().Magnification); Assert.IsFalse(_hud.NoiseVisible, "at 1× the gunner needs no device"); yield return Tap(Mouse.rightButton); yield return Frame(); Assert.AreEqual(2, Station.GetComponent<CameraRig>().Magnification); Assert.IsTrue(_hud.NoiseVisible);
            var damaged = _hud.NoiseStrength; Health.Parts.Damage(VehiclePart.Optics, 1); yield return Frame(); Assert.Greater(_hud.NoiseStrength, damaged); yield return Tap(Mouse.rightButton); yield return Frame(); Assert.IsFalse(_hud.NoiseVisible);
        }

        [UnityTest] public IEnumerator Lost_engine_without_a_kit_offers_a_new_battle()
        {
            yield return Screen(); Enemy("EnemyTank", new Vector3(0, 0, 900)); yield return Frame(); Assert.AreEqual("", _hud.EndText); Health.Parts.Damage(VehiclePart.Engine, 2); yield return Frame(); Assert.AreEqual("", _hud.EndText);
            Health.Kits = 0; yield return Frame(); StringAssert.Contains("Motor je vyřazený a chybí opravná sada", _hud.EndText); StringAssert.Contains("Esc, potom N: nová bitva", _hud.EndText);
        }

        [UnityTest] public IEnumerator Nothing_left_to_shoot_with_offers_a_new_battle()
        {
            yield return Screen(); Enemy("EnemyTank", new Vector3(0, 0, 900)); for (var i = 0; i < 30; i++) Turret.Ammo.TryUse(AmmoType.ArmorPiercing); for (var i = 0; i < 8; i++) { Turret.Ammo.TryUse(AmmoType.Heat); Turret.Ammo.TryUse(AmmoType.HighExplosive); }
            yield return Frame(); StringAssert.Contains("Nepřátele už není čím vyřadit", _hud.EndText);
        }
    }
}
