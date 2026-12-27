using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Taut belt around the end wheels and road wheels of one side. Runs from the front over the top to the rear and back below.</summary>
    public sealed class TrackPath
    {
        const int Angles = 120, SagPoints = 6;
        const float Sag = .035f;

        readonly Vector2[] _points = new Vector2[Angles + SagPoints * 4 + 32];
        readonly float[] _walked = new float[Angles + SagPoints * 4 + 32];
        int _count;

        public float Length { get; private set; }

        /// <param name="circles">x forward, y up, z radius; first the front and rear end wheels, then road wheels from the front.</param>
        public void Build(Vector3[] circles)
        {
            _count = 0;
            Length = 0;
            var last = Outermost(circles, 0);
            Add(OnCircle(circles[last], 0));
            for (var k = 1; k <= Angles; k++)
            {
                var angle = k * 2 * Mathf.PI / Angles;
                var next = Outermost(circles, angle);
                if (next != last)
                {
                    if (last == 0 && next == 1) SagBetween(OnCircle(circles[0], angle), OnCircle(circles[1], angle));
                    if (last >= 2 && next >= 2) // the belt also rests under the wheels that do not stick out
                        for (var i = last - 1; i > next; i--) Add(new Vector2(circles[i].x, circles[i].y - circles[i].z));
                }
                Add(OnCircle(circles[next], angle));
                last = next;
            }
        }

        public (Vector2 point, Vector2 along) At(float distance)
        {
            distance = Mathf.Repeat(distance, Length);
            int low = 0, high = _count - 1;
            while (high - low > 1)
            {
                var middle = (low + high) / 2;
                if (_walked[middle] <= distance) low = middle;
                else high = middle;
            }
            var step = _points[high] - _points[low];
            var share = (distance - _walked[low]) / Mathf.Max(_walked[high] - _walked[low], 1e-5f);
            return (_points[low] + step * share, step.normalized);
        }

        void SagBetween(Vector2 a, Vector2 b)
        {
            for (var i = 0; i <= SagPoints; i++)
            {
                var t = (float)i / SagPoints;
                Add(Vector2.Lerp(a, b, t) + Vector2.down * (Sag * 4 * t * (1 - t)));
            }
        }

        void Add(Vector2 point)
        {
            if (_count > 0)
            {
                var step = Vector2.Distance(_points[_count - 1], point);
                if (step < 1e-4f) return;
                Length += step;
            }
            _points[_count] = point;
            _walked[_count++] = Length;
        }

        static Vector2 OnCircle(Vector3 circle, float angle) => new(circle.x + Mathf.Cos(angle) * circle.z, circle.y + Mathf.Sin(angle) * circle.z);

        static int Outermost(Vector3[] circles, float angle)
        {
            var best = 0;
            var reach = float.MinValue;
            for (var i = 0; i < circles.Length; i++)
            {
                var r = circles[i].x * Mathf.Cos(angle) + circles[i].y * Mathf.Sin(angle) + circles[i].z;
                if (r <= reach + 1e-5f) continue;
                reach = r;
                best = i;
            }
            return best;
        }
    }
}
