using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>The barrel is as solid as the hull: it never points through walls, trees and other vehicles.</summary>
    public class BarrelTests : PlayTest
    {
        TankChassis _tank; TankTurret _turret; TankSockets _sockets; float _deepest;

        IEnumerator Tank(float yaw = 0) { _tank = SpawnTank(yaw: yaw); _turret = _tank.GetComponent<TankTurret>(); _sockets = _tank.GetComponent<TankSockets>(); _deepest = 0; yield return Seconds(1); }

        /// <summary>Lets time pass and remembers how far the barrel ever got into the obstacle.</summary>
        IEnumerator Watch(float seconds, Collider obstacle)
        {
            for (var i = 0; i < seconds / Dt; i++)
            {
                yield return new WaitForFixedUpdate(); Vector3 from = _sockets.Gun.position, way = _sockets.Muzzle.position - from;
                if (obstacle.Raycast(new Ray(from, way.normalized), out var hit, way.magnitude)) _deepest = Mathf.Max(_deepest, way.magnitude - hit.distance);
            }
        }

        [UnityTest] public IEnumerator Turret_turns_smoothly_between_the_steps_of_physics()
        {
            Ground(); yield return Tank(); _turret.Input = new GunInput { AimPoint = new Vector3(-100, 2, -100) }; yield return Seconds(1); Time.timeScale = .1f; for (var i = 0; i < 3; i++) yield return null;
            var same = 0; var frames = 0; var last = _sockets.Turret.localEulerAngles.y; for (var until = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < until; frames++) { yield return null; var now = _sockets.Turret.localEulerAngles.y; if (Mathf.Abs(Mathf.DeltaAngle(now, last)) < 1e-5f) same++; Assert.Less(Mathf.Abs(Mathf.DeltaAngle(now, _turret.TurretYaw)), 36 * Dt * 1.1f, "never more than one step behind"); last = now; }
            Assert.Greater(frames, 20); Assert.Less(same, frames / 10, $"{frames} frames"); yield return new WaitForFixedUpdate(); Assert.AreEqual(0, Mathf.DeltaAngle(_sockets.Turret.localEulerAngles.y, _turret.TurretYaw), .001f, "physics has the exact angle");
        }

        [UnityTest] public IEnumerator Turret_stops_when_the_barrel_meets_a_wall()
        {
            Ground(); yield return Tank(); var wall = Box("House", new Vector3(8, 3, 0), new Vector3(7, 6, 40)).GetComponent<Collider>(); yield return Seconds(.1f); _turret.Input = new GunInput { AimPoint = new Vector3(100, 2, 0) }; yield return Watch(6, wall);
            Assert.Less(_deepest, .15f, "metres inside the wall"); Assert.That(_turret.TurretYaw, Is.InRange(30f, 48f)); Assert.Greater(_turret.AimErrorDeg, 30); Assert.IsTrue(_turret.BarrelBlocked);
            _turret.Input = new GunInput { AimPoint = new Vector3(-100, 2, 0) }; yield return Watch(6, wall); Assert.AreEqual(-90, _turret.TurretYaw, 1); Assert.IsFalse(_turret.BarrelBlocked);
        }

        [UnityTest] public IEnumerator Hull_driving_up_to_a_wall_pushes_the_barrel_aside()
        {
            Ground(); yield return Tank(); var wall = Box("House", new Vector3(0, 3, 33), new Vector3(60, 6, 6)).GetComponent<Collider>(); _turret.Input = new GunInput { AimPoint = new Vector3(0, 2, 300) }; _tank.Input = new DriveInput { Throttle = .3f }; yield return Watch(18, wall);
            Assert.Greater(_tank.transform.position.z, 25.5f, "the hull gets all the way"); Assert.Less(_deepest, .6f, "metres inside the wall"); Assert.Greater(Mathf.Abs(_turret.TurretYaw), 40); _tank.Input = new DriveInput { Throttle = -.5f }; yield return Watch(6, wall); Assert.AreEqual(0, _turret.TurretYaw, 1, "back on the target");
        }

        [UnityTest] public IEnumerator Barrel_is_lifted_over_a_low_wall()
        {
            Ground(); yield return Tank(); var wall = Box("Wall", new Vector3(0, 1.1f, 6.2f), new Vector3(30, 2.2f, .6f)).GetComponent<Collider>(); _turret.Input = new GunInput { AimPoint = new Vector3(0, 2, 100) }; yield return Watch(3, wall);
            Vector3 from = _sockets.Gun.position, way = _sockets.Muzzle.position - from; Assert.IsFalse(wall.Raycast(new Ray(from, way.normalized), out _, way.magnitude)); Assert.AreEqual(0, _turret.TurretYaw, .5f, "not turned away"); Assert.That(way.normalized.y, Is.InRange(.02f, .25f)); Assert.IsTrue(_turret.BarrelBlocked);
            float low = 1, high = 0; for (var i = 0; i < 50; i++) { yield return new WaitForFixedUpdate(); var y = _sockets.Gun.forward.y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); } Assert.Less(high - low, .003f, "holds still");
        }

        [UnityTest] public IEnumerator Barrel_does_not_go_through_another_tank_or_a_tree()
        {
            Ground(); yield return Tank(); var other = SpawnTank(new Vector3(5.5f, 0, 0), engineOn: false); var tree = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule)); tree.transform.position = new Vector3(-4, 3, 0); tree.transform.localScale = new Vector3(.5f, 3, .5f); yield return Seconds(.5f);
            _turret.Input = new GunInput { AimPoint = new Vector3(100, 2, 0) }; yield return Seconds(5); Assert.IsTrue(_turret.BarrelBlocked, "tank"); foreach (var part in other.GetComponentsInChildren<BoxCollider>()) Assert.IsFalse(part.Raycast(new Ray(_sockets.Gun.position, _sockets.Gun.forward), out _, 5), "lifted over the turret or stopped"); _turret.Input = new GunInput { AimPoint = new Vector3(-100, 2, 0) }; yield return Watch(6, tree.GetComponent<Collider>()); Assert.IsTrue(_turret.BarrelBlocked, "tree"); Assert.Less(_deepest, .15f); Assert.Greater(_turret.TurretYaw, -89);
        }

        GameObject Trunk(float yaw) { var tree = Track(GameObject.CreatePrimitive(PrimitiveType.Capsule)); tree.transform.position = Quaternion.Euler(0, yaw, 0) * Vector3.forward * 5 + Vector3.up * 3; tree.transform.localScale = new Vector3(.5f, 3, .5f); return tree; }

        [UnityTest] public IEnumerator Turret_goes_the_other_way_round_when_a_tree_stops_it()
        {
            Ground(); yield return Tank(); var tree = Trunk(45).GetComponent<Collider>(); yield return Seconds(.1f); _turret.Input = new GunInput { AimPoint = new Vector3(100, 2, 0) }; yield return Watch(3, tree); Assert.Less(_turret.TurretYaw, 45); yield return Watch(12, tree); Assert.Less(_turret.AimErrorDeg, .1f); Assert.Less(_deepest, .15f); Assert.IsFalse(_turret.BarrelBlocked);
        }

        [UnityTest] public IEnumerator New_aim_ends_the_way_round()
        {
            Ground(); yield return Tank(); Trunk(45); yield return Seconds(.1f); _turret.Input = new GunInput { AimPoint = new Vector3(100, 2, 0) }; yield return Until(() => _turret.BarrelBlocked, 5, "at the tree"); yield return Until(() => _turret.TurretYaw < 20, 5, "going round"); _turret.Input = new GunInput { AimPoint = Quaternion.Euler(0, 35, 0) * Vector3.forward * 100 + Vector3.up * 2 }; yield return Seconds(1.5f); Assert.AreEqual(35, _turret.TurretYaw, 1);
        }

        [UnityTest] public IEnumerator Turret_between_two_trees_waits_and_does_not_swing_to_and_fro()
        {
            Ground(); yield return Tank(); Trunk(45); Trunk(-45); yield return Seconds(.1f); _turret.Input = new GunInput { AimPoint = new Vector3(100, 2, 0) }; yield return Seconds(8); int turns = 0; float before = _turret.TurretYaw, way = 0;
            for (var i = 0; i < 1000; i++) { yield return new WaitForFixedUpdate(); var step = Mathf.DeltaAngle(before, _turret.TurretYaw); if (step * way < 0) turns++; if (step != 0) way = step; before = _turret.TurretYaw; } Assert.LessOrEqual(turns, 3); Assert.IsTrue(_turret.BarrelBlocked); Assert.Greater(_turret.AimErrorDeg, 20);
        }

        [UnityTest] public IEnumerator Open_field_does_not_block_anything()
        { Ground(); yield return Tank(); foreach (var at in new[] { new Vector3(100, 0, 0), new Vector3(0, 0, -60), new Vector3(-80, 20, 30) }) { _turret.Input = new GunInput { AimPoint = at }; for (var i = 0; i < 300; i++) { yield return new WaitForFixedUpdate(); Assert.IsFalse(_turret.BarrelBlocked); } Assert.Less(_turret.AimErrorDeg, .1f); } }
    }

    public class BarrelCrewTests : CombatTest
    {
        [UnityTest] public IEnumerator Gunner_says_that_the_barrel_is_stuck()
        {
            Ground(); yield return Player(CrewRole.Navigator); foreach (var side in new[] { -1, 1 }) Box("Post", Quaternion.Euler(0, side * 45, 0) * Vector3.forward * 5 + Vector3.up * 3, new Vector3(.5f, 6, .5f)); Target(new Vector3(100, 0, 0)); SetMode(FireMode.FreeFire); yield return Until(() => Gunner.CurrentTarget != null, 5, "target"); yield return Seconds(14);
            Assert.AreEqual(GunnerBlock.BarrelStuck, Gunner.Block); Time.timeScale = 5; yield return Frame(); Assert.AreEqual("Nemůže střílet: hlaveň blokuje překážka", Station.GetComponent<Hud>().GunnerText);
        }

        [UnityTest] public IEnumerator Gunner_takes_another_target_when_the_barrel_is_stuck()
        {
            Ground(); yield return Player(CrewRole.Navigator); foreach (var side in new[] { -1, 1 }) Box("Post", Quaternion.Euler(0, side * 45, 0) * Vector3.forward * 5 + Vector3.up * 3, new Vector3(.5f, 6, .5f)); Target(new Vector3(100, 0, 0)); var other = Target(new Vector3(0, 0, 300)); SetMode(FireMode.FreeFire); yield return Until(() => other.CannonHits > 0, 40, "the one it can reach"); var hits = other.CannonHits; yield return Seconds(60); Assert.GreaterOrEqual(other.CannonHits, hits + 4, "and stays with it");
        }

        [UnityTest] public IEnumerator Player_at_the_gun_is_told_too()
        {
            Ground(); yield return Player(CrewRole.Gunner); Box("House", new Vector3(8, 3, 0), new Vector3(7, 6, 40)); Station.GetComponent<CameraRig>().LookAt(new Vector3(100, 3, 0)); Time.timeScale = 5; yield return Frame(); yield return Seconds(5); yield return Frame(); Assert.AreEqual("Hlaveň blokuje překážka", Station.GetComponent<Hud>().AimText);
        }
    }
}
