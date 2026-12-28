using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    public enum Quality { Auto, Saving, Balanced, Full }

    /// <summary>Auto = the one Windows speaks.</summary>
    public enum Language { Auto, Czech, English, Russian, Ukrainian }

    /// <summary>What the player has set up for himself. Has nothing to do with the progress in the game.</summary>
    [Serializable]
    public sealed class GameSettings
    {
        public const float Slowest = .2f, Fastest = 3;

        [Tooltip("Of the mouse, 1 = as made")] public float LookSpeed = 1, AimSpeed = 1;
        public bool InvertY;
        /// <summary>0 = whatever the screen has.</summary>
        public int Width, Height;
        public bool FullScreen = true, VSync = true;
        public Language Language;
        /// <summary>How rich the picture is; not chosen = by the graphics card.</summary>
        public Quality Quality;
        [Tooltip("0 to 1")] public float Volume = .75f, BattleVolume = 1, AmbientVolume = .5f, SignalVolume = 1;
        /// <summary>One piece of advice when something happens for the first time; notes at the mouse; slow time for a new hint.</summary>
        public bool Tips = true, Tooltips = true, SlowHints = true;
        /// <summary>Changed keys as the input system writes them, empty = the default ones.</summary>
        public string Keys = "";
        /// <summary>Advice that has been given already.</summary>
        public string[] Seen = Array.Empty<string>();

        public string ToJson() => JsonUtility.ToJson(this, true);

        /// <returns>Null when the text makes no sense. Values out of range are put right.</returns>
        public static GameSettings Parse(string json)
        {
            GameSettings settings;
            try
            {
                settings = JsonUtility.FromJson<GameSettings>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
            settings?.PutRight();
            return settings;
        }

        void PutRight()
        {
            LookSpeed = Speed(LookSpeed);
            AimSpeed = Speed(AimSpeed);
            if (Width < 640 || Height < 480) Width = Height = 0;
            if (Language is < Language.Auto or > Language.Ukrainian) Language = Language.Auto;
            if (Quality is < Quality.Auto or > Quality.Full) Quality = Quality.Auto;
            (Volume, BattleVolume, AmbientVolume, SignalVolume) = (Loud(Volume, .75f), Loud(BattleVolume), Loud(AmbientVolume, .5f), Loud(SignalVolume));
            Keys ??= "";
            Seen ??= Array.Empty<string>();
        }

        static float Loud(float value, float made = 1) => float.IsNaN(value) || value < 0 ? made : Mathf.Min(1, value);

        static float Speed(float value) => float.IsNaN(value) || value <= 0 ? 1 : Mathf.Clamp(value, Slowest, Fastest);
    }
}
