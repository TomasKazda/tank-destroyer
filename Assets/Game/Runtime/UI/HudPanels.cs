using UnityEngine;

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

        void Update() => Fit();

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
