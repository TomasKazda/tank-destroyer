using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TankDestroyer.Game;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace TankDestroyer.Editor
{
    /// <summary>
    /// Pieces the rough maps are built from: ground with contour lines and roads, bushes that hide, borders,
    /// light and camera. Give it the shape of the land first.
    /// </summary>
    public sealed class MapKit
    {
        /// <summary>A strip of bushes or trees that hides whoever stands in it.</summary>
        public struct Belt { public float X, Z, Width, Depth, Yaw; }

        const float Cell = 5;
        public const string Prefabs = "Assets/Game/Prefabs/", Scenes = "Assets/Game/Scenes/", Nature = "Assets/Art/Environment/Models/";

        readonly string _name;
        readonly float _half;
        readonly Func<float, float, float> _height;
        public readonly Random Random = new(5);
        public readonly List<Belt> Belts = new();
        public readonly List<Vector2[]> Roads = new();
        public Transform World { get; }

        public MapKit(string name, float half, Func<float, float, float> height)
        {
            _name = name;
            _half = half;
            _height = height;
            World = new GameObject("World").transform;
        }

        /// <summary>Round hills: x, z, radius, height.</summary>
        public static float Hills(float x, float z, Vector4[] hills)
        {
            var y = 0f;
            foreach (var hill in hills)
            {
                var d = Mathf.Clamp01(new Vector2(x - hill.x, z - hill.y).magnitude / hill.z);
                y += hill.w * (.5f + .5f * Mathf.Cos(d * Mathf.PI));
            }
            return y;
        }

        public Vector3 On(float x, float z, float lift = 0) => new(x, _height(x, z) + lift, z);

        public static T Load<T>(string path) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            return asset ? asset : throw new Exception(path + " is missing");
        }

        /// <summary>Existing asset, or a new one of that type.</summary>
        public static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!asset) AssetDatabase.CreateAsset(asset = ScriptableObject.CreateInstance<T>(), path);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static Material Paint(string name, Color color, float smoothness = .05f)
        {
            var path = $"{Prefabs}{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(m);
            return m;
        }

        public GameObject Box(string name, Vector3 center, Vector3 size, Material material, float yaw = 0)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(World, false);
            go.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = material;
            go.isStatic = true;
            return go;
        }

        /// <summary>
        /// Earth bank along the local x axis, as high as covers a hull (1.5 m) and lets the gun (2 m) shoot over it. Follows the
        /// ground, its sides are too steep for a tank.
        /// </summary>
        /// <param name="x">Where the tank stands; the bank is in front of it.</param>
        /// <param name="yaw">Where the tank looks.</param>
        public void LowBank(float x, float z, float yaw, Material material, float length = 26)
        {
            const float ahead = 5, height = 1.4f, crest = .5f, foot = 1.4f, step = 2, deep = .6f;
            var turn = Quaternion.Euler(0, yaw, 0);
            var at = new Vector3(x, 0, z) + turn * Vector3.forward * ahead;
            var bank = new GameObject("LowBank") { isStatic = true };
            bank.transform.SetParent(World, false);
            bank.transform.SetPositionAndRotation(On(at.x, at.z), turn);
            bank.AddComponent<LowCover>().Length = length;

            var steps = Mathf.RoundToInt(length / step);
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (var i = 0; i <= steps; i++)
            {
                var along = -length / 2 + i * step;
                var end = i == 0 || i == steps; // rounded off
                foreach (var (across, up) in new[] { (-foot, -deep), (-crest, end ? 0 : height), (crest, end ? 0 : height), (foot, -deep) })
                {
                    var world = bank.transform.position + turn * new Vector3(along, 0, across);
                    world.y = _height(world.x, world.z) + up;
                    vertices.Add(bank.transform.InverseTransformPoint(world));
                }
                if (i == 0) continue;
                for (var k = 0; k < 3; k++)
                {
                    int b = i * 4 + k, a = b - 4;
                    triangles.AddRange(new[] { a, a + 1, b, b, a + 1, b + 1 });
                }
            }
            var mesh = new Mesh { name = "LowBank" };
            mesh.vertices = triangles.Select(t => vertices[t]).ToArray(); // no shared corners, the edges stay sharp
            mesh.triangles = Enumerable.Range(0, triangles.Count).ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.AddObjectToAsset(mesh, $"{Scenes}{_name}-Ground.asset");
            bank.AddComponent<MeshFilter>().sharedMesh = mesh;
            bank.AddComponent<MeshRenderer>().sharedMaterial = material;
            bank.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>Ground mesh, its paint and the bank around the edge. Belts and roads have to be known by now.</summary>
        public void Ground(Material border)
        {
            var mesh = Field();
            var ground = new GameObject("Ground") { isStatic = true };
            ground.transform.SetParent(World, false);
            ground.AddComponent<MeshFilter>().sharedMesh = mesh;
            ground.AddComponent<MeshRenderer>().sharedMaterial = GroundPaint();
            ground.AddComponent<MeshCollider>().sharedMesh = mesh;
            for (var side = -1; side <= 1; side += 2)
            {
                Box("Border", new Vector3(side * (_half - 2), 2, 0), new Vector3(4, 9, 2 * _half), border);
                Box("Border", new Vector3(0, 2, side * (_half - 2)), new Vector3(2 * _half, 9, 4), border);
            }
        }

        Mesh Field()
        {
            var n = Mathf.RoundToInt(2 * _half / Cell) + 1;
            var mesh = new Mesh { name = _name + "Ground", indexFormat = IndexFormat.UInt32 };
            mesh.vertices = Enumerable.Range(0, n * n).Select(i => On(i % n * Cell - _half, i / n * Cell - _half)).ToArray();
            mesh.uv = mesh.vertices.Select(v => new Vector2(v.x / (2 * _half) + .5f, v.z / (2 * _half) + .5f)).ToArray();
            var triangles = new int[(n - 1) * (n - 1) * 6];
            var t = 0;
            for (var z = 0; z < n - 1; z++)
            for (var x = 0; x < n - 1; x++)
            {
                var i = z * n + x;
                foreach (var corner in new[] { i, i + n, i + 1, i + 1, i + n, i + n + 1 }) triangles[t++] = corner;
            }
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var path = $"{Scenes}{_name}-Ground.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Grass shaded by height, contour lines every 3 m, belts and dirt roads, so the map can be read.</summary>
        Material GroundPaint()
        {
            const int size = 2048;
            string picture = $"{Scenes}{_name}-Ground.png", path = $"{Prefabs}M_{_name}Ground.mat";
            var pixels = new Color[size * size];
            for (var i = 0; i < pixels.Length; i++)
            {
                float x = (i % size + .5f) / size * 2 * _half - _half, z = (i / size + .5f) / size * 2 * _half - _half;
                var y = _height(x, z);
                var patch = Mathf.PerlinNoise(x * .05f + 90, z * .05f + 90) * .5f + Mathf.PerlinNoise(x * .4f + 900, z * .4f + 900) * .5f;
                var color = Color.Lerp(new Color(.27f, .32f, .17f), new Color(.52f, .5f, .3f), Mathf.Clamp01(y / 18) * .75f + (patch - .5f) * .35f);
                var slope = (_height(x + 1, z) - _height(x - 1, z) + _height(x, z + 1) - _height(x, z - 1)) / 4;
                var line = Mathf.Abs(Mathf.Repeat(y, 3) - 1.5f) > 1.5f - Mathf.Max(.02f, Mathf.Abs(slope) * .5f);
                if (line && y > 1.5f) color *= .8f;
                color = Color.Lerp(new Color(.5f, .42f, .3f), color, Mathf.Clamp01((ToRoad(new Vector2(x, z)) + patch * 1.5f - 3) / 1.5f));
                if (InBelt(x, z)) color = Color.Lerp(color, new Color(.13f, .2f, .09f), .75f);
                pixels[i] = color;
            }
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false);
            texture.SetPixels(pixels);
            File.WriteAllBytes(picture, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(picture);
            var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
            importer.maxTextureSize = size;
            importer.anisoLevel = 8;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            var paint = Paint($"M_{_name}Ground", Color.white);
            paint.SetTexture("_BaseMap", Load<Texture2D>(picture));
            return paint;
        }

        public bool InBelt(float x, float z)
        {
            foreach (var b in Belts)
            {
                var local = Quaternion.Euler(0, -b.Yaw, 0) * new Vector3(x - b.X, 0, z - b.Z);
                if (Mathf.Abs(local.x) < b.Width / 2 && Mathf.Abs(local.z) < b.Depth / 2) return true;
            }
            return false;
        }

        public float ToRoad(Vector2 p)
        {
            var best = float.MaxValue;
            foreach (var road in Roads)
                for (var i = 0; i < road.Length - 1; i++)
                {
                    var way = road[i + 1] - road[i];
                    var t = Mathf.Clamp01(Vector2.Dot(p - road[i], way) / way.sqrMagnitude);
                    best = Mathf.Min(best, (road[i] + way * t - p).magnitude);
                }
            return best;
        }

        /// <summary>Plants on every belt. Firs keep a lane of 14 m free along the middle.</summary>
        /// <param name="metresPerPlant">Square metres for one plant.</param>
        public void Plant(Belt b, string[] kinds, float metresPerPlant, float scale, float spread, bool solid)
        {
            var belt = new GameObject("Belt").transform;
            belt.SetParent(World, false);
            belt.SetPositionAndRotation(On(b.X, b.Z, 2), Quaternion.Euler(0, b.Yaw, 0));
            var cover = new GameObject("Cover").AddComponent<Foliage>().transform;
            cover.SetParent(belt, false);
            cover.localScale = new Vector3(b.Width, 30, b.Depth);
            var plants = kinds.Select(n => Load<GameObject>($"{Nature}{n}.prefab")).ToArray();
            for (var i = 0; i < b.Width * b.Depth / metresPerPlant; i++)
            {
                float x = ((float)Random.NextDouble() - .5f) * b.Width, z = ((float)Random.NextDouble() - .5f) * b.Depth;
                if (solid && Mathf.Abs(z) < 7) continue;
                var at = belt.TransformPoint(x, 0, z);
                var plant = (GameObject)PrefabUtility.InstantiatePrefab(plants[Random.Next(plants.Length)], belt);
                plant.transform.SetPositionAndRotation(On(at.x, at.z, -.1f), Quaternion.Euler(0, Random.Next(360), 0));
                plant.transform.localScale = Vector3.one * (scale + spread * (float)Random.NextDouble());
                if (!solid)
                    foreach (var c in plant.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            }
        }

        /// <summary>Only what stands in the scene by now is in the way.</summary>
        /// <param name="low">Solid things so low and thin that the coarse mesh would lead a way through them. They stand higher while it is made.</param>
        public void Navigation(params GameObject[] low)
        {
            var walls = low.Select(thing =>
            {
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetPositionAndRotation(thing.transform.position + Vector3.up * 1.5f, thing.transform.rotation);
                wall.transform.localScale = thing.transform.localScale + Vector3.up * 3;
                return wall;
            }).ToArray();
            var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
            foreach (var wall in walls) Object.DestroyImmediate(wall);
            var path = $"{Scenes}{_name}-NavMesh.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(surface.navMeshData, path);
        }

        public static void Light()
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.color = new Color(1f, .95f, .86f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(42, -35, 0);
            RenderSettings.sun = sun;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.68f, .74f, .8f);
            RenderSettings.fogStartDistance = 300;
            RenderSettings.fogEndDistance = 1600;
        }

        public static void Camera(Vector3 place)
        {
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.farClipPlane = 2500;
            camera.gameObject.AddComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            camera.transform.position = place;
        }

        public GameObject Player(float x, float z)
        {
            var tank = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Prefabs + "PlayerTankDetailed.prefab"));
            tank.name = "PlayerTank";
            tank.transform.position = On(x, z, .05f);
            return tank;
        }
    }
}
