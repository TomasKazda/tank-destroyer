using System.Text;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>What the crew gunner may shoot. The game runs on while it is open.</summary>
    public sealed class CrewPanel : MonoBehaviour
    {
        GameObject _panel;
        TMP_Text _text;
        CrewStation _station;
        TankTurret _turret;
        TankInput _input;
        RepairMenu _repair;
        int _row;

        public bool IsOpen => _panel.activeSelf;
        public string Text => _text.text;

        public void Init(CrewStation station, RepairMenu repair)
        {
            _station = station;
            _repair = repair;
            _turret = station.GetComponent<TankTurret>();
            _input = station.GetComponent<TankInput>();
            var panel = Ui.Pane("CrewPanel", transform, Vector2.zero, new Vector2(24, 276), new Vector2(470, 244));
            _text = Ui.Label(panel, new Vector2(20, 12), 430, 20, 220);
            _text.alignment = TextAlignmentOptions.TopLeft;
            _text.lineSpacing = 14;
            _panel = panel.gameObject;
            _panel.SetActive(false);
            _input.CrewPanelPressed += Toggle;
            _input.PanelMoved += OnMoved;
        }

        void OnDestroy()
        {
            _input.CrewPanelPressed -= Toggle;
            _input.PanelMoved -= OnMoved;
        }

        /// <summary>A click on a row goes to its next permission, anywhere else on the panel it does nothing.</summary>
        public bool TakesClick(Vector2 pixel)
        {
            if (!IsOpen || !RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_panel.transform, pixel, null)) return false;
            var row = TMP_TextUtilities.FindIntersectingLine(_text, pixel, null) - 1; // the title is the first line
            if (row < 0 || row >= AmmoBar.Shown.Length) return true;
            _row = row;
            var type = AmmoBar.Shown[row];
            _turret.Ammo.SetPermission(type, (CrewUse)(((int)_turret.Ammo.Permission(type) + 1) % 3));
            return true;
        }

        public void Toggle() => _panel.SetActive(!IsOpen);

        void OnMoved(Vector2Int step)
        {
            if (!IsOpen || _repair.IsOpen) return;
            _row = (_row - step.y + AmmoBar.Shown.Length) % AmmoBar.Shown.Length;
            var type = AmmoBar.Shown[_row];
            if (step.x != 0) _turret.Ammo.SetPermission(type, (CrewUse)Mathf.Clamp((int)_turret.Ammo.Permission(type) + step.x, 0, 2));
        }

        void LateUpdate()
        {
            if (!IsOpen) return;
            var t = _station.Texts;
            var lines = new StringBuilder(t.Get("panel.title")).Append('\n');
            for (var i = 0; i < AmmoBar.Shown.Length; i++)
            {
                var type = AmmoBar.Shown[i];
                var line = $"{(i == _row ? "<b>" : "")}{AmmoBar.Name(type, t)}<pos=37%>← {t.Get("use." + _turret.Ammo.Permission(type).ToString().ToLowerInvariant())} →";
                lines.AppendLine(Ui.Tint(line, i == _row ? Ui.Bright : Ui.Dim) + (i == _row ? "</b>" : ""));
            }
            lines.AppendLine($"<size=18>{AmmoBar.Describe(AmmoBar.Shown[_row], t)}");
            lines.Append($"<size=18><alpha=#99>{t.Get("panel.keys")}");
            _text.text = lines.ToString();
        }
    }
}
