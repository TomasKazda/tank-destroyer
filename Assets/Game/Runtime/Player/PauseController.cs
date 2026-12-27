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

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
        }

        void OnEnable()
        {
            _input.PausePressed += Toggle;
            if (!Application.isEditor) Application.focusChanged += OnFocusChanged; // clicking around the Editor must not pause
        }

        void OnDisable()
        {
            _input.PausePressed -= Toggle;
            Application.focusChanged -= OnFocusChanged;
            if (IsPaused) Time.timeScale = _runningTimeScale;
            IsPaused = false;
            Cursor.lockState = CursorLockMode.None;
        }

        void Toggle()
        {
            if (IsPaused) Resume();
            else Pause();
        }

        public void Pause()
        {
            if (IsPaused) return;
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
