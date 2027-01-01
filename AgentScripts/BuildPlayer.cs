using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

/// <summary>The playable version with the scenes from the build settings, instructions and licences: Builds/Konecna. AgentScripts/pack.py makes the package.</summary>
public static class BuildPlayer
{
    const string Folder = "Builds/Konecna/";

    public static string Run()
    {
        var before = PlayerSettings.bundleVersion;
        var version = PlayerSettings.bundleVersion = TankDestroyer.Editor.GitVersion.Of(".") ?? before;
        try
        {
            return $"version {version}, {Build()}";
        }
        finally // the number belongs to the build, in the project it would change with every commit
        {
            PlayerSettings.bundleVersion = before;
            AssetDatabase.SaveAssets();
        }
    }

    static string Build()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes), locationPathName = Folder + "TankDestroyer.exe",
            target = BuildTarget.StandaloneWindows64, options = BuildOptions.None
        });
        Directory.CreateDirectory(Folder + "Licences");
        File.Copy("ArtSource/package/README.txt", Folder + "README.txt", true);
        File.Copy("Assets/CREDITS.md", Folder + "Licences/CREDITS.md", true);
        File.Copy("Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt", Folder + "Licences/LiberationSans-OFL.txt", true);
        File.Copy("Assets/Game/Fonts/RobotoCondensed - OFL.txt", Folder + "Licences/RobotoCondensed-OFL.txt", true);
        return $"{report.summary.result}, errors {report.summary.totalErrors}, {report.summary.totalSize / 1048576} MB";
    }
}
