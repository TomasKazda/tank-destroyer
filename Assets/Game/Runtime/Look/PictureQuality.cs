using System;
using System.Text.RegularExpressions;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Three levels of the picture. Only what is drawn changes; how far anybody sees is decided by the rules, and what hides
    /// a vehicle (bushes, woods, houses, banks, the smoke of explosions and wrecks) is the same on every level.
    /// </summary>
    public static class PictureQuality
    {
        /// <summary>Graphics inside the processor report the memory of the whole computer as their own. The names are those of Intel (but not its Arc cards) and AMD.</summary>
        static readonly Regex BuiltIn = new(@"Intel(?!.*Arc.*\b[AB]\d{3})|Radeon(\(TM\))?\s+(Graphics|Vega \d+ Graphics|\d{3}M\b)|Microsoft Basic", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        const int SavingBelowMb = 3500, BalancedBelowMb = 7000;

        /// <summary>The level in use.</summary>
        public static Quality Used { get; private set; } = Quality.Full;

        /// <summary>By the memory of the graphics card; a card that cannot draw plants in groups gets the simplest one.</summary>
        public static Quality Suitable() => Suitable(SystemInfo.graphicsMemorySize, SystemInfo.supportsInstancing, SystemInfo.graphicsDeviceName);

        internal static Quality Suitable(int memoryMb, bool instancing, string card = "") => !instancing || BuiltIn.IsMatch(card) || memoryMb < SavingBelowMb ? Quality.Saving : memoryMb < BalancedBelowMb ? Quality.Balanced : Quality.Full;

        /// <summary>What the player has chosen.</summary>
        public static void Apply() => Use(SettingsFile.Current.Quality);

        public static void Use(Quality quality)
        {
            Used = quality == Quality.Auto ? Suitable() : quality;
            (PictureDetail.Grass, PictureDetail.GrassShare, PictureDetail.Trees, PictureDetail.Particles) = Used switch
            {
                Quality.Saving => (.4f, .5f, .45f, .45f), Quality.Balanced => (.75f, .75f, .75f, .75f), _ => (1f, 1f, 1f, 1f)
            };
            var level = Array.IndexOf(QualitySettings.names, Used switch { Quality.Saving => "Saving", Quality.Balanced => "Balanced", _ => "PC" });
            if (level < 0 || QualitySettings.GetQualityLevel() == level) return;
            var sync = QualitySettings.vSyncCount; // belongs to another switch
            QualitySettings.SetQualityLevel(level, true);
            QualitySettings.vSyncCount = sync;
        }
    }
}
