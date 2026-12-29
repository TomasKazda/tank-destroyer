using System;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Runs one lesson on the map of the missions: shows its steps, slows the game down for each new hint and mends a tank that
    /// can neither shoot nor move. A lesson cannot be lost.
    /// </summary>
    [DefaultExecutionOrder(90)]
    public sealed class LessonDirector : MonoBehaviour
    {
        public const float SlowScale = .3f, SlowSeconds = 4;
        const float SecondsAfterEnd = 3.5f, IgnoreKeysSeconds = .4f;

        public VehicleHealth Player;
        [Tooltip("Found by their names")] public GameObject[] Prefabs;

        LessonScript _script;
        VehicleBuild _build;
        CrewStation _station;
        TankCrew _crew;
        PauseController _pause;
        TankTurret _turret;
        float _slowFor, _normalScale, _shownFor, _endedAt;
        int _reminders;

        /// <summary>The lesson that is running; null in missions and on the combat range.</summary>
        public static LessonDirector Active { get; private set; }
        public LessonDefinition Lesson { get; private set; }
        public LessonProgress Progress { get; private set; }
        /// <summary>Everything is done, the base comes in a moment.</summary>
        public bool Ended { get; private set; }
        /// <summary>The scene has been left.</summary>
        public bool Finished { get; private set; }
        /// <summary>Where the present step leads to; null = nowhere in particular.</summary>
        public Vector3? Goal => Ended ? null : _script?.Goal;
        /// <summary>Another step, for the record.</summary>
        public event Action<LessonStep> StepBegan;
        public event Action GivenUp;

        void Start()
        {
            if (Lesson || !GameSession.Lesson) return;
            var lesson = GameSession.Lesson;
            MissionDirector.PutPlayer(Player, lesson.PlayerStart, lesson.PlayerYaw);
            var stock = Player.GetComponent<TankTurret>().Weapons.Stock;
            Loadout.Apply(Player, GameSession.Campaign.Garage, VehicleCondition.Fresh(stock), GameSession.Campaign.Garage.Rules);
            Begin(lesson, Player);
        }

        public void Begin(LessonDefinition lesson, VehicleHealth player)
        {
            Lesson = lesson;
            Active = this;
            Player = player;
            _build = player.Build.Copy();
            _station = player.GetComponent<CrewStation>();
            _crew = player.GetComponent<TankCrew>();
            _pause = player.GetComponent<PauseController>();
            _turret = player.GetComponent<TankTurret>();
            _script = LessonScript.For(lesson.Kind);
            _script.Prepare(this, player);
            Progress = new LessonProgress(_script.Steps());
            OnStep();
        }

        public GameObject Prefab(string name) => Array.Find(Prefabs, p => p.name == name);

        void OnDestroy()
        {
            _script?.Dispose();
            if (Active == this) Active = null;
            if (_slowFor > 0) Time.timeScale = 1;
        }

        void OnStep()
        {
            _reminders = 0;
            if (Progress.Finished)
            {
                End();
                return;
            }
            StepBegan?.Invoke(Progress.Current);
            SlowDown();
        }

        /// <summary>Time to read, until the player does something.</summary>
        void SlowDown()
        {
            if (!SettingsFile.Current.SlowHints) return;
            if (_slowFor <= 0) _normalScale = Time.timeScale;
            _slowFor = SlowSeconds;
            _shownFor = 0;
            if (!_pause.IsPaused) Time.timeScale = _normalScale * SlowScale;
        }

        void NormalSpeed()
        {
            if (_slowFor <= 0) return;
            _slowFor = 0;
            Time.timeScale = _normalScale;
        }

        void Update()
        {
            if (_slowFor <= 0 || _pause.IsPaused) return;
            _shownFor += Time.unscaledDeltaTime;
            _slowFor -= Time.unscaledDeltaTime;
            if (_slowFor > 0 && !(_shownFor > IgnoreKeysSeconds && PressedAnything)) return;
            _slowFor = Mathf.Max(_slowFor, .001f);
            NormalSpeed();
        }

        static bool PressedAnything => Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
                                       || Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame);

        void FixedUpdate()
        {
            if (!Lesson || Finished) return;
            if (Ended)
            {
                if (Time.time - _endedAt >= SecondsAfterEnd) Leave();
                return;
            }
            Rescue();
            _script.Tick(Time.fixedDeltaTime);
            if (Progress.Tick(Time.fixedDeltaTime)) OnStep();
            else if (Progress.Reminders > _reminders)
            {
                _reminders = Progress.Reminders;
                Remind($"{Lesson.TextKey}.{Progress.Current.Key}");
            }
        }

        /// <summary>"Nastartuj motor: X nastartovat"</summary>
        void Remind(string step)
        {
            var texts = _station.Texts;
            var keys = texts.Has(step + ".keys") ? texts.Get(step + ".keys").Replace(" | ", ", ") : "";
            if (keys != "") Languages.Means(keys, Languages.Czech.Get(step + ".keys").Replace(" | ", ", "));
            _station.Say(keys == "" ? texts.Get(step) : texts.Get("lesson.remind", texts.Get(step), keys), true);
        }

        /// <summary>As good as new, with full kits and shells.</summary>
        public void Mend()
        {
            Player.Kits = 2;
            _crew.TakeBack();
            Player.Equip(_build);
        }

        /// <summary>The instructor mends what would end the lesson, and brings more shells.</summary>
        void Rescue()
        {
            var parts = Player.Parts;
            if (KnockOut.Helpless(parts) || _crew.Abandoned || KnockOut.MobilityLostForGood(parts, Player.Kits) || !parts.CannonWorks && Player.Kits <= 0)
            {
                Mend();
                _station.Announce("lesson.rescue");
                return;
            }
            var ammo = _turret.Ammo;
            if (ammo.Count(AmmoType.ArmorPiercing) > AmmoRack.Reserve && ammo.Count(AmmoType.HighExplosive) > 0 && ammo.Count(AmmoType.MachineGun) > 0) return;
            _turret.Resupply();
            _station.Announce("lesson.resupply");
        }

        void End()
        {
            Ended = true;
            _endedAt = Time.time;
            NormalSpeed();
            _pause.Lock();
            if (GameSession.Lesson == Lesson) GameSession.BookLesson();
        }

        /// <summary>The player gives the lesson up; nothing is lost.</summary>
        public void GiveUp()
        {
            GivenUp?.Invoke();
            Leave();
        }

        void Leave()
        {
            if (Finished) return;
            Finished = true;
            NormalSpeed();
            GameSession.LeaveLesson();
        }
    }
}
