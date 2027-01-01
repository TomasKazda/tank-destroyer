using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TankDestroyer.Tests
{
    public class SettingsTests : ScreenTest
    {
        [SetUp] public override void SetUp() { base.SetUp(); Folder("settings"); Again(); }
        [TearDown] public override void TearDown() { base.TearDown(); SaveFile.Folder = null; Again(); }
        static void Again() { SettingsFile.Forget(); Controls.Forget(); }
        static SettingsScreen Page => SettingsScreen.Shown;
        static string KeyOn(string id) => Find("Key_" + id).GetComponentsInChildren<TMP_Text>().Last().text;

        [UnityTest] public IEnumerator New_key_works_at_once_and_after_a_restart()
        {
            yield return Open(); yield return Click("Settings"); Assert.IsNotNull(Page); yield return Click("Key_Common/Engine"); Assert.IsTrue(Page.Listens); yield return Tap(Keys.vKey); yield return Ready(); Assert.IsFalse(Page.Listens); StringAssert.Contains("V", KeyOn("Common/Engine")); StringAssert.Contains("Motor: nová klávesa V", Shown); yield return Click("Key_Common/Hold"); yield return Tap(Keys.vKey); yield return Ready(); StringAssert.Contains("Původní klávesu H teď má: Motor", Shown); yield return Click("Back"); Assert.AreEqual(BaseScreens.Page.Menu, Screens.Current); Assert.IsNull(Page);
            Again(); yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var tank = Director.Player.GetComponent<TankChassis>(); yield return Tap(Keys.xKey); Assert.IsFalse(tank.Engine.IsOn); yield return Tap(Keys.hKey); Assert.IsTrue(tank.Engine.IsOn); yield return Tap(Keys.vKey); Assert.IsTrue(tank.GetComponent<CrewStation>().Orders.HoldPosition);
        }

        [UnityTest] public IEnumerator Closing_the_game_from_the_settings_keeps_the_changes()
        { yield return Open(); yield return Click("Settings"); yield return Click("Tab_Hints"); SettingsFile.Current.Tips = false; Page.SendMessage("OnApplicationQuit", SendMessageOptions.DontRequireReceiver); SettingsFile.Forget(); Assert.IsFalse(SettingsFile.Current.Tips); }

        [UnityTest] public IEnumerator Settings_from_the_pause_return_to_the_pause()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var pause = Director.Player.GetComponent<PauseController>(); var hud = pause.GetComponent<Hud>(); yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Settings"); Assert.IsNotNull(Page); yield return Click("Key_Common/Engine"); yield return Tap(Keys.uKey); yield return Ready(); Assert.IsTrue(pause.IsPaused); Assert.IsFalse(pause.AsksToLeave, "U was a key to choose, not the withdrawal"); StringAssert.Contains("U", KeyOn("Common/Engine"));
            yield return Click("Key_Common/Engine"); yield return Tap(Keys.escapeKey); yield return Ready(); Assert.IsNotNull(Page, "Esc only stops the choice"); Assert.IsFalse(Page.Listens); yield return Tap(Keys.escapeKey); yield return Ready(); Assert.IsNull(Page); Assert.IsTrue(pause.IsPaused); Assert.IsNotNull(Find("Resume")); yield return Tap(Keys.escapeKey); Assert.IsFalse(pause.IsPaused); yield return Frame(); StringAssert.Contains("U ho nastartuje", hud.DriverText);
        }

        [UnityTest] public IEnumerator Mouse_speed_and_direction_change_the_view()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var station = Director.Player.GetComponent<CrewStation>(); var rig = station.GetComponent<CameraRig>(); station.SwitchTo(CrewRole.Gunner); yield return Frame();
            IEnumerator Move(Vector2 by) { rig.LookAt(rig.SightOrigin + Director.Player.transform.forward * 100); Devices.Move(Mouse.position, new Vector2(400, 300) + by, by, queueEventOnly: true); yield return null; yield return null; _turned = new Vector2(Vector3.SignedAngle(Vector3.ProjectOnPlane(Director.Player.transform.forward, Vector3.up), Vector3.ProjectOnPlane(rig.SightDirection, Vector3.up), Vector3.up), rig.SightDirection.y); }
            yield return Move(new Vector2(100, 40)); var plain = _turned; Assert.Greater(plain.x, 1); SettingsFile.Current.AimSpeed = .5f; yield return Move(new Vector2(100, 40)); Assert.AreEqual(plain.x / 2, _turned.x, .1f); SettingsFile.Current.InvertY = true; yield return Move(new Vector2(100, 40)); Assert.Less(_turned.y, 0);
        }
        Vector2 _turned;

        [UnityTest] public IEnumerator Picture_goes_back_by_itself_unless_it_is_kept()
        {
            yield return Open(); yield return Click("Settings"); yield return Click("Tab_Screen"); Assert.IsFalse(Find("Apply").interactable); yield return Click("Mode"); yield return Click("Apply"); Assert.IsTrue(Page.AsksToKeep); Assert.IsFalse(SettingsFile.Current.FullScreen); StringAssert.Contains("se vrátí původní", Shown); for (var until = Time.realtimeSinceStartup + 11; Time.realtimeSinceStartup < until && Page.AsksToKeep;) yield return null; Assert.IsFalse(Page.AsksToKeep); Assert.IsTrue(SettingsFile.Current.FullScreen);
            yield return Ready(); yield return Click("Mode"); yield return Click("Apply"); yield return Click("KeepYes"); Assert.IsFalse(SettingsFile.Current.FullScreen); SettingsFile.Forget(); Assert.IsFalse(SettingsFile.Current.FullScreen, "on the disk");
        }

        [UnityTest] public IEnumerator Panels_do_not_shine_through_the_settings()
        { yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var hud = Director.Player.GetComponent<Hud>(); hud.GetComponent<CrewStation>().SwitchTo(CrewRole.Gunner); yield return Frame(); Assert.AreEqual(1, hud.PanelsAlpha); Assert.AreEqual(1, hud.PictureAlpha); yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Settings"); Assert.AreEqual(0, hud.PanelsAlpha); Assert.AreEqual(0, hud.PictureAlpha, "the cross and the line under it"); yield return Click("Back"); yield return Ready(); Assert.AreEqual(1, hud.PanelsAlpha); }

        [UnityTest] public IEnumerator Seats_on_the_screen_carry_the_player_s_keys()
        { yield return Open(); yield return Click("Settings"); yield return Click("Key_Common/Role2"); yield return Tap(Keys.vKey); yield return Ready(); yield return Click("Key_Driver/Drive:up"); yield return Tap(Keys.upArrowKey); yield return Ready(); StringAssert.Contains("vyměnit ji nejde", Shown); StringAssert.Contains("ovládání panelů", Shown); yield return Click("Back"); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); yield return Frame(); StringAssert.Contains("V|<b>Střelec", string.Join("|", GameObject.Find("Crew").GetComponentsInChildren<TMP_Text>().Select(t => t.text))); }

        [Test] public void Window_is_always_smaller_than_the_desktop()
        { var sizes = new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(2560, 1080) }; var desktop = new Vector2Int(2560, 1440); CollectionAssert.AreEqual(new[] { new Vector2Int(1280, 720), new Vector2Int(1920, 1080) }, SettingsScreen.Fitting(sizes, false, desktop)); CollectionAssert.AreEqual(sizes, SettingsScreen.Fitting(sizes, true, desktop)); }

        [UnityTest] public IEnumerator Every_tab_fits_and_the_slider_moves([Values(Language.Czech, Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            SettingsFile.Current.Language = language; Languages.Apply();
            yield return Open(); yield return Click("Settings");
            foreach (var tab in new[] { "Controls", "Screen", "Sound", "Hints" })
            {
                yield return Click("Tab_" + tab); Canvas.ForceUpdateCanvases(); StringAssert.DoesNotContain("#", Shown.Replace("<color=#", "")); foreach (var text in Page.GetComponentsInChildren<TMP_Text>()) { text.ForceMeshUpdate(); Assert.IsFalse(text.isTextOverflowing, text.text); Assert.LessOrEqual(text.preferredHeight, text.rectTransform.rect.height + 2, text.text); }
                foreach (var rect in Page.GetComponentsInChildren<Image>().Select(i => i.rectTransform)) { var c = new Vector3[4]; rect.GetWorldCorners(c); foreach (var p in c.Select(Screens.Area.InverseTransformPoint)) { Assert.That(p.x, Is.InRange(-961f, 961f), rect.name); Assert.That(p.y, Is.InRange(-541f, 541f), rect.name); } }
            }
            yield return Click("Tab_Screen"); Assert.IsFalse(Find("Simpler").interactable); yield return Click("Richer"); Assert.AreEqual(Quality.Saving, SettingsFile.Current.Quality); Assert.AreEqual(Quality.Saving, PictureQuality.Used); yield return Click("Simpler"); Assert.AreEqual(Quality.Auto, SettingsFile.Current.Quality); yield return Click("Tab_Hints");
            yield return Click("Switch_tips"); Assert.IsFalse(SettingsFile.Current.Tips); yield return Click("Tab_Controls"); var bar = (RectTransform)GameObject.Find("Slider_aim").transform; Devices.Set(Mouse.position, (Vector2)bar.TransformPoint(new Vector3(bar.rect.xMin + bar.rect.width * .6f, bar.rect.center.y))); yield return Frame(); yield return Hold(Mouse.leftButton); yield return LetGo(Mouse.leftButton); Assert.That(SettingsFile.Current.AimSpeed, Is.InRange(1.8f, 2f)); yield return Click("Defaults"); Assert.AreEqual(1, SettingsFile.Current.AimSpeed);
        }
    }
}
