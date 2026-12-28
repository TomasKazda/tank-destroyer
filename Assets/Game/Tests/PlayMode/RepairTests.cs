using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;
using static TankDestroyer.Core.VehiclePart;

namespace TankDestroyer.Tests
{
    public class RepairTests : InputTest
    {
        VehicleHealth _health; TankCrew _crew; Hud _hud; readonly List<string> _said = new();
        DriveOrders Orders => Station.Orders;
        FieldRepair Repair => _crew.Repair;
        FieldRepair Turret_ => _crew.TurretRepair;

        IEnumerator Field(CrewRole role = CrewRole.Navigator)
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(1200, 1, 1200)); BuildNavMesh(); yield return Player(role); SetMode(FireMode.HoldFire);
            _health = Station.GetComponent<VehicleHealth>(); _crew = Station.GetComponent<TankCrew>(); _hud = Station.GetComponent<Hud>(); _said.Clear(); Station.Announced += _said.Add;
        }

        [UnityTest] public IEnumerator Repair_then_hold_then_follow()
        {
            yield return Field(); var target = Target(new Vector3(0, 0, 150)); yield return Seconds(.5f);
            Station.GetComponent<AutoDriver>().TryAddWaypoint(new Vector3(80, 0, 0)); Station.Marks.Toggle(target.Id); _crew.ToggleFollow(); Orders.ToggleHold(); Station.SwitchTo(CrewRole.Gunner);
            _health.Parts.Damage(LeftTrack, 2); yield return Tap(Keys.rKey); yield return Seconds(.5f); Assert.AreEqual(ChassisSource.Repair, _crew.Source); yield return null;
            StringAssert.StartsWith("Oprava levého pásu 1", _hud.DriverText); StringAssert.EndsWith("s, potom sledování cíle", _hud.DriverText);
            yield return Seconds(16); Assert.AreEqual(PartStatus.Damaged, _health.Parts[LeftTrack]); Assert.AreEqual(ChassisSource.HoldPosition, _crew.Source); Assert.IsTrue(Tank.Stationary);
            Orders.ToggleHold(); yield return Seconds(5); Assert.AreEqual(DriveOrderKind.Follow, Orders.Kind); Assert.Greater(Tank.SpeedKmh, 5); Assert.AreEqual(0, Orders.Route.Count);
        }

        [UnityTest] public IEnumerator Manual_drive_cancels_repair_and_follow_with_a_reason()
        {
            yield return Field(CrewRole.Driver); var target = Target(new Vector3(0, 0, 150)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); _crew.ToggleFollow();
            _health.Parts.Damage(Optics, 2); yield return Tap(Keys.rKey); yield return Seconds(3); Assert.IsTrue(Turret_.Running);
            yield return Hold(Keys.wKey); yield return Seconds(1); Assert.IsFalse(Turret_.Requested); Assert.AreEqual(OrderEndReason.ManualDrive, Orders.LastEnd); yield return null;
            Assert.AreEqual("Sledování zrušeno ruční jízdou", _hud.DriverText); Assert.AreEqual(2, _health.Kits); Assert.Greater(Tank.SpeedKmh, 2);
        }

        [UnityTest] public IEnumerator R_while_moving_stops_first()
        {
            yield return Field(CrewRole.Gunner); Orders.LeaveDriverSeat(Vector3.forward, 1); yield return Seconds(4); Assert.Greater(Tank.SpeedKmh, 10); _health.Parts.Damage(Optics, 2);
            yield return Tap(Keys.rKey); Assert.IsTrue(Turret_.Requested); Assert.IsNull(Orders.LastDirection); yield return Until(() => Turret_.Running, 8, "stop and start repairing"); Assert.IsTrue(Tank.Stationary);
            yield return Seconds(26); Assert.AreEqual(PartStatus.Damaged, _health.Parts[Optics]); Assert.AreEqual(1, _health.Kits); Assert.IsTrue(Tank.Stationary);
        }

        [UnityTest] public IEnumerator Turret_fires_during_track_repair()
        {
            yield return Field(CrewRole.Driver); var target = Target(new Vector3(60, 0, 100)); yield return Seconds(.5f); SetMode(FireMode.Defend); Station.Marks.Toggle(target.Id);
            _health.Parts.Damage(RightTrack, 2); _crew.StartRepair(); yield return Until(() => target.CannonHits > 0, 14, "shot while repairing"); Assert.IsTrue(Repair.Running);
        }

        [UnityTest] public IEnumerator Role_switch_keeps_the_repair_running()
        {
            yield return Field(CrewRole.Driver); _health.Parts.Damage(LeftTrack, 2); _crew.StartRepair(); yield return Seconds(5);
            foreach (var role in new[] { CrewRole.Gunner, CrewRole.Navigator, CrewRole.Driver }) { Station.SwitchTo(role); yield return Seconds(1); Assert.IsTrue(Repair.Running); }
            Assert.AreEqual(7, Repair.SecondsLeft, .5f);
        }

        [UnityTest] public IEnumerator Engine_off_repair_is_allowed()
        {
            yield return Field(CrewRole.Driver); Tank.Engine.Toggle(); _health.Parts.Damage(Engine, 2); _crew.StartRepair();
            yield return Hold(Keys.wKey); yield return Seconds(26); Assert.AreEqual(PartStatus.Damaged, _health.Parts[Engine]); Assert.IsFalse(Tank.Engine.IsOn);
        }

        [UnityTest] public IEnumerator Penetration_delays_and_a_stopped_shell_does_not()
        {
            yield return Field(CrewRole.Gunner); _health.Parts.Damage(LeftTrack, 2); _crew.StartRepair(); yield return Seconds(5);
            HitInfo Front(float mm) => new() { Point = Tank.transform.TransformPoint(0, 1.3f, 3.5f), Normal = Tank.transform.forward, Direction = -Tank.transform.forward, Shot = new Shot { PenetrationMm = mm } };
            _health.OnHit(Front(50)); Assert.AreEqual(10, Repair.SecondsLeft, .2f); _health.OnHit(Front(300)); Assert.IsTrue(Repair.Requested); CollectionAssert.Contains(_said, "Průraz zdržel opravu, dokud do tebe střílí, nedokončíš ji"); Assert.AreEqual(15, Repair.SecondsLeft, .2f);
        }

        [UnityTest] public IEnumerator Crew_says_why_nothing_is_repaired()
        {
            yield return Field(CrewRole.Gunner); yield return Tap(Keys.rKey); CollectionAssert.AreEqual(new[] { "Všechno funguje, není co opravovat" }, _said);
            _health.Kits = 0; _health.Parts.Damage(Engine, 2); _said.Clear(); yield return Tap(Keys.rKey); CollectionAssert.AreEqual(new[] { "Opravná sada chybí" }, _said); Assert.IsFalse(Repair.Requested);
        }

        [UnityTest] public IEnumerator Broken_tank_says_so_and_its_route_waits()
        {
            yield return Field(CrewRole.Gunner); Station.GetComponent<AutoDriver>().TryAddWaypoint(new Vector3(0, 0, 60)); _health.Parts.Damage(LeftTrack, 2); _health.Parts.Damage(Engine, 2); _health.Parts.Damage(Cannon, 2);
            yield return Seconds(8); yield return Frame(); Assert.AreEqual(DriveOrderKind.Route, Orders.Kind); Assert.AreEqual("Trasa čeká: levý pás vyřazený, R ho opraví", _hud.DriverText);
            Station.SwitchTo(CrewRole.Driver); Orders.ClearRoute(); _health.Parts.RepairToDamaged(LeftTrack); _health.Kits = 0; yield return Seconds(7); yield return Frame(); Assert.AreEqual("Stojí: motor vyřazený a sada chybí", _hud.DriverText);
        }

        [UnityTest] public IEnumerator Engine_lost_at_speed_can_be_repaired_on_every_vehicle_level([Values(1, 2, 4)] int level)
        {
            yield return Field(CrewRole.Driver); Tank.ElectricDrive = level >= 2; Time.timeScale = 10; yield return Hold(Keys.wKey); yield return Until(() => Tank.SpeedKmh > 35, 30, "speed"); _health.Parts.Damage(VehiclePart.Engine, 2); yield return LetGo(Keys.wKey); _crew.StartRepair(); yield return Until(() => _crew.Repair.Running, 6, "repair running"); yield return Seconds(26); Assert.IsTrue(_health.Parts.Works(VehiclePart.Engine));
        }
    }
}
