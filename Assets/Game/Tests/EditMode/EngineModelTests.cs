using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class EngineModelTests
    {
        EngineModel _engine;

        [SetUp] public void SetUp() => _engine = new EngineModel(new EngineTuning());

        void Run(float seconds, float load)
        {
            for (var t = 0f; t < seconds - 0.001f; t += 0.02f) _engine.Tick(0.02f, load);
        }

        [Test]
        public void Starts_off_with_zero_power()
        {
            Assert.IsFalse(_engine.IsOn);
            Assert.AreEqual(DriveMode.Normal, _engine.Mode);
            Assert.AreEqual(0f, _engine.PowerFactor);
        }

        [Test]
        public void Shift_mode_stops_at_ends()
        {
            _engine.ShiftMode(1); _engine.ShiftMode(1);
            Assert.AreEqual(DriveMode.Power, _engine.Mode);
            for (var i = 0; i < 4; i++) _engine.ShiftMode(-1);
            Assert.AreEqual(DriveMode.Quiet, _engine.Mode);
        }

        [Test]
        public void Modes_have_their_power_and_speed()
        {
            _engine.Toggle();
            Assert.AreEqual(.8f, _engine.PowerFactor); Assert.AreEqual(.75f, _engine.SpeedLimitFactor);
            _engine.ShiftMode(-1);
            Assert.AreEqual(.5f, _engine.PowerFactor); Assert.AreEqual(.35f, _engine.SpeedLimitFactor);
            _engine.ShiftMode(2);
            Assert.AreEqual(1f, _engine.PowerFactor); Assert.AreEqual(1f, _engine.SpeedLimitFactor);
        }

        [Test]
        public void Power_mode_overheats_after_25_s_of_full_load()
        {
            _engine.Toggle(); _engine.ShiftMode(1);
            Run(24, 1); Assert.IsFalse(_engine.Overheated);
            Run(1.1f, 1); Assert.IsTrue(_engine.Overheated);
            Assert.AreEqual(.6f, _engine.PowerFactor);
        }

        [Test]
        public void Overheated_engine_recovers_below_half_heat()
        {
            _engine.Toggle(); _engine.ShiftMode(1);
            Run(26, 1);
            _engine.ShiftMode(-1);
            Run(19, 1); Assert.IsTrue(_engine.Overheated);
            Run(2, 1); Assert.IsFalse(_engine.Overheated);
        }

        [Test]
        public void Normal_mode_never_heats()
        {
            _engine.Toggle(); Run(60, 1);
            Assert.AreEqual(0f, _engine.Heat);
        }

        [Test]
        public void Turning_off_keeps_mode_and_cools()
        {
            _engine.Toggle(); _engine.ShiftMode(1); Run(10, 1);
            var hot = _engine.Heat;
            _engine.Toggle(); Run(5, 1);
            Assert.AreEqual(DriveMode.Power, _engine.Mode);
            Assert.Less(_engine.Heat, hot);
            Assert.AreEqual(0f, _engine.PowerFactor);
        }
    }
}
