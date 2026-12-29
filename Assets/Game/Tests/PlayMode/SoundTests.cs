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
    public class SoundTests : PlayTest
    {
        static Sounds Heard => Sounds.Instance;
        TankTurret _gun; CrewStation _station;

        IEnumerator Tank()
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(900, 1, 900)); var ears = Track(new GameObject("Ears", typeof(Camera), typeof(AudioListener))); ears.tag = "MainCamera"; ears.transform.position = new Vector3(0, 3, -8);
            var tank = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/PlayerTankDetailed.prefab"), Vector3.up * .1f, Quaternion.identity)); _gun = tank.GetComponent<TankTurret>(); _station = tank.GetComponent<CrewStation>(); yield return Seen(); Heard.Heard.Clear();
        }

        /// <summary>Time runs a hundred times faster here, a second may fit between two pictures; sounds are started once for each.</summary>
        static IEnumerator Seen() { yield return Seconds(1); for (var i = 0; i < 6; i++) yield return null; }

        [Test] public void Every_sound_is_there()
        { var bank = Resources.Load<SoundBank>("Sounds"); Assert.Greater(bank.Entries.Length, 35); foreach (var e in bank.Entries) { Assert.IsNotEmpty(e.Clips, e.Key); Assert.IsTrue(e.Clips.All(c => c), e.Key); Assert.That(e.Volume, Is.InRange(.05f, 1f)); Assert.Less(e.Near, e.Far); } }

        [UnityTest] public IEnumerator There_are_never_more_voices_than_the_limit()
        { yield return Tank(); for (var i = 0; i < 80; i++) Heard.Play("CannonFire", new Vector3(i, 0, 20)); yield return null; Assert.LessOrEqual(Heard.Voices, Sounds.MostVoices); Assert.LessOrEqual(Heard.Playing, Sounds.MostVoices); }

        [UnityTest] public IEnumerator Pause_silences_the_battle_but_not_the_buttons()
        { yield return Tank(); var scale = Time.timeScale; Time.timeScale = 0; yield return null; yield return null; Assert.IsTrue(AudioListener.pause); Heard.Signal("Click"); Assert.AreEqual("Click", Heard.Heard[0]); Time.timeScale = scale; yield return null; yield return null; Assert.IsFalse(AudioListener.pause); }

        [UnityTest] public IEnumerator Far_shot_sounds_different_from_a_near_one()
        { yield return Tank(); BattleEvents.Fire(_gun, new Vector3(0, 2, 5), Vector3.forward, AmmoType.ArmorPiercing); CollectionAssert.Contains(Heard.Heard, "CannonFire"); CollectionAssert.Contains(Heard.Heard, "Reload"); Heard.Heard.Clear(); var enemy = new GameObject("Gun").transform; Track(enemy.gameObject); BattleEvents.Fire(null, new Vector3(0, 2, 600), Vector3.back, AmmoType.ArmorPiercing); CollectionAssert.AreEqual(new[] { "CannonFar" }, Heard.Heard); }

        [UnityTest] public IEnumerator Engine_is_heard_starting_and_stopping()
        { yield return Tank(); var chassis = _gun.GetComponent<TankChassis>(); if (chassis.Engine.IsOn) { chassis.Engine.Toggle(); yield return Seen(); Heard.Heard.Clear(); } chassis.Engine.Toggle(); yield return Seen(); CollectionAssert.Contains(Heard.Heard, "EngineStart"); chassis.Engine.Toggle(); yield return Seen(); CollectionAssert.Contains(Heard.Heard, "EngineStop"); }

        [UnityTest] public IEnumerator Quiet_mode_is_quiet_and_the_normal_one_a_little_quieter_than_full_power([Values(0f, 1f)] float throttle)
        {
            yield return Tank(); _station.GetComponent<TankCrew>().enabled = false; Time.timeScale = 1; var chassis = _gun.GetComponent<TankChassis>(); if (!chassis.Engine.IsOn) chassis.Engine.Toggle(); chassis.Input = new DriveInput { Throttle = throttle, Brake = true }; var loud = new float[3];
            foreach (var mode in new[] { DriveMode.Power, DriveMode.Normal, DriveMode.Quiet }) { chassis.Engine.ShiftMode(mode - chassis.Engine.Mode); for (var until = Time.realtimeSinceStartup + 2.5f; Time.realtimeSinceStartup < until;) yield return null; loud[(int)mode] = Heard.GetComponentsInChildren<AudioSource>().Where(a => a.name is "EngineIdle" or "EngineDrive").Sum(a => a.volume); }
            Assert.Greater(loud[2], .1f); Assert.That(loud[1] / loud[2], Is.InRange(.55f, .85f), "normal"); Assert.That(loud[0] / loud[2], Is.InRange(.1f, .3f), "quiet");
        }

        [UnityTest] public IEnumerator Walls_of_the_tank_muffle_what_is_outside()
        { yield return Tank(); IEnumerator Real(float s) { for (var until = Time.realtimeSinceStartup + s; Time.realtimeSinceStartup < until;) yield return null; } yield return Real(.4f); var walls = Object.FindAnyObjectByType<AudioLowPassFilter>(); Assert.Greater(walls.cutoffFrequency, 20000); _station.SwitchTo(CrewRole.Gunner); yield return Real(.5f); Assert.Less(walls.cutoffFrequency, 3000); _station.SwitchTo(CrewRole.Driver); yield return Real(.5f); Assert.Greater(walls.cutoffFrequency, 20000); }

        [UnityTest] public IEnumerator Battle_is_silent_once_its_scene_is_gone()
        { yield return Tank(); for (var i = 0; i < 6; i++) Heard.Play("ExplosionBig", new Vector3(0, 0, 300), 1, 1); yield return null; Assert.Greater(Shots(), 3); var scene = UnityEngine.SceneManagement.SceneManager.CreateScene("Left" + Time.frameCount); yield return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene); Assert.AreEqual(0, Shots()); }
        static int Shots() => Heard.GetComponentsInChildren<AudioSource>().Count(a => a.name == "Shot" && a.isPlaying);

        [UnityTest] public IEnumerator Only_the_wind_blows_over_the_battlefield()
        { yield return Tank(); for (var until = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < until;) yield return null; var loops = Heard.GetComponentsInChildren<AudioSource>().Where(a => a.isPlaying).Select(a => a.name).ToArray(); CollectionAssert.Contains(loops, "Wind"); CollectionAssert.DoesNotContain(loops, "Birds"); }

        [UnityTest] public IEnumerator Volume_from_the_settings_counts()
        { yield return Tank(); var kept = SettingsFile.Current.Volume; SettingsFile.Current.Volume = .5f; yield return null; yield return null; Assert.AreEqual(.25f, AudioListener.volume, .01f); SettingsFile.Current.Volume = 0; yield return null; yield return null; Assert.AreEqual(0, AudioListener.volume); SettingsFile.Current.Volume = kept; }

        [UnityTest] public IEnumerator Nothing_hums_on_when_the_tank_is_gone()
        { yield return Tank(); var chassis = _gun.GetComponent<TankChassis>(); if (!chassis.Engine.IsOn) chassis.Engine.Toggle(); yield return Seconds(2); Object.Destroy(_gun.gameObject); for (var until = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < until;) yield return null; var left = Heard.GetComponentsInChildren<AudioSource>().Where(a => a.isPlaying && a.loop && a.name is not ("Wind" or "Birds")).Select(a => a.name); CollectionAssert.IsEmpty(left); }
    }
}
