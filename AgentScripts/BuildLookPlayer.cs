using UnityEditor;
using UnityEditor.Build.Reporting;

/// <summary>A separate player with only the look test scene: Builds/Vzhled.</summary>
public static class BuildLookPlayer
{
    public static string Run()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Art/Scenes/LookTest.unity" }, locationPathName = "Builds/Vzhled/TankDestroyer.exe",
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
        });
        return $"{report.summary.result}, errors {report.summary.totalErrors}, {report.summary.totalSize / 1048576} MB";
    }
}
