using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>The icon of the game from the pictures AgentScripts/icon.sh draws of docs/tankdestroyer.svg, each size drawn on its own.</summary>
public static class SetIcon
{
    const string Folder = "Assets/Game/Pictures/Icon/";

    public static string Run()
    {
        AssetDatabase.Refresh();
        var sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
        var icons = sizes.Select(size =>
        {
            var path = $"{Folder}Icon_{size}.png";
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer) throw new System.Exception($"{path} is missing, sizes: {string.Join(" ", sizes)}");
            (importer.textureType, importer.mipmapEnabled, importer.alphaIsTransparency) = (TextureImporterType.GUI, false, true);
            (importer.npotScale, importer.textureCompression) = (TextureImporterNPOTScale.None, TextureImporterCompression.Uncompressed);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }).ToArray();
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Any);
        AssetDatabase.SaveAssets();
        return $"icon in {icons.Length} sizes";
    }
}
