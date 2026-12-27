using System.IO;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;

/// <summary>Builds the placeholder tank from primitives. Safe to run again, it overwrites the prefab.</summary>
public static class BuildTankPrefab
{
    const string Data = "Assets/Game/Data/", Prefabs = "Assets/Game/Prefabs/";

    public static T Asset<T>(string path) where T : ScriptableObject
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset) return asset;
        asset = ScriptableObject.CreateInstance<T>();
        AssetDatabase.CreateAsset(asset, path);
        return asset;
    }

    public static Material Paint(string name, Color color, float smoothness = .2f)
    {
        var path = $"{Prefabs}{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, path);
        }
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        EditorUtility.SetDirty(material);
        return material;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale,
        Material material, bool solid, Quaternion? rotation = null)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        go.transform.localRotation = rotation ?? Quaternion.identity;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = material;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Transform Empty(string name, Transform parent, Vector3 position)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = position;
        return t;
    }

    /// <summary>The bare tank plus the player's seat, controls and crew, as a prefab variant.</summary>
    static void BuildPlayer()
    {
        var bare = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "TankPlaceholder.prefab");
        var tank = (GameObject)PrefabUtility.InstantiatePrefab(bare);
        foreach (var part in tank.GetComponentsInChildren<Transform>(true)) part.tag = "Player";
        var station = tank.AddComponent<CrewStation>();
        Set(station, "_texts", AssetDatabase.LoadAssetAtPath<TextAsset>(Data + "texts.csv"));
        Set(station, "_skills", Asset<CrewSkills>(Data + "CrewSkills.asset"));
        tank.AddComponent<CameraRig>();
        Set(tank.AddComponent<TankInput>(), "_controls",
            AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/Game/Input/TankControls.inputactions"));
        tank.AddComponent<AutoNavigator>();
        tank.AddComponent<AutoDriver>();
        tank.AddComponent<AutoGunner>();
        tank.AddComponent<TankCrew>();
        tank.AddComponent<MapView>();
        tank.AddComponent<TankRecovery>();
        tank.AddComponent<PauseController>();
        tank.AddComponent<Hud>();
        PrefabUtility.SaveAsPrefabAsset(tank, Prefabs + "PlayerTank.prefab");
        Object.DestroyImmediate(tank);
    }

    static void Set(Component component, string field, Object value)
    {
        if (!value) throw new System.Exception($"{component.GetType().Name}.{field}: asset not found");
        var so = new SerializedObject(component);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    public static string Run()
    {
        Directory.CreateDirectory(Prefabs);
        var spec = Asset<VehicleSpec>(Data + "PlayerTank.asset");
        var olive = Paint("M_Olive", new Color(.27f, .3f, .18f));
        var dark = Paint("M_Dark", new Color(.09f, .09f, .085f));

        var root = new GameObject("TankPlaceholder");
        root.AddComponent<Rigidbody>().mass = spec.MassKg;
        var sockets = root.AddComponent<TankSockets>();

        var hull = Empty("Hull", root.transform, Vector3.zero);
        Part(PrimitiveType.Cube, "HullLower", hull, new Vector3(0, .8f, 0), new Vector3(2.4f, .7f, 6.4f), olive, true);
        Part(PrimitiveType.Cube, "HullUpper", hull, new Vector3(0, 1.3f, 0), new Vector3(3.6f, .4f, 7f), olive, true);
        Part(PrimitiveType.Cube, "Track_L", hull, new Vector3(-1.5f, .55f, 0), new Vector3(.5f, .9f, 6.6f), dark, false);
        Part(PrimitiveType.Cube, "Track_R", hull, new Vector3(1.5f, .55f, 0), new Vector3(.5f, .9f, 6.6f), dark, false);

        sockets.Turret = Empty("Turret", hull, new Vector3(0, 1.5f, 0));
        Part(PrimitiveType.Cube, "TurretBody", sockets.Turret, new Vector3(0, .42f, -.1f), new Vector3(2.4f, .84f, 3.4f), olive, true);
        Part(PrimitiveType.Cylinder, "Cupola", sockets.Turret, new Vector3(.6f, .9f, -.5f), new Vector3(.7f, .08f, .7f), dark, false);
        sockets.Periscope = Empty("Periscope", sockets.Turret, new Vector3(.6f, 1.1f, -.5f));

        sockets.Gun = Empty("Gun", sockets.Turret, new Vector3(0, .45f, 1.5f));
        Part(PrimitiveType.Cylinder, "Barrel", sockets.Gun, new Vector3(0, 0, 2.5f), new Vector3(.2f, 2.5f, .2f), dark, false, Quaternion.Euler(90, 0, 0));
        sockets.Muzzle = Empty("Muzzle", sockets.Gun, new Vector3(0, 0, 5.05f));
        sockets.CoaxMuzzle = Empty("CoaxMuzzle", sockets.Gun, new Vector3(.35f, .05f, .4f));
        sockets.CameraTarget = Empty("CameraTarget", root.transform, new Vector3(0, 2.2f, 0));

        sockets.WheelsLeft = Wheels("L", -1.5f);
        sockets.WheelsRight = Wheels("R", 1.5f);
        root.AddComponent<TankChassis>().Spec = spec;
        root.AddComponent<TankTurret>().Weapons = Asset<WeaponSpec>(Data + "PlayerWeapons.asset");

        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "TankPlaceholder.prefab");
        Object.DestroyImmediate(root);
        BuildPlayer();
        AssetDatabase.SaveAssets();
        return "TankPlaceholder.prefab and PlayerTank.prefab saved";

        Transform[] Wheels(string side, float x)
        {
            var wheels = new Transform[7];
            for (var i = 0; i < wheels.Length; i++)
            {
                wheels[i] = Empty($"Wheel_{side}_{i + 1:00}", root.transform, new Vector3(x, .35f, 2.7f - i * .9f));
                Part(PrimitiveType.Cylinder, "Disc", wheels[i], Vector3.zero, new Vector3(.7f, .28f, .7f), olive, false, Quaternion.Euler(0, 0, 90));
            }
            return wheels;
        }
    }
}
