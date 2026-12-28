using System;
using System.Collections;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Started with -benchmark: a minute of driving, 15 s in each seat and in the periscope, the result goes to the log.
    /// Without the switch it does nothing.
    /// </summary>
    public sealed class Benchmark : MonoBehaviour
    {
        const float WarmUpSeconds = 5, MeasureSeconds = 60;

        static bool Asked => Array.IndexOf(Environment.GetCommandLineArgs(), "-benchmark") >= 0;

        /// <summary>The progress of the player stays as it is.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void LeaveSavesAlone()
        {
            if (Asked) SaveFile.Folder = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfAsked()
        {
            if (Asked) new GameObject("Benchmark").AddComponent<Benchmark>();
        }

        /// <summary>The worst that can happen at once: eight vehicles around, half of them burning, and a hit every moment.</summary>
        static IEnumerator Fight(Transform tank)
        {
            if (!GameSession.Mission) yield break;
            var prefabs = GameSession.Mission.At(Difficulty.Hard).Enemies;
            for (var i = 0; i < 8; i++)
            {
                var at = tank.position + Quaternion.Euler(0, -40 + i * 12, 0) * tank.forward * (45 + i % 3 * 25);
                if (!Physics.Raycast(at + Vector3.up * 60, Vector3.down, out var ground, 120)) continue;
                var enemy = Instantiate(prefabs[i % prefabs.Length].Prefab, ground.point + Vector3.up * .3f, Quaternion.Euler(0, i * 70, 0)).GetComponent<EnemyVehicle>();
                enemy.Passive = true;
                if (i % 2 == 0) BattleEvents.Destroy(enemy, i % 4 == 0);
            }
            yield return new WaitForSeconds(2);
            var frames = new List<float>();
            float next = 0;
            for (var time = 0f; time < 12; time += Time.unscaledDeltaTime)
            {
                if (time > next)
                {
                    next = time + .35f;
                    Effects.Instance.Explosion(tank.position + tank.forward * 40 + UnityEngine.Random.insideUnitSphere * 18, 2.2f);
                }
                yield return null;
                frames.Add(Time.unscaledDeltaTime);
            }
            var (average, worst) = FrameStats.Summarize(frames);
            Debug.Log($"[benchmark] Fight with eight: average {average:0} fps, worst 1 % {worst:0} fps, {PictureQuality.Used}, particles {Effects.Instance.Alive}");
        }

        IEnumerator Start()
        {
            Application.runInBackground = true;
            SettingsFile.Current.Volume = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            var trees = Array.IndexOf(Environment.GetCommandLineArgs(), "-trees"); // tries other distances of the detailed trees
            var chosen = Array.IndexOf(Environment.GetCommandLineArgs(), "-quality");
            PictureQuality.Use(chosen >= 0 ? (Quality)int.Parse(Environment.GetCommandLineArgs()[chosen + 1]) : Quality.Full);
            if (trees >= 0) PictureDetail.Trees = int.Parse(Environment.GetCommandLineArgs()[trees + 1]) / 100f;

            // The game starts in the menu, the mission with the forest is the hardest one to draw.
            if (FindAnyObjectByType<BaseScreens>() is { } screens)
            {
                DontDestroyOnLoad(gameObject);
                GameSession.NewGame(screens.Rules, screens.Weapons.Stock);
                GameSession.StartMission(screens.Missions[0].Mission);
                while (!FindAnyObjectByType<CrewStation>()) yield return null;
            }
            var station = FindAnyObjectByType<CrewStation>();
            var tank = station.GetComponent<TankChassis>();
            var driver = station.GetComponent<AutoDriver>();
            var gunner = station.GetComponent<AutoGunner>();
            station.GetComponent<PauseController>().enabled = false; // the window may lose focus meanwhile
            var shots = 0;
            station.GetComponent<TankTurret>().CannonFired += () => shots++;
            if (!tank.Engine.IsOn) tank.Engine.Toggle();
            while (gunner.Mode != FireMode.FreeFire) gunner.CycleMode();
            station.SwitchTo(CrewRole.Navigator);
            yield return new WaitForSeconds(WarmUpSeconds);

            foreach (var point in GameSession.Mission ? GameSession.Mission.SafeRoute : FindAnyObjectByType<BattleSetup>()
                         ? new[] { new Vector3(-90, 0, -200), new Vector3(-90, 0, 0), new Vector3(60, 0, 130) } // into the middle of the enemies
                         : new[] { new Vector3(-30, 0, 30), new Vector3(60, 0, 80), new Vector3(100, 0, -20) }) driver.TryAddWaypoint(point);
            for (var ahead = 20; ahead <= 60 && station.Orders.Route.Count < 3; ahead += 10) // another map: just drive on
                driver.TryAddWaypoint(tank.transform.TransformPoint(0, 0, ahead));
            var start = tank.transform.position;
            var seats = new[] { (CrewRole.Navigator, NavigatorView.Map), (CrewRole.Navigator, NavigatorView.Periscope), (CrewRole.Gunner, NavigatorView.Map), (CrewRole.Driver, NavigatorView.Map) }; // last, driving by hand cancels the route
            foreach (var (role, view) in seats)
            {
                station.SwitchTo(role);
                if (role == CrewRole.Navigator && station.View != view) station.ToggleNavigatorView();
                var frames = new List<float>();
                for (var time = 0f; time < MeasureSeconds / seats.Length; time += Time.unscaledDeltaTime)
                {
                    if (role == CrewRole.Driver && Keyboard.current != null) InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.W));
                    yield return null;
                    frames.Add(Time.unscaledDeltaTime);
                }
                var slow = new List<string>();
                for (int i = 0, last = -1; i < frames.Count; i++)
                    if (frames[i] > 1 / 60f && (last < 0 || i - last > 30)) slow.Add($"{(last = i)}:{frames[i] * 1000:0}ms");
                if (slow.Count > 0) Debug.Log($"[benchmark] slow frames: {string.Join(" ", slow.GetRange(0, Mathf.Min(12, slow.Count)))} of {frames.Count}");
                var (average, worst) = FrameStats.Summarize(frames);
                Debug.Log($"[benchmark] {role} {view}: average {average:0} fps, worst 1 % {worst:0} fps, {Screen.width}x{Screen.height}, {PictureQuality.Used}, particles {Effects.Instance.Alive}");
            }
            yield return Fight(tank.transform);
            Debug.Log($"[benchmark] drove {Vector3.Distance(start, tank.transform.position):0} m from start, "
                      + $"waypoints left {station.Orders.Route.Count}, shots {shots}, GPU {SystemInfo.graphicsDeviceName}");
            Application.Quit();
        }
    }
}
