using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Tank from above. What is well is only an outline, what is damaged is filled with the colour of its state. In the battle and at the base.</summary>
    sealed class TankPicture
    {
        /// <summary>The drawing is 200 × 300, this makes the tank as large as 30 px per metre.</summary>
        const float Unit = .88f, LineWidth = 1.6f;
        static readonly Color HullColor = new(.11f, .133f, .106f), PlateColor = new(.169f, .196f, .165f), TurretColor = new(.224f, .259f, .227f);
        static readonly Vector2 TurretAt = new(100, 140);

        sealed class Piece
        {
            public ShapeGraphic Graphic;
            public Color Base, Fill;
            public Vector2[][] Areas, Lines;
        }

        readonly Dictionary<ArmorZone, List<Piece>> _zones = new();
        readonly Dictionary<VehiclePart, List<Piece>> _parts = new();
        readonly RectTransform _hull, _turret;

        /// <param name="scale">1 = 30 px per metre.</param>
        public TankPicture(Transform parent, Vector2 corner, Vector2 position, float scale)
        {
            _hull = Ui.Rect("Hull", parent, corner, position, Vector2.zero);
            _hull.localScale = Vector3.one * scale;
            Track(VehiclePart.LeftTrack, 28);
            Track(VehiclePart.RightTrack, 152);
            Zone(ArmorZone.Roof, HullColor, _hull, P(52, 44, 64, 24, 136, 24, 148, 44, 148, 256, 52, 256));
            Zone(ArmorZone.HullFront, PlateColor, _hull, P(52, 44, 64, 24, 136, 24, 148, 44, 140, 56, 60, 56));
            Zone(ArmorZone.HullRear, PlateColor, _hull, P(60, 246, 140, 246, 140, 256, 60, 256));
            Zone(ArmorZone.HullLeft, PlateColor, _hull, P(50, 60, 58, 60, 58, 240, 50, 240));
            Zone(ArmorZone.HullRight, PlateColor, _hull, P(142, 60, 150, 60, 150, 240, 142, 240));
            Part(VehiclePart.Engine, PlateColor, _hull, new[] { P(66, 206, 134, 206, 134, 240, 66, 240) }, P(72, 213, 128, 213), P(72, 220, 128, 220), P(72, 227, 128, 227), P(72, 234, 128, 234));

            _turret = Ui.Rect("Turret", _hull, new Vector2(.5f, .5f), At(TurretAt, new Vector2(100, 150)), Vector2.zero);
            Part(VehiclePart.Cannon, TurretColor, _turret, new[] { P(96.5f, -22, 103.5f, -22, 103.5f, 92, 96.5f, 92), P(94, 26, 106, 26, 106, 52, 94, 52) });
            Part(VehiclePart.MachineGun, TurretColor, _turret, new[] { P(110, 66, 114, 66, 114, 94, 110, 94) });
            Part(VehiclePart.Aps, TurretColor, _turret, new[] { P(44, 128, 51, 128, 51, 146, 44, 146) });
            Part(VehiclePart.Aps, TurretColor, _turret, new[] { P(149, 128, 156, 128, 156, 146, 149, 146) });
            Put("Shell", TurretColor, _turret, new[] { P(84, 92, 116, 92, 146, 122, 142, 184, 128, 196, 72, 196, 58, 184, 54, 122) });
            Zone(ArmorZone.TurretFront, TurretColor, _turret, P(54, 122, 84, 92, 86, 101, 63, 124), P(84, 92, 116, 92, 114, 101, 86, 101), P(146, 122, 116, 92, 114, 101, 137, 124));
            Zone(ArmorZone.TurretSides, TurretColor, _turret, P(54, 122, 63, 124, 66, 180, 58, 184));
            Zone(ArmorZone.TurretSides, TurretColor, _turret, P(146, 122, 137, 124, 134, 180, 142, 184));
            Zone(ArmorZone.TurretRear, TurretColor, _turret, P(58, 184, 66, 180, 75, 187, 72, 196), P(72, 196, 75, 187, 125, 187, 128, 196), P(142, 184, 134, 180, 125, 187, 128, 196));
            Part(VehiclePart.TurretDrive, TurretColor, _turret, new[] { Circle(84, 140, 12) });
            Part(VehiclePart.Optics, TurretColor, _turret, new[] { P(112, 116, 126, 116, 126, 130, 112, 130) });
            Part(VehiclePart.AmmoRack, TurretColor, _turret, new[] { P(78, 163, 122, 163, 122, 177, 78, 177) });
        }

        /// <summary>Pairs of coordinates of the drawing, y down.</summary>
        static Vector2[] P(params float[] xy)
        {
            var points = new Vector2[xy.Length / 2];
            for (var i = 0; i < points.Length; i++) points[i] = new Vector2(xy[2 * i], xy[2 * i + 1]);
            return points;
        }

        static Vector2[] Circle(float x, float y, float radius)
        {
            var points = new Vector2[20];
            for (var i = 0; i < points.Length; i++) points[i] = new Vector2(x, y) + ShapeGraphic.OnCircle(radius, i * 360f / points.Length);
            return points;
        }

        void Track(VehiclePart part, float x)
        {
            var links = new List<Vector2[]>();
            for (var y = 43; y < 256; y += 13) links.Add(P(x, y, x + 20, y));
            Part(part, PlateColor, _hull, new[] { P(x, 30, x + 20, 30, x + 20, 256, x, 256) }, links.ToArray());
        }

        void Zone(ArmorZone zone, Color color, RectTransform parent, params Vector2[][] areas) =>
            (_zones.TryGetValue(zone, out var list) ? list : _zones[zone] = new List<Piece>()).Add(Put("Zone_" + zone, color, parent, areas));

        void Part(VehiclePart part, Color color, RectTransform parent, Vector2[][] areas, params Vector2[][] lines) =>
            (_parts.TryGetValue(part, out var list) ? list : _parts[part] = new List<Piece>()).Add(Put("Part_" + part, color, parent, areas, lines));

        /// <summary>The rectangle is as large as the shape, so the middle of it can be clicked.</summary>
        Piece Put(string name, Color color, RectTransform parent, Vector2[][] areas, params Vector2[][] lines)
        {
            Vector2 low = areas[0][0], high = low;
            foreach (var area in areas)
                foreach (var point in area) (low, high) = (Vector2.Min(low, point), Vector2.Max(high, point));
            var middle = (low + high) / 2;
            var origin = parent == _hull ? new Vector2(100, 150) : TurretAt;
            var piece = new Piece
            {
                Graphic = Ui.Shape(name, parent, new Vector2(.5f, .5f), At(middle, origin), (high - low) * Unit), Base = color,
                Areas = Array.ConvertAll(areas, a => Array.ConvertAll(a, p => At(p, middle))), Lines = Array.ConvertAll(lines, l => Array.ConvertAll(l, p => At(p, middle)))
            };
            Draw(piece, color);
            return piece;
        }

        static Vector2 At(Vector2 point, Vector2 origin) => new((point.x - origin.x) * Unit, (origin.y - point.y) * Unit);

        static void Draw(Piece piece, Color fill)
        {
            if (piece.Fill == fill) return;
            piece.Fill = fill;
            var well = fill == piece.Base;
            piece.Graphic.Clear();
            foreach (var area in piece.Areas)
            {
                piece.Graphic.Fill(fill, area);
                piece.Graphic.Line(well ? Ui.Outline : fill, LineWidth, true, area);
            }
            foreach (var line in piece.Lines) piece.Graphic.Line(well ? Ui.Outline : Ui.Ink, LineWidth, false, line);
        }

        internal Vector3 Place => _hull.position;
        internal Color FillOf(ArmorZone zone) => _zones[zone][0].Fill;
        internal Color FillOf(VehiclePart part) => _parts[part][0].Fill;

        /// <summary>Zones react to a click.</summary>
        public void OnZone(Action<ArmorZone> click)
        {
            foreach (var (zone, pieces) in _zones)
                foreach (var piece in pieces)
                {
                    piece.Graphic.raycastTarget = true;
                    var button = piece.Graphic.gameObject.AddComponent<Button>();
                    button.transition = Selectable.Transition.None;
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    button.onClick.AddListener(() => click(zone));
                }
        }

        public void Mark(ArmorZone zone)
        {
            foreach (var piece in _zones[zone]) Draw(piece, Ui.Bright);
        }

        public static Color Of(float condition) => condition switch { > FineAbove => DamagePanel.Good, > WeakAbove => DamagePanel.Worse, _ => DamagePanel.Bad };
        public static Color Of(PartStatus status) => status switch { PartStatus.Ok => DamagePanel.Good, PartStatus.Damaged => DamagePanel.Worse, _ => DamagePanel.Bad };
        const float FineAbove = FaultList.WeakBelow, WeakAbove = FaultList.BadBelow;

        public void Show(Func<ArmorZone, float> condition, Func<VehiclePart, PartStatus> status, bool hasAps, float turretYaw)
        {
            _turret.localRotation = Quaternion.Euler(0, 0, -turretYaw);
            foreach (var (zone, pieces) in _zones)
            {
                var worn = condition(zone);
                foreach (var piece in pieces) Draw(piece, worn > FineAbove ? piece.Base : Of(worn));
            }
            foreach (var (part, pieces) in _parts)
                foreach (var piece in pieces)
                {
                    piece.Graphic.gameObject.SetActive(part != VehiclePart.Aps || hasAps);
                    Draw(piece, status(part) == PartStatus.Ok ? piece.Base : Of(status(part)));
                }
        }
    }
}
