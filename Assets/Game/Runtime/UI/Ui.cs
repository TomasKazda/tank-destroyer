using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Small pieces the whole provisional screen is put together from.</summary>
    static class Ui
    {
        public static readonly Color Panel = new(0, 0, 0, .68f), Bright = Color.white, Dim = new(1, 1, 1, .5f), Accent = new(1f, .85f, .2f),
            Ink = new(.08f, .08f, .06f); // on the accent colour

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

        public static RectTransform Box(string name, Transform parent, Vector2 corner, Vector2 position, Vector2 size)
        {
            var rect = Rect(name, parent, corner, position, size);
            Fill(rect, Panel);
            return rect;
        }

        public static TMP_Text Label(Transform parent, Vector2 position, float width, float fontSize, float height = 32,
            Vector2 corner = default, TextAlignmentOptions align = TextAlignmentOptions.Left)
        {
            var text = Rect("Text", parent, corner, position, new Vector2(width, height)).gameObject.AddComponent<TextMeshProUGUI>();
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
