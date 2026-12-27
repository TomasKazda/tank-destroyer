using System;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TankDestroyer.Game
{
    /// <summary>What survives a change of scene: the campaign, the mission being played and what the base should show.</summary>
    public static class GameSession
    {
        const string Scenes = "Assets/Game/Scenes/";

        /// <summary>Null until a new game starts.</summary>
        public static CampaignState Campaign { get; private set; }
        /// <summary>The mission the battle scene should run; null = none chosen.</summary>
        public static MissionDefinition Mission { get; private set; }
        /// <summary>The base opens with the debriefing of the last mission.</summary>
        public static bool ShowDebriefing { get; set; }
        /// <summary>The base opens with the choice of missions instead of the menu.</summary>
        public static bool ShowBase { get; set; }

        public static event Action<MissionDefinition> MissionStarted;
        public static event Action<MissionResult> MissionFinished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Campaign = null;
            Mission = null;
            ShowDebriefing = ShowBase = false;
            MissionStarted = null;
            MissionFinished = null;
        }

        public static void NewGame(EconomyRules rules, int[] stock) => Campaign = new CampaignState(rules, stock);

        public static void StartMission(MissionDefinition mission)
        {
            if (!Campaign.CanStart) return;
            Mission = mission;
            Campaign.Begin(mission);
            MissionStarted?.Invoke(mission);
            Load("Mission");
        }

        public static void FinishMission(MissionResult result, VehicleCondition tank)
        {
            if (Mission == null) return;
            Mission = null;
            Campaign.Finish(result, tank);
            MissionFinished?.Invoke(result);
            ShowDebriefing = true;
            Load("Base");
        }

        public static void OpenRange() => Load("CombatRange");

        public static void OpenMenu()
        {
            Mission = null;
            ShowDebriefing = ShowBase = false;
            Load("Base");
        }

        static void Load(string scene)
        {
            Time.timeScale = 1;
            var path = $"{Scenes}{scene}.unity";
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single)); // need not be in the build list
#else
            SceneManager.LoadScene(path);
#endif
        }
    }
}
