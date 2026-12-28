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
        public static Difficulty Difficulty { get; private set; }
        /// <summary>The lesson being played; never together with a mission.</summary>
        public static LessonDefinition Lesson { get; private set; }
        /// <summary>The base opens with the lessons, or with the workshop when the last lesson leads there.</summary>
        public static LessonDefinition LastLesson { get; set; }
        /// <summary>What the last lesson has just paid.</summary>
        public static int LessonPaid { get; private set; }
        /// <summary>The base opens with the debriefing of the last mission.</summary>
        public static bool ShowDebriefing { get; set; }

        public static event Action<MissionResult> MissionFinished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            Campaign = null;
            Mission = null;
            Lesson = LastLesson = null;
            LessonPaid = 0;
            BackToLessons = false;
            Difficulty = Difficulty.Easy;
            ShowDebriefing = false;
            MissionFinished = null;
            Notice = null;
            _saves = true;
        }

        /// <summary>Text key of something the player should know about the saved progress; null = nothing.</summary>
        public static string Notice { get; private set; }
        /// <summary>The last save went through, closing the game loses nothing.</summary>
        public static bool Saved => _saves && SaveFile.Folder != null;
        static bool _saves = true;
        /// <summary>The campaign comes from the disk, for the record of the session.</summary>
        public static bool Loaded { get; private set; }

        public static void NewGame(EconomyRules rules, int[] stock, GarageRules prices = null, CombatRules combat = null)
        {
            Campaign = new CampaignState(rules, stock, prices, combat);
            Notice = null;
            Loaded = false;
            KeepSaved();
        }

        /// <summary>Goes on from the disk, once after the game starts.</summary>
        public static void LoadGame(Func<string, MissionDefinition> find, EconomyRules rules, int[] stock, GarageRules prices, CombatRules combat)
        {
            var result = SaveFile.Load(out var data);
            Notice = result switch { LoadResult.FromBackup => "save.from_backup", LoadResult.Damaged => "save.damaged", LoadResult.Newer => "save.newer", _ => null };
            if (result is not (LoadResult.Ok or LoadResult.FromBackup)) return;
            Campaign = CampaignState.From(data, find, rules, stock, prices, combat);
            Loaded = true;
            KeepSaved();
        }

        static void KeepSaved()
        {
            Campaign.Changed += Save;
            Save();
        }

        static void Save()
        {
            _saves = SaveFile.Save(Campaign.ToSave());
            if (!_saves) Notice = "save.failed";
            else if (Notice == "save.failed") Notice = null;
        }

        /// <summary>A locked difficulty or a damaged tank starts nothing.</summary>
        public static void StartMission(MissionDefinition mission, Difficulty difficulty = Difficulty.Easy)
        {
            if (!Campaign.CanStart || !Campaign.IsUnlocked(mission, difficulty)) return;
            Mission = mission;
            Difficulty = difficulty;
            ShowDebriefing = false;
            Campaign.Begin(mission, difficulty);
            Load("Mission");
        }

        /// <summary>Open to a damaged tank too, it gets a mended copy.</summary>
        public static void StartLesson(LessonDefinition lesson)
        {
            if (Campaign == null || !lesson) return;
            Lesson = lesson;
            LessonPaid = 0;
            ShowDebriefing = false;
            Load("Mission");
        }

        /// <summary>Paid at once, whatever the player does with the last seconds.</summary>
        public static void BookLesson()
        {
            if (Lesson) LessonPaid = Campaign.FinishLesson(Lesson.TextKey, Lesson.Reward);
        }

        /// <summary>Finished or given up.</summary>
        public static void LeaveLesson()
        {
            if (!Lesson) return;
            LastLesson = Lesson;
            Lesson = null;
            Load("Base");
        }

        /// <summary>Paid and saved the moment the mission is decided, whatever the player does with the last seconds.</summary>
        public static void BookResult(MissionResult result, VehicleCondition tank)
        {
            if (Mission == null || ShowDebriefing) return;
            Campaign.Finish(result, tank);
            ShowDebriefing = true;
            MissionFinished?.Invoke(result);
        }

        public static void ReturnToBase()
        {
            if (Mission == null) return;
            Mission = null;
            Load("Base");
        }

        /// <summary>The combat range belongs to the lessons and leads back there.</summary>
        public static bool BackToLessons { get; set; }

        public static void OpenRange() => Load("CombatRange");

        public static void OpenMenu()
        {
            BackToLessons = Campaign != null;
            Mission = null;
            ShowDebriefing = false;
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
