using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace TankDestroyer.Tests
{
    /// <summary>The game in every language: the change takes effect at once and everything still fits.</summary>
    public class LanguageTests : ScreenTest
    {
        static readonly Language[] Others = { Language.English, Language.Russian, Language.Ukrainian };
        [SetUp] public override void SetUp() { base.SetUp(); SettingsFile.Forget(); }
        [TearDown] public override void TearDown() { base.TearDown(); SaveFile.Folder = null; SettingsFile.Forget(); Languages.Apply(); }

        [UnityTest] public IEnumerator Language_changes_in_the_menu_at_once_and_is_there_after_a_restart()
        {
            Folder("language"); SettingsFile.Forget(); yield return Open(); StringAssert.Contains("Nová hra", Shown); yield return Click("Language_Russian"); StringAssert.Contains("Новая игра", Shown); StringAssert.DoesNotContain("Nová hra", Shown); yield return Click("Language_Ukrainian"); StringAssert.Contains("Нова гра", Shown);
            SettingsFile.Forget(); Assert.AreEqual(Language.Ukrainian, SettingsFile.Current.Language); yield return Open(); StringAssert.Contains("Нова гра", Shown); yield return Click("About"); StringAssert.Contains("Про гру", Shown); StringAssert.Contains("rubberduck", Shown); yield return Click("Back"); yield return Click("Language_Czech"); StringAssert.Contains("Nová hra", Shown);
        }

        [UnityTest] public IEnumerator Language_changes_in_the_pause_of_a_mission_everywhere()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var station = Director.Player.GetComponent<CrewStation>(); var hud = station.GetComponent<Hud>(); yield return Frame(); StringAssert.Contains("Znič skryté", hud.Objective.Text); yield return Tap(Keys.escapeKey); yield return Ready(); yield return Click("Settings"); yield return Click("Tab_Screen"); yield return Click("NextLanguage", 1); yield return Click("NextLanguage", 1); Assert.AreEqual(Language.English, Languages.Used); StringAssert.Contains("Settings", Shown);
            yield return Click("Back"); yield return Ready(); StringAssert.Contains("Withdraw from the mission", hud.Pause.Text); yield return Tap(Keys.escapeKey); yield return Frame(); yield return Frame();
            StringAssert.Contains("Destroy the hidden launch site", hud.Objective.Text); StringAssert.Contains("press X to start", hud.DriverText); StringAssert.Contains("Armour-piercing", hud.LoadedText); CollectionAssert.AreEqual(new[] { "Q", "N", "P" }, hud.Gauges.Dial.Marks);
            foreach (var seat in new[] { CrewRole.Gunner, CrewRole.Navigator, CrewRole.Navigator }) { var map = station.OnMap; station.SwitchTo(seat); if (map) station.ToggleNavigatorView(); yield return Frame(); yield return Frame(); Assert.IsFalse(Shown.Any(c => "ěščřžůťďňĚŠČŘŽŮ".Contains(c)), $"{seat} {station.View}: " + string.Join("|", Shown.Split('\n').Where(l => l.Any(c => "ěščřžůťďň".Contains(c))))); CollectionAssert.AreEqual(new[] { "Q", "N", "P" }, hud.Damage.Speed.Marks); } Assert.IsFalse(Shown.Any(c => "ěščřžůťďňĚŠČŘŽŮ".Contains(c)), "something stayed in Czech: " + string.Join("|", Shown.Split('\n').Where(l => l.Any(c => "ěščřžůťďň".Contains(c)))));
        }

        [UnityTest] public IEnumerator Lesson_hint_is_written_again_in_the_new_language()
        {
            yield return Open(); yield return Click("NewGame"); GameSession.StartLesson(Screens.Lessons[0].Lesson); for (var i = 0; i < 600 && !LessonDirector.Active; i++) yield return null; Time.timeScale = 20; yield return Seconds(1); var hud = Object.FindAnyObjectByType<Hud>(); yield return Frame(); StringAssert.Contains("Nastartuj motor", hud.Hint.Text); Speak(Language.Russian); yield return Frame(); StringAssert.Contains("Запусти двигатель", hud.Hint.Text); StringAssert.Contains("Первый выезд", hud.Objective.Text);
        }

        [UnityTest] public IEnumerator Record_of_the_session_stays_in_Czech()
        {
            Speak(Language.English); yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var station = Director.Player.GetComponent<CrewStation>(); var said = new List<string>(); station.Announced += s => said.Add(s);
            station.Announce("mission.wave", 2, 3); Assert.AreEqual("Wave 2 of 3 is coming", said[^1]); Assert.AreEqual("Přijíždí vlna 2 ze 3", Languages.InCzech(said[^1])); station.Announce("repair.done", CrewStatus.PartName(VehiclePart.Engine, null, station.Texts)); Assert.AreEqual("Opraveno: motor", Languages.InCzech(said[^1]));
            station.Say($"{station.Texts.Get("missile.from.right")}, {station.Texts.Get("crew.engine_off")}"); Assert.AreEqual("Raketa zprava, motor stojí", Languages.InCzech(said[^1]));
        }

        [UnityTest] public IEnumerator Record_is_Czech_also_for_reminders_and_equal_words([Values(Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            Speak(language); yield return Open(); yield return Click("NewGame"); GameSession.StartLesson(Screens.Lessons[0].Lesson); for (var i = 0; i < 600 && !LessonDirector.Active; i++) yield return null; Time.timeScale = 20; yield return Seconds(1); var station = Object.FindAnyObjectByType<CrewStation>(); var said = new List<string>(); station.Announced += s => said.Add(s);
            typeof(LessonDirector).GetMethod("Remind", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(LessonDirector.Active, new object[] { "lesson.drive.2" }); StringAssert.StartsWith("Projeď žlutou branou: W S jízda vpřed a vzad, A D zatáčení", Languages.InCzech(said[^1]));
            var t = station.Texts; CrewStatus.PartName(VehiclePart.Aps, "of", t); station.Announce("repair.done", CrewStatus.PartName(VehiclePart.Aps, null, t)); Assert.AreEqual("Opraveno: aktivní ochrana", Languages.InCzech(said[^1]));
            var part = CrewStatus.PartName(VehiclePart.Engine, null, t); for (var i = 0; i < 399; i++) t.Get("mission.wave", 1000 + i, 3); station.Announce("repair.done", part); Assert.AreEqual("Opraveno: motor", Languages.InCzech(said[^1]), "the piece is the oldest remembered text");
        }

        [UnityTest] public IEnumerator Result_of_a_hit_does_not_stay_in_the_old_language()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); Time.timeScale = 1; var hud = Director.Player.GetComponent<Hud>(); typeof(Hud).GetMethod("ShowHit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(hud, new object[] { "Průraz", Color.white }); yield return null; yield return null; Assert.IsTrue(hud.GetType().GetField("_hitBox", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(hud) is GameObject { activeSelf: true });
            Speak(Language.English); yield return null; yield return null; StringAssert.DoesNotContain("Průraz", string.Join("|", Object.FindObjectsByType<TMP_Text>().Where(l => l.gameObject.activeInHierarchy).Select(l => l.text)));
        }

        /// <summary>Every sentence the overlay may show, put on its place. More lines than the place has, or than Czech needs there, is a mistake.</summary>
        [UnityTest] public IEnumerator Every_message_of_the_overlay_fits_its_place()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); var station = Director.Player.GetComponent<CrewStation>(); var hud = station.GetComponent<Hud>(); var t = station.Texts; yield return Frame(); var problems = new List<string>();
            TMP_Text Place(object owner, string name) => (TMP_Text)owner.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(owner);
            var parts = ((VehiclePart[])Enum.GetValues(typeof(VehiclePart))).ToArray(); string P(VehiclePart p, string form) => CrewStatus.PartName(p, form, t); var czech = Languages.Czech; IEnumerable<string> Keys(params string[] starts) => czech.Keys.Where(k => starts.Any(s => k == s || k.StartsWith(s + ".")));
            var numbers = new object[] { 30, 45, 25, 88, 9 };
            var places = new (string name, TMP_Text label, Func<IEnumerable<string>> texts)[]
            {
                ("driver", hud.Seats.Line(CrewRole.Driver), () => Keys("driver.route", "driver.follow", "driver.broken").Concat(new[] { "driver.broken" }).Where(k => czech.Raw(k).Contains("{0}")).SelectMany(k => new[] { VehiclePart.Engine, VehiclePart.LeftTrack, VehiclePart.RightTrack }.Select(p => t.Get(k, P(p, "disabled")))).Concat(new[] { "driver.repair.then_route", "driver.repair.then_follow", "driver.repair.delayed" }.SelectMany(k => new[] { VehiclePart.Engine, VehiclePart.RightTrack }.Select(p => t.Get("driver.repair", P(p, "of"), 25) + t.Get(k)))).Concat(Keys("driver", "end").Where(k => !czech.Raw(k).Contains("{0}") && !czech.Raw(k).StartsWith(",") && k is not ("end.won" or "end.no_engine" or "end.no_weapon" or "end.new_battle" or "end.abandoned")).Select(k => t.Get(k)))),
                ("navigator", hud.Seats.Line(CrewRole.Navigator), () => Keys("navigator").Select(k => t.Get(k, 12))), ("gunner", hud.Seats.Line(CrewRole.Gunner), () => Keys("gunner").Select(k => t.Get(k)).Concat(parts.Select(p => t.Get("driver.repair", P(p, "of"), 25)))),
                ("message", Place(hud, "_message"), () => Keys("contact", "mission.wave", "mission.main_tank", "crew", "repair.nothing", "repair.no_kit", "repair.delayed", "repair.rack", "repair.only_damaged", "route.offer", "pursuit", "navigator", "recovery", "follow", "map.unreachable", "aps.intercepted", "end.won", "periscope.hold_first", "lesson.rescue", "lesson.resupply", "lesson.drive.seen", "lesson.drive.let_go", "periscope.drive_there").Select(k => t.Get(k, numbers)).Concat(parts.Select(p => t.Get("repair.done", P(p, null)))).Concat(AmmoBar.Shown.Select(a => AmmoBar.Describe(a, t))).Concat(Keys("missile.from", "fire.from").Select(k => $"{t.Get(k)}, {t.Get("crew.engine_off")}"))),
                ("loaded", hud.Gauges.Loaded, () => AmmoBar.Shown.Select(a => t.Get("hud.loaded", AmmoBar.Name(a, t), 30)).Concat(new[] { t.Get("hud.reload", 11.5f), t.Get("hud.no_shells"), Ui.Capital(P(VehiclePart.Cannon, "disabled")) })), ("mode", hud.Gauges.Loaded, () => new[] { t.Get("engine.off"), t.Get("engine.overheated") }),
                ("hit", Place(hud, "_hit"), () => parts.SelectMany(p => new[] { "damaged", "disabled" }.Select(s => $"{t.Get("hit.penetrated")}, {t.Get("zone.hullright")}, {P(p, s)}")).Concat(Keys("target.bounced", "target.dud", "target.stopped", "target.penetrated").SelectMany(k => new[] { t.Get(k), $"{t.Get(k)}, {t.Get("target.is.damaged")}", $"{t.Get(k)}, {t.Get("target.is.nearlyout")}" }))),
                ("end", Place(hud, "_end"), () => Keys("mission.end").Select(k => t.Get(k)).Concat(new[] { "end.won", "end.no_engine", "end.no_weapon", "end.abandoned" }.Select(k => $"{t.Get(k)}\n{t.Get("end.new_battle")}"))),
                ("damage", hud.Damage.Row(0), () => parts.SelectMany(p => new[] { "damaged", "disabled" }.Select(s => Ui.Capital(P(p, s)))).Concat(Keys("fault.armor").SelectMany(k => Keys("zone").Select(z => t.Get(k, t.Get(z))))).Concat(new[] { t.Get("fault.engine.hot"), t.Get("engine.overheated"), t.Get("hud.more", 12), t.Get("hud.no_faults") })), ("supplies", Place(hud.Damage, "_supplies"), () => new[] { t.Get("hud.kits", 2), t.Get("hud.aps", 3) }),
                ("keys", Place(hud, "_keys"), () => new[] { t.Get("hud.keys") })
            };
            var lines = new Dictionary<string, float>();
            foreach (var language in new[] { Language.Czech }.Concat(Others))
            {
                Speak(language); yield return Frame();
                foreach (var (name, label, texts) in places)
                {
                    var i = 0;
                    foreach (var text in texts().ToArray())
                    {
                        StringAssert.DoesNotContain("#", text); var height = label.GetPreferredValues(text, label.rectTransform.rect.width, 0).y; var one = label.GetPreferredValues("X", 1000, 0).y; var key = name + i++; if (language == Language.Czech) lines[key] = height;
                        if (height > Mathf.Max(name is "end" ? label.rectTransform.rect.height + 2 : one + 2, lines[key] + 2)) problems.Add($"{language} {name}: {text}");
                    }
                }
                if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=18>{t.Get("hud.kmh")}", 1000, 0).x > SpeedBar.UnitWidth) problems.Add($"{language} km/h"); if (hud.Gauges.Modes.Overflows) problems.Add($"{language} engine modes do not fit"); foreach (var label in new[] { "gauge.speed", "gauge.heat", "gauge.mode" }) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues(t.Get(label), 1000, 0).x > 170) problems.Add($"{language} {label}"); if (hud.Seats.Fire.Overflows) problems.Add($"{language} fire modes do not fit"); foreach (var role in new[] { CrewRole.Driver, CrewRole.Gunner, CrewRole.Navigator }) if (hud.Seats.Line(role).GetPreferredValues($"<size=21><b>{t.Get("crew.you", t.Get("role." + role.ToString().ToLowerInvariant()))}", 1000, 0).x > 400) problems.Add($"{language} {role}");
                foreach (var type in AmmoBar.Shown) { var label = Place2(hud.Ammo, "_texts")[0]; foreach (var (text, size) in new[] { (AmmoBar.Name(type, t), 20), (t.Get($"ammo.{type.ToString().ToLowerInvariant()}.use"), 15) }) if (label.GetPreferredValues($"<size={size}>{text}", 1000, 0).x > 172) problems.Add($"{language} ammo: {text}"); if (label.GetPreferredValues($"<size=20>{AmmoBar.Name(type, t)}", 1000, 0).x > .37f * 430 - 6) problems.Add($"{language} panel C: {AmmoBar.Name(type, t)}"); }
                if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=24>{t.Get("hud.precise_aim", 20)}", 1000, 0).x > 340) problems.Add($"{language} precise aim"); foreach (var label in new[] { "map.view.switch", "map.left", "map.right", "map.clear" }) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=20><b>{t.Get(label)}", 1000, 0).x > 205) problems.Add($"{language} {label}"); foreach (var label in new[] { "map.left.text", "map.right.text", "map.clear.text" }) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=18>{t.Get(label)}", 205, 0).y > 50) problems.Add($"{language} {label}"); foreach (var kind in Keys("kind")) foreach (var shape in Keys("shape").Select(k => $"{t.Get(kind)}, {t.Get(k)}").Append(t.Get("enemies.last_seen", t.Get(kind)))) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=18>{shape}", 1000, 0).x > EnemyList.NameWidth) problems.Add($"{language} enemy: {shape}"); if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=19>{t.Get("hud.distance", 1444)}", 1000, 0).x > 470 - 30 - EnemyList.NameWidth - EnemyList.MarkWidth) problems.Add($"{language} distance"); if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=18>{t.Get("enemies.marked")}", 1000, 0).x > EnemyList.MarkWidth) problems.Add($"{language} marked");
                foreach (var use in new[] { "use.yes", "use.markedonly", "use.no" }) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=20>← {t.Get(use)} →", 1000, 0).x > .63f * 430) problems.Add($"{language} panel C: {t.Get(use)}");
                foreach (var part in FieldRepair.Repairable) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues(Ui.Capital(P(part, null)), 1000, 0).x > 252) problems.Add($"{language} repair: {P(part, null)}");
                foreach (var note in Keys("repair.free", "repair.with_kit", "repair.missing_kit")) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues(t.Get(note), 1000, 0).x > 260) problems.Add($"{language} repair: {t.Get(note)}");
                foreach (var periscope in new[] { "periscope.hull", "periscope.gun" }) if (hud.Seats.Line(CrewRole.Driver).GetPreferredValues($"<size=18>{t.Get(periscope)}", 1000, 0).x > 90) problems.Add($"{language}: {t.Get(periscope)}");
            }
            Assert.IsEmpty(problems, $"{problems.Count}:\n" + string.Join("\n", problems));
        }
        static TMP_Text[] Place2(object owner, string name) => (TMP_Text[])owner.GetType().GetField(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(owner);

        [UnityTest] public IEnumerator Buttons_keep_one_line_in_every_language()
        {
            yield return Open(); yield return Click("NewGame"); var problems = new List<string>(); var czech = new HashSet<string>(); var tank = VehicleCondition.Fresh(new[] { 30, 8, 8, 1500, 0 }); for (var i = 0; i < tank.Parts.Length; i++) tank.Parts[i] = PartStatus.Disabled; GameSession.Campaign.Begin(Screens.Missions[0].Mission); GameSession.Campaign.Finish(new MissionResult { End = MissionEnd.NoWeapon }, tank);
            foreach (var language in new[] { Language.Czech }.Concat(Others))
            {
                Speak(language);
                foreach (var page in (BaseScreens.Page[])Enum.GetValues(typeof(BaseScreens.Page))) foreach (var tab in page == BaseScreens.Page.Workshop ? (WorkshopTab[])Enum.GetValues(typeof(WorkshopTab)) : new[] { WorkshopTab.Armor })
                {
                    Screens.Workshop.Open(tab); Screens.Show(page); yield return null; Canvas.ForceUpdateCanvases();
                    foreach (var button in Object.FindObjectsByType<UnityEngine.UI.Button>()) foreach (var label in button.GetComponentsInChildren<TMP_Text>()) { label.ForceMeshUpdate(); var id = $"{page} {tab} {button.name} {label.transform.GetSiblingIndex()}"; if (label.textInfo.lineCount <= 1 + label.text.Count(c => c == '\n')) continue; if (language == Language.Czech) czech.Add(id); else if (!czech.Contains(id)) problems.Add($"{language} {page} {button.name}: {label.text}"); }
                }
            }
            Assert.IsEmpty(problems, $"{problems.Count}:\n" + string.Join("\n", problems.Distinct()));
        }
    }
}
