using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class ConditionTests : PlayTest
    {
        [UnityTest] public IEnumerator Restored_tank_has_the_same_damage_and_ammunition()
        {
            Ground(); var old = SpawnTank(); var health = old.GetComponent<VehicleHealth>(); yield return Seconds(.5f); health.Parts.Damage(VehiclePart.LeftTrack, 2); health.Parts.RepairToDamaged(VehiclePart.LeftTrack); health.Parts.Damage(VehiclePart.Cannon, 1);
            for (var i = 0; i < 4; i++) health.OnHit(new HitInfo { Point = old.transform.TransformPoint(0, 1.3f, 3.5f), Normal = old.transform.forward, Direction = -old.transform.forward, Shot = new Shot { PenetrationMm = 10 } }); old.GetComponent<TankTurret>().Ammo.TryUse(AmmoType.Heat);
            var condition = health.Capture(); Assert.IsTrue(condition.NeedsRepair);
            var tank = SpawnTank(new Vector3(20, 0, -500)); var restored = tank.GetComponent<VehicleHealth>(); restored.Restore(condition); Assert.AreEqual(PartStatus.Damaged, restored.Parts[VehiclePart.LeftTrack]); Assert.AreEqual(PartStatus.Damaged, restored.Parts[VehiclePart.Cannon]);
            Assert.AreEqual(.8f, restored.Armor.Condition(ArmorZone.HullFront), .01f); Assert.AreEqual(7, tank.GetComponent<TankTurret>().Ammo.Count(AmmoType.Heat)); tank.Input = new DriveInput { Throttle = 1 }; yield return Seconds(8); Assert.AreEqual(55 * .75f / 2, tank.SpeedKmh, 1.5f);
            restored.OnHit(new HitInfo { Point = tank.transform.TransformPoint(0, 1.3f, 3.5f), Normal = tank.transform.forward, Direction = -tank.transform.forward, Shot = new Shot { PenetrationMm = 10 } }); Assert.AreEqual(.8f, condition.Zones[0], .01f, "the record is a copy");
        }
    }
}
