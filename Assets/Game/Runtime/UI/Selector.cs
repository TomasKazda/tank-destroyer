using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>All the possibilities next to each other, the chosen one is a bright field.</summary>
    sealed class Selector
    {
        const float Side = 11;

        readonly List<(RectTransform box, Image back, TMP_Text text)> _options = new();
        readonly RectTransform _panel;
        readonly float _widest;
        int _selected = -1;

        /// <param name="widest">The names have to fit into this.</param>
        public Selector(Transform parent, Vector2 corner, Vector2 position, int count, float widest, float height = 32)
        {
            _widest = widest;
            _panel = Ui.Rect("Options", parent, corner, position, new Vector2(widest, height));
            for (var i = 0; i < count; i++)
            {
                var box = Ui.Rect("Option" + i, _panel, Vector2.zero, Vector2.zero, new Vector2(10, height));
                _options.Add((box, Ui.Fill(box, Color.clear), Ui.Label(box, Vector2.zero, 10, 18, height, new Vector2(.5f, .5f), TextAlignmentOptions.Center)));
            }
            Ui.Border(_panel, Ui.Line);
        }

        public RectTransform Panel => _panel;
        public Component Place(int option) => _options[option].box;
        public string Chosen => _selected < 0 ? "" : _options[_selected].text.text;
        public bool Overflows { get; private set; }

        public void Name(params string[] names)
        {
            var x = 0f;
            for (var i = 0; i < names.Length; i++)
            {
                var (box, _, text) = _options[i];
                text.text = names[i];
                var width = Mathf.Ceil(text.GetPreferredValues(names[i], 1000, 0).x) + 2 * Side;
                box.anchoredPosition = new Vector2(x, 0);
                box.sizeDelta = new Vector2(width, box.sizeDelta.y);
                text.rectTransform.sizeDelta = box.sizeDelta;
                x += width;
            }
            Overflows = x > _widest;
            _panel.sizeDelta = new Vector2(x, _panel.sizeDelta.y);
        }

        /// <summary>-1 = none.</summary>
        public void Select(int option)
        {
            if (option == _selected) return;
            _selected = option;
            for (var i = 0; i < _options.Count; i++)
            {
                _options[i].back.color = i == option ? Ui.Bright : Color.clear;
                _options[i].text.color = i == option ? Ui.Ink : Ui.Dim;
            }
        }

        /// <summary>Which of them is under the mouse.</summary>
        public int? At(Vector2 pixel)
        {
            for (var i = 0; i < _options.Count; i++)
                if (Ui.Contains(_options[i].box, pixel)) return i;
            return null;
        }
    }
}
