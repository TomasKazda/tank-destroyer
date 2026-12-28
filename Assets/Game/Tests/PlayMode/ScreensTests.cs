using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TankDestroyer.Tests
{
    /// <summary>The whole loop with a simulated mouse.</summary>
    public class ScreensTests : InputTest
    {
        static BaseScreens Screens => Object.FindAnyObjectByType<BaseScreens>();
        static string Shown => string.Join("\n", Object.FindObjectsByType<TMP_Text>().Select(t => t.text));

        IEnumerator Open()
        { GameSession.Reset(); Time.timeScale = 1; UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Base.unity", new LoadSceneParameters(LoadSceneMode.Single)); yield return Ready(); }

        [TearDown] public override void TearDown()
        {
            GameSession.Reset(); base.TearDown(); var last = SceneManager.GetActiveScene(); if (!last.path.StartsWith("Assets/Game/Scenes")) return; SceneManager.CreateScene("Empty" + Time.frameCount); SceneManager.UnloadSceneAsync(last);
        }

        static IEnumerator Ready() { for (var until = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < until;) yield return null; }
        static Button Find(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name == name);

        IEnumerator Click(string name, int times = 1)
        {
            var button = Find(name); Assert.IsNotNull(button, $"{name} is not among {string.Join(", ", Object.FindObjectsByType<Button>().Select(b => b.name))}"); Devices.Set(Mouse.position, (Vector2)((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center)); yield return null; yield return null;
            for (var i = 0; i < times; i++) { Devices.Press(Mouse.leftButton); yield return null; Devices.Release(Mouse.leftButton); yield return null; }
            yield return Ready();
        }

        IEnumerator InMission() { for (var i = 0; i < 600 && !(Object.FindAnyObjectByType<MissionDirector>() is { Mission: not null }); i++) yield return null; Director = Object.FindAnyObjectByType<MissionDirector>(); Assert.IsNotNull(Director, "mission did not start"); Time.timeScale = 20; yield return Seconds(1); }
        MissionDirector Director;
        IEnumerator BackAtBase() { for (var i = 0; i < 3000 && !Screens; i++) yield return null; Assert.IsNotNull(Screens, "base did not open"); yield return Ready(); }

        IEnumerator StartMission(string card) { yield return Click(card); yield return Click("Go"); Assert.AreEqual(BaseScreens.Page.Briefing, Screens.Current); yield return Click("Start"); yield return InMission(); }

        [UnityTest] public IEnumerator Loop_with_a_failure_an_emergency_repair_and_another_try()
        {
            yield return Open(); Assert.AreEqual(BaseScreens.Page.Menu, Screens.Current); Assert.IsFalse(Find("Continue").interactable); yield return Click("NewGame"); Assert.AreEqual(BaseScreens.Page.Base, Screens.Current); StringAssert.Contains("Peníze 0", Shown); yield return StartMission("Card_FindAndDestroy");
            var health = Director.Player; health.Kits = 0; health.Parts.Damage(VehiclePart.Engine, 2); health.Parts.Damage(VehiclePart.Optics, 1); yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Debriefing, Screens.Current); var text = Shown;
            foreach (var part in new[] { "Mise se nepodařila", "Motor je vyřazený a opravná sada chybí", "Příště:", "Motor vyřazen", "Optika poškozena", "Dílna opraví tank za to, co ti zbývá" }) StringAssert.Contains(part, text);
            yield return Click("Retry"); yield return InMission(); Assert.AreEqual("FindAndDestroy", Director.Mission.name); Assert.IsTrue(Director.Player.Parts.Works(VehiclePart.Engine)); Assert.AreEqual(PartStatus.Ok, Director.Player.Parts[VehiclePart.Optics]); Assert.AreEqual(0, GameSession.Campaign.Money); Assert.AreEqual(2, Director.Player.Kits);
        }

        [UnityTest] public IEnumerator Loop_with_a_success_a_repair_and_a_refill()
        {
            yield return Open(); yield return Click("NewGame"); yield return StartMission("Card_FindAndDestroy"); var player = Director.Player; player.Parts.Damage(VehiclePart.LeftTrack, 1); player.GetComponent<TankTurret>().Ammo.TryUse(AmmoType.Heat);
            for (var i = 0; i < 2; i++) Director.Site.Health.OnHit(new HitInfo { Shot = new Shot { Ammo = AmmoType.HighExplosive } }); yield return BackAtBase(); StringAssert.Contains("Mise splněna", Shown); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.IsNull(Find("Retry"));
            yield return Click("ToBase", 2); Assert.AreEqual(BaseScreens.Page.Base, Screens.Current); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.IsFalse(Find("Go").interactable); StringAssert.Contains("Tank je poškozený, nejdřív ho oprav", Shown); Assert.IsFalse(Find("Refill").interactable);
            yield return Click("Repair", 2); Assert.AreEqual(1000 - 140, GameSession.Campaign.Money); Assert.IsTrue(Find("Go").interactable); yield return Click("Refill", 2); Assert.AreEqual(1000 - 160, GameSession.Campaign.Money); StringAssert.Contains("Splněno", Shown); StringAssert.Contains("Odměna 500", Shown);
        }

        [UnityTest] public IEnumerator New_game_asks_before_it_throws_progress_away()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToMenu"); Assert.IsTrue(Find("Continue").interactable); var campaign = GameSession.Campaign; yield return Click("NewGame"); Assert.AreSame(campaign, GameSession.Campaign); yield return Click("No"); Assert.AreSame(campaign, GameSession.Campaign); yield return Click("Continue"); Assert.AreEqual(BaseScreens.Page.Base, Screens.Current); Assert.AreSame(campaign, GameSession.Campaign);
            yield return Click("ToMenu"); yield return Click("NewGame"); yield return Click("Yes"); Assert.AreNotSame(campaign, GameSession.Campaign);
        }

        static string Folder(string name) { var folder = "Temp/SaveTests/" + name; if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true); return SaveFile.Folder = folder; }

        [UnityTest] public IEnumerator Quitting_asks_only_when_the_progress_could_not_be_saved()
        {
            System.IO.Directory.CreateDirectory("Temp/SaveTests"); System.IO.File.WriteAllText("Temp/SaveTests/wall.txt", ""); SaveFile.Folder = "Temp/SaveTests/wall.txt/inside"; yield return Open(); yield return Click("NewGame"); yield return Click("ToMenu"); StringAssert.Contains("Postup se nedaří uložit", Shown); yield return Click("Quit"); Assert.AreEqual(BaseScreens.Page.QuitQuestion, Screens.Current); yield return Click("No"); Assert.IsNotNull(GameSession.Campaign);
        }

        [UnityTest] public IEnumerator Progress_is_there_again_after_the_game_was_closed()
        {
            Folder("again"); yield return Open(); Assert.IsFalse(Find("Continue").interactable); yield return Click("NewGame"); yield return StartMission("Card_FindAndDestroy"); for (var i = 0; i < 2; i++) Director.Site.Health.OnHit(new HitInfo { Shot = new Shot { Ammo = AmmoType.HighExplosive } }); yield return BackAtBase(); Assert.AreEqual(1000, GameSession.Campaign.Money);
            yield return Open(); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.AreEqual(BaseScreens.Page.Menu, Screens.Current); Assert.IsTrue(GameSession.Saved); yield return Click("Continue"); StringAssert.Contains("Peníze 1000", Shown); StringAssert.Contains("Splněno", Shown); yield return StartMission("Card_HoldTheBridge");
            yield return Open(); Assert.AreEqual(MissionEnd.Withdrawn, GameSession.Campaign.LastResult.End, "closed in the middle of a mission"); Assert.AreEqual(1000, GameSession.Campaign.Money); yield return Open(); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.IsTrue(GameSession.Campaign.CanStart); yield return Click("NewGame"); Assert.AreEqual(BaseScreens.Page.NewGameQuestion, Screens.Current); yield return Click("No");
        }

        [UnityTest] public IEnumerator Unreadable_save_is_explained_and_kept()
        { var folder = Folder("bad"); System.IO.Directory.CreateDirectory(folder); System.IO.File.WriteAllText(folder + "/postup.json", "{ \"Version\": 1, \"Mon"); yield return Open(); StringAssert.Contains("Uložený postup nejde přečíst", Shown); Assert.IsFalse(Find("Continue").interactable); yield return Click("NewGame"); Assert.AreEqual(1, System.IO.Directory.GetFiles(folder, "postup.odlozeny-*").Length); yield return Click("ToMenu"); StringAssert.DoesNotContain("nejde přečíst", Shown); }

        [UnityTest] public IEnumerator Combat_range_opens_from_the_menu_and_leads_back()
        {
            yield return Open(); yield return Click("Range"); for (var i = 0; i < 600 && !Object.FindAnyObjectByType<BattleSetup>(); i++) yield return null; Assert.IsNotNull(Object.FindAnyObjectByType<BattleSetup>()); yield return Ready();
            yield return Tap(Keys.escapeKey); yield return Frame(); StringAssert.Contains("Pancíř pro novou bitvu", Object.FindAnyObjectByType<Hud>().Pause.Text); yield return Tap(Keys.uKey); yield return Tap(Keys.uKey); yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Menu, Screens.Current); Assert.AreEqual(1, Time.timeScale); Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        }

        [UnityTest] public IEnumerator Pause_works_with_the_mouse_alone()
        {
            yield return Open(); yield return Click("Range"); for (var i = 0; i < 600 && !Object.FindAnyObjectByType<BattleSetup>(); i++) yield return null; BattleSetup.Selected = 0; yield return Ready(); var pause = Object.FindAnyObjectByType<PauseController>();
            yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Build_3"); Assert.AreEqual(3, BattleSetup.Selected); Canvas.ForceUpdateCanvases(); foreach (var text in Object.FindObjectsByType<TMP_Text>()) if (text.GetComponentInParent<Button>()) { text.ForceMeshUpdate(); Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width, text.text); }
            yield return Click("NewBattle"); for (var i = 0; i < 600 && (!Object.FindAnyObjectByType<PauseController>() || Object.FindAnyObjectByType<PauseController>() == pause); i++) yield return null; yield return Ready(); pause = Object.FindAnyObjectByType<PauseController>(); Assert.IsFalse(pause.IsPaused); Assert.AreEqual(ArmorMaterial.Composite, pause.GetComponent<VehicleHealth>().Build.Material);
            yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Resume"); Assert.IsFalse(pause.IsPaused); yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Leave"); yield return Click("LeaveNo"); Assert.IsTrue(pause.IsPaused); yield return Click("Leave"); yield return Click("LeaveYes"); yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Menu, Screens.Current); BattleSetup.Selected = 0;
        }

        [UnityTest] public IEnumerator Everything_fits_the_screen_and_has_a_text()
        {
            yield return Open(); yield return Click("NewGame"); var mission = Screens.Missions[0].Mission; var tank = VehicleCondition.Fresh(new[] { 30, 8, 8, 1500, 0 }); for (var i = 0; i < tank.Parts.Length; i++) tank.Parts[i] = PartStatus.Disabled; for (var i = 0; i < tank.Zones.Length; i++) tank.Zones[i] = .5f; tank.Ammo[1] = 0;
            GameSession.Campaign.Begin(mission); GameSession.Campaign.Finish(new MissionResult { End = MissionEnd.BridgeCrossed, Enemies = 4, Shots = 14, Hits = 9, Seconds = 522 }, tank);
            foreach (BaseScreens.Page page in System.Enum.GetValues(typeof(BaseScreens.Page)))
            {
                Screens.Show(page); yield return null; yield return null; Canvas.ForceUpdateCanvases(); StringAssert.DoesNotContain("#", Shown.Replace("<color=#", ""), page.ToString());
                foreach (var text in Object.FindObjectsByType<TMP_Text>()) { text.ForceMeshUpdate(); Assert.IsFalse(text.isTextOverflowing, $"{page}: {text.text}"); Assert.LessOrEqual(text.enableAutoSizing ? text.GetRenderedValues().y : text.preferredHeight, text.rectTransform.rect.height + 2, $"{page}: {text.text}"); }
                foreach (var rect in Object.FindObjectsByType<Image>().Where(i => i.name != "Cover").Select(i => i.rectTransform)) { var corners = new Vector3[4]; rect.GetLocalCorners(corners); foreach (var c in corners) { var p = Screens.Area.InverseTransformPoint(rect.TransformPoint(c)); Assert.That(p.x, Is.InRange(-961f, 961f), $"{page} {rect.name}"); Assert.That(p.y, Is.InRange(-541f, 541f), $"{page} {rect.name}"); } }
            }
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, Object.FindAnyObjectByType<CanvasScaler>().screenMatchMode, "the drawing area of 1920 x 1080 fits any screen shape");
        }
    }
}
