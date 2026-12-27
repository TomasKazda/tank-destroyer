using TankDestroyer.Game;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Builds Scenes/TestRange.unity from scratch. Safe to run again, it overwrites the scene.</summary>
public static class BuildTestRange
{
    const string ScenePath = "Assets/Game/Scenes/TestRange.unity";

    static Material Paint(string name, Color color)
    {
        var path = $"Assets/Game/Prefabs/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", .05f);
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject Box(string name, Transform parent, Vector3 center, Vector3 size, Material material, Quaternion? rotation = null)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = material;
        go.isStatic = true;
        return go;
    }

    /// <summary>Rough vehicle shape so it is clear which way it faces. The root stands on the ground.</summary>
    static RangeTarget Target(string name, Vector3 position, Material material)
    {
        var root = new GameObject(name).transform;
        root.position = position;
        foreach (var (center, size) in new[]
                 {
                     (new Vector3(0, .8f, 0), new Vector3(3, 1.2f, 6)), (new Vector3(0, 1.8f, -.5f), new Vector3(2, .8f, 2.6f)),
                     (new Vector3(0, 1.8f, 2.3f), new Vector3(.2f, .2f, 3))
                 })
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.transform.SetParent(root, false);
            part.transform.localPosition = center;
            part.transform.localScale = size;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }
        if (position.x != 120) root.LookAt(new Vector3(0, 0, -40)); // the player's start
        var target = root.gameObject.AddComponent<RangeTarget>();
        target.HitPoints = 2;
        target.RespawnSeconds = 20;
        target.AimOffset = Vector3.up * 1.2f;
        return target;
    }

    public static string Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var grass = Paint("M_Grass", new Color(.33f, .37f, .22f));
        var dirt = Paint("M_Dirt", new Color(.42f, .35f, .25f));
        var wall = Paint("M_Wall", new Color(.55f, .52f, .47f));

        var world = new GameObject("World").transform;
        Box("Ground", world, new Vector3(0, -.5f, 0), new Vector3(400, 1, 400), grass);
        for (var i = 0; i < 3; i++) // ramps of 10, 20 and 30 degrees, each 16 m long
        {
            var angle = 10f * (i + 1);
            var rotation = Quaternion.Euler(-angle, 0, 0);
            var top = rotation * new Vector3(0, .5f, 0);
            var lowEdge = rotation * new Vector3(0, .5f, -8);
            Box($"Ramp_{angle:0}", world, new Vector3(-60 + i * 14, -lowEdge.y, 60) , new Vector3(10, 1, 16), dirt, rotation);
        }
        Box("Wall", world, new Vector3(40, 1.5f, 40), new Vector3(60, 3, 1), wall);
        for (var x = 0; x < 3; x++) // small block of buildings with a dead end
        for (var z = 0; z < 3; z++)
            Box($"House_{x}_{z}", world, new Vector3(-120 + x * 22, 3, -60 + z * 22), new Vector3(12, 6, 12), wall);
        Box("DeadEnd", world, new Vector3(-109, 2, -49), new Vector3(10, 4, 1), wall);
        for (var i = -5; i <= 5; i++) // marker posts every 25 m help to judge speed and distance
            Box($"Post_{i}", world, new Vector3(6, 1, i * 25), new Vector3(.3f, 2, .3f), wall);

        for (var side = -1; side <= 1; side += 2) // earth bank around the edge of the world
        {
            Box("Border", world, new Vector3(side * 198, 1.5f, 0), new Vector3(4, 3, 400), dirt);
            Box("Border", world, new Vector3(0, 1.5f, side * 198), new Vector3(392, 3, 4), dirt);
        }

        var surface = new GameObject("NavMesh").AddComponent<NavMeshSurface>();
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.BuildNavMesh();
        const string navPath = "Assets/Game/Scenes/TestRange-NavMesh.asset";
        AssetDatabase.DeleteAsset(navPath);
        AssetDatabase.CreateAsset(surface.navMeshData, navPath);

        var steel = Paint("M_Target", new Color(.45f, .2f, .15f));
        Target("Target_Still", new Vector3(0, 0, 150), steel);
        Target("Target_Aiming", new Vector3(90, 0, 120), steel).Aims = true;
        Target("Target_Shooting", new Vector3(-150, 0, 140), steel).Shoots = true;
        var moving = Target("Target_Moving", new Vector3(120, 0, -120), steel);
        moving.SpeedKmh = 15;
        moving.Path = new[] { new Vector3(120, 0, -120), new Vector3(160, 0, -120), new Vector3(160, 0, 160), new Vector3(120, 0, 160) };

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
        RenderSettings.fogStartDistance = 150;
        RenderSettings.fogEndDistance = 900;

        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/PlayerTank.prefab");
        var tank = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        tank.name = "PlayerTank";
        tank.transform.position = new Vector3(0, .05f, -40);

        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.gameObject.AddComponent<AudioListener>();
        camera.farClipPlane = 2500;
        var brain = camera.gameObject.AddComponent<CinemachineBrain>();
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.transform.SetPositionAndRotation(new Vector3(-9, 6, -54), Quaternion.Euler(18, 32, 0));

        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        return $"{ScenePath} saved, navmesh bounds {surface.navMeshData.sourceBounds.size}";
    }
}
