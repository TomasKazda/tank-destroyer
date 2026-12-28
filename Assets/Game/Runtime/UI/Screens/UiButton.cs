using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    static class UiButton
    {
        static readonly Color Plain = new(.24f, .26f, .24f, .95f), Off = new(.17f, .18f, .17f, .9f);

        /// <param name="corner">Upper left = (0, 1); the position is measured from it.</param>
        public static Button Add(Transform parent, string name, string text, Vector2 position, Vector2 size, bool main, bool enabled, Action click)
        {
            var rect = Ui.Rect(name, parent, Vector2.up, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = !enabled ? Off : main ? Ui.Accent : Plain;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.interactable = enabled;
            var colors = button.colors; // tints of the colour above
            colors.highlightedColor = new Color(1, 1, 1, .85f);
            colors.pressedColor = new Color(.8f, .8f, .8f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                Sounds.Instance.Signal("Click");
                click();
            });
            var label = Ui.Label(rect, Vector2.zero, size.x - 16, 26, size.y, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            label.text = $"<b>{text}</b>";
            label.color = !enabled ? Ui.Dim : main ? Ui.Ink : Ui.Bright;
            return button;
        }
    }
}
