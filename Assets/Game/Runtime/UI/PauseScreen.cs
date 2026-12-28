using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Everything the pause offers, by mouse and by the keys written on the buttons.</summary>
    public sealed class PauseScreen : MonoBehaviour
    {
        const float Width = 920, ButtonHeight = 56, Step = 64, IgnoreClicksSeconds = .3f;

        CrewStation _station;
        PauseController _pause;
        VehicleHealth _health;
        TankChassis _chassis;
        RectTransform _cover, _page;
        (int build, bool asks, bool open, bool settings) _shown;
        float _y, _builtAt;

        public bool IsOpen => _cover.gameObject.activeSelf;
        public string Text => string.Join("\n", Array.ConvertAll(_cover.GetComponentsInChildren<TMP_Text>(), t => t.text));

        public void Init(CrewStation station)
        {
            _station = station;
            _pause = station.GetComponent<PauseController>();
            _health = station.GetComponent<VehicleHealth>();
            _chassis = station.GetComponent<TankChassis>();
            gameObject.AddComponent<GraphicRaycaster>(); // only buttons take the mouse
            _cover = Ui.Rect("Pause", transform, Vector2.zero, Vector2.zero, Vector2.zero);
            _cover.anchorMax = Vector2.one;
            Ui.Fill(_cover, new Color(0, 0, 0, .75f));
            _cover.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            var now = (BattleSetup.Selected, _pause.AsksToLeave, _pause.IsPaused, SettingsScreen.Shown != null);
            if (now == _shown) return;
            _shown = now;
            _cover.gameObject.SetActive(_pause.IsPaused);
            if (_pause.IsPaused && !SettingsScreen.Shown) Build();
        }

        string T(string key, params object[] args) => _station.Texts.Get(key, args);

        void Build()
        {
            if (!EventSystem.current)
            {
                var events = new GameObject("EventSystem");
                events.transform.SetParent(transform, false); // goes away with the screen
                events.AddComponent<EventSystem>();
                events.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            if (_page)
            {
                _page.gameObject.SetActive(false); // gone only at the end of the frame
                Destroy(_page.gameObject);
            }
            _page = Ui.Rect("Page", _cover, new Vector2(.5f, .5f), Vector2.zero, new Vector2(Width, 900));
            _y = 40;
            _builtAt = Time.unscaledTime;
            Label(T("pause.title"), 72, 110);
            if (_pause.AsksToLeave)
            {
                Label(T(_pause.Lesson ? "pause.lesson.sure" : _pause.Mission ? "pause.withdraw.sure" : "pause.menu.sure"), 28, 70);
                Add("LeaveNo", T("pause.no"), _pause.StayHere, true);
                Add("LeaveYes", T("pause.yes"), _pause.Leave);
                return;
            }
            Add("Resume", T("pause.resume"), _pause.Resume, true);
            if (_pause.Battle) Builds(_pause.Battle);
            // Leaving stays in this place: the question then has its No under the mouse.
            if (_pause.Lesson || _pause.Mission || _pause.Battle) Add("Leave", T(_pause.Lesson ? "pause.lesson" : _pause.Mission ? "pause.withdraw" : "pause.menu"), _pause.Leave);
            Add("Settings", T("menu.settings"), () =>
            {
                _page.gameObject.SetActive(false);
                SettingsScreen.Open(_cover, _station.Texts, () => { });
            });
        }

        void Builds(BattleSetup battle)
        {
            _y += 10;
            Label(T("pause.builds"), 26, 46);
            for (var i = 0; i < battle.Presets.Length; i++)
            {
                var (preset, index) = (battle.Presets[i], i);
                var mass = preset.Build.MassKg(_health.Rules);
                Add("Build_" + i, $"{T(preset.TextKey)}, {T("pause.build_numbers", mass / 1000, _chassis.Spec.TopSpeedAt(mass))}", () => battle.Choose(index - BattleSetup.Selected), i == BattleSetup.Selected);
            }
            _y += 10;
            Add("NewBattle", T("pause.new_battle"), _pause.NewBattle);
        }

        void Label(string text, float size, float height)
        {
            Ui.Label(_page, new Vector2(0, -_y), Width, size, height, Vector2.up, TextAlignmentOptions.Center).text = text;
            _y += height;
        }

        void Add(string name, string text, Action click, bool main = false)
        {
            UiButton.Add(_page, name, text, new Vector2(0, -_y), new Vector2(Width, ButtonHeight), main, true, () =>
            {
                if (Time.unscaledTime - _builtAt >= IgnoreClicksSeconds) click(); // the second half of a double click
            });
            _y += Step;
        }
    }
}
