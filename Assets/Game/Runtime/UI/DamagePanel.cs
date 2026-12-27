using System.Collections.Generic;
using System.Text;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Tank from above in the lower right corner: armor zones, parts, speed and engine.</summary>
    public sealed class DamagePanel : MonoBehaviour
    {
        public static readonly Color Good = new(.48f, .76f, .45f), Worse = new(.95f, .65f, .2f), Bad = new(1f, .36f, .3f);
        static readonly Color HullColor = new(.28f, .31f, .28f), TurretColor = new(.36f, .4f, .36f);
        static readonly VehiclePart[] Listed =
        {
            VehiclePart.LeftTrack, VehiclePart.RightTrack, VehiclePart.Engine, VehiclePart.Cannon, VehiclePart.TurretDrive,
            VehiclePart.Optics, VehiclePart.MachineGun, VehiclePart.Aps, VehiclePart.AmmoRack
        };

        readonly Dictionary<ArmorZone, List<Image>> _zones = new();
        readonly Dictionary<VehiclePart, List<Image>> _parts = new();
        VehicleHealth _health;
        TankTurret _turret;
        ActiveProtection _protection;
        CrewStation _station;
        TankChassis _chassis;
        RectTransform _turretPicture;
        TMP_Text _damage, _supplies, _drive;

        public string Text => _damage.text + "\n" + _supplies.text + "\n" + _drive.text;

        public void Init(CrewStation station)
        {
            _station = station;
            _health = station.GetComponent<VehicleHealth>();
            _turret = station.GetComponent<TankTurret>();
            _chassis = station.GetComponent<TankChassis>();
            _protection = station.GetComponent<ActiveProtection>();

            var panel = Ui.Box("Vehicle", transform, Vector2.right, new Vector2(-24, 24), new Vector2(360, 470));
            var centre = new Vector2(.5f, .5f);
            var hull = Ui.Rect("Hull", panel, new Vector2(.5f, 1), new Vector2(0, -135), Vector2.zero); // 30 px per metre
            Shape(hull, new Vector2(0, 0), new Vector2(108, 200), HullColor, ArmorZone.Roof);
            Zone(hull, ArmorZone.HullFront, new Vector2(0, 94), new Vector2(132, 12));
            Zone(hull, ArmorZone.HullRear, new Vector2(0, -94), new Vector2(132, 12));
            Zone(hull, ArmorZone.HullLeft, new Vector2(-60, 0), new Vector2(12, 172));
            Zone(hull, ArmorZone.HullRight, new Vector2(60, 0), new Vector2(12, 172));
            Part(hull, VehiclePart.LeftTrack, new Vector2(-80, 0), new Vector2(20, 200));
            Part(hull, VehiclePart.RightTrack, new Vector2(80, 0), new Vector2(20, 200));
            Part(hull, VehiclePart.Engine, new Vector2(0, -67), new Vector2(54, 34));

            _turretPicture = Ui.Rect("Turret", hull, centre, Vector2.zero, Vector2.zero);
            Part(_turretPicture, VehiclePart.Cannon, new Vector2(0, 88), new Vector2(9, 96));
            Part(_turretPicture, VehiclePart.MachineGun, new Vector2(16, 52), new Vector2(5, 22));
            Shape(_turretPicture, Vector2.zero, new Vector2(80, 84), TurretColor, null);
            Zone(_turretPicture, ArmorZone.TurretFront, new Vector2(0, 38), new Vector2(80, 9));
            Zone(_turretPicture, ArmorZone.TurretRear, new Vector2(0, -38), new Vector2(80, 9));
            Zone(_turretPicture, ArmorZone.TurretSides, new Vector2(-36, 0), new Vector2(9, 64));
            Zone(_turretPicture, ArmorZone.TurretSides, new Vector2(36, 0), new Vector2(9, 64));
            Part(_turretPicture, VehiclePart.TurretDrive, new Vector2(-10, 4), new Vector2(26, 26));
            Part(_turretPicture, VehiclePart.Optics, new Vector2(18, 12), new Vector2(14, 14));
            Part(_turretPicture, VehiclePart.AmmoRack, new Vector2(0, -24), new Vector2(46, 12));
            Part(_turretPicture, VehiclePart.Aps, new Vector2(-46, 10), new Vector2(8, 18));
            Part(_turretPicture, VehiclePart.Aps, new Vector2(46, 10), new Vector2(8, 18));

            _damage = Ui.Label(panel, new Vector2(20, 122), 230, 18, 100);
            _damage.alignment = TextAlignmentOptions.BottomLeft;
            _supplies = Ui.Label(panel, new Vector2(-16, 122), 130, 18, 100, Vector2.right, TextAlignmentOptions.BottomRight);
            _drive = Ui.Label(panel, new Vector2(20, 8), 330, 22, 112);
        }

        void Zone(RectTransform parent, ArmorZone zone, Vector2 at, Vector2 size) => Shape(parent, at, size, Good, zone);

        void Shape(RectTransform parent, Vector2 at, Vector2 size, Color color, ArmorZone? zone)
        {
            var image = Piece(parent, at, size, color);
            if (zone is { } z) (_zones.TryGetValue(z, out var list) ? list : _zones[z] = new List<Image>()).Add(image);
        }

        void Part(RectTransform parent, VehiclePart part, Vector2 at, Vector2 size) =>
            (_parts.TryGetValue(part, out var list) ? list : _parts[part] = new List<Image>()).Add(Piece(parent, at, size, Good));

        static Image Piece(RectTransform parent, Vector2 at, Vector2 size, Color color)
        {
            Ui.Fill(Ui.Rect("Edge", parent, new Vector2(.5f, .5f), at, size + Vector2.one * 2), Color.black);
            return Ui.Fill(Ui.Rect("Piece", parent, new Vector2(.5f, .5f), at, size), color);
        }

        public Color ColorOf(ArmorZone zone) => _health.Armor.Condition(zone) switch { > .8f => Good, > .6f => Worse, _ => Bad };

        public Color ColorOf(VehiclePart part) => _health.Parts[part] switch { PartStatus.Ok => Good, PartStatus.Damaged => Worse, _ => Bad };

        void LateUpdate()
        {
            _turretPicture.localRotation = Quaternion.Euler(0, 0, -_turret.TurretYaw);
            foreach (var (zone, images) in _zones)
                foreach (var image in images)
                    image.color = zone == ArmorZone.Roof && ColorOf(zone) == Good ? HullColor : ColorOf(zone); // a large green area would drown the rest
            foreach (var (part, images) in _parts)
                foreach (var image in images)
                {
                    image.transform.parent.GetChild(image.transform.GetSiblingIndex() - 1).gameObject.SetActive(Fitted(part));
                    image.gameObject.SetActive(Fitted(part));
                    image.color = ColorOf(part);
                }

            var texts = _station.Texts;
            var lines = new StringBuilder();
            foreach (var part in Listed)
                if (_health.Parts[part] != PartStatus.Ok)
                    lines.AppendLine(Ui.Tint(Ui.Capital(CrewStatus.PartName(part, _health.Parts.Works(part) ? "damaged" : "disabled", texts)), ColorOf(part)));
            _damage.text = lines.ToString().TrimEnd();
            _supplies.text = (_health.Build.Aps ? texts.Get("hud.aps", _protection.Charges) + "\n" : "") + texts.Get("hud.kits", _health.Kits);

            var engine = _chassis.Engine;
            var mode = !engine.IsOn ? "engine.off" : engine.Overheated ? "engine.overheated" : "mode." + engine.Mode.ToString().ToLowerInvariant();
            _drive.text = $"<size=38>{texts.Get("hud.speed", Mathf.RoundToInt(Mathf.Abs(_chassis.SpeedKmh)))}</size>\n"
                          + $"{texts.Get(mode)}, {texts.Get("hud.heat", Mathf.RoundToInt(engine.Heat * 100))}\n"
                          + (!_health.Parts.CannonWorks ? Ui.Capital(CrewStatus.PartName(VehiclePart.Cannon, "disabled", texts))
                              : _turret.Ammo.Count(_turret.Ammo.Loaded) == 0 ? texts.Get("hud.no_shells")
                              : _turret.ReloadRemaining > 0 ? texts.Get("hud.reload", _turret.ReloadRemaining) : texts.Get("hud.ready"));
        }

        bool Fitted(VehiclePart part) => part != VehiclePart.Aps || _health.Build.Aps;
    }
}
