using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>Small things put off in stage 3.</summary>
    public class LeftoverTests : EnemyTest
    {
        [UnityTest] public IEnumerator Unreachable_goal_stays_unreachable()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(100, 1, 100)); Box("Island", new Vector3(200, -.5f, 0), new Vector3(60, 1, 60)); BuildNavMesh(); var tank = SpawnTank(); yield return Seconds(.5f); var path = new PathDriver(tank);
            for (var i = 0; i < 40; i++) { Assert.IsFalse(path.TryDrive(new Vector3(200, 0, 0), true, 40, out var drive), $"step {i}"); Assert.AreEqual(0, drive.Throttle); yield return new WaitForFixedUpdate(); }
        }

        [UnityTest] public IEnumerator Cornered_enemy_finds_another_way_out()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(300, 1, 300)); BuildNavMesh(); yield return PlayerOnly(CrewRole.Driver); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 130)); yield return Seconds(1); enemy.Health.Parts.Damage(VehiclePart.Cannon, 2); yield return Seconds(20);
            Assert.AreEqual(EnemyState.Retreat, enemy.State); Assert.Greater(Flat(enemy.transform.position, new Vector3(0, 0, 130)), 30);
        }

        [UnityTest] public IEnumerator Machine_gun_never_destroys_a_launcher()
        { yield return Field(); var site = Enemy("EnemyLauncher", new Vector3(0, 0, 700)); yield return Seconds(.5f); for (var i = 0; i < 2000; i++) site.Health.OnHit(new HitInfo { Shot = new Shot { Ammo = AmmoType.MachineGun, PenetrationMm = 12 } }); yield return Seconds(.1f); Assert.IsTrue(site.Alive); Assert.AreEqual(0, site.Health.StructureDamage); }

        [UnityTest] public IEnumerator Empty_gun_is_not_called_loaded()
        { Ground(); yield return PlayerOnly(CrewRole.Driver); for (var i = 0; i < 20; i++) Turret.Ammo.Lose(.9f); yield return Seconds(1); yield return Frame(); StringAssert.Contains("Bez střel", Station.GetComponent<Hud>().Damage.Text); StringAssert.DoesNotContain("Nabito", Station.GetComponent<Hud>().Damage.Text); }

        [UnityTest] public IEnumerator Hull_stays_when_the_stuck_gun_may_not_or_cannot_fire()
        {
            yield return Field(CrewRole.Navigator); Health.Parts.Damage(VehiclePart.TurretDrive, 2); Target(new Vector3(100, 0, 0), aims: true); SetMode(FireMode.HoldFire); yield return Seconds(4); Assert.Less(Vector3.Angle(Vector3.forward, Tank.transform.forward), 2);
            SetMode(FireMode.Defend); Health.Parts.Damage(VehiclePart.Cannon, 2); yield return Seconds(4); Assert.Less(Vector3.Angle(Vector3.forward, Tank.transform.forward), 2);
        }
    }
}
