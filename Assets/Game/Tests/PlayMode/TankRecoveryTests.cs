using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class TankRecoveryTests : CombatTest
    {
        [UnityTest] public IEnumerator Overturned_tank_is_put_back_on_its_tracks()
        {
            Ground(); yield return Player(CrewRole.Driver); yield return Seconds(2);
            Tank.transform.SetPositionAndRotation(new Vector3(0, 3, 10), Quaternion.Euler(0, 0, 180)); yield return Seconds(10);
            Assert.Greater(Tank.transform.up.y, .95f); Assert.IsTrue(Tank.Stationary); Assert.AreEqual(14, Tank.GroundedWheels);
        }

        [UnityTest] public IEnumerator Tank_fallen_off_the_world_returns()
        {
            Ground(); yield return Player(CrewRole.Driver); yield return Seconds(2); string said = null; Station.Announced += text => said = text;
            Tank.transform.position = new Vector3(0, -60, 0); yield return Seconds(4);
            Assert.Less(Flat(Tank.transform.position, Vector3.zero), 2); Assert.AreEqual("Tank byl vyproštěn", said);
        }
    }
}
