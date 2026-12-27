using System.Collections.Generic;
using System.IO;
using System.Linq;
using TankDestroyer.Game;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

/// <summary>Builds Assets/Art/Scenes/LookTest.unity: 200 x 200 m of landscape with the detailed tank. Safe to run again.</summary>
public static class BuildLookTest
{
    const string Art = "Assets/Art/Environment/", Scenes = "Assets/Art/Scenes/";
    const float Size = 200, FarSize = 1800, Depth = 160, Base = -30;
    const float SkySunLongitude = -38.2f, SunLongitude = 4, SunElevation = 24; // where the sun is painted on the sky, and where we want it

    // --- shape of the land -----------------------------------------------------------------
    static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, x));
    static float Noise(float x, float z, float scale, float seed = 0) => Mathf.PerlinNoise(x / scale + 500 + seed, z / scale + 500 - seed);

    static float Land(float x, float z)
    {
        var away = Mathf.Sqrt(x * x + z * z);
        var h = (Noise(x, z, 70) - .5f) * 7 + (Noise(x, z, 22, 7) - .5f) * 1.4f;
        h += Smooth(28, 75, x * .55f + z * .85f) * (9 + 4 * Noise(x, z, 30, 3)); // hill behind the ruin
        h += Smooth(130, 800, away) * (Noise(x, z, 260, 11) * 95 - 12);
        return h;
    }

    static float RoadX(float z) => 11 * Mathf.Sin(z * .03f) + 3 * Mathf.Sin(z * .071f);
    static float RoadSlope(float z) => .33f * Mathf.Cos(z * .03f) + .213f * Mathf.Cos(z * .071f);
    /// <summary>Signed distance from the middle of the road.</summary>
    static float FromRoad(float x, float z) => (x - RoadX(z)) / Mathf.Sqrt(1 + RoadSlope(z) * RoadSlope(z));

    static float Rut(float d) => Mathf.Exp(-Mathf.Pow((Mathf.Abs(d) - 1.3f) / .26f, 2));

    static float Ground(float x, float z)
    {
        var h = Land(x, z) + (Noise(x, z, 3.1f, 21) - .5f) * .16f + (Noise(x, z, .9f, 5) - .5f) * .05f;
        var d = FromRoad(x, z);
        var road = Land(RoadX(z), z) - .12f + (Noise(x, z, 1.3f, 9) - .5f) * .06f;
        h = Mathf.Lerp(road, h, Smooth(2.1f, 5.5f, Mathf.Abs(d)));
        return h - Rut(d) * (.1f + .12f * Noise(x, z, 9, 31));
    }

    /// <summary>0 in the open, 1 deep in the forest.</summary>
    static float Forest(float x, float z)
    {
        var near = Smooth(-24, -34, x + (Noise(x, z, 17, 13) - .5f) * 22 - z * .12f);
        var hill = Smooth(60, 78, x * .55f + z * .85f + (Noise(x, z, 14, 17) - .5f) * 14);
        var far = Smooth(110, 135, Mathf.Sqrt(x * x + z * z)) * Smooth(.42f, .48f, Noise(x, z, 120, 41));
        return Mathf.Clamp01(Mathf.Max(near * Smooth(420, 300, -x), Mathf.Max(hill * Smooth(260, 190, z), far))) * Smooth(4, 7, Mathf.Abs(FromRoad(x, z)));
    }

    static Terrain MakeTerrain(string name, float size, int resolution, int splat, System.Func<float, float, float> height, TerrainLayer[] layers)
    {
        var path = $"{Scenes}{name}.asset";
        AssetDatabase.DeleteAsset(path);
        var data = new TerrainData { heightmapResolution = resolution, alphamapResolution = splat, baseMapResolution = 1024 };
        data.size = new Vector3(size, Depth, size);
        AssetDatabase.CreateAsset(data, path);
        data.terrainLayers = layers;

        var heights = new float[resolution, resolution];
        for (var j = 0; j < resolution; j++)
            for (var i = 0; i < resolution; i++)
                heights[j, i] = (height((i / (resolution - 1f) - .5f) * size, (j / (resolution - 1f) - .5f) * size) - Base) / Depth;
        data.SetHeights(0, 0, heights);

        var maps = new float[splat, splat, layers.Length]; // meadow, forest floor, track, mud
        for (var j = 0; j < splat; j++)
            for (var i = 0; i < splat; i++)
            {
                float x = ((i + .5f) / splat - .5f) * size, z = ((j + .5f) / splat - .5f) * size;
                var d = FromRoad(x, z);
                var worn = Smooth(3.4f, 1.6f, Mathf.Abs(d) + (Noise(x, z, 1.7f, 3) - .5f) * 2.4f);
                var middle = Smooth(.75f, .3f, Mathf.Abs(d) + (Noise(x, z, 1.1f, 8) - .5f) * .7f) * .75f; // grass between the ruts
                var forest = Smooth(.25f, .7f, Forest(x, z) + (Noise(x, z, 4, 19) - .5f) * .5f);
                var steep = Smooth(22, 32, data.GetSteepness((i + .5f) / splat, (j + .5f) / splat) + (Noise(x, z, 5, 2) - .5f) * 14);
                var bare = Smooth(.74f, .95f, Noise(x, z, 9, 51)) * .8f;
                var mud = Mathf.Max(Rut(d) * 1.2f, worn * Smooth(.55f, .7f, Noise(x, z, 7, 61)));
                var track = Mathf.Max(worn * (1 - middle), Mathf.Max(steep, bare * (1 - forest)));
                mud = Mathf.Clamp01(mud);
                track = Mathf.Clamp01(track) * (1 - mud);
                forest *= 1 - Mathf.Clamp01(mud + track);
                maps[j, i, 0] = Mathf.Clamp01(1 - mud - track - forest);
                maps[j, i, 1] = forest;
                maps[j, i, 2] = track;
                maps[j, i, 3] = mud;
            }
        data.SetAlphamaps(0, 0, maps);

        var terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
        terrain.name = name;
        terrain.transform.position = new Vector3(-size / 2, Base, -size / 2);
        terrain.materialTemplate = GroundMaterial();
        terrain.heightmapPixelError = 3;
        terrain.basemapDistance = 220;
        terrain.drawInstanced = true;
        terrain.shadowCastingMode = ShadowCastingMode.TwoSided;
        return terrain;
    }

    static Material GroundMaterial()
    {
        const string path = Art + "Materials/Ground.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")), path);
        m.enableInstancing = true;
        m.SetFloat("_EnableHeightBlend", 1);
        m.SetFloat("_HeightTransition", .25f);
        m.EnableKeyword("_TERRAIN_BLEND_HEIGHT");
        m.EnableKeyword("_MASKMAP");
        m.EnableKeyword("_NORMALMAP");
        return m;
    }

    static TerrainLayer Layer(string name, float tile, Color tint, float bump = 1)
    {
        var path = $"{Art}Materials/{name}.terrainlayer";
        var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
        if (!layer) AssetDatabase.CreateAsset(layer = new TerrainLayer(), path);
        layer.diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}Textures/{name}_BaseColor.jpg");
        layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}Textures/{name}_Normal.jpg");
        layer.maskMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}Textures/{name}_Mask.png");
        layer.normalScale = bump;
        layer.tileSize = Vector2.one * tile;
        layer.diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1);
        layer.maskMapRemapMin = new Vector4(0, .2f, 0, 0);
        layer.maskMapRemapMax = new Vector4(0, 1, 1, .4f);
        EditorUtility.SetDirty(layer);
        return layer;
    }

    // --- plants and stones -----------------------------------------------------------------
    static GameObject Prefab(string name, System.Action<GameObject> build)
    {
        var go = new GameObject(name);
        build(go);
        var saved = PrefabUtility.SaveAsPrefabAsset(go, $"{Art}Models/{name}.prefab");
        Object.DestroyImmediate(go);
        return saved;
    }

    static IEnumerable<MeshRenderer> Meshes(string model) =>
        AssetDatabase.LoadAssetAtPath<GameObject>($"{Art}Models/{model}.fbx").GetComponentsInChildren<MeshRenderer>(true);

    static MeshRenderer Copy(MeshRenderer source, GameObject to)
    {
        to.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
        var r = to.AddComponent<MeshRenderer>();
        r.sharedMaterials = source.sharedMaterials;
        return r;
    }

    static GameObject Fir(string letter) => Prefab("Fir_" + letter, root =>
    {
        var levels = Meshes("Fir_" + letter).OrderBy(r => r.name).Select(source =>
        {
            var child = new GameObject(source.name);
            child.transform.SetParent(root.transform, false);
            return Copy(source, child);
        }).ToArray();
        levels[2].shadowCastingMode = ShadowCastingMode.Off;
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.75f, new Renderer[] { levels[0] }), new LOD(.3f, new Renderer[] { levels[1] }), new LOD(.006f, new Renderer[] { levels[2] }) });
        group.RecalculateBounds();
        var trunk = root.AddComponent<CapsuleCollider>();
        trunk.radius = .12f;
        trunk.height = 4;
        trunk.center = Vector3.up * 2;
    });

    static GameObject Simple(string model, bool solid) => Prefab(model, root =>
    {
        var r = Copy(Meshes(model).OrderBy(m => m.name).First(), root);
        if (solid) root.AddComponent<MeshCollider>().sharedMesh = r.GetComponent<MeshFilter>().sharedMesh;
        else if (model.StartsWith("Grass")) r.shadowCastingMode = ShadowCastingMode.Off;
        if (solid || model.StartsWith("Grass")) return;
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.02f, new Renderer[] { r }) });
        group.RecalculateBounds();
    });

    static Transform Put(GameObject prefab, Transform parent, float x, float z, float scale, float sink = 0, bool lean = false, float? yaw = null)
    {
        var t = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, parent)).transform;
        t.localScale = Vector3.one * scale;
        t.position = new Vector3(x, Ground(x, z) - sink, z);
        t.rotation = Quaternion.Euler(0, yaw ?? Random.Range(0, 360f), 0);
        if (lean)
        {
            var normal = new Vector3(Land(x - 1, z) - Land(x + 1, z), 2, Land(x, z - 1) - Land(x, z + 1)).normalized;
            t.rotation = Quaternion.FromToRotation(Vector3.up, normal) * t.rotation;
        }
        return t;
    }

    static void Grass(TerrainData data, GameObject[] kinds)
    {
        const int cells = 512;
        data.SetDetailResolution(cells, 32);
        data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
        data.detailPrototypes = kinds.Select((k, i) => new DetailPrototype
        {
            prototype = k, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit,
            minWidth = .75f, maxWidth = 1.35f, minHeight = .7f, maxHeight = 1.4f, noiseSpread = .3f, alignToGround = .8f, density = 1
        }).ToArray();
        for (var k = 0; k < kinds.Length; k++)
        {
            var layer = new int[cells, cells];
            for (var j = 0; j < cells; j++)
                for (var i = 0; i < cells; i++)
                {
                    float x = ((i + .5f) / cells - .5f) * Size, z = ((j + .5f) / cells - .5f) * Size;
                    var d = Mathf.Abs(FromRoad(x, z));
                    var chance = Mathf.Lerp(.22f, .46f, Smooth(.35f, .7f, Noise(x, z, 8, 71 + k * 9)));
                    chance *= Smooth(1.9f, 3.6f, d + (Noise(x, z, 1.5f, 77) - .5f) * 1.6f) * (1 - .85f * Forest(x, z)) * (1 - .8f * Smooth(.74f, .95f, Noise(x, z, 9, 51)));
                    if (d < .4f) chance = .06f; // tufts between the ruts
                    if (data.GetSteepness((i + .5f) / cells, (j + .5f) / cells) > 30) chance *= .2f;
                    layer[j, i] = Random.value < chance ? 1 : 0;
                }
            data.SetDetailLayer(0, 0, k, layer);
        }
    }

    // --- light and picture -----------------------------------------------------------------
    static void Light()
    {
        const string path = Art + "Materials/Sky.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!sky) AssetDatabase.CreateAsset(sky = new Material(Shader.Find("Skybox/Panoramic")), path);
        sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Textures/Sky.exr"));
        sky.SetFloat("_Rotation", Mathf.Repeat(SunLongitude - SkySunLongitude, 360));
        sky.SetFloat("_Exposure", 1);
        EditorUtility.SetDirty(sky);

        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1, .9f, .76f);
        sun.intensity = 3.2f;
        sun.shadows = LightShadows.Soft;
        float lon = SunLongitude * Mathf.Deg2Rad, lat = SunElevation * Mathf.Deg2Rad;
        sun.transform.rotation = Quaternion.LookRotation(-new Vector3(Mathf.Cos(lon) * Mathf.Cos(lat), Mathf.Sin(lat), Mathf.Sin(lon) * Mathf.Cos(lat)));
        RenderSettings.sun = sun;
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientIntensity = 1;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.62f, .63f, .64f);
        RenderSettings.fogDensity = .0011f;

        const string profilePath = Scenes + "LookTest-Picture.asset";
        AssetDatabase.DeleteAsset(profilePath);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, profilePath);
        T Effect<T>() where T : VolumeComponent
        {
            var effect = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(effect, profile);
            return effect;
        }
        Effect<Tonemapping>().mode.value = TonemappingMode.ACES;
        var color = Effect<ColorAdjustments>();
        color.postExposure.value = .25f;
        color.contrast.value = 4;
        color.saturation.value = -8;
        var bloom = Effect<Bloom>();
        bloom.threshold.value = 1.1f;
        bloom.intensity.value = .18f;
        bloom.scatter.value = .6f;
        Effect<Vignette>().intensity.value = .2f;
        var volume = new GameObject("Picture").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    public static string Run()
    {
        Directory.CreateDirectory(Scenes);
        Random.InitState(5);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var layers = new[] { Layer("Meadow", 2.6f, new Color(.58f, .8f, .46f)), Layer("ForestFloor", 2.8f, new Color(.5f, .54f, .36f)), Layer("Track", 3.1f, new Color(.92f, .86f, .78f)), Layer("Mud", 2.3f, new Color(.8f, .72f, .62f)) };
        var near = MakeTerrain("LookTest-Near", Size, 1025, 1024, Ground, layers);
        // the wide land dips under the detailed square in the middle
        MakeTerrain("LookTest-Far", FarSize, 1025, 512, (x, z) => Land(x, z) - Smooth(Size / 2, Size / 2 - 6, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))) * 3 - .02f, layers);
        var kinds = new[] { "Grass_A", "Grass_B", "Grass_C" };
        Grass(near.terrainData, kinds.Select(n => Simple(n, false)).ToArray());
        near.drawTreesAndFoliage = false;
        var field = near.gameObject.AddComponent<GrassField>();
        field.Material = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Grass.mat");
        field.Levels = new[] { (16f, 1f), (42f, .9f), (105f, .6f) }.Select((l, i) => new GrassField.Detail
        {
            Distance = l.Item1, Share = l.Item2,
            Meshes = kinds.Select(n => Meshes(n).First(r => r.name.EndsWith("LOD" + i)).GetComponent<MeshFilter>().sharedMesh).ToArray()
        }).ToArray();

        var firs = new[] { "A", "B", "C" }.Select(Fir).ToArray();
        var shrubs = new[] { "Shrub_A", "Shrub_B", "Shrub_C" }.Select(n => Simple(n, false)).ToArray();
        var rocks = new[] { "Rock_A", "Rock_B", "Rock_C", "Rock_D" }.Select(n => Simple(n, true)).ToArray();
        var woods = new GameObject("Woods").transform;
        var trees = 0;
        for (var x = -98f; x < 98; x += 3.4f)
            for (var z = -98f; z < 98; z += 3.4f)
            {
                float px = x + Random.Range(-1.5f, 1.5f), pz = z + Random.Range(-1.5f, 1.5f), f = Forest(px, pz);
                if (f > .5f && Random.value < .85f) { Put(firs[Random.Range(0, 3)], woods, px, pz, Random.Range(1.2f, 2.3f), .1f); trees++; }
                else if (f > .12f && Random.value < .5f) Put(Random.value < .35f ? firs[2] : shrubs[Random.Range(0, 3)], woods, px, pz, Random.Range(.6f, 1.1f), .03f);
                else if (Mathf.Abs(FromRoad(px, pz)) > 6 && Random.value < .012f) Put(shrubs[Random.Range(0, 3)], woods, px, pz, Random.Range(.6f, 1.2f), .03f);
            }
        for (var i = 0; i < 16000 && trees < 3600; i++)
        {
            float px = Mathf.Pow(Random.value, 1.4f) * 620 * (Random.value < .5f ? -1 : 1), pz = Mathf.Pow(Random.value, 1.4f) * 620 * (Random.value < .5f ? -1 : 1);
            if (Mathf.Max(Mathf.Abs(px), Mathf.Abs(pz)) < 101 || Forest(px, pz) < .5f) continue;
            Put(firs[Random.Range(0, 3)], woods, px, pz, Random.Range(1.5f, 2.6f), .3f);
            trees++;
        }

        var stones = new GameObject("Stones").transform;
        var cliff = AssetDatabase.LoadAssetAtPath<Material>(Art + "Materials/Cliff.mat");
        cliff.mainTextureScale = Vector2.one * 3;
        for (var i = 0; i < 26; i++) // rocky side of the hill
        {
            var along = Random.Range(-34f, 40f);
            var up = Random.Range(40f, 60f);
            float px = up * .55f + along * .85f, pz = up * .85f - along * .55f;
            if (Mathf.Abs(FromRoad(px, pz)) < 6) continue;
            var big = i % 3 == 0;
            var rock = Put(rocks[i % 4], stones, px, pz, big ? Random.Range(2.2f, 3.6f) : Random.Range(.6f, 1.5f), big ? .9f : .25f, true);
            if (big) rock.GetComponent<Renderer>().sharedMaterial = cliff;
        }
        for (var i = 0; i < 40; i++)
        {
            float pz = Random.Range(-95f, 95f), px = RoadX(pz) + (Random.value < .5f ? -1 : 1) * Random.Range(3.5f, 26);
            Put(rocks[i % 4], stones, px, pz, Random.Range(.1f, .45f), .06f, true);
        }
        Put(Simple("Trunk_A", true), stones, -17, 13, 1.5f, .1f, true, 40);
        Put(Simple("Trunk_A", true), stones, -25, -21, 1.3f, .1f, true, 115);
        var ruin = Put(Simple("Ruin", true), stones, 15.5f, 21, 1, .15f, false, 200);
        ruin.position = new Vector3(15.5f, Mathf.Min(Ground(15.5f, 21), Ground(9, 18), Ground(17, 16)) - .1f, 21);

        Light();
        var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.collectObjects = CollectObjects.Volume;
        surface.size = new Vector3(Size - 6, Depth, Size - 6);
        surface.BuildNavMesh();
        AssetDatabase.DeleteAsset(Scenes + "LookTest-NavMesh.asset");
        AssetDatabase.CreateAsset(surface.navMeshData, Scenes + "LookTest-NavMesh.asset");

        var tank = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/PlayerTankDetailed.prefab"));
        tank.name = "PlayerTank";
        tank.transform.SetPositionAndRotation(new Vector3(RoadX(-4), Ground(RoadX(-4), -4) + .35f, -4), Quaternion.Euler(0, Mathf.Atan(RoadSlope(-4)) * Mathf.Rad2Deg, 0));

        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.gameObject.AddComponent<AudioListener>();
        camera.farClipPlane = 2500;
        camera.nearClipPlane = .1f;
        camera.gameObject.AddComponent<CinemachineBrain>().DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
        var extra = camera.GetUniversalAdditionalCameraData();
        extra.renderPostProcessing = true;
        extra.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        extra.dithering = true;

        var settings = new LightingSettings { bakedGI = false };
        AssetDatabase.DeleteAsset(Scenes + "LookTest.lighting");
        AssetDatabase.CreateAsset(settings, Scenes + "LookTest.lighting");
        Lightmapping.lightingSettings = settings;
        EditorSceneManager.SaveScene(scene, Scenes + "LookTest.unity");
        Lightmapping.Bake(); // sky light and reflections only
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return $"LookTest saved, {trees} trees, ambient {RenderSettings.ambientProbe[0, 0]:0.00}";
    }
}
