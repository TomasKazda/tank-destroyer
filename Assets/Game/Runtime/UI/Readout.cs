using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>One line of a device: cells next to each other, the first one may have a sign of the gun. A cell keeps the width of the longest thing it says, so the line does not jump about.</summary>
    sealed class Readout
    {
        const float Height = 52, Side = 22, SignSize = 18;

        readonly TMP_Text[] _cells;
        readonly RectTransform[] _dividers;
        readonly float[] _least;
        readonly Image _sign;
        readonly Image[] _signBorder;

        public RectTransform Panel { get; }
        /// <summary>The cells that say something.</summary>
        public string Text => string.Join(" | ", Array.ConvertAll(Array.FindAll(_cells, c => c.text != ""), c => c.text));

        public Readout(string name, Transform parent, Vector2 corner, Vector2 position, int cells, bool withSign)
        {
            Panel = Ui.Pane(name, parent, corner, position, new Vector2(600, Height));
            _cells = new TMP_Text[cells];
            _least = new float[cells];
            _dividers = new RectTransform[cells];
            if (withSign)
            {
                var sign = Ui.Rect("Sign", Panel, new Vector2(0, .5f), new Vector2(Side, 0), Vector2.one * SignSize);
                _sign = Ui.Fill(sign, Ui.Bright);
                _signBorder = Ui.Border(sign, Ui.Bright, 2);
            }
            for (var i = 0; i < cells; i++)
            {
                _cells[i] = Ui.Label(Panel, Vector2.zero, 100, 27, Height, align: i == 0 && withSign ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
                _cells[i].text = "";
                Ui.Fill(_dividers[i] = Ui.Rect("Divider", Panel, Vector2.zero, Vector2.zero, new Vector2(1, Height)), Ui.Line);
            }
        }

        public void Reserve(int cell, params string[] texts)
        {
            _least[cell] = 0;
            foreach (var text in texts) _least[cell] = Mathf.Max(_least[cell], Mathf.Ceil(_cells[cell].GetPreferredValues(text, 1000, 0).x));
            _cells[cell].text = ""; // laid out again with the next text
        }

        public void Tint(int cell, Color color) => _cells[cell].color = color;

        public void Show(GunSign sign)
        {
            _sign.color = sign switch { GunSign.Ready => Ui.Bright, GunSign.Out => Ui.Bad, _ => Color.clear };
            foreach (var line in _signBorder) line.color = sign == GunSign.Out ? Ui.Bad : Ui.Bright;
        }

        /// <summary>An empty cell is left out.</summary>
        public void Write(params string[] texts)
        {
            var same = true;
            for (var i = 0; i < _cells.Length; i++) same &= _cells[i].text == texts[i];
            if (same) return;
            var x = _sign ? Side + SignSize + 12 : Side;
            var first = true;
            for (var i = 0; i < _cells.Length; i++)
            {
                _cells[i].text = texts[i];
                var said = texts[i] != "";
                _dividers[i].gameObject.SetActive(said && !first);
                if (!said) continue;
                if (!first)
                {
                    _dividers[i].anchoredPosition = new Vector2(x, 0);
                    x += Side;
                }
                first = false;
                var width = Mathf.Max(_least[i], Mathf.Ceil(_cells[i].GetPreferredValues(texts[i], 1000, 0).x));
                _cells[i].rectTransform.anchoredPosition = new Vector2(x, 0);
                _cells[i].rectTransform.sizeDelta = new Vector2(width + 2, Height);
                x += width + Side;
            }
            Panel.sizeDelta = new Vector2(x, Height);
        }
    }
}
