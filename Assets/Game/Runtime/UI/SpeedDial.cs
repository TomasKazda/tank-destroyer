using System.Linq;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>
    /// The speedometer, calibrated for the tank the player has: the letters on the rim are the fastest it goes in each mode.
    /// The bright arc ends where the tank can get now, what the damage takes is red.
    /// </summary>
    public sealed class SpeedDial : MonoBehaviour
    {
        public const float Radius = 93;
        const float HalfSweep = 125, NumberStep = 10, TickStep = 5, MostNumbers = 10;

        ShapeGraphic _scale;
        RectTransform _needle;
        TMP_Text _speed, _unit, _title;
        readonly TMP_Text[] _numbers = new TMP_Text[(int)MostNumbers], _marks = new TMP_Text[3];
        (float end, float limit, float damaged, float reach, DriveMode mode) _drawn;
        int _shownSpeed = -1;

        /// <summary>0 = up, to the right is positive.</summary>
        public float NeedleDeg { get; private set; }
        public string Text => _speed.text;
        public string[] Numbers => _numbers.Where(n => n.gameObject.activeSelf).Select(n => n.text).ToArray();
        public string[] Marks => _marks.Select(m => m.text).ToArray();
        /// <summary>The letter of the chosen mode.</summary>
        public string Chosen => _marks.First(m => m.fontStyle == FontStyles.Bold).text;

        internal static SpeedDial Add(Transform parent, Vector2 centre)
        {
            var middle = new Vector2(.5f, .5f);
            var rect = Ui.Rect("SpeedDial", parent, Vector2.zero, centre, Vector2.zero);
            var dial = rect.gameObject.AddComponent<SpeedDial>();
            dial._scale = Ui.Shape("Scale", rect, middle, Vector2.zero, Vector2.one * (2 * Radius + 40));
            var needle = Ui.Shape("Needle", rect, middle, Vector2.zero, Vector2.one * (2 * Radius));
            needle.Line(Ui.Bright, 4, false, new Vector2(0, 38), new Vector2(0, Radius - 8));
            dial._needle = needle.rectTransform;
            dial._speed = Label(rect, Vector2.zero, 44);
            dial._unit = Label(rect, new Vector2(0, -32), 18);
            dial._title = Label(rect, new Vector2(0, -92), 18);
            dial._unit.color = dial._title.color = Ui.Dim;
            for (var i = 0; i < dial._numbers.Length; i++) (dial._numbers[i] = Label(rect, Vector2.zero, 15)).color = Ui.Dim;
            for (var i = 0; i < 3; i++) dial._marks[i] = Label(rect, Vector2.zero, 17);
            return dial;
        }

        static TMP_Text Label(Transform parent, Vector2 at, float size)
        {
            var label = Ui.Label(parent, at, 120, size, size + 10, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            return label;
        }

        public void Name(TextTable t)
        {
            _unit.text = t.Get("hud.kmh");
            _title.text = t.Get("gauge.speed");
            for (var i = 0; i < 3; i++) _marks[i].text = t.Get(SpeedBar.Mark((DriveMode)i));
        }

        public void Show(in SpeedScale scale, DriveMode mode, float speedKmh)
        {
            NeedleDeg = Deg(scale, speedKmh);
            _needle.localRotation = Quaternion.Euler(0, 0, -NeedleDeg);
            var speed = Mathf.RoundToInt(Mathf.Abs(speedKmh));
            if (speed != _shownSpeed) _speed.text = $"<b>{_shownSpeed = speed}</b>";

            var now = (scale.End, scale.Limit, scale.Damaged, scale.Reach, mode);
            if (now == _drawn) return;
            _drawn = now;
            _scale.Clear();
            _scale.Arc(Ui.Line, Radius, 3, -HalfSweep, HalfSweep);
            _scale.Arc(Ui.Dim, Radius, 5, -HalfSweep, Deg(scale, scale.Damaged));
            _scale.Arc(Ui.Outline, Radius, 8, -HalfSweep, Deg(scale, scale.Reach));
            for (var from = Deg(scale, scale.Damaged) + 1; from < Deg(scale, scale.Limit) - 2; from += 5) _scale.Arc(Ui.Bad, Radius, 8, from, Mathf.Min(from + 3, Deg(scale, scale.Limit)));
            for (var kmh = 0f; kmh <= scale.End; kmh += TickStep)
                Tick(Deg(scale, kmh), Radius - 5, Radius - (kmh % NumberStep == 0 ? 17 : 12), Ui.Dim, 1.6f);
            for (var i = 0; i < _numbers.Length; i++)
            {
                _numbers[i].gameObject.SetActive(i * NumberStep <= scale.End);
                _numbers[i].text = (i * NumberStep).ToString("0");
                _numbers[i].rectTransform.anchoredPosition = ShapeGraphic.OnCircle(Radius - 29, Deg(scale, i * NumberStep));
            }
            for (var i = 0; i < 3; i++)
            {
                var at = Deg(scale, i == 0 ? scale.Quiet : i == 1 ? scale.Normal : scale.Power);
                var own = i == (int)mode;
                Tick(at, Radius - 5, Radius + 9, own ? Ui.Bright : Ui.Dim, own ? 3.5f : 2);
                _marks[i].rectTransform.anchoredPosition = ShapeGraphic.OnCircle(Radius + 17, at);
                _marks[i].color = own ? Ui.Bright : Ui.Dim;
                _marks[i].fontStyle = own ? FontStyles.Bold : FontStyles.Normal;
            }
        }

        static float Deg(in SpeedScale scale, float kmh) => (2 * scale.Share(kmh) - 1) * HalfSweep;

        void Tick(float deg, float from, float to, Color color, float width) =>
            _scale.Line(color, width, false, ShapeGraphic.OnCircle(from, deg), ShapeGraphic.OnCircle(to, deg));
    }
}
