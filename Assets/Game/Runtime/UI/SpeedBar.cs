using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The speed as a row of fields over the scale of this tank. For the seats without the dial.</summary>
    public sealed class SpeedBar : MonoBehaviour
    {
        public const float UnitWidth = 57;
        const float KmhPerField = 2, Gap = 2, Height = 20, BarLeft = 124;
        static readonly Color Free = new(.49f, .55f, .455f), Gone = new(.54f, .227f, .188f), Beyond = new(.149f, .176f, .141f);

        ShapeGraphic _bar;
        TMP_Text _number, _unit;
        readonly TMP_Text[] _marks = new TMP_Text[3];
        (int fields, int filled, int reach, int damaged, int limit, DriveMode mode) _drawn = (-1, 0, 0, 0, 0, 0);
        float _width;

        /// <summary>Shares of the whole scale: the speed now, what whoever drives can reach, what the damage takes.</summary>
        public float Filled { get; private set; }
        public float Reach { get; private set; }
        public float Lost { get; private set; }
        public string[] Marks => System.Array.ConvertAll(_marks, m => m.text);

        internal static SpeedBar Add(Transform parent, Vector2 corner, Vector2 position, float width)
        {
            var rect = Ui.Rect("Speed", parent, corner, position, new Vector2(width, 46));
            var bar = rect.gameObject.AddComponent<SpeedBar>();
            bar._width = width - BarLeft;
            bar._number = Ui.Label(rect, new Vector2(0, 4), 60, 42, 44, align: TextAlignmentOptions.Right);
            bar._unit = Ui.Label(rect, new Vector2(65, 6), UnitWidth, 18, 26);
            bar._unit.color = Ui.Dim;
            bar._bar = Ui.Shape("Bar", rect, Vector2.one, new Vector2(-bar._width / 2, -Height / 2), new Vector2(bar._width, Height));
            for (var i = 0; i < 3; i++) bar._marks[i] = Ui.Label(rect, Vector2.zero, 30, 15, 20, align: TextAlignmentOptions.Center);
            return bar;
        }

        public void Name(TextTable t)
        {
            _unit.text = t.Get("hud.kmh");
            for (var i = 0; i < 3; i++) _marks[i].text = t.Get(Mark((DriveMode)i));
        }

        public static string Mark(DriveMode mode) => mode switch { DriveMode.Quiet => "mode.quiet.mark", DriveMode.Normal => "mode.normal.mark", _ => "mode.power.mark" };

        public void Show(in SpeedScale scale, DriveMode mode, float speedKmh)
        {
            _number.text = Mathf.RoundToInt(Mathf.Abs(speedKmh)).ToString();
            (Filled, Reach, Lost) = (scale.Share(speedKmh), scale.Share(scale.Reach), scale.Share(scale.Limit) - scale.Share(scale.Damaged));
            static int Fields(float kmh) => Mathf.RoundToInt(kmh / KmhPerField);
            var all = Fields(scale.End);
            var now = (all, Mathf.Min(all, Fields(Mathf.Abs(speedKmh))), Fields(scale.Reach), Fields(scale.Damaged), Fields(scale.Limit), mode);
            if (now == _drawn) return;
            _drawn = now;
            _bar.Clear();
            var step = _width / all;
            for (var i = 0; i < all; i++)
            {
                var color = i < _drawn.filled ? Ui.Bright : i < _drawn.reach ? Free : i >= _drawn.damaged && i < _drawn.limit ? Gone : Beyond;
                float left = -_width / 2 + i * step, right = left + step - Gap;
                _bar.Fill(color, new Vector2(left, -Height / 2), new Vector2(left, Height / 2), new Vector2(right, Height / 2), new Vector2(right, -Height / 2));
            }
            for (var i = 0; i < 3; i++)
            {
                var at = scale.Share(i == 0 ? scale.Quiet : i == 1 ? scale.Normal : scale.Power) * _width;
                _marks[i].rectTransform.anchoredPosition = new Vector2(BarLeft + at - 15, 4);
                _marks[i].color = i == (int)mode ? Ui.Bright : Ui.Dim;
                _marks[i].fontStyle = i == (int)mode ? FontStyles.Bold : FontStyles.Normal;
            }
        }
    }
}
