using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TankDestroyer.Game
{
    /// <summary>Prints of tracks and burnt places. The oldest ones disappear when there are too many.</summary>
    public static class GroundMarks
    {
        const int Steps = 260, MostBurns = 60;
        const float StepLength = .7f, Lift = .035f, PrintLength = 1.05f;

        static Material _track, _scorch;
        static Mesh _square;
        static readonly List<GameObject> Burns = new();

        public static int BurnCount => Burns.Count;

        static Material Track => _track ? _track : _track = Resources.Load<Material>("Effects/TrackMark");
        static Material Scorch => _scorch ? _scorch : _scorch = Resources.Load<Material>("Effects/Scorch");

        public static void Clear()
        {
            foreach (var burn in Burns)
                if (burn) Object.Destroy(burn);
            Burns.Clear();
        }

        static GameObject Show(string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        public static void Burn(Vector3 at, Vector3 normal, float radius)
        {
            if (!_square)
            {
                _square = new Mesh
                {
                    name = "Mark", vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one },
                    normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 1, 2, 3 }
                };
                _square.RecalculateBounds();
            }
            if (Burns.Count >= MostBurns)
            {
                Object.Destroy(Burns[0]);
                Burns.RemoveAt(0);
            }
            var burn = Show("Burn", _square, Scorch);
            burn.transform.SetPositionAndRotation(at + normal * Lift, Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0, Chance.Range(0, 360f), 0));
            burn.transform.localScale = Vector3.one * radius;
            Burns.Add(burn);
        }

        /// <summary>The print of one track, up to 180 m long. A new step changes two points and two squares of the mesh, nothing else is sent to the card.</summary>
        public sealed class Ribbon
        {
            struct Point
            {
                public Vector3 At, Normal;
                public Color32 Color;
                public Vector2 Uv;
            }

            static readonly VertexAttributeDescriptor[] Layout =
            {
                new(VertexAttribute.Position), new(VertexAttribute.Normal), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
            };
            const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

            readonly Point[] _pair = new Point[2];
            readonly ushort[] _square = new ushort[6], _nothing = new ushort[6];
            readonly GameObject _object;
            readonly Mesh _mesh;
            Vector3 _last;
            float _walked;
            int _next, _count;

            public int Count => Mathf.Min(_count, Steps);

            public Ribbon()
            {
                _mesh = new Mesh { name = "TrackMark" };
                _mesh.MarkDynamic();
                _mesh.SetVertexBufferParams(Steps * 2, Layout);
                _mesh.SetIndexBufferParams(Steps * 6, IndexFormat.UInt16);
                _mesh.SetIndexBufferData(new ushort[Steps * 6], 0, 0, Steps * 6, Quiet);
                _mesh.subMeshCount = 1;
                _mesh.SetSubMesh(0, new SubMeshDescriptor(0, Steps * 6), Quiet);
                _object = Show("TrackMark", _mesh, Track);
                _object.SetActive(false);
            }

            public void Remove()
            {
                if (_object) Object.Destroy(_object);
                if (_mesh) Object.Destroy(_mesh);
            }

            /// <summary>The last place it has got to.</summary>
            public Vector3 Newest => _last;

            /// <param name="own">The vehicle above it, which is not the ground.</param>
            public void Reach(Vector3 at, Vector3 right, float half, Rigidbody own = null)
            {
                var moved = Vector3.Distance(at, _last);
                if (_count > 0 && moved < StepLength || !_object) return;
                if (!Ballistics.Raycast(at + Vector3.up, Vector3.down, 2.5f, own, out var ground) || ground.rigidbody) return;
                var torn = _count == 0 || moved > StepLength * 4; // it was put somewhere else
                _walked = torn ? 0 : _walked + moved;
                Add(ground.point, right, ground.normal, half, !torn);
                _last = at;
                _mesh.bounds = new Bounds(at, Vector3.one * 420);
                if (_count == 2) _object.SetActive(true);
            }

            void Add(Vector3 at, Vector3 right, Vector3 normal, float half, bool joined)
            {
                var wide = Mathf.Min(.26f, half * .19f);
                for (var side = 0; side < 2; side++)
                    _pair[side] = new Point
                    {
                        At = at + Vector3.ProjectOnPlane(right, normal).normalized * ((side * 2 - 1) * wide) + normal * Lift, Normal = normal, Color = new Color32(255, 255, 255, 255), Uv = new Vector2(side, _walked / PrintLength)
                    };
                _mesh.SetVertexBufferData(_pair, 0, _next * 2, 2, 0, Quiet);
                var before = (_next + Steps - 1) % Steps;
                int a = before * 2, b = _next * 2;
                (_square[0], _square[1], _square[2], _square[3], _square[4], _square[5]) = ((ushort)a, (ushort)b, (ushort)(a + 1), (ushort)(a + 1), (ushort)b, (ushort)(b + 1));
                _mesh.SetIndexBufferData(joined ? _square : _nothing, 0, before * 6, 6, Quiet);
                _mesh.SetIndexBufferData(_nothing, 0, _next * 6, 6, Quiet); // the oldest piece lets go
                _next = (_next + 1) % Steps;
                _count++;
            }
        }
    }
}
