using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Eyepiece of the periscope: dark mask with an oval opening, a graticule, and where the hull and the gun point
    /// compared to the view.
    /// </summary>
    public sealed class PeriscopeView : MonoBehaviour
    {
        const float HalfWidth = 800, HalfHeight = 520, TapeHalf = 330, TapeDeg = 60, DialRadius = 62;
        static readonly Color Lines = new(.05f, .07f, .05f, .85f), Shade = new(0, 0, 0, .55f);

        GameObject _root;
        CrewStation _station;
        CameraRig _rig;
        TankSockets _sockets;
        RectTransform _dialHull, _dialGun, _hullMark, _gunMark;
        TMP_Text _hullText, _gunText;
        Readout _readout;
        readonly System.Collections.Generic.List<RectTransform> _mask = new();

        public bool IsOpen => _root.activeSelf;
        /// <summary>Degrees from the middle of the view, right is positive.</summary>
        public float HullBearing { get; private set; }
        public float GunBearing { get; private set; }
        public string ReadoutText => _readout.Text;
        internal RectTransform ReadoutPanel => _readout.Panel;
        /// <summary>The round one; the hull turns in it, the view points up.</summary>
        internal RectTransform Dial => _dialHull;
        internal System.Collections.Generic.IReadOnlyList<RectTransform> MaskParts => _mask;

        public void Init(CrewStation station)
        {
            _station = station;
            _rig = station.GetComponent<CameraRig>();
            _sockets = station.GetComponent<TankSockets>();

            var whole = Ui.Rect("Periscope", transform, Vector2.zero, Vector2.zero, Vector2.zero);
            whole.anchorMax = Vector2.one;
            whole.SetAsFirstSibling(); // panels and messages stay on top
            _root = whole.gameObject;
            Mask(whole);

            var centre = new Vector2(.5f, .5f);
            var middle = Ui.Rect("Graticule", whole, centre, Vector2.zero, Vector2.zero);
            for (var i = -10; i <= 10; i++) // the cross in the middle is drawn by the screen itself
            {
                if (Mathf.Abs(i) < 2) continue;
                var length = i % 5 == 0 ? 26 : 12;
                Ui.Fill(Ui.Rect("Tick", middle, centre, new Vector2(i * 44, 0), new Vector2(2, length)), Lines);
                if (Mathf.Abs(i) <= 6) Ui.Fill(Ui.Rect("Tick", middle, centre, new Vector2(0, i * 44), new Vector2(length, 2)), Lines);
            }

            var tape = Ui.Shape("Tape", whole, new Vector2(.5f, 1), new Vector2(0, -208), new Vector2(2 * TapeHalf, 76));
            foreach (var (color, more) in new[] { (Shade, 3f), (Ui.Bright, 0f) })
            {
                tape.Line(color, 2 + more, false, new Vector2(-TapeHalf, 0), new Vector2(TapeHalf, 0));
                for (var deg = -60; deg <= 60; deg += 15)
                    tape.Line(color, 2 + more, false, new Vector2(deg / TapeDeg * TapeHalf, deg == 0 ? -14 : -7), new Vector2(deg / TapeDeg * TapeHalf, deg == 0 ? 14 : 7));
            }
            (_hullMark, _hullText) = Mark(tape.transform, Ui.Own, -1);
            (_gunMark, _gunText) = Mark(tape.transform, Ui.Mark, 1);

            var dial = Ui.Rect("Dial", whole, new Vector2(.5f, 0), new Vector2(0, 158), Vector2.zero);
            var ring = Ui.Shape("Ring", dial, centre, Vector2.zero, Vector2.one * (DialRadius * 2));
            foreach (var (color, more) in new[] { (Shade, 3f), (Ui.Bright, 0f) })
            {
                ring.Arc(color, DialRadius, 2 + more, 0, 360);
                ring.Line(color, 4 + more, false, new Vector2(0, DialRadius), new Vector2(0, DialRadius - 18)); // the view always points up
            }
            _dialHull = Ui.Rect("Hull", dial, centre, Vector2.zero, Vector2.zero);
            var hull = Ui.Shape("Body", _dialHull, centre, Vector2.zero, new Vector2(34, 62));
            var outline = new[] { new Vector2(-17, -31), new Vector2(-17, 23), new Vector2(-10, 31), new Vector2(10, 31), new Vector2(17, 23), new Vector2(17, -31) };
            hull.Fill(new Color(Ui.Own.r, Ui.Own.g, Ui.Own.b, .4f), outline);
            hull.Line(Ui.Own, 2, true, outline);
            _dialGun = Ui.Rect("Gun", dial, centre, Vector2.zero, Vector2.zero);
            var gun = Ui.Shape("Turret", _dialGun, centre, Vector2.zero, new Vector2(20, 100));
            gun.Fill(Ui.Mark, new Vector2(-10, -11), new Vector2(-10, 11), new Vector2(10, 11), new Vector2(10, -11));
            gun.Line(Ui.Mark, 5, false, new Vector2(0, 10), new Vector2(0, 50));
            _root.SetActive(false);
        }

        /// <summary>The line under the picture is one of the panels, they may be smaller than the picture.</summary>
        public void AddReadout(Transform panels)
        {
            _readout = new Readout("PeriscopeReadout", panels, new Vector2(.5f, 0), new Vector2(0, 24), 3, false);
            _readout.Tint(2, Ui.Mark);
            NameAll();
        }

        public void NameAll()
        {
            _readout.Reserve(0, _station.Texts.Get("hud.distance", 8888));
            _readout.Reserve(1, _station.Texts.Get("hud.magnification", 88));
            _readout.Reserve(2);
        }

        /// <param name="aim">How the precise aim is doing.</param>
        public void Show(string aim)
        {
            _readout.Panel.gameObject.SetActive(_station.OnPeriscope);
            if (_station.OnPeriscope) _readout.Write(SightView.DistanceText(_rig, _station.Texts), _station.Texts.Get("hud.magnification", _rig.Magnification), aim);
        }

        /// <param name="view">0 to 1 across the screen.</param>
        public static bool InTheHole(Vector2 view) =>
            new Vector2((view.x - .5f) * 1080 * Screen.width / Screen.height / HalfWidth, (view.y - .5f) * 1080 / HalfHeight).magnitude < .97f;

        /// <param name="side">1 = above the line, -1 = below.</param>
        static (RectTransform, TMP_Text) Mark(Transform tape, Color color, int side)
        {
            var mark = Ui.Rect("Mark", tape, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            var arrow = Ui.Shape("Arrow", mark, new Vector2(.5f, .5f), new Vector2(0, side * 17), new Vector2(18, 16));
            foreach (var (tint, more) in new[] { (Shade, 2f), (color, 0f) })
                arrow.Fill(tint, new Vector2(0, -side * (8 + more)), new Vector2(-9 - more, side * (8 + more)), new Vector2(9 + more, side * (8 + more)));
            var text = Ui.OverPicture(Ui.Label(mark, Vector2.zero, 220, 18, 24, new Vector2(.5f, .5f), TextAlignmentOptions.Center));
            text.color = color;
            return (mark, text);
        }

        /// <summary>Black with a soft oval hole. Sides are plain, so it fits any screen shape.</summary>
        void Mask(RectTransform whole)
        {
            const int width = 512, height = 288;
            var pixels = new Color32[width * height];
            for (var i = 0; i < pixels.Length; i++)
            {
                float x = (i % width + .5f) / width * 1920 - 960, y = (i / width + .5f) / height * 1080 - 540;
                var edge = new Vector2(x / HalfWidth, y / HalfHeight).magnitude;
                pixels[i] = new Color32(4, 5, 4, (byte)(255 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.95f, 1.01f, edge))));
            }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "PeriscopeMask", wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply();
            var rect = Ui.Rect("Mask", whole, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            var image = rect.gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            _mask.Add(rect);
            for (var side = -1; side <= 1; side += 2) // wider screens than 16 : 9
            {
                var plain = Ui.Rect("Side", whole, new Vector2(.5f, .5f), new Vector2(side * (960 + 1000), 0), new Vector2(2000, 1090));
                Ui.Fill(plain, new Color32(4, 5, 4, 255));
                _mask.Add(plain);
            }
        }

        void LateUpdate()
        {
            _root.SetActive(_station.OnPeriscope);
            if (!IsOpen) return;
            HullBearing = RouteFollower.AngleTo(_rig.SightDirection, _station.transform.forward);
            GunBearing = RouteFollower.AngleTo(_rig.SightDirection, _sockets.Gun.forward);
            _dialHull.localRotation = Quaternion.Euler(0, 0, -HullBearing);
            _dialGun.localRotation = Quaternion.Euler(0, 0, -GunBearing);
            Place(_hullMark, _hullText, "periscope.hull", HullBearing, -38);
            Place(_gunMark, _gunText, "periscope.gun", GunBearing, 38);
        }

        /// <summary>Outside the tape the mark waits at its end and says how far to turn.</summary>
        void Place(RectTransform mark, TMP_Text text, string key, float bearing, float textY)
        {
            var name = _station.Texts.Get(key);
            var degrees = Mathf.RoundToInt(Mathf.Abs(bearing));
            mark.anchoredPosition = new Vector2(Mathf.Clamp(bearing / TapeDeg, -1, 1) * TapeHalf, 0);
            text.text = degrees <= TapeDeg ? name : bearing < 0 ? $"← {name} {degrees}°" : $"{name} {degrees}° →";
            text.rectTransform.anchoredPosition = new Vector2(degrees <= TapeDeg ? 0 : -Mathf.Sign(bearing) * 70, textY);
        }
    }
}
