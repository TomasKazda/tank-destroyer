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
    public class MissileTests : EnemyTest
    {
        readonly List<HitReport> _hits = new();

        IEnumerator Missiles(string enemy, Vector3 at, VehicleBuild build = null) { yield return Field(build: build); _hits.Clear(); Health.WasHit += _hits.Add; Launcher = Eyes(Enemy(enemy, at, Quaternion.LookRotation(-at).eulerAngles.y), 1200); }
        EnemyVehicle Launcher;

        /// <summary>One missile flying at the player from the given place, guided by nobody.</summary>
        static void Fly(Vector3 from, Vector3 to) => Missile.Launch(from, (to - from).normalized * 120, null, 77, new Shot { Ammo = AmmoType.Missile, PenetrationMm = 320 });

        [UnityTest] public IEnumerator Missile_follows_moving_player_while_launcher_sees_him()
        {
            yield return Missiles("EnemyLauncher", new Vector3(0, 0, 400)); yield return Until(() => Missile.InFlight.Count > 0, 25, "launch"); Tank.transform.rotation = Quaternion.Euler(0, 90, 0); Physics.SyncTransforms();
            var start = Tank.transform.position; Station.SwitchTo(CrewRole.Gunner); Station.Orders.LeaveDriverSeat(Vector3.right, 1); yield return Until(() => _hits.Count > 0, 10, "hit");
            Assert.AreEqual(AmmoType.Missile, _hits[0].Ammo); Assert.Greater(Vector3.Distance(start, Tank.transform.position), 5, "moved away from where the missile was aimed");
        }

        [UnityTest] public IEnumerator Missile_flies_straight_when_launcher_is_gone()
        {
            yield return Missiles("EnemyLauncher", new Vector3(0, 0, 500)); yield return Until(() => Missile.InFlight.Count > 0, 25, "launch"); var missile = Missile.InFlight[0]; yield return Seconds(.5f); Object.Destroy(Launcher.gameObject); yield return Seconds(.1f);
            var before = missile.transform.forward; Tank.transform.position += Vector3.right * 80; Physics.SyncTransforms(); yield return Seconds(1); Assert.Less(Vector3.Angle(before, missile.transform.forward), .1f);
            yield return Seconds(20); Assert.AreEqual(0, _hits.Count); Assert.AreEqual(0, Missile.InFlight.Count);
        }

        [UnityTest] public IEnumerator Missile_can_be_dodged_behind_a_wall()
        {
            yield return Missiles("EnemyLauncher", new Vector3(0, 0, 500)); yield return Until(() => Missile.InFlight.Count > 0, 25, "launch"); yield return Seconds(1);
            Box("Wall", new Vector3(0, 3, 20), new Vector3(60, 6, 1)); yield return Seconds(8); Assert.AreEqual(0, _hits.Count); Assert.AreEqual(0, Missile.InFlight.Count);
        }

        [UnityTest] public IEnumerator Aps_shoots_down_missile_and_runs_out()
        {
            yield return Field(build: new VehicleBuild { Aps = true }); _hits.Clear(); Health.WasHit += _hits.Add; var aps = Station.GetComponent<ActiveProtection>(); Assert.AreEqual(3, aps.Charges); var said = new List<string>(); Station.Announced += said.Add;
            for (var i = 0; i < 4; i++) { Assert.AreEqual(0, _hits.Count); Fly(new Vector3(0, 2, 200), Tank.transform.position + Vector3.up); yield return Seconds(3); }
            Assert.AreEqual(1, _hits.Count); Assert.AreEqual(0, aps.Charges); CollectionAssert.Contains(said, "Raketa sestřelena, zbývající náboje: 2");
        }

        [UnityTest] public IEnumerator Aps_ignores_shells_and_needs_to_work()
        {
            yield return Field(build: new VehicleBuild { Aps = true }); _hits.Clear(); Health.WasHit += _hits.Add; var aps = Station.GetComponent<ActiveProtection>(); ShootAt(Tank, new Vector3(0, 1.3f, 100), new Vector3(0, 1.3f, 3)); yield return Seconds(1); Assert.AreEqual(1, _hits.Count); Assert.AreEqual(3, aps.Charges);
            Health.Parts.Damage(VehiclePart.Aps, 2); Fly(new Vector3(0, 2, 200), Tank.transform.position + Vector3.up); yield return Seconds(3); Assert.AreEqual(2, _hits.Count); Assert.AreEqual(3, aps.Charges);
        }

        [UnityTest] public IEnumerator Tank_without_aps_has_no_charges() { yield return Field(); Assert.AreEqual(0, Station.GetComponent<ActiveProtection>().Charges); Fly(new Vector3(0, 2, 100), Tank.transform.position + Vector3.up); _hits.Clear(); Health.WasHit += _hits.Add; yield return Seconds(2); Assert.AreEqual(1, _hits.Count); }

        [UnityTest] public IEnumerator Missile_warning_tells_only_the_direction()
        {
            yield return Field(); var said = new List<string>(); Station.Announced += said.Add; var reports = 0; Station.GetComponent<AutoNavigator>().Report += _ => reports++;
            var site = Enemy("EnemyLauncher", new Vector3(545, 0, 0), 270); site.Spec = Object.Instantiate(site.Spec); site.Spec.SpotRange = 1200; yield return Until(() => Missile.InFlight.Count > 0, 25, "launch"); yield return Seconds(.5f);
            CollectionAssert.AreEqual(new[] { "Raketa zprava" }, said); Assert.AreEqual(0, reports); Assert.IsFalse(Station.GetComponent<AutoNavigator>().IsSpotted(site.Id));
        }

        [UnityTest] public IEnumerator Launchers_carry_eight_missiles_and_an_empty_carrier_leaves()
        {
            yield return Field(); var carrier = Enemy("EnemyMissileCarrier", new Vector3(0, 0, 300)); var site = Enemy("EnemyLauncher", new Vector3(100, 0, 700)); var rack = carrier.GetComponent<TankTurret>().Ammo; Assert.AreEqual(8, rack.Count(AmmoType.Missile)); Assert.AreEqual(8, site.GetComponent<TankTurret>().Ammo.Count(AmmoType.Missile));
            yield return Seconds(1); while (rack.TryUse(AmmoType.Missile)) { } yield return Seconds(10); Assert.AreEqual(EnemyState.Retreat, carrier.State); Assert.Greater(carrier.transform.position.z, 320);
            while (site.GetComponent<TankTurret>().Ammo.TryUse(AmmoType.Missile)) { } yield return Seconds(1); Assert.IsTrue(site.Alive, "an empty site still has to be destroyed");
        }

        [UnityTest] public IEnumerator Missile_carrier_changes_its_place_after_two_missiles()
        {
            yield return Field(build: new VehicleBuild { Aps = true }); var posts = new[] { new Vector3(0, 0, 300), new Vector3(80, 0, 300) }; var carrier = Enemy("EnemyMissileCarrier", posts[0], 180, posts);
            var launched = 0; carrier.GetComponent<TankTurret>().CannonFired += () => launched++; yield return Until(() => launched == 2, 40, "two missiles"); Assert.Less(Flat(carrier.transform.position, posts[0]), 6);
            yield return Until(() => Flat(carrier.transform.position, posts[1]) < 8, 40, "the other place");
        }
    }
}
