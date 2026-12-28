using UnityEditor;
using UnityEngine.Rendering.Universal;

/// <summary>Scene list and quality values for the standalone build. Safe to run again.</summary>
public static class ConfigureBuild
{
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
        PlayerSettings.companyName = PlayerSettings.productName = "Tank Destroyer"; // also the folder of the saved progress
        PlayerSettings.forceSingleInstance = true; // two running copies would overwrite each other's progress
        PlayerSettings.resizableWindow = true;
        AssetDatabase.SaveAssets();
        return $"shadows {quality.shadowDistance} m, scenes {EditorBuildSettings.scenes.Length}";
    }
}
