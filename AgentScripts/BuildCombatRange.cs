using System.IO;
using System.Linq;
using TankDestroyer.Core;
using TankDestroyer.Editor;
using TankDestroyer.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds the armor presets and Scenes/CombatRange.unity from scratch. Safe to run again, it overwrites both.</summary>
public static class BuildCombatRange
{
    const string Builds = "Assets/Game/Data/Builds/";

    static readonly Vector4[] Hills = { new(-150, -130, 120, 15), new(180, -30, 130, 17), new(-40, 250, 100, 9) };

    static float Height(float x, float z) => Mathf.PerlinNoise(x * .012f + 50, z * .012f + 50) * 1.2f + MapKit.Hills(x, z, Hills);

    static BuildPreset Preset(string name, string text, int level, ArmorMaterial material, int fronts, int rest, System.Action<VehicleBuild> more = null)
    {
        var preset = MapKit.Asset<BuildPreset>(Builds + name + ".asset");
        preset.TextKey = text;
        preset.Level = level;
        preset.Build = new VehicleBuild { Material = material };
        for (var i = 0; i < CombatRules.Zones; i++) preset.Build.Thickness[i] = (ArmorZone)i is ArmorZone.HullFront or ArmorZone.TurretFront ? fronts : rest;
        more?.Invoke(preset.Build);
        return preset;
    }

    public static string Run()
    {
        Directory.CreateDirectory(Builds);
        AssetDatabase.Refresh();
        void Era(VehicleBuild b, params ArmorZone[] zones) { foreach (var z in zones) b.Era[(int)z] = true; }
        var presets = new[]
        {
            Preset("1_Basic", "build.basic", 1, ArmorMaterial.Steel, 1, 1),
            Preset("2_Alloy", "build.alloy", 3, ArmorMaterial.Alloy, 3, 1),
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
        Material dirt = MapKit.Load<Material>(MapKit.Prefabs + "M_Dirt.mat"), wall = MapKit.Load<Material>(MapKit.Prefabs + "M_Wall.mat");
        var map = new MapKit("CombatRange", 450, Height);
        foreach (var (x, z, w, d, yaw) in new[] { (-100f, -290f, 70f, 14f, 10f), (110, -240, 80, 14, -15), (-230, 170, 80, 16, 60), (130, 320, 90, 16, 0), (300, 60, 70, 16, 80), (0, 130, 60, 12, 0) })
            map.Belts.Add(new MapKit.Belt { X = x, Z = z, Width = w, Depth = d, Yaw = yaw });
        map.Roads.Add(new Vector2[] { new(0, -440), new(0, -300), new(-10, -120), new(-6, 0), new(-6, 95), new(-30, 190), new(-40, 440) });
        map.Roads.Add(new Vector2[] { new(-440, 40), new(-250, 60), new(-120, 40), new(-6, 62), new(110, 62), new(230, 150), new(440, 170) });
        map.Ground(dirt);

        for (var x = 0; x < 4; x++) // a village in the middle, streets 14 m wide
        for (var z = 0; z < 3; z++)
        {
            float px = -20 + x * 28, pz = 20 + z * 28, height = 5 + map.Random.Next(3);
            map.Box($"House_{x}_{z}", map.On(px, pz, height / 2 - .6f), new Vector3(12, height, 14), wall);
        }
        foreach (var (x, z, yaw) in new[] { (120f, 200f, 5f), (250, 170, 80), (-90, 130, 30) })
            map.Box("Bank", map.On(x, z, .8f), new Vector3(26, 3.2f, 3), dirt, yaw); // hides the whole tank
        foreach (var (x, z, yaw) in new[] { (-260f, 15f, 20f), (-330, 115, -15), (60, -175, 12), (-20, -235, -8), (330, -165, 40) }) map.LowBank(x, z, yaw, dirt);
        foreach (var belt in map.Belts) map.Plant(belt, new[] { "Shrub_A", "Shrub_B", "Shrub_C" }, 9, 1.7f, .8f, false);

        var launcher = Enemy("EnemyLauncher", new Vector2(150, 316)); // its banks belong to the navigation
        launcher.Path = System.Array.Empty<Vector3>();
        launcher.transform.position = map.On(150, 316);
        map.Navigation();
        Enemy("EnemyTank", new Vector2(-250, 90), new Vector2(-120, 60), new Vector2(-150, 210), new Vector2(-290, 230));
        Enemy("EnemyTank", new Vector2(230, 210), new Vector2(330, 90), new Vector2(200, 110));
        Enemy("EnemyScout", new Vector2(-60, 160), new Vector2(100, 160), new Vector2(120, 260), new Vector2(-60, 300));
        Enemy("EnemyMissileCarrier", new Vector2(30, 350), new Vector2(-120, 340));

        MapKit.Light();
        new Scenery("CombatRange", map, new Scenery.Plan { Height = Height, Half = 450 }).Dress(0, 1);
        var tank = map.Player(0, -390);
        var setup = new GameObject("Battle").AddComponent<BattleSetup>();
        setup.Presets = presets;
        setup.Player = tank.GetComponent<VehicleHealth>();
        MapKit.Camera(map.On(-8, -402, 5));

        Scenery.Save(scene, "CombatRange");
        AssetDatabase.SaveAssets();
        return "CombatRange saved, " + string.Join(", ", presets.Select(p => $"{p.name} {p.Build.LoadKg(setup.Player.Rules) / 1000:0.0} t"));

        EnemyVehicle Enemy(string prefab, params Vector2[] path)
        {
            var enemy = ((GameObject)PrefabUtility.InstantiatePrefab(MapKit.Load<GameObject>($"{MapKit.Prefabs}{prefab}.prefab"))).GetComponent<EnemyVehicle>();
            enemy.transform.SetPositionAndRotation(map.On(path[0].x, path[0].y, .1f), Quaternion.Euler(0, 180, 0));
            enemy.Path = path.Select(p => map.On(p.x, p.y)).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy);
            return enemy;
        }
    }
}
