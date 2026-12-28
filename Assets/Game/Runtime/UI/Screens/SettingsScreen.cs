using System;
using System.Collections.Generic;
using System.Linq;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    public enum SettingsTab { Controls, Screen, Sound, Hints }

    /// <summary>The same page in the menu and in the pause: mouse and keys, picture, sound, hints.</summary>
    public sealed class SettingsScreen : MonoBehaviour
    {
        const float IgnoreClicksSeconds = .3f, KeepSeconds = 10;
        static readonly Color Row = new(.24f, .26f, .24f, 1), Grey = new(.75f, .78f, .75f);

        TextTable _texts;
        Action _closed;
        RectTransform _page;
        TMP_Text _countdown;
        float _builtAt, _keepUntil;
        string _listening, _note, _opened;
        bool _noteIsBad;
        List<Vector2Int> _sizes;
        Vector2Int _size;
        bool _full;
        (int width, int height, bool full) _before;

        /// <summary>The page that is open now; null = none. Keys belong to it.</summary>
        public static SettingsScreen Shown { get; private set; }
        public SettingsTab Tab { get; private set; }
        /// <summary>The next key goes to this action.</summary>
        public bool Listens => _listening != null;
        public bool AsksToKeep => _keepUntil > 0;

        static GameSettings Settings => SettingsFile.Current;

        public static SettingsScreen Open(Transform parent, TextTable texts, Action closed)
        {
            var area = Ui.Rect("Settings", parent, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            var room = ((RectTransform)parent).rect;
            if (room.width > 0) area.localScale = Vector3.one * Mathf.Min(1, room.width / 1920, room.height / 1080);
            var screen = area.gameObject.AddComponent<SettingsScreen>();
            screen._texts = texts;
            screen._closed = closed;
            screen._sizes = Screen.resolutions.Select(r => new Vector2Int(r.width, r.height)).Distinct().OrderBy(r => r.x * r.y).ToList();
            screen._size = new Vector2Int(Screen.width, Screen.height);
            if (!screen._sizes.Contains(screen._size)) screen._sizes.Add(screen._size);
            screen._full = FullNow;
            screen._opened = Settings.ToJson();
            Shown = screen;
            screen.Build();
            return screen;
        }

        void OnDestroy()
        {
            if (AsksToKeep) TakeBack();
            if (Shown == this) Shown = null;
        }

        /// <summary>Alt+F4 with the settings open.</summary>
        void OnApplicationQuit()
        {
            if (AsksToKeep) TakeBack();
            SettingsFile.Save();
        }

        string T(string key, params object[] args) => _texts.Get(key, args);

        /// <summary>One step back: out of the choice of a key, or out of the page.</summary>
        public void Escape()
        {
            if (Listens)
            {
                _listening = null;
                Build();
            }
            else Close();
        }

        void Close()
        {
            if (AsksToKeep) TakeBack();
            SettingsFile.Save();
            if (Settings.ToJson() != _opened) SettingsFile.Announce();
            Shown = null;
            Destroy(gameObject);
            _closed();
        }

        void Build()
        {
            if (_page)
            {
                _page.gameObject.SetActive(false);
                Destroy(_page.gameObject);
            }
            _builtAt = Time.unscaledTime;
            _countdown = null;
            _page = Ui.Rect("Page", transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            BaseScreens.Label(_page, $"<b>{T("settings.title")}</b>", 60, 36, 900, 54);
            if (AsksToKeep)
            {
                var box = BaseScreens.Box(_page, "Keep", 510, 380, 900, 260, .95f);
                BaseScreens.Label(box, $"<b>{T("settings.keep")}</b>", 40, 30, 820, 30, align: TextAlignmentOptions.Top);
                _countdown = BaseScreens.Label(box, "", 40, 86, 820, 23, Grey, TextAlignmentOptions.Top);
                Button(box, "KeepYes", T("settings.keep.yes"), 40, 160, 400, Keep, true);
                Button(box, "KeepNo", T("settings.keep.no"), 460, 160, 400, TakeBack);
                return;
            }
            for (var tab = SettingsTab.Controls; tab <= SettingsTab.Hints; tab++)
            {
                var open = tab;
                Button(_page, "Tab_" + tab, T("settings.tab." + tab.ToString().ToLowerInvariant()), 60 + 235 * (int)tab, 122, 225, () =>
                {
                    (Tab, _listening, _note) = (open, null, null);
                    Build();
                }, Tab == tab, 54);
            }
            switch (Tab)
            {
                case SettingsTab.Controls: Mouse(); Keys(); break;
                case SettingsTab.Screen: Picture(); break;
                case SettingsTab.Sound: Volumes(); break;
                default: Hints(); break;
            }
            Button(_page, "Back", T("settings.back"), 60, 910, 300, Close, true);
        }

        Button Button(Transform parent, string name, string text, float x, float y, float width, Action click, bool main = false, float height = 64, bool enabled = true) =>
            UiButton.Add(parent, name, text, new Vector2(x, -y), new Vector2(width, height), main, enabled, () =>
            {
                if (Time.unscaledTime - _builtAt >= IgnoreClicksSeconds) click(); // the second half of a double click
            });

        void Switch(Transform box, string name, float y, bool on, Action<bool> set)
        {
            BaseScreens.Label(box, T("settings." + name), 30, y + 8, 560, 23);
            Button(box, "Switch_" + name, T(on ? "settings.on" : "settings.off"), 640, y, 210, () =>
            {
                set(!on);
                Build();
            }, on, 46);
        }

        void Mouse()
        {
            var box = BaseScreens.Box(_page, "Mouse", 60, 190, 880, 690);
            BaseScreens.Label(box, $"<b>{T("settings.mouse")}</b>", 30, 16, 400, 26);
            Slide(box, "look", 66, Settings.LookSpeed, v => Settings.LookSpeed = v);
            Slide(box, "aim", 128, Settings.AimSpeed, v => Settings.AimSpeed = v);
            Switch(box, "invert", 190, Settings.InvertY, v => Settings.InvertY = v);
            BaseScreens.Label(box, T("settings.keys.note"), 30, 270, 820, 22, Grey, lines: 2);
            if (_note != null) BaseScreens.Label(box, _note, 30, 360, 820, 23, _noteIsBad ? DamagePanel.Worse : DamagePanel.Good, lines: 3);
        }

        void Slide(Transform box, string name, float y, float value, Action<float> set, float least = GameSettings.Slowest, float most = GameSettings.Fastest)
        {
            const float left = 340, width = 380;
            BaseScreens.Label(box, T("settings." + name), 30, y + 2, 300, 23);
            var shown = BaseScreens.Label(box, "", 740, y + 2, 110, 23, align: TextAlignmentOptions.TopRight);
            void Write(float v) => shown.text = $"<b>{T("workshop.percent", v * 100)}</b>";
            Write(value);

            var rect = Ui.Rect("Slider_" + name, box, Vector2.up, new Vector2(left, -y), new Vector2(width, 38));
            rect.gameObject.AddComponent<Image>().color = Color.clear; // takes the mouse anywhere along the bar
            var bar = Ui.Rect("Bar", rect, new Vector2(0, .5f), Vector2.zero, new Vector2(width, 8));
            Ui.Fill(bar, new Color(.35f, .38f, .35f));
            var fill = Ui.Rect("Fill", bar, Vector2.zero, Vector2.zero, Vector2.zero);
            Ui.Fill(fill, Ui.Accent);
            var room = Ui.Rect("Room", rect, Vector2.zero, Vector2.zero, new Vector2(width, 38));
            var handle = Ui.Rect("Handle", room, new Vector2(.5f, .5f), Vector2.zero, new Vector2(16, 0));
            Ui.Fill(handle, Color.white);
            var slider = rect.gameObject.AddComponent<Slider>();
            (slider.fillRect, slider.handleRect) = (fill, handle);
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            (slider.minValue, slider.maxValue, slider.wholeNumbers) = (least * 20, most * 20, true); // steps of 5 %
            slider.value = Mathf.Round(value * 20);
            slider.onValueChanged.AddListener(v =>
            {
                set(v / 20);
                Write(v / 20);
            });
        }

        void Keys()
        {
            const int column = 11;
            var box = BaseScreens.Box(_page, "Keys", 970, 190, 890, 690);
            BaseScreens.Label(box, $"<b>{T("settings.keys")}</b>", 30, 16, 400, 26);
            BaseScreens.Label(box, T("settings.keys.how"), 400, 22, 460, 18, Grey, TextAlignmentOptions.TopRight);
            for (var i = 0; i < Controls.Changeable.Length; i++)
            {
                var id = Controls.Changeable[i].id;
                float x = 30 + 425 * (i / column), y = 66 + 55 * (i % column);
                var waits = _listening == id;
                BaseScreens.Label(box, T(NameOf(id)), x, y + 8, 260, 19, waits ? Ui.Accent : Ui.Bright);
                var button = Button(box, "Key_" + id, "", x + 262, y, 145, () =>
                {
                    (_listening, _note) = (id, null);
                    Build();
                }, waits, 44);
                BaseScreens.Label(button.transform, $"<b>{(waits ? T("settings.press") : Controls.Name(id, _texts))}</b>", 0, 9, 145, 17, waits ? Ui.Ink : Ui.Bright, TextAlignmentOptions.Top);
            }
            Button(_page, "Defaults", T("settings.defaults"), 1450, 910, 410, () =>
            {
                Controls.Overrides = Settings.Keys = "";
                (Settings.LookSpeed, Settings.AimSpeed, Settings.InvertY) = (1, 1, false);
                (_listening, _note, _noteIsBad) = (null, T("settings.defaults.done"), false);
                Build();
            });
        }

        static string NameOf(string id) => "settings.key." + id.ToLowerInvariant().Replace('/', '.').Replace(':', '.');

        /// <summary>The player may have switched it by Alt and Enter.</summary>
        static bool FullNow => Application.isEditor ? Settings.FullScreen : Screen.fullScreenMode != FullScreenMode.Windowed;

        /// <summary>A window as large as the desktop would have its edges outside.</summary>
        internal static List<Vector2Int> Fitting(IEnumerable<Vector2Int> sizes, bool full, Vector2Int desktop) =>
            sizes.Where(s => full || s.x < desktop.x && s.y < desktop.y).ToList();

        List<Vector2Int> Sizes => Fitting(_sizes, _full, new Vector2Int(Display.main.systemWidth, Display.main.systemHeight)) is { Count: > 0 } some ? some : _sizes;

        void Picture()
        {
            var sizes = Sizes;
            if (!sizes.Contains(_size)) _size = sizes[^1];
            var box = BaseScreens.Box(_page, "Picture", 60, 190, 880, 690);
            BaseScreens.Label(box, T("settings.size"), 30, 24, 300, 23);
            var at = sizes.IndexOf(_size);
            Button(box, "Smaller", "←", 440, 16, 60, () => Size(at - 1), height: 46, enabled: at > 0);
            BaseScreens.Label(box, $"<b>{T("settings.size.value", _size.x, _size.y)}</b>", 505, 24, 280, 23, align: TextAlignmentOptions.Top);
            Button(box, "Larger", "→", 790, 16, 60, () => Size(at + 1), height: 46, enabled: at < sizes.Count - 1);
            BaseScreens.Label(box, T("settings.mode"), 30, 88, 300, 23);
            Button(box, "Mode", T(_full ? "settings.mode.full" : "settings.mode.window"), 440, 80, 410, () =>
            {
                _full = !_full;
                Build();
            }, height: 46);
            var changed = _size != new Vector2Int(Screen.width, Screen.height) || _full != FullNow;
            Button(box, "Apply", T("settings.apply"), 440, 144, 410, Apply, changed, 54, changed);
            Switch(box, "vsync", 236, Settings.VSync, v =>
            {
                Settings.VSync = v;
                QualitySettings.vSyncCount = v ? 1 : 0;
            });
            BaseScreens.Label(box, T("settings.vsync.note"), 30, 296, 820, 20, Grey, lines: 2);

            var quality = Settings.Quality;
            BaseScreens.Label(box, T("settings.quality"), 30, 384, 300, 23);
            Button(box, "Simpler", "←", 440, 376, 60, () => Choose(quality - 1), height: 46, enabled: quality > Quality.Auto);
            BaseScreens.Label(box, $"<b>{T(NameOf(quality))}</b>", 505, 384, 280, 23, align: TextAlignmentOptions.Top);
            Button(box, "Richer", "→", 790, 376, 60, () => Choose(quality + 1), height: 46, enabled: quality < Quality.Full);
            BaseScreens.Label(box, quality == Quality.Auto ? T("settings.quality.auto.note", T(NameOf(PictureQuality.Suitable()))) : T("settings.quality.note"), 30, 440, 820, 20, Grey, lines: 3);

            var language = Settings.Language;
            BaseScreens.Label(box, T("settings.language"), 30, 548, 300, 23);
            Button(box, "PreviousLanguage", "←", 380, 540, 60, () => Speak(language - 1), height: 46, enabled: language > Language.Auto);
            BaseScreens.Label(box, $"<b>{(language == Language.Auto ? T("settings.language.auto", Languages.NameOf(Languages.Suitable())) : Languages.NameOf(language))}</b>", 445, 548, 340, 21, align: TextAlignmentOptions.Top);
            Button(box, "NextLanguage", "→", 790, 540, 60, () => Speak(language + 1), height: 46, enabled: language < Language.Ukrainian);

            void Speak(Language chosen)
            {
                Settings.Language = chosen;
                Languages.Apply();
                Build();
            }

            string NameOf(Quality q) => "settings.quality." + q.ToString().ToLowerInvariant();

            void Choose(Quality chosen)
            {
                Settings.Quality = chosen;
                PictureQuality.Apply();
                Build();
            }

            void Size(int index)
            {
                _size = sizes[Mathf.Clamp(index, 0, sizes.Count - 1)];
                Build();
            }
        }

        void Volumes()
        {
            var box = BaseScreens.Box(_page, "Sound", 60, 190, 880, 690);
            Slide(box, "volume", 24, Settings.Volume, v => Settings.Volume = v, 0, 1);
            Slide(box, "volume.battle", 96, Settings.BattleVolume, v => Settings.BattleVolume = v, 0, 1);
            Slide(box, "volume.ambient", 158, Settings.AmbientVolume, v => Settings.AmbientVolume = v, 0, 1);
            Slide(box, "volume.signals", 220, Settings.SignalVolume, v => Settings.SignalVolume = v, 0, 1);
            BaseScreens.Label(box, T("settings.volume.note"), 30, 292, 820, 20, Grey, lines: 3);
        }

        void Apply()
        {
            _before = (Screen.width, Screen.height, FullNow);
            _keepUntil = Time.unscaledTime + KeepSeconds;
            Use(_size.x, _size.y, _full);
            Build();
        }

        static void Use(int width, int height, bool full)
        {
            (Settings.Width, Settings.Height, Settings.FullScreen) = (width, height, full);
            if (!Application.isEditor) Screen.SetResolution(width, height, full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        void Keep()
        {
            _keepUntil = 0;
            SettingsFile.Save();
            Build();
        }

        /// <summary>A picture nobody can see goes back by itself.</summary>
        void TakeBack()
        {
            _keepUntil = 0;
            Use(_before.width, _before.height, _before.full);
            _size = new Vector2Int(_before.width, _before.height);
            _full = _before.full;
            if (_page) Build();
        }

        void Hints()
        {
            var box = BaseScreens.Box(_page, "Hints", 60, 190, 880, 690);
            Switch(box, "tips", 16, Settings.Tips, v => Settings.Tips = v);
            BaseScreens.Label(box, T("settings.tips.note"), 30, 72, 820, 20, Grey, lines: 2);
            Switch(box, "tooltips", 150, Settings.Tooltips, v => Settings.Tooltips = v);
            BaseScreens.Label(box, T("settings.tooltips.note"), 30, 206, 820, 20, Grey, lines: 2);
            Switch(box, "slow", 284, Settings.SlowHints, v => Settings.SlowHints = v);
            BaseScreens.Label(box, T("settings.slow.note"), 30, 340, 820, 20, Grey, lines: 2);
            var none = Settings.Seen.Length == 0;
            Button(box, "Forget", T(none ? "settings.forget.done" : "settings.forget"), 30, 430, 820, () =>
            {
                Settings.Seen = Array.Empty<string>();
                Build();
            }, enabled: !none);
        }

        void Update()
        {
            if (AsksToKeep)
            {
                var left = _keepUntil - Time.unscaledTime;
                if (left <= 0) TakeBack();
                else _countdown.text = T("settings.keep.left", Mathf.CeilToInt(left));
                return;
            }
            if (!Listens || Keyboard.current == null) return;
            foreach (var key in Keyboard.current.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame || key.keyCode is Key.Escape or Key.LeftWindows or Key.RightWindows or Key.ContextMenu or Key.PrintScreen) continue;
                Take("<Keyboard>/" + key.name);
                return;
            }
        }

        void Take(string path)
        {
            var id = _listening;
            _listening = null;
            var done = Controls.Rebind(id, path, out var others);
            Settings.Keys = Controls.Overrides;
            SettingsFile.Save();
            _noteIsBad = !done;
            var name = Controls.Name(id, _texts);
            var whose = string.Join(", ", others.Select(o => T(NameOf(o))).Distinct());
            _note = !done ? T("settings.taken", whose) : others.Length == 0 ? T("settings.changed", T(NameOf(id)), name) : T("settings.exchanged", T(NameOf(id)), name, whose, Controls.Name(others[0], _texts));
            Build();
        }
    }
}
