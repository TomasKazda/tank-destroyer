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
    /// <summary>The whole loop from the menu to the next mission.</summary>
    public class ScreensTests : ScreenTest
    {
        [UnityTest] public IEnumerator Loop_with_a_failure_an_emergency_repair_and_another_try()
        {
            yield return Open(); Assert.AreEqual(BaseScreens.Page.Menu, Screens.Current); Assert.IsFalse(Find("Continue").interactable); yield return Click("NewGame"); Assert.AreEqual(BaseScreens.Page.Lessons, Screens.Current); StringAssert.Contains("Peníze 0", Shown); yield return Click("ToBase"); Assert.AreEqual(BaseScreens.Page.Base, Screens.Current); yield return StartMission("Card_FindAndDestroy");
            var health = Director.Player; health.Kits = 0; health.Parts.Damage(VehiclePart.Engine, 2); health.Parts.Damage(VehiclePart.Optics, 1); yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Debriefing, Screens.Current); var text = Shown;
            foreach (var part in new[] { "Mise se nepodařila", "Motor je vyřazený a chybí opravná sada", "Příště:", "Motor vyřazen", "Optika poškozena", "Dílna opraví tank za to, co ti zbývá" }) StringAssert.Contains(part, text);
            yield return Click("Retry"); yield return InMission(); Assert.AreEqual("FindAndDestroy", Director.Mission.name); Assert.IsTrue(Director.Player.Parts.Works(VehiclePart.Engine)); Assert.AreEqual(PartStatus.Ok, Director.Player.Parts[VehiclePart.Optics]); Assert.AreEqual(0, GameSession.Campaign.Money); Assert.AreEqual(2, Director.Player.Kits);
        }

        [UnityTest] public IEnumerator Loop_with_a_success_a_repair_and_a_refill()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var player = Director.Player; player.Parts.Damage(VehiclePart.LeftTrack, 1); player.GetComponent<TankTurret>().Ammo.TryUse(AmmoType.Heat);
            for (var i = 0; i < 2; i++) Director.Site.Health.OnHit(new HitInfo { Shot = new Shot { Ammo = AmmoType.HighExplosive } }); yield return BackAtBase(); StringAssert.Contains("Mise splněna", Shown); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.IsNull(Find("Retry"));
            yield return Click("ToBase", 2); Assert.AreEqual(BaseScreens.Page.Base, Screens.Current); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.IsFalse(Find("Go").interactable); StringAssert.Contains("Tank je poškozený, nejdřív ho oprav", Shown); Assert.IsFalse(Find("Refill").interactable);
            yield return Click("Repair", 2); Assert.AreEqual(1000 - 140, GameSession.Campaign.Money); Assert.IsTrue(Find("Go").interactable); yield return Click("Refill", 2); Assert.AreEqual(1000 - 160, GameSession.Campaign.Money); StringAssert.Contains("splněno", Shown); StringAssert.Contains("Odměna 500", Shown);
        }

        [UnityTest] public IEnumerator New_game_asks_before_it_throws_progress_away()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return Click("ToMenu"); Assert.IsTrue(Find("Continue").interactable); var campaign = GameSession.Campaign; yield return Click("NewGame"); Assert.AreSame(campaign, GameSession.Campaign); yield return Click("No"); Assert.AreSame(campaign, GameSession.Campaign); yield return Click("Continue"); Assert.AreEqual(BaseScreens.Page.Base, Screens.Current); Assert.AreSame(campaign, GameSession.Campaign);
            yield return Click("ToMenu"); yield return Click("NewGame"); yield return Click("Yes"); Assert.AreNotSame(campaign, GameSession.Campaign);
        }

        [UnityTest] public IEnumerator Quitting_asks_only_when_the_progress_could_not_be_saved()
        {
            System.IO.Directory.CreateDirectory("Temp/SaveTests"); System.IO.File.WriteAllText("Temp/SaveTests/wall.txt", ""); SaveFile.Folder = "Temp/SaveTests/wall.txt/inside"; yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return Click("ToMenu"); StringAssert.Contains("Postup se nedaří uložit", Shown); yield return Click("Quit"); Assert.AreEqual(BaseScreens.Page.QuitQuestion, Screens.Current); yield return Click("No"); Assert.IsNotNull(GameSession.Campaign);
        }

        [UnityTest] public IEnumerator Progress_is_there_again_after_the_game_was_closed()
        {
            Folder("again"); yield return Open(); Assert.IsFalse(Find("Continue").interactable); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); for (var i = 0; i < 2; i++) Director.Site.Health.OnHit(new HitInfo { Shot = new Shot { Ammo = AmmoType.HighExplosive } }); yield return BackAtBase(); Assert.AreEqual(1000, GameSession.Campaign.Money);
            yield return Open(); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.AreEqual(BaseScreens.Page.Menu, Screens.Current); Assert.IsTrue(GameSession.Saved); yield return Click("Continue"); StringAssert.Contains("Peníze 1000", Shown); StringAssert.Contains("splněno", Shown); yield return StartMission("Card_HoldTheBridge");
            yield return Open(); Assert.AreEqual(MissionEnd.Withdrawn, GameSession.Campaign.LastResult.End, "closed in the middle of a mission"); Assert.AreEqual(1000, GameSession.Campaign.Money); yield return Open(); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.IsTrue(GameSession.Campaign.CanStart); yield return Click("NewGame"); Assert.AreEqual(BaseScreens.Page.NewGameQuestion, Screens.Current); yield return Click("No");
        }

        [UnityTest] public IEnumerator Won_mission_is_paid_even_when_the_game_is_closed_at_once()
        {
            Folder("quit"); yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); Time.timeScale = 1; for (var i = 0; i < 2; i++) Director.Site.Health.OnHit(new HitInfo { Shot = new Shot { Ammo = AmmoType.HighExplosive } }); yield return Seconds(.3f); Assert.AreEqual(MissionEnd.Success, Director.Result); Assert.IsFalse(Director.Finished);
            yield return Open(); Assert.AreEqual(1000, GameSession.Campaign.Money); Assert.AreEqual(MissionEnd.Success, GameSession.Campaign.LastResult.End); Assert.IsTrue(GameSession.Loaded);
        }

        [UnityTest] public IEnumerator Unreadable_save_is_explained_and_kept()
        { var folder = Folder("bad"); System.IO.Directory.CreateDirectory(folder); System.IO.File.WriteAllText(folder + "/postup.json", "{ \"Version\": 1, \"Mon"); yield return Open(); StringAssert.Contains("Uložený postup nejde přečíst", Shown); Assert.IsFalse(Find("Continue").interactable); yield return Click("NewGame"); Assert.AreEqual(1, System.IO.Directory.GetFiles(folder, "postup.odlozeny-*").Length); yield return Click("ToBase"); yield return Click("ToMenu"); StringAssert.DoesNotContain("nejde přečíst", Shown); }

        [UnityTest] public IEnumerator Combat_range_opens_from_the_lessons_and_leads_back()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("Range"); for (var i = 0; i < 600 && !Object.FindAnyObjectByType<BattleSetup>(); i++) yield return null; Assert.IsNotNull(Object.FindAnyObjectByType<BattleSetup>()); yield return Ready();
            yield return Tap(Keys.escapeKey); yield return Frame(); StringAssert.Contains("Pancíř pro novou bitvu", Object.FindAnyObjectByType<Hud>().Pause.Text); yield return Tap(Keys.uKey); yield return Tap(Keys.uKey); yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Lessons, Screens.Current); Assert.AreEqual(1, Time.timeScale); Assert.AreEqual(CursorLockMode.None, Cursor.lockState);
        }

        [UnityTest] public IEnumerator Pause_works_with_the_mouse_alone()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("Range"); for (var i = 0; i < 600 && !Object.FindAnyObjectByType<BattleSetup>(); i++) yield return null; BattleSetup.Selected = 0; yield return Ready(); var pause = Object.FindAnyObjectByType<PauseController>();
            yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Build_3"); Assert.AreEqual(3, BattleSetup.Selected); Canvas.ForceUpdateCanvases(); foreach (var text in Object.FindObjectsByType<TMP_Text>()) if (text.GetComponentInParent<Button>()) { text.ForceMeshUpdate(); Assert.LessOrEqual(text.preferredWidth, text.rectTransform.rect.width, text.text); }
            yield return Click("NewBattle"); for (var i = 0; i < 600 && (!Object.FindAnyObjectByType<PauseController>() || Object.FindAnyObjectByType<PauseController>() == pause); i++) yield return null; yield return Ready(); pause = Object.FindAnyObjectByType<PauseController>(); Assert.IsFalse(pause.IsPaused); Assert.AreEqual(ArmorMaterial.Composite, pause.GetComponent<VehicleHealth>().Build.Material);
            yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Resume"); Assert.IsFalse(pause.IsPaused); yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Leave"); yield return Click("LeaveNo"); Assert.IsTrue(pause.IsPaused); yield return Click("Leave"); yield return Click("LeaveYes"); yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Lessons, Screens.Current); BattleSetup.Selected = 0;
        }

        [UnityTest] public IEnumerator Lesson_starts_from_its_card_and_comes_back_paid()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("Lesson_Drive"); for (var i = 0; i < 600 && !(Object.FindAnyObjectByType<LessonDirector>() is { Lesson: not null }); i++) yield return null; var lesson = Object.FindAnyObjectByType<LessonDirector>(); Assert.IsNotNull(lesson); Time.timeScale = 20; yield return Seconds(.5f);
            typeof(LessonProgress).GetMethod("Enter", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(lesson.Progress, new object[] { 6 }); MissionDirector.PutPlayer(lesson.Player, lesson.Lesson.Places[5], 0); yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Lessons, Screens.Current); Assert.AreEqual(100, GameSession.Campaign.Money); StringAssert.Contains("splněno", Shown); StringAssert.Contains("Přeskočit výuku a dostat odměnu 300", Shown);
            yield return Click("Skip"); Assert.AreEqual(BaseScreens.Page.SkipQuestion, Screens.Current); yield return Click("No"); Assert.AreEqual(100, GameSession.Campaign.Money); yield return Click("Skip"); yield return Click("Yes", 2); Assert.AreEqual(400, GameSession.Campaign.Money); Assert.AreEqual(BaseScreens.Page.Base, Screens.Current); yield return Click("Lessons"); Assert.IsFalse(Find("Skip").interactable); Assert.IsTrue(Find("Lesson_Drive").interactable, "again, without a reward");
        }

        [UnityTest] public IEnumerator Last_lesson_leads_to_the_workshop_once()
        {
            yield return Open(); yield return Click("NewGame"); var last = Screens.Lessons[3].Lesson; Assert.AreEqual(LessonKind.UnderFire, last.Kind); void Finish() { typeof(GameSession).GetProperty("Lesson").SetValue(null, last); GameSession.BookLesson(); GameSession.LeaveLesson(); } Finish(); yield return null; yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Workshop, Screens.Current); StringAssert.Contains("Tady sestavíš pancíř", Shown);
            yield return Click("TourNext"); StringAssert.Contains("Tady vidíš účinek v boji", Shown); yield return Click("TourNext"); yield return Click("TourNext"); Assert.IsNull(Find("TourNext")); Assert.AreEqual(BaseScreens.Page.Workshop, Screens.Current); Finish(); yield return null; yield return BackAtBase(); Assert.AreEqual(BaseScreens.Page.Lessons, Screens.Current, "no more money, no more tour"); Screens.Tour = 1; Screens.Show(BaseScreens.Page.Workshop); yield return Ready(); yield return Click("ToBase"); Assert.AreEqual(0, Screens.Tour); Assert.IsNotNull(Find("Go").transform.parent.GetComponentInChildren<Tooltip>());
        }

        [UnityTest] public IEnumerator Damaged_tank_does_not_keep_the_player_from_the_lessons()
        { yield return Open(); yield return Click("NewGame"); var wreck = VehicleCondition.Fresh(new[] { 30, 8, 8, 1500, 0 }); wreck.Parts[0] = PartStatus.Disabled; GameSession.Campaign.Begin(Screens.Missions[0].Mission); GameSession.Campaign.Finish(new MissionResult { End = MissionEnd.NoWeapon }, wreck); Screens.Show(BaseScreens.Page.Base); yield return Ready(); Assert.IsFalse(Find("Go").interactable); yield return Click("Lessons"); Assert.IsTrue(Find("Lesson_Shoot").interactable); }

        [UnityTest] public IEnumerator Everything_fits_the_screen_and_has_a_text([Values(Language.Czech, Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            Speak(language); var problems = new System.Collections.Generic.List<string>();
            yield return Open(); yield return Click("NewGame"); var mission = Screens.Missions[0].Mission; var tank = VehicleCondition.Fresh(new[] { 30, 8, 8, 1500, 0 }); for (var i = 0; i < tank.Parts.Length; i++) tank.Parts[i] = PartStatus.Disabled; for (var i = 0; i < tank.Zones.Length; i++) tank.Zones[i] = .5f; tank.Ammo[1] = 0;
            GameSession.Campaign.Begin(mission); GameSession.Campaign.Finish(new MissionResult { End = MissionEnd.BridgeCrossed, Enemies = 4, Shots = 14, Hits = 9, Seconds = 522 }, tank);
            var pages = ((BaseScreens.Page[])System.Enum.GetValues(typeof(BaseScreens.Page))).Select(p => (p, (WorkshopTab)0)).Concat(((WorkshopTab[])System.Enum.GetValues(typeof(WorkshopTab))).Select(t => (BaseScreens.Page.Workshop, t)));
            foreach (var (page, tab) in pages)
            {
                Screens.Workshop.Open(tab); if (page == BaseScreens.Page.Workshop) Screens.Tour = (int)tab % 4; Screens.Show(page); yield return null; yield return null; Canvas.ForceUpdateCanvases(); StringAssert.DoesNotContain("#", Shown.Replace("<color=#", ""), page.ToString());
                foreach (var text in Object.FindObjectsByType<TMP_Text>()) { text.ForceMeshUpdate(); if (text.isTextOverflowing || (text.enableAutoSizing ? text.GetRenderedValues().y : text.preferredHeight) > text.rectTransform.rect.height + 2) problems.Add($"{page} {tab}: {text.text}"); }
                foreach (var rect in Object.FindObjectsByType<Image>().Where(i => i.name != "Cover").Select(i => i.rectTransform)) { var corners = new Vector3[4]; rect.GetLocalCorners(corners); foreach (var c in corners) { var p = Screens.Area.InverseTransformPoint(rect.TransformPoint(c)); Assert.That(p.x, Is.InRange(-961f, 961f), $"{page} {rect.name}"); Assert.That(p.y, Is.InRange(-541f, 541f), $"{page} {rect.name}"); } }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems.Distinct()));
            Assert.AreEqual(CanvasScaler.ScreenMatchMode.Expand, Object.FindAnyObjectByType<CanvasScaler>().screenMatchMode, "the drawing area of 1920 x 1080 fits any screen shape");
        }

        static Rect Of(Component c) { var v = new Vector3[4]; ((RectTransform)c.transform).GetWorldCorners(v); return new Rect(v[0], v[2] - v[0]); }

        [UnityTest] public IEnumerator Version_is_in_the_corner_of_every_page_and_covers_nothing([Values(Language.Czech, Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            Speak(language); yield return Open(); yield return Click("NewGame"); var word = Screens.Texts.Get("menu.version", GameVersion.Number); StringAssert.IsMatch(@"\d+\.\d+\.\d+$", word); var tank = VehicleCondition.Fresh(new[] { 30, 8, 8, 1500, 0 }); GameSession.Campaign.Begin(Screens.Missions[0].Mission); GameSession.Campaign.Finish(new MissionResult { End = MissionEnd.NoWeapon }, tank);
            foreach (BaseScreens.Page page in System.Enum.GetValues(typeof(BaseScreens.Page)))
            {
                Screens.Show(page); yield return null; yield return null; Canvas.ForceUpdateCanvases(); Assert.AreEqual(word, Screens.Version.text, page.ToString()); var box = Of(Screens.Version); Assert.IsTrue(Screens.Version.gameObject.activeInHierarchy); Assert.Less(box.yMax, Screen.height * .05f); Assert.Greater(box.xMin, Screen.width * .8f); Assert.LessOrEqual(box.xMax, Screen.width); Assert.GreaterOrEqual(box.yMin, 0);
                foreach (var button in Object.FindObjectsByType<UnityEngine.UI.Button>()) Assert.IsFalse(Of(button).Overlaps(box), $"{page}: {button.name}"); foreach (var text in Object.FindObjectsByType<TMP_Text>()) { if (text == Screens.Version || text.text == "") continue; text.ForceMeshUpdate(); var b = text.textBounds; var low = text.transform.TransformPoint(b.min); var high = text.transform.TransformPoint(b.max); Assert.IsFalse(new Rect(low, high - low).Overlaps(box), $"{page}: {text.text}"); }
            }
            Screens.Show(BaseScreens.Page.Settings); Speak(language == Language.English ? Language.Czech : Language.English); yield return null; yield return null; Assert.AreNotEqual(word, Screens.Version.text, "in the new language at once");
        }

        [UnityTest] public IEnumerator Version_is_not_shown_in_a_mission()
        { yield return Open(); yield return Click("NewGame"); var word = Screens.Version.text; yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); yield return Frame(); StringAssert.DoesNotContain(word, Shown); }
    }
}
