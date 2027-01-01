using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>The name of a key in a thin frame.</summary>
    sealed class KeyCap
    {
        public const float Height = 30;
        readonly RectTransform _box;
        readonly TMP_Text _text;
        readonly Image[] _border;

        public KeyCap(Transform parent, Vector2 corner, Vector2 position)
        {
            _box = Ui.Rect("Key", parent, corner, position, Vector2.one * Height);
            _text = Ui.Label(_box, Vector2.zero, Height, 18, Height, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            _border = Ui.Border(_box, Ui.Bright);
        }

        public float Width => _box.sizeDelta.x;
        public RectTransform Box => _box;

        public void Show(string key)
        {
            _text.text = key;
            _box.sizeDelta = new Vector2(Mathf.Max(Height, Mathf.Ceil(_text.GetPreferredValues(key, 1000, 0).x) + 14), Height);
            _text.rectTransform.sizeDelta = _box.sizeDelta;
        }

        public void Paint(Color color)
        {
            _text.color = color;
            foreach (var line in _border) line.color = color;
        }
    }
}
