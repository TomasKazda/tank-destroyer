using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The middle of the lower row when the player drives: speed, mode and heat of the engine, and what is in the gun.</summary>
    public sealed class DriverGauges : MonoBehaviour
    {
        const float Width = 720, Height = 234, HeatRadius = 78, HeatSweep = 120, Middle = 385, ModeWidth = 300;

        CrewStation _station;
        EngineModel _engine;
        KeyCap _down, _up;
        TMP_Text _title, _state, _heat, _heatTitle;
        ShapeGraphic _heatArc;
        int _shownHeat = -1;

        public RectTransform Panel { get; private set; }
        public SpeedDial Dial { get; private set; }
        internal Selector Modes { get; private set; }
        internal TMP_Text Loaded { get; private set; }
        /// <summary>The mode, or why there is none.</summary>
        public string ModeText => _state.gameObject.activeSelf ? _state.text : Modes.Chosen;

        public void Init(CrewStation station)
        {
            _station = station;
            _engine = station.GetComponent<TankChassis>().Engine;
            Panel = Ui.Pane("Gauges", transform, new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(Width, Height));
            Dial = SpeedDial.Add(Panel, new Vector2(126, 111));

            _down = new KeyCap(Panel, Vector2.zero, new Vector2(0, 156));
            _up = new KeyCap(Panel, Vector2.zero, new Vector2(0, 156));
            _title = Centred(Middle, 156, ModeWidth, 19, 30);
            _title.color = Ui.Dim;
            Modes = new Selector(Panel, Vector2.zero, new Vector2(Middle - ModeWidth / 2, 108), 3, ModeWidth);
            _state = Centred(Middle, 108, ModeWidth, 21, 32);
            _state.color = Ui.Warn;
            Loaded = Centred(Middle, 52, ModeWidth - 20, 18, 28);
            Loaded.color = Ui.Dim;

            var centre = new Vector2(Width - 102, 111);
            var middle = new Vector2(.5f, .5f);
            var heat = Ui.Rect("Heat", Panel, Vector2.zero, centre, Vector2.zero);
            var scale = Ui.Shape("Scale", heat, middle, Vector2.zero, Vector2.one * (2 * HeatRadius + 20));
            scale.Arc(Ui.Line, HeatRadius, 3, -HeatSweep, HeatSweep);
            scale.Arc(Ui.Bad, HeatRadius, 8, Deg(FaultList.HotFrom), HeatSweep);
            for (var i = 0; i <= 10; i++) scale.Line(Ui.Dim, 1.6f, false, ShapeGraphic.OnCircle(HeatRadius + 6, Deg(i / 10f)), ShapeGraphic.OnCircle(HeatRadius + (i % 5 == 0 ? 14 : 11), Deg(i / 10f)));
            _heatArc = Ui.Shape("Arc", heat, middle, Vector2.zero, Vector2.one * (2 * HeatRadius));
            _heat = Ui.Label(heat, Vector2.zero, 120, 38, 48, middle, TextAlignmentOptions.Center);
            _heatTitle = Ui.Label(heat, new Vector2(0, -92), 180, 18, 28, middle, TextAlignmentOptions.Center);
            _heatTitle.color = Ui.Dim;
            NameAll();
        }

        TMP_Text Centred(float x, float y, float width, float size, float height) => Ui.Label(Panel, new Vector2(x - width / 2, y), width, size, height, align: TextAlignmentOptions.Center);

        static float Deg(float share) => (2 * share - 1) * HeatSweep;

        public void NameAll()
        {
            var t = _station.Texts;
            Dial.Name(t);
            _down.Show(Controls.Name("Driver/ModeDown", t));
            _up.Show(Controls.Name("Driver/ModeUp", t));
            _title.text = t.Get("gauge.mode");
            _heatTitle.text = t.Get("gauge.heat");
            var half = _title.GetPreferredValues(_title.text, 1000, 0).x / 2 + 12;
            _down.Box.anchoredPosition = new Vector2(Middle - half - _down.Width, 156);
            _up.Box.anchoredPosition = new Vector2(Middle + half, 156);
            Modes.Name(t.Get("mode.quiet"), t.Get("mode.normal"), t.Get("mode.power"));
            Modes.Panel.anchoredPosition = new Vector2(Middle - Modes.Panel.sizeDelta.x / 2, 108);
        }

        public void Show(bool shown, in SpeedScale scale, float speedKmh, string loaded)
        {
            Panel.gameObject.SetActive(shown);
            if (!shown) return;
            Dial.Show(scale, _engine.Mode, speedKmh);
            Modes.Select((int)_engine.Mode);
            var wrong = !_engine.IsOn || _engine.Overheated;
            Modes.Panel.gameObject.SetActive(!wrong);
            _state.gameObject.SetActive(wrong);
            if (wrong) _state.text = _station.Texts.Get(_engine.IsOn ? "engine.overheated" : "engine.off");
            _state.color = _engine.Overheated && _engine.IsOn ? Ui.Bad : Ui.Warn;
            Loaded.text = loaded;
            var percent = Mathf.RoundToInt(_engine.Heat * 100);
            if (percent == _shownHeat) return;
            _shownHeat = percent;
            _heat.text = $"<b>{percent}</b><size=18> %";
            _heatArc.Clear();
            _heatArc.Arc(_engine.Heat > FaultList.HotFrom ? Ui.Bad : Ui.Bright, HeatRadius - 8, 8, -HeatSweep, Deg(_engine.Heat));
        }
    }
}
