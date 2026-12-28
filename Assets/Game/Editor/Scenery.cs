using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace TankDestroyer.Editor
{
    /// <summary>
    /// The look of a finished map. Everything the rules, the drivers and the shells use is standing by now and stays as it is;
    /// this only hides the plain shapes and puts the landscape over them.
    /// </summary>
    public sealed class Scenery
    {
        /// <summary>What the land looks like around the shapes.</summary>
        public sealed class Plan
        {
            public Func<float, float, float> Height;
            public float Half;
            /// <summary>Middle of the river for every x, null = no river.</summary>
            public Func<float, float> River;
            public float WaterLevel, RiverEdge;
            public MapKit.Belt[] Forests = Array.Empty<MapKit.Belt>();
        }

        const string Art = "Assets/Art/Environment/", Folder = "Assets/Art/Scenes/";
        const float Edge = -3.2f; // the invisible wall starts 4 m before the end of the map, the first trees stand in it
        const float Depth = 260, Base = -60, FarSize = 5200, MostOff = .025f;

        readonly MapKit _map;
        readonly Plan _plan;
        readonly string _name;
        readonly Random _random = new(12);
        readonly Transform _look;
        readonly Mesh _ground;
        readonly Dictionary<string, List<Woods.Plant>> _plants = new();

        public Scenery(string name, MapKit map, Plan plan)
        {
            (_name, _map, _plan) = (name, map, plan);
            _look = new GameObject("Look").transform;
            _ground = map.World.Find("Ground").GetComponent<MeshFilter>().sharedMesh;
            _vertices = _ground.vertices;
            _side = Mathf.RoundToInt(Mathf.Sqrt(_vertices.Length));
        }

        readonly Vector3[] _vertices;
        readonly int _side;

        static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
        static float Noise(float x, float z, float scale, float seed = 0) => Mathf.PerlinNoise(x / scale + 5000 + seed, z / scale + 5000 - seed);
        float Next(float from, float to) => from + (float)_random.NextDouble() * (to - from);

        // --- shape -------------------------------------------------------------------------
        /// <summary>Height of the ground the wheels feel: the triangles of the ground mesh.</summary>
        public float Felt(float x, float z)
        {
            var cell = 2 * _plan.Half / (_side - 1);
            float u = Mathf.Clamp((x + _plan.Half) / cell, 0, _side - 1.0001f), v = Mathf.Clamp((z + _plan.Half) / cell, 0, _side - 1.0001f);
            int i = (int)u, j = (int)v;
            float a = u - i, b = v - j;
            float H(int di, int dj) => _vertices[(j + dj) * _side + i + di].y;
            return a + b <= 1 ? H(0, 0) + a * (H(1, 0) - H(0, 0)) + b * (H(0, 1) - H(0, 0)) : H(1, 1) + (1 - a) * (H(0, 1) - H(1, 1)) + (1 - b) * (H(1, 0) - H(1, 1));
        }

        float ToRiver(float x, float z) => _plan.River == null ? float.MaxValue : Mathf.Abs(z - _plan.River(x));

        /// <summary>Smooth and a little uneven, never further than 2.5 cm from what the wheels feel.</summary>
        float Near(float x, float z)
        {
            var felt = Felt(x, z);
            var fine = (Noise(x, z, 2.6f, 21) - .5f) * .07f + (Noise(x, z, .9f, 5) - .5f) * .03f;
            var rut = Mathf.Exp(-Mathf.Pow((_map.ToRoad(new Vector2(x, z)) - 1.45f) / .3f, 2)) * .05f;
            return Mathf.Clamp(_plan.Height(x, z) + fine - rut, felt - MostOff, felt + MostOff);
        }

        float Outside(float x, float z) => Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - _plan.Half;

        float Far(float x, float z)
        {
            var away = Outside(x, z);
            var hills = Smooth(30, 900, away) * (Noise(x, z, 420, 11) * 120 + Noise(x, z, 150, 3) * 26 - 22) * Smooth(30, 260, ToRiver(x, z));
            return _plan.Height(x, z) + hills - Smooth(1, -9, away) * 3 - .02f;
        }

        // --- where is what -----------------------------------------------------------------
        /// <summary>Trees behind the edge of the map: 0 none, 1 thick.</summary>
        float Wood(float x, float z)
        {
            var away = Outside(x, z);
            if (away < Edge || ToRiver(x, z) < _plan.RiverEdge + 3 || ToRoadOut(x, z) < 9) return 0;
            return Mathf.Max(Smooth(70, 25, away + (Noise(x, z, 40, 13) - .5f) * 60), Smooth(.47f, .55f, Noise(x, z, 190, 41)));
        }

        /// <summary>Roads go on in the same direction behind the edge.</summary>
        float ToRoadOut(float x, float z)
        {
            var best = _map.ToRoad(new Vector2(x, z));
            foreach (var road in _map.Roads)
                foreach (var (end, before) in new[] { (road[0], road[1]), (road[^1], road[^2]) })
                {
                    if (Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) < _plan.Half - 5) continue;
                    var way = (end - before).normalized;
                    var along = Mathf.Max(0, Vector2.Dot(new Vector2(x, z) - end, way));
                    best = Mathf.Min(best, Vector2.Distance(new Vector2(x, z), end + way * along));
                }
            return best;
        }

        float InForest(float x, float z)
        {
            var best = 0f;
            foreach (var b in _plan.Forests)
            {
                var local = Quaternion.Euler(0, -b.Yaw, 0) * new Vector3(x - b.X, 0, z - b.Z);
                best = Mathf.Max(best, Smooth(5, -4, Mathf.Max(Mathf.Abs(local.x) - b.Width / 2, Mathf.Abs(local.z) - b.Depth / 2) + (Noise(x, z, 6, 9) - .5f) * 7));
            }
            return best;
        }

        // --- ground ------------------------------------------------------------------------
        static TerrainLayer Layer(string name) => MapKit.Load<TerrainLayer>($"{Art}Materials/{name}.terrainlayer");

        /// <summary>The meadow as bright as the grass that grows on it, so that nobody sees where the tufts end.</summary>
        static TerrainLayer Field()
        {
            const string path = Art + "Materials/Field.terrainlayer";
            var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
            if (!layer) AssetDatabase.CreateAsset(layer = new TerrainLayer(), path);
            EditorUtility.CopySerialized(Layer("Meadow"), layer);
            layer.name = "Field";
            layer.diffuseRemapMax = new Vector4(.92f, 1.3f, .66f, 1);
            layer.tileSize = Vector2.one * 3.4f;
            EditorUtility.SetDirty(layer);
            return layer;
        }

        Terrain Ground(string part, float size, int resolution, int splat, Func<float, float, float> height)
        {
            var path = $"{Folder}{_name}-{part}.asset";
            AssetDatabase.DeleteAsset(path);
            var data = new TerrainData { heightmapResolution = resolution, alphamapResolution = splat, baseMapResolution = 2048 };
            data.size = new Vector3(size, Depth, size);
            AssetDatabase.CreateAsset(data, path);
            data.terrainLayers = new[] { Field(), Layer("ForestFloor"), Layer("Track"), Layer("Mud") };

            var heights = new float[resolution, resolution];
            for (var j = 0; j < resolution; j++)
            for (var i = 0; i < resolution; i++)
                heights[j, i] = (height((i / (resolution - 1f) - .5f) * size, (j / (resolution - 1f) - .5f) * size) - Base) / Depth;
            data.SetHeights(0, 0, heights);

            var maps = new float[splat, splat, 4];
            for (var j = 0; j < splat; j++)
            for (var i = 0; i < splat; i++)
            {
                float x = ((i + .5f) / splat - .5f) * size, z = ((j + .5f) / splat - .5f) * size;
                var d = ToRoadOut(x, z);
                var worn = Smooth(4.2f, 2.3f, d + (Noise(x, z, 1.7f, 3) - .5f) * 2.4f);
                var middle = Smooth(.8f, .3f, d + (Noise(x, z, 1.1f, 8) - .5f) * .7f) * .7f;
                var forest = Smooth(.25f, .7f, Mathf.Max(InForest(x, z), Wood(x, z)) + (Noise(x, z, 4, 19) - .5f) * .5f);
                var steep = Smooth(20, 32, data.GetSteepness((i + .5f) / splat, (j + .5f) / splat) + (Noise(x, z, 5, 2) - .5f) * 12);
                var bare = Smooth(.68f, 1, Noise(x, z, 11, 51) + (Noise(x, z, 1.3f, 58) - .5f) * .3f) * .7f;
                var bank = Smooth(_plan.RiverEdge + .5f, _plan.RiverEdge - 4.5f, ToRiver(x, z) + (Noise(x, z, 5, 33) - .5f) * 5 + (Noise(x, z, 1.2f, 35) - .5f) * 3);
                var rut = Mathf.Exp(-Mathf.Pow((d - 1.45f) / .35f, 2));
                var mud = Mathf.Clamp01(Mathf.Max(Mathf.Max(rut * 1.1f, worn * Smooth(.55f, .7f, Noise(x, z, 7, 61))), bank));
                var track = Mathf.Clamp01(Mathf.Max(worn * (1 - middle), Mathf.Max(steep * Smooth(_plan.RiverEdge, _plan.RiverEdge + 3, ToRiver(x, z)), bare * (1 - forest)))) * (1 - mud);
                var dry = .55f * Smooth(.38f, .72f, Noise(x, z, 27, 91) * .6f + Noise(x, z, 6, 95) * .4f); // breaks the regular pattern of the meadow
                forest = Mathf.Max(forest, dry) * (1 - Mathf.Clamp01(mud + track));
                maps[j, i, 0] = Mathf.Clamp01(1 - mud - track - forest);
                maps[j, i, 1] = forest;
                maps[j, i, 2] = track;
                maps[j, i, 3] = mud;
            }
            data.SetAlphamaps(0, 0, maps);

            var go = Terrain.CreateTerrainGameObject(data);
            Object.DestroyImmediate(go.GetComponent<TerrainCollider>());
            go.name = part;
            go.transform.SetParent(_look, false);
            go.transform.position = new Vector3(-size / 2, Base, -size / 2);
            var terrain = go.GetComponent<Terrain>();
            terrain.materialTemplate = MapKit.Load<Material>(Art + "Materials/Ground.mat");
            terrain.heightmapPixelError = part == "Land" ? 3 : 5;
            terrain.basemapDistance = 260;
            terrain.drawInstanced = true;
            terrain.drawTreesAndFoliage = false;
            terrain.shadowCastingMode = part == "Land" ? ShadowCastingMode.TwoSided : ShadowCastingMode.Off;
            return terrain;
        }

        /// <summary>Tufts of grass, thinner where vehicles drive and under the trees.</summary>
        void Grass(Terrain land)
        {
            var cells = Mathf.RoundToInt(_plan.Half / 600 * 64) * 32; // equally thick on every map
            var kinds = new[] { "Grass_A", "Grass_B", "Grass_C" };
            var data = land.terrainData;
            data.SetDetailResolution(cells, 32);
            data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            data.detailPrototypes = kinds.Select(k => new DetailPrototype
            {
                prototype = MapKit.Load<GameObject>($"{Art}Models/{k}.prefab"), usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit, alignToGround = .8f, density = 1
            }).ToArray();
            var boxes = _map.World.GetComponentsInChildren<BoxCollider>().Where(b => b.name.StartsWith("House") || b.name is "Bank" or "Bridge").Select(b => b.transform).ToArray();
            for (var k = 0; k < kinds.Length; k++)
            {
                var layer = new int[cells, cells];
                for (var j = 0; j < cells; j++)
                for (var i = 0; i < cells; i++)
                {
                    float x = ((i + .5f) / cells - .5f) * 2 * _plan.Half, z = ((j + .5f) / cells - .5f) * 2 * _plan.Half;
                    var d = _map.ToRoad(new Vector2(x, z));
                    var chance = Mathf.Lerp(.45f, 1.15f, Smooth(.3f, .7f, Noise(x, z, 9, 71 + k * 9)));
                    chance *= Smooth(2.2f, 4.2f, d + (Noise(x, z, 1.5f, 77) - .5f) * 1.6f) * (1 - .9f * InForest(x, z)) * (1 - .85f * Smooth(.7f, .9f, Noise(x, z, 11, 51)));
                    if (d < .4f) chance = .1f;
                    chance *= Smooth(_plan.RiverEdge - 7, _plan.RiverEdge - 2, ToRiver(x, z));
                    if (chance > 0 && data.GetSteepness((i + .5f) / cells, (j + .5f) / cells) > 28 && ToRiver(x, z) > _plan.RiverEdge) chance *= .3f;
                    layer[j, i] = _random.NextDouble() < chance ? 1 : 0;
                }
                foreach (var box in boxes) // nothing grows through a floor
                {
                    var reach = new Vector2(box.lossyScale.x, box.lossyScale.z).magnitude / 2 + 1;
                    int Cell(float at) => Mathf.Clamp((int)((at + _plan.Half) / (2 * _plan.Half) * cells), 0, cells - 1);
                    for (var j = Cell(box.position.z - reach); j <= Cell(box.position.z + reach); j++)
                    for (var i = Cell(box.position.x - reach); i <= Cell(box.position.x + reach); i++)
                    {
                        var local = box.InverseTransformPoint(((i + .5f) / cells - .5f) * 2 * _plan.Half, box.position.y, ((j + .5f) / cells - .5f) * 2 * _plan.Half);
                        if (Mathf.Abs(local.x) < .5f && Mathf.Abs(local.z) < .5f) layer[j, i] = 0;
                    }
                }
                data.SetDetailLayer(0, 0, k, layer);
            }
            var field = land.gameObject.AddComponent<GrassField>();
            field.Material = MapKit.Load<Material>(Art + "Materials/Grass.mat");
            field.Levels = new[] { (13f, 1f), (38f, .75f), (115f, .48f) }.Select((l, i) => new GrassField.Detail
            {
                Distance = l.Item1, Share = l.Item2, Meshes = kinds.Select(n => MeshOf(n, "LOD" + i)).ToArray()
            }).ToArray();
        }

        static Mesh MeshOf(string model, string ending = "") => MapKit.Load<GameObject>($"{Art}Models/{model}.fbx").GetComponentsInChildren<MeshFilter>(true).OrderBy(f => f.name).First(f => f.name.EndsWith(ending)).sharedMesh;

        // --- plants ------------------------------------------------------------------------
        void Put(string kind, float x, float z, float y, float scale, bool lean = false)
        {
            if (!_plants.TryGetValue(kind, out var list)) _plants[kind] = list = new List<Woods.Plant>();
            var turn = Quaternion.Euler(0, Next(0, 360), 0);
            if (lean) turn = Quaternion.Euler(Next(-12, 12), 0, Next(-12, 12)) * turn;
            list.Add(new Woods.Plant { Place = new Vector3(x, y, z), Turn = turn, Scale = scale });
        }

        void Trees(int most)
        {
            string[] firs = { "Fir_A", "Fir_B", "Fir_C" }, broad = { "Broadleaf_A", "Broadleaf_B" };
            void Tree(float x, float z, float size)
            {
                var leafy = Noise(x, z, 130, 55) + Next(-.12f, .12f) > .5f;
                var y = (Outside(x, z) < 0 ? Felt(x, z) : Far(x, z)) - .15f;
                if (leafy) Put(broad[_random.Next(2)], x, z, y, size * Next(.8f, 1.35f));
                else Put(firs[_random.Next(3)], x, z, y, size * Next(1.3f, 2.4f));
            }
            var edge = _plan.Half + 62;
            for (var x = -edge; x < edge; x += 5.2f) // the thick strip along the edge
            for (var z = -edge; z < edge; z += 5.2f)
            {
                float px = x + Next(-2.2f, 2.2f), pz = z + Next(-2.2f, 2.2f);
                if (Outside(px, pz) < Edge) continue;
                if (Next(0, 1) < Wood(px, pz) * .8f) Tree(px, pz, 1);
                else if (Next(0, 1) < .08f) Put("Shrub_" + "ABC"[_random.Next(3)], px, pz, (Outside(px, pz) < 0 ? Felt(px, pz) : Far(px, pz)) - .05f, Next(.8f, 1.8f));
            }
            for (var side = 0; side < 4; side++) // a hedge right in the wall, so that everybody sees where it is
            for (var along = -_plan.Half; along < _plan.Half; along += Next(1.4f, 2.8f))
            {
                var at = Quaternion.Euler(0, side * 90, 0) * new Vector3(along, 0, _plan.Half - Next(1.2f, 3.4f));
                if (ToRiver(at.x, at.z) < _plan.RiverEdge - 4 || ToRoadOut(at.x, at.z) < 11) continue;
                Put("Shrub_" + "ABC"[_random.Next(3)], at.x, at.z, Felt(at.x, at.z) - .05f, Next(1.1f, 2.1f));
            }
            for (int i = 0, trees = 0; i < 60000 && trees < most; i++)
            {
                float px = Next(-1, 1), pz = Next(-1, 1);
                px = Mathf.Sign(px) * Mathf.Pow(Mathf.Abs(px), 1.3f) * 2100;
                pz = Mathf.Sign(pz) * Mathf.Pow(Mathf.Abs(pz), 1.3f) * 2100;
                if (Outside(px, pz) < 60 || Wood(px, pz) < .5f) continue;
                Tree(px, pz, 1.25f);
                trees++;
            }
        }

        /// <summary>Grown-up trees in the woods of the map; the trunks stay as thick for the vehicles as they were.</summary>
        void Tall()
        {
            foreach (var bush in _map.World.GetComponentsInChildren<LODGroup>().Where(g => g.name.StartsWith("Shrub"))) // whoever hides in them must be hidden at any distance and picture level
                bush.SetLODs(new[] { new LOD(.0012f, bush.GetComponentsInChildren<Renderer>()) });
            const float taller = 1.75f;
            foreach (var trunk in _map.World.GetComponentsInChildren<CapsuleCollider>()) // only the trunk stays there, the tree is drawn with the others
            {
                var name = PrefabUtility.GetCorrespondingObjectFromSource(trunk.gameObject).name;
                if (!_plants.TryGetValue(name, out var list)) _plants[name] = list = new List<Woods.Plant>();
                list.Add(new Woods.Plant { Place = trunk.transform.position, Turn = trunk.transform.rotation, Scale = trunk.transform.localScale.x * taller });
                foreach (var part in trunk.GetComponentsInChildren<Renderer>()) part.enabled = false;
                trunk.GetComponent<LODGroup>().enabled = false;
            }
        }

        /// <summary>Ferns, stones and sticks inside the map. All of it lower than the wheels, so it hides nothing and stops nobody.</summary>
        void Undergrowth()
        {
            var h = _plan.Half - 6;
            foreach (var b in _plan.Forests)
                for (var i = 0; i < b.Width * b.Depth / 14; i++)
                {
                    var at = new Vector3(b.X, 0, b.Z) + Quaternion.Euler(0, b.Yaw, 0) * new Vector3(Next(-.5f, .5f) * b.Width, 0, Next(-.5f, .5f) * b.Depth);
                    Put(_random.Next(2) == 0 ? "Fern_A" : "Fern_B", at.x, at.z, Felt(at.x, at.z) - .02f, Next(.45f, .85f), true);
                }
            foreach (var road in _map.Roads)
                for (var s = 0; s < road.Length - 1; s++)
                    for (var d = 0f; d < (road[s + 1] - road[s]).magnitude; d += Next(4, 11))
                    {
                        var way = (road[s + 1] - road[s]).normalized;
                        var at = road[s] + way * d + new Vector2(-way.y, way.x) * (Next(3, 7) * (_random.Next(2) * 2 - 1));
                        if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) < h && ToRiver(at.x, at.y) > _plan.RiverEdge) Put("Rock_" + "ABCD"[_random.Next(4)], at.x, at.y, Felt(at.x, at.y) - .05f, Next(.1f, .3f), true);
                    }
            if (_plan.River == null) return;
            for (var x = -2000f; x < 2000; x += Next(1.5f, 5)) // the banks are too steep for vehicles
            {
                var side = _random.Next(2) * 2 - 1;
                var z = _plan.River(x) + side * Next(_plan.RiverEdge - 5.5f, _plan.RiverEdge - .5f);
                var y = Mathf.Abs(x) < _plan.Half - 1 ? Felt(x, z) : Far(x, z);
                if (Mathf.Abs(x) < h + 6 && _map.ToRoad(new Vector2(x, z)) < 14 || y < _plan.WaterLevel - .3f) continue;
                if (_random.Next(3) == 0) Put("Rock_" + "ABCD"[_random.Next(4)], x, z, y - .15f, Next(.2f, .7f), true);
                else Put("Shrub_" + "ABC"[_random.Next(3)], x, z, y - .05f, Next(.5f, .95f));
            }
        }

        void Plant()
        {
            var woods = new GameObject("Woods").AddComponent<Woods>();
            woods.transform.SetParent(_look, false);
            Woods.Level Level(string model, string ending, float distance)
            {
                var filter = MapKit.Load<GameObject>($"{Art}Models/{model}.fbx").GetComponentsInChildren<MeshFilter>(true).OrderBy(f => f.name).First(f => f.name.EndsWith(ending));
                return new Woods.Level { Distance = distance, Mesh = filter.sharedMesh, Materials = filter.GetComponent<MeshRenderer>().sharedMaterials };
            }
            woods.Kinds = _plants.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p =>
            {
                var tree = p.Key.StartsWith("Fir") || p.Key.StartsWith("Broad");
                var far = p.Key.StartsWith("Fern") ? 70 : p.Key.StartsWith("Rock") ? 160 : 420;
                return new Woods.Kind
                {
                    Name = p.Key, Shadows = tree || p.Key.StartsWith("Shrub"), Plants = p.Value.ToArray(),
                    Levels = tree ? new[] { Level(p.Key, "LOD0", 55), Level(p.Key, "LOD1", 160), Level(p.Key, "LOD2", 2600) } : new[] { Level(p.Key, "", far) }
                };
            }).ToArray();
        }

        // --- river, banks and buildings ----------------------------------------------------
        void Water()
        {
            const float reach = 2300, step = 8;
            var points = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            for (var x = -reach; x <= reach; x += step)
            {
                var z = _plan.River(x);
                for (var side = -1; side <= 1; side += 2)
                {
                    points.Add(new Vector3(x, _plan.WaterLevel, z + side * (_plan.RiverEdge + 1)));
                    uv.Add(new Vector2(x, side * (_plan.RiverEdge + 1)));
                }
                var i = points.Count - 4;
                if (i >= 0) triangles.AddRange(new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 });
            }
            var mesh = new Mesh { name = "Water", vertices = points.ToArray(), uv = uv.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Show("Water", mesh, Shaded("River", "Tank Destroyer/River"), _look).shadowCastingMode = ShadowCastingMode.Off;
        }

        static Material Shaded(string name, string shader)
        {
            var path = $"{Art}Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
            return m;
        }

        MeshRenderer Show(string name, Mesh mesh, Material material, Transform parent)
        {
            AssetDatabase.AddObjectToAsset(mesh, $"{Folder}{_name}-Land.asset");
            var go = new GameObject(name) { isStatic = true };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return r;
        }

        static readonly Color[] Walls = { new(.86f, .82f, .74f), new(.8f, .68f, .5f), new(.7f, .7f, .68f), new(.78f, .62f, .52f) };

        /// <summary>Every house in one of a few colours of plaster.</summary>
        static void Plaster(GameObject house, int kind)
        {
            var original = MapKit.Load<Material>(Art + "Materials/Concrete.mat");
            var path = $"{Art}Materials/Wall_{kind}.mat";
            var paint = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!paint) AssetDatabase.CreateAsset(paint = new Material(original), path);
            else paint.CopyPropertiesFromMaterial(original);
            paint.SetColor("_BaseColor", Walls[kind]);
            paint.mainTextureScale = Vector2.one * .62f;
            EditorUtility.SetDirty(paint);
            foreach (var r in house.GetComponentsInChildren<Renderer>()) r.sharedMaterials = r.sharedMaterials.Select(m => m.name == "Concrete" ? paint : m).ToArray();
        }

        /// <summary>Light enough to have no simpler versions.</summary>
        GameObject Model(string model, Transform at, float gone)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(MapKit.Load<GameObject>($"{Art}Models/{model}.fbx"), _look);
            go.transform.SetPositionAndRotation(at.position, at.rotation);
            foreach (var part in go.GetComponentsInChildren<Transform>()) part.gameObject.isStatic = true;
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(gone, go.GetComponentsInChildren<Renderer>()) });
            group.RecalculateBounds();
            return go;
        }

        void Buildings()
        {
            var hit = 0;
            foreach (var box in _map.World.GetComponentsInChildren<BoxCollider>())
            {
                var shape = box.transform;
                if (shape.name.StartsWith("House"))
                {
                    var floor = shape.position - Vector3.up * (shape.lossyScale.y / 2 - .6f);
                    var tall = Mathf.RoundToInt(shape.lossyScale.y);
                    var broken = hit++ % 4 == 1 || hit % 7 == 0;
                    var house = Model($"House_{tall}{(broken ? "_Hit" : "")}", shape, .004f);
                    house.transform.position = floor;
                    Plaster(house, _random.Next(Walls.Length));
                    if (hit % 2 == 0) house.transform.rotation *= Quaternion.Euler(0, 180, 0);
                    Roofed(box, shape.lossyScale, floor);
                }
                else if (shape.name == "Bank") Model("Barrier", shape, .004f);
                else if (shape.name == "Bridge") Model("Bridge", shape, .002f).transform.position = shape.position + Vector3.up * .37f;
            }
        }

        /// <summary>Roads out of the map are closed by a barrier standing in the invisible wall.</summary>
        void RoadBlocks()
        {
            foreach (var road in _map.Roads)
                foreach (var end in new[] { road[0], road[^1] })
                {
                    var across = Mathf.Abs(end.x) > Mathf.Abs(end.y);
                    if (Mathf.Max(Mathf.Abs(end.x), Mathf.Abs(end.y)) < _plan.Half - 12) continue;
                    var at = across ? new Vector3(Mathf.Sign(end.x) * (_plan.Half - 2.4f), 0, end.y) : new Vector3(end.x, 0, Mathf.Sign(end.y) * (_plan.Half - 2.4f));
                    var place = new GameObject("Block").transform;
                    place.SetPositionAndRotation(new Vector3(at.x, Felt(at.x, at.z) + .75f, at.z), Quaternion.Euler(0, across ? 90 : 0, 0));
                    Model("Barrier", place, .003f).name = "RoadBlock";
                    Object.DestroyImmediate(place.gameObject);
                }
        }

        /// <summary>Shells should not explode in the air above the eaves: the box gets the slopes of the roof.</summary>
        void Roofed(BoxCollider box, Vector3 size, Vector3 floor)
        {
            const float slope = 1.72f;
            float x = size.x / 2, z = size.z / 2, top = size.y - .6f, eaves = top - slope + .1f;
            var points = new[]
            {
                new Vector3(-x, -.6f, -z), new Vector3(x, -.6f, -z), new Vector3(x, -.6f, z), new Vector3(-x, -.6f, z), new Vector3(-x, eaves, -z), new Vector3(x, eaves, -z), new Vector3(x, eaves, z), new Vector3(-x, eaves, z),
                new Vector3(0, top, -z), new Vector3(0, top, z)
            };
            var mesh = new Mesh { name = "HouseShape", vertices = points.Select(p => box.transform.InverseTransformPoint(floor + box.transform.rotation * p)).ToArray() };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 4, 1, 1, 4, 5, 1, 5, 2, 2, 5, 6, 2, 6, 3, 3, 6, 7, 3, 7, 0, 0, 7, 4, 4, 8, 5, 5, 8, 9, 5, 9, 6, 6, 9, 7, 7, 9, 8, 7, 8, 4 };
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, $"{Folder}{_name}-Land.asset");
            var go = box.gameObject;
            Object.DestroyImmediate(box);
            var shape = go.AddComponent<MeshCollider>();
            shape.convex = true;
            shape.sharedMesh = mesh;
        }

        /// <summary>The bank the shells hit, only smoother and rough on the surface.</summary>
        void Banks()
        {
            const int across = 12;
            const float step = .5f, off = .07f;
            var earth = MapKit.Load<Material>(Art + "Materials/DryMud.mat");
            foreach (var bank in _map.World.GetComponentsInChildren<LowCover>())
            {
                var solid = bank.GetComponent<MeshCollider>();
                bank.GetComponent<MeshRenderer>().enabled = false;
                var steps = Mathf.RoundToInt((bank.Length + 2.4f) / step);
                var points = new List<Vector3>();
                var uv = new List<Vector2>();
                var triangles = new List<int>();
                for (var i = 0; i <= steps; i++)
                for (var k = 0; k <= across; k++)
                {
                    float along = -bank.Length / 2 - 1.2f + i * step, side = Mathf.Lerp(-1.75f, 1.75f, k / (float)across);
                    var place = bank.transform.TransformPoint(along, 0, side);
                    var ground = Near(place.x, place.z);
                    var y = solid.Raycast(new Ray(new Vector3(place.x, place.y + 20, place.z), Vector3.down), out var hit, 60) ? Mathf.Max(hit.point.y, ground - .1f) : ground - .1f;
                    if (y > ground) y += (Noise(place.x, place.z, .8f, 4) - .5f) * 2 * off + (Noise(place.x, place.z, .25f, 14) - .5f) * .05f;
                    points.Add(new Vector3(place.x, y, place.z));
                    uv.Add(new Vector2(along, side * 1.35f) / 2.4f);
                    if (i == 0 || k == 0) continue;
                    int d = points.Count - 1, c = d - 1, b = d - across - 1, a = b - 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
                var mesh = new Mesh { name = "Bank", vertices = points.ToArray(), uv = uv.ToArray(), triangles = triangles.ToArray() };
                mesh.RecalculateNormals();
                if (mesh.normals[mesh.vertexCount / 2].y < 0) mesh.triangles = mesh.triangles.Reverse().ToArray();
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                Show("BankLook", mesh, earth, _look);
            }
        }

        // --- along the roads and in the village --------------------------------------------
        void Poles(int road)
        {
            const float apart = 46, aside = 7.5f;
            var line = _map.Roads[road];
            var wire = MapKit.Load<Material>(Art + "Materials/Steel.mat");
            var walked = apart / 2;
            Knockable last = null;
            var number = 0;
            for (var s = 0; s < line.Length - 1; s++)
            {
                var way = (line[s + 1] - line[s]).normalized;
                var length = (line[s + 1] - line[s]).magnitude;
                for (; walked < length; walked += apart)
                {
                    var at = line[s] + way * walked + new Vector2(-way.y, way.x) * aside;
                    if (Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.y)) > _plan.Half - 6 || ToRiver(at.x, at.y) < _plan.RiverEdge + 4 || Occupied(at.x, at.y))
                    {
                        last = null;
                        continue;
                    }
                    var pole = Thing(number++ % 3 == 1 ? "Pole_B" : "Pole_A", at.x, at.y, Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 1, new Vector3(.3f, 7, .3f));
                    if (last && Vector3.Distance(last.transform.position, pole.transform.position) < apart * 1.4f)
                    {
                        var span = Wires(last.transform, pole.transform, wire);
                        last.Attached = last.Attached.Append(span).ToArray();
                        pole.Attached = pole.Attached.Append(span).ToArray();
                    }
                    last = pole;
                }
                walked -= length;
            }
        }

        bool Occupied(float x, float z) => Physics.CheckBox(_map.On(x, z, 2), new Vector3(1.2f, 1, 1.2f), Quaternion.identity, ~0, QueryTriggerInteraction.Collide) || InForest(x, z) > 0;

        /// <summary>Something that falls over when a vehicle touches it.</summary>
        Knockable Thing(string model, float x, float z, float yaw, float scale, Vector3 size)
        {
            var root = new GameObject(model).AddComponent<Knockable>();
            root.transform.SetParent(_look, false);
            root.transform.SetPositionAndRotation(new Vector3(x, Felt(x, z) - .05f, z), Quaternion.Euler(0, yaw, 0));
            var source = MapKit.Load<GameObject>($"{Art}Models/{(File.Exists($"{Art}Models/{model}.prefab") ? model + ".prefab" : model + ".fbx")}");
            var look = (GameObject)PrefabUtility.InstantiatePrefab(source, root.transform);
            look.transform.localScale *= scale;
            foreach (var c in look.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var touch = root.gameObject.AddComponent<BoxCollider>();
            touch.isTrigger = true;
            touch.size = size;
            touch.center = Vector3.up * (size.y / 2);
            return root;
        }

        GameObject Wires(Transform from, Transform to, Material material)
        {
            const int parts = 10;
            var points = new List<Vector3>();
            var triangles = new List<int>();
            foreach (var side in new[] { -.5f, .5f })
            {
                Vector3 a = from.TransformPoint(side, 7.05f, 0), b = to.TransformPoint(side, 7.05f, 0);
                foreach (var thick in new[] { Vector3.up * .012f, Vector3.Cross(Vector3.up, (b - a).normalized) * .012f })
                    for (var i = 0; i <= parts; i++)
                    {
                        var t = i / (float)parts;
                        var p = Vector3.Lerp(a, b, t) + Vector3.down * (4 * t * (1 - t) * .9f);
                        points.Add(p - thick);
                        points.Add(p + thick);
                        if (i == 0) continue;
                        var n = points.Count;
                        triangles.AddRange(new[] { n - 4, n - 3, n - 2, n - 2, n - 3, n - 1 });
                    }
            }
            var mesh = new Mesh { name = "Wires", vertices = points.ToArray(), triangles = triangles.ToArray() };
            mesh.normals = points.Select(_ => Vector3.up).ToArray();
            mesh.RecalculateBounds();
            var r = Show("Wires", mesh, material, _look);
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.gameObject.isStatic = false;
            return r.gameObject;
        }

        void Yards()
        {
            foreach (var house in _map.World.GetComponentsInChildren<MeshCollider>().Where(c => c.name.StartsWith("House")).ToArray())
            {
                var middle = house.transform.position;
                for (var i = 0; i < 4; i++)
                {
                    var side = _random.Next(2) * 2 - 1;
                    float x = middle.x + side * Next(6.5f, 7.2f), z = middle.z + Next(-6, 6);
                    if (Physics.CheckSphere(_map.On(x, z, 1.2f), .45f, ~0, QueryTriggerInteraction.Collide)) continue;
                    if (i == 0) Thing("Broadleaf_" + "AB"[_random.Next(2)], x + side * 1.2f, z, Next(0, 360), Next(.45f, .75f), new Vector3(.5f, 3, .5f));
                    else if (_random.Next(2) == 0) Thing("Barrel", x, z, Next(0, 360), 1, new Vector3(.6f, .9f, .6f));
                    else Thing("Crate", x, z, Next(-15, 15) + 90, Next(1, 1.5f), new Vector3(.7f, .5f, .9f));
                }
            }
        }

        // --- picture -----------------------------------------------------------------------
        /// <summary>The plain map with its contour lines is easy to read, so the navigator keeps it as a printed map.</summary>
        public void Picture()
        {
            const int part = 4096, parts = 2;
            var path = $"{Folder}{_name}-Map.jpg";
            var others = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().Where(o => o.activeSelf && o.transform != _map.World && !o.GetComponent<Light>()).ToArray();
            foreach (var other in others) other.SetActive(false); // vehicles do not belong on a map
            var camera = new GameObject("MapCamera").AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Dark;
            camera.farClipPlane = 400;
            camera.orthographicSize = _plan.Half / parts;
            camera.GetUniversalAdditionalCameraData().renderShadows = false;
            var target = new RenderTexture(part, part, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            var all = new Texture2D(part * parts, part * parts, TextureFormat.RGB24, false);
            for (var j = 0; j < parts; j++)
            for (var i = 0; i < parts; i++)
            {
                var step = 2 * _plan.Half / parts;
                camera.transform.SetPositionAndRotation(new Vector3(-_plan.Half + (i + .5f) * step, 140, -_plan.Half + (j + .5f) * step), Quaternion.Euler(90, 0, 0));
                camera.Render();
                RenderTexture.active = target;
                all.ReadPixels(new Rect(0, 0, part, part), i * part, j * part);
            }
            RenderTexture.active = null;
            foreach (var other in others) other.SetActive(true);
            for (var i = 0; i < part * parts; i++) // beyond the edge the last row is repeated
                foreach (var (x, y) in new[] { (i, 0), (i, 1), (i, part * parts - 1), (i, part * parts - 2), (0, i), (1, i), (part * parts - 1, i), (part * parts - 2, i) }) all.SetPixel(x, y, Dark);
            File.WriteAllBytes(path, all.EncodeToJPG(93));
            Object.DestroyImmediate(all);
            Object.DestroyImmediate(camera.gameObject);
            target.Release();
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = part * parts;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = true; // zoomed out it would flicker
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            var picture = new GameObject("MapPicture").AddComponent<MapPicture>();
            picture.Picture = MapKit.Load<Texture2D>(path);
            picture.Half = _plan.Half;
        }

        static readonly Color Dark = new(.12f, .13f, .12f);

        /// <summary>Late afternoon behind our left shoulder when looking north-east.</summary>
        public static void Light(float sunLongitude = 246, float elevation = 31)
        {
            const float painted = -38.2f; // where the sun is on the picture of the sky
            var sky = MapKit.Load<Material>(Art + "Materials/Sky.mat");
            sky.SetFloat("_Rotation", Mathf.Repeat(sunLongitude - painted, 360));
            EditorUtility.SetDirty(sky);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1, .91f, .78f);
            sun.intensity = 3;
            sun.shadows = LightShadows.Soft;
            float lon = sunLongitude * Mathf.Deg2Rad, lat = elevation * Mathf.Deg2Rad;
            sun.transform.rotation = Quaternion.LookRotation(-new Vector3(Mathf.Cos(lon) * Mathf.Cos(lat), Mathf.Sin(lat), Mathf.Sin(lon) * Mathf.Cos(lat)));
            RenderSettings.sun = sun;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientIntensity = 1;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(.62f, .65f, .68f);
            RenderSettings.fogDensity = .00075f;
            var volume = new GameObject("Picture").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = MapKit.Load<VolumeProfile>(Folder + "LookTest-Picture.asset");
        }

        /// <summary>Saves the scene with the light and reflections of its sky.</summary>
        public static void Save(UnityEngine.SceneManagement.Scene scene, string name)
        {
            var lighting = $"{Folder}{name}.lighting";
            AssetDatabase.DeleteAsset(lighting);
            var settings = new LightingSettings { bakedGI = false };
            AssetDatabase.CreateAsset(settings, lighting);
            Lightmapping.lightingSettings = settings;
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, $"{MapKit.Scenes}{name}.unity");
            Lightmapping.Bake();
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Everything. The plain map must be complete and lit by its own light, which goes away.</summary>
        public void Dress(params int[] roadsWithPoles)
        {
            Directory.CreateDirectory(Folder);
            Picture();
            foreach (var sun in Object.FindObjectsByType<Light>()) Object.DestroyImmediate(sun.gameObject);
            var big = _plan.Half > 500;
            var land = Ground("Land", 2 * _plan.Half, big ? 2049 : 1025, big ? 2048 : 1024, Near);
            Ground("Horizon", FarSize, big ? 1025 : 513, big ? 1024 : 512, Far);
            Grass(land);
            foreach (var r in _map.World.GetComponentsInChildren<MeshRenderer>())
                if (r.name is "Ground" or "Border" or "River" or "Bridge" or "Rail" or "Bank" || r.name.StartsWith("House")) r.enabled = false;
            if (_plan.River != null) Water();
            Buildings();
            RoadBlocks();
            Banks();
            Physics.SyncTransforms();
            foreach (var road in roadsWithPoles) Poles(road);
            Yards();
            Tall();
            Trees(5200);
            Undergrowth();
            Plant();
            Light();
        }
    }
}
