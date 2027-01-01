using System;
using NUnit.Framework;
using TankDestroyer.Core;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class CrewStatusTests
    {
        static TextTable _texts;
        static TextTable Texts => _texts ??= Named(TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text));
        static TextTable Named(TextTable texts) { TankDestroyer.Game.Controls.Use(AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/Game/Input/TankControls.inputactions")); return TankDestroyer.Game.Controls.Attach(texts); }

        [OneTimeSetUp] public void ForgetTheLastRun() => _texts = null; // the keys it names do not outlive play mode, the texts do

        static string Driver(ChassisSource source, DriveOrderKind order = DriveOrderKind.None, OrderEndReason end = OrderEndReason.None, bool engineOn = true) =>
            CrewStatus.DriverLine(source, order, end, engineOn, Texts);

        [Test] public void Route_waits_on_hold() => Assert.AreEqual("Trasa čeká: držet pozici", Driver(ChassisSource.HoldPosition, DriveOrderKind.Route));
        [Test] public void Follow_waits_on_hold() => Assert.AreEqual("Sledování čeká: držet pozici", Driver(ChassisSource.HoldPosition, DriveOrderKind.Follow));
        [Test] public void Route_waits_for_engine() => Assert.AreEqual("Trasa čeká: motor stojí, X ho nastartuje", Driver(ChassisSource.EngineOff, DriveOrderKind.Route, engineOn: false));
        [Test] public void Route_cancelled_by_hand() => Assert.AreEqual("Trasa zrušena ruční jízdou", Driver(ChassisSource.Player, end: OrderEndReason.ManualDrive));
        [Test] public void Follow_cancelled_by_hand() => Assert.AreEqual("Sledování zrušeno ruční jízdou",
            CrewStatus.DriverLine(ChassisSource.Player, DriveOrderKind.None, OrderEndReason.ManualDrive, true, Texts, DriveOrderKind.Follow));
        [Test] public void Blocked() => Assert.AreEqual("Cesta je zablokovaná", Driver(ChassisSource.Idle, end: OrderEndReason.Blocked));
        [Test] public void Player_is_told_about_a_stopped_engine() => Assert.AreEqual("Motor stojí, X ho nastartuje", Driver(ChassisSource.Player, engineOn: false));

        [Test] public void Fresh_reason_beats_defensive_turn() =>
            Assert.AreEqual("Cesta je zablokovaná", Driver(ChassisSource.DefensiveTurn, end: OrderEndReason.Blocked));
        [Test] public void Stopped_before_an_obstacle() => Assert.AreEqual("Zastavil, vpředu není kudy jet", Driver(ChassisSource.Idle, end: OrderEndReason.ObstacleAhead));

        [Test] public void Hold_fire() => Assert.AreEqual("Nestřílí: palba je zakázaná", CrewStatus.GunnerLine(FireMode.HoldFire, false, false, Texts));
        [Test] public void Defend_without_target() => Assert.AreEqual("Hlídá okolí", CrewStatus.GunnerLine(FireMode.Defend, false, false, Texts));

        [TestCase(GunnerBlock.CannonBroken, "Nestřílí: kanón vyřazený")] [TestCase(GunnerBlock.SavingReserve, "Nestřílí: šetří poslední střely")] [TestCase(GunnerBlock.NoAllowedAmmo, "Nestřílí: nemá povolenou munici")]
        public void Gunner_says_why_he_does_not_shoot(GunnerBlock block, string text)
        {
            Assert.AreEqual(text, CrewStatus.GunnerLine(FireMode.Defend, false, false, Texts, block));
            Assert.AreEqual("Nestřílí: palba je zakázaná", CrewStatus.GunnerLine(FireMode.HoldFire, false, false, Texts, block)); Assert.AreEqual("Míří na cíl", CrewStatus.GunnerLine(FireMode.Defend, true, false, Texts, block));
        }

        [Test] public void Repairing_and_broken_lines()
        {
            string Line(ChassisSource s, RepairView r, DriveOrderKind o = DriveOrderKind.None) => CrewStatus.DriverLine(s, o, OrderEndReason.None, true, Texts, repair: r);
            Assert.AreEqual("Oprava motoru 9 s", Line(ChassisSource.Repair, new RepairView { Repairing = VehiclePart.Engine, Running = true, SecondsLeft = 8.2f }));
            Assert.AreEqual("Zastavuje kvůli opravě", Line(ChassisSource.Repair, new RepairView { Repairing = VehiclePart.Engine }));
            Assert.AreEqual("Stojí: pravý pás vyřazen, R ho opraví", Line(ChassisSource.Broken, new RepairView { Broken = VehiclePart.RightTrack, CanFix = true }));
        }

        [Test] public void Every_part_and_state_has_a_text()
        { foreach (VehiclePart part in Enum.GetValues(typeof(VehiclePart))) foreach (var form in new[] { null, "of", "damaged", "disabled" }) Check(CrewStatus.PartName(part, form, Texts), $"{part} {form}"); }

        [Test] public void Every_combination_has_a_text()
        {
            foreach (ChassisSource source in Enum.GetValues(typeof(ChassisSource)))
            foreach (DriveOrderKind order in Enum.GetValues(typeof(DriveOrderKind)))
            foreach (OrderEndReason end in Enum.GetValues(typeof(OrderEndReason)))
            foreach (var engineOn in new[] { true, false })
                Check(Driver(source, order, end, engineOn), $"{source} {order} {end}");
            foreach (FireMode mode in Enum.GetValues(typeof(FireMode)))
            foreach (var target in new[] { true, false })
            foreach (var reloading in new[] { true, false })
                Check(CrewStatus.GunnerLine(mode, target, reloading, Texts), $"{mode} {target} {reloading}");
        }

        [Test] public void Navigator_says_what_he_does()
        {
            Assert.AreEqual("Hlídá okolí", CrewStatus.NavigatorLine(false, false, true, 0, Texts)); Assert.AreEqual("Hlásí nepřátele: 2", CrewStatus.NavigatorLine(false, false, true, 2, Texts)); Assert.AreEqual("Zadáváš trasu a cíle", CrewStatus.NavigatorLine(true, false, true, 2, Texts));
            Assert.AreEqual("Hledáš cíle periskopem", CrewStatus.NavigatorLine(false, true, true, 2, Texts)); Assert.AreEqual(Texts.Get("navigator.no_optics"), CrewStatus.NavigatorLine(true, false, false, 2, Texts));
        }

        [Test] public void What_is_in_the_gun_is_said_honestly()
        {
            Assert.AreEqual("Nabito: Kumulativní, 7", CrewStatus.LoadedLine(true, AmmoType.Heat, 7, 0, Texts)); Assert.AreEqual("Nabíjení 3,1 s", CrewStatus.LoadedLine(true, AmmoType.Heat, 7, 3.1f, Texts));
            Assert.AreEqual("Bez střel", CrewStatus.LoadedLine(true, AmmoType.Heat, 0, 3.1f, Texts)); Assert.AreEqual("Kanón vyřazen", CrewStatus.LoadedLine(false, AmmoType.Heat, 0, 3.1f, Texts));
        }

        static void Check(string text, string what) { Assert.IsNotEmpty(text, what); StringAssert.DoesNotContain("#", text, what); }

        [Test] public void Font_can_show_every_character()
        {
            var font = TMP_Settings.defaultFontAsset; Assert.IsNotNull(font, "TMP Essentials are not imported");
            foreach (var key in Texts.Keys)
                Assert.IsTrue(font.HasCharacters(Texts.Get(key), out uint[] missing, true, true), $"{key}: {(missing == null ? "" : string.Join(",", missing))}");
        }
    }
}
