using System.Collections.Generic;
using System.Linq;

namespace TankDestroyer.Core
{
    public static class FrameStats
    {
        /// <summary>Average frames per second and the rate during the slowest one percent of frames.</summary>
        public static (float average, float worstPercent) Summarize(IReadOnlyCollection<float> frameSeconds)
        {
            if (frameSeconds.Count == 0) return (0, 0);
            var slowest = frameSeconds.OrderByDescending(s => s).Take(System.Math.Max(1, frameSeconds.Count / 100));
            return (frameSeconds.Count / frameSeconds.Sum(), 1 / slowest.Average());
        }
    }
}
