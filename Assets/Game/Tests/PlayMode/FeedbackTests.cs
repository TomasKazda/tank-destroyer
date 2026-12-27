using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;
using static TankDestroyer.Core.VehiclePart;

namespace TankDestroyer.Tests
{
    /// <summary>What spoiled the first play test of stage 3.</summary>
    public class FeedbackTests : EnemyTest
    {
        [UnityTest] public IEnumerator Enemy_shells_reach_many_different_parts([Values(0f, 90f, 180f)] float yaw)
        {
            yield return Field(CrewRole.Gunner); Random.InitState(5); Station.Orders.ToggleHold(); Tank.transform.rotation = Quaternion.Euler(0, yaw, 0); Physics.SyncTransforms(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 150)); var gun = enemy.GetComponent<TankTurret>(); gun.Weapons = Object.Instantiate(gun.Weapons); gun.Weapons.ReloadSeconds = .4f; gun.Weapons.PenetrationMm = new float[] { 500, 0, 0, 0, 0 }; gun.Weapons.Stock = new[] { 500, 0, 0, 0, 0 }; gun.Rearm();
            var parts = new Dictionary<VehiclePart, int>(); var hits = 0; Health.WasHit += h => { hits++; foreach (var p in h.Parts) parts[p] = parts.TryGetValue(p, out var n) ? n + 1 : 1; Health.Equip(new VehicleBuild()); }; yield return Until(() => hits >= 28, 60, "hits");
            Assert.GreaterOrEqual(parts.Count, yaw == 0 ? 3 : 4, string.Join(", ", parts)); Assert.Less(parts.Values.Max(), hits * .7f, string.Join(", ", parts));
        }

        [UnityTest] public IEnumerator Helpless_tank_is_abandoned_with_a_warning_first()
        {
            yield return Field(CrewRole.Gunner); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 600)); var hud = Station.GetComponent<Hud>(); var said = new List<string>(); Station.Announced += said.Add; HitInfo Front() => new() { Point = Tank.transform.TransformPoint(1.5f, 1.3f, 3.5f), Normal = Tank.transform.forward, Direction = -Tank.transform.forward, Shot = new Shot { PenetrationMm = 300 }, ShooterId = enemy.Id };
            Health.Parts.Damage(Engine, 2); for (var i = 0; i < 3; i++) Health.OnHit(Front()); Assert.IsFalse(Crew.Abandoned, "it can still shoot"); Health.Parts.Damage(Cannon, 2); Health.OnHit(Front()); Assert.IsFalse(Crew.Abandoned); CollectionAssert.Contains(said, "Tank je bezbranný, další průraz ho vyřadí");
            Health.OnHit(Front()); Assert.IsTrue(Crew.Abandoned); yield return Seconds(1); yield return Frame(); StringAssert.Contains("Posádka opustila bezbranný tank", hud.EndText); StringAssert.Contains("nová bitva", hud.EndText); Assert.IsFalse(Tank.Engine.IsOn); Assert.IsFalse(enemy.SeesPlayer);
        }

        [UnityTest] public IEnumerator Repairing_a_part_ends_the_danger()
        {
            yield return Field(CrewRole.Gunner); HitInfo Front() => new() { Point = Tank.transform.TransformPoint(1.5f, 1.3f, 3.5f), Normal = Tank.transform.forward, Direction = -Tank.transform.forward, Shot = new Shot { PenetrationMm = 300 } };
            Health.Parts.Damage(LeftTrack, 2); Health.Parts.Damage(Cannon, 2); Health.OnHit(Front()); Health.Parts.RepairToDamaged(LeftTrack); Health.OnHit(Front()); Assert.IsFalse(Crew.Abandoned); Health.Parts.Damage(LeftTrack, 2); Health.OnHit(Front()); Assert.IsFalse(Crew.Abandoned, "warned again"); Health.OnHit(Front()); Assert.IsTrue(Crew.Abandoned);
        }

        [UnityTest] public IEnumerator Engine_is_mended_even_when_a_shell_comes_every_12_s()
        {
            yield return Field(CrewRole.Gunner); Health.Parts.Damage(Engine, 2); Crew.StartRepair(); for (var i = 0; i < 4 && !Health.Parts.Works(Engine); i++) { yield return Seconds(12); Health.OnHit(new HitInfo { Point = Tank.transform.TransformPoint(1.5f, 1.3f, 3.5f), Normal = Tank.transform.forward, Direction = -Tank.transform.forward, Shot = new Shot { PenetrationMm = 300 } }); }
            Assert.IsTrue(Health.Parts.Works(Engine));
        }

        [UnityTest] public IEnumerator Driver_and_gunner_repair_at_the_same_time()
        {
            yield return Field(CrewRole.Navigator); Health.Parts.Damage(Engine, 2); Health.Parts.Damage(TurretDrive, 2); Crew.StartRepair(); Assert.AreEqual(Engine, Crew.Repair.Part); Assert.AreEqual(TurretDrive, Crew.TurretRepair.Part); yield return Seconds(5); yield return Frame();
            StringAssert.StartsWith("Oprava motoru", Station.GetComponent<Hud>().DriverText); StringAssert.StartsWith("Oprava pohonu věže", Station.GetComponent<Hud>().GunnerText); yield return Seconds(21); Assert.IsTrue(Health.Parts.Works(Engine)); Assert.IsTrue(Health.Parts.Works(TurretDrive)); Assert.AreEqual(0, Health.Kits);
        }

        [UnityTest] public IEnumerator One_kit_is_not_promised_twice()
        { yield return Field(); Health.Kits = 1; Health.Parts.Damage(Engine, 2); Health.Parts.Damage(TurretDrive, 2); Crew.StartRepair(); Assert.IsTrue(Crew.Repair.Requested); Assert.IsFalse(Crew.TurretRepair.Requested); yield return Seconds(26); Assert.AreEqual(0, Health.Kits); Assert.IsFalse(Health.Parts.Works(TurretDrive)); }

        [UnityTest] public IEnumerator Player_at_the_gun_can_hit_with_a_broken_turret_drive()
        {
            yield return Field(CrewRole.Gunner); Time.timeScale = 8; yield return Frame(); Health.Parts.Damage(TurretDrive, 2); var target = Target(new Vector3(100, 0, 100)); var rig = Station.GetComponent<CameraRig>(); rig.LookAt(target.AimPoint); for (var i = 0; i < 3; i++) { Crew.ReportIncomingShot(5, new Vector3(-100, 1, -100)); yield return Seconds(4); }
            Assert.Less(Turret.AimErrorDeg, .3f, "the driver brings the gun where the player looks, not to the threat"); yield return Hold(Mouse.leftButton); yield return Seconds(1); Assert.GreaterOrEqual(target.CannonHits, 1);
        }

        [UnityTest] public IEnumerator Crew_hits_with_a_broken_turret_drive_too()
        { yield return Field(CrewRole.Navigator); SetMode(FireMode.Defend); Health.Parts.Damage(TurretDrive, 2); var target = Target(new Vector3(-100, 0, 60), aims: true); yield return Until(() => target.CannonHits > 0, 30, "hit with the hand crank and the hull"); }

        [UnityTest] public IEnumerator What_the_player_looks_at_through_the_periscope_appears_on_the_map()
        {
            yield return Field(CrewRole.Navigator); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 780)); Station.ToggleNavigatorView(); var rig = Station.GetComponent<CameraRig>(); var map = Station.GetComponent<MapView>(); for (var i = 0; i < 50; i++) { rig.LookAt(enemy.AimPoint); yield return Seconds(.02f); }
            Assert.IsTrue(Station.GetComponent<AutoNavigator>().IsSpotted(enemy.Id)); Station.ToggleNavigatorView(); yield return Seconds(1); yield return Frame(); CollectionAssert.Contains(map.ShownEnemies, enemy.Id);
            yield return Seconds(21); yield return Frame(); CollectionAssert.DoesNotContain(map.ShownEnemies, enemy.Id); CollectionAssert.Contains(map.RememberedEnemies, enemy.Id); yield return Seconds(62); yield return Frame(); CollectionAssert.DoesNotContain(map.RememberedEnemies, enemy.Id);
        }

        [UnityTest] public IEnumerator Fire_from_an_unseen_enemy_tells_the_direction()
        {
            yield return Field(CrewRole.Driver); var said = new List<string>(); Station.Announced += said.Add; var enemy = Enemy("EnemyTank", new Vector3(790, 0, 0)); yield return Seconds(1); Crew.ReportIncomingShot(enemy.Id, enemy.AimPoint); Crew.ReportIncomingShot(enemy.Id, enemy.AimPoint); CollectionAssert.AreEqual(new[] { "Palba zprava" }, said);
        }

        [UnityTest] public IEnumerator Enemies_do_not_see_farther_than_the_crew_with_its_periscope()
        { yield return Field(); foreach (var name in new[] { "EnemyTank", "EnemyScout", "EnemyMissileCarrier", "EnemyLauncher" }) Assert.LessOrEqual(Enemy(name, new Vector3(0, 0, -790)).Spec.SpotRange, 600, name); }

        [UnityTest] public IEnumerator Short_R_never_takes_the_kit_the_engine_needs()
        {
            yield return Field(); Health.Kits = 1; foreach (var part in new[] { LeftTrack, Engine, TurretDrive, Optics }) Health.Parts.Damage(part, 2); Crew.StartRepair(); Assert.AreEqual(LeftTrack, Crew.Repair.Part); Assert.IsFalse(Crew.TurretRepair.Requested);
            Health.Kits = 2; Crew.StartRepair(); Assert.AreEqual(TurretDrive, Crew.TurretRepair.Part);
        }

        [UnityTest] public IEnumerator Short_R_leaves_minor_parts_to_the_menu_unless_nothing_else_is_out()
        { yield return Field(); Health.Parts.Damage(LeftTrack, 2); Health.Parts.Damage(MachineGun, 2); Crew.StartRepair(); Assert.IsFalse(Crew.TurretRepair.Requested); yield return Seconds(16); Assert.AreEqual(2, Health.Kits); Crew.StartRepair(); Assert.AreEqual(MachineGun, Crew.TurretRepair.Part); }

        [UnityTest] public IEnumerator Hull_follows_the_gun_again_after_it_was_jammed()
        {
            foreach (var side in new[] { -1, 1 }) Box("Wall", new Vector3(side * 2.6f, 1.5f, 0), new Vector3(1, 3, 40)); yield return Field(CrewRole.Gunner); Time.timeScale = 8; yield return Frame(); Health.Parts.Damage(TurretDrive, 2); var rig = Station.GetComponent<CameraRig>(); rig.LookAt(new Vector3(100, 2, 0)); yield return Seconds(8);
            Assert.AreEqual(ChassisSource.AimHull, Crew.Source); Assert.AreEqual(0, Tank.Input.Steer); rig.LookAt(new Vector3(-100, 2, 0)); yield return Seconds(.5f); Assert.Less(Tank.Input.Steer, -.5f);
        }

        [UnityTest] public IEnumerator Abandoned_tank_takes_no_orders_and_says_so()
        {
            yield return Field(CrewRole.Navigator); var said = new List<string>(); Health.Parts.Damage(Engine, 2); Health.Parts.Damage(Cannon, 2); for (var i = 0; i < 2; i++) Health.OnHit(new HitInfo { Point = Tank.transform.TransformPoint(1.5f, 1.3f, 3.5f), Normal = Tank.transform.forward, Direction = -Tank.transform.forward, Shot = new Shot { PenetrationMm = 300 } });
            Assert.IsTrue(Crew.Abandoned); Station.Announced += said.Add; Crew.StartRepair(); Tank.Engine.Toggle(); yield return Seconds(1); yield return Frame(); Assert.IsEmpty(said); Assert.IsFalse(Tank.Engine.IsOn); Assert.AreEqual("Posádka tank opustila", Station.GetComponent<Hud>().DriverText); Assert.IsFalse(Crew.Repair.Requested);
        }

        [UnityTest] public IEnumerator Won_battle_cannot_be_lost_any_more()
        {
            yield return Field(CrewRole.Gunner); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 600)); yield return Seconds(1); for (var i = 0; i < 4; i++) { ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return Seconds(.3f); } Assert.IsFalse(enemy.Alive); Health.Parts.Damage(Engine, 2); Health.Parts.Damage(Cannon, 2);
            for (var i = 0; i < 3; i++) Health.OnHit(new HitInfo { Point = Tank.transform.TransformPoint(1.5f, 1.3f, 3.5f), Normal = Tank.transform.forward, Direction = -Tank.transform.forward, Shot = new Shot { PenetrationMm = 300 } }); Assert.IsFalse(Crew.Abandoned);
        }

        [UnityTest] public IEnumerator Direction_and_a_stopped_engine_fit_in_one_message()
        { yield return Field(CrewRole.Driver); Tank.Engine.Toggle(); var said = new List<string>(); Station.Announced += said.Add; var enemy = Enemy("EnemyTank", new Vector3(790, 0, 0)); yield return Seconds(1); Crew.ReportIncomingShot(enemy.Id, enemy.AimPoint); CollectionAssert.AreEqual(new[] { "Palba zprava, motor stojí" }, said); }

        [UnityTest] public IEnumerator Periscope_shows_mask_and_directions()
        {
            Ground(); yield return PlayerOnly(CrewRole.Navigator); var view = Station.GetComponent<Hud>().Periscope; yield return Frame(); Assert.IsFalse(view.IsOpen); Station.ToggleNavigatorView(); var rig = Station.GetComponent<CameraRig>(); rig.LookAt(Tank.transform.position + new Vector3(100, 2, 0)); yield return Frame(); Assert.IsTrue(view.IsOpen);
            Assert.AreEqual(-90, view.HullBearing, 1); Assert.AreEqual(-90, view.GunBearing, 1); Tank.GetComponent<Rigidbody>().rotation = Quaternion.Euler(0, 180, 0); yield return Seconds(.1f); yield return Frame(); Assert.AreEqual(90, view.HullBearing, 1); Station.SwitchTo(CrewRole.Gunner); yield return Frame(); Assert.IsFalse(view.IsOpen);
        }
    }
}
