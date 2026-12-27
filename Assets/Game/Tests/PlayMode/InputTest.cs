using System.Collections;
using NUnit.Framework;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace TankDestroyer.Tests
{
    /// <summary>Tests that press simulated keys and mouse buttons.</summary>
    public abstract class InputTest : CombatTest
    {
        protected readonly InputTestFixture Devices = new();
        protected Keyboard Keys;
        protected Mouse Mouse;

        [SetUp] public override void SetUp()
        {
            Devices.Setup(); base.SetUp();
            Keys = InputSystem.AddDevice<Keyboard>(); Mouse = InputSystem.AddDevice<Mouse>();
        }

        [TearDown] public override void TearDown() { base.TearDown(); Devices.TearDown(); }

        protected IEnumerator Hold(ButtonControl key) { Devices.Press(key); yield return null; yield return null; }
        protected IEnumerator LetGo(ButtonControl key) { Devices.Release(key); yield return null; yield return null; }
        protected IEnumerator Tap(ButtonControl key) { yield return Hold(key); yield return LetGo(key); }
    }
}
