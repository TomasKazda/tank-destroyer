using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class FollowTests : CombatTest
    {
        DriveOrders Orders => Station.Orders;
        TankCrew Crew => Station.GetComponent<TankCrew>();
        float Gap(RangeTarget t) => Flat(Tank.transform.position, t.transform.position);

        IEnumerator Field(CrewRole role = CrewRole.Navigator)
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(500, 1, 500)); BuildNavMesh();
            yield return Player(role); SetMode(FireMode.HoldFire);
        }

        [UnityTest] public IEnumerator Follow_keeps_distance()
        {
            yield return Field(); var target = Target(new Vector3(0, 0, 100)); target.SpeedKmh = 15;
            target.Path = new[] { new Vector3(0, 0, 100), new Vector3(150, 0, 100), new Vector3(150, 0, -100), new Vector3(-100, 0, -100) };
            yield return Seconds(.5f); Station.Marks.Toggle(target.Id); Crew.ToggleFollow();
            yield return Seconds(40);
            for (var i = 0; i < 10; i++) { Assert.That(Gap(target), Is.InRange(40f, 80f)); yield return Seconds(1); }
        }

        [UnityTest] public IEnumerator Stands_still_near_a_standing_target()
        {
            yield return Field(); var target = Target(new Vector3(0, 0, 120)); yield return Seconds(.5f);
            Station.Marks.Toggle(target.Id); Crew.ToggleFollow(); yield return Seconds(20);
            Assert.IsTrue(Tank.Stationary); Assert.That(Gap(target), Is.InRange(40f, 80f)); Assert.AreEqual(DriveOrderKind.Follow, Orders.Kind);
        }

        [UnityTest] public IEnumerator Follow_without_mark_does_nothing_and_reports()
        {
            yield return Field(); string said = null; Station.Announced += text => said = text;
            Crew.ToggleFollow(); yield return null;
            Assert.AreEqual(DriveOrderKind.None, Orders.Kind); Assert.AreEqual("Nejdřív označ cíl", said);
        }

        [UnityTest] public IEnumerator Second_press_cancels_follow()
        {
            yield return Field(); var target = Target(new Vector3(0, 0, 120)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id);
            Crew.ToggleFollow(); Assert.AreEqual(target.Id, Orders.FollowTargetId);
            Crew.ToggleFollow(); Assert.AreEqual(OrderEndReason.Cancelled, Orders.LastEnd);
        }

        [UnityTest] public IEnumerator Removed_target_ends_follow_without_exception()
        {
            yield return Field(); var target = Target(new Vector3(0, 0, 150)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); Crew.ToggleFollow();
            yield return Seconds(2); Object.Destroy(target.gameObject); yield return Seconds(4);
            Assert.AreEqual(OrderEndReason.TargetDestroyed, Orders.LastEnd); Assert.IsTrue(Tank.Stationary); Assert.IsNull(Station.Marks.Last);
        }

        [UnityTest] public IEnumerator Lost_target_drives_to_last_seen_point_and_stops()
        {
            yield return Field(); var target = Target(new Vector3(0, 0, 90)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); Crew.ToggleFollow();
            yield return Seconds(3); target.transform.position = new Vector3(0, -50, 90);
            yield return Until(() => Orders.LastEnd == OrderEndReason.TargetLost, 40, "arrival at the last seen place");
            Assert.Less(Flat(Tank.transform.position, new Vector3(0, 0, 90)), 6); yield return Seconds(2); Assert.IsTrue(Tank.Stationary);
        }

        [UnityTest] public IEnumerator Unmarking_ends_follow()
        {
            yield return Field(); var target = Target(new Vector3(0, 0, 150)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); Crew.ToggleFollow();
            yield return Seconds(1); Station.Marks.Toggle(target.Id);
            Assert.AreEqual(OrderEndReason.Unmarked, Orders.LastEnd); Assert.AreEqual(DriveOrderKind.None, Orders.Kind);
        }
    }
}
