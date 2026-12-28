using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Esc or losing the window pauses; only Esc continues. Also decides whether the mouse pointer is free.</summary>
    [RequireComponent(typeof(CrewStation), typeof(TankInput))]
    public sealed class PauseController : MonoBehaviour
    {
        CrewStation _station;
        TankInput _input;
        float _runningTimeScale = 1;

        public bool IsPaused { get; private set; }
        /// <summary>Null on the driving range, which has nothing to choose.</summary>
        public BattleSetup Battle { get; private set; }
        public MissionDirector Mission { get; private set; }
        /// <summary>Null outside the lessons.</summary>
        public LessonDirector Lesson { get; private set; }
        /// <summary>The first press asks, the second one leaves.</summary>
        public bool AsksToLeave { get; private set; }
        bool _locked;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            Battle = FindAnyObjectByType<BattleSetup>();
        }

        void OnEnable()
        {
            _input.PausePressed += Toggle;
            _input.NewBattlePressed += NewBattle;
            _input.MenuMoved += Choose;
            _input.WithdrawPressed += Leave;
            if (!Application.isEditor) Application.focusChanged += OnFocusChanged; // clicking around the Editor must not pause
        }

        void OnDisable()
        {
            _input.PausePressed -= Toggle;
            _input.NewBattlePressed -= NewBattle;
            _input.MenuMoved -= Choose;
            _input.WithdrawPressed -= Leave;
            Application.focusChanged -= OnFocusChanged;
            if (IsPaused) Time.timeScale = _runningTimeScale;
            IsPaused = false;
            Cursor.lockState = CursorLockMode.None;
        }

        void Choose(int step)
        {
            if (IsPaused && Battle && !SettingsScreen.Shown) Battle.Choose(step);
        }

        /// <summary>Withdraws from the mission, or goes back to the menu from the combat range.</summary>
        public void Leave()
        {
            if (!IsPaused || SettingsScreen.Shown || !Mission && !Battle && !Lesson) return;
            if (!AsksToLeave)
            {
                AsksToLeave = true;
                return;
            }
            Resume();
            if (Lesson) Lesson.GiveUp();
            else if (Mission) Mission.Withdraw();
            else GameSession.OpenMenu();
        }

        /// <summary>The mission is over, the player only watches.</summary>
        public void Lock()
        {
            Resume();
            _locked = true;
            _input.SetSuspended(true);
        }

        /// <summary>The player has changed their mind about leaving.</summary>
        public void StayHere() => AsksToLeave = false;

        public void NewBattle()
        {
            if (!IsPaused || !Battle || SettingsScreen.Shown) return;
            Resume(); // time has to run in the new battle
            Battle.Restart();
        }

        void Toggle()
        {
            if (SettingsScreen.Shown) SettingsScreen.Shown.Escape();
            else if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (IsPaused || _locked) return;
            Lesson = FindAnyObjectByType<LessonDirector>();
            if (Lesson && !Lesson.Lesson) Lesson = null; // the map is the same, the lesson is not
            Mission = Lesson ? null : FindAnyObjectByType<MissionDirector>();
            AsksToLeave = false;
            IsPaused = true;
            _runningTimeScale = Time.timeScale;
            Time.timeScale = 0;
            _input.SetSuspended(true);
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = _runningTimeScale;
            _input.SetSuspended(false);
        }

        public void OnFocusChanged(bool focused)
        {
            if (!focused) Pause();
        }

        void Update()
        {
            var free = IsPaused || _station.OnMap || !Application.isFocused;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
        }
    }
}
