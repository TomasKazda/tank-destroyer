using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class AutoGunnerTests : CombatTest
    {
        [UnityTest] public IEnumerator Defend_shoots_only_threats()
        {
            Ground(); var harmless = Target(new Vector3(-60, 0, 120)); var shooter = Target(new Vector3(60, 0, 120), shoots: true);
            yield return Player(CrewRole.Driver);
            yield return Until(() => shooter.CannonHits > 0, 30, "answer to the shooter");
            Assert.AreEqual(0, harmless.CannonHits);
        }

        [UnityTest] public IEnumerator Does_not_fire_through_wall()
        {
            Ground(); var target = Target(new Vector3(0, 0, 100)); yield return Player(CrewRole.Driver);
            Station.Marks.Toggle(target.Id);
            Box("Wall", new Vector3(0, 1.02f, 20), new Vector3(30, 2.04f, .5f)); // the periscope looks over it, the gun does not
            var shots = 0; Turret.CannonFired += () => shots++;
            yield return Seconds(15); Assert.AreEqual(0, shots); Assert.IsTrue(Station.GetComponent<AutoNavigator>().IsSpotted(target.Id));
            Assert.AreEqual(target.Id, Gunner.CurrentTarget);
        }

        [UnityTest] public IEnumerator Level_1_reload_takes_12_s()
        {
            Ground(); var target = Target(new Vector3(0, 0, 100)); yield return Player(CrewRole.Driver); Station.Marks.Toggle(target.Id);
            float first = 0, second = 0;
            Turret.CannonFired += () => { if (first == 0) first = Time.fixedTime; else if (second == 0) second = Time.fixedTime; };
            yield return Until(() => second > 0, 40, "two shots"); Assert.AreEqual(12, second - first, .2f);
        }

        [UnityTest] public IEnumerator Hits_moving_target_at_200_m()
        {
            Ground(); var target = Target(new Vector3(-60, 0, 200)); target.SpeedKmh = 20;
            target.Path = new[] { new Vector3(-60, 0, 200), new Vector3(60, 0, 200) };
            yield return Player(CrewRole.Driver); Station.Marks.Toggle(target.Id);
            var shots = 0; Turret.CannonFired += () => shots++;
            yield return Until(() => shots == 5, 80, "five shots"); yield return Seconds(1);
            Assert.GreaterOrEqual(target.CannonHits, 1);
        }

        [UnityTest] public IEnumerator Player_gunner_is_never_overridden()
        {
            Ground(); var shooter = Target(new Vector3(60, 0, 120), shoots: true); yield return Player(CrewRole.Gunner);
            Station.Marks.Toggle(shooter.Id); var shots = 0; Turret.CannonFired += () => shots++;
            yield return Seconds(15);
            Assert.AreEqual(0, shots); // the crew driver may turn the hull, the gun must keep pointing where the player looks
            Assert.Less(Vector3.Angle(Vector3.forward, Station.GetComponent<TankSockets>().Gun.forward), 1); Assert.AreEqual(1, Turret.DelayFactor);
        }

        [UnityTest] public IEnumerator Free_fire_attacks_harmless_target_and_hold_fire_does_not()
        {
            Ground(); var target = Target(new Vector3(20, 0, 120)); yield return Player(CrewRole.Driver);
            SetMode(FireMode.HoldFire); yield return Seconds(8); Assert.AreEqual(0, target.CannonHits);
            SetMode(FireMode.FreeFire); yield return Until(() => target.CannonHits > 0, 20, "free fire");
        }

        [UnityTest] public IEnumerator Destroyed_target_loses_its_mark_and_gunner_stops()
        {
            Ground(); var target = Target(new Vector3(0, 0, 100), hitPoints: 1); var id = target.Id; yield return Player(CrewRole.Driver);
            Station.Marks.Toggle(id); yield return Until(() => !target.Alive, 20, "kill"); yield return Seconds(1);
            Assert.IsFalse(Station.Marks.IsMarked(id)); Assert.IsNull(Gunner.CurrentTarget);
        }

        [UnityTest] public IEnumerator Range_target_comes_back_when_told_to()
        {
            Ground(); var target = Target(new Vector3(0, 0, 100), hitPoints: 1); target.RespawnSeconds = 5; yield return null;
            target.OnHit(default); Assert.IsFalse(target.Alive); Assert.IsNull(BattleRegistry.Active.Find(target.Id));
            yield return Seconds(5.5f); Assert.IsTrue(target.Alive); Assert.IsNotNull(BattleRegistry.Active.Find(target.Id));
        }

        [UnityTest] public IEnumerator Crew_warns_once_when_shot_at_with_a_stopped_engine()
        {
            Ground(); yield return Player(CrewRole.Driver); var crew = Station.GetComponent<TankCrew>(); var said = new System.Collections.Generic.List<string>();
            Station.Announced += said.Add; crew.ReportIncomingShot(7, Vector3.forward * 100); Assert.IsEmpty(said);
            yield return Seconds(6); Tank.Engine.Toggle(); crew.ReportIncomingShot(7, Vector3.forward * 100); crew.ReportIncomingShot(7, Vector3.forward * 100);
            CollectionAssert.AreEqual(new[] { "Pod palbou, motor stojí" }, said);
        }

        [UnityTest] public IEnumerator Shooter_counts_as_a_threat_for_ten_seconds()
        {
            Ground(); var target = Target(new Vector3(0, 0, 100)); yield return Player(CrewRole.Gunner);
            var crew = Station.GetComponent<TankCrew>(); crew.ReportIncomingShot(target.Id, target.transform.position);
            yield return Seconds(9); Assert.IsTrue(crew.HasFiredAtUs(target.Id));
            yield return Seconds(2); Assert.IsFalse(crew.HasFiredAtUs(target.Id));
        }
    }
}
