using System;
using System.Collections.Generic;

namespace TankDestroyer.Core
{
    /// <summary>A panel of the screen the hint points at.</summary>
    public enum HintSpot { None, Crew, Ammo, Vehicle, Objective, SmallMap, Drive }

    public sealed class LessonStep
    {
        /// <summary>Part of the text key: the title, ".text" and ".keys".</summary>
        public string Key;
        public HintSpot Spot;
        /// <summary>Prepares targets and the like when the step comes up.</summary>
        public Action Begin;
        public Func<bool> Done;
    }

    /// <summary>
    /// Goes through the steps of a lesson. A step only asks whether its goal is reached, never how, so nothing the player does
    /// in another order can stop the lesson.
    /// </summary>
    public sealed class LessonProgress
    {
        public const float PraiseSeconds = .9f, RemindSeconds = 25;

        readonly IReadOnlyList<LessonStep> _steps;
        float _praise, _idle;
        bool _fresh;

        public LessonProgress(IReadOnlyList<LessonStep> steps)
        {
            _steps = steps;
            Enter(0);
        }

        /// <summary>From 0; equals Count when everything is done.</summary>
        public int Index { get; private set; }
        public int Count => _steps.Count;
        public bool Finished => Index >= Count;
        public LessonStep Current => Finished ? null : _steps[Index];
        /// <summary>The step has just been done, the next one comes in a moment.</summary>
        public bool Praises => _praise > 0;
        /// <summary>How many times the player has been reminded of this step.</summary>
        public int Reminders { get; private set; }

        void Enter(int index)
        {
            Index = index;
            (_praise, _idle, Reminders, _fresh) = (0, 0, 0, true);
            Current?.Begin?.Invoke();
        }

        /// <returns>True when another step has come up, or the last one is done.</returns>
        public bool Tick(float dt)
        {
            if (Finished) return false;
            if (_praise > 0)
            {
                _praise -= dt;
                if (_praise > 0) return false;
                Enter(Index + 1);
                return true;
            }
            if (Current.Done())
            {
                if (!_fresh)
                {
                    _praise = PraiseSeconds;
                    return false;
                }
                Enter(Index + 1); // the player already knows this one
                return true;
            }
            _fresh = false;
            _idle += dt;
            if (_idle < RemindSeconds) return false;
            _idle = 0;
            Reminders++;
            return false;
        }
    }
}
