using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Colours, the font and small pieces every screen is put together from.</summary>
    static class Ui
    {
        /// <summary>Each colour has one meaning: a bright field is chosen or loaded, orange is damaged, red is out. Yellow belongs to the picture and the map.
        /// The panel is nearly solid: light adds up in linear space, so a bright meadow shines through more than the number says.</summary>
        public static readonly Color Panel = Hex(0x10140F, .985f), Desk = Hex(0x161B15), Bright = Hex(0xE3E8DC), Dim = Hex(0x98A392), Outline = Hex(0xA9B8A2), Line = Hex(0x4A5347),
            Warn = Hex(0xF0AE3C), Bad = Hex(0xFF5F4D), Mark = Hex(0xFFD933), Own = Hex(0x8CD9FF), Ink = Hex(0x10140F),
            Soft = Hex(0xC0C8BA), Plate = Hex(0x2B322A), PlateOff = Hex(0x1C221B); // second words and buttons on the other screens, where a picture shines through

        static TMP_FontAsset _font;
        public static TMP_FontAsset Font => _font ? _font : _font = Resources.Load<TMP_FontAsset>("Fonts/Hud SDF");

        static Material _shaded;

        /// <summary>Words straight on the picture, without a panel: a dark glow keeps them readable on the sky too.</summary>
        public static TMP_Text OverPicture(TMP_Text label)
        {
            label.fontSharedMaterial = _shaded ? _shaded : _shaded = Resources.Load<Material>("Fonts/Hud SDF Shade");
            return label;
        }

        static Color Hex(int rgb, float alpha = 1) => new((rgb >> 16) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f, alpha);

        /// <summary>Anchor and pivot are the same corner, so position is always measured from it.</summary>
        public static RectTransform Rect(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name).AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static Image Fill(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>An empty drawing; the middle of its rectangle is zero.</summary>
        public static ShapeGraphic Shape(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var rect = Rect(name, parent, corner, position, size);
            rect.pivot = new Vector2(.5f, .5f);
            var shape = rect.gameObject.AddComponent<ShapeGraphic>();
            shape.raycastTarget = false;
            return shape;
        }

        public static RectTransform Box(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var rect = Rect(name, parent, corner, position, size);
            Fill(rect, Panel);
            return rect;
        }

        /// <summary>A panel of the new screen: a box with a thin edge.</summary>
        public static RectTransform Pane(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var rect = Box(name, parent, corner, position, size);
            Border(rect, Line);
            return rect;
        }

        /// <summary>Four thin lines inside the edges; they follow the size of the rectangle.</summary>
        public static Image[] Border(RectTransform rect, Color color, float width = 1)
        {
            var lines = new Image[4];
            for (var i = 0; i < 4; i++)
            {
                var line = Rect("Edge", rect, Vector2.zero, Vector2.zero, Vector2.zero);
                (line.anchorMin, line.anchorMax) = i switch { 0 => (Vector2.zero, Vector2.right), 1 => (Vector2.up, Vector2.one), 2 => (Vector2.zero, Vector2.up), _ => (Vector2.right, Vector2.one) };
                line.pivot = line.anchorMin;
                line.sizeDelta = i < 2 ? new Vector2(0, width) : new Vector2(width, 0);
                if (i == 1) line.pivot = Vector2.up;
                if (i == 3) line.pivot = Vector2.right;
                lines[i] = Fill(line, color);
            }
            return lines;
        }

        public static bool Contains(Component place, Vector2 pixel) =>
            place && place.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)place.transform, pixel, null);

        public static TMP_Text Label(Transform parent, Vector2 position, float width, float fontSize, float height = 32,
            Vector2 corner = default, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var text = Rect("Text", parent, corner, position, new Vector2(width, height)).gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Font;
            text.fontSize = fontSize;
            text.color = Bright;
            text.alignment = align;
            text.raycastTarget = false;
            return text;
        }

        public static string Capital(string text) => text.Length == 0 ? text : char.ToUpper(text[0]) + text[1..];
        public static string Tint(string text, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{text}</color>";
    }
}
