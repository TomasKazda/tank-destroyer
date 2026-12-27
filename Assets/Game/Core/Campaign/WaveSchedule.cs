namespace TankDestroyer.Core
{
    /// <summary>The next wave comes shortly after the last one is out, or after a time limit so that nothing can block it.</summary>
    public sealed class WaveSchedule
    {
        readonly int _waves;
        readonly float _timeout, _pause;
        float _running, _calm;

        public WaveSchedule(int waves, float timeout, float pause)
        {
            _waves = waves;
            _timeout = timeout;
            _pause = pause;
        }

        public int Current { get; private set; } = 1;

        /// <returns>True at the moment the next wave arrives.</returns>
        public bool Tick(float dt, int aliveInWave)
        {
            if (Current >= _waves) return false;
            _running += dt;
            _calm = aliveInWave == 0 ? _calm + dt : 0;
            if (_calm < _pause && _running < _timeout) return false;
            Current++;
            _running = _calm = 0;
            return true;
        }
    }
}
