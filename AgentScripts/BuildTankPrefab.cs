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

    /// <summary>The navigator looks from above the turret, over bushes and low cover. Enemies have no mast.</summary>
    /// <param name="foot">Where it stands, metres from the tank.</param>
    static void Mast(TankSockets sockets, Vector3 foot)
    {
        const float eye = 1.71f; // as in ArtSource/scripts/mast.py
        var mast = Empty("Mast", sockets.Turret, sockets.Turret.InverseTransformPoint(sockets.transform.TransformPoint(foot)));
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Tank/Mast.fbx"), mast);
        model.transform.localPosition = Vector3.zero;
        sockets.Periscope = Empty("PeriscopeEye", mast, new Vector3(0, eye, 0));
    }

    /// <summary>The bare tank plus the player's seat, controls and crew, as a prefab variant.</summary>
    static void BuildPlayer(string bareName, string playerName)
    {
        var bare = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + bareName + ".prefab");
        var tank = (GameObject)PrefabUtility.InstantiatePrefab(bare);
        foreach (var part in tank.GetComponentsInChildren<Transform>(true)) part.tag = "Player";
        var station = tank.AddComponent<CrewStation>();
        Set(station, "_texts", AssetDatabase.LoadAssetAtPath<TextAsset>(Data + "texts.csv"));
        Set(station, "_skills", Asset<CrewSkills>(Data + "CrewSkills.asset"));
        Mast(tank.GetComponent<TankSockets>(), bareName == "TankDetailed" ? new Vector3(.6f, 2.53f, -.42f) : new Vector3(.6f, 2.48f, -.5f)); // on the panoramic sight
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
        PrefabUtility.SaveAsPrefabAsset(tank, Prefabs + playerName + ".prefab");
        Object.DestroyImmediate(tank);
    }

    /// <summary>The finished model with the same colliders, sockets and behaviour as the placeholder.</summary>
    static void BuildDetailed(VehicleSpec spec, CombatRules rules)
    {
        const float thickness = .048f; // of the track under the wheels
        var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Tank/Tank.fbx");
        var root = new GameObject("TankDetailed");
        root.AddComponent<Rigidbody>().mass = spec.MassKg;
        var sockets = root.AddComponent<TankSockets>();
        var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, root.transform);
        model.transform.localPosition = Vector3.up * thickness;
        var parts = new System.Collections.Generic.Dictionary<string, Transform>();
        foreach (var t in model.GetComponentsInChildren<Transform>(true)) parts[t.name] = t;

        PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        bool Starts(string name, params string[] prefixes) => System.Array.Exists(prefixes, name.StartsWith);
        foreach (var (name, part) in parts)
            if (Starts(name, "Muzzle", "CoaxMuzzle", "Gun_")) part.SetParent(parts["Gun"], true);
            else if (Starts(name, "Gun", "Periscope", "Turret_", "Armor_Turret", "Antennas", "Slat_", "APS_")) part.SetParent(parts["Turret"], true);
            else if (part != model.transform && name != "Hull") part.SetParent(parts["Hull"], true);

        sockets.TrackThickness = thickness;
        sockets.Turret = parts["Turret"];
        sockets.Gun = parts["Gun"];
        sockets.Muzzle = parts["Muzzle"];
        sockets.CoaxMuzzle = parts["CoaxMuzzle"];
        sockets.Periscope = parts["Periscope"];
        sockets.CameraTarget = parts["CameraTarget"];
        sockets.WheelsLeft = new Transform[7];
        sockets.WheelsRight = new Transform[7];
        for (var i = 0; i < 7; i++)
        {
            sockets.WheelsLeft[i] = parts[$"Wheel_L_{i + 1:00}"];
            sockets.WheelsRight[i] = parts[$"Wheel_R_{i + 1:00}"];
        }

        Solid(parts["Hull"], "HullLower", new Vector3(0, .8f - thickness, 0), new Vector3(2.4f, .7f, 6.4f));
        Solid(parts["Hull"], "HullUpper", new Vector3(0, 1.3f - thickness, 0), new Vector3(3.6f, .4f, 7f));
        Solid(parts["Turret"], "TurretBody", new Vector3(0, .42f - thickness, -.1f), new Vector3(2.4f, .84f, 3.4f));

        var link = parts["TrackLink"];
        foreach (var side in new[] { "L", "R" })
        {
            var track = parts["Track_" + side].gameObject.AddComponent<TankTrack>();
            track.Left = side == "L";
            track.Link = link.GetComponent<MeshFilter>().sharedMesh;
            track.Material = link.GetComponent<Renderer>().sharedMaterial;
            track.Front = parts["Idler_" + side];
            track.Rear = parts["Sprocket_" + side];
            track.Near = parts["Hull"].GetComponent<Renderer>();
        }
        link.gameObject.SetActive(false);

        var levels = new[] { new System.Collections.Generic.List<Renderer>(), new(), new() };
        foreach (var r in model.GetComponentsInChildren<Renderer>(true))
        {
            if (r.name == "TrackLink") continue;
            if (r.name.StartsWith("Belt_")) { levels[1].Add(r); levels[2].Add(r); }
            else levels[r.name.EndsWith("_LOD1") ? 1 : r.name.EndsWith("_LOD2") ? 2 : 0].Add(r);
        }
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.3f, levels[0].ToArray()), new LOD(.1f, levels[1].ToArray()), new LOD(.006f, levels[2].ToArray()) });
        group.RecalculateBounds();

        var slats = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Tank/Slats.fbx"), root.transform);
        slats.transform.localPosition = Vector3.up * thickness;
        PrefabUtility.UnpackPrefabInstance(slats, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        slats.transform.SetParent(parts["Hull"], true);

        root.AddComponent<TankChassis>().Spec = spec;
        root.AddComponent<TankTurret>().Weapons = Asset<WeaponSpec>(Data + "PlayerWeapons.asset");
        Tracks(parts["Hull"], thickness);
        root.AddComponent<VehicleHealth>().Rules = rules;
        root.AddComponent<VehicleSignature>();
        root.AddComponent<ActiveProtection>();
        root.AddComponent<AddOnVisuals>();
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "TankDetailed.prefab");
        Object.DestroyImmediate(root);

        static void Solid(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var box = Empty(name, parent, center).gameObject.AddComponent<BoxCollider>();
            box.size = size;
        }
    }

    /// <summary>Shells hit the tracks, the ground and walls do not: the wheels carry the tank.</summary>
    static void Tracks(Transform hull, float lowered)
    {
        for (var side = -1; side <= 1; side += 2)
        {
            var box = Empty(side < 0 ? "TrackHit_L" : "TrackHit_R", hull, new Vector3(side * 1.5f, .55f - lowered, 0)).gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(.5f, .9f, 6.6f);
            box.excludeLayers = ~0;
        }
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
        var rules = Asset<CombatRules>(Data + "CombatRules.asset");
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

        Tracks(hull, 0);
        root.AddComponent<VehicleHealth>().Rules = rules;
        root.AddComponent<VehicleSignature>();
        root.AddComponent<ActiveProtection>();
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "TankPlaceholder.prefab");
        Object.DestroyImmediate(root);
        BuildPlayer("TankPlaceholder", "PlayerTank");
        BuildDetailed(spec, rules);
        BuildPlayer("TankDetailed", "PlayerTankDetailed");
        AssetDatabase.SaveAssets();
        return "placeholder, detailed and both player prefabs saved";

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
