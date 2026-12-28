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

        const float CellSize = 70, ShadowReach = 170, NormalFov = 60;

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

        /// <summary>-1 beyond the last level. A magnified view counts as being closer.</summary>
        public static int LevelAt(float distance, float fieldOfView, Level[] levels)
        {
            distance *= Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Tan(NormalFov * Mathf.Deg2Rad / 2);
            for (var i = 0; i < levels.Length; i++)
                if (distance <= levels[i].Distance) return i;
            return -1;
        }

        void LateUpdate()
        {
            var camera = Camera.main;
            if (!camera || camera.cullingMask == 0) return;
            GeometryUtility.CalculateFrustumPlanes(camera, _view);
            var eye = camera.transform.position;
            foreach (var cell in _cells)
            {
                var distance = Mathf.Sqrt(cell.Bounds.SqrDistance(eye));
                var casts = cell.Kind.Shadows && distance < ShadowReach;
                if (!casts && !GeometryUtility.TestPlanesAABB(_view, cell.Bounds)) continue;
                var level = LevelAt(distance / PictureDetail.Trees, camera.fieldOfView, cell.Kind.Levels);
                if (level < 0) continue;
                var shape = cell.Kind.Levels[level];
                for (var part = 0; part < shape.Mesh.subMeshCount; part++)
                {
                    var view = new RenderParams(shape.Materials[Mathf.Min(part, shape.Materials.Length - 1)])
                    {
                        worldBounds = cell.Bounds, receiveShadows = distance < ShadowReach, shadowCastingMode = casts ? ShadowCastingMode.On : ShadowCastingMode.Off, layer = gameObject.layer
                    };
                    for (var from = 0; from < cell.All.Length; from += 511)
                        Graphics.RenderMeshInstanced(view, shape.Mesh, part, cell.All, Mathf.Min(511, cell.All.Length - from), from);
                }
            }
        }
    }
}
