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
                all[i] = Empty("Wheel", root.transform, new Vector3(x, .35f, length / 2 - i * length / (wheels - 1)));
                Shape(PrimitiveType.Cylinder, "Tyre", all[i], Vector3.zero, new Vector3(.7f, .15f, .7f), rubber, false, new Vector3(0, 0, 90));
            }
            return all;
        }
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
            m.SetColor("_BaseColor", new Color(1f, .78f, .5f));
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
        Shape(PrimitiveType.Cylinder, "Barrel", hull.Find("Turret/Gun"), new Vector3(0, 0, .6f), new Vector3(.08f, .7f, .08f), rubber, false, new Vector3(90, 0, 0));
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
        foreach (var (x, z) in new[] { (-1f, -1.6f), (1f, -1.6f), (.9f, .9f) })
            Shape(PrimitiveType.Cylinder, "Antenna", hull.Find("Turret"), new Vector3(x, 2.2f, z), new Vector3(.05f, 1.3f, .05f), rubber, false);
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
        root.GetComponent<VehicleHealth>().Structure = true;
        root.GetComponent<VehicleSignature>().Hidden = true;
        Save(root, "EnemyLauncher", Asset<EnemySpec>("LauncherBehaviour", s =>
        {
            s.Kind = TargetKind.Structure; s.Style = EnemyStyle.Fixed; s.AimSeconds = 4; s.SpotRange = 550; s.SpreadFactor = 1;
        }), 1.2f);

        AssetDatabase.SaveAssets();
        return "four enemies saved";
    }
}
