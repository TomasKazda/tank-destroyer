using System.IO;
using System.Linq;
using TankDestroyer.Core;
using TankDestroyer.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>Four lessons on the map of the missions and the things that stand there. Run BuildMissionMap after it. Safe to run again.</summary>
public static class BuildLessons
{
    public const string Folder = "Assets/Game/Data/Lessons/";

    static LessonDefinition Lesson(LessonKind kind, Vector3 start, float yaw, params (float x, float z)[] places)
    {
        var lesson = MapKit.Asset<LessonDefinition>($"{Folder}{kind}.asset");
        (lesson.Kind, lesson.TextKey, lesson.PlayerStart, lesson.PlayerYaw) = (kind, "lesson." + kind.ToString().ToLowerInvariant(), start, yaw);
        lesson.Places = places.Select(p => new Vector3(p.x, 0, p.z)).ToArray();
        return lesson;
    }

    static GameObject Part(Transform parent, PrimitiveType shape, Vector3 at, Vector3 size, Material paint)
    {
        var part = GameObject.CreatePrimitive(shape);
        Object.DestroyImmediate(part.GetComponent<Collider>()); // nothing to get stuck at
        part.transform.SetParent(parent, false);
        part.transform.localPosition = at;
        part.transform.localScale = size;
        part.GetComponent<Renderer>().sharedMaterial = paint;
        return part;
    }

    static void Save(GameObject thing)
    {
        PrefabUtility.SaveAsPrefabAsset(thing, $"{MapKit.Prefabs}{thing.name}.prefab");
        Object.DestroyImmediate(thing);
    }

    public static string Run()
    {
        Directory.CreateDirectory(Folder);
        AssetDatabase.Refresh();
        Material yellow = MapKit.Paint("M_LessonYellow", new Color(.95f, .75f, .1f)), white = MapKit.Paint("M_LessonWhite", new Color(.85f, .85f, .8f));
        var gate = new GameObject("LessonGate");
        for (var side = -1; side <= 1; side += 2)
            for (var i = 0; i < 6; i++) Part(gate.transform, PrimitiveType.Cylinder, new Vector3(side * 6.5f, .5f + i, 0), new Vector3(.35f, .5f, .35f), i % 2 == 0 ? yellow : white);
        for (var i = 0; i < 7; i++) Part(gate.transform, PrimitiveType.Cube, new Vector3(-5.6f + i * 1.87f, 6.2f, 0), new Vector3(1.87f, .8f, .1f), i % 2 == 0 ? yellow : white);
        Save(gate);
        var ring = new GameObject("LessonRing");
        for (var i = 0; i < 24; i++) Part(ring.transform, PrimitiveType.Cube, Quaternion.Euler(0, i * 15, 0) * new Vector3(0, .05f, 8), new Vector3(1.3f, .1f, .5f), i % 2 == 0 ? yellow : white).transform.localRotation = Quaternion.Euler(0, i * 15, 0);
        Save(ring);

        Lesson(LessonKind.Drive, new Vector3(-560, 0, -258), 90, (-500, -256), (-440, -253), (-330, -237), (-180, -325), (-180, -215), (-90, -147));
        Lesson(LessonKind.Shoot, new Vector3(-560, 0, -200), 112, (-367, -252), (-127, -450), (-369, -310), (-368, -361), (-303, -236), (-330, -190), (-330, -300));
        Lesson(LessonKind.Scout, new Vector3(120, 0, -400), 40, (200, -262), (330, -80));
        Lesson(LessonKind.UnderFire, new Vector3(250, 0, -190), 0, (500, -200), (300, -220));
        AssetDatabase.SaveAssets();
        return "lessons saved";
    }
}
