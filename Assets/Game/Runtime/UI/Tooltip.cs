using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>What this part of the screen is. Shown next to the mouse after a moment.</summary>
    public sealed class Tooltip : MonoBehaviour
    {
        internal static readonly List<Tooltip> All = new();
        public Func<string> Text { get; private set; }

        public static void On(Component place, Func<string> text)
        {
            if (!place.TryGetComponent<Tooltip>(out var tip)) tip = place.gameObject.AddComponent<Tooltip>();
            tip.Text = text;
        }

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }

    /// <summary>One for each canvas: finds the smallest part under the mouse and shows its note, always inside the picture.</summary>
    public sealed class TooltipLayer : MonoBehaviour
    {
        public const float WaitSeconds = .4f;
        const float Width = 460, Away = 22, Border = 14;

        RectTransform _canvas, _box;
        TMP_Text _text;
        Tooltip _over;
        float _since;

        public bool IsShown => _box.gameObject.activeSelf;
        public string Text => _text.text;
        public RectTransform Box => _box;

        public static TooltipLayer Add(Canvas canvas)
        {
            var layer = canvas.gameObject.AddComponent<TooltipLayer>();
            layer._canvas = (RectTransform)canvas.transform;
            layer._box = Ui.Rect("Tooltip", canvas.transform, Vector2.zero, Vector2.zero, new Vector2(Width, 40));
            layer._box.pivot = Vector2.up;
            Ui.Fill(layer._box, new Color(.93f, .93f, .9f, .97f));
            layer._text = Ui.Label(layer._box, new Vector2(Border, -10), Width - 2 * Border, 19, 40, Vector2.up, TextAlignmentOptions.TopLeft);
            layer._text.color = Ui.Ink;
            layer._box.gameObject.SetActive(false);
            return layer;
        }

        void LateUpdate()
        {
            var mouse = Mouse.current;
            var at = mouse == null ? Vector2.zero : mouse.position.ReadValue();
            var over = mouse != null && SettingsFile.Current.Tooltips && Cursor.lockState != CursorLockMode.Locked && !SettingsScreen.Shown ? Under(at) : null;
            if (over != _over || mouse != null && mouse.leftButton.isPressed) _since = Time.unscaledTime;
            _over = over;
            var shown = over && Time.unscaledTime - _since >= WaitSeconds;
            _box.gameObject.SetActive(shown);
            if (!shown) return;

            var text = over.Text();
            if (_text.text != text)
            {
                _text.text = text;
                var size = _text.GetPreferredValues(text, Width - 2 * Border, 0);
                _text.rectTransform.sizeDelta = new Vector2(Width - 2 * Border, size.y);
                _box.sizeDelta = new Vector2(Mathf.Min(Width, size.x + 2 * Border + 2), size.y + 20);
            }
            _box.SetAsLastSibling();
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvas, at, null, out var place);
            var room = _canvas.rect;
            var x = Mathf.Clamp(place.x + Away, room.xMin + 8, room.xMax - _box.sizeDelta.x - 8);
            var y = place.y - Away;
            if (y - _box.sizeDelta.y < room.yMin + 8) y = place.y + Away + _box.sizeDelta.y; // no room below
            _box.localPosition = new Vector3(x, Mathf.Min(y, room.yMax - 8));
        }

        Tooltip Under(Vector2 at)
        {
            Tooltip best = null;
            var smallest = float.PositiveInfinity;
            foreach (var tip in Tooltip.All)
            {
                var rect = (RectTransform)tip.transform;
                if (!rect.IsChildOf(_canvas) || !RectTransformUtility.RectangleContainsScreenPoint(rect, at, null)) continue;
                var size = rect.rect.width * rect.rect.height;
                if (size >= smallest) continue;
                smallest = size;
                best = tip;
            }
            return best;
        }
    }
}
