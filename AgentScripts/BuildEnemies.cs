using System.IO;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;

/// <summary>Builds the four enemies: the tank from our model in another colour, the rest from simple shapes. Safe to run again.</summary>
public static class BuildEnemies
{
    const string Data = "Assets/Game/Data/", Enemies = Data + "Enemies/", Prefabs = "Assets/Game/Prefabs/";

    static T Asset<T>(string name, System.Action<T> fill) where T : ScriptableObject
    {
        var path = Enemies + name + ".asset";
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!asset) AssetDatabase.CreateAsset(asset = ScriptableObject.CreateInstance<T>(), path);
        fill(asset);
        EditorUtility.SetDirty(asset);
        return asset;
    }

    static Material Paint(string name, Color color)
    {
        var path = $"{Prefabs}{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", .15f);
        EditorUtility.SetDirty(m);
        return m;
    }

    static Transform Empty(string name, Transform parent, Vector3 at)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = at;
        return t;
    }

    static void Shape(PrimitiveType type, string name, Transform parent, Vector3 at, Vector3 size, Material paint, bool solid = true, Vector3 turn = default)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = at;
        go.transform.localRotation = Quaternion.Euler(turn);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = paint;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
    }

    static void Save(GameObject root, string name, EnemySpec spec, float aimHeight)
    {
        var enemy = root.AddComponent<EnemyVehicle>();
        enemy.Spec = spec;
        var so = new SerializedObject(enemy);
        so.FindProperty("_aimHeight").floatValue = aimHeight;
        so.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + name + ".prefab");
        Object.DestroyImmediate(root);
    }

    /// <summary>Everything a vehicle needs around the shapes: sockets, wheels, chassis, turret, armor.</summary>
    static GameObject Vehicle(string name, VehicleSpec spec, WeaponSpec weapon, Vector3 turretAt, Vector3 gunAt, float barrel, float halfTrack, int wheels, float length, Vector3 layoutScale, Material rubber)
    {
        var root = new GameObject(name);
        root.AddComponent<Rigidbody>();
        var sockets = root.AddComponent<TankSockets>();
        var hull = Empty("Hull", root.transform, Vector3.zero);
        sockets.Turret = Empty("Turret", hull, turretAt);
        sockets.Periscope = Empty("Periscope", sockets.Turret, new Vector3(0, 1.1f, 0));
        sockets.Gun = Empty("Gun", sockets.Turret, gunAt);
        sockets.Muzzle = Empty("Muzzle", sockets.Gun, new Vector3(0, 0, barrel));
        sockets.CoaxMuzzle = sockets.Muzzle;
        sockets.CameraTarget = Empty("CameraTarget", root.transform, new Vector3(0, 2, 0));
        sockets.TrackThickness = wheels > 0 ? Thickness : 0;
        sockets.WheelsLeft = Wheels(-halfTrack);
        sockets.WheelsRight = Wheels(halfTrack);
        root.AddComponent<TankChassis>().Spec = spec;
        root.AddComponent<TankTurret>().Weapons = weapon;
        var health = root.AddComponent<VehicleHealth>();
        health.Rules = AssetDatabase.LoadAssetAtPath<CombatRules>(Data + "CombatRules.asset");
        health.LayoutScale = layoutScale;
        root.AddComponent<VehicleSignature>();
        root.AddComponent<ActiveProtection>();
        return root;

        Transform[] Wheels(float x)
        {
            var all = new Transform[wheels];
            for (var i = 0; i < wheels; i++)
            {
                all[i] = Empty("Wheel", root.transform, new Vector3(x, .35f + (wheels > 0 ? Thickness : 0), length / 2 - i * length / (wheels - 1)));
                TankPart(x < 0 ? "Wheel_L_01" : "Wheel_R_01", all[i]);
            }
            return all;
        }
    }

    // --- looks -----------------------------------------------------------------------------
    const string Look = "Assets/Art/Enemies/";
    const float Thickness = .048f, Narrow = .74f; // of the track; its width compared to the tank's
    static readonly TrackPath Path = new();

    static Mesh TankMesh(string name) => System.Array.Find(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Tank/Tank.fbx").GetComponentsInChildren<MeshFilter>(true), f => f.name == name).sharedMesh;
    static Material Running => AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Tank/Materials/EnemyTankRunning.mat");

    static void TankPart(string name, Transform at)
    {
        var part = Empty(name, at, Vector3.zero);
        part.localScale = new Vector3(Narrow, 1, 1);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = TankMesh(name);
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Running;
    }

    static Material Painted(string name)
    {
        Texture2D Picture(string kind, bool color, bool normal = false)
        {
            var path = $"{Look}{name}_{kind}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = color;
            importer.streamingMipmaps = true;
            importer.anisoLevel = 8;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (AssetDatabase.WriteImportSettingsIfDirty(path)) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        var file = $"{Look}{name}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(file);
        if (!m) AssetDatabase.CreateAsset(m = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Tank/Materials/TankBody.mat")), file);
        var mask = Picture("Mask", false);
        m.SetTexture("_BaseMap", Picture("BaseColor", true));
        m.SetTexture("_BumpMap", Picture("Normal", false, true));
        m.SetTexture("_MetallicGlossMap", mask);
        m.SetTexture("_OcclusionMap", mask);
        m.SetColor("_BaseColor", Color.white);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>The model on its pivot; the plain boxes stay for the shells and are not drawn.</summary>
    static void Dress(Transform part, string model, Material paint)
    {
        var path = Look + model + ".fbx";
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.None;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.importAnimation = false;
        importer.preserveHierarchy = true;
        if (AssetDatabase.WriteImportSettingsIfDirty(path)) importer.SaveAndReimport();
        foreach (Transform child in part)
            if (child.TryGetComponent<BoxCollider>(out _) && child.TryGetComponent<MeshRenderer>(out var plain))
            {
                Object.DestroyImmediate(plain);
                Object.DestroyImmediate(child.GetComponent<MeshFilter>());
            }
        foreach (var source in AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<MeshFilter>(true))
        {
            var level = Empty(source.name, part, Vector3.zero);
            level.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            level.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
        }
    }

    /// <summary>Tracks from the links of the tank, plain belts for the distance.</summary>
    static void Tracks(GameObject root, string name)
    {
        var sockets = root.GetComponent<TankSockets>();
        var hull = root.transform.Find("Hull");
        var link = Saved("NarrowLink", Object.Instantiate(TankMesh("TrackLink")), m => m.vertices = System.Array.ConvertAll(m.vertices, v => new Vector3(v.x * Narrow, v.y, v.z)));
        foreach (var left in new[] { true, false })
        {
            var wheels = left ? sockets.WheelsLeft : sockets.WheelsRight;
            float x = wheels[0].localPosition.x, reach = wheels[0].localPosition.z + .46f;
            Transform front = Empty("Idler", root.transform, new Vector3(x, .7f, reach)), rear = Empty("Sprocket", root.transform, new Vector3(x, .7f, -reach));
            TankPart(left ? "Idler_L" : "Idler_R", front);
            TankPart(left ? "Sprocket_L" : "Sprocket_R", rear);
            var track = Empty(left ? "Track_L" : "Track_R", root.transform, Vector3.zero).gameObject.AddComponent<TankTrack>();
            (track.Left, track.Link, track.Material, track.Front, track.Rear) = (left, link, Running, front, rear);
            var circles = new Vector3[wheels.Length + 2];
            (circles[0], circles[1]) = (new Vector3(reach, .7f, track.EndRadius), new Vector3(-reach, .7f, track.EndRadius));
            for (var i = 0; i < wheels.Length; i++) circles[i + 2] = new Vector3(wheels[i].localPosition.z, wheels[i].localPosition.y, track.WheelRadius);
            Path.Build(circles);
            track.Links = Mathf.RoundToInt(Path.Length / .145f);
            track.Near = System.Array.Find(hull.GetComponentsInChildren<Renderer>(), r => r.name.EndsWith("_Hull"));

            const int n = 60;
            var vertices = new Vector3[n * 8];
            var triangles = new System.Collections.Generic.List<int>();
            for (var i = 0; i < n; i++)
            {
                var (point, along) = Path.At(Path.Length * i / n);
                var outward = new Vector3(0, -along.x, along.y);
                var at = new Vector3(x, point.y, point.x);
                for (var k = 0; k < 8; k++) vertices[i * 8 + k] = at + Vector3.right * ((k % 4 is 0 or 3 ? -1 : 1) * .177f) + outward * (k % 4 < 2 ? 0 : Thickness);
                for (var k = 0; k < 4; k++)
                {
                    int a = i * 8 + k + (k % 2 == 0 ? 0 : 4), b = i * 8 + (k + 1) % 4 + (k % 2 == 0 ? 0 : 4), c = (a + 8) % (n * 8), d = (b + 8) % (n * 8);
                    triangles.AddRange(new[] { a, b, c, c, b, d });
                }
            }
            var belt = Saved($"{name}Belt_{(left ? "L" : "R")}", new Mesh(), m =>
            {
                m.vertices = vertices;
                m.triangles = triangles.ToArray();
                m.uv = new Vector2[vertices.Length];
                m.RecalculateNormals();
                if (Vector3.Dot(m.normals[2], new Vector3(0, -Path.At(0).along.x, Path.At(0).along.y)) < 0)
                {
                    m.triangles = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Reverse(m.triangles));
                    m.RecalculateNormals();
                }
                m.RecalculateBounds();
            });
            var far = Empty("Belt_LOD1", root.transform, Vector3.zero).gameObject;
            far.AddComponent<MeshFilter>().sharedMesh = belt;
            far.AddComponent<MeshRenderer>().sharedMaterial = Paint("M_Belt", new Color(.2f, .17f, .13f));
        }
    }

    static Mesh Saved(string name, Mesh mesh, System.Action<Mesh> shape)
    {
        shape(mesh);
        mesh.name = name;
        var path = $"{Look}{name}.asset";
        var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!old)
        {
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
        EditorUtility.CopySerialized(mesh, old);
        return old;
    }

    static void Levels(GameObject root)
    {
        var levels = new[] { new System.Collections.Generic.List<Renderer>(), new(), new() };
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            if (r.name.EndsWith("_LOD2")) levels[2].Add(r);
            else if (r.name == "Belt_LOD1") { levels[1].Add(r); levels[2].Add(r); }
            else if (r.name.EndsWith("_LOD1")) levels[1].Add(r);
            else if (r.name.StartsWith("Wheel_")) foreach (var level in levels) level.Add(r);
            else if (r.name.StartsWith("Idler") || r.name.StartsWith("Sprocket")) { levels[0].Add(r); levels[1].Add(r); }
            else levels[0].Add(r);
        var group = root.AddComponent<LODGroup>();
        group.SetLODs(new[] { new LOD(.22f, levels[0].ToArray()), new LOD(.07f, levels[1].ToArray()), new LOD(.004f, levels[2].ToArray()) });
        group.RecalculateBounds();
    }

    static VehicleBuild LightArmor(float bareKg) => new() { Material = ArmorMaterial.Alloy, ThicknessScale = 1 / 3f, BareKg = bareKg };

    public static string Run()
    {
        Directory.CreateDirectory(Enemies);
        AssetDatabase.Refresh();
        var paint = Paint("M_Enemy", new Color(.42f, .36f, .25f));
        var rubber = Paint("M_Dark", new Color(.09f, .09f, .085f));

        // Tank: the player's model and chassis, a weaker gun.
        var tankGun = Asset<WeaponSpec>("EnemyTankGun", w => { w.PenetrationMm = new[] { 120f, 240, 60, 12, 240 }; w.ReloadSeconds = 12; w.Stock = new[] { 30, 0, 0, 1500, 0 }; });
        var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "TankDetailed.prefab"));
        root.name = "EnemyTank";
        Material Sand(string source)
        {
            var original = AssetDatabase.LoadAssetAtPath<Material>($"Assets/Art/Tank/Materials/{source}.mat");
            var path = $"Assets/Art/Tank/Materials/Enemy{source}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(original), path);
            else m.CopyPropertiesFromMaterial(original);
            m.SetColor("_BaseColor", new Color(.95f, .82f, .62f));
            EditorUtility.SetDirty(m);
            return m;
        }
        Material body = Sand("TankBody"), running = Sand("TankRunning");
        foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            r.sharedMaterial = r.sharedMaterial.name == "TankBody" ? body : running;
        foreach (var track in root.GetComponentsInChildren<TankTrack>(true)) track.Material = running;
        root.GetComponent<TankTurret>().Weapons = tankGun;
        Save(root, "EnemyTank", Asset<EnemySpec>("EnemyTankBehaviour", s =>
        {
            s.Kind = TargetKind.Tank; s.Style = EnemyStyle.Patrol; s.AimSeconds = 3; s.SpotRange = 350;
        }), 1.3f);

        // Main tank of the bridge mission: the same tank, but it has somewhere to get to.
        root = PrefabUtility.LoadPrefabContents(Prefabs + "EnemyTank.prefab");
        root.name = "EnemyMainTank";
        root.GetComponent<EnemyVehicle>().Spec = Asset<EnemySpec>("MainTankBehaviour", s =>
        {
            s.Kind = TargetKind.Tank; s.Style = EnemyStyle.Advance; s.AimSeconds = 3; s.SpotRange = 350; s.PatrolSpeed = .45f;
        });
        PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "EnemyMainTank.prefab");
        PrefabUtility.UnloadPrefabContents(root);

        // Scout: fast, only a machine gun, tells the others.
        var scoutGun = Asset<WeaponSpec>("ScoutGun", w => { w.Stock = new[] { 1, 0, 0, 100000, 0 }; w.MgRange = 500; });
        root = Vehicle("EnemyScout", Asset<VehicleSpec>("Scout", s =>
        {
            s.MassKg = 12300; s.MaxSpeedKmh = 80; s.ReverseSpeedKmh = 25; s.DriveForceN = 100000; s.BrakeForceN = 90000; s.PivotDegPerSec = 45; s.TurretDegPerSec = 60; // 60 km/h in the normal mode
        }), scoutGun, new Vector3(0, 1.5f, -.3f), new Vector3(0, .35f, .5f), 1.3f, 1.05f, 4, 3.4f, new Vector3(2.3f / 3.6f, .95f, 5f / 7), rubber);
        var hull = root.transform.Find("Hull");
        Shape(PrimitiveType.Cube, "Body", hull, new Vector3(0, .95f, 0), new Vector3(1.8f, .7f, 5), paint);
        Shape(PrimitiveType.Cube, "Upper", hull, new Vector3(0, 1.3f, -.1f), new Vector3(2.3f, .4f, 4.2f), paint);
        Shape(PrimitiveType.Cube, "TurretBody", hull.Find("Turret"), new Vector3(0, .32f, 0), new Vector3(1.2f, .55f, 1.4f), paint);
        var scout = Painted("Scout");
        Dress(hull, "Scout_Hull", scout);
        Dress(hull.Find("Turret"), "Scout_Turret", scout);
        Dress(hull.Find("Turret/Gun"), "Scout_Gun", scout);
        Tracks(root, "Scout");
        Levels(root);
        root.GetComponent<VehicleHealth>().Build = LightArmor(9000);
        Save(root, "EnemyScout", Asset<EnemySpec>("ScoutBehaviour", s =>
        {
            s.Kind = TargetKind.Light; s.Style = EnemyStyle.KeepDistance; s.UsesMachineGun = s.SharesContacts = true; s.AimSeconds = 1.5f; s.SpotRange = 450; s.PreferredDistance = 200; s.PatrolSpeed = .5f;
        }), 1.2f);

        // Missile carrier: a box of tubes on a light chassis.
        WeaponSpec Missiles(string name, float reload) => Asset<WeaponSpec>(name, w =>
        {
            w.Guided = true; w.PenetrationMm = new[] { 200f, 240, 60, 12, 240 }; w.MuzzleSpeed = 120; w.ReloadSeconds = reload; w.SpreadDeg = .1f; w.Stock = new[] { 0, 0, 0, 0, 8 };
        });
        root = Vehicle("EnemyMissileCarrier", Asset<VehicleSpec>("MissileCarrier", s =>
        {
            s.MassKg = 15300; s.MaxSpeedKmh = 60; s.ReverseSpeedKmh = 20; s.DriveForceN = 110000; s.BrakeForceN = 110000; s.PivotDegPerSec = 35; s.TurretDegPerSec = 40; s.GunMinDeg = -5; s.GunMaxDeg = 30;
        }), Missiles("CarrierMissiles", 12), new Vector3(0, 1.7f, -.8f), new Vector3(0, .5f, 0), 1.1f, 1.25f, 5, 4.4f, new Vector3(2.8f / 3.6f, 1.05f, 6f / 7), rubber);
        hull = root.transform.Find("Hull");
        Shape(PrimitiveType.Cube, "Body", hull, new Vector3(0, .95f, 0), new Vector3(2.2f, .7f, 6), paint);
        Shape(PrimitiveType.Cube, "Upper", hull, new Vector3(0, 1.45f, -.4f), new Vector3(2.8f, .5f, 5), paint);
        Shape(PrimitiveType.Cube, "TurretBody", hull.Find("Turret"), new Vector3(0, .12f, 0), new Vector3(1.4f, .3f, 1.4f), paint);
        for (var side = -1; side <= 1; side += 2)
            Shape(PrimitiveType.Cube, "Tube", hull.Find("Turret/Gun"), new Vector3(side * .4f, 0, 0), new Vector3(.45f, .45f, 2), paint);
        var carrier = Painted("Carrier");
        Dress(hull, "Carrier_Hull", carrier);
        Dress(hull.Find("Turret"), "Carrier_Turret", carrier);
        Dress(hull.Find("Turret/Gun"), "Carrier_Gun", carrier);
        Tracks(root, "Carrier");
        Levels(root);
        root.GetComponent<VehicleHealth>().Build = LightArmor(12000);
        Save(root, "EnemyMissileCarrier", Asset<EnemySpec>("MissileCarrierBehaviour", s =>
        {
            s.Kind = TargetKind.Light; s.Style = EnemyStyle.ShootAndMove; s.AimSeconds = 4; s.SpotRange = 500; s.SpreadFactor = 1;
        }), 1.3f);

        // Command vehicle: a longer cabin on an armored chassis, no weapon at all. A machine gun does nothing to it.
        root = Vehicle("EnemyCommand", Asset<VehicleSpec>("Command", s =>
        {
            s.MassKg = 42000; s.MaxSpeedKmh = 60; s.ReverseSpeedKmh = 20; s.DriveForceN = 280000; s.BrakeForceN = 290000; s.PivotDegPerSec = 35;
        }), Asset<WeaponSpec>("NoWeapon", w => { w.Stock = new[] { 0, 0, 0, 0, 0 }; }),
            new Vector3(0, 1.7f, -.6f), new Vector3(0, .5f, 0), .5f, 1.25f, 5, 4.4f, new Vector3(2.8f / 3.6f, 1.05f, 6f / 7), rubber);
        hull = root.transform.Find("Hull");
        Shape(PrimitiveType.Cube, "Body", hull, new Vector3(0, .95f, 0), new Vector3(2.2f, .7f, 6), paint);
        Shape(PrimitiveType.Cube, "Upper", hull, new Vector3(0, 1.45f, -.4f), new Vector3(2.8f, .5f, 5), paint);
        Shape(PrimitiveType.Cube, "TurretBody", hull.Find("Turret"), new Vector3(0, .5f, -.3f), new Vector3(2.4f, 1, 3), paint);
        Dress(hull, "Carrier_Hull", carrier);
        Dress(hull.Find("Turret"), "Command_Turret", Painted("Command"));
        Tracks(root, "Command");
        Levels(root);
        root.GetComponent<VehicleHealth>().Build = new VehicleBuild { BareKg = 5000, Thickness = new[] { 3, 3, 3, 3, 3, 3, 3, 3 } }; // a shell from the side damages it, but does not stop it at once
        root.GetComponent<VehicleHealth>().HitsPerTrackStep = 3;
        root.GetComponent<VehicleHealth>().Compartments = true;
        Save(root, "EnemyCommand", Asset<EnemySpec>("CommandBehaviour", s =>
        {
            s.Kind = TargetKind.Light; s.Style = EnemyStyle.Flee; s.SpotRange = 400; s.SharesContacts = true;
        }), 1.4f);

        // Launcher: a dug-in site, hidden until found.
        root = Vehicle("EnemyLauncher", Asset<VehicleSpec>("Launcher", s => { s.TurretDegPerSec = 30; s.GunMinDeg = -10; s.GunMaxDeg = 30; }),
            Missiles("LauncherMissiles", 15), new Vector3(0, 1.2f, 0), new Vector3(0, .35f, 0), 1.1f, 1, 0, 0, Vector3.one, rubber);
        root.GetComponent<Rigidbody>().isKinematic = true;
        hull = root.transform.Find("Hull");
        var earth = Paint("M_Dirt", new Color(.42f, .35f, .25f));
        Shape(PrimitiveType.Cube, "Bank", hull, new Vector3(0, .5f, 0), new Vector3(3.6f, 1, 3.6f), earth);
        for (var i = 0; i < 4; i++) // sandbags around it
            Shape(PrimitiveType.Cube, "Bags", hull, Quaternion.Euler(0, i * 90, 0) * new Vector3(0, .45f, 2.1f), new Vector3(4.6f, .9f, .6f), earth, true, new Vector3(0, i * 90, 0));
        Shape(PrimitiveType.Cube, "TurretBody", hull.Find("Turret"), new Vector3(0, .05f, 0), new Vector3(.8f, .3f, .8f), paint);
        Shape(PrimitiveType.Cube, "Tube", hull.Find("Turret/Gun"), Vector3.zero, new Vector3(.4f, .4f, 2), paint);
        var launcher = Painted("Launcher");
        Dress(hull.Find("Turret"), "Launcher_Turret", launcher);
        Dress(hull.Find("Turret/Gun"), "Launcher_Gun", launcher);
        foreach (var plain in hull.GetComponentsInChildren<MeshRenderer>())
            if (plain.name is "Bank" or "Bags") plain.enabled = false;
        var site = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/Models/Site.fbx"), hull);
        site.transform.localPosition = Vector3.zero;
        Levels(root);
        root.GetComponent<VehicleHealth>().Structure = true;
        root.GetComponent<VehicleSignature>().Hidden = true;
        Save(root, "EnemyLauncher", Asset<EnemySpec>("LauncherBehaviour", s =>
        {
            s.Kind = TargetKind.Structure; s.Style = EnemyStyle.Fixed; s.AimSeconds = 4; s.SpotRange = 550; s.SpreadFactor = 1;
        }), 1.2f);

        root = new GameObject("Missile");
        Dress(root.transform, "Missile", launcher);
        Object.DestroyImmediate(root.transform.Find("Missile_LOD2").gameObject);
        Object.DestroyImmediate(root.transform.Find("Missile_LOD1").gameObject);
        Directory.CreateDirectory("Assets/Game/Resources");
        PrefabUtility.SaveAsPrefabAsset(root, "Assets/Game/Resources/Missile.prefab");
        Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        return "four enemies saved";
    }
}
