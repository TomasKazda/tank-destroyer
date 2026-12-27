using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Lines and markers over the map, in screen pixels from the bottom left corner.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MapOverlay : MaskableGraphic
    {
        struct Quad { public Vector2 A, B, C, D; public Color Color; }

        readonly List<Quad> _quads = new();

        public void Clear()
        {
            _quads.Clear();
            SetVerticesDirty();
        }

        public void Line(Vector2 from, Vector2 to, float width, Color tint)
        {
            var side = Vector2.Perpendicular(to - from).normalized * (width / 2);
            _quads.Add(new Quad { A = from - side, B = from + side, C = to + side, D = to - side, Color = tint });
        }

        public void Diamond(Vector2 at, float radius, Color tint) => _quads.Add(new Quad
        {
            A = at + Vector2.left * radius, B = at + Vector2.up * radius, C = at + Vector2.right * radius, D = at + Vector2.down * radius, Color = tint
        });

        /// <summary>Arrow head with a notch at the back.</summary>
        public void Arrow(Vector2 at, Vector2 direction, float radius, Color tint)
        {
            var ahead = direction.normalized * radius;
            var side = Vector2.Perpendicular(ahead) * .75f;
            var notch = at - ahead * .4f;
            _quads.Add(new Quad { A = notch, B = at - ahead + side, C = at + ahead, D = notch, Color = tint });
            _quads.Add(new Quad { A = notch, B = at + ahead, C = at - ahead - side, D = notch, Color = tint });
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            foreach (var q in _quads)
            {
                var first = mesh.currentVertCount;
                mesh.AddVert(q.A, q.Color, Vector4.zero);
                mesh.AddVert(q.B, q.Color, Vector4.zero);
                mesh.AddVert(q.C, q.Color, Vector4.zero);
                mesh.AddVert(q.D, q.Color, Vector4.zero);
                mesh.AddTriangle(first, first + 1, first + 2);
                mesh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}
