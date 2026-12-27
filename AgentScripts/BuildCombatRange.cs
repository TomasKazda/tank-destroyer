using System.IO;
using System.Linq;
using TankDestroyer.Core;
using TankDestroyer.Game;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Builds the armor presets and Scenes/CombatRange.unity from scratch. Safe to run again, it overwrites both.</summary>
public static class BuildCombatRange
{
    const string ScenePath = "Assets/Game/Scenes/CombatRange.unity", Prefabs = "Assets/Game/Prefabs/", Builds = "Assets/Game/Data/Builds/", Nature = "Assets/Art/Environment/Models/";
    const float Half = 450, Cell = 5;

    // centre x, z, radius, height
    static readonly Vector4[] Hills = { new(-150, -130, 120, 15), new(180, -30, 130, 17), new(-40, 250, 100, 9) };

    static float Height(float x, float z)
    {
        var y = Mathf.PerlinNoise(x * .012f + 50, z * .012f + 50) * 1.2f;
        foreach (var hill in Hills)
        {
            var d = Mathf.Clamp01(new Vector2(x - hill.x, z - hill.y).magnitude / hill.z);
            y += hill.w * (.5f + .5f * Mathf.Cos(d * Mathf.PI));
        }
        return y;
    }

    static Vector3 On(float x, float z, float lift = 0) => new(x, Height(x, z) + lift, z);

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        return asset ? asset : throw new System.Exception(path + " is missing");
    }

    static BuildPreset Preset(string name, string text, int level, ArmorMaterial material, int fronts, int rest, System.Action<VehicleBuild> more = null)
    {
        var path = Builds + name + ".asset";
        var preset = AssetDatabase.LoadAssetAtPath<BuildPreset>(path);
        if (!preset) AssetDatabase.CreateAsset(preset = ScriptableObject.CreateInstance<BuildPreset>(), path);
        preset.TextKey = text;
        preset.Level = level;
        preset.Build = new VehicleBuild { Material = material };
        for (var i = 0; i < CombatRules.Zones; i++) preset.Build.Thickness[i] = (ArmorZone)i is ArmorZone.HullFront or ArmorZone.TurretFront ? fronts : rest;
        more?.Invoke(preset.Build);
        EditorUtility.SetDirty(preset);
        return preset;
    }

    static Mesh Field()
    {
        var n = Mathf.RoundToInt(2 * Half / Cell) + 1;
        var mesh = new Mesh { name = "CombatRangeGround", indexFormat = IndexFormat.UInt32 };
        mesh.vertices = Enumerable.Range(0, n * n).Select(i => On(i % n * Cell - Half, i / n * Cell - Half)).ToArray();
        mesh.uv = mesh.vertices.Select(v => new Vector2(v.x / (2 * Half) + .5f, v.z / (2 * Half) + .5f)).ToArray();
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
        const string path = "Assets/Game/Scenes/CombatRange-Ground.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // x, z, width, depth, yaw
    static readonly float[][] Belts = { new[] { -100f, -290, 70, 14, 10 }, new[] { 110f, -240, 80, 14, -15 }, new[] { -230f, 170, 80, 16, 60 }, new[] { 130f, 320, 90, 16, 0 }, new[] { 300f, 60, 70, 16, 80 }, new[] { 0f, 130, 60, 12, 0 } };

    static bool InBelt(float x, float z)
    {
        foreach (var b in Belts)
        {
            var local = Quaternion.Euler(0, -b[4], 0) * new Vector3(x - b[0], 0, z - b[1]);
            if (Mathf.Abs(local.x) < b[2] / 2 && Mathf.Abs(local.z) < b[3] / 2) return true;
        }
        return false;
    }

    // dirt roads: start - village - back rows
    static readonly Vector2[][] Roads =
    {
        new Vector2[] { new(0, -440), new(0, -300), new(-10, -120), new(-6, 0), new(-6, 95), new(-30, 190), new(-40, 440) },
        new Vector2[] { new(-440, 40), new(-250, 60), new(-120, 40), new(-6, 62), new(110, 62), new(230, 150), new(440, 170) }
    };

    static float ToRoad(Vector2 p)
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

    /// <summary>Grass shaded by height, contour lines every 3 m and dirt roads, so the map can be read.</summary>
    static Material GroundPaint()
    {
        const int size = 2048;
        const string picture = "Assets/Game/Scenes/CombatRange-Ground.png", path = "Assets/Game/Prefabs/M_CombatGround.mat";
        var pixels = new Color[size * size];
        for (var i = 0; i < pixels.Length; i++)
        {
            float x = (i % size + .5f) / size * 2 * Half - Half, z = (i / size + .5f) / size * 2 * Half - Half;
            var y = Height(x, z);
            var patch = Mathf.PerlinNoise(x * .05f + 9, z * .05f + 9) * .5f + Mathf.PerlinNoise(x * .4f + 9, z * .4f + 9) * .5f;
            var color = Color.Lerp(new Color(.27f, .32f, .17f), new Color(.52f, .5f, .3f), Mathf.Clamp01(y / 18) * .75f + (patch - .5f) * .35f);
            var slope = (Height(x + 1, z) - Height(x - 1, z) + Height(x, z + 1) - Height(x, z - 1)) / 4;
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

        var paint = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!paint) AssetDatabase.CreateAsset(paint = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
        paint.SetTexture("_BaseMap", Load<Texture2D>(picture));
        paint.SetFloat("_Smoothness", .05f);
        EditorUtility.SetDirty(paint);
        return paint;
    }

    static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, float yaw = 0)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(center, Quaternion.Euler(0, yaw, 0));
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        go.isStatic = true;
        return go;
    }

    /// <summary>A strip of shrubs that hides whoever stands in it.</summary>
    static void Bushes(Transform parent, float x, float z, float width, float depth, float yaw, System.Random random)
    {
        var belt = new GameObject("Bushes").transform;
        belt.SetParent(parent, false);
        belt.SetPositionAndRotation(On(x, z, 2), Quaternion.Euler(0, yaw, 0));
        var cover = new GameObject("Cover").AddComponent<Foliage>().transform;
        cover.SetParent(belt, false);
        cover.localScale = new Vector3(width, 12, depth);
        var shrubs = new[] { "Shrub_A", "Shrub_B", "Shrub_C" }.Select(n => Load<GameObject>($"{Nature}{n}.prefab")).ToArray();
        for (var i = 0; i < width * depth / 14; i++)
        {
            var at = belt.TransformPoint(((float)random.NextDouble() - .5f) * width, 0, ((float)random.NextDouble() - .5f) * depth);
            var shrub = (GameObject)PrefabUtility.InstantiatePrefab(shrubs[random.Next(3)], belt);
            shrub.transform.SetPositionAndRotation(On(at.x, at.z, -.1f), Quaternion.Euler(0, random.Next(360), 0));
            shrub.transform.localScale = Vector3.one * (2.6f + 1.2f * (float)random.NextDouble());
            foreach (var c in shrub.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        }
    }

    static EnemyVehicle Enemy(string prefab, params Vector2[] path)
    {
        var enemy = ((GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>($"{Prefabs}{prefab}.prefab"))).GetComponent<EnemyVehicle>();
        enemy.transform.SetPositionAndRotation(On(path[0].x, path[0].y, .1f), Quaternion.Euler(0, 180, 0));
        enemy.Path = path.Select(p => On(p.x, p.y)).ToArray();
        PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
        return enemy;
    }

    public static string Run()
    {
        Directory.CreateDirectory(Builds);
        AssetDatabase.Refresh();
        void Era(VehicleBuild b, params ArmorZone[] zones) { foreach (var z in zones) b.Era[(int)z] = true; }
        var presets = new[]
        {
            Preset("1_Basic", "build.basic", 1, ArmorMaterial.Steel, 1, 1),
            Preset("2_Alloy", "build.alloy", 3, ArmorMaterial.Alloy, 3, 3),
            Preset("3_Steel", "build.steel", 3, ArmorMaterial.Steel, 3, 2),
            Preset("4_Composite", "build.composite", 3, ArmorMaterial.Composite, 2, 1),
            Preset("5_SteelEra", "build.steel_era", 2, ArmorMaterial.Steel, 1, 1, b =>
            {
                Era(b, ArmorZone.HullFront, ArmorZone.HullLeft, ArmorZone.HullRight);
                b.Slats[(int)ArmorZone.TurretRear] = true;
            }),
            Preset("6_CompositeAps", "build.composite_aps", 4, ArmorMaterial.Composite, 2, 1, b => b.Aps = b.Camouflage = true)
        };

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Material grass = GroundPaint(), dirt = Load<Material>(Prefabs + "M_Dirt.mat"), wall = Load<Material>(Prefabs + "M_Wall.mat");
        var random = new System.Random(5);
        var world = new GameObject("World").transform;

        var ground = new GameObject("Ground") { isStatic = true };
        ground.transform.SetParent(world, false);
        var field = Field();
        ground.AddComponent<MeshFilter>().sharedMesh = field;
        ground.AddComponent<MeshRenderer>().sharedMaterial = grass;
        ground.AddComponent<MeshCollider>().sharedMesh = field;
        for (var side = -1; side <= 1; side += 2)
        {
            Box("Border", world, new Vector3(side * (Half - 2), 2, 0), new Vector3(4, 9, 2 * Half), dirt);
            Box("Border", world, new Vector3(0, 2, side * (Half - 2)), new Vector3(2 * Half, 9, 4), dirt);
        }

        for (var x = 0; x < 4; x++) // a village in the middle, streets 14 m wide
        for (var z = 0; z < 3; z++)
        {
            float px = -20 + x * 28, pz = 20 + z * 28, height = 5 + random.Next(3);
            Box($"House_{x}_{z}", world, On(px, pz, height / 2 - .6f), new Vector3(12, height, 14), wall);
        }
        foreach (var (x, z, yaw) in new[] { (-260f, 20f, 20f), (-330, 120, -15), (120, 200, 5), (250, 170, 80), (-90, 130, 30), (60, -170, 12), (-20, -230, -8), (330, -160, 40) })
            Box("Bank", world, On(x, z, .8f), new Vector3(26, 3.2f, 3), dirt, yaw); // cover for a hull

        foreach (var b in Belts) Bushes(world, b[0], b[1], b[2], b[3], b[4], random);

        var launcher = Enemy("EnemyLauncher", new Vector2(150, 316)); // its banks belong to the navigation
        launcher.Path = System.Array.Empty<Vector3>();
        launcher.transform.position = On(150, 316);

        var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        const string navPath = "Assets/Game/Scenes/CombatRange-NavMesh.asset";
        AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surface.navMeshData, navPath);

        Enemy("EnemyTank", new Vector2(-250, 90), new Vector2(-120, 60), new Vector2(-150, 210), new Vector2(-290, 230));
        Enemy("EnemyTank", new Vector2(230, 210), new Vector2(330, 90), new Vector2(200, 110));
        Enemy("EnemyScout", new Vector2(-60, 160), new Vector2(100, 160), new Vector2(120, 260), new Vector2(-60, 300));
        Enemy("EnemyMissileCarrier", new Vector2(30, 350), new Vector2(-120, 340));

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

        var tank = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Prefabs + "PlayerTankDetailed.prefab"));
        tank.name = "PlayerTank";
        tank.transform.position = On(0, -390, .05f);
        var setup = new GameObject("Battle").AddComponent<BattleSetup>();
        setup.Presets = presets;
        setup.Player = tank.GetComponent<VehicleHealth>();

        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.gameObject.AddComponent<AudioListener>();
        camera.farClipPlane = 2500;
        camera.gameObject.AddComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.transform.position = On(-8, -402, 5);

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        return $"{ScenePath} saved, " + string.Join(", ", presets.Select(p => $"{p.name} {p.Build.LoadKg(setup.Player.Rules) / 1000:0.0} t"));
    }
}
