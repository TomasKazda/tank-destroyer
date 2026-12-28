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
        static readonly Color Lines = new(.05f, .07f, .05f, .85f), HullColor = new(.55f, .85f, 1f), GunColor = Ui.Accent;

        GameObject _root;
        CrewStation _station;
        CameraRig _rig;
        TankSockets _sockets;
        RectTransform _dialHull, _dialGun, _hullMark, _gunMark;
        TMP_Text _hullText, _gunText;

        public bool IsOpen => _root.activeSelf;
        /// <summary>Degrees from the middle of the view, right is positive.</summary>
        public float HullBearing { get; private set; }
        public float GunBearing { get; private set; }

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

            var tape = Ui.Box("Tape", whole, new Vector2(.5f, 1), new Vector2(0, -170), new Vector2(2 * TapeHalf + 60, 76));
            for (var deg = -60; deg <= 60; deg += 15)
                Ui.Fill(Ui.Rect("Degree", tape, centre, new Vector2(deg / TapeDeg * TapeHalf, 0), new Vector2(2, deg == 0 ? 22 : 10)), deg == 0 ? Color.white : Ui.Dim);
            (_hullMark, _hullText) = Mark(tape, HullColor);
            (_gunMark, _gunText) = Mark(tape, GunColor);

            var dial = Ui.Rect("Dial", whole, new Vector2(.5f, 0), new Vector2(0, 200), Vector2.zero);
            Ui.Fill(Ui.Rect("Back", dial, centre, Vector2.zero, Vector2.one * (DialRadius * 2)), Ui.Panel);
            Ui.Fill(Ui.Rect("View", dial, centre, new Vector2(0, DialRadius - 12), new Vector2(3, 24)), Color.white); // the view always points up
            _dialHull = Ui.Rect("Hull", dial, centre, Vector2.zero, Vector2.zero);
            Ui.Fill(Ui.Rect("Body", _dialHull, centre, Vector2.zero, new Vector2(34, 62)), new Color(HullColor.r, HullColor.g, HullColor.b, .55f));
            Ui.Fill(Ui.Rect("Front", _dialHull, centre, new Vector2(0, 28), new Vector2(34, 7)), HullColor);
            _dialGun = Ui.Rect("Gun", dial, centre, Vector2.zero, Vector2.zero);
            Ui.Fill(Ui.Rect("Turret", _dialGun, centre, Vector2.zero, new Vector2(20, 22)), GunColor);
            Ui.Fill(Ui.Rect("Barrel", _dialGun, centre, new Vector2(0, 28), new Vector2(5, 46)), GunColor);
            _root.SetActive(false);
        }

        /// <param name="view">0 to 1 across the screen.</param>
        public static bool InTheHole(Vector2 view) =>
            new Vector2((view.x - .5f) * 1080 * Screen.width / Screen.height / HalfWidth, (view.y - .5f) * 1080 / HalfHeight).magnitude < .97f;

        static (RectTransform, TMP_Text) Mark(RectTransform tape, Color color)
        {
            var mark = Ui.Rect("Mark", tape, new Vector2(.5f, .5f), Vector2.zero, new Vector2(4, 18));
            Ui.Fill(mark, color);
            var text = Ui.Label(mark, new Vector2(0, -20), 220, 18, 24, new Vector2(.5f, .5f), TextAlignmentOptions.Center);
            text.color = color;
            return (mark, text);
        }

        /// <summary>Black with a soft oval hole. Sides are plain, so it fits any screen shape.</summary>
        static void Mask(RectTransform whole)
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
            for (var side = -1; side <= 1; side += 2) // wider screens than 16 : 9
                Ui.Fill(Ui.Rect("Side", whole, new Vector2(.5f, .5f), new Vector2(side * (960 + 1000), 0), new Vector2(2000, 1090)), new Color32(4, 5, 4, 255));
        }

        void LateUpdate()
        {
            _root.SetActive(_station.OnPeriscope);
            if (!IsOpen) return;
            HullBearing = RouteFollower.AngleTo(_rig.SightDirection, _station.transform.forward);
            GunBearing = RouteFollower.AngleTo(_rig.SightDirection, _sockets.Gun.forward);
            _dialHull.localRotation = Quaternion.Euler(0, 0, -HullBearing);
            _dialGun.localRotation = Quaternion.Euler(0, 0, -GunBearing);
            Place(_hullMark, _hullText, "periscope.hull", HullBearing, -24);
            Place(_gunMark, _gunText, "periscope.gun", GunBearing, 24);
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
