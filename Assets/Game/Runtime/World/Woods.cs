using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Trees and undergrowth that nobody can touch: the woods behind the edge of the map, ferns, stones by the road.
    /// Drawn in groups without an object for each of them.
    /// </summary>
    [DefaultExecutionOrder(200)] // after the camera has been moved
    public sealed class Woods : MonoBehaviour
    {
        [Serializable] public struct Level
        {
            public float Distance;
            public Mesh Mesh;
            public Material[] Materials;
        }

        [Serializable] public struct Plant
        {
            public Vector3 Place;
            public Quaternion Turn;
            public float Scale;
        }

        [Serializable] public sealed class Kind
        {
            public string Name;
            public bool Shadows;
            public Level[] Levels;
            public Plant[] Plants;
        }

        sealed class Cell
        {
            public Kind Kind;
            public Bounds Bounds;
            public Matrix4x4[] All;
        }

        const float CellSize = 70, ShadowReach = 170, ShadowLength = 30, NormalFov = 60;

        public Kind[] Kinds = Array.Empty<Kind>();
        readonly List<Cell> _cells = new();
        readonly Plane[] _view = new Plane[6];

        void Awake()
        {
            foreach (var kind in Kinds)
            {
                var found = new Dictionary<Vector2Int, List<Matrix4x4>>();
                foreach (var plant in kind.Plants)
                {
                    var key = new Vector2Int(Mathf.FloorToInt(plant.Place.x / CellSize), Mathf.FloorToInt(plant.Place.z / CellSize));
                    if (!found.TryGetValue(key, out var list)) found[key] = list = new List<Matrix4x4>();
                    list.Add(Matrix4x4.TRS(plant.Place, plant.Turn, Vector3.one * plant.Scale));
                }
                foreach (var list in found.Values)
                {
                    var shape = kind.Levels[0].Mesh.bounds;
                    var bounds = new Bounds(list[0].GetPosition(), Vector3.zero);
                    foreach (var m in list)
                    {
                        bounds.Encapsulate(m.MultiplyPoint3x4(shape.min));
                        bounds.Encapsulate(m.MultiplyPoint3x4(shape.max));
                    }
                    bounds.Expand(2);
                    _cells.Add(new Cell { Kind = kind, Bounds = bounds, All = list.ToArray() });
                }
            }
        }

        const float Band = .22f; // of the distance, in which one level fades into the next

        static readonly int RangeId = Shader.PropertyToID("_Range"), EyeId = Shader.PropertyToID("_PlantEye");
        readonly List<Matrix4x4> _some = new();
        Matrix4x4[] _part = new Matrix4x4[256];
        MaterialPropertyBlock _range;

        /// <summary>Where a level starts to appear, is whole, starts to go away and is gone. The first one appears from nowhere, neighbours share a band.</summary>
        public static Vector4 Range(Level[] levels, int level)
        {
            var from = level == 0 ? 0 : levels[level - 1].Distance;
            return new Vector4(from * (1 - Band), from, levels[level].Distance * (1 - Band), levels[level].Distance);
        }

        /// <summary>A magnified view counts as being closer.</summary>
        public static float Closer(float fieldOfView) => Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Tan(NormalFov * Mathf.Deg2Rad / 2);

        void LateUpdate()
        {
            var camera = Camera.main;
            if (!camera || camera.cullingMask == 0) return;
            GeometryUtility.CalculateFrustumPlanes(camera, _view);
            var eye = camera.transform.position;
            var closer = Closer(camera.fieldOfView) / PictureDetail.Trees;
            Shader.SetGlobalVector(EyeId, new Vector4(eye.x, eye.y, eye.z, closer));
            _range ??= new MaterialPropertyBlock();
            foreach (var cell in _cells)
            {
                var metres = Mathf.Sqrt(cell.Bounds.SqrDistance(eye));
                var casts = cell.Kind.Shadows && metres < ShadowReach;
                var bounds = cell.Bounds;
                if (casts) bounds.Expand(2 * ShadowLength); // a tree beside the picture may still cast its shadow into it
                if (!GeometryUtility.TestPlanesAABB(_view, bounds)) continue;
                float near = metres * closer, far = (metres + cell.Bounds.size.magnitude) * closer;
                for (var level = 0; level < cell.Kind.Levels.Length; level++)
                {
                    var range = Range(cell.Kind.Levels, level);
                    if (far < range.x || near > range.w) continue;
                    var all = near >= range.y && far <= range.z;
                    Draw(cell, cell.Kind.Levels[level], range, all ? cell.All : Those(cell, eye, closer, range), all ? cell.All.Length : _some.Count, casts, metres < ShadowReach);
                }
            }
        }

        /// <summary>The plants of a square that are in the range.</summary>
        Matrix4x4[] Those(Cell cell, Vector3 eye, float closer, Vector4 range)
        {
            _some.Clear();
            foreach (var plant in cell.All)
            {
                var d = Vector3.Distance(new Vector3(plant.m03, plant.m13, plant.m23), eye) * closer;
                if (d >= range.x && d <= range.w) _some.Add(plant);
            }
            if (_part.Length < _some.Count) _part = new Matrix4x4[Mathf.NextPowerOfTwo(_some.Count)];
            _some.CopyTo(_part);
            return _part;
        }

        void Draw(Cell cell, Level shape, Vector4 range, Matrix4x4[] plants, int count, bool casts, bool shaded)
        {
            _range.SetVector(RangeId, range);
            for (var part = 0; part < shape.Mesh.subMeshCount; part++)
            {
                var view = new RenderParams(shape.Materials[Mathf.Min(part, shape.Materials.Length - 1)])
                {
                    worldBounds = cell.Bounds, receiveShadows = shaded, shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off, layer = gameObject.layer, matProps = _range
                };
                for (var from = 0; from < count; from += 511) Graphics.RenderMeshInstanced(view, shape.Mesh, part, plants, Mathf.Min(511, count - from), from);
            }
        }
    }
}
