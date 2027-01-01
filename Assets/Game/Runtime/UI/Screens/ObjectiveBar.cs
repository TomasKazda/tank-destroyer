using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Upper left corner: what the mission wants and how it goes.</summary>
    public sealed class ObjectiveBar : MonoBehaviour
    {
        const float Width = 470;

        MissionDirector _director;
        LessonDirector _lesson;
        CrewStation _station;
        RectTransform _box;
        TMP_Text _text;

        public string Text => _text.text;
        public RectTransform Panel => _box;
        public bool IsShown => _box.gameObject.activeSelf;
        /// <summary>The help is in the same place.</summary>
        public bool Covered { get; set; }

        public void Init(CrewStation station)
        {
            _station = station;
            _box = Ui.Pane("Objective", transform, Vector2.up, new Vector2(24, -24), new Vector2(Width, 60));
            _text = Ui.Label(_box, new Vector2(16, -12), Width - 28, 22, 100, Vector2.up, TextAlignmentOptions.TopLeft);
            _text.lineSpacing = 8;
            _text.text = "";
            _box.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            _lesson = LessonDirector.Active;
            if (_lesson && _lesson.Lesson)
            {
                var progress = _lesson.Progress;
                _box.gameObject.SetActive(!Covered);
                _text.text = $"<b>{_station.Texts.Get(_lesson.Lesson.TextKey + ".title")}</b>\n{_station.Texts.Get("lesson.step", Mathf.Min(progress.Index + 1, progress.Count), progress.Count)}";
                Fit();
                return;
            }
            if (!_director) _director = FindAnyObjectByType<MissionDirector>();
            var shown = _director && _director.Mission;
            _box.gameObject.SetActive(shown && !Covered);
            if (!shown) return;

            var t = _station.Texts;
            var bridge = _director.Mission.Goal != MissionGoal.DestroySite;
            _text.text = _director.Pursuit is { } pursuit && pursuit
                ? $"<b>{t.Get("objective.pursuit")}</b>\n{t.Get("objective.leg", pursuit.Leg, pursuit.Legs)}\n{t.Get(!_director.MainTank.Alive ? "objective.target.out" : pursuit.HaltLeft > 0 ? "objective.target.halts" : "objective.target.flees", Mathf.CeilToInt(pursuit.HaltLeft))}"
                : bridge
                ? $"<b>{t.Get("objective.hold_bridge")}</b>\n{t.Get("objective.wave", _director.Wave, _director.Setup.Waves)}\n{t.Get(MainTankKey())}"
                : $"<b>{t.Get("objective.destroy_site")}</b>\n{t.Get(_director.Site && _director.Site.Alive ? "objective.site_hidden" : "objective.site_destroyed")}";
            Fit();
        }

        /// <summary>A long objective takes two lines in some languages.</summary>
        void Fit()
        {
            var height = _text.GetPreferredValues(_text.text, _text.rectTransform.sizeDelta.x, 0).y;
            _text.rectTransform.sizeDelta = new Vector2(_text.rectTransform.sizeDelta.x, height);
            _box.sizeDelta = new Vector2(Width, height + 24);
        }

        string MainTankKey()
        {
            var tank = _director.MainTank;
            if (!tank) return _director.Result == MissionEnd.None ? "objective.main.not_yet" : "objective.main.out";
            return !tank.Alive ? "objective.main.out" : !tank.Health.Parts.CanDrive ? "objective.main.immobile"
                : tank.State == EnemyState.Retreat ? "objective.main.retreats" : "objective.main.comes";
        }
    }
}
