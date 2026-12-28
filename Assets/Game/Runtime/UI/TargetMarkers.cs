using System.Collections.Generic;
using System.Text;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Signs over identified enemies in the optics. The colour of the small one says how damaged the enemy is, the frame belongs
    /// to the gunner's target. Words only for that one and for what is in the middle, otherwise the view would drown in them.
    /// </summary>
    public sealed class TargetMarkers : MonoBehaviour
    {
        const float Top = 1.4f, FrameMetres = 4.5f, LeastFrame = 44, MostFrame = 420, MiddleDeg = 1.5f, Corner = 12;
        static readonly Color Intact = Color.white;

        sealed class Marker
        {
            public RectTransform Root, Frame;
            public Image Sign;
            public readonly List<Image> Corners = new();
            public TMP_Text Label;
            public Image Back;
            public int Id;
        }

        readonly List<Marker> _markers = new();
        CrewStation _station;
        CameraRig _rig;
        AutoNavigator _navigator;
        AutoGunner _gunner;
        TankTurret _turret;
        VehicleHealth _health;
        RectTransform _area;

        /// <summary>Whom the gunner has; with the player at the gun the target marked last.</summary>
        public int? Focus => _station.Role == CrewRole.Gunner ? _station.Marks.Last : _gunner.CurrentTarget ?? _station.Marks.Last;

        public void Init(CrewStation station)
        {
            _station = station;
            _rig = station.GetComponent<CameraRig>();
            _navigator = station.GetComponent<AutoNavigator>();
            _gunner = station.GetComponent<AutoGunner>();
            _turret = station.GetComponent<TankTurret>();
            _health = station.GetComponent<VehicleHealth>();
            _area = Ui.Rect("Targets", transform, Vector2.zero, Vector2.zero, Vector2.zero);
            _area.anchorMax = Vector2.one;
        }

        static Color Of(TargetShape shape) => shape switch { TargetShape.Intact => Intact, TargetShape.Damaged => DamagePanel.Worse, _ => DamagePanel.Bad };

        Marker Find(int id) => _markers.Find(m => m.Root.gameObject.activeSelf && m.Id == id);
        public bool Shows(int id) => Find(id) != null;
        public Color SignColor(int id) => Find(id).Sign.color;
        public bool Framed(int id) => Find(id) is { } marker && marker.Frame.gameObject.activeSelf;
        public string TextOf(int id) => Find(id)?.Label.text ?? "";

        Marker Add()
        {
            var centre = new Vector2(.5f, .5f);
            var marker = new Marker { Root = Ui.Rect("Target", _area, Vector2.zero, Vector2.zero, Vector2.zero) };
            marker.Root.pivot = centre;
            var sign = Ui.Rect("Sign", marker.Root, centre, Vector2.zero, new Vector2(16, 16));
            sign.localRotation = Quaternion.Euler(0, 0, 45);
            Ui.Fill(sign, new Color(0, 0, 0, .8f));
            marker.Sign = Ui.Fill(Ui.Rect("Colour", sign, centre, Vector2.zero, new Vector2(11, 11)), Intact);
            marker.Frame = Ui.Rect("Frame", marker.Root, centre, Vector2.zero, Vector2.zero);
            foreach (var corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
            {
                marker.Corners.Add(Ui.Fill(Ui.Rect("Corner", marker.Frame, corner, Vector2.zero, new Vector2(Corner, 3)), Ui.Accent));
                marker.Corners.Add(Ui.Fill(Ui.Rect("Corner", marker.Frame, corner, Vector2.zero, new Vector2(3, Corner)), Ui.Accent));
            }
            marker.Back = Ui.Fill(Ui.Rect("Back", marker.Root, centre, Vector2.zero, Vector2.zero), new Color(0, 0, 0, .5f));
            marker.Back.rectTransform.pivot = new Vector2(.5f, 0);
            marker.Label = Ui.Label(marker.Root, Vector2.zero, 520, 20, 56, centre, TextAlignmentOptions.Bottom);
            marker.Label.rectTransform.pivot = new Vector2(.5f, 0);
            _markers.Add(marker);
            return marker;
        }

        void LateUpdate()
        {
            var used = 0;
            if (_rig.InOptics && _health.Parts.Works(VehiclePart.Optics))
            {
                var middle = InTheMiddle();
                foreach (var target in BattleRegistry.Active.Targets)
                {
                    if (!_navigator.IsSpotted(target.Id)) continue;
                    var view = _rig.ToView(target.AimPoint);
                    if (view.z <= 0 || view.x is < 0 or > 1 || view.y is < 0 or > 1 || _station.OnPeriscope && !PeriscopeView.InTheHole(view)) continue;
                    Show(used < _markers.Count ? _markers[used] : Add(), target, view, target.Id == middle);
                    used++;
                }
            }
            for (var i = used; i < _markers.Count; i++) _markers[i].Root.gameObject.SetActive(false);
        }

        int? InTheMiddle()
        {
            int? best = null;
            var nearest = Mathf.Min(MiddleDeg, _rig.FieldOfView / 6);
            foreach (var target in BattleRegistry.Active.Targets)
            {
                var angle = Vector3.Angle(_rig.SightDirection, target.AimPoint - _rig.SightOrigin);
                if (angle > nearest || !_navigator.IsSpotted(target.Id)) continue;
                nearest = angle;
                best = target.Id;
            }
            return best;
        }

        void Show(Marker marker, IBattleTarget target, Vector3 view, bool inTheMiddle)
        {
            marker.Id = target.Id;
            marker.Root.gameObject.SetActive(true);
            marker.Root.anchorMin = marker.Root.anchorMax = new Vector2(view.x, view.y);
            var perMetre = 1080 / (2 * Mathf.Tan(_rig.FieldOfView / 2 * Mathf.Deg2Rad) * Mathf.Max(1, view.z));
            var condition = target.Condition;
            marker.Sign.color = Of(condition.Shape);

            var first = target.Id == Focus;
            var precise = _navigator.PreciseAim.Has(target.Id);
            var size = Mathf.Clamp(FrameMetres * perMetre, LeastFrame, MostFrame);
            marker.Frame.gameObject.SetActive(first || precise);
            marker.Frame.sizeDelta = Vector2.one * size;
            foreach (var corner in marker.Corners) corner.color = first ? Ui.Accent : Color.white;
            var above = Mathf.Max(Top * perMetre, first || precise ? size / 2 : 0) + 16;
            ((RectTransform)marker.Sign.transform.parent).anchoredPosition = new Vector2(0, above);
            marker.Label.rectTransform.anchoredPosition = marker.Back.rectTransform.anchoredPosition = new Vector2(0, above + 14);
            marker.Label.text = first || inTheMiddle ? Describe(target, condition, first, precise) : "";
            marker.Back.gameObject.SetActive(marker.Label.text != "");
            if (marker.Label.text != "") marker.Back.rectTransform.sizeDelta = marker.Label.GetPreferredValues(marker.Label.text) + new Vector2(16, 2);
        }

        string Describe(IBattleTarget target, TargetCondition condition, bool first, bool precise)
        {
            var t = _station.Texts;
            var text = new StringBuilder();
            var atTheGun = _station.Role == CrewRole.Gunner;
            if (first && !atTheGun) text.Append(Ui.Tint(t.Get(_gunner.CurrentTarget != target.Id ? "target.chosen" : precise ? "target.aimed_precisely" : "target.aimed"), Ui.Accent)).Append('\n');
            else if (atTheGun && _turret.Ammo.BestShell(target.Kind) is { } shell) text.Append(Ui.Tint(t.Get("target.use", AmmoBar.Name(shell, t)), Ui.Accent)).Append('\n');
            text.Append(t.Get("kind." + target.Kind.ToString().ToLowerInvariant())).Append(", ").Append(Ui.Tint(t.Get("shape." + condition.Shape.ToString().ToLowerInvariant()), Of(condition.Shape)));
            if (condition.Immobile) text.Append(", ").Append(t.Get("shape.immobile"));
            if (condition.Unarmed) text.Append(", ").Append(t.Get("shape.unarmed"));
            return text.ToString();
        }
    }
}
