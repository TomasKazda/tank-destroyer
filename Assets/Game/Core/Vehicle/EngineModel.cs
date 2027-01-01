using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    public enum DriveMode { Quiet, Normal, Power }

    [Serializable]
    public sealed class EngineTuning
    {
        public float QuietSpeed = .35f, NormalSpeed = .75f, PowerSpeed = 1f;
        public float QuietPower = .5f, NormalPower = .8f, PowerPower = 1f;
        public float HeatSeconds = 25f, CoolSeconds = 40f, OverheatedPower = .6f, RecoverHeat = .5f;

        /// <summary>Share of the top speed a mode allows.</summary>
        public float SpeedLimit(DriveMode mode) => mode switch { DriveMode.Quiet => QuietSpeed, DriveMode.Normal => NormalSpeed, _ => PowerSpeed };
    }

    public sealed class EngineModel
    {
        readonly EngineTuning _tuning;

        public EngineModel(EngineTuning tuning) => _tuning = tuning;

        public bool IsOn { get; private set; }
        public DriveMode Mode { get; private set; } = DriveMode.Normal;
        public float Heat { get; private set; }
        public bool Overheated { get; private set; }

        public float PowerFactor
        {
            get
            {
                if (!IsOn) return 0;
                var power = Mode switch
                {
                    DriveMode.Quiet => _tuning.QuietPower,
                    DriveMode.Normal => _tuning.NormalPower,
                    _ => _tuning.PowerPower
                };
                return Overheated ? Mathf.Min(power, _tuning.OverheatedPower) : power;
            }
        }

        public float SpeedLimitFactor => _tuning.SpeedLimit(Mode);

        public void Toggle() => IsOn = !IsOn;

        public void ShiftMode(int step) =>
            Mode = (DriveMode)Mathf.Clamp((int)Mode + step, (int)DriveMode.Quiet, (int)DriveMode.Power);

        public void Tick(float dt, float load01)
        {
            var heating = IsOn && Mode == DriveMode.Power && load01 > 0;
            Heat = Mathf.Clamp01(Heat + (heating ? dt * load01 / _tuning.HeatSeconds : -dt / _tuning.CoolSeconds));
            if (Heat >= 1f) Overheated = true;
            else if (Heat < _tuning.RecoverHeat) Overheated = false;
        }
    }
}
