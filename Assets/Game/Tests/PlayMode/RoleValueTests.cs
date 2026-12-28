using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>What the player gains by taking a seat himself, on the harder difficulties.</summary>
    public class RoleValueTests : EnemyTest
    {
        EnemyVehicle _enemy;

        /// <summary>The main tank of the medium difficulty, standing with its front to the player and holding fire.</summary>
        IEnumerator MainTank(CrewRole role)
        {
            yield return Field(role); _enemy = Enemy("EnemyMainTank", new Vector3(0, 0, 200)); var build = _enemy.Health.Build.Copy(); build.Thickness[(int)ArmorZone.HullFront] = build.Thickness[(int)ArmorZone.TurretFront] = 3; _enemy.Health.Equip(build); _enemy.Spec = Object.Instantiate(_enemy.Spec); _enemy.Spec.SpotRange = 1; yield return Seconds(1);
        }

        [UnityTest] public IEnumerator First_three_armor_piercing_shells_of_the_crew_do_nothing_to_a_strong_front()
        {
            yield return MainTank(CrewRole.Navigator); foreach (var type in new[] { AmmoType.Heat, AmmoType.HighExplosive }) Turret.Ammo.SetPermission(type, CrewUse.No); var shots = 0; Turret.CannonFired += () => shots++; SetMode(FireMode.FreeFire); yield return Until(() => shots >= 3, 120, "three shots"); SetMode(FireMode.HoldFire); yield return Seconds(1);
            Assert.IsTrue(_enemy.Alive); Assert.AreEqual(0, _enemy.Health.Penetrations); Assert.IsTrue(_enemy.Health.Parts.CanDrive);
        }

        [UnityTest] public IEnumerator Player_at_the_gun_stops_it_with_two_shells_in_a_track()
        {
            yield return MainTank(CrewRole.Gunner); var rig = Station.GetComponent<CameraRig>(); Time.timeScale = 5; yield return Frame(); var track = _enemy.transform.TransformPoint(1.5f, .55f, 3.3f); var shots = 0; Turret.CannonFired += () => shots++;
            for (var i = 0; i < 2; i++) { rig.LookAt(track); yield return Seconds(8); rig.LookAt(track); yield return Seconds(.5f); yield return Tap(Mouse.leftButton); yield return Seconds(1); }
            Assert.AreEqual(2, shots); Assert.IsFalse(_enemy.Health.Parts.CanDrive);
        }

        IEnumerator Drive(int level) // 0 = the player
        {
            yield return Field(level == 0 ? CrewRole.Driver : CrewRole.Navigator); if (level > 0) { Station.Train(new[] { level, 1, 1 }); Station.GetComponent<AutoDriver>().TryAddWaypoint(new Vector3(0, 0, 440)); } Time.timeScale = level == 0 ? 20 : 100; if (level == 0) yield return Hold(Keys.wKey); yield return Until(() => Tank.SpeedKmh > 1, 20, "start"); var start = Time.fixedTime;
            yield return Until(() => Tank.transform.position.z > 400, 200, "400 m"); _seconds = Time.fixedTime - start; Object.DestroyImmediate(Station.gameObject);
        }
        float _seconds;

        [UnityTest] public IEnumerator Player_drives_a_third_faster_than_an_untrained_driver()
        { yield return Drive(0); var player = _seconds; yield return Drive(1); var first = _seconds; yield return Drive(3); var third = _seconds; Assert.Greater(first, player * 1.33f, $"{player:0} and {first:0} s"); Assert.Less(third, player * 1.17f, $"{player:0} and {third:0} s"); }

        LowCover Bank(Vector3 at, float yaw) { var go = Box("LowBank", at + Vector3.up * .7f, new Vector3(26, 1.4f, 2), Quaternion.Euler(0, yaw, 0)); return go.AddComponent<LowCover>(); }

        [UnityTest] public IEnumerator Tank_in_cover_goes_back_to_its_patrol_when_the_player_is_gone()
        {
            Bank(new Vector3(60, 0, 210), 0); yield return Field(CrewRole.Gunner); Health.WasHit += _ => Health.Equip(new VehicleBuild()); var enemy = Eyes(Enemy("EnemyTank", new Vector3(0, 0, 200), 180, new Vector3(-120, 0, 200), new Vector3(-120, 0, 320)), 500); enemy.TakesCover = true; yield return Seconds(2); for (var i = 0; i < 2; i++) { ShootAt(enemy, new Vector3(0, 1.3f, 30), new Vector3(0, 1.3f, 3.5f), mm: 10); yield return Seconds(.5f); }
            yield return Until(() => Flat(enemy.transform.position, new Vector3(60, 0, 215)) < 9, 60, "in cover"); Tank.transform.position = Tank.GetComponent<Rigidbody>().position = new Vector3(0, .1f, -700); yield return Until(() => enemy.transform.position.x < -60, 90, "on patrol again");
        }

        [UnityTest] public IEnumerator Tank_hit_twice_fights_on_from_behind_a_low_bank([Values(true, false)] bool takesCover)
        {
            Bank(new Vector3(60, 0, 210), 0); yield return Field(CrewRole.Gunner, new VehicleBuild { Thickness = new[] { 3, 3, 3, 3, 3, 3, 3, 3 } }); Health.WasHit += _ => Health.Equip(new VehicleBuild { Thickness = new[] { 3, 3, 3, 3, 3, 3, 3, 3 } }); var enemy = Eyes(Enemy("EnemyTank", new Vector3(0, 0, 200), 180, new Vector3(0, 0, 200)), 500); enemy.TakesCover = takesCover; var shots = 0; yield return Seconds(2);
            for (var i = 0; i < 2; i++) { ShootAt(enemy, new Vector3(0, 1.3f, 30), new Vector3(0, 1.3f, 3.5f), mm: 10); yield return Seconds(.5f); } enemy.GetComponent<TankTurret>().CannonFired += () => shots++; yield return Seconds(40);
            if (!takesCover) { Assert.Less(Flat(enemy.transform.position, new Vector3(0, 0, 200)), 20); yield break; }
            Assert.Less(Flat(enemy.transform.position, new Vector3(60, 0, 215)), 8, $"{enemy.transform.position}"); shots = 0; yield return Seconds(30); Assert.Greater(shots, 0, "still dangerous");
        }
    }
}
