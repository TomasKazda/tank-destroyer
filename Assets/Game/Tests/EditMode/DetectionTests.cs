using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class DetectionTests
    {
        static Visibility Driving(DriveMode mode = DriveMode.Normal, float kmh = 20) => new() { EngineOn = true, Mode = mode, SpeedKmh = kmh, SecondsSinceShot = 1000 };
        static float Factor(Visibility v) => Detection.Range(600, v) / 600;

        [TestCase(DriveMode.Quiet, .75f)] [TestCase(DriveMode.Normal, 1f)] [TestCase(DriveMode.Power, 1.25f)]
        public void Drive_mode_changes_the_range(DriveMode mode, float expected) => Assert.AreEqual(expected, Factor(Driving(mode)), .001f);

        [Test] public void Standing_is_harder_to_see()
        {
            Assert.AreEqual(.7f, Factor(Driving(DriveMode.Power, 0)), .001f); var off = Driving(kmh: 0); off.EngineOn = false; Assert.AreEqual(.55f, Factor(off), .001f);
            off.SpeedKmh = 15; Assert.AreEqual(.75f, Factor(off), .001f); // rolling with a stopped engine is quiet, not invisible
        }

        [Test] public void Bushes_hide() { var v = Driving(); v.InFoliage = true; Assert.AreEqual(.6f, Factor(v), .001f); }

        [Test] public void Camouflage_works_until_a_shot_or_a_fast_drive()
        {
            var v = Driving(); v.Camouflage = true; Assert.AreEqual(.75f, Factor(v), .001f); v.SpeedKmh = 30; Assert.AreEqual(.75f, Factor(v), .001f);
            v.SpeedKmh = 31; Assert.AreEqual(1, Factor(v), .001f); v.SpeedKmh = 5; v.SecondsSinceShot = 6; Assert.AreEqual(.75f, Factor(v), .001f);
        }

        [Test] public void Shot_shows_the_place_for_5_s()
        {
            var v = Driving(kmh: 0); v.InFoliage = v.Camouflage = true; v.SecondsSinceShot = 4.9f; Assert.AreEqual(1.5f, Factor(v), .001f); v.SecondsSinceShot = 5.1f; Assert.Less(Factor(v), .5f);
        }

        [Test] public void Hidden_place_shows_up_close_or_after_its_shot()
        {
            var v = Driving(kmh: 0); v.Hidden = true; Assert.AreEqual(150, Detection.Range(600, v)); Assert.AreEqual(70, Detection.Range(100, v), .01f);
            v.SecondsSinceShot = 1; Assert.AreEqual(900, Detection.Range(600, v), .1f);
        }
    }
}
