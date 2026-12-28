using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Notices a vehicle that wants to move but gets nowhere.</summary>
    public sealed class ProgressWatch
    {
        readonly float _seconds, _minMeters;
        Vector3? _anchor;
        float _elapsed;

        public ProgressWatch(float seconds = 5f, float minMeters = 1.5f)
        {
            _seconds = seconds;
            _minMeters = minMeters;
        }

        /// <summary>Counts from the beginning, after something was done about it.</summary>
        public void Reset() => _anchor = null;

        public bool Tick(float dt, Vector3 position, bool wantsToMove)
        {
            if (!wantsToMove || _anchor is not { } anchor || Vector3.Distance(anchor, position) >= _minMeters)
            {
                _anchor = wantsToMove ? position : null;
                _elapsed = 0;
                return false;
            }
            _elapsed += dt;
            return _elapsed >= _seconds;
        }
    }
}
