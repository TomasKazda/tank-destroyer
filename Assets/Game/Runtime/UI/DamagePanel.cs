using System.Collections.Generic;
using System.Linq;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Lower right corner: speed, the tank from above, what is wrong with it in words, and repair kits. The picture and the list are in every seat on the same place.</summary>
    public sealed class DamagePanel : MonoBehaviour
    {
        /// <summary>Green is only for what is done or bought, a healthy tank is an outline.</summary>
        public static readonly Color Good = new(.48f, .76f, .45f), Worse = Ui.Warn, Bad = Ui.Bad;
        internal static VehiclePart[] Listed => FaultList.Parts;

        const float Width = 400, Side = 16, WithSpeed = 480, WithoutSpeed = 428, RowHeight = 24, ListBottom = 56, PictureAt = 307, PictureScale = .85f;

        readonly List<Fault> _faults = new();
        readonly (Image sign, TMP_Text text)[] _rows = new (Image, TMP_Text)[FaultList.Rows];
        VehicleHealth _health;
        TankTurret _turret;
        ActiveProtection _protection;
        CrewStation _station;
        TankChassis _chassis;
        TankPicture _picture;
        TMP_Text _supplies;

        public RectTransform Panel { get; private set; }
        public SpeedBar Speed { get; private set; }
        public string[] Faults => _rows.Where(r => r.text.text != "").Select(r => r.text.text).ToArray();
        public string Text => string.Join("\n", Faults) + "\n" + _supplies.text;
        internal TMP_Text Row(int i) => _rows[i].text;
        internal Vector3 PicturePlace => _picture.Place;

        public void Init(CrewStation station)
        {
            _station = station;
            _health = station.GetComponent<VehicleHealth>();
            _turret = station.GetComponent<TankTurret>();
            _chassis = station.GetComponent<TankChassis>();
            _protection = station.GetComponent<ActiveProtection>();

            Panel = Ui.Pane("Vehicle", transform, Vector2.right, new Vector2(-24, 24), new Vector2(Width, WithSpeed));
            _picture = new TankPicture(Panel, new Vector2(.5f, 0), new Vector2(0, PictureAt), PictureScale);
            Speed = SpeedBar.Add(Panel, Vector2.up, new Vector2(Side, -12), Width - 2 * Side);

            foreach (var y in new[] { ListBottom - 8, ListBottom + RowHeight * FaultList.Rows + 6 })
                Ui.Fill(Ui.Rect("Line", Panel, Vector2.zero, new Vector2(Side, y), new Vector2(Width - 2 * Side, 1)), Ui.Line);
            for (var i = 0; i < _rows.Length; i++)
            {
                var y = ListBottom + RowHeight * (_rows.Length - 1 - i);
                var sign = Ui.Fill(Ui.Rect("Sign", Panel, Vector2.zero, new Vector2(Side, y + 7), new Vector2(10, 10)), Ui.Warn);
                _rows[i] = (sign, Ui.Label(Panel, new Vector2(Side + 20, y), Width - 2 * Side - 20, 19, RowHeight));
            }
            _supplies = Ui.Label(Panel, new Vector2(Side, 12), Width - 2 * Side, 19, 28);
            NameAll();
        }

        public Color ColorOf(ArmorZone zone) => TankPicture.Of(_health.Armor.Condition(zone));
        public Color ColorOf(VehiclePart part) => TankPicture.Of(_health.Parts[part]);

        public void NameAll() => Speed.Name(_station.Texts);

        /// <param name="withSpeed">The driver has the dial.</param>
        public void Show(in SpeedScale scale, bool withSpeed)
        {
            Panel.sizeDelta = new Vector2(Width, withSpeed ? WithSpeed : WithoutSpeed);
            Speed.gameObject.SetActive(withSpeed);
            var engine = _chassis.Engine;
            if (withSpeed) Speed.Show(scale, engine.Mode, _chassis.SpeedKmh);

            _picture.Show(_health.Armor.Condition, part => _health.Parts[part], _health.Build.Aps, _turret.TurretYaw);
            var t = _station.Texts;
            FaultList.Collect(_health.Parts, _health.Armor.Condition, _health.Build.Aps, engine.Heat, engine.Overheated, _faults);
            var shown = FaultList.Shown(_faults.Count);
            for (var i = 0; i < _rows.Length; i++)
            {
                var (sign, text) = _rows[i];
                sign.gameObject.SetActive(i < shown);
                text.rectTransform.anchoredPosition = new Vector2(i < shown ? Side + 20 : Side, text.rectTransform.anchoredPosition.y);
                text.text = i < shown ? Describe(_faults[i], t) : i == 0 ? t.Get("hud.no_faults") : i == shown && shown < _faults.Count ? t.Get("hud.more", _faults.Count - shown) : "";
                text.color = i >= shown ? Ui.Dim : sign.color = _faults[i].Severe ? Ui.Bad : Ui.Warn;
            }
            _supplies.text = t.Get("hud.kits", _health.Kits) + (_health.Build.Aps ? "      " + t.Get("hud.aps", _protection.Charges) : "");
        }

        static string Describe(in Fault fault, TextTable t) => fault.Kind switch
        {
            FaultKind.Part => Ui.Capital(CrewStatus.PartName(fault.Part, fault.Severe ? "disabled" : "damaged", t)),
            FaultKind.EngineOverheated => t.Get("engine.overheated"),
            FaultKind.EngineHot => t.Get("fault.engine.hot"),
            _ => t.Get(fault.Severe ? "fault.armor.bad" : "fault.armor.weak", t.Get("zone." + fault.Zone.ToString().ToLowerInvariant()))
        };
    }
}
