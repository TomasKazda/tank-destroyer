using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class PauseTests : InputTest
    {
        PauseController _pause;

        IEnumerator Play(CrewRole role = CrewRole.Driver)
        { Ground(); yield return Player(role); _pause = Station.GetComponent<PauseController>(); }

        [UnityTest] public IEnumerator Esc_pauses_and_resumes()
        {
            yield return Play(); var speed = Time.timeScale;
            yield return Tap(Keys.escapeKey); Assert.IsTrue(_pause.IsPaused); Assert.AreEqual(0, Time.timeScale);
            yield return Tap(Keys.escapeKey); Assert.IsFalse(_pause.IsPaused); Assert.AreEqual(speed, Time.timeScale);
        }

        [UnityTest] public IEnumerator Losing_focus_pauses_and_regaining_it_does_not_resume()
        {
            yield return Play();
            _pause.OnFocusChanged(false); Assert.IsTrue(_pause.IsPaused);
            _pause.OnFocusChanged(true); Assert.IsTrue(_pause.IsPaused);
        }

        [UnityTest] public IEnumerator Held_keys_do_not_act_after_focus_returns()
        {
            yield return Play(); var input = Station.GetComponent<TankInput>();
            yield return Hold(Keys.wKey); Assert.AreEqual(1, input.PlayerDrive.Throttle);
            _pause.OnFocusChanged(false); yield return null; Assert.AreEqual(0, input.PlayerDrive.Throttle);
            _pause.OnFocusChanged(true); _pause.Resume(); yield return null; Assert.AreEqual(0, input.PlayerDrive.Throttle);
            yield return LetGo(Keys.wKey); yield return Hold(Keys.wKey); Assert.AreEqual(1, input.PlayerDrive.Throttle);
        }

        [UnityTest] public IEnumerator Paused_game_ignores_fire_and_role_keys()
        {
            yield return Play(CrewRole.Gunner); var shots = 0; Turret.CannonFired += () => shots++;
            _pause.Pause();
            yield return Tap(Mouse.leftButton); yield return Tap(Keys.digit3Key); yield return Tap(Keys.xKey);
            Assert.AreEqual(CrewRole.Gunner, Station.Role); Assert.IsTrue(Tank.Engine.IsOn);
            _pause.Resume(); yield return Seconds(.5f); Assert.AreEqual(0, shots);
        }

        [UnityTest] public IEnumerator Leaving_the_scene_while_paused_restores_time()
        {
            yield return Play(); var speed = Time.timeScale; _pause.Pause();
            Object.Destroy(Station.gameObject); yield return null; Assert.AreEqual(speed, Time.timeScale);
        }

        [UnityTest] public IEnumerator Hud_shows_state_and_help()
        {
            yield return Play(CrewRole.Navigator); var hud = Station.GetComponent<Hud>(); yield return null;
            Assert.AreEqual("Stojí, čeká na povel", hud.DriverText); Assert.AreEqual("Hlídá okolí", hud.GunnerText);
            Assert.IsFalse(hud.HelpOpen); yield return Tap(Keys.f1Key); Assert.IsTrue(hud.HelpOpen);
            Station.Announce("follow.no_mark"); yield return null; Assert.AreEqual("Nejdřív označ cíl", hud.MessageText);
            yield return Seconds(8); Assert.AreEqual("", hud.MessageText);
        }
    }
}
