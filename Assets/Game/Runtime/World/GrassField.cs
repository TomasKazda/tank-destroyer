using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Draws the grass painted on a terrain (its detail layers) with three levels of detail.
    /// The terrain itself would draw every tuft in full detail, which cost 53 ms a frame in the look test.
    /// </summary>
    [RequireComponent(typeof(Terrain))]
    public sealed class GrassField : MonoBehaviour
    {
        [Serializable] public struct Detail
        {
            public float Distance;
            [Tooltip("Part of the tufts drawn at this distance")] public float Share;
            [Tooltip("One for each detail layer")] public Mesh[] Meshes;
        }

        const float CellSize = 10, NormalFov = 60, TuftHeight = 1.2f;

        sealed class Cell
        {
            public Bounds Bounds;
            public Matrix4x4[][] Tufts; // by layer
        }

        public Detail[] Levels;
        public Material Material;

        readonly List<Cell> _cells = new();
        readonly Plane[] _view = new Plane[6];

        public int Count { get; private set; }
        public IEnumerable<Vector3> Places
        {
            get
            {
                foreach (var cell in _cells)
                    foreach (var layer in cell.Tufts)
                        foreach (var tuft in layer) yield return tuft.GetPosition();
            }
        }

        /// <summary>-1 beyond the last level. A magnified view counts as being closer.</summary>
        public static int LevelAt(float distance, float fieldOfView, Detail[] levels)
        {
            distance *= Mathf.Tan(fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Tan(NormalFov * Mathf.Deg2Rad / 2);
            for (var i = 0; i < levels.Length; i++)
                if (distance <= levels[i].Distance) return i;
            return -1;
        }

        void Start()
        {
            var terrain = GetComponent<Terrain>();
            terrain.drawTreesAndFoliage = false;
            var data = terrain.terrainData;
            var origin = transform.position;
            int width = data.detailWidth, height = data.detailHeight, layers = data.detailPrototypes.Length;
            var across = Mathf.CeilToInt(data.size.x / CellSize);
            var random = new System.Random(1);
            float Next(float from, float to) => from + (float)random.NextDouble() * (to - from);

            var found = new Dictionary<int, List<Matrix4x4>[]>();
            for (var k = 0; k < layers; k++)
            {
                var marks = data.GetDetailLayer(0, 0, width, height, k);
                for (var j = 0; j < height; j++)
                    for (var i = 0; i < width; i++)
                    {
                        if (marks[j, i] == 0) continue;
                        float u = (i + Next(0, 1)) / width, v = (j + Next(0, 1)) / height;
                        var place = new Vector3(u * data.size.x, data.GetInterpolatedHeight(u, v), v * data.size.z);
                        var upright = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, data.GetInterpolatedNormal(u, v), .8f));
                        var tuft = Matrix4x4.TRS(origin + place, upright * Quaternion.Euler(0, Next(0, 360), 0), new Vector3(1, Next(.75f, 1.3f), 1) * Next(.8f, 1.3f));
                        var cell = (int)(place.z / CellSize) * across + (int)(place.x / CellSize);
                        if (!found.TryGetValue(cell, out var lists))
                        {
                            found[cell] = lists = new List<Matrix4x4>[layers];
                            for (var l = 0; l < layers; l++) lists[l] = new List<Matrix4x4>();
                        }
                        lists[k].Insert(random.Next(lists[k].Count + 1), tuft); // any order, so that a share of them is spread evenly
                        Count++;
                    }
            }

            foreach (var lists in found.Values)
            {
                var cell = new Cell { Tufts = Array.ConvertAll(lists, l => l.ToArray()) };
                var first = true;
                foreach (var layer in cell.Tufts)
                    foreach (var tuft in layer)
                    {
                        if (first) cell.Bounds = new Bounds(tuft.GetPosition(), Vector3.zero);
                        else cell.Bounds.Encapsulate(tuft.GetPosition());
                        first = false;
                    }
                cell.Bounds.Expand(TuftHeight * 2);
                _cells.Add(cell);
            }
        }

        void LateUpdate()
        {
            var camera = Camera.main;
            if (!camera) return;
            GeometryUtility.CalculateFrustumPlanes(camera, _view);
            var eye = camera.transform.position;
            foreach (var cell in _cells)
            {
                var level = LevelAt(Mathf.Sqrt(cell.Bounds.SqrDistance(eye)), camera.fieldOfView, Levels);
                if (level < 0 || !GeometryUtility.TestPlanesAABB(_view, cell.Bounds)) continue;
                var view = new RenderParams(Material) { worldBounds = cell.Bounds, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, layer = gameObject.layer };
                for (var k = 0; k < cell.Tufts.Length; k++)
                {
                    var count = Mathf.CeilToInt(cell.Tufts[k].Length * Levels[level].Share);
                    for (var from = 0; from < count; from += 511)
                        Graphics.RenderMeshInstanced(view, Levels[level].Meshes[k], 0, cell.Tufts[k], Mathf.Min(511, count - from), from);
                }
            }
        }
    }
}
