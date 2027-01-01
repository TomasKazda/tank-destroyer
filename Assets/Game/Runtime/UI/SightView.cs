using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    public enum GunSign { Ready, Loading, Out }

    /// <summary>
    /// What lies in the picture of the optics: the cross, where the gun points, where to aim at a target that moves, and at the gun
    /// a thin frame and one line with the state of the gun, the distance, the shell and the magnification. Nothing darkens the view of the gunner.
    /// </summary>
    public sealed class SightView : MonoBehaviour
    {
        /// <summary>How far the frame reaches into the picture.</summary>
        public const float Rim = 10;
        const float Corner = 34, RimStroke = 40, ReadoutY = -262, ReadoutHeight = 52, CellSide = 22, SignSize = 18;
        static readonly Color RimColor = new(.024f, .031f, .024f), Shade = new(0, 0, 0, .6f);

        CrewStation _station;
        CameraRig _rig;
        AutoNavigator _navigator;
        TankTurret _turret;
        TankSockets _sockets;
        ShapeGraphic _frame, _cross, _smallCross;
        RectTransform _picture, _gunMarker, _leadMarker, _readout;
        Image _sign;
        Image[] _signBorder;
        readonly TMP_Text[] _cells = new TMP_Text[4];
        readonly RectTransform[] _dividers = new RectTransform[3];
        readonly float[] _widths = new float[4];
        TMP_Text _distance, _lead;
        Vector2 _framed;

        public bool FrameShown => _frame.gameObject.activeSelf;
        public GunSign Sign { get; private set; }
        public string ReadoutText => string.Join(" | ", System.Array.ConvertAll(_cells, c => c.text));
        /// <summary>At the gun why the barrel does not follow, in the periscope how the precise aim is doing.</summary>
        public string AimText { get; private set; } = "";
        internal TMP_Text Aim { get; private set; }
        /// <summary>Precisely aimed target as seen by the player at the gun: where to point the cross.</summary>
        public Vector3? LeadPoint { get; private set; }
        public string LeadText => _lead.text;

        public void Init(CrewStation station)
        {
            _station = station;
            _rig = station.GetComponent<CameraRig>();
            _navigator = station.GetComponent<AutoNavigator>();
            _turret = station.GetComponent<TankTurret>();
            _sockets = station.GetComponent<TankSockets>();
            _picture = (RectTransform)transform;
            var centre = new Vector2(.5f, .5f);

            _frame = Ui.Shape("SightFrame", transform, centre, Vector2.zero, Vector2.zero);
            _cross = Ui.Shape("Cross", transform, centre, Vector2.zero, Vector2.one * 600);
            foreach (var (color, more) in new[] { (Shade, 3f), (Ui.Bright, 0f) }) // a dark edge, or it gets lost in the sky
            {
                _cross.Line(color, 2 + more, false, new Vector2(-300, 0), new Vector2(-50, 0));
                _cross.Line(color, 2 + more, false, new Vector2(50, 0), new Vector2(300, 0));
                _cross.Line(color, 2 + more, false, new Vector2(0, -50), new Vector2(0, -225));
                for (var i = 2; i <= 5; i++)
                {
                    var half = i % 2 == 0 ? 11 : 6;
                    foreach (var side in new[] { -1, 1 }) _cross.Line(color, 2 + more, false, new Vector2(side * i * 50, -half), new Vector2(side * i * 50, half));
                    if (i < 5) _cross.Line(color, 2 + more, false, new Vector2(-half, -i * 50), new Vector2(half, -i * 50));
                }
            }
            _smallCross = Ui.Shape("SmallCross", transform, centre, Vector2.zero, Vector2.one * 120);
            foreach (var (from, to) in new[] { (new Vector2(-56, 0), new Vector2(-12, 0)), (new Vector2(12, 0), new Vector2(56, 0)), (new Vector2(0, -12), new Vector2(0, -56)) }) _smallCross.Line(Ui.Bright, 2, false, from, to);
            _distance = Ui.Label(_smallCross.transform, new Vector2(150, -44), 200, 24, 32, centre);
            Aim = Ui.Label(_smallCross.transform, new Vector2(150, -76), 360, 22, 32, centre);
            Aim.rectTransform.pivot = new Vector2(.28f, .5f); // same left edge as the distance
            Aim.color = Ui.Mark;

            _readout = Ui.Pane("Readout", transform, centre, new Vector2(0, ReadoutY), new Vector2(600, ReadoutHeight));
            var sign = Ui.Rect("Sign", _readout, new Vector2(0, .5f), new Vector2(CellSide, 0), Vector2.one * SignSize);
            _sign = Ui.Fill(sign, Ui.Bright);
            _signBorder = Ui.Border(sign, Ui.Bright, 2);
            for (var i = 0; i < _cells.Length; i++) _cells[i] = Ui.Label(_readout, Vector2.zero, 100, 27, ReadoutHeight, align: i == 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
            for (var i = 0; i < _dividers.Length; i++) Ui.Fill(_dividers[i] = Ui.Rect("Divider", _readout, Vector2.zero, Vector2.zero, new Vector2(1, ReadoutHeight)), Ui.Line);

            _leadMarker = Ui.Rect("LeadMarker", transform, Vector2.zero, Vector2.zero, new Vector2(26, 26));
            _leadMarker.pivot = centre;
            Ui.Border(_leadMarker, Color.white, 2);
            _lead = Ui.Label(_leadMarker, new Vector2(0, 26), 200, 22, 30, centre, TextAlignmentOptions.Center);
            _gunMarker = Ui.Rect("GunMarker", transform, Vector2.zero, Vector2.zero, new Vector2(12, 12));
            _gunMarker.pivot = centre;
            _gunMarker.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Fill(_gunMarker, Ui.Mark);
            NameAll();
        }

        /// <summary>Every cell is as wide as the longest thing it says, so the line does not jump about.</summary>
        public void NameAll()
        {
            var t = _station.Texts;
            float Widest(int cell, params string[] texts)
            {
                var widest = 0f;
                foreach (var text in texts) widest = Mathf.Max(widest, _cells[cell].GetPreferredValues(text, 1000, 0).x);
                return Mathf.Ceil(widest);
            }
            _widths[0] = Widest(0, t.Get("hud.ready"), t.Get("hud.reload", 88.8f), t.Get("hud.no_shells"));
            _widths[1] = Widest(1, t.Get("hud.distance", 8888));
            _widths[2] = Widest(2, System.Array.ConvertAll(AmmoBar.Shown, a => AmmoBar.Name(a, t)));
            _widths[3] = Widest(3, t.Get("hud.magnification", 88));
        }

        /// <param name="gun">State of the gun in words.</param>
        public void Show(string gun, GunSign sign)
        {
            var aiming = _station.Role == CrewRole.Gunner;
            _frame.gameObject.SetActive(aiming);
            _cross.gameObject.SetActive(aiming);
            _readout.gameObject.SetActive(aiming);
            _smallCross.gameObject.SetActive(_station.OnPeriscope);
            if (aiming) FitFrame();
            ShowPreciseAim(aiming);
            var camera = Camera.main;
            _gunMarker.gameObject.SetActive(aiming && camera);
            if (!_rig.InOptics) return;
            var t = _station.Texts;
            var distance = _rig.MeasuredDistance is { } metres ? t.Get("hud.distance", metres) : null;
            var zoom = t.Get("hud.magnification", _rig.Magnification);
            _distance.text = distance == null ? zoom : $"{distance}, {zoom}";
            if (!aiming) return;
            Sign = AimText != "" ? GunSign.Out : sign;
            Write(AimText != "" ? AimText : gun, distance ?? "----", AmmoBar.Name(_turret.Ammo.Loaded, t), zoom);
            if (camera) PointGun(camera);
        }

        void Write(string gun, string distance, string shell, string zoom)
        {
            _sign.color = Sign switch { GunSign.Ready => Ui.Bright, GunSign.Out => Ui.Bad, _ => Color.clear };
            foreach (var line in _signBorder) line.color = Sign == GunSign.Out ? Ui.Bad : Ui.Bright;
            if (_cells[0].text == gun && _cells[1].text == distance && _cells[2].text == shell && _cells[3].text == zoom) return;
            (_cells[0].text, _cells[1].text, _cells[2].text, _cells[3].text) = (gun, distance, shell, zoom);
            var x = CellSide + SignSize + 12;
            for (var i = 0; i < _cells.Length; i++)
            {
                var width = i == 0 ? Mathf.Max(_widths[0], Mathf.Ceil(_cells[0].GetPreferredValues(gun, 1000, 0).x)) : _widths[i];
                _cells[i].rectTransform.anchoredPosition = new Vector2(x, 0);
                _cells[i].rectTransform.sizeDelta = new Vector2(width + 2, ReadoutHeight);
                x += width + CellSide;
                if (i < _dividers.Length) _dividers[i].anchoredPosition = new Vector2(x, 0);
                if (i < _cells.Length - 1) x += CellSide;
            }
            _readout.sizeDelta = new Vector2(x, ReadoutHeight);
        }

        /// <summary>One thick rounded line around the picture: its inner edge is the frame, the rest is off the screen.</summary>
        void FitFrame()
        {
            var size = _picture.rect.size;
            if (size == _framed) return;
            _framed = size;
            _frame.Clear();
            _frame.Line(RimColor, RimStroke, true, Rounded(size / 2 - Vector2.one * (Rim - RimStroke / 2), Corner + RimStroke / 2));
            _frame.Line(Ui.Dim, 1.6f, true, Rounded(size / 2 - Vector2.one * (Rim + 1), Corner - 1));
        }

        static Vector2[] Rounded(Vector2 half, float radius)
        {
            const int steps = 10;
            var points = new Vector2[4 * (steps + 1)];
            for (var corner = 0; corner < 4; corner++)
            {
                var middle = new Vector2(corner is 0 or 1 ? half.x - radius : radius - half.x, corner is 0 or 3 ? half.y - radius : radius - half.y);
                for (var i = 0; i <= steps; i++) points[corner * (steps + 1) + i] = middle + ShapeGraphic.OnCircle(radius, corner * 90 + i * 90f / steps);
            }
            return points;
        }

        /// <summary>Where a shot would land now. It meets the cross once the turret has caught up.</summary>
        void PointGun(Camera camera)
        {
            var distance = Vector3.Distance(_sockets.Gun.position, _rig.AimPoint);
            var drop = TurretMath.DropCompensationDeg(distance, _turret.Weapons.MuzzleSpeed);
            var landing = Quaternion.AngleAxis(drop, _sockets.Gun.right) * _sockets.Gun.forward;
            var view = camera.WorldToViewportPoint(_sockets.Gun.position + landing * distance);
            _gunMarker.gameObject.SetActive(view.z > 0);
            _gunMarker.anchorMin = _gunMarker.anchorMax = new Vector2(view.x, view.y);
        }

        void ShowPreciseAim(bool aiming)
        {
            const float stuckDeg = 2;
            var aimed = _navigator.PreciseAim;
            AimText = _station.OnPeriscope && aimed.Last is { } held ? _station.Texts.Get("hud.precise_aim", Mathf.CeilToInt(aimed.SecondsLeft(held)))
                : aiming && _turret.BarrelBlocked && _turret.AimErrorDeg > stuckDeg ? _station.Texts.Get("hud.barrel_stuck") : "";
            Aim.text = AimText;

            LeadPoint = null;
            if (aiming && _navigator.TryLead(_sockets.Gun.position, _turret.Weapons.MuzzleSpeed, out var lead, out var distance))
            {
                LeadPoint = lead;
                _lead.text = _station.Texts.Get("hud.distance", distance);
            }
            var camera = Camera.main;
            var view = LeadPoint is { } point && camera ? camera.WorldToViewportPoint(point) : Vector3.back;
            _leadMarker.gameObject.SetActive(view.z > 0);
            _leadMarker.anchorMin = _leadMarker.anchorMax = new Vector2(view.x, view.y);
        }
    }
}
