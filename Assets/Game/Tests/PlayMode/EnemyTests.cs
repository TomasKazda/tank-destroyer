using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class EnemyTests : EnemyTest
    {
        [UnityTest] public IEnumerator Enemy_tank_drives_patrol_aims_and_hits_standing_player()
        {
            yield return Field(); var hits = new List<HitReport>(); Health.WasHit += hits.Add; var wall = Box("Wall", new Vector3(0, 2, 150), new Vector3(60, 4, 1));
            var enemy = Enemy("EnemyTank", new Vector3(0, 0, 200), 90, new Vector3(60, 0, 200), new Vector3(-60, 0, 200)); yield return Seconds(1); Assert.AreEqual(EnemyState.Patrol, enemy.State);
            yield return Until(() => enemy.State == EnemyState.Aim, 20, "seeing the player"); var seenAt = Time.fixedTime; Assert.Greater(Mathf.Abs(enemy.transform.position.x), 5); Assert.IsTrue(enemy.AimingAtPlayer);
            yield return Until(() => hits.Count > 0, 25, "hit"); Assert.Greater(Time.fixedTime - seenAt, 3); Assert.IsTrue(Crew.HasFiredAtUs(enemy.Id)); Assert.AreEqual(enemy.Id, hits[0].ShooterId);
            yield return Seconds(2); Assert.Less(Vector3.Angle(enemy.transform.forward, Tank.transform.position - enemy.transform.position), 15, "front towards the player");
        }

        [UnityTest] public IEnumerator Hull_turns_only_after_a_while_so_the_side_can_be_hit()
        {
            yield return Field(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 150)); yield return Seconds(1); float Off() => Vector3.Angle(enemy.transform.forward, Vector3.ProjectOnPlane(Tank.transform.position - enemy.transform.position, Vector3.up)); Assert.Less(Off(), 5);
            var body = Tank.GetComponent<Rigidbody>(); void Move(float deg) { body.position = Tank.transform.position = enemy.transform.position + Quaternion.Euler(0, deg, 0) * Vector3.back * 150; } var gun = enemy.GetComponent<TankTurret>();
            Move(20); yield return Seconds(6); Assert.AreEqual(20, Off(), 4, "small changes are left to the turret"); Assert.Less(gun.AimErrorDeg, 3); Move(60); yield return Seconds(1.5f); Assert.Greater(Off(), 50, "not at once"); yield return Seconds(6); Assert.Less(Off(), 10);
        }

        [UnityTest] public IEnumerator Hull_brings_the_gun_at_once_when_the_turret_is_stuck()
        {
            yield return Field(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 150)); yield return Seconds(1); enemy.Health.Parts.Damage(VehiclePart.TurretDrive, 2); var body = Tank.GetComponent<Rigidbody>(); body.position = Tank.transform.position = enemy.transform.position + Quaternion.Euler(0, 25, 0) * Vector3.back * 150;
            yield return Seconds(4); Assert.Less(enemy.GetComponent<TankTurret>().AimErrorDeg, 1);
        }

        [UnityTest] public IEnumerator Player_out_of_sight_is_searched_for_and_forgotten()
        {
            yield return Field(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 200)); yield return Until(() => enemy.State == EnemyState.Aim, 5, "seeing"); enemy.GetComponent<TankTurret>().CannonWorks = true;
            Box("Wall", new Vector3(0, 3, 20), new Vector3(400, 6, 1)); yield return Seconds(1); Assert.AreEqual(EnemyState.Search, enemy.State); yield return Seconds(8); Assert.Less(enemy.transform.position.z, 190, "goes to look");
            yield return Until(() => enemy.State == EnemyState.Patrol, 12, "gives up");
        }

        [UnityTest] public IEnumerator Same_rules_for_both_sides()
        {
            yield return Field(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 900)); yield return Seconds(2); Visibility a = Station.GetComponent<VehicleSignature>().Current, b = enemy.Visibility;
            Assert.AreEqual(Detection.Range(600, a), Detection.Range(600, b), .1f); enemy.GetComponent<VehicleHealth>().Build.Camouflage = Health.Build.Camouflage = true;
            Assert.AreEqual(Detection.Range(600, Station.GetComponent<VehicleSignature>().Current), Detection.Range(600, enemy.Visibility), .1f);
        }

        [UnityTest] public IEnumerator Four_penetrations_put_the_enemy_out()
        {
            yield return Field(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 600)); yield return Seconds(1); var id = enemy.Id; Station.Marks.Toggle(id);
            for (var i = 0; i < 4; i++) { Assert.IsTrue(enemy.Alive); ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return Seconds(.3f); }
            Assert.IsFalse(enemy.Alive); Assert.AreEqual(EnemyState.Out, enemy.State); Assert.IsNull(BattleRegistry.Active.Find(id)); Assert.IsFalse(Station.Marks.IsMarked(id)); Assert.IsTrue(enemy.gameObject.activeInHierarchy, "the wreck stays");
            yield return Seconds(3); Assert.IsTrue(enemy.GetComponent<TankChassis>().Stationary); ShootAt(enemy, new Vector3(20, 1.3f, 3), new Vector3(1.8f, 1.3f, 3)); yield return Seconds(.3f);
        }

        [UnityTest] public IEnumerator Ammo_rack_hit_destroys_enemy()
        { yield return Field(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 600)); yield return Seconds(1); ShootAt(enemy, new Vector3(0, 1.95f, -20), new Vector3(0, 1.95f, -1.8f)); yield return Seconds(.3f); Assert.IsFalse(enemy.Alive); }

        [UnityTest] public IEnumerator Enemy_without_a_gun_retreats_and_without_tracks_fights_on()
        {
            yield return Field(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 200)); yield return Seconds(1); enemy.Health.Parts.Damage(VehiclePart.LeftTrack, 2); var hits = 0; Health.WasHit += _ => hits++;
            yield return Until(() => hits > 0, 25, "shot from an immobile tank"); Object.Destroy(enemy.gameObject); yield return null;
            enemy = Enemy("EnemyTank", new Vector3(0, 0, 200)); yield return Seconds(1); enemy.Health.Parts.Damage(VehiclePart.Cannon, 2); yield return Seconds(12); Assert.AreEqual(EnemyState.Retreat, enemy.State); Assert.Greater(enemy.transform.position.z, 220);
            enemy.Health.Parts.Damage(VehiclePart.Engine, 2); yield return Seconds(.1f); Assert.IsFalse(enemy.Alive);
        }

        [UnityTest] public IEnumerator Launcher_dies_after_2_he_or_4_ap([Values(AmmoType.HighExplosive, AmmoType.ArmorPiercing, AmmoType.Heat)] AmmoType ammo)
        {
            yield return Field(); var site = Enemy("EnemyLauncher", new Vector3(0, 0, 780)); yield return Seconds(1); Assert.AreEqual(TargetKind.Structure, site.Kind); var needed = ammo == AmmoType.HighExplosive ? 2 : ammo == AmmoType.Heat ? 3 : 4;
            for (var i = 0; i < needed; i++) { Assert.IsTrue(site.Alive, $"before hit {i + 1}"); ShootAt(site, new Vector3(0, .6f, -20), new Vector3(0, .6f, 0), ammo); yield return Seconds(.2f); }
            Assert.IsFalse(site.Alive);
        }

        [UnityTest] public IEnumerator Machine_gun_can_finish_a_scout_but_not_a_tank()
        {
            yield return Field(); var scout = Enemy("EnemyScout", new Vector3(0, 0, 700)); var tank = Enemy("EnemyTank", new Vector3(30, 0, 700)); yield return Seconds(1);
            for (var i = 0; i < 40; i++) foreach (var e in new[] { scout, tank })
            {
                var side = e.transform.TransformPoint(5, .9f, .5f); if (!e.Alive || !Ballistics.Raycast(side, -e.transform.right, 8, null, out var hit)) continue;
                Ballistics.Report(hit, -e.transform.right, new Shot { Ammo = AmmoType.MachineGun, PenetrationMm = 12 }, 0);
            }
            yield return Seconds(.1f); Assert.IsFalse(scout.Alive); Assert.IsTrue(tank.Alive); Assert.AreEqual(0, tank.Health.Penetrations);
        }

        [UnityTest] public IEnumerator Scout_tells_others_and_keeps_its_distance()
        {
            yield return Field(); Box("Wall", new Vector3(-150, 3, 150), new Vector3(200, 6, 1), Quaternion.Euler(0, -45, 0)); var tank = Enemy("EnemyTank", new Vector3(-250, 0, 250)); yield return Seconds(2); Assert.AreEqual(EnemyState.Patrol, tank.State);
            var scout = Enemy("EnemyScout", new Vector3(150, 0, 150), 225); yield return Seconds(2); Assert.AreEqual(EnemyState.Search, tank.State); Assert.IsFalse(tank.SeesPlayer);
            float near = 1000, far = 0; yield return Seconds(10); for (var i = 0; i < 20; i++) { yield return Seconds(1); var d = Flat(scout.transform.position, Tank.transform.position); near = Mathf.Min(near, d); far = Mathf.Max(far, d); }
            Assert.Greater(near, 150); Assert.Less(far, 350);
        }

        [UnityTest] public IEnumerator Enemies_do_not_shoot_each_other_through()
        {
            yield return Field(); var front = Enemy("EnemyTank", new Vector3(0, 0, 150)); front.Health.Parts.Damage(VehiclePart.LeftTrack, 2); var back = Enemy("EnemyTank", new Vector3(0, 0, 170)); back.Health.Parts.Damage(VehiclePart.LeftTrack, 2);
            var friendly = 0; front.Health.WasHit += _ => friendly++; back.Health.WasHit += _ => friendly++; yield return Seconds(25); Assert.AreEqual(0, friendly); Assert.AreEqual(30, back.GetComponent<TankTurret>().Ammo.Count(AmmoType.ArmorPiercing), "never fired");
        }

        [UnityTest] public IEnumerator Destroying_an_enemy_object_leaves_no_errors()
        { yield return Field(); var enemy = Enemy("EnemyMissileCarrier", new Vector3(0, 0, 300)); yield return Until(() => Missile.InFlight.Count > 0, 20, "missile"); Object.Destroy(enemy.gameObject); yield return Seconds(15); Assert.AreEqual(0, Missile.InFlight.Count); }

        [UnityTest] public IEnumerator Every_enemy_stands_level_on_its_wheels()
        {
            yield return Field(); var i = 0; foreach (var name in new[] { "EnemyTank", "EnemyScout", "EnemyMissileCarrier", "EnemyLauncher" })
            { var e = Enemy(name, new Vector3(i++ * 20, 0, -790)); yield return Seconds(2); Assert.Greater(e.transform.up.y, .999f, name); Assert.AreEqual(0, e.transform.position.y, .1f, name); Assert.IsTrue(e.Alive); }
        }
    }
}
