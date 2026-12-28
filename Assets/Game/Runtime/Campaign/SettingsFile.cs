using System;
using System.IO;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The settings on the disk, beside the progress and independent of it.</summary>
    public static class SettingsFile
    {
        const string Name = "nastaveni.json", Fresh = "nastaveni.nove.json";
        static GameSettings _current;

        /// <summary>The player has left the settings with something new.</summary>
        public static event Action Changed;
        internal static void Announce() => Changed?.Invoke();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Forget() => _current = null;

        /// <summary>Read at the first use. A file that cannot be read is put aside and the default settings are used.</summary>
        public static GameSettings Current => _current ??= Load();

        static string At(string name) => Path.Combine(SaveFile.Folder, name);

        static GameSettings Load()
        {
            if (SaveFile.Folder == null) return new GameSettings();
            try
            {
                if (!File.Exists(At(Name))) return new GameSettings();
                if (GameSettings.Parse(File.ReadAllText(At(Name))) is { } settings) return settings;
                File.Move(At(Name), At($"nastaveni.odlozene-{Guid.NewGuid():N}.json"));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
            return new GameSettings();
        }

        /// <summary>When the disk refuses, the settings last until the game is closed.</summary>
        public static void Save()
        {
            if (SaveFile.Folder == null) return;
            try
            {
                Directory.CreateDirectory(SaveFile.Folder);
                File.WriteAllText(At(Fresh), Current.ToJson());
                if (File.Exists(At(Name))) File.Replace(At(Fresh), At(Name), null);
                else File.Move(At(Fresh), At(Name));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void ApplyAtStart()
        {
            if (Application.isEditor || Array.IndexOf(Environment.GetCommandLineArgs(), "-benchmark") >= 0) return;
            ApplyScreen();
            PictureQuality.Apply();
        }

        /// <summary>A size the screen does not have is left alone.</summary>
        public static void ApplyScreen()
        {
            var settings = Current;
            QualitySettings.vSyncCount = settings.VSync ? 1 : 0;
            if (Application.isEditor) return;
            var mode = settings.FullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            var known = Array.Exists(Screen.resolutions, r => r.width == settings.Width && r.height == settings.Height);
            var native = Screen.currentResolution;
            if (known) Screen.SetResolution(settings.Width, settings.Height, mode);
            else if (Screen.fullScreenMode != mode) Screen.SetResolution(native.width, native.height, mode);
        }
    }
}
