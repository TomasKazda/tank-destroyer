using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Scene list and quality values for the standalone build. Safe to run again.</summary>
public static class ConfigureBuild
{
    static T Copy<T>(T source, string path) where T : UnityEngine.Object
    {
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source), path);
        return AssetDatabase.LoadAssetAtPath<T>(path);
    }

    /// <summary>Three levels of the picture for the desktop; the names are those in PictureQuality.</summary>
    static void Presets(UniversalRenderPipelineAsset full, UniversalRendererData renderer)
    {
        const string folder = "Assets/Settings/";
        var plain = Copy(renderer, folder + "Plain_Renderer.asset"); // without the shading of corners
        var features = new SerializedObject(plain);
        features.FindProperty("m_RendererFeatures").ClearArray();
        features.FindProperty("m_RendererFeatureMap").ClearArray();
        features.ApplyModifiedPropertiesWithoutUndo();
        foreach (var part in AssetDatabase.LoadAllAssetsAtPath(folder + "Plain_Renderer.asset"))
            if (part is ScriptableRendererFeature) UnityEngine.Object.DestroyImmediate(part, true);
        EditorUtility.SetDirty(plain);

        UniversalRenderPipelineAsset Pipeline(string name, int samples, float shadows, int cascades, int map, bool soft, float scale)
        {
            var asset = Copy(full, $"{folder}{name}_RPAsset.asset");
            (asset.msaaSampleCount, asset.shadowDistance, asset.shadowCascadeCount, asset.mainLightShadowmapResolution, asset.renderScale) = (samples, shadows, cascades, map, scale);
            asset.supportsCameraOpaqueTexture = false;
            var so = new SerializedObject(asset);
            so.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue = plain;
            so.FindProperty("m_SoftShadowsSupported").boolValue = soft;
            so.FindProperty("m_SoftShadowQuality").intValue = 1;
            so.FindProperty("m_UpscalingFilter").intValue = scale < 1 ? (int)UpscalingFilterSelection.FSR : 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }
        full.supportsCameraOpaqueTexture = false; // nothing uses it
        var balanced = Pipeline("Balanced", 2, 110, 3, 2048, true, 1);
        var saving = Pipeline("Saving", 1, 60, 2, 1024, false, .77f);

        var levels = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
        var list = levels.FindProperty("m_QualitySettings");
        while (list.arraySize > 2) list.DeleteArrayElementAtIndex(2);
        list.GetArrayElementAtIndex(1).FindPropertyRelative("lodBias").floatValue = 1.4f;
        foreach (var (name, pipeline, lod, texture, aniso) in new[] { ("Balanced", balanced, 1.2f, 0, 1), ("Saving", saving, 1, 1, 1) })
        {
            list.InsertArrayElementAtIndex(list.arraySize); // a copy of the last one
            var level = list.GetArrayElementAtIndex(list.arraySize - 1);
            level.FindPropertyRelative("name").stringValue = name;
            level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
            level.FindPropertyRelative("lodBias").floatValue = lod;
            level.FindPropertyRelative("globalTextureMipmapLimit").intValue = texture;
            level.FindPropertyRelative("anisotropicTextures").intValue = aniso;
        }
        levels.ApplyModifiedPropertiesWithoutUndo();
    }

    public static string Run()
    {
        EditorBuildSettings.scenes = System.Array.ConvertAll(new[] { "Base", "Mission", "CombatRange" }, s => new EditorBuildSettingsScene($"Assets/Game/Scenes/{s}.unity", true)); // the first one starts
        var quality = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        quality.shadowDistance = 150;
        quality.shadowCascadeCount = 4;
        quality.mainLightShadowmapResolution = 4096;
        var soft = new SerializedObject(quality);
        soft.FindProperty("m_SoftShadowQuality").intValue = 2; // medium
        soft.ApplyModifiedPropertiesWithoutUndo();
        quality.msaaSampleCount = 4; // smooth leaves and grass
        EditorUtility.SetDirty(quality);
        var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
        foreach (var feature in renderer.rendererFeatures)
        {
            if (!feature.name.Contains("Occlusion")) continue;
            var settings = new SerializedObject(feature);
            settings.FindProperty("m_Settings.Source").intValue = 0; // depth only, half size, few samples; the effect still costs about 3.5 ms
            settings.FindProperty("m_Settings.AfterOpaque").boolValue = true;
            settings.FindProperty("m_Settings.Downsample").boolValue = true;
            settings.FindProperty("m_Settings.Samples").intValue = 2; // low
            settings.FindProperty("m_Settings.Intensity").floatValue = .7f;
            settings.FindProperty("m_Settings.Radius").floatValue = .35f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(feature);
        }
        Presets(quality, renderer);
        PlayerSettings.companyName = PlayerSettings.productName = "Tank Destroyer"; // also the folder of the saved progress
        PlayerSettings.forceSingleInstance = true; // two running copies would overwrite each other's progress
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
        return $"shadows {quality.shadowDistance} m, scenes {EditorBuildSettings.scenes.Length}";
    }
}
