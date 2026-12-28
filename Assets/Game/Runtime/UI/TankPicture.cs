using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Tank from above, armor zones and parts coloured by their state. In the battle and at the base.</summary>
    sealed class TankPicture
    {
        static readonly Color HullColor = new(.28f, .31f, .28f), TurretColor = new(.36f, .4f, .36f);

        readonly Dictionary<ArmorZone, List<Image>> _zones = new();
        readonly Dictionary<VehiclePart, List<Image>> _parts = new();
        readonly RectTransform _turret;

        /// <param name="scale">1 = 30 px per metre.</param>
        public TankPicture(Transform parent, Vector2 corner, Vector2 position, float scale)
        {
            var hull = Ui.Rect("Hull", parent, corner, position, Vector2.zero);
            hull.localScale = Vector3.one * scale;
            Shape(hull, new Vector2(0, 0), new Vector2(108, 200), HullColor, ArmorZone.Roof);
            Zone(hull, ArmorZone.HullFront, new Vector2(0, 94), new Vector2(132, 12));
            Zone(hull, ArmorZone.HullRear, new Vector2(0, -94), new Vector2(132, 12));
            Zone(hull, ArmorZone.HullLeft, new Vector2(-60, 0), new Vector2(12, 172));
            Zone(hull, ArmorZone.HullRight, new Vector2(60, 0), new Vector2(12, 172));
            Part(hull, VehiclePart.LeftTrack, new Vector2(-80, 0), new Vector2(20, 200));
            Part(hull, VehiclePart.RightTrack, new Vector2(80, 0), new Vector2(20, 200));
            Part(hull, VehiclePart.Engine, new Vector2(0, -67), new Vector2(54, 34));

            _turret = Ui.Rect("Turret", hull, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            Part(_turret, VehiclePart.Cannon, new Vector2(0, 88), new Vector2(9, 96));
            Part(_turret, VehiclePart.MachineGun, new Vector2(16, 52), new Vector2(5, 22));
            Shape(_turret, Vector2.zero, new Vector2(80, 84), TurretColor, null);
            Zone(_turret, ArmorZone.TurretFront, new Vector2(0, 38), new Vector2(80, 9));
            Zone(_turret, ArmorZone.TurretRear, new Vector2(0, -38), new Vector2(80, 9));
            Zone(_turret, ArmorZone.TurretSides, new Vector2(-36, 0), new Vector2(9, 64));
            Zone(_turret, ArmorZone.TurretSides, new Vector2(36, 0), new Vector2(9, 64));
            Part(_turret, VehiclePart.TurretDrive, new Vector2(-10, 4), new Vector2(26, 26));
            Part(_turret, VehiclePart.Optics, new Vector2(18, 12), new Vector2(14, 14));
            Part(_turret, VehiclePart.AmmoRack, new Vector2(0, -24), new Vector2(46, 12));
            Part(_turret, VehiclePart.Aps, new Vector2(-46, 10), new Vector2(8, 18));
            Part(_turret, VehiclePart.Aps, new Vector2(46, 10), new Vector2(8, 18));
        }

        void Zone(RectTransform parent, ArmorZone zone, Vector2 at, Vector2 size) => Shape(parent, at, size, DamagePanel.Good, zone);

        void Shape(RectTransform parent, Vector2 at, Vector2 size, Color color, ArmorZone? zone)
        {
            var image = Piece(parent, at, size, color);
            if (zone is { } z) (_zones.TryGetValue(z, out var list) ? list : _zones[z] = new List<Image>()).Add(image);
        }

        void Part(RectTransform parent, VehiclePart part, Vector2 at, Vector2 size) =>
            (_parts.TryGetValue(part, out var list) ? list : _parts[part] = new List<Image>()).Add(Piece(parent, at, size, DamagePanel.Good));

        static Image Piece(RectTransform parent, Vector2 at, Vector2 size, Color color)
        {
            Ui.Fill(Ui.Rect("Edge", parent, new Vector2(.5f, .5f), at, size + Vector2.one * 2), Color.black);
            return Ui.Fill(Ui.Rect("Piece", parent, new Vector2(.5f, .5f), at, size), color);
        }

        /// <summary>Zones react to a click.</summary>
        public void OnZone(Action<ArmorZone> click)
        {
            foreach (var (zone, images) in _zones)
                foreach (var image in images)
                {
                    image.raycastTarget = true;
                    image.name = "Zone_" + zone;
                    var button = image.gameObject.AddComponent<Button>();
                    button.transition = Selectable.Transition.None;
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    button.onClick.AddListener(() => click(zone));
                }
        }

        public void Mark(ArmorZone zone)
        {
            foreach (var image in _zones[zone]) image.color = Ui.Accent;
        }

        public static Color Of(float condition) => condition switch { > .8f => DamagePanel.Good, > .6f => DamagePanel.Worse, _ => DamagePanel.Bad };
        public static Color Of(PartStatus status) => status switch { PartStatus.Ok => DamagePanel.Good, PartStatus.Damaged => DamagePanel.Worse, _ => DamagePanel.Bad };

        public void Show(Func<ArmorZone, float> condition, Func<VehiclePart, PartStatus> status, bool hasAps, float turretYaw)
        {
            _turret.localRotation = Quaternion.Euler(0, 0, -turretYaw);
            foreach (var (zone, images) in _zones)
            {
                var color = Of(condition(zone));
                if (zone == ArmorZone.Roof && color == DamagePanel.Good) color = HullColor; // a large green area would drown the rest
                foreach (var image in images) image.color = color;
            }
            foreach (var (part, images) in _parts)
                foreach (var image in images)
                {
                    var fitted = part != VehiclePart.Aps || hasAps;
                    image.transform.parent.GetChild(image.transform.GetSiblingIndex() - 1).gameObject.SetActive(fitted);
                    image.gameObject.SetActive(fitted);
                    image.color = Of(status(part));
                }
        }
    }
}
