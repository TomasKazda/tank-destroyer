using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class RoleInputTests : PlayTest
    {
        readonly InputTestFixture _input = new();
        Keyboard _keys;
        Mouse _mouse;

        [SetUp] public override void SetUp()
        {
            _input.Setup(); base.SetUp();
            _keys = InputSystem.AddDevice<Keyboard>(); _mouse = InputSystem.AddDevice<Mouse>();
        }

        [TearDown] public override void TearDown() { base.TearDown(); _input.TearDown(); }

        IEnumerator Tap(ButtonControl key) { _input.Press(key); yield return null; yield return null; _input.Release(key); yield return null; yield return null; }
        IEnumerator Hold(ButtonControl key) { _input.Press(key); yield return null; yield return null; }
        IEnumerator LetGo(ButtonControl key) { _input.Release(key); yield return null; yield return null; }

        [UnityTest] public IEnumerator Keys_1_2_3_switch_roles()
        {
            Ground(); var s = SpawnPlayer(); yield return null;
            Assert.AreEqual(CrewRole.Driver, s.Role);
            yield return Tap(_keys.digit2Key); Assert.AreEqual(CrewRole.Gunner, s.Role);
            yield return Tap(_keys.digit3Key); Assert.AreEqual(CrewRole.Navigator, s.Role); Assert.AreEqual(NavigatorView.Map, s.View);
            yield return Tap(_keys.digit1Key); Assert.AreEqual(CrewRole.Driver, s.Role);
        }

        [UnityTest] public IEnumerator Tab_toggles_view_only_as_navigator()
        {
            Ground(); var s = SpawnPlayer(); yield return null;
            yield return Tap(_keys.tabKey); Assert.AreEqual(NavigatorView.Map, s.View);
            yield return Tap(_keys.digit3Key); yield return Tap(_keys.tabKey); Assert.AreEqual(NavigatorView.Periscope, s.View);
            yield return Tap(_keys.tabKey); Assert.AreEqual(NavigatorView.Map, s.View);
        }

        [UnityTest] public IEnumerator X_toggles_engine_in_every_role()
        {
            Ground(); var s = SpawnPlayer(engineOn: false); var engine = s.GetComponent<TankChassis>().Engine; yield return null;
            foreach (var key in new[] { _keys.digit1Key, _keys.digit2Key, _keys.digit3Key })
            {
                yield return Tap(key);
                yield return Tap(_keys.xKey); Assert.IsTrue(engine.IsOn, s.Role.ToString());
                yield return Tap(_keys.xKey); Assert.IsFalse(engine.IsOn, s.Role.ToString());
            }
        }

        [UnityTest] public IEnumerator W_drives_only_as_driver()
        {
            Ground(); var s = SpawnPlayer(); var tank = s.GetComponent<TankChassis>(); yield return Seconds(1);
            yield return Tap(_keys.digit2Key);
            yield return Hold(_keys.wKey); yield return Seconds(2); Assert.Less(tank.SpeedKmh, 1); yield return LetGo(_keys.wKey);
            yield return Tap(_keys.digit1Key);
            yield return Hold(_keys.wKey); yield return Seconds(2); Assert.Greater(tank.SpeedKmh, 10);
        }

        [UnityTest] public IEnumerator Q_and_E_change_drive_mode()
        {
            Ground(); var s = SpawnPlayer(); var engine = s.GetComponent<TankChassis>().Engine; yield return null;
            yield return Tap(_keys.eKey); Assert.AreEqual(DriveMode.Power, engine.Mode);
            yield return Tap(_keys.qKey); yield return Tap(_keys.qKey); Assert.AreEqual(DriveMode.Quiet, engine.Mode);
        }

        [UnityTest] public IEnumerator Held_fire_button_does_not_fire_after_switching_to_gunner()
        {
            Ground(); var s = SpawnPlayer(); var shots = 0; s.GetComponent<TankTurret>().CannonFired += () => shots++; yield return Seconds(1);
            yield return Hold(_mouse.leftButton); yield return Tap(_keys.digit2Key); yield return Seconds(1);
            Assert.AreEqual(0, shots);
            yield return LetGo(_mouse.leftButton); yield return Hold(_mouse.leftButton); yield return Seconds(.2f);
            Assert.AreEqual(1, shots);
        }

        [UnityTest] public IEnumerator Held_W_does_not_pan_map_until_released()
        {
            Ground(); var s = SpawnPlayer(); var input = s.GetComponent<TankInput>(); yield return null;
            yield return Hold(_keys.wKey); yield return Tap(_keys.digit3Key);
            Assert.AreEqual(Vector2.zero, input.MapPan);
            yield return LetGo(_keys.wKey); yield return Hold(_keys.wKey);
            Assert.AreEqual(Vector2.up, input.MapPan);
        }

        [UnityTest] public IEnumerator Leaving_driver_while_driving_keeps_last_direction()
        {
            Ground(); var s = SpawnPlayer(yaw: 90); yield return Seconds(1);
            yield return Hold(_keys.wKey); yield return Seconds(1); yield return Tap(_keys.digit2Key);
            Assert.IsTrue(s.Orders.LastDirection.HasValue);
            Assert.Less(Vector3.Angle(Vector3.right, s.Orders.LastDirection.Value), 3);
            Assert.AreEqual(ChassisSource.LastDirection, s.GetComponent<TankCrew>().Source);
        }

        [UnityTest] public IEnumerator Driving_by_hand_cancels_a_route()
        {
            Ground(); var s = SpawnPlayer(); yield return Seconds(1);
            s.Orders.AddWaypoint(new Vector3(0, 0, 100));
            yield return Hold(_keys.wKey); yield return Seconds(.7f);
            Assert.AreEqual(OrderEndReason.ManualDrive, s.Orders.LastEnd);
        }

        [UnityTest] public IEnumerator Right_button_in_periscope_magnifies_and_never_marks()
        {
            Ground(); var s = SpawnPlayer(); var input = s.GetComponent<TankInput>(); var rig = s.GetComponent<CameraRig>();
            var marks = 0; input.MarkPressed += () => marks++; yield return null;
            yield return Tap(_keys.digit3Key); yield return Tap(_keys.tabKey);
            var wide = rig.FieldOfView;
            yield return Tap(_mouse.rightButton);
            Assert.AreEqual(0, marks); Assert.Less(rig.FieldOfView, wide);
            yield return Tap(_mouse.leftButton); Assert.AreEqual(1, marks);
        }

        [UnityTest] public IEnumerator Gun_follows_the_players_sight()
        {
            Ground(); var s = SpawnPlayer(); yield return Tap(_keys.digit2Key); yield return Seconds(1);
            _input.Move(_mouse.position, new Vector2(400, 0), new Vector2(400, 0), queueEventOnly: true); yield return null; yield return null; yield return Seconds(4);
            var turret = s.GetComponent<TankTurret>();
            Assert.Greater(Mathf.Abs(turret.TurretYaw), 5); Assert.Less(turret.AimErrorDeg, .5f);
        }
    }
}
