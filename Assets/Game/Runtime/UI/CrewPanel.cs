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
            var panel = Ui.Box("CrewPanel", transform, Vector2.zero, new Vector2(24, 212), new Vector2(620, 262));
            _text = Ui.Label(panel, new Vector2(20, 12), 580, 22, 238);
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

        void Toggle() => _panel.SetActive(!IsOpen);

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
                var line = $"{AmmoBar.Name(type, t)}<pos=45%>← {t.Get("use." + _turret.Ammo.Permission(type).ToString().ToLowerInvariant())} →";
                lines.AppendLine(i == _row ? Ui.Tint(line, Ui.Accent) : line);
            }
            lines.AppendLine($"<size=18>{AmmoBar.Describe(AmmoBar.Shown[_row], t)}");
            lines.Append($"<size=18><alpha=#99>{t.Get("panel.keys")}");
            _text.text = lines.ToString();
        }
    }
}
