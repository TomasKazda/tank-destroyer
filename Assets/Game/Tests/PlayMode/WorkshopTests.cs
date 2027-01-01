using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class WorkshopTests : ScreenTest
    {
        CampaignState C => GameSession.Campaign;
        static string Label(string button) => Find(button).GetComponentInChildren<TMPro.TMP_Text>().text;

        IEnumerator Workshop(int money, bool damaged = false)
        {
            yield return Open(); yield return Click("NewGame"); C.Begin(Screens.Missions[0].Mission); var tank = VehicleCondition.Fresh(Screens.Weapons.Stock); if (damaged) tank.Parts[0] = PartStatus.Disabled; C.Finish(new MissionResult { End = MissionEnd.Success }, tank); if (money < 1000) C.Spend(1000 - money);
            else for (; C.Money < money;) { C.Begin(Screens.Missions[0].Mission); C.Finish(new MissionResult { End = MissionEnd.Success }, tank); }
            C.Spend(C.Money - money); Screens.Show(BaseScreens.Page.Base); yield return Ready(); yield return Click("Workshop"); Assert.AreEqual(BaseScreens.Page.Workshop, Screens.Current);
        }

        [UnityTest] public IEnumerator Bought_armor_goes_into_the_next_mission()
        {
            yield return Workshop(3000); StringAssert.Contains("Koupit za 210", Label("Do")); StringAssert.Contains("190 mm", Shown); yield return Click("Do", 2); Assert.AreEqual(2790, C.Money, "a double click buys once"); Assert.AreEqual(2, C.Garage.Build.Thickness[(int)ArmorZone.TurretFront]); StringAssert.Contains("Tohle na tanku je", Label("Do"));
            yield return Click("TurretFront_1"); StringAssert.Contains("Nasadit", Label("Do")); yield return Click("Do"); Assert.AreEqual(1, C.Garage.Build.Thickness[(int)ArmorZone.TurretFront]); Assert.AreEqual(2790, C.Money, "changes are free"); yield return Click("TurretFront_2"); yield return Click("Do"); yield return Click("ToBase"); yield return StartMission("Card_HoldTheBridge"); Assert.AreEqual(2, Director.Player.Build.Thickness[(int)ArmorZone.TurretFront]);
        }

        [UnityTest] public IEnumerator Zone_is_chosen_in_the_picture_too() { yield return Workshop(3000); yield return Click("Zone_HullRear"); StringAssert.Contains("Záď 45 mm", Shown); StringAssert.Contains("Koupit za 90", Label("Do")); }

        [UnityTest] public IEnumerator Corner_outside_a_zone_does_not_choose_it()
        {
            yield return Workshop(3000); var front = (RectTransform)Find("Zone_HullFront").transform; var corner = new Vector3(front.rect.xMin + 1, front.rect.yMax - 1); Devices.Set(Mouse.position, (Vector2)front.TransformPoint(corner)); yield return null; Devices.Press(Mouse.leftButton); yield return null; Devices.Release(Mouse.leftButton); yield return Ready(); StringAssert.DoesNotContain("Čelo 45 mm", Shown); StringAssert.DoesNotContain("Čelo 90 mm", Shown);
            var shown = Shown; Devices.Set(Mouse.position, (Vector2)front.TransformPoint(front.rect.center)); yield return null; Devices.Press(Mouse.leftButton); yield return null; Devices.Release(Mouse.leftButton); yield return Ready(); Assert.AreNotEqual(shown, Shown, "its middle does");
        }

        [UnityTest] public IEnumerator Reason_is_written_where_the_button_does_not_work()
        {
            yield return Workshop(450); yield return Click("TurretFront_3"); StringAssert.Contains("Nejdřív kup předchozí tloušťku", Label("Do")); Assert.IsFalse(Find("Do").interactable); yield return Click("Material_Composite"); StringAssert.Contains("Až od stupně vozidla 3", Label("Do")); yield return Click("Tab_Crew"); StringAssert.Contains("Stojí 500, chybí ti 50", Label("Do")); yield return Click("Tab_Vehicle"); StringAssert.Contains("Stojí 1200, chybí ti 750", Label("Do")); Assert.AreEqual(450, C.Money);
            yield return Workshop(3000, true); StringAssert.Contains("Nejdřív oprav tank", Label("Do")); StringAssert.Contains("Tank je poškozený", Shown); C.Repair(); C.Buy(new Item(ItemKind.Thickness, (int)ArmorZone.TurretFront)); Screens.Workshop.Open(WorkshopTab.Armor); Screens.Show(BaseScreens.Page.Workshop); yield return Ready(); yield return Click("HullFront_2"); StringAssert.Contains("Příliš těžké", Label("Do")); StringAssert.Contains("než podvozek unese", Shown);
        }

        [UnityTest] public IEnumerator Spending_the_reserve_asks_but_does_not_forbid()
        { yield return Workshop(700); yield return Click("Do"); Assert.AreEqual(BaseScreens.Page.ReserveQuestion, Screens.Current); StringAssert.Contains("Zbude ti 490. Na dvě opravy po neúspěchu je potřeba 600", Shown); yield return Click("No"); Assert.AreEqual(700, C.Money); yield return Click("Do"); yield return Click("Yes"); Assert.AreEqual(490, C.Money); Assert.AreEqual(BaseScreens.Page.Workshop, Screens.Current); }

        [UnityTest] public IEnumerator Taken_off_things_wait_in_the_store_and_can_be_sold()
        {
            yield return Workshop(3000); yield return Click("Tab_AddOns"); yield return Click("Camouflage_0"); yield return Click("Do"); Assert.IsTrue(C.Garage.Build.Camouflage); StringAssert.Contains("Sundat", Label("Do")); yield return Click("Do"); Assert.IsFalse(C.Garage.Build.Camouflage); StringAssert.Contains("Sklad (1)", Label("Tab_Store")); yield return Click("Tab_Store"); StringAssert.Contains("Maskování", Shown); yield return Click("Wear_0"); Assert.IsTrue(C.Garage.Build.Camouflage); StringAssert.Contains("Všechno vybavení máš na tanku", Shown);
            yield return Click("Tab_AddOns"); yield return Click("Camouflage_0"); yield return Click("Do"); yield return Click("Tab_Store"); yield return Click("Sell_0", 2); Assert.AreEqual(3000 - 250 + 125, C.Money); Assert.IsFalse(C.Garage.Data.Camouflage);
        }

        [UnityTest] public IEnumerator Training_and_level_show_what_they_change()
        {
            yield return Workshop(6000); yield return Click("Tab_Crew"); yield return Click("Training_Navigator"); foreach (var part in new[] { "450 m", "540 m", "Koupit za 500" }) StringAssert.Contains(part, Shown); yield return Click("Do"); Assert.AreEqual(2, C.Garage.Data.Training[2]); yield return Click("Tab_Vehicle"); foreach (var part in new[] { "220 mm", "108 %", "reaktivní bloky" }) StringAssert.Contains(part, Shown); yield return Click("Do"); Assert.AreEqual(2, C.Garage.Level); Assert.AreEqual(4300, C.Money);
        }

        [UnityTest] public IEnumerator Locked_difficulty_explains_itself_and_does_not_start()
        {
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return Click("Card_HoldTheBridge_Hard"); StringAssert.Contains("Nejdřív splň stejnou misi na obtížnost Střední", Shown); Assert.IsFalse(Find("Go").interactable); yield return Click("Card_HoldTheBridge"); Assert.IsTrue(Find("Go").interactable); C.Begin(Screens.Missions[1].Mission); C.Finish(new MissionResult { End = MissionEnd.Success }, VehicleCondition.Fresh(Screens.Weapons.Stock));
            Screens.Show(BaseScreens.Page.Base); yield return Ready(); yield return Click("Card_HoldTheBridge_Medium"); yield return Click("Go"); StringAssert.Contains("střední", Shown); yield return Click("Start"); yield return InMission(); Assert.AreEqual(Difficulty.Medium, GameSession.Difficulty); Assert.AreEqual(1.25f, Director.Setup.TankPenetration);
        }

        [UnityTest] public IEnumerator Downgrade_shows_the_loss_first_and_opens_the_next_mission()
        {
            yield return Workshop(6000); C.Buy(new Item(ItemKind.Level)); C.Buy(new Item(ItemKind.Era)); C.Spend(C.Money); C.Begin(Screens.Missions[0].Mission); var tank = VehicleCondition.Fresh(Screens.Weapons.Stock); tank.Parts[0] = PartStatus.Disabled; C.Finish(new MissionResult { End = MissionEnd.NoWeapon }, tank); Screens.Show(BaseScreens.Page.Debriefing); yield return Ready(); Assert.IsNull(Find("Retry")); yield return Click("Downgrade");
            StringAssert.Contains("Opravit a vrátit se na stupeň 1?", Shown); StringAssert.Contains("Reaktivní bloky: čelo", Shown); StringAssert.Contains("bude stát 480", Shown); yield return Click("No"); Assert.AreEqual(2, C.Garage.Level); Assert.IsFalse(Find("Go").interactable); yield return Click("Downgrade"); yield return Click("Yes"); Assert.AreEqual(1, C.Garage.Level); Assert.IsTrue(Find("Go").interactable);
        }

        [UnityTest] public IEnumerator Words_about_the_battle_agree_with_the_armor_rules()
        {
            yield return Workshop(3000); var s = Screens; Assert.AreEqual(150, s.Prices.EnemyShell[(int)C.HighestUnlocked]);
            foreach (var zone in new[] { ArmorZone.HullFront, ArmorZone.TurretFront, ArmorZone.HullLeft }) for (var step = 1; step <= 3; step++)
            {
                s.Workshop.Choose(new Item(ItemKind.Thickness, (int)zone), step); s.Show(BaseScreens.Page.Workshop); yield return null; bool Stops(int thickness) { var b = C.Garage.Build; b.Thickness[(int)zone] = thickness; return new ArmorState(b, s.Combat).Hit(new Shot { PenetrationMm = 150, Distance = 200 }, new ZoneHit { Zone = zone }).Outcome != HitOutcome.Penetrated; }
                var expected = (Stops(1), Stops(step)) switch { (true, true) => "neprorazí", (false, false) => "prorazí", (false, true) => "dnes prorazí, po změně ne", _ => "?" }; StringAssert.Contains($"Střela tanku 150 mm, {s.Zone((int)zone)}: {expected}\n", Shown + "\n", $"{zone} {step}");
            }
        }

        [Test] public void Forecast_uses_the_shells_enemies_really_have()
        {
            var prices = UnityEditor.AssetDatabase.LoadAssetAtPath<GarageRules>("Assets/Game/Data/GarageRules.asset"); var gun = UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponSpec>("Assets/Game/Data/Enemies/EnemyTankGun.asset"); Assert.AreEqual(prices.EnemyMissile, UnityEditor.AssetDatabase.LoadAssetAtPath<WeaponSpec>("Assets/Game/Data/Enemies/CarrierMissiles.asset").PenetrationMm[(int)AmmoType.Missile]);
            foreach (var name in new[] { "FindAndDestroy", "HoldTheBridge", "Pursuit" }) for (var d = Difficulty.Easy; d <= Difficulty.Hard; d++) { var setup = UnityEditor.AssetDatabase.LoadAssetAtPath<MissionDefinition>($"Assets/Game/Data/Missions/{name}.asset").At(d); Assert.AreEqual(prices.EnemyShell[(int)d], gun.PenetrationMm[0] * setup.TankPenetration, .1f, $"{name} {d}"); Assert.AreEqual(new[] { 1000, 1500, 2200 }[(int)d], setup.Reward); }
        }
    }
}
