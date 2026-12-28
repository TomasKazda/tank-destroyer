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

        IEnumerator Start()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;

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
                var (average, worst) = FrameStats.Summarize(frames);
                Debug.Log($"[benchmark] {role} {view}: average {average:0} fps, worst 1 % {worst:0} fps, {Screen.width}x{Screen.height}");
            }
            Debug.Log($"[benchmark] drove {Vector3.Distance(start, tank.transform.position):0} m from start, "
                      + $"waypoints left {station.Orders.Route.Count}, shots {shots}, GPU {SystemInfo.graphicsDeviceName}");
            Application.Quit();
        }
    }
}
