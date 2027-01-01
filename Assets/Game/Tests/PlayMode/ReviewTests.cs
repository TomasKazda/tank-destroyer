using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>Situations found by the independent review of stage 3.</summary>
    public class ReviewTests : EnemyTest
    {
        [UnityTest] public IEnumerator Precise_aim_keeps_a_distant_standing_enemy_in_sight_for_20_s()
        {
            yield return Field(CrewRole.Navigator); Health.Build.Camouflage = true; var enemy = Enemy("EnemyTank", new Vector3(0, 0, 450)); enemy.Spec = Object.Instantiate(enemy.Spec); enemy.Spec.SpotRange = 1; Time.timeScale = 1; Station.ToggleNavigatorView(); yield return Frame(); Time.timeScale = 100; /* the first picture of a view is slow, a hundred times faster it would skip half a minute */ yield return Seconds(.5f);
            var navigator = Station.GetComponent<AutoNavigator>(); Assert.IsTrue(navigator.IsSpotted(enemy.Id)); Station.Marks.Toggle(enemy.Id); yield return Seconds(2); Assert.IsTrue(navigator.PreciseAim.Has(enemy.Id)); Time.timeScale = 1; Station.SwitchTo(CrewRole.Gunner); yield return Frame(); Time.timeScale = 100; yield return Seconds(15); yield return Frame();
            Assert.IsTrue(navigator.IsSpotted(enemy.Id)); Assert.IsNotNull(Station.GetComponent<Hud>().LeadPoint); yield return Seconds(7); yield return Frame(); Assert.IsFalse(navigator.IsSpotted(enemy.Id)); Assert.IsNull(Station.GetComponent<Hud>().LeadPoint);
        }

        [UnityTest] public IEnumerator Shell_aimed_at_the_lead_point_hits_a_crossing_target([Values(300f, 400f)] float distance)
        {
            Ground(); yield return PlayerOnly(CrewRole.Navigator); var rig = Station.GetComponent<CameraRig>(); var target = Target(new Vector3(-20, 0, distance)); target.SpeedKmh = 20; target.Path = new[] { new Vector3(300, 0, distance) }; Station.ToggleNavigatorView(); yield return Seconds(.5f); Station.Marks.Toggle(target.Id);
            for (var i = 0; i < 100; i++) { rig.LookAt(target.AimPoint); yield return Seconds(.02f); } Assert.IsTrue(Station.GetComponent<AutoNavigator>().PreciseAim.Has(target.Id)); Station.SwitchTo(CrewRole.Gunner); Turret.SpreadFactor = 0; Time.timeScale = 1;
            var hud = Station.GetComponent<Hud>(); for (var t = 0f; t < 1.5f; t += Time.deltaTime) { yield return null; rig.LookAt(hud.LeadPoint.Value); }
            Assert.Less(Turret.AimErrorDeg, .1f); var spread = Turret.Weapons.SpreadDeg; Turret.Weapons.SpreadDeg = 0; Devices.Press(Mouse.leftButton); for (var i = 0; i < 3; i++) { yield return null; rig.LookAt(hud.LeadPoint.Value); } Turret.Weapons.SpreadDeg = spread; Time.timeScale = 20; yield return Seconds(1); Assert.AreEqual(1, target.CannonHits);
        }

        [UnityTest] public IEnumerator Carrier_with_a_broken_track_goes_on_shooting()
        {
            yield return Field(build: new VehicleBuild { Aps = true }); var carrier = Enemy("EnemyMissileCarrier", new Vector3(0, 0, 300), 180, new Vector3(0, 0, 300), new Vector3(80, 0, 300)); var launched = 0; carrier.GetComponent<TankTurret>().CannonFired += () => launched++; yield return Seconds(1); carrier.Health.Parts.Damage(VehiclePart.LeftTrack, 2);
            yield return Until(() => launched == 4, 60, "four missiles from one place");
        }

        [UnityTest] public IEnumerator Machine_gun_is_not_wasted_on_a_front_it_cannot_hurt()
        {
            yield return Field(CrewRole.Navigator); var carrier = Enemy("EnemyMissileCarrier", new Vector3(0, 0, 200)); carrier.Spec = Object.Instantiate(carrier.Spec); carrier.Spec.SpotRange = 1; yield return Seconds(1); Station.Marks.Toggle(carrier.Id); SetMode(FireMode.Defend);
            yield return Until(() => !carrier.Alive, 90, "carrier beaten by shells"); Assert.AreEqual(1500, Turret.Ammo.Count(AmmoType.MachineGun));
        }

        [UnityTest] public IEnumerator Machine_gun_is_used_on_the_thin_side()
        {
            yield return Field(CrewRole.Navigator); var carrier = Enemy("EnemyMissileCarrier", new Vector3(0, 0, 200), 90); carrier.Spec = Object.Instantiate(carrier.Spec); carrier.Spec.SpotRange = 1; yield return Seconds(1); Station.Marks.Toggle(carrier.Id); SetMode(FireMode.Defend); yield return Seconds(4); Assert.Less(Turret.Ammo.Count(AmmoType.MachineGun), 1500);
        }

        [UnityTest] public IEnumerator Front_stays_towards_the_cannon_not_the_machine_gun()
        {
            yield return Field(CrewRole.Gunner); Crew.ReportIncomingShot(5, new Vector3(-100, 1, 0)); for (var i = 0; i < 4; i++) { Crew.ReportIncomingShot(6, new Vector3(100, 1, 0), true); yield return Seconds(1); }
            Assert.AreEqual(5, Crew.ThreatId); Assert.Less(Vector3.Angle(Tank.transform.forward, Vector3.left), 20); for (var i = 0; i < 16; i++) { Crew.ReportIncomingShot(6, new Vector3(100, 1, 0), true); yield return Seconds(1); } Assert.AreEqual(6, Crew.ThreatId, "nobody else shoots any more");
        }

        [UnityTest] public IEnumerator Disabled_optics_are_worse_than_damaged_ones_at_the_gun()
        {
            Ground(); yield return PlayerOnly(CrewRole.Gunner); var hud = Station.GetComponent<Hud>(); var said = new List<string>(); Station.Announced += said.Add; Health.Parts.Damage(VehiclePart.Optics, 1); yield return Tap(Mouse.rightButton); yield return Frame(); var damaged = hud.NoiseStrength; Assert.Greater(damaged, 0);
            Health.Parts.Damage(VehiclePart.Optics, 1); yield return Frame(); Assert.IsTrue(hud.NoiseVisible); Assert.Greater(hud.NoiseStrength, damaged); CollectionAssert.AreEqual(new[] { "Optika je vyřazená, při přiblížení je obraz silně rušený" }, said);
        }

        [UnityTest] public IEnumerator Lost_ammunition_is_mentioned_every_time()
        {
            Ground(); yield return PlayerOnly(CrewRole.Driver); Time.timeScale = 10; /* a slow picture must not skip the six seconds of a message */ var hud = Station.GetComponent<Hud>(); for (var i = 0; i < 3; i++) { ShootAt(Tank, new Vector3(0, 1.95f, -20), new Vector3(0, 1.95f, -1.8f)); yield return Seconds(.3f); yield return Frame(); StringAssert.EndsWith("část munice zničena", hud.HitText); }
        }

        [UnityTest] public IEnumerator Stuck_turret_gives_advice_that_works()
        {
            Ground(); yield return Player(CrewRole.Navigator); Station.Orders.ToggleHold(); var health = Station.GetComponent<VehicleHealth>(); var hud = Station.GetComponent<Hud>(); health.Parts.Damage(VehiclePart.TurretDrive, 2); Target(new Vector3(100, 0, 0), aims: true); yield return Seconds(2); yield return Frame(); Assert.AreEqual("Věž se otáčí jen ručně, R ji opraví", hud.GunnerText);
            health.Parts.Damage(VehiclePart.LeftTrack, 2); yield return Seconds(.1f); yield return Frame(); Assert.AreEqual("Věž se otáčí jen ručně, R ji opraví", hud.GunnerText); health.Kits = 0; yield return Seconds(.1f); yield return Frame(); Assert.AreEqual("Věž se otáčí jen ručně, chybí opravná sada", hud.GunnerText);
        }

        [UnityTest] public IEnumerator Nearest_thing_on_a_line_is_found_however_many_stand_behind_it()
        {
            for (var i = 0; i < 39; i++) Box("Wall", new Vector3(0, 2, 400 - i * 10), new Vector3(4, 4, 1)); Box("Vehicle", new Vector3(0, 2, 10), new Vector3(4, 4, 1)).AddComponent<Rigidbody>().isKinematic = true; // the engine goes through standing things first
            yield return new WaitForFixedUpdate(); Physics.SyncTransforms();
            Assert.IsTrue(Ballistics.Raycast(new Vector3(0, 2, 0), Vector3.forward, 2000, null, out var hit)); Assert.AreEqual(9.5f, hit.distance, .01f); Assert.IsTrue(Ballistics.LandBetween(new Vector3(0, 2, 0), new Vector3(0, 2, 500), Track(new GameObject("Nobody")).transform));
        }

        [UnityTest] public IEnumerator Mended_tank_keeps_the_orders_for_ammunition()
        {
            Ground(); yield return PlayerOnly(CrewRole.Gunner); Turret.Ammo.SetPermission(AmmoType.Heat, CrewUse.Yes); Turret.Ammo.SetPermission(AmmoType.HighExplosive, CrewUse.No); Turret.Ammo.Select(AmmoType.Heat); var full = Turret.Ammo.Count(AmmoType.Heat); Turret.Ammo.TryUse(AmmoType.Heat);
            Health.Equip(Health.Build); Assert.AreEqual(full, Turret.Ammo.Count(AmmoType.Heat), "new shells"); Assert.AreEqual(CrewUse.Yes, Turret.Ammo.Permission(AmmoType.Heat)); Assert.AreEqual(CrewUse.No, Turret.Ammo.Permission(AmmoType.HighExplosive)); Assert.AreEqual(AmmoType.Heat, Turret.Ammo.Loaded);
        }

        [UnityTest] public IEnumerator Site_put_on_the_map_later_is_driven_around()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(300, 1, 300)); BuildNavMesh(); Assert.IsFalse(UnityEngine.AI.NavMesh.Raycast(Vector3.zero, new Vector3(0, 0, 90), out _, UnityEngine.AI.NavMesh.AllAreas));
            var site = Enemy("EnemyLauncher", new Vector3(0, 0, 40)); site.Passive = true; yield return Seconds(2); yield return Frame(); Assert.IsTrue(UnityEngine.AI.NavMesh.Raycast(Vector3.zero, new Vector3(0, 0, 90), out _, UnityEngine.AI.NavMesh.AllAreas), "no straight way through the site");
        }

        [UnityTest] public IEnumerator Route_goes_around_a_wreck_and_the_map_shows_it()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(300, 1, 300)); BuildNavMesh(); yield return PlayerOnly(CrewRole.Navigator); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 40), 90); yield return Seconds(1); for (var i = 0; i < 4; i++) { ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return Seconds(.3f); }
            Assert.IsFalse(enemy.Alive); yield return Seconds(1); yield return Frame(); Assert.AreEqual(1, BattleRegistry.Active.Wrecks.Count); var bumps = enemy.gameObject.AddComponent<TouchCounter>(); Assert.IsTrue(Station.GetComponent<AutoDriver>().TryAddWaypoint(new Vector3(0, 0, 90)));
            yield return Until(() => Station.Orders.Kind == DriveOrderKind.None, 60, "end of the route"); Assert.AreEqual(OrderEndReason.Completed, Station.Orders.LastEnd); Assert.AreEqual(0, bumps.Touches);
        }
    }
}
