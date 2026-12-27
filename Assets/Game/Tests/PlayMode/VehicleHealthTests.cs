using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;
using static TankDestroyer.Core.PartStatus;

namespace TankDestroyer.Tests
{
    public class DetailedHealthTests : VehicleHealthTests { protected override string BareTank => "TankDetailed"; }

    public class VehicleHealthTests : PlayTest
    {
        TankChassis _tank;
        VehicleHealth _health;
        readonly List<HitReport> _reports = new();

        IEnumerator Tank(float yaw = 0, VehicleBuild build = null, Vector3 at = default)
        {
            _reports.Clear(); _tank = SpawnTank(at, yaw); _health = _tank.GetComponent<VehicleHealth>(); _health.WasHit += _reports.Add;
            if (build != null) _health.Equip(build);
            yield return Seconds(1);
        }

        /// <summary>A shell from outside to the given place on the tank, in its own coordinates.</summary>
        IEnumerator Shell(Vector3 from, Vector3 to, float mm = 200, AmmoType ammo = AmmoType.ArmorPiercing)
        {
            Vector3 start = _tank.transform.TransformPoint(from), way = _tank.transform.TransformPoint(to) - start;
            Projectile.Launch(start, way.normalized * 900, null, 9, new Shot { Ammo = ammo, PenetrationMm = mm });
            yield return Seconds(.2f); Assert.AreEqual(1, _reports.Count, "one report per shell");
        }

        static VehicleBuild All(ArmorMaterial material, int level)
        { var b = new VehicleBuild { Material = material }; for (var i = 0; i < b.Thickness.Length; i++) b.Thickness[i] = level; return b; }

        [UnityTest] public IEnumerator Shell_into_the_rear_stops_the_engine()
        {
            Ground(); yield return Tank(40); yield return Shell(new Vector3(0, 1.3f, -20), new Vector3(0, 1.3f, -3.5f));
            Assert.AreEqual(HitOutcome.Penetrated, _reports[0].Armor.Outcome); Assert.AreEqual(ArmorZone.HullRear, _reports[0].Zone); Assert.AreEqual(9, _reports[0].ShooterId);
            CollectionAssert.Contains(_reports[0].Parts, VehiclePart.Engine); Assert.AreEqual(Disabled, _health.Parts[VehiclePart.Engine]); Assert.AreEqual(1, _health.Penetrations);
            _tank.Input = new DriveInput { Throttle = 1 }; yield return Seconds(3); Assert.IsTrue(_tank.Stationary);
        }

        [UnityTest] public IEnumerator Weak_penetration_only_damages_the_part()
        { Ground(); yield return Tank(); yield return Shell(new Vector3(0, 1.3f, -20), new Vector3(0, 1.3f, -3.5f), 35); Assert.AreEqual(Damaged, _health.Parts[VehiclePart.Engine]); }

        [UnityTest] public IEnumerator Shell_from_the_side_breaks_the_track_it_passes([Values(.25f, .8f)] float height)
        {
            Ground(); yield return Tank(); yield return Shell(new Vector3(-20, height, 2), new Vector3(-1.2f, height, 2));
            Assert.AreEqual(Damaged, _health.Parts[VehiclePart.LeftTrack]); Assert.AreEqual(Ok, _health.Parts[VehiclePart.RightTrack]);
            Assert.AreEqual(ArmorZone.HullLeft, _reports[0].Zone);
        }

        [UnityTest] public IEnumerator Broken_track_stops_the_tank_and_turret_still_turns()
        {
            Ground(); yield return Tank(); _health.Parts.Damage(VehiclePart.RightTrack, 2); var turret = _tank.GetComponent<TankTurret>();
            _tank.Input = new DriveInput { Throttle = 1, Steer = 1 }; turret.Input = new GunInput { AimPoint = new Vector3(300, 2, 0) };
            yield return Seconds(4); Assert.IsTrue(_tank.Stationary); Assert.Less(Vector3.Angle(Vector3.forward, _tank.transform.forward), 1); Assert.Greater(turret.TurretYaw, 80);
        }

        [UnityTest] public IEnumerator Damaged_track_halves_the_speed()
        {
            Ground(); yield return Tank(); _health.Parts.Damage(VehiclePart.LeftTrack, 1); _tank.Input = new DriveInput { Throttle = 1 };
            yield return Seconds(8); Assert.AreEqual(55 * .75f / 2, _tank.SpeedKmh, 1.5f);
        }

        [UnityTest] public IEnumerator Turret_parts_limit_the_gun()
        {
            Ground(); yield return Tank(); var turret = _tank.GetComponent<TankTurret>(); var shots = 0; turret.CannonFired += () => shots++;
            _health.Parts.Damage(VehiclePart.TurretDrive, 2); turret.Input = new GunInput { AimPoint = new Vector3(300, 60, 0) };
            yield return Seconds(3); Assert.AreEqual(36 * .06f * 3, turret.TurretYaw, .3f); Assert.Greater(turret.GetComponent<TankSockets>().Gun.forward.y, .1f);
            _health.Parts.Damage(VehiclePart.Cannon, 1); var fire = new GunInput { AimPoint = new Vector3(0, 2, 300), FireCannon = true }; turret.Input = fire;
            yield return Seconds(8.8f); Assert.AreEqual(1, shots); yield return Seconds(.5f); Assert.AreEqual(2, shots); // 9 s instead of 6
            _health.Parts.Damage(VehiclePart.Cannon, 1); yield return Seconds(12); Assert.AreEqual(2, shots);
        }

        [UnityTest] public IEnumerator Bounce_leaves_everything_intact()
        {
            Ground(); yield return Tank(); var way = Quaternion.Euler(0, 75, 0) * Vector3.back; var place = new Vector3(0, 1.3f, 3.5f);
            yield return Shell(place - way * 15, place);
            Assert.AreEqual(HitOutcome.Bounced, _reports[0].Armor.Outcome); Assert.AreEqual(0, _health.Penetrations); Assert.IsEmpty(_reports[0].Parts);
            foreach (VehiclePart part in System.Enum.GetValues(typeof(VehiclePart))) Assert.AreEqual(Ok, _health.Parts[part]);
            foreach (ArmorZone zone in System.Enum.GetValues(typeof(ArmorZone))) Assert.AreEqual(1, _health.Armor.Condition(zone));
        }

        [UnityTest] public IEnumerator High_explosive_hurts_outer_parts_without_penetration()
        {
            Ground(); yield return Tank(); yield return Shell(new Vector3(20, 1.3f, 1), new Vector3(1.8f, 1.3f, 1), 10, AmmoType.HighExplosive);
            Assert.AreEqual(HitOutcome.Stopped, _reports[0].Armor.Outcome); Assert.AreEqual(Damaged, _health.Parts[VehiclePart.RightTrack]); Assert.AreEqual(Ok, _health.Parts[VehiclePart.LeftTrack]);
        }

        [UnityTest] public IEnumerator Machine_gun_does_not_hurt_a_tank()
        {
            Ground(); yield return Tank(); yield return Shell(new Vector3(20, .8f, 1), new Vector3(1.2f, .8f, 1), 12, AmmoType.MachineGun);
            Assert.AreEqual(0, _health.Penetrations); Assert.AreEqual(Ok, _health.Parts[VehiclePart.RightTrack]);
        }

        [UnityTest] public IEnumerator Any_hit_gives_a_valid_report()
        {
            Ground(); yield return Tank(25); _tank.GetComponent<TankTurret>().Input = new GunInput { AimPoint = new Vector3(100, 2, -30) }; yield return Seconds(4);
            var random = new System.Random(3); float R() => (float)random.NextDouble() * 2 - 1; var hits = 0;
            for (var i = 0; i < 400; i++)
            {
                var from = _tank.transform.position + new Vector3(R(), R() * .7f + .3f, R()).normalized * 12; var to = _tank.transform.TransformPoint(new Vector3(R() * 1.8f, 1.2f + R() * 1.1f, R() * 3.5f));
                if (from.y < .1f || !Ballistics.Raycast(from, (to - from).normalized, 20, null, out var hit) || hit.rigidbody != _tank.GetComponent<Rigidbody>()) continue;
                hits++; Ballistics.Report(hit, (to - from).normalized, new Shot { Ammo = (AmmoType)(i % 5), PenetrationMm = 250 }, 1);
            }
            Assert.Greater(hits, 200); Assert.AreEqual(hits, _reports.Count); Assert.IsTrue(_reports.All(r => System.Enum.IsDefined(typeof(ArmorZone), r.Zone) && r.Parts != null));
        }

        [UnityTest] public IEnumerator Player_never_explodes_and_loses_part_of_the_ammo()
        {
            Ground(); yield return Tank(); var ammo = _tank.GetComponent<TankTurret>().Ammo; var hits = 0; _health.AmmoRackHit += () => hits++;
            yield return Shell(new Vector3(0, 1.95f, -20), new Vector3(0, 1.95f, -1.8f));
            Assert.AreEqual(1, hits); Assert.AreEqual(21, ammo.Count(AmmoType.ArmorPiercing)); Assert.AreEqual(5, ammo.Count(AmmoType.Heat));
            Assert.IsTrue(_tank && _tank.isActiveAndEnabled); _tank.Input = new DriveInput { Throttle = 1 }; yield return Seconds(3); Assert.Greater(_tank.SpeedKmh, 10);
        }

        [UnityTest] public IEnumerator Heavier_build_accelerates_slower_and_is_slower()
        {
            Ground(); var times = new List<float>(); var tops = new List<float>();
            foreach (var build in new[] { All(ArmorMaterial.Alloy, 1), All(ArmorMaterial.Steel, 3) })
            {
                yield return Tank(0, build, new Vector3(times.Count * 30, 0, -1000)); _tank.Engine.ShiftMode(1); _tank.Input = new DriveInput { Throttle = 1 };
                var start = Time.fixedTime; yield return Until(() => _tank.SpeedKmh > 25, 30, "25 km/h"); times.Add(Time.fixedTime - start);
                yield return Seconds(12); tops.Add(_tank.SpeedKmh);
            }
            Assert.Greater(times[1], times[0] * 1.2f, $"{times[0]:0.00} s and {times[1]:0.00} s"); Assert.Less(tops[1], tops[0] - 5, $"{tops[0]:0} and {tops[1]:0} km/h");
        }

        [UnityTest] public IEnumerator Tank_of_any_weight_stands_level_and_holds_a_20_degree_slope()
        {
            Ground(); Box("Slope", new Vector3(0, 5, 100), new Vector3(200, 1, 60), Quaternion.Euler(-20, 0, 0)); var n = 0;
            foreach (var build in new[] { All(ArmorMaterial.Alloy, 1), All(ArmorMaterial.Composite, 2), All(ArmorMaterial.Steel, 3) })
            {
                yield return Tank(0, build, new Vector3(n * 20, 0, 0)); yield return Seconds(1); var flat = _tank.transform;
                Assert.Greater(flat.up.y, .9995f); Assert.AreEqual(0, flat.position.y, .06f);
                yield return Tank(0, build, new Vector3(n++ * 20, 5.6f, 100)); _tank.transform.rotation = Quaternion.Euler(-20, 0, 0); yield return Seconds(2);
                var place = _tank.transform.position; yield return Seconds(5); Assert.Less(Vector3.Distance(place, _tank.transform.position), .1f, build.Material.ToString());
            }
        }
    }
}
