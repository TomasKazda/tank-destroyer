using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>Tanks of the harder difficulties do not dig in, they drive around the player and shoot at his sides.</summary>
    public class TacticsTests : EnemyTest
    {
        EnemyVehicle Flanker(Vector3 at) { var e = Eyes(Enemy("EnemyTank", at, 180, at), 600); e.Flanks = true; return e; }
        float OffFront(EnemyVehicle e) => Vector3.Angle(Tank.transform.forward, Vector3.ProjectOnPlane(e.transform.position - Tank.transform.position, Vector3.up));
        void Unbreakable() { var strong = new VehicleBuild { Thickness = new[] { 3, 3, 3, 3, 3, 3, 3, 3 } }; Health.WasHit += _ => Health.Equip(strong); Station.Orders.ToggleHold(); }

        [UnityTest] public IEnumerator Flanker_shoots_at_the_side_and_never_stays_long()
        {
            yield return Field(CrewRole.Gunner); Unbreakable(); var enemy = Flanker(new Vector3(0, 0, 260)); var shots = new List<(float off, Vector3 place, float speed)>(); enemy.GetComponent<TankTurret>().CannonFired += () => shots.Add((OffFront(enemy), enemy.transform.position, enemy.Velocity.magnitude)); yield return Seconds(90);
            Assert.GreaterOrEqual(shots.Count, 3); Assert.GreaterOrEqual(shots.FindAll(s => s.off > 50).Count, 2, string.Join("; ", shots)); var places = new List<Vector3>(); foreach (var shot in shots) if (places.TrueForAll(p => Flat(p, shot.place) > 30)) places.Add(shot.place); Assert.GreaterOrEqual(places.Count, 4, "not to and fro between two places"); Assert.Greater(Flat(enemy.transform.position, Tank.transform.position), 60, "keeps some distance");
        }

        [UnityTest] public IEnumerator Flanker_on_a_long_way_does_not_halt_in_the_open()
        {
            yield return Field(CrewRole.Gunner); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 780), 180, new Vector3(0, 0, 780)); enemy.Spec = Object.Instantiate(enemy.Spec); enemy.Spec.SpotRange = 1; enemy.Flanks = true; var stood = 0; for (var i = 0; i < 50; i++) { enemy.Tell(Tank.transform.position); yield return Seconds(1); if (i > 5 && enemy.Velocity.magnitude < 1 && Flat(enemy.transform.position, Tank.transform.position) > 260) stood++; } Assert.Less(stood, 4, "seconds");
        }

        [UnityTest] public IEnumerator Flanker_with_a_stuck_turret_turns_the_hull_and_shoots()
        {
            yield return Field(CrewRole.Gunner); Unbreakable(); var enemy = Flanker(new Vector3(0, 0, 200)); yield return Seconds(3); enemy.transform.rotation = enemy.GetComponent<Rigidbody>().rotation = Quaternion.Euler(0, 90, 0); enemy.Health.Parts.Damage(VehiclePart.TurretDrive, 2); yield return Seconds(1); var shots = 0; enemy.GetComponent<TankTurret>().CannonFired += () => shots++; yield return Seconds(35); Assert.GreaterOrEqual(shots, 1); Assert.Less(enemy.GetComponent<TankTurret>().AimErrorDeg, 2);
        }

        [UnityTest] public IEnumerator Nobody_is_kept_in_sight_for_a_kilometre()
        {
            yield return Field(CrewRole.Gunner); var enemy = Eyes(Enemy("EnemyTank", new Vector3(0, 0, 780)), 600); enemy.Spec.KeepSight = 2.5f; var body = Tank.GetComponent<Rigidbody>(); void Move(float z) => body.position = Tank.transform.position = new Vector3(0, .1f, z); Move(450); yield return Seconds(1); Assert.IsTrue(enemy.SeesPlayer); Move(130); yield return Seconds(1); Assert.IsTrue(enemy.SeesPlayer, "650 m"); Move(0); yield return Seconds(1); Assert.IsFalse(enemy.SeesPlayer, "780 m");
        }

        [UnityTest] public IEnumerator Aim_follows_the_side_it_really_sees()
        {
            yield return Field(CrewRole.Gunner); Random.InitState(4); Station.Orders.ToggleHold(); Tank.transform.rotation = Quaternion.Euler(0, 90, 0); Physics.SyncTransforms(); var enemy = Eyes(Enemy("EnemyTank", new Vector3(0, 0, 150)), 500); enemy.WeakSpots = 1; var gun = enemy.GetComponent<TankTurret>(); var front = 0; gun.CannonFired += () => front++; yield return Until(() => front > 0, 20, "first shot"); yield return Seconds(.5f); Assert.Greater(gun.Input.AimPoint.Value.y, 1, "at the side of the hull"); Tank.transform.rotation = Tank.GetComponent<Rigidbody>().rotation = Quaternion.identity; yield return Seconds(1); Assert.Less(gun.Input.AimPoint.Value.y, .9f, "at a track, it sees the front now");
        }

        [UnityTest] public IEnumerator Two_flankers_come_from_different_sides()
        {
            yield return Field(CrewRole.Gunner); Unbreakable(); EnemyVehicle a = Flanker(new Vector3(-15, 0, 260)), b = Flanker(new Vector3(15, 0, 260)); var apart = 0f;
            for (var i = 0; i < 60; i++) { yield return Seconds(1); apart = Mathf.Max(apart, Vector3.Angle(a.transform.position - Tank.transform.position, b.transform.position - Tank.transform.position)); } Assert.Greater(apart, 90);
        }

        [UnityTest] public IEnumerator Tank_with_no_way_around_fights_from_where_it_is()
        {
            foreach (var side in new[] { Vector3.back, Vector3.forward }) Box("Wall", new Vector3(0, .75f, 260) + side * 14, new Vector3(30, 1.5f, 1)); foreach (var side in new[] { Vector3.left, Vector3.right }) Box("Wall", new Vector3(0, .75f, 260) + side * 14, new Vector3(1, 1.5f, 30));
            yield return Field(CrewRole.Gunner); Unbreakable(); var enemy = Flanker(new Vector3(0, 0, 260)); var shots = 0; enemy.GetComponent<TankTurret>().CannonFired += () => shots++; yield return Seconds(60); Assert.GreaterOrEqual(shots, 2);
        }

        [UnityTest] public IEnumerator Flanker_that_cannot_get_there_keeps_to_its_path()
        {
            foreach (var side in new[] { Vector3.back, Vector3.forward }) Box("Wall", side * 300 + Vector3.up * .75f, new Vector3(602, 1.5f, 2)); foreach (var side in new[] { Vector3.left, Vector3.right }) Box("Wall", side * 300 + Vector3.up * .75f, new Vector3(2, 1.5f, 602));
            yield return Field(CrewRole.Gunner); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 500), 90, new Vector3(0, 0, 500), new Vector3(400, 0, 500)); enemy.Spec = Object.Instantiate(enemy.Spec); enemy.Spec.SpotRange = 1; enemy.Flanks = true; for (var i = 0; i < 40; i++) { enemy.Tell(Tank.transform.position); yield return Seconds(1); } Assert.Greater(enemy.transform.position.x, 80);
        }

        [UnityTest] public IEnumerator Good_shots_aim_at_the_tracks_from_the_front_and_at_the_hull_from_the_side([Values(0f, 90f)] float yaw)
        {
            yield return Field(CrewRole.Gunner); Random.InitState(4); Station.Orders.ToggleHold(); Tank.transform.rotation = Quaternion.Euler(0, yaw, 0); Physics.SyncTransforms(); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 150)); enemy.WeakSpots = 1; var gun = enemy.GetComponent<TankTurret>(); gun.Weapons = Object.Instantiate(gun.Weapons); gun.Weapons.ReloadSeconds = .4f; gun.Weapons.Stock = new[] { 500, 0, 0, 0, 0 }; gun.Rearm();
            int hits = 0, tracks = 0, sides = 0; Health.WasHit += h => { hits++; if (System.Array.Exists(h.Parts, p => p is VehiclePart.LeftTrack or VehiclePart.RightTrack)) tracks++; if (h.Zone is ArmorZone.HullLeft or ArmorZone.HullRight) sides++; Health.Equip(new VehicleBuild()); }; yield return Until(() => hits >= 25, 60, "hits"); Assert.Greater(yaw == 0 ? tracks : sides, 17, $"tracks {tracks}, sides {sides} of {hits}");
        }

        [UnityTest] public IEnumerator Tank_hit_in_its_cover_leaves_it()
        {
            var bank = Box("LowBank", new Vector3(60, .7f, 210), new Vector3(26, 1.4f, 2)); bank.AddComponent<LowCover>(); yield return Field(CrewRole.Gunner); Unbreakable(); var enemy = Eyes(Enemy("EnemyTank", new Vector3(0, 0, 200), 180, new Vector3(0, 0, 200)), 600); enemy.TakesCover = true; var cover = new Vector3(60, 0, 215); yield return Seconds(2);
            void Hit() => ShootAt(enemy, new Vector3(.8f, 1.9f, 30), new Vector3(.8f, 1.9f, 1.6f), mm: 10); for (var i = 0; i < 2; i++) { Hit(); yield return Seconds(.5f); } yield return Until(() => Flat(enemy.transform.position, cover) < 10, 60, "in cover"); yield return Seconds(4); Hit(); yield return Until(() => Flat(enemy.transform.position, cover) > 40, 25, "somewhere else");
        }

        [UnityTest] public IEnumerator Longer_memory_keeps_it_searching([Values(15f, 40f)] float seconds)
        {
            yield return Field(CrewRole.Gunner); var enemy = Eyes(Enemy("EnemyTank", new Vector3(0, 0, 200)), 500); enemy.Spec.SearchSeconds = seconds; yield return Until(() => enemy.State == EnemyState.Aim, 5, "seeing"); Tank.transform.position = Tank.GetComponent<Rigidbody>().position = new Vector3(0, .1f, -780); yield return Seconds(1); Assert.AreEqual(EnemyState.Search, enemy.State); yield return Seconds(24); Assert.AreEqual(seconds > 20 ? EnemyState.Search : EnemyState.Patrol, enemy.State);
        }

        [UnityTest] public IEnumerator Player_once_seen_is_kept_in_sight_farther_away([Values(1f, 1.5f)] float keep)
        {
            yield return Field(CrewRole.Gunner); var enemy = Eyes(Enemy("EnemyTank", new Vector3(0, 0, 300)), 350); enemy.Spec.KeepSight = keep; yield return Seconds(2); Assert.IsFalse(enemy.SeesPlayer, "too far to notice"); var body = Tank.GetComponent<Rigidbody>(); void Move(float z) => body.position = Tank.transform.position = new Vector3(0, .1f, z);
            Move(100); yield return Seconds(1); Assert.IsTrue(enemy.SeesPlayer); Move(0); yield return Seconds(3); Assert.AreEqual(keep > 1, enemy.SeesPlayer); Move(-150); yield return Seconds(2); Assert.IsFalse(enemy.SeesPlayer, "not for ever");
        }

        [UnityTest] public IEnumerator Protected_rack_explodes_only_after_more_hits([Values(1, 2, 3)] int needed)
        {
            yield return Field(CrewRole.Gunner); var enemy = Enemy("EnemyTank", new Vector3(0, 0, 700)); enemy.RackHits = needed; yield return Seconds(1);
            for (var i = 1; i <= needed; i++) { Assert.IsTrue(enemy.Alive, $"before hit {i}"); ShootAt(enemy, new Vector3(0, 1.95f, -20), new Vector3(0, 1.95f, -1.8f)); yield return Seconds(.4f); } Assert.IsFalse(enemy.Alive);
        }
    }
}
