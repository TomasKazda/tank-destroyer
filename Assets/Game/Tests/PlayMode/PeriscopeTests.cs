using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class PeriscopeTests : InputTest
    {
        CameraRig _rig; AutoNavigator _navigator; Hud _hud;

        IEnumerator Seat(CrewRole role)
        {
            Ground(); yield return Player(role); SetMode(FireMode.HoldFire); _rig = Station.GetComponent<CameraRig>(); _navigator = Station.GetComponent<AutoNavigator>(); _hud = Station.GetComponent<Hud>();
            if (role == CrewRole.Navigator) Station.ToggleNavigatorView();
        }

        IEnumerator Wheel(float amount) { Devices.Set(Mouse.scroll, new Vector2(0, amount)); yield return null; Devices.Set(Mouse.scroll, Vector2.zero); yield return null; }

        [UnityTest] public IEnumerator Periscope_magnifies_2_4_8_16_by_the_wheel()
        {
            yield return Seat(CrewRole.Navigator); Assert.AreEqual(1, _rig.Magnification); foreach (var m in new[] { 2, 4, 8, 16, 16 }) { yield return Wheel(1); Assert.AreEqual(m, _rig.Magnification); }
            Assert.Less(_rig.FieldOfView, 3); foreach (var m in new[] { 8, 4, 2, 1, 1 }) { yield return Wheel(-1); Assert.AreEqual(m, _rig.Magnification); }
        }

        [UnityTest] public IEnumerator Touchpad_moves_one_step_per_notch()
        { yield return Seat(CrewRole.Navigator); yield return Wheel(.4f); yield return Wheel(.4f); Assert.AreEqual(1, _rig.Magnification); yield return Wheel(.4f); Assert.AreEqual(2, _rig.Magnification); yield return Wheel(120); Assert.AreEqual(4, _rig.Magnification); }

        [UnityTest] public IEnumerator Right_button_returns_to_the_last_magnification()
        { yield return Seat(CrewRole.Navigator); for (var i = 0; i < 3; i++) yield return Wheel(1); yield return Tap(Mouse.rightButton); Assert.AreEqual(1, _rig.Magnification); yield return Tap(Mouse.rightButton); Assert.AreEqual(8, _rig.Magnification); }

        [UnityTest] public IEnumerator Gunner_starts_with_2x_and_upgrades_add_more()
        {
            yield return Seat(CrewRole.Gunner); var skills = Station.Skills; var level = skills.GunnerZoomLevel;
            try { foreach (var (upgrade, most) in new[] { (0, 2), (1, 4), (2, 8) }) { skills.GunnerZoomLevel = upgrade; for (var i = 0; i < 5; i++) yield return Wheel(1); Assert.AreEqual(most, _rig.Magnification); } skills.GunnerZoomLevel = 0; yield return null; Assert.AreEqual(2, _rig.Magnification); }
            finally { skills.GunnerZoomLevel = level; }
            Assert.AreEqual(0, level, "the test version has no upgrades");
        }

        [UnityTest] public IEnumerator Marked_target_is_aimed_at_precisely_and_an_unmarked_one_is_not()
        {
            yield return Seat(CrewRole.Navigator); var target = Target(new Vector3(4, 0, 200)); yield return Seconds(4); Assert.IsFalse(_navigator.PreciseAim.Has(target.Id)); Station.Marks.Toggle(target.Id); yield return Seconds(1.3f); Assert.IsFalse(_navigator.PreciseAim.Has(target.Id)); yield return Seconds(.4f); Assert.IsTrue(_navigator.PreciseAim.Has(target.Id));
            yield return Frame(); StringAssert.Contains("Přesně zaměřeno", _hud.AimText); Station.SwitchTo(CrewRole.Driver); yield return Seconds(19); Assert.IsTrue(_navigator.PreciseAim.Has(target.Id)); yield return Seconds(2); Assert.IsFalse(_navigator.PreciseAim.Has(target.Id));
        }

        [UnityTest] public IEnumerator Unmarked_or_destroyed_target_loses_the_aim()
        {
            yield return Seat(CrewRole.Navigator); var target = Target(new Vector3(4, 0, 200), hitPoints: 1); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); yield return Seconds(2); Station.Marks.Toggle(target.Id); Assert.IsFalse(_navigator.PreciseAim.Has(target.Id));
            Station.Marks.Toggle(target.Id); yield return Seconds(2); Assert.IsTrue(_navigator.PreciseAim.Has(target.Id)); target.OnHit(default); Assert.IsFalse(_navigator.PreciseAim.Has(target.Id));
        }

        [UnityTest] public IEnumerator Crew_gunner_shoots_better_at_a_precisely_aimed_target()
        {
            yield return Seat(CrewRole.Navigator); var target = Target(new Vector3(4, 0, 200)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); SetMode(FireMode.Defend); yield return Seconds(1); Assert.AreEqual(2, Turret.SpreadFactor); Assert.AreEqual(2, Turret.DelayFactor);
            yield return Seconds(1); Assert.AreEqual(1.5f, Turret.SpreadFactor); Assert.AreEqual(1, Turret.DelayFactor); yield return Until(() => target.CannonHits > 0, 20, "hit");
        }

        [UnityTest] public IEnumerator Target_marked_on_the_map_alone_has_no_advantage()
        { yield return Seat(CrewRole.Driver); var target = Target(new Vector3(4, 0, 200)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); SetMode(FireMode.Defend); yield return Seconds(4); Assert.AreEqual(target.Id, Gunner.CurrentTarget); Assert.AreEqual(2, Turret.SpreadFactor); Assert.AreEqual(2, Turret.DelayFactor); Assert.IsFalse(_navigator.PreciseAim.Has(target.Id)); }

        [UnityTest] public IEnumerator Player_as_the_gunner_sees_distance_and_where_to_aim()
        {
            yield return Seat(CrewRole.Navigator); var target = Target(new Vector3(4, 0, 300)); yield return Seconds(.5f); Station.Marks.Toggle(target.Id); yield return Seconds(2); target.SpeedKmh = 36; target.Path = new[] { new Vector3(400, 0, 300) }; yield return Seconds(1); Station.SwitchTo(CrewRole.Gunner); Time.timeScale = .1f; yield return Frame(); yield return Frame();
            StringAssert.IsMatch(@"^(29|30)\d m", _hud.LeadText); var lead = _hud.LeadPoint.Value; Assert.AreEqual(target.AimPoint.x + 10 * 300 / 900f, lead.x, .8f); Station.Marks.Toggle(target.Id); yield return Frame(); Assert.IsNull(_hud.LeadPoint);
        }

        static Rect Of(Component c) { var v = new Vector3[4]; ((RectTransform)c.transform).GetWorldCorners(v); return new Rect(v[0], v[2] - v[0]); }

        [UnityTest] public IEnumerator Readout_shows_distance_zoom_and_aim()
        {
            yield return Seat(CrewRole.Navigator); var target = Target(new Vector3(0, 0, 250)); _rig.LookAt(new Vector3(0, 0, 100)); yield return Frame(); StringAssert.IsMatch(@"^\d+ m \| 1×$", _hud.Periscope.ReadoutText); yield return Tap(Mouse.rightButton); yield return Frame(); StringAssert.IsMatch(@"\| [2-9]+×$", _hud.Periscope.ReadoutText);
            _rig.LookAt(new Vector3(0, 500, 100)); yield return Frame(); StringAssert.StartsWith("---- |", _hud.Periscope.ReadoutText); _rig.LookAt(target.AimPoint); Station.Marks.Toggle(target.Id); for (var i = 0; i < 20; i++) { _rig.LookAt(target.AimPoint); yield return Seconds(.1f); } yield return Frame(); StringAssert.Contains("| Přesně zaměřeno", _hud.Periscope.ReadoutText);
        }

        [UnityTest] public IEnumerator Direction_dial_stays()
        {
            yield return Seat(CrewRole.Navigator); _rig.LookAt(Tank.transform.position + Quaternion.Euler(0, -120, 0) * Tank.transform.forward * 200 + Vector3.up * 3); yield return Frame(); Assert.IsTrue(_hud.Periscope.Dial.gameObject.activeInHierarchy); Assert.AreEqual(120, _hud.Periscope.HullBearing, 3, "beyond the end of the tape"); Assert.AreEqual(240, _hud.Periscope.Dial.localEulerAngles.z, 3);
        }

        [UnityTest] public IEnumerator Mask_and_panels_fit_every_screen([Values(1440, 1728, 1920, 2560)] int width)
        {
            UnityEditor.PlayModeWindow.SetCustomRenderingResolution((uint)width, 1080, "hud"); yield return Seat(CrewRole.Navigator); yield return Frame(); Assert.AreEqual(width, Screen.width); var mask = _hud.Periscope.MaskParts.Select(Of).ToArray(); foreach (var corner in new[] { new Vector2(1, 1), new Vector2(width - 1, 1), new Vector2(1, 1079), new Vector2(width - 1, 1079), new Vector2(width / 2f, 1) }) Assert.IsTrue(mask.Any(m => m.Contains(corner)), corner.ToString());
            var map = Of(GameObject.Find("PeriscopeMap").transform); Assert.IsFalse(map.Overlaps(Of(_hud.Damage.Panel))); Assert.IsFalse(Of(_hud.Periscope.ReadoutPanel).Overlaps(Of(_hud.Seats.Panel))); Assert.IsFalse(Of(_hud.Periscope.ReadoutPanel).Overlaps(Of(_hud.Damage.Panel))); UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "hud"); yield return Frame();
        }
    }
}
