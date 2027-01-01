using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using static TankDestroyer.Core.VehiclePart;

namespace TankDestroyer.Tests
{
    public class TipsTests : EnemyTest
    {
        Hud _hud; readonly List<string> _said = new();
        [SetUp] public override void SetUp() { base.SetUp(); SettingsFile.Forget(); } [TearDown] public override void TearDown() { base.TearDown(); SettingsFile.Forget(); }
        IEnumerator Start(CrewRole role = CrewRole.Driver) { yield return Field(role); _hud = Station.GetComponent<Hud>(); _said.Clear(); Station.Announced += _said.Add; Time.timeScale = 10; yield return Frame(); }
        HitInfo Hole() => new() { Point = Tank.transform.TransformPoint(1.5f, 1.3f, 3.5f), Normal = Tank.transform.forward, Direction = -Tank.transform.forward, Shot = new Shot { PenetrationMm = 300 } };

        [UnityTest] public IEnumerator Tip_comes_once_and_never_again()
        {
            yield return Start(); Assert.IsFalse(_hud.Tips.IsShown); Health.Parts.Damage(LeftTrack, 2); yield return Frame(); Assert.IsTrue(_hud.Tips.IsShown); StringAssert.Contains("Klávesou R pás opravíš za 15 sekund", _hud.Tips.Text); yield return Seconds(FirstTimeTips.ShownSeconds + 1); yield return Frame(); Assert.IsFalse(_hud.Tips.IsShown); yield return Seconds(15); Health.Parts.RepairToDamaged(LeftTrack); Health.Parts.Damage(LeftTrack, 2); yield return Frame(); Assert.IsFalse(_hud.Tips.IsShown);
        }

        [UnityTest] public IEnumerator Two_tips_keep_their_distance_and_an_old_one_is_dropped()
        { yield return Start(); Health.Parts.Damage(LeftTrack, 2); Health.Parts.Damage(Engine, 2); yield return Frame(); StringAssert.Contains("Pás je vyřazený", _hud.Tips.Text); yield return Seconds(FirstTimeTips.ApartSeconds + 1); yield return Frame(); Assert.IsFalse(_hud.Tips.IsShown, "too late for the engine"); CollectionAssert.DoesNotContain(SettingsFile.Current.Seen, "kit"); Health.Parts.RepairToDamaged(Engine); Health.Parts.Damage(Engine, 2); yield return Frame(); StringAssert.Contains("Důležitá část je vyřazená", _hud.Tips.Text); }

        [UnityTest] public IEnumerator Open_help_does_not_swallow_a_tip([Values(false, true)] bool periscope)
        { yield return Start(CrewRole.Navigator); if (periscope) Station.ToggleNavigatorView(); yield return Tap(Keys.f1Key); Health.Parts.Damage(LeftTrack, 2); yield return Seconds(1); yield return Frame(); CollectionAssert.IsEmpty(SettingsFile.Current.Seen, "both have the left side at the navigator"); yield return Tap(Keys.f1Key); yield return Frame(); Assert.IsTrue(_hud.Tips.IsShown); }

        [UnityTest] public IEnumerator Saving_gunner_and_a_stuck_barrel_have_their_tips()
        {
            yield return Start(CrewRole.Navigator); SetMode(FireMode.FreeFire); while (Turret.Ammo.Count(AmmoType.ArmorPiercing) > TankDestroyer.Core.AmmoRack.Reserve) Turret.Ammo.TryUse(AmmoType.ArmorPiercing); var target = Target(new Vector3(0, 0, 200)); yield return Until(() => SettingsFile.Current.Seen.Contains("reserve"), 10, "reserve"); Object.Destroy(target.gameObject);
            Station.SwitchTo(CrewRole.Gunner); Box("House", new Vector3(8, 3, 0), new Vector3(7, 6, 40)); Station.GetComponent<CameraRig>().LookAt(new Vector3(100, 3, 0)); yield return Until(() => SettingsFile.Current.Seen.Contains("barrel"), 40, "barrel");
        }

        [UnityTest] public IEnumerator Switched_off_tips_stay_away() { yield return Start(); SettingsFile.Current.Tips = false; Health.Parts.Damage(LeftTrack, 2); yield return Seconds(1); yield return Frame(); Assert.IsFalse(_hud.Tips.IsShown); }

        [UnityTest] public IEnumerator Every_tip_has_its_moment_and_fits([Values(Language.Czech, Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            Speak(language); var problems = new List<string>();
            yield return Start(CrewRole.Navigator); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 700)); yield return Seconds(1);
            var moments = new (string, System.Action)[]
            {
                ("track", () => Health.Parts.Damage(RightTrack, 2)), ("kit", () => Health.Parts.Damage(TurretDrive, 2)), ("rack", () => Health.Parts.Damage(VehiclePart.AmmoRack, 2)), ("no_kits", () => { Health.Kits = 0; Health.Parts.Damage(Engine, 2); }),
                ("repair_under_fire", () => { Health.Kits = 2; Crew.StartRepair(); Health.OnHit(Hole()); Health.OnHit(Hole()); }), ("era", () => { Health.Equip(new VehicleBuild { Era = new[] { true, false, false, false, false, false, false, false } }); Health.OnHit(Hole()); }),
                ("missile", () => { var h = Hole(); h.Shot.Ammo = AmmoType.Missile; Health.Equip(new VehicleBuild()); Health.OnHit(h); }), ("strong_front", () => { for (var i = 0; i < 2; i++) enemy.Health.OnHit(new HitInfo { Point = enemy.transform.TransformPoint(0, 1.3f, 3.5f), Normal = enemy.transform.forward, Direction = -enemy.transform.forward, Shot = new Shot { PenetrationMm = 5 }, ShooterId = Turret.OwnerId }); }),
                ("overheated", () => { typeof(EngineModel).GetProperty("Overheated").SetValue(Tank.Engine, true); typeof(EngineModel).GetProperty("Heat").SetValue(Tank.Engine, .9f); })
            };
            foreach (var (tip, happen) in moments)
            {
                yield return Seconds(FirstTimeTips.ApartSeconds + 2); yield return Frame(); happen(); yield return Frame(); Assert.IsTrue(_hud.Tips.IsShown, tip); CollectionAssert.Contains(SettingsFile.Current.Seen, tip); StringAssert.DoesNotContain("#", _hud.Tips.Text); StringAssert.DoesNotContain("?", _hud.Tips.Text); foreach (var text in _hud.Tips.Panel.GetComponentsInChildren<TMP_Text>()) { text.ForceMeshUpdate(); if (text.isTextOverflowing || text.preferredHeight > text.rectTransform.rect.height + 2) problems.Add(text.text); }
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        [UnityTest] public IEnumerator Delayed_repair_is_said_once_and_then_stays_in_the_driver_line()
        {
            yield return Start(CrewRole.Gunner); Health.Parts.Damage(Engine, 2); Crew.StartRepair(); yield return Seconds(1); for (var i = 0; i < 5; i++) { Health.OnHit(Hole()); yield return Seconds(3); } Assert.AreEqual(1, _said.Count(s => s.StartsWith("Průraz zdržel opravu"))); yield return Frame(); StringAssert.Contains("Oprava motoru", _hud.DriverText); StringAssert.EndsWith("zdržují ji průrazy", _hud.DriverText); yield return Seconds(11); yield return Frame(); StringAssert.DoesNotContain("zdržují", _hud.DriverText);
        }

        [UnityTest] public IEnumerator Repair_key_says_why_there_is_nothing_to_mend()
        { yield return Start(); Crew.StartRepair(); Assert.AreEqual("Všechno funguje, není co opravovat", _said.Last()); Health.Parts.Damage(Optics, 1); Crew.StartRepair(); Assert.AreEqual("Poškozené části dál fungují, opraví je až základna", _said.Last()); Health.Parts.Damage(VehiclePart.AmmoRack, 2); Crew.StartRepair(); Assert.AreEqual("Sklad munice opraví až základna", _said.Last()); }

        [UnityTest] public IEnumerator Important_message_is_not_written_over_at_once()
        { yield return Start(); Station.Announce("mission.main_tank"); Station.Say("Nepřítel vpravo"); Assert.AreEqual("Přijíždí hlavní tank", _hud.MessageText); yield return Seconds(2.5f); Station.Say("Nepřítel vpravo"); Assert.AreEqual("Nepřítel vpravo", _hud.MessageText); Station.Announce("mission.main_tank"); Assert.AreEqual("Přijíždí hlavní tank", _hud.MessageText); Assert.AreEqual(4, _said.Count, "the record has them all"); }
    }

    public class TooltipTests : ScreenTest
    {
        static IEnumerator Wait(float seconds) { for (var until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) yield return null; }
        void Point(RectTransform at) => Devices.Set(Mouse.position, (Vector2)at.TransformPoint(at.rect.center));

        [UnityTest] public IEnumerator Every_note_is_shown_inside_the_picture()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); var notes = Screens.Notes; var seen = 0;
            foreach (var show in new System.Action[] { () => Screens.Show(BaseScreens.Page.Base), () => Workshop(WorkshopTab.Armor), () => Workshop(WorkshopTab.AddOns), () => Workshop(WorkshopTab.Crew), () => Workshop(WorkshopTab.Vehicle) })
            {
                show(); yield return Frame(); foreach (var tip in Object.FindObjectsByType<Tooltip>().Where(t => t.transform.IsChildOf(Screens.Area)).ToArray())
                {
                    StringAssert.DoesNotContain("#", tip.Text()); if (seen++ % 5 != 0) continue; Point((RectTransform)tip.transform); yield return Wait(.15f); Assert.IsFalse(notes.IsShown, "not at once"); yield return Wait(.5f); Assert.IsTrue(notes.IsShown, tip.name); Assert.IsNotEmpty(notes.Text); var c = new Vector3[4]; notes.Box.GetWorldCorners(c); Assert.GreaterOrEqual(c[0].x, 0); Assert.GreaterOrEqual(c[0].y, 0); Assert.LessOrEqual(c[2].x, Screen.width); Assert.LessOrEqual(c[2].y, Screen.height);
                }
            }
            Assert.Greater(seen, 40); SettingsFile.Current.Tooltips = false; yield return Frame(); Assert.IsFalse(notes.IsShown);
        }
        static void Workshop(WorkshopTab tab) { Screens.Workshop.Open(tab); Screens.Show(BaseScreens.Page.Workshop); }
        [TearDown] public override void TearDown() { base.TearDown(); SettingsFile.Forget(); }

        [UnityTest] public IEnumerator Notes_work_on_the_map_and_not_in_the_gun_sight()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return StartMission("Card_FindAndDestroy"); Time.timeScale = 1; var station = Director.Player.GetComponent<CrewStation>(); var hud = station.GetComponent<Hud>(); station.SwitchTo(CrewRole.Navigator); yield return Frame(); var heat = (RectTransform)hud.Table.Ammo.Columns.ElementAt(1).place.transform; Point(heat); yield return Wait(.7f); Assert.IsTrue(hud.Notes.IsShown); StringAssert.Contains("na silný pancíř", hud.Notes.Text); StringAssert.Contains("jen na označené cíle", hud.Notes.Text); station.SwitchTo(CrewRole.Gunner); yield return Wait(.7f); if (Cursor.lockState == CursorLockMode.Locked) Assert.IsFalse(hud.Notes.IsShown);
        }

        [UnityTest] public IEnumerator Every_briefing_fits([Values(Language.Czech, Language.English, Language.Russian, Language.Ukrainian)] Language language)
        {
            Speak(language); var problems = new List<string>();
            yield return Open(); yield return Click("NewGame"); for (var i = 0; i < 3; i++) foreach (var d in new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard }) { typeof(BaseScreens).GetProperty("Selected").SetValue(Screens, i); typeof(BaseScreens).GetProperty("Difficulty").SetValue(Screens, d); foreach (var page in new[] { BaseScreens.Page.Briefing, BaseScreens.Page.Base }) { Screens.Show(page); yield return null; Canvas.ForceUpdateCanvases(); foreach (var text in Object.FindObjectsByType<TMP_Text>()) { text.ForceMeshUpdate(); if (text.enableAutoSizing) continue; if (text.preferredHeight > text.rectTransform.rect.height + 2) problems.Add($"{page}: {text.text}"); } } } Assert.IsEmpty(problems, string.Join("\n", problems.Distinct()));
        }
    }
}
