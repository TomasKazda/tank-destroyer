using System.Linq;
using TankDestroyer.Core;
using TankDestroyer.Editor;
using TankDestroyer.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>Builds Scenes/Base.unity: menu, base and debriefing. Safe to run again, it overwrites the scene.</summary>
public static class BuildBaseScene
{
    const string Game = "Assets/Game/";

    static T Load<T>(string path) where T : Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(Game + path);
        return asset ? asset : throw new System.Exception(path + " is missing");
    }

    static Texture2D Picture(string name)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath($"{Game}Pictures/{name}.png");
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        return Load<Texture2D>($"Pictures/{name}.png");
    }

    public static string Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.cullingMask = 0;
        camera.gameObject.AddComponent<AudioListener>();
        new GameObject("EventSystem").AddComponent<EventSystem>().gameObject.AddComponent<InputSystemUIInputModule>();

        var screens = new GameObject("Base").AddComponent<BaseScreens>();
        screens.Missions = new[] { "FindAndDestroy", "HoldTheBridge", "Pursuit" }.Select(n => new BaseScreens.MissionCard { Mission = Load<MissionDefinition>($"Data/Missions/{n}.asset"), Picture = Picture(n) }).ToArray();
        var pictures = new System.Collections.Generic.Dictionary<LessonKind, string> { [LessonKind.Drive] = "LessonDrive", [LessonKind.Shoot] = "LessonShoot", [LessonKind.Scout] = "LessonScout", [LessonKind.UnderFire] = "LessonUnderFire" };
        screens.Lessons = pictures.Select(p => new BaseScreens.LessonCard { Lesson = Load<LessonDefinition>($"Data/Lessons/{p.Key}.asset"), Picture = Picture(p.Value) }).ToArray();
        screens.Background = Picture("Background");
        screens.TextSource = Load<TextAsset>("Data/texts.csv");
        screens.Rules = Load<EconomyRules>("Data/EconomyRules.asset");
        screens.Prices = MapKit.Asset<GarageRules>(Game + "Data/GarageRules.asset");
        screens.Vehicle = Load<VehicleSpec>("Data/PlayerTank.asset");
        screens.Skills = Load<CrewSkills>("Data/CrewSkills.asset");
        screens.Combat = Load<CombatRules>("Data/CombatRules.asset");
        screens.Keys = Load<UnityEngine.InputSystem.InputActionAsset>("Input/TankControls.inputactions");
        screens.Weapons = Load<WeaponSpec>("Data/PlayerWeapons.asset");
        EditorSceneManager.SaveScene(scene, Game + "Scenes/Base.unity");
        EditorApplication.delayCall += EditorUtility.RequestScriptReload; // the UI input made here would stay behind and swallow the clicks of the next tests
        return "Base scene saved";
    }
}
