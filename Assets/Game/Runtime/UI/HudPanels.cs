using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Everything that lies over the picture. Three panels in the lower row need a picture at least 16 : 10 wide, on a narrower one
    /// they shrink together. What belongs to the optics (mask, cross, frames of targets) is not here and keeps its size.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class HudPanels : MonoBehaviour
    {
        const float LeastAspect = 1.6f;

        RectTransform _rect;
        Vector2 _fitted;

        public static float Scale(float aspect) => Mathf.Min(1, aspect / LeastAspect);

        public static RectTransform Add(Transform canvas)
        {
            var rect = Ui.Rect("Panels", canvas, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            var panels = rect.gameObject.AddComponent<HudPanels>();
            panels._rect = rect;
            panels.Fit();
            return rect;
        }

        void Update()
        {
            Fit();
            KeepLinesVisible();
        }

        readonly Dictionary<RectTransform, Vector2> _lines = new();
        float _pixel;

        /// <summary>A line thinner than one pixel of the screen falls between the pixels and is not drawn at all.</summary>
        void KeepLinesVisible()
        {
            var pixel = _rect.lossyScale.x;
            if (Mathf.Approximately(pixel, _pixel) || pixel <= 0) return;
            _pixel = pixel;
            foreach (var line in _rect.parent.GetComponentsInChildren<Image>(true))
            {
                if (line.name is not ("Edge" or "Line")) continue;
                var rect = line.rectTransform;
                if (!_lines.TryGetValue(rect, out var size)) _lines[rect] = size = rect.sizeDelta; // as it was made, not as the last screen needed it
                var least = 1 / rect.lossyScale.x;
                rect.sizeDelta = new Vector2(Thin(size.x, least), Thin(size.y, least));
            }
        }

        /// <summary>Lines are at most two wide, everything else is their length.</summary>
        static float Thin(float side, float least) => side is > 0 and < 4 ? Mathf.Max(side, least) : side;

        void Fit()
        {
            var size = ((RectTransform)_rect.parent).rect.size;
            if (size == _fitted || size.y <= 0) return;
            _fitted = size;
            var scale = Scale(size.x / size.y);
            _rect.localScale = Vector3.one * scale;
            _rect.sizeDelta = size / scale;
        }
    }
}
