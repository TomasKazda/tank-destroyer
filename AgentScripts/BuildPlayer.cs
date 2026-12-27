using UnityEditor;
using UnityEditor.Build.Reporting;

/// <summary>The playable version of the current stage with the scenes from the build settings: Builds/Etapa3.</summary>
public static class BuildPlayer
{
    public static string Run()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes), locationPathName = "Builds/Etapa3/TankDestroyer.exe",
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
        });
        return $"{report.summary.result}, errors {report.summary.totalErrors}, {report.summary.totalSize / 1048576} MB";
    }
}
