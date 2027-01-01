using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Polygons, lines and arcs around the middle of its rectangle. This kind of canvas has no smoothing of edges,
    /// so every edge fades out over one pixel of the screen.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ShapeGraphic : MaskableGraphic, ICanvasRaycastFilter
    {
        const float ArcStepDeg = 4, LongestMiter = 3;

        struct Shape
        {
            public Vector2[] Points;
            public Color Color;
            /// <summary>0 = filled.</summary>
            public float Width;
            public bool Closed;
        }

        readonly List<Shape> _shapes = new();

        public void Clear()
        {
            _shapes.Clear();
            SetVerticesDirty();
        }

        public void Fill(Color color, params Vector2[] convex) => Add(new Shape { Points = convex, Color = color, Closed = true });

        public void Line(Color color, float width, bool closed, params Vector2[] points) => Add(new Shape { Points = points, Color = color, Width = width, Closed = closed });

        /// <summary>0 degrees is up, they grow clockwise.</summary>
        public void Arc(Color color, float radius, float width, float fromDeg, float toDeg)
        {
            if (toDeg - fromDeg < .01f) return;
            var whole = toDeg - fromDeg >= 360;
            var steps = Mathf.Max(1, Mathf.CeilToInt((toDeg - fromDeg) / ArcStepDeg));
            var points = new Vector2[whole ? steps : steps + 1];
            for (var i = 0; i < points.Length; i++) points[i] = OnCircle(radius, Mathf.Lerp(fromDeg, toDeg, (float)i / steps));
            Line(color, width, whole, points);
        }

        public static Vector2 OnCircle(float radius, float deg) => new Vector2(Mathf.Sin(deg * Mathf.Deg2Rad), Mathf.Cos(deg * Mathf.Deg2Rad)) * radius;

        void Add(in Shape shape)
        {
            _shapes.Add(shape);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh) => Build(mesh);

        internal void Build(VertexHelper mesh)
        {
            mesh.Clear();
            var scale = Mathf.Abs(transform.lossyScale.x);
            var half = scale > 1e-4f ? .5f / scale : .5f; // half a pixel of the screen
            foreach (var shape in _shapes)
                if (shape.Width > 0) Stroke(mesh, shape, half);
                else Area(mesh, shape, half);
        }

        static void Area(VertexHelper mesh, in Shape shape, float half)
        {
            var points = shape.Points;
            var side = Turn(points) > 0 ? -1 : 1; // outwards whichever way the points go
            var first = mesh.currentVertCount;
            for (var i = 0; i < points.Length; i++)
            {
                var out_ = Miter(points, i, true) * side;
                Put(mesh, points[i] - out_ * half, shape.Color, 1);
                Put(mesh, points[i] + out_ * half, shape.Color, 0);
            }
            for (var i = 2; i < points.Length; i++) mesh.AddTriangle(first, first + 2 * (i - 1), first + 2 * i);
            for (var i = 0; i < points.Length; i++) Quad(mesh, first + 2 * i, first + 2 * ((i + 1) % points.Length), 0);
        }

        static void Stroke(VertexHelper mesh, in Shape shape, float half)
        {
            var points = shape.Points;
            var first = mesh.currentVertCount;
            float solid = Mathf.Max(0, shape.Width / 2 - half), soft = shape.Width / 2 + half;
            for (var i = 0; i < points.Length; i++)
            {
                var across = Miter(points, i, shape.Closed);
                Put(mesh, points[i] - across * soft, shape.Color, 0);
                Put(mesh, points[i] - across * solid, shape.Color, 1);
                Put(mesh, points[i] + across * solid, shape.Color, 1);
                Put(mesh, points[i] + across * soft, shape.Color, 0);
            }
            for (var i = 0; i < (shape.Closed ? points.Length : points.Length - 1); i++)
                for (var strip = 0; strip < 3; strip++) Quad(mesh, first + 4 * i, first + 4 * ((i + 1) % points.Length), strip);
        }

        static void Put(VertexHelper mesh, Vector2 at, Color color, float alpha) => mesh.AddVert(at, new Color(color.r, color.g, color.b, color.a * alpha), Vector4.zero);

        static void Quad(VertexHelper mesh, int here, int next, int strip)
        {
            mesh.AddTriangle(here + strip, here + strip + 1, next + strip + 1);
            mesh.AddTriangle(next + strip + 1, next + strip, here + strip);
        }

        /// <summary>To the left of the way through the point, long enough to keep the distance from both lines that meet there.</summary>
        static Vector2 Miter(Vector2[] points, int i, bool closed)
        {
            var count = points.Length;
            var before = i > 0 || closed ? Left(points[(i + count - 1) % count], points[i]) : Vector2.zero;
            var after = i < count - 1 || closed ? Left(points[i], points[(i + 1) % count]) : Vector2.zero;
            if (before == Vector2.zero || after == Vector2.zero) return before + after;
            var middle = (before + after).normalized;
            return middle * Mathf.Min(LongestMiter, 1 / Mathf.Max(.01f, Vector2.Dot(middle, after)));
        }

        static Vector2 Left(Vector2 from, Vector2 to) => Vector2.Perpendicular(to - from).normalized;

        /// <summary>Above zero when the points go round counterclockwise.</summary>
        static float Turn(Vector2[] points)
        {
            var twice = 0f;
            for (var i = 0; i < points.Length; i++)
            {
                Vector2 a = points[i], b = points[(i + 1) % points.Length];
                twice += a.x * b.y - a.y * b.x;
            }
            return twice;
        }

        public bool IsRaycastLocationValid(Vector2 screen, Camera eventCamera)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, eventCamera, out var at)) return false;
            foreach (var shape in _shapes)
                if (shape.Width <= 0 && Inside(shape.Points, at)) return true;
            return false;
        }

        static bool Inside(Vector2[] convex, Vector2 at)
        {
            bool left = false, right = false;
            for (var i = 0; i < convex.Length; i++)
            {
                Vector2 a = convex[i], along = convex[(i + 1) % convex.Length] - a, to = at - a;
                var cross = along.x * to.y - along.y * to.x;
                left |= cross > 0;
                right |= cross < 0;
            }
            return !(left && right);
        }
    }
}
