using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class HitCounter : MonoBehaviour, IHittable
    {
        public readonly List<HitInfo> Cannon = new();
        public int MachineGun;
        public void OnHit(in HitInfo hit) { if (hit.MachineGun) MachineGun++; else Cannon.Add(hit); }
    }

    public class TankTurretTests : PlayTest
    {
        TankTurret Gun(TankChassis tank, bool precise = true)
        {
            var turret = tank.GetComponent<TankTurret>();
            if (precise) turret.SpreadFactor = 0;
            return turret;
        }

        HitCounter Target(Vector3 center, Vector3 size) => Box("Target", center, size).AddComponent<HitCounter>();

        static IEnumerator Aim(TankTurret turret, Vector3 point)
        {
            turret.Input = new GunInput { AimPoint = point };
            yield return Until(() => turret.AimErrorDeg < .02f, 10, "gun on target");
        }

        static IEnumerator Shoot(TankTurret turret)
        {
            var input = turret.Input; input.FireCannon = true; turret.Input = input;
            yield return new WaitForFixedUpdate();
            input.FireCannon = false; turret.Input = input;
        }

        [UnityTest] public IEnumerator Hits_target_at_300_and_1000_m([Values(300f, 1000f)] float distance)
        {
            Ground(); var turret = Gun(SpawnTank());
            var point = new Vector3(0, 3, distance);
            var target = Target(point + Vector3.forward, new Vector3(6, 6, 2));
            yield return Seconds(2); yield return Aim(turret, point); yield return Shoot(turret); yield return Seconds(2);
            Assert.AreEqual(1, target.Cannon.Count);
            Assert.Less(Vector3.Distance(point, target.Cannon[0].Point), .5f);
        }

        [UnityTest] public IEnumerator Fast_projectile_does_not_tunnel_through_thin_wall()
        {
            Ground(); var turret = Gun(SpawnTank());
            var point = new Vector3(0, 2, 137);
            var wall = Target(point, new Vector3(6, 4, .1f)); var behind = Target(point + Vector3.forward * 5, new Vector3(6, 4, 2));
            yield return Seconds(2); yield return Aim(turret, point); yield return Shoot(turret); yield return Seconds(1);
            Assert.AreEqual(1, wall.Cannon.Count); Assert.AreEqual(0, behind.Cannon.Count);
        }

        [UnityTest] public IEnumerator Cannot_fire_before_reload()
        {
            Ground(); var turret = Gun(SpawnTank()); var shots = 0; turret.CannonFired += () => shots++;
            yield return Seconds(1);
            turret.Input = new GunInput { AimPoint = new Vector3(0, 2, 200), FireCannon = true };
            yield return Seconds(5); Assert.AreEqual(1, shots);
            yield return Seconds(1.1f); Assert.AreEqual(2, shots);
        }

        [UnityTest] public IEnumerator Delay_factor_2_doubles_reload()
        {
            Ground(); var turret = Gun(SpawnTank()); turret.DelayFactor = 2; var shots = 0; turret.CannonFired += () => shots++;
            yield return Seconds(1);
            turret.Input = new GunInput { AimPoint = new Vector3(0, 2, 200), FireCannon = true };
            yield return Seconds(11.5f); Assert.AreEqual(1, shots);
            yield return Seconds(.7f); Assert.AreEqual(2, shots);
        }

        [UnityTest] public IEnumerator Turret_turns_slower_with_engine_off()
        {
            Ground(); var tank = SpawnTank(engineOn: false); var turret = Gun(tank); yield return Seconds(1);
            turret.Input = new GunInput { AimPoint = new Vector3(300, 2, 0) };
            var start = turret.TurretYaw; yield return Seconds(1);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(start, turret.TurretYaw)), Is.InRange(8f, 9.5f));
            tank.Engine.Toggle(); start = turret.TurretYaw; yield return Seconds(1);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(start, turret.TurretYaw)), Is.InRange(34f, 37f));
        }

        [UnityTest] public IEnumerator Stays_on_target_while_hull_turns()
        {
            Ground(); var tank = SpawnTank(); var turret = Gun(tank); yield return Seconds(1);
            yield return Aim(turret, new Vector3(0, 2, 300));
            tank.Input = new DriveInput { Steer = .5f }; yield return Seconds(3);
            Assert.Less(turret.AimErrorDeg, 1.5f);
        }

        [UnityTest] public IEnumerator Cannot_shoot_through_a_wall_the_barrel_reaches_into([Values(1f, 12f)] float thickness)
        {
            Ground(); var turret = Gun(SpawnTank()); var wall = Target(new Vector3(0, 2, 4 + thickness / 2), new Vector3(10, 4, thickness));
            var behind = Target(new Vector3(0, 2, 40), new Vector3(10, 4, 1));
            yield return Seconds(1); turret.Input = new GunInput { AimPoint = new Vector3(0, 2, 100) }; yield return Seconds(3); yield return Shoot(turret); yield return Seconds(1);
            Assert.IsTrue(turret.BarrelBlocked); Assert.AreEqual(5, turret.ReloadRemaining, 1, "it did fire"); Assert.AreEqual(0, behind.Cannon.Count); Assert.AreEqual(0, wall.MachineGun);
        }

        [UnityTest] public IEnumerator Machine_gun_shows_a_tracer_to_the_point_of_impact()
        {
            Ground(); var turret = Gun(SpawnTank()); Target(new Vector3(0, 2, 60), new Vector3(8, 4, 1)); yield return Seconds(1);
            var line = turret.GetComponentInChildren<LineRenderer>(true); Assert.IsNotNull(line); Assert.IsFalse(line.enabled);
            yield return Aim(turret, new Vector3(0, 2, 59.5f)); var input = turret.Input; input.FireMachineGun = true; turret.Input = input;
            yield return Until(() => line.enabled, 1, "tracer"); Assert.AreEqual(59.5f, line.GetPosition(1).z, .5f);
            turret.Input = default; yield return Seconds(.3f); Assert.IsFalse(line.enabled);
        }

        [UnityTest] public IEnumerator Never_hits_own_tank()
        {
            Ground(); var tank = SpawnTank(); var own = tank.gameObject.AddComponent<HitCounter>(); var turret = Gun(tank);
            yield return Seconds(1);
            turret.Input = new GunInput { AimPoint = new Vector3(0, .5f, -8), FireCannon = true, FireMachineGun = true };
            yield return Seconds(14);
            Assert.AreEqual(0, own.Cannon.Count); Assert.AreEqual(0, own.MachineGun);
        }

        [UnityTest] public IEnumerator Machine_gun_fires_ten_rounds_a_second_within_range()
        {
            Ground(); var turret = Gun(SpawnTank());
            var near = Target(new Vector3(0, 2, 100), new Vector3(8, 4, 1));
            yield return Seconds(1); yield return Aim(turret, new Vector3(0, 2, 99.5f));
            var input = turret.Input; input.FireMachineGun = true; turret.Input = input;
            yield return Seconds(2); turret.Input = default;
            Assert.That(near.MachineGun, Is.InRange(18, 22));
        }

        [UnityTest] public IEnumerator Shell_carries_its_type_penetration_and_distance()
        {
            Ground(); var turret = Gun(SpawnTank()); var target = Target(new Vector3(0, 2, 501), new Vector3(6, 4, 2)); turret.SelectAmmo(AmmoType.Heat);
            yield return Seconds(7); yield return Aim(turret, new Vector3(0, 2, 500)); yield return Shoot(turret); yield return Seconds(1);
            var shot = target.Cannon[0].Shot; Assert.AreEqual(AmmoType.Heat, shot.Ammo); Assert.AreEqual(240, shot.PenetrationMm); Assert.AreEqual(500 - 6.5f, shot.Distance, 1);
            Assert.AreEqual(7, turret.Ammo.Count(AmmoType.Heat));
        }

        [UnityTest] public IEnumerator Changing_ammunition_reloads_the_gun()
        {
            Ground(); var turret = Gun(SpawnTank()); yield return Seconds(1); Assert.AreEqual(0, turret.ReloadRemaining); turret.SelectAmmo(AmmoType.ArmorPiercing); Assert.AreEqual(0, turret.ReloadRemaining);
            turret.SelectAmmo(AmmoType.HighExplosive); yield return new WaitForFixedUpdate(); Assert.AreEqual(6, turret.ReloadRemaining, .1f);
        }

        [UnityTest] public IEnumerator Nothing_flies_out_of_an_empty_gun()
        {
            Ground(); var turret = Gun(SpawnTank()); var target = Target(new Vector3(0, 2, 60), new Vector3(8, 4, 1)); var shots = 0; turret.CannonFired += () => shots++;
            for (var i = 0; i < 20; i++) turret.Ammo.Lose(.9f); yield return Seconds(1); yield return Aim(turret, new Vector3(0, 2, 59.5f));
            var input = turret.Input; input.FireCannon = input.FireMachineGun = true; turret.Input = input; yield return Seconds(2);
            Assert.AreEqual(0, shots); Assert.AreEqual(0, target.Cannon.Count); Assert.AreEqual(0, target.MachineGun);
        }

        [UnityTest] public IEnumerator Machine_gun_hits_the_aim_point_at_450_m()
        {
            Ground(); var turret = Gun(SpawnTank()); var wall = Target(new Vector3(0, 3, 451), new Vector3(8, 6, 2)); yield return Seconds(1); yield return Aim(turret, new Vector3(0, 3, 450));
            var line = turret.GetComponentInChildren<LineRenderer>(true); var input = turret.Input; input.FireMachineGun = true; turret.Input = input; yield return Seconds(.3f);
            Assert.Greater(wall.MachineGun, 0); Assert.AreEqual(3, line.GetPosition(1).y, .3f);
        }

        [UnityTest] public IEnumerator Shot_reports_who_fired()
        {
            Ground(); var turret = Gun(SpawnTank()); turret.OwnerId = 42;
            var target = Target(new Vector3(0, 2, 101), new Vector3(6, 4, 2));
            yield return Seconds(1); yield return Aim(turret, new Vector3(0, 2, 100)); yield return Shoot(turret); yield return Seconds(1);
            Assert.AreEqual(42, target.Cannon[0].ShooterId);
        }
    }
}
