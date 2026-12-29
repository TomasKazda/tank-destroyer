using System.IO;
using System.Linq;
using TankDestroyer.Core;
using TankDestroyer.Editor;
using TankDestroyer.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Builds both missions and Scenes/Mission.unity, the rough map 1200 x 1200 m. Safe to run again, it overwrites them.</summary>
public static class BuildMissionMap
{
    const string Missions = "Assets/Game/Data/Missions/";
    const float Half = 600, BridgeX = 40, RoadLevel = 1, RiverDepth = 8, RiverBottom = 9, RiverEdge = 17, WaterLevel = -2.5f, BridgeHalf = 26;

    static readonly Vector4[] Hills =
    {
        new(60, -280, 130, 16), new(-380, -90, 100, 11), new(260, 310, 130, 17), new(-330, 350, 110, 12), new(430, -340, 80, 8), new(-60, 480, 90, 9)
    };

    static float River(float x) => 80 + 30 * Mathf.Sin(x / 170);
    static float BridgeZ => River(BridgeX);

    static float Height(float x, float z)
    {
        var y = Mathf.PerlinNoise(x * .012f + 70, z * .012f + 70) * 1.5f + MapKit.Hills(x, z, Hills);
        var toBridge = new Vector2(x - BridgeX, z - BridgeZ).magnitude;
        y = Mathf.Lerp(RoadLevel, y, Mathf.InverseLerp(45, 80, toBridge));
        var toRiver = Mathf.Abs(z - River(x));
        return y - RiverDepth * Mathf.InverseLerp(RiverEdge, RiverBottom, toRiver);
    }

    static MissionDefinition Mission(string name, MissionGoal goal, Vector3 start, float yaw)
    {
        var mission = MapKit.Asset<MissionDefinition>($"{Missions}{name}.asset");
        mission.TextKey = "mission." + name.ToLowerInvariant();
        mission.Goal = goal;
        mission.PlayerStart = start;
        mission.PlayerYaw = yaw;
        mission.Reward = 1000;
        return mission;
    }

    public static string Run()
    {
        Directory.CreateDirectory(Missions);
        AssetDatabase.Refresh();
        MapKit.Asset<EconomyRules>("Assets/Game/Data/EconomyRules.asset");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Material dirt = MapKit.Load<Material>(MapKit.Prefabs + "M_Dirt.mat"), wall = MapKit.Load<Material>(MapKit.Prefabs + "M_Wall.mat"), water = MapKit.Paint("M_Water", new Color(.12f, .22f, .28f), .9f);
        var map = new MapKit("Mission", Half, Height);

        // forest along the southern edge, the safe way leads through it
        var forest = new[]
        {
            new MapKit.Belt { X = -340, Z = -485, Width = 200, Depth = 80, Yaw = 9.5f }, new MapKit.Belt { X = -175, Z = -465, Width = 170, Depth = 80, Yaw = -25 }
        };
        var bushes = new[] { (-60f, -120f, 80f, 14f, 10f), (190, -300, 70, 14, 60), (380, -210, 80, 16, -20), (230, -110, 80, 14, 15), (420, -430, 60, 14, 0), (-90, 230, 80, 14, 30), (150, 210, 70, 14, -25), (90, -40, 40, 10, 0) }
            .Select(b => new MapKit.Belt { X = b.Item1, Z = b.Item2, Width = b.Item3, Depth = b.Item4, Yaw = b.Item5 }).ToArray();
        map.Belts.AddRange(forest);
        map.Belts.AddRange(bushes);
        map.Roads.Add(new Vector2[] { new(-600, -260), new(-380, -250), new(-180, -200), new(BridgeX, -70), new(BridgeX, 170), new(-180, 330), new(-380, 520), new(-400, 600) });
        map.Roads.Add(new Vector2[] { new(BridgeX, 150), new(150, 250), new(400, 480), new(420, 600) });
        map.Roads.Add(new Vector2[] { new(BridgeX, -70), new(230, -150), new(420, -170), new(600, -160) });
        map.Ground(dirt);
        foreach (var belt in forest) map.Plant(belt, new[] { "Fir_A", "Fir_B", "Fir_C" }, 110, .9f, .5f, true);
        foreach (var belt in bushes) map.Plant(belt, new[] { "Shrub_A", "Shrub_B", "Shrub_C" }, 9, 1.7f, .8f, false); // up to 3.3 m, the periscope sees over them

        for (var x = -Half + 20; x < Half; x += 40) // the river in short straight pieces
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(piece.GetComponent<Collider>());
            piece.name = "River";
            piece.transform.SetParent(map.World, false);
            var slope = Mathf.Atan2(River(x + 20) - River(x - 20), 40) * Mathf.Rad2Deg;
            piece.transform.SetPositionAndRotation(new Vector3(x, WaterLevel - 4, River(x)), Quaternion.Euler(0, -slope, 0));
            piece.transform.localScale = new Vector3(42, 8, 2 * RiverEdge);
            piece.GetComponent<Renderer>().sharedMaterial = water;
            piece.AddComponent<Water>();
        }
        map.Box("Bridge", new Vector3(BridgeX, RoadLevel - .37f, BridgeZ), new Vector3(16, .8f, 2 * BridgeHalf), wall);
        var rails = new[] { -1, 1 }.Select(side => map.Box("Rail", new Vector3(BridgeX + side * 8.1f, RoadLevel + .4f, BridgeZ), new Vector3(.3f, 1.1f, 2 * BridgeHalf), wall)).ToArray();

        for (var x = 0; x < 4; x++) // village at the southern road
        for (var z = 0; z < 3; z++)
        {
            float px = -260 + x * 28, pz = -190 + z * 28, height = 5 + map.Random.Next(3);
            map.Box($"House_{x}_{z}", map.On(px, pz, height / 2 - .6f), new Vector3(12, height, 14), wall);
        }
        // Tank behind a low bank and where it looks: three for the bridge, two for each place of the site.
        foreach (var (x, z, yaw) in new[] { (80f, -73f, -8f), (-140, -20, 60), (220, -20, -60), (0, -10, 14), (360, -360, 131), (300, -460, 100), (280, -60, 122), (300, -220, 84), (200, -260, 36), (100, -90, 88) })
            map.LowBank(x, z, yaw, dirt);
        // High ones hide the whole tank, for repairs.
        foreach (var (x, z, yaw) in new[] { (-420f, -330f, 60f), (-60, -210, 20), (140, -160, 60), (330, -290, 30), (-140, 260, 40), (120, 290, -40), (260, 200, 10) })
            map.Box("Bank", map.On(x, z, .8f), new Vector3(26, 3.2f, 3), dirt, yaw);
        map.Navigation(rails);

        Vector3[] Path(params (float x, float z)[] points) => points.Select(p => Mathf.Abs(p.x - BridgeX) < 8 && Mathf.Abs(p.z - BridgeZ) < BridgeHalf ? new Vector3(p.x, RoadLevel, p.z) : map.On(p.x, p.z)).ToArray();
        EnemyGroup Group(string prefab, int wave, float reload, params (float x, float z)[] path) => new()
        {
            Prefab = MapKit.Load<GameObject>($"{MapKit.Prefabs}{prefab}.prefab"), Wave = wave, ReloadFactor = reload, Path = Path(path), MainTank = prefab is "EnemyMainTank" or "EnemyCommand"
        };
        EnemyGroup Armored(EnemyGroup group, int front, bool era = false, float armor = 1)
        {
            (group.Front, group.Era, group.Armor) = (front, era, armor);
            return group;
        }
        DifficultySetup Setup(int reward, float penetration, params EnemyGroup[] enemies) => new()
        {
            Reward = reward, TankPenetration = penetration, TakesCover = true, Enemies = enemies, EnemySight = reward > 2000 ? 1.4f : 1.3f, EnemySkill = reward > 2000 ? 1.5f : 1.35f,
            Flankers = reward > 2000 ? 9 : 2, EnemyMemory = reward > 2000 ? 40 : 25, RackHits = 2, MainProtected = true, WeakSpots = reward > 2000 ? .5f : .2f, KeepSight = reward > 2000 ? 1.7f : 1.5f, Radio = true
        };

        var find = Mission("FindAndDestroy", MissionGoal.DestroySite, map.On(-540, -300), 75);
        find.SitePrefab = MapKit.Load<GameObject>(MapKit.Prefabs + "EnemyLauncher.prefab");
        find.SitePlaces = Path((520, -500), (500, -200), (330, -80));
        find.SafeRoute = Path((-430, -470), (-250, -500), (-100, -430), (-20, -300));
        EnemyGroup Scout() => Group("EnemyScout", 1, 1, (-120, -130), (60, -100), (180, -250), (-60, -170));
        EnemyGroup Guard(int front, float reload) => Armored(Group("EnemyTank", 1, reload, (390, -290), (430, -170), (290, -130), (250, -260)), front);
        EnemyGroup Carrier(float reload) => Group("EnemyMissileCarrier", 1, reload, (540, -330), (470, -110), (555, -60));
        DifficultySetup Site(float strength, float reload, DifficultySetup setup)
        {
            (setup.SiteStrength, setup.SiteReload) = (strength, reload);
            return setup;
        }
        find.Enemies = new[] { Scout() };
        find.Harder = new[]
        {
            Site(1.75f, .8f, Setup(1500, 1.25f, Scout(), Guard(2, .8f), Group("EnemyTank", 1, .8f, (210, -400), (330, -480), (420, -440), (290, -350)), Carrier(1.2f))),
            Site(3, .6f, Setup(2200, 1.5f, Scout(), Guard(3, .6f), Armored(Group("EnemyTank", 1, .6f, (210, -400), (330, -480), (420, -440), (290, -350)), 3), Armored(Group("EnemyTank", 1, .6f, (560, -120), (470, -60), (400, -110)), 2), Carrier(.8f)))
        };

        var hold = Mission("HoldTheBridge", MissionGoal.HoldBridge, map.On(150, -190), -28); // some way back: which bank to use is the first decision
        (float, float)[] west = { (-380, 520), (-180, 330), (40, 160), (40, 30) }, east = { (400, 500), (150, 250), (40, 160), (40, 30) };
        EnemyGroup First() => Group("EnemyScout", 1, 1, west.Append((-20, -150)).ToArray());
        EnemyGroup Tank(int wave, bool fromWest, float reload = 1) => Group("EnemyTank", wave, reload, (fromWest ? west : east).Append(fromWest ? (0, -140) : (60, -170)).ToArray());
        EnemyGroup Behind(int wave, bool fromWest, float reload) // along our bank, the only way to get at the side of whoever watches the bridge
        {
            var group = Group("EnemyTank", wave, reload, fromWest ? new[] { (-575f, -257f), (-380, -250), (-180, -200), (-20, -110) } : new[] { (575f, -160f), (420, -170), (230, -150), (100, -95) });
            group.Behind = true;
            return group;
        }
        EnemyGroup FarCarrier(float reload) => Group("EnemyMissileCarrier", 2, reload, (420, 540), (250, 330), (330, 290));
        EnemyGroup Main() => Group("EnemyMainTank", 3, 1, west.Append((40, -50)).ToArray());
        hold.Enemies = new[] { First(), Tank(2, false), FarCarrier(2.5f), Main() };
        hold.Harder = new[]
        {
            Setup(1500, 1.25f, First(), Tank(2, false, .8f), Behind(2, true, .8f), FarCarrier(1), Armored(Main(), 3, false, 1.25f), Behind(3, false, .8f)),
            Setup(2200, 1.5f, First(), Armored(Tank(2, false, .6f), 2), Armored(Behind(2, true, .6f), 2), Armored(Behind(2, false, .6f), 2), FarCarrier(1), Armored(Main(), 3, true, 1.3f), Armored(Behind(3, false, .6f), 3), Armored(Behind(3, true, .6f), 3))
        };

        // The target sets out east from the junction, comes back over the junction at the bridge and goes away to the north-west.
        var pursuit = Mission("Pursuit", MissionGoal.Pursuit, map.On(-520, -100), 90); // the western hill hides the whole first leg
        pursuit.Halts = new[] { 3, 8 };
        EnemyGroup Target() => Group("EnemyCommand", 1, 1, (48, -76), (120, -104), (230, -150), (410, -170), (230, -150), (70, -86), (40, 30), (40, 160), (-180, 330), (-380, 520), (-398, 582));
        EnemyGroup Escort(string prefab, float reload, params (float, float)[] path) => Group(prefab, 1, reload, path);
        EnemyGroup East(int front) => Armored(Escort("EnemyTank", 1, (440, -210), (340, -220), (380, -140)), front);
        EnemyGroup West(int front) => Armored(Escort("EnemyTank", 1, (-240, 430), (-215, 395), (-190, 450)), front);
        pursuit.Enemies = new[] { Target(), Escort("EnemyScout", 1, (380, -140), (460, -190), (330, -210)) };
        DifficultySetup Chase(float kmh, DifficultySetup setup)
        {
            setup.FleeKmh = kmh;
            return setup;
        }
        pursuit.Harder = new[]
        {
            Chase(33, Setup(1500, 1.25f, Target(), Escort("EnemyScout", 1, (380, -140), (460, -190), (330, -210)), East(2), West(2))),
            Chase(38, Setup(2200, 1.5f, Target(), Armored(Escort("EnemyTank", .7f, (70, -86), (230, -150), (70, -86), (40, 30)), 2), East(3), West(3), Escort("EnemyMissileCarrier", 1, (150, 300), (250, 330), (330, 290))))
        };

        MapKit.Light();
        var look = new Scenery("Mission", map, new Scenery.Plan { Height = Height, Half = Half, River = River, WaterLevel = WaterLevel, RiverEdge = RiverEdge, Forests = forest });
        look.Dress(0, 2);
        var tank = map.Player(-540, -300);
        var line = new GameObject("BridgeLine").AddComponent<BridgeLine>();
        line.transform.SetPositionAndRotation(new Vector3(BridgeX, RoadLevel, BridgeZ - BridgeHalf - 4), Quaternion.Euler(0, 180, 0));
        var director = new GameObject("Mission").AddComponent<MissionDirector>();
        director.Default = find;
        director.Player = tank.GetComponent<VehicleHealth>();
        director.Line = line;
        var lessons = new GameObject("Lesson").AddComponent<LessonDirector>();
        lessons.Player = director.Player;
        lessons.Prefabs = new[] { "EnemyTank", "EnemyLauncher", "EnemyScout", "LessonGate", "LessonRing" }.Select(n => MapKit.Load<GameObject>($"{MapKit.Prefabs}{n}.prefab")).ToArray();
        MapKit.Camera(map.On(-548, -312, 5));

        Scenery.Save(scene, "Mission");
        AssetDatabase.SaveAssets();
        return "Mission map saved";
    }
}
