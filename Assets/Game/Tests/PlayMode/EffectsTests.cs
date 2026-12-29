using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class EffectsTests : PlayTest
    {
        static Effects Look => Effects.Instance;
        static T Asset<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>("Assets/Game/" + path);
        GameObject Tank(string name, Vector3 at) { var tank = Track(Object.Instantiate(Asset<GameObject>($"Prefabs/{name}.prefab"), at, Quaternion.identity)); return tank; }

        [UnityTest] public IEnumerator Big_battle_stays_within_the_limit_and_the_smoke_goes_away()
        {
            for (var i = 0; i < 150; i++) Look.Explosion(new Vector3(i % 10 * 5, 1, i / 10 * 5), 4); yield return null;
            Assert.Greater(Look.Alive, 300); Assert.LessOrEqual(Look.Alive, Effects.MostSmoke + Effects.MostFire + Effects.MostDust + Effects.MostSparks + Effects.MostGlow + Effects.MostClods); yield return Seconds(12); Assert.AreEqual(0, Look.Alive);
        }

        [UnityTest] public IEnumerator Pause_stops_the_smoke()
        {
            Look.Explosion(Vector3.up, 2); yield return Seconds(.3f); var scale = Time.timeScale; Time.timeScale = 0; yield return null; var before = Look.Alive; Assert.Greater(before, 5);
            for (var until = Time.realtimeSinceStartup + .5f; Time.realtimeSinceStartup < until;) yield return null; var after = Look.Alive; Time.timeScale = scale; Assert.AreEqual(before, after);
        }

        [UnityTest] public IEnumerator Own_smoke_leaves_the_sight_within_a_second()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(400, 1, 400)); var tank = Tank("PlayerTankDetailed", Vector3.up * .1f); yield return Seconds(1); var station = tank.GetComponent<CrewStation>(); station.SwitchTo(CrewRole.Gunner); yield return Seconds(.2f);
            var muzzle = tank.GetComponent<TankSockets>().Muzzle; BattleEvents.Fire(tank.GetComponent<TankTurret>(), muzzle.position, muzzle.forward, AmmoType.ArmorPiercing); yield return null; var start = Time.time; var particles = new ParticleSystem.Particle[Effects.MostSmoke];
            int InSight() { var count = Look.Smoke.GetParticles(particles); return particles.Take(count).Count(p => p.remainingLifetime > 0 && Vector3.Cross(muzzle.forward, p.position - muzzle.position).magnitude < p.GetCurrentSize(Look.Smoke) / 2 && Vector3.Dot(muzzle.forward, p.position - muzzle.position) > 0); }
            while (Time.time - start < 1) yield return null; Assert.AreEqual(0, InSight());
        }

        [UnityTest] public IEnumerator Wreck_burns_smoulders_and_goes_out()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(400, 1, 400)); var enemy = Tank("EnemyScout", Vector3.up * .1f).GetComponent<EnemyVehicle>(); enemy.Passive = true; yield return Seconds(1); var before = Look.Fires; enemy.Health.Parts.Damage(VehiclePart.Cannon, 2); enemy.Health.Parts.Damage(VehiclePart.Engine, 2); enemy.Health.Parts.Damage(VehiclePart.MachineGun, 2);
            yield return Until(() => !enemy.Alive, 5, "knocked out"); yield return Seconds(2); Assert.AreEqual(before + 1, Look.Fires); Assert.IsNotNull(Look.NearestFire(Vector3.zero)); Assert.Greater(Look.Alive, 0); yield return Seconds(165); Assert.AreEqual(before, Look.Fires); yield return Seconds(12); Assert.AreEqual(0, Look.Alive);
        }

        [UnityTest] public IEnumerator Marks_on_the_ground_do_not_add_up_for_ever()
        {
            for (var i = 0; i < 90; i++) GroundMarks.Burn(new Vector3(i, 0, 0), Vector3.up, 1); Assert.AreEqual(60, GroundMarks.BurnCount); GroundMarks.Clear(); Assert.AreEqual(0, GroundMarks.BurnCount);
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(900, 1, 900)); yield return Physics(2); var ribbon = new GroundMarks.Ribbon(); for (var i = 0; i < 600; i++) ribbon.Reach(new Vector3(0, 0, i - 300), Vector3.right, 1.5f); Assert.AreEqual(260, ribbon.Count); ribbon.Remove();
        }
        static IEnumerator Physics(int steps) { for (var i = 0; i < steps; i++) yield return new WaitForFixedUpdate(); }

        [UnityTest] public IEnumerator Hit_shakes_the_driver_and_leaves_the_sight_still()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(400, 1, 400)); var eye = Track(new GameObject("Eye", typeof(Camera), typeof(AudioListener), typeof(Unity.Cinemachine.CinemachineBrain))); eye.tag = "MainCamera"; var tank = Tank("PlayerTankDetailed", Vector3.up * .1f); yield return Seconds(1); var shake = tank.GetComponent<CameraShake>(); var station = tank.GetComponent<CrewStation>();
            BattleEvents.Explode(tank.transform.position + Vector3.forward * 4, 2); Assert.Greater(shake.Strength, .4f); yield return Seconds(4); yield return null; Assert.Less(shake.Strength, .05f); station.SwitchTo(CrewRole.Gunner); yield return Seconds(1); for (var i = 0; i < 3; i++) yield return null; BattleEvents.Explode(tank.transform.position + Vector3.forward * 4, 2); yield return null;
            var rig = tank.GetComponent<CameraRig>(); Assert.Less(Vector3.Angle(eye.transform.forward, rig.SightDirection), .02f);
        }

        [Test] public void Weak_card_gets_the_simple_picture()
        { Assert.AreEqual(Quality.Full, PictureQuality.Suitable(8192, true)); Assert.AreEqual(Quality.Balanced, PictureQuality.Suitable(6000, true)); Assert.AreEqual(Quality.Saving, PictureQuality.Suitable(2048, true)); Assert.AreEqual(Quality.Saving, PictureQuality.Suitable(24000, false)); }

        [Test] public void Graphics_inside_the_processor_get_the_simple_picture_whatever_memory_they_report()
        {
            foreach (var name in new[] { "Intel(R) UHD Graphics 620", "Intel(R) Iris(R) Xe Graphics", "Intel(R) Arc(TM) Graphics", "AMD Radeon(TM) Graphics", "AMD Radeon(TM) Vega 8 Graphics", "AMD Radeon 780M Graphics", "Microsoft Basic Render Driver" }) Assert.AreEqual(Quality.Saving, PictureQuality.Suitable(16000, true, name), name);
            foreach (var name in new[] { "NVIDIA GeForce RTX 3070", "AMD Radeon RX 6800 XT", "Intel(R) Arc(TM) A770 Graphics", "Intel(R) Arc(TM) B580 Graphics" }) Assert.AreEqual(Quality.Full, PictureQuality.Suitable(12000, true, name), name);
        }

        [UnityTest] public IEnumerator Smoke_of_a_battle_is_as_thick_in_the_simple_picture()
        {
            var level = QualitySettings.GetQualityLevel(); yield return null; Look.Smoke.Clear(); PictureQuality.Use(Quality.Full); Look.Explosion(Vector3.zero, 3); var full = Look.Smoke.particleCount; Look.Smoke.Clear(); PictureQuality.Use(Quality.Saving); Look.Explosion(Vector3.zero, 3); var saving = Look.Smoke.particleCount;
            PictureQuality.Use(Quality.Full); QualitySettings.SetQualityLevel(level, true); Assert.Greater(full, 10); Assert.AreEqual(full, saving);
        }

        [UnityTest] public IEnumerator Smoke_and_sounds_do_not_touch_the_random_numbers_of_the_rules()
        {
            yield return null; Random.InitState(5); var expected = Random.value; Random.InitState(5); Look.Explosion(Vector3.zero, 3); GroundMarks.Burn(Vector3.zero, Vector3.up, 1); Sounds.Instance.Play("CannonFire", Vector3.zero); Assert.AreEqual(expected, Random.value); GroundMarks.Clear();
        }

        [UnityTest] public IEnumerator Print_survives_a_vehicle_rocking_on_the_spot()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(400, 1, 400)); var tank = Tank("EnemyScout", Vector3.up * .1f); tank.GetComponent<EnemyVehicle>().Passive = true; yield return Seconds(1); var chassis = tank.GetComponent<TankChassis>(); var trail = new VehicleTrail(chassis); var speed = typeof(TankChassis).GetProperty("SpeedKmh");
            for (var i = 0; i < 40; i++) { speed.SetValue(chassis, i % 2 == 0 ? .5f : -.5f); trail.Tick(Look, .01f); } Assert.LessOrEqual(trail.Printed, 2); trail.Remove();
        }

        /// <summary>What appears step by step has to do so under the track, where nobody sees it.</summary>
        [UnityTest] public IEnumerator Print_is_laid_under_the_track_and_not_behind_it([Values(1, -1)] int way)
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(400, 1, 400)); var tank = Tank("PlayerTankDetailed", Vector3.up * .1f); tank.GetComponent<TankCrew>().enabled = false; yield return Seconds(1); var chassis = tank.GetComponent<TankChassis>(); if (!chassis.Engine.IsOn) chassis.Engine.Toggle(); var trail = new VehicleTrail(chassis); var worst = 0f;
            for (var i = 0; i < 300; i++) { chassis.Input = new DriveInput { Throttle = way * .6f }; yield return new WaitForFixedUpdate(); trail.Tick(Look, Dt); if (i > 100) worst = Mathf.Max(worst, Mathf.Abs(tank.transform.InverseTransformPoint(trail.NewestPrint).z)); }
            var count = trail.Printed; trail.Remove(); Assert.Greater(count, 8); Assert.Less(worst, chassis.TrackLength / 2 - .5f, "metres from the middle of the track");
        }

        [UnityTest] public IEnumerator Picture_changes_at_once_and_the_rules_do_not_notice()
        {
            var level = QualitySettings.GetQualityLevel(); var tank = Tank("PlayerTankDetailed", Vector3.up); yield return Seconds(.2f); var crew = tank.GetComponent<TankCrew>(); var seen = Detection.Range(350, crew.Visibility); Assert.Greater(seen, 0);
            foreach (var q in new[] { Quality.Saving, Quality.Balanced, Quality.Full }) { PictureQuality.Use(q); yield return null; Assert.AreEqual(q, PictureQuality.Used); Assert.AreEqual(seen, Detection.Range(350, crew.Visibility)); Assert.AreEqual(q switch { Quality.Saving => "Saving", Quality.Balanced => "Balanced", _ => "PC" }, QualitySettings.names[QualitySettings.GetQualityLevel()]); }
            QualitySettings.SetQualityLevel(level, true);
        }
    }
}
