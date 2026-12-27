using UnityEditor;
using UnityEngine.Rendering.Universal;

/// <summary>Scene list and quality values for the standalone build. Safe to run again.</summary>
public static class ConfigureBuild
{
    public static string Run()
    {
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Game/Scenes/TestRange.unity", true) };
        var quality = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
        quality.shadowDistance = 150;
        EditorUtility.SetDirty(quality);
        AssetDatabase.SaveAssets();
        return $"shadows {quality.shadowDistance} m, scenes {EditorBuildSettings.scenes.Length}";
    }
}
