using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Draws the grass painted on a terrain (its detail layers) with three levels of detail. The map has a picture of its own.
    /// The terrain itself would draw every tuft in full detail, which cost 53 ms a frame in the look test.
    /// </summary>
    [RequireComponent(typeof(Terrain))]
    [DefaultExecutionOrder(200)] // after the camera has been moved
    public sealed class GrassField : MonoBehaviour
    {
        [Serializable] public struct Detail
        {
            public float Distance;
            [Tooltip("Part of the tufts drawn at this distance")] public float Share;
            [Tooltip("One for each detail layer")] public Mesh[] Meshes;
        }

        const float CellSize = 10, NormalFov = 60, TuftHeight = 1.2f;
        const float FarthestMagnified = 260; // through the sight; further the grass is smaller than a dot
        const float AlwaysWithin = 45;
        const int NewPerFrame = 4, MostCells = 1500;

        sealed class Cell
        {
            public Bounds Bounds;
            public Matrix4x4[][] Tufts; // by layer
            public bool Empty;
            public int Used;
        }

        public Detail[] Levels;
        public Material Material;

        readonly Plane[] _view = new Plane[6];

        /// <summary>Every tuft of the whole field; only for checks, the game makes just the squares in view.</summary>
        public IEnumerable<Vector3> Places
        {
            get
            {
                for (var i = 0; i < _across * _down; i++)
                    foreach (var layer in Make(i).Tufts)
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

        TerrainData _data;
        Vector3 _origin;
        int _across, _down;
        readonly Dictionary<int, Cell> _made = new();
        readonly List<int> _old = new();

        void Awake()
        {
            var terrain = GetComponent<Terrain>();
            terrain.drawTreesAndFoliage = false;
            _data = terrain.terrainData;
            _origin = transform.position;
            _across = Mathf.CeilToInt(_data.size.x / CellSize);
            _down = Mathf.CeilToInt(_data.size.z / CellSize);
        }

        /// <summary>The same tufts every time, whenever the square is needed.</summary>
        Cell Make(int index)
        {
            int x = index % _across, z = index / _across, width = _data.detailWidth, height = _data.detailHeight, layers = Mathf.Min(_data.detailPrototypes.Length, Levels[0].Meshes.Length);
            int left = x * width / _across, low = z * height / _down, wide = (x + 1) * width / _across - left, tall = (z + 1) * height / _down - low;
            var random = new System.Random(index * 7919 + 1);
            float Next(float from, float to) => from + (float)random.NextDouble() * (to - from);
            var cell = new Cell { Tufts = new Matrix4x4[layers][] };
            var first = true;
            var tufts = new List<Matrix4x4>();
            for (var k = 0; k < layers; k++)
            {
                tufts.Clear();
                var marks = _data.GetDetailLayer(left, low, wide, tall, k);
                for (var j = 0; j < tall; j++)
                for (var i = 0; i < wide; i++)
                for (var n = 0; n < marks[j, i]; n++)
                {
                    float u = (left + i + Next(0, 1)) / width, v = (low + j + Next(0, 1)) / height;
                    var place = _origin + new Vector3(u * _data.size.x, _data.GetInterpolatedHeight(u, v), v * _data.size.z);
                    var upright = Quaternion.FromToRotation(Vector3.up, Vector3.Lerp(Vector3.up, _data.GetInterpolatedNormal(u, v), .8f));
                    tufts.Add(Matrix4x4.TRS(place, upright * Quaternion.Euler(0, Next(0, 360), 0), new Vector3(1, Next(.75f, 1.3f), 1) * Next(.8f, 1.3f)));
                    if (first) cell.Bounds = new Bounds(place, Vector3.zero);
                    else cell.Bounds.Encapsulate(place);
                    first = false;
                }
                for (var i = tufts.Count - 1; i > 0; i--) // any order, so that a share of them is spread evenly
                {
                    var other = random.Next(i + 1);
                    (tufts[i], tufts[other]) = (tufts[other], tufts[i]);
                }
                cell.Tufts[k] = tufts.ToArray();
            }
            cell.Bounds.Expand(TuftHeight * 2);
            cell.Empty = first;
            return cell;
        }

        Bounds Square(int index)
        {
            float x = index % _across + .5f, z = index / _across + .5f;
            var height = _data.GetInterpolatedHeight(x / _across, z / _down);
            return new Bounds(_origin + new Vector3(x * CellSize, height, z * CellSize), new Vector3(CellSize, 14, CellSize));
        }

        void PressDown()
        {
            Array.Clear(Pressed, 0, Pressed.Length);
            var i = 0;
            if (_eye)
                foreach (var tank in TankChassis.All)
                    if (i < Pressed.Length && (tank.transform.position - _eye.position).sqrMagnitude < 150 * 150)
                    {
                        Vector3 middle = tank.transform.position, ahead = tank.transform.forward * 1.9f;
                        Pressed[i++] = new Vector4(middle.x + ahead.x, 0, middle.z + ahead.z, 2.1f);
                        if (i < Pressed.Length) Pressed[i++] = new Vector4(middle.x - ahead.x, 0, middle.z - ahead.z, 2.1f);
                    }
            Shader.SetGlobalVectorArray(PressingId, Pressed);
        }

        static readonly int PressingId = Shader.PropertyToID("_Pressing"), ReachId = Shader.PropertyToID("_GrassReach");
        static readonly Vector4[] Pressed = new Vector4[8];
        Transform _eye;

        void LateUpdate()
        {
            var camera = Camera.main;
            if (!camera || PictureDetail.Grass <= 0) return;
            var covered = camera.cullingMask == 0; // by the map; the grass around gets ready for the moment it is closed
            _eye = camera.transform;
            PressDown();
            GeometryUtility.CalculateFrustumPlanes(camera, _view);
            var eye = _eye.position;
            var nearer = Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad / 2) / Mathf.Tan(NormalFov * Mathf.Deg2Rad / 2);
            var reach = covered ? AlwaysWithin : Mathf.Min(FarthestMagnified, Levels[^1].Distance * PictureDetail.Grass / nearer);
            Shader.SetGlobalFloat(ReachId, reach);
            var local = eye - _origin;
            int fromX = Mathf.Max(0, (int)((local.x - reach) / CellSize)), toX = Mathf.Min(_across - 1, (int)((local.x + reach) / CellSize));
            int fromZ = Mathf.Max(0, (int)((local.z - reach) / CellSize)), toZ = Mathf.Min(_down - 1, (int)((local.z + reach) / CellSize));
            var budget = _made.Count == 0 ? int.MaxValue : NewPerFrame;
            for (var z = fromZ; z <= toZ; z++)
            for (var x = fromX; x <= toX; x++)
            {
                var index = z * _across + x;
                var square = Square(index);
                var distance = Mathf.Sqrt(square.SqrDistance(eye));
                if (distance > reach || !covered && !GeometryUtility.TestPlanesAABB(_view, square)) continue;
                if (!_made.TryGetValue(index, out var cell))
                {
                    if ((covered || distance > AlwaysWithin) && budget-- <= 0) continue; // near the camera it must never be missing
                    _made[index] = cell = Make(index);
                }
                cell.Used = Time.frameCount;
                if (!cell.Empty && !covered) Draw(cell, camera, distance);
            }
            if (_made.Count > MostCells) Forget();
        }

        void Draw(Cell cell, Camera camera, float distance)
        {
            var level = LevelAt(distance / PictureDetail.Grass, camera.fieldOfView, Levels);
            if (level < 0) return;
            var view = new RenderParams(Material) { worldBounds = cell.Bounds, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, layer = gameObject.layer };
            for (var k = 0; k < cell.Tufts.Length; k++)
            {
                var count = Mathf.CeilToInt(cell.Tufts[k].Length * Levels[level].Share * PictureDetail.GrassShare);
                for (var from = 0; from < count; from += 511)
                    Graphics.RenderMeshInstanced(view, Levels[level].Meshes[k], 0, cell.Tufts[k], Mathf.Min(511, count - from), from);
            }
        }

        void Forget()
        {
            _old.Clear();
            foreach (var (index, cell) in _made)
                if (Time.frameCount - cell.Used > 300) _old.Add(index);
            foreach (var index in _old) _made.Remove(index);
        }
    }
}
