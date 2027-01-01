using System.Collections.Generic;
using System.Text;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Open while R is held: arrows choose the part, letting go confirms.</summary>
    public sealed class RepairMenu : MonoBehaviour
    {
        readonly List<VehiclePart> _broken = new();
        RectTransform _panel;
        TMP_Text _text;
        CrewStation _station;
        VehicleHealth _health;
        TankCrew _crew;
        TankInput _input;
        int _row;

        public bool IsOpen => _panel.gameObject.activeSelf;
        public string Text => _text.text;
        public RectTransform Panel => _panel;

        public void Init(CrewStation station)
        {
            _station = station;
            _health = station.GetComponent<VehicleHealth>();
            _crew = station.GetComponent<TankCrew>();
            _input = station.GetComponent<TankInput>();
            _panel = Ui.Pane("RepairMenu", transform, new Vector2(.5f, .5f), new Vector2(0, -170), new Vector2(560, 100));
            _text = Ui.Label(_panel, new Vector2(20, 10), 520, 24, 80);
            _text.rectTransform.anchorMax = new Vector2(0, 1);
            _text.rectTransform.sizeDelta = new Vector2(520, -20);
            _text.alignment = TextAlignmentOptions.TopLeft;
            _text.lineSpacing = 12;
            _panel.gameObject.SetActive(false);
            _input.RepairHeld += Open;
            _input.RepairReleased += Confirm;
            _input.RepairAborted += Close;
            _input.PanelMoved += OnMoved;
        }

        void OnDestroy()
        {
            _input.RepairHeld -= Open;
            _input.RepairReleased -= Confirm;
            _input.RepairAborted -= Close;
            _input.PanelMoved -= OnMoved;
        }

        void Open()
        {
            Collect();
            _row = 0;
            if (_broken.Count == 0) _station.Announce(CrewStatus.NothingToRepair(_health.Parts));
            else _panel.gameObject.SetActive(true);
        }

        void Close() => _panel.gameObject.SetActive(false);

        void Collect()
        {
            _broken.Clear();
            foreach (var part in FieldRepair.Repairable)
                if (!_health.Parts.Works(part)) _broken.Add(part);
        }

        void OnMoved(Vector2Int step)
        {
            if (IsOpen) _row -= step.y;
        }

        void Confirm()
        {
            if (!IsOpen) return;
            Close();
            Collect(); // a hit may have changed the list since the last frame
            if (_broken.Count == 0) return;
            var part = _broken[Wrapped];
            if (!_crew.StartRepair(part)) _station.Announce("repair.no_kit");
        }

        int Wrapped => (_row % _broken.Count + _broken.Count) % _broken.Count;

        void LateUpdate()
        {
            if (!IsOpen) return;
            Collect();
            if (_broken.Count == 0)
            {
                Close();
                return;
            }
            var t = _station.Texts;
            var lines = new StringBuilder(t.Get("repair.title")).Append('\n');
            for (var i = 0; i < _broken.Count; i++)
            {
                var part = _broken[i];
                var note = !FieldRepair.NeedsKit(part) ? "repair.free" : _crew.FreeKitsFor(part) > 0 ? "repair.with_kit" : "repair.missing_kit";
                var line = $"{Ui.Capital(CrewStatus.PartName(part, null, t))}<pos=50%>{t.Get(note)}";
                lines.AppendLine(i == Wrapped ? $"<b>{Ui.Tint(line, Ui.Bright)}</b>" : Ui.Tint(line, Ui.Dim));
            }
            lines.Append($"<size=18><alpha=#99>{t.Get("repair.keys")}");
            _text.text = lines.ToString();
            _panel.sizeDelta = new Vector2(560, 100 + 37 * _broken.Count);
        }
    }
}
