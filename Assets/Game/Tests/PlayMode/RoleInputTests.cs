using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class RoleInputTests : InputTest
    {
        [UnityTest] public IEnumerator Keys_1_2_3_switch_roles()
        {
            Ground(); var s = SpawnPlayer(); yield return null;
            Assert.AreEqual(CrewRole.Driver, s.Role);
            yield return Tap(Keys.digit2Key); Assert.AreEqual(CrewRole.Gunner, s.Role);
            yield return Tap(Keys.digit3Key); Assert.AreEqual(CrewRole.Navigator, s.Role); Assert.AreEqual(NavigatorView.Map, s.View);
            yield return Tap(Keys.digit1Key); Assert.AreEqual(CrewRole.Driver, s.Role);
        }

        [UnityTest] public IEnumerator Tab_toggles_view_only_as_navigator()
        {
            Ground(); var s = SpawnPlayer(); yield return null;
            yield return Tap(Keys.tabKey); Assert.AreEqual(NavigatorView.Map, s.View);
            yield return Tap(Keys.digit3Key); yield return Tap(Keys.tabKey); Assert.AreEqual(NavigatorView.Periscope, s.View);
            yield return Tap(Keys.tabKey); Assert.AreEqual(NavigatorView.Map, s.View);
        }

        [UnityTest] public IEnumerator X_toggles_engine_in_every_role()
        {
            Ground(); var s = SpawnPlayer(engineOn: false); var engine = s.GetComponent<TankChassis>().Engine; yield return null;
            foreach (var key in new[] { Keys.digit1Key, Keys.digit2Key, Keys.digit3Key })
            {
                yield return Tap(key);
                yield return Tap(Keys.xKey); Assert.IsTrue(engine.IsOn, s.Role.ToString());
                yield return Tap(Keys.xKey); Assert.IsFalse(engine.IsOn, s.Role.ToString());
            }
        }

        [UnityTest] public IEnumerator W_drives_only_as_driver()
        {
            Ground(); var s = SpawnPlayer(); var tank = s.GetComponent<TankChassis>(); yield return Seconds(1);
            yield return Tap(Keys.digit2Key);
            yield return Hold(Keys.wKey); yield return Seconds(2); Assert.Less(tank.SpeedKmh, 1); yield return LetGo(Keys.wKey);
            yield return Tap(Keys.digit1Key);
            yield return Hold(Keys.wKey); yield return Seconds(2); Assert.Greater(tank.SpeedKmh, 10);
        }

        [UnityTest] public IEnumerator Q_and_E_change_drive_mode()
        {
            Ground(); var s = SpawnPlayer(); var engine = s.GetComponent<TankChassis>().Engine; yield return null;
            yield return Tap(Keys.eKey); Assert.AreEqual(DriveMode.Power, engine.Mode);
            yield return Tap(Keys.qKey); yield return Tap(Keys.qKey); Assert.AreEqual(DriveMode.Quiet, engine.Mode);
        }

        [UnityTest] public IEnumerator Q_and_E_change_ammunition_as_gunner()
        {
            Ground(); var s = SpawnPlayer(); var turret = s.GetComponent<TankTurret>(); var engine = s.GetComponent<TankChassis>().Engine; yield return Tap(Keys.digit2Key);
            yield return Tap(Keys.eKey); Assert.AreEqual(AmmoType.Heat, turret.Ammo.Loaded); yield return Tap(Keys.eKey); Assert.AreEqual(AmmoType.HighExplosive, turret.Ammo.Loaded);
            yield return Tap(Keys.qKey); yield return Tap(Keys.qKey); Assert.AreEqual(AmmoType.ArmorPiercing, turret.Ammo.Loaded); Assert.AreEqual(DriveMode.Normal, engine.Mode);
        }

        [UnityTest] public IEnumerator Held_fire_button_does_not_fire_after_switching_to_gunner()
        {
            Ground(); var s = SpawnPlayer(); var shots = 0; s.GetComponent<TankTurret>().CannonFired += () => shots++; yield return Seconds(1);
            yield return Hold(Mouse.leftButton); yield return Tap(Keys.digit2Key); yield return Seconds(1);
            Assert.AreEqual(0, shots);
            yield return LetGo(Mouse.leftButton); yield return Hold(Mouse.leftButton); yield return Seconds(.2f);
            Assert.AreEqual(1, shots);
        }

        [UnityTest] public IEnumerator Click_shorter_than_a_physics_step_still_fires()
        {
            Ground(); var s = SpawnPlayer(); var shots = 0; s.GetComponent<TankTurret>().CannonFired += () => shots++; yield return Seconds(1);
            yield return Tap(Keys.digit2Key); yield return Seconds(1);
            Time.timeScale = .001f; yield return null; // frames go on, physics does not
            yield return Tap(Mouse.leftButton); Assert.AreEqual(0, shots);
            Time.timeScale = 60; yield return Seconds(10); Assert.AreEqual(1, shots);
        }

        [UnityTest] public IEnumerator Held_W_does_not_pan_map_until_released()
        {
            Ground(); var s = SpawnPlayer(); var input = s.GetComponent<TankInput>(); yield return null;
            yield return Hold(Keys.wKey); yield return Tap(Keys.digit3Key);
            Assert.AreEqual(Vector2.zero, input.MapPan);
            yield return LetGo(Keys.wKey); yield return Hold(Keys.wKey);
            Assert.AreEqual(Vector2.up, input.MapPan);
        }

        [UnityTest] public IEnumerator Leaving_driver_while_driving_keeps_last_direction()
        {
            Ground(); var s = SpawnPlayer(yaw: 90); yield return Seconds(1);
            yield return Hold(Keys.wKey); yield return Seconds(1); yield return Tap(Keys.digit2Key);
            Assert.IsTrue(s.Orders.LastDirection.HasValue);
            Assert.Less(Vector3.Angle(Vector3.right, s.Orders.LastDirection.Value), 3);
            Assert.AreEqual(ChassisSource.LastDirection, s.GetComponent<TankCrew>().Source);
        }

        [UnityTest] public IEnumerator Keys_with_a_stopped_engine_give_no_orders()
        {
            Ground(); var s = SpawnPlayer(engineOn: false); yield return Seconds(1); s.Orders.AddWaypoint(new Vector3(0, 0, 100));
            yield return Hold(Keys.wKey); yield return Seconds(1); Assert.AreEqual(DriveOrderKind.Route, s.Orders.Kind);
            s.Orders.ClearRoute(); yield return Tap(Keys.digit2Key); Assert.IsNull(s.Orders.LastDirection);
        }

        [UnityTest] public IEnumerator Driving_by_hand_cancels_a_route()
        {
            Ground(); var s = SpawnPlayer(); yield return Seconds(1);
            s.Orders.AddWaypoint(new Vector3(0, 0, 100));
            yield return Hold(Keys.wKey); yield return Seconds(.7f);
            Assert.AreEqual(OrderEndReason.ManualDrive, s.Orders.LastEnd);
        }

        [UnityTest] public IEnumerator Right_button_in_periscope_magnifies_and_never_marks()
        {
            Ground(); var s = SpawnPlayer(); var input = s.GetComponent<TankInput>(); var rig = s.GetComponent<CameraRig>();
            var marks = 0; input.MarkPressed += () => marks++; yield return null;
            yield return Tap(Keys.digit3Key); yield return Tap(Keys.tabKey);
            var wide = rig.FieldOfView;
            yield return Tap(Mouse.rightButton);
            Assert.AreEqual(0, marks); Assert.Less(rig.FieldOfView, wide);
            yield return Tap(Mouse.leftButton); Assert.AreEqual(1, marks);
        }

        [UnityTest] public IEnumerator Gun_follows_the_players_sight()
        {
            Ground(); var s = SpawnPlayer(); yield return Tap(Keys.digit2Key); yield return Seconds(1);
            Devices.Move(Mouse.position, new Vector2(400, 0), new Vector2(400, 0), queueEventOnly: true); yield return null; yield return null; yield return Seconds(4);
            var turret = s.GetComponent<TankTurret>();
            Assert.Greater(Mathf.Abs(turret.TurretYaw), 5); Assert.Less(turret.AimErrorDeg, .5f);
        }
    }
}
