using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class FrameStatsTests
    {
        [Test] public void Average_and_worst_one_percent()
        {
            var frames = Enumerable.Repeat(.01f, 198).Concat(new[] { .04f, .06f }).ToList(); // 2.08 s, 200 frames
            var (average, worst) = FrameStats.Summarize(frames);
            Assert.AreEqual(200 / 2.08f, average, .1f);
            Assert.AreEqual(20, worst, .1f); // mean of the two slowest = 50 ms
        }

        [Test] public void Nothing_measured() => Assert.AreEqual((0f, 0f), FrameStats.Summarize(new List<float>()));
    }
}
