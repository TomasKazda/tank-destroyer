using System.Text;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Tank from above in the lower right corner: armor zones, parts, speed and engine.</summary>
    public sealed class DamagePanel : MonoBehaviour
    {
        public static readonly Color Good = new(.48f, .76f, .45f), Worse = Ui.Warn, Bad = Ui.Bad; // green only for what is done or bought
        internal static readonly VehiclePart[] Listed =
        {
            VehiclePart.LeftTrack, VehiclePart.RightTrack, VehiclePart.Engine, VehiclePart.Cannon, VehiclePart.TurretDrive,
            VehiclePart.Optics, VehiclePart.MachineGun, VehiclePart.Aps, VehiclePart.AmmoRack
        };

        VehicleHealth _health;
        TankTurret _turret;
        ActiveProtection _protection;
        CrewStation _station;
        TankChassis _chassis;
        TankPicture _picture;
        TMP_Text _damage, _supplies, _drive;

        public RectTransform Panel { get; private set; }
        public string Text => _damage.text + "\n" + _supplies.text + "\n" + _drive.text;

        public void Init(CrewStation station)
        {
            _station = station;
            _health = station.GetComponent<VehicleHealth>();
            _turret = station.GetComponent<TankTurret>();
            _chassis = station.GetComponent<TankChassis>();
            _protection = station.GetComponent<ActiveProtection>();

            var panel = Panel = Ui.Box("Vehicle", transform, Vector2.right, new Vector2(-24, 24), new Vector2(360, 470));
            _picture = new TankPicture(panel, new Vector2(.5f, 1), new Vector2(0, -135), 1);

            _damage = Ui.Label(panel, new Vector2(20, 122), 244, 17, 100);
            _damage.alignment = TextAlignmentOptions.BottomLeft;
            _supplies = Ui.Label(panel, new Vector2(-16, 122), 130, 18, 100, Vector2.right, TextAlignmentOptions.BottomRight);
            _drive = Ui.Label(panel, new Vector2(20, 8), 330, 22, 112);
        }

        public Color ColorOf(ArmorZone zone) => TankPicture.Of(_health.Armor.Condition(zone));
        public Color ColorOf(VehiclePart part) => TankPicture.Of(_health.Parts[part]);

        void LateUpdate()
        {
            _picture.Show(_health.Armor.Condition, part => _health.Parts[part], _health.Build.Aps, _turret.TurretYaw);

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
    }
}
