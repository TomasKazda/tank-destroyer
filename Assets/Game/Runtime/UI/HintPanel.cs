using System.Collections.Generic;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>What to do now in a lesson: a panel with the keys, a frame around the part of the screen it talks about and a mark on the goal.</summary>
    public sealed class HintPanel : MonoBehaviour
    {
        const float Width = 470, Margin = 24, Top = 64, KeyHeight = 38, EdgeX = .04f, EdgeBottom = .22f, EdgeTop = .9f, GoalHeight = 3;
        static readonly Color Paper = new(.92f, .92f, .89f), Waiting = new(.35f, .38f, .35f);

        Hud _hud;
        CrewStation _station;
        LessonDirector _lesson;
        RectTransform _box, _content, _frame, _goal;
        TMP_Text _goalText;
        (int step, bool praises, bool left) _shown = (-1, false, false);

        public bool IsShown => _box.gameObject.activeSelf;
        public RectTransform Panel => _box;
        public string Text => string.Join("\n", System.Array.ConvertAll(_box.GetComponentsInChildren<TMP_Text>(), t => t.text));
        /// <summary>The part of the screen in the frame; null = none.</summary>
        public RectTransform Framed { get; private set; }
        public bool GoalShown => _goal.gameObject.activeSelf;

        public void Init(CrewStation station, Hud hud)
        {
            _station = station;
            _hud = hud;
            Controls.Changed += Forget;
            _box = Ui.Pane("Hint", transform, Vector2.one, new Vector2(-Margin, -Top), new Vector2(Width, 200));
            _box.GetComponent<Image>().color = new Color(.05f, .06f, .05f, .92f);
            _frame = Ui.Rect("Frame", transform, Vector2.zero, Vector2.zero, Vector2.zero);
            foreach (var (from, to, size) in new[] { (Vector2.zero, Vector2.right, new Vector2(0, 4)), (Vector2.up, Vector2.one, new Vector2(0, 4)), (Vector2.zero, Vector2.up, new Vector2(4, 0)), (Vector2.right, Vector2.one, new Vector2(4, 0)) })
            {
                var line = Ui.Rect("Line", _frame, new Vector2(.5f, .5f), Vector2.zero, size);
                (line.anchorMin, line.anchorMax, line.pivot, line.sizeDelta, line.anchoredPosition) = (from, to, new Vector2(.5f, .5f), size, Vector2.zero);
                Ui.Fill(line, Ui.Accent);
            }
            _goal = Ui.Rect("Goal", transform, Vector2.zero, Vector2.zero, new Vector2(18, 18));
            _goal.pivot = new Vector2(.5f, .5f);
            var diamond = Ui.Rect("Diamond", _goal, new Vector2(.5f, .5f), Vector2.zero, new Vector2(18, 18));
            diamond.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Fill(diamond, Ui.Accent);
            _goalText = Ui.Label(_goal, new Vector2(0, 30), 160, 22, 30, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            _goalText.color = Ui.Accent;
            Hide();
        }

        /// <summary>The navigator has the small map or the ammunition on the right.</summary>
        bool AtLeft => _station.Role == CrewRole.Navigator;

        void OnDestroy() => Controls.Changed -= Forget;

        /// <summary>Other keys now, write it again.</summary>
        void Forget() => _shown = (-1, false, false);

        void Hide()
        {
            _box.gameObject.SetActive(false);
            _frame.gameObject.SetActive(false);
            _goal.gameObject.SetActive(false);
            Framed = null;
        }

        void LateUpdate()
        {
            _lesson = LessonDirector.Active;
            if (!_lesson || !_lesson.Lesson || _lesson.Ended || _hud.HelpOpen && _station.OnPeriscope || _hud.Pause.IsOpen)
            {
                Hide();
                return;
            }
            var progress = _lesson.Progress;
            var now = (progress.Index, progress.Praises, AtLeft);
            _box.gameObject.SetActive(true);
            if (now != _shown)
            {
                _shown = now;
                Write(progress);
            }
            Frame(progress.Praises ? HintSpot.None : progress.Current.Spot);
            MarkGoal();
        }

        void Write(LessonProgress progress)
        {
            if (_content) Destroy(_content.gameObject);
            _content = Ui.Rect("Content", _box, Vector2.up, Vector2.zero, new Vector2(Width, 100));
            var texts = _station.Texts;
            var key = $"{_lesson.Lesson.TextKey}.{progress.Current.Key}";
            var y = 14f;
            Line($"<b>{texts.Get(progress.Praises ? "lesson.done" : key)}</b>", 28, progress.Praises ? DamagePanel.Good : Ui.Accent);
            if (!progress.Praises)
            {
                Line(texts.Get(key + ".text"), 21, Ui.Bright);
                y += 4;
                if (texts.Has(key + ".keys"))
                    foreach (var row in KeyNames.Rows(texts.Raw(key + ".keys"))) Keys(row.keys, row.label);
            }
            y += 6;
            for (var i = 0; i < progress.Count; i++)
                Ui.Fill(Ui.Rect("Step", _content, Vector2.up, new Vector2(24 + i * 34, -y), new Vector2(24, 10)), i < progress.Index || progress.Praises && i == progress.Index ? DamagePanel.Good : i == progress.Index ? Ui.Accent : Waiting);
            y += 30;
            _box.sizeDelta = new Vector2(Width, y);
            var left = AtLeft;
            _box.anchorMin = _box.anchorMax = _box.pivot = left ? Vector2.up : Vector2.one;
            _box.anchoredPosition = left ? new Vector2(Margin, -170) : new Vector2(-Margin, -Top);

            void Line(string text, float size, Color color)
            {
                var label = Ui.Label(_content, new Vector2(24, -y), Width - 48, size, 40, Vector2.up, TextAlignmentOptions.TopLeft);
                label.text = text;
                label.color = color;
                label.lineSpacing = 6;
                var height = label.GetPreferredValues(text, Width - 48, 0).y;
                label.rectTransform.sizeDelta = new Vector2(Width - 48, height);
                y += height + 8;
            }

            void Keys(IEnumerable<string> keys, string what)
            {
                var x = 24f;
                foreach (var id in keys)
                {
                    var cap = Ui.Rect("Key", _content, Vector2.up, new Vector2(x, -y), new Vector2(KeyHeight, KeyHeight));
                    Ui.Fill(cap, Paper);
                    var label = Ui.Label(cap, Vector2.zero, 200, 20, KeyHeight, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
                    label.text = $"<b>{Controls.Name(id, texts)}</b>";
                    label.color = Ui.Ink;
                    var width = Mathf.Max(KeyHeight, label.GetPreferredValues(label.text).x + 20);
                    cap.sizeDelta = new Vector2(width, KeyHeight);
                    label.rectTransform.sizeDelta = new Vector2(width, KeyHeight);
                    x += width + 6;
                }
                var note = Ui.Label(_content, new Vector2(x + 6, -y), Width - x - 30, 21, KeyHeight, Vector2.up);
                note.text = what;
                y += KeyHeight + 8;
            }
        }

        void Frame(HintSpot spot)
        {
            const float around = 6;
            Framed = _lesson.Progress.Reminders > 0 && !_lesson.Progress.Praises ? _box : _hud.Spot(spot); // whoever is lost should read the hint first
            var shown = Framed && Framed.gameObject.activeInHierarchy;
            _frame.gameObject.SetActive(shown);
            if (!shown) return;
            var corners = new Vector3[4];
            Framed.GetWorldCorners(corners);
            var scale = _frame.lossyScale.x;
            _frame.position = corners[0] - new Vector3(around, around) * scale;
            _frame.sizeDelta = (Vector2)(corners[2] - corners[0]) / scale + Vector2.one * (2 * around);
            var glow = .55f + .45f * Mathf.Cos(Time.unscaledTime * 4);
            foreach (var line in _frame.GetComponentsInChildren<Image>()) line.color = new Color(Ui.Accent.r, Ui.Accent.g, Ui.Accent.b, glow);
        }

        /// <summary>On the goal, or at the edge of the picture on the side where it is.</summary>
        void MarkGoal()
        {
            var camera = Camera.main;
            var shown = camera && !_station.OnMap && _lesson.Goal != null;
            _goal.gameObject.SetActive(shown);
            if (!shown) return;
            var place = _lesson.Goal.Value;
            var view = camera.WorldToViewportPoint(place + Vector3.up * GoalHeight);
            if (view.z < 0) view = new Vector3(view.x < .5f ? 1 : 0, EdgeBottom); // behind us
            _goal.anchorMin = _goal.anchorMax = new Vector2(Mathf.Clamp(view.x, EdgeX, 1 - EdgeX), Mathf.Clamp(view.y, EdgeBottom, EdgeTop));
            _goalText.text = _station.Texts.Get("hud.distance", Vector3.Distance(_station.transform.position, place));
        }
    }
}
