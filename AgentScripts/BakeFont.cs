using System.Linq;
using TMPro;
using UnityEditor;

/// <summary>Puts every letter the game uses into the font once, so neither the editor nor the game keeps rewriting it.</summary>
public static class BakeFont
{
    const string Extra = "áčďéěíňóřšťúůýžÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ„“–—…°×·•→←↑↓÷±≥≤€\u00a0²³";

    public static string Run()
    {
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset");
        font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
        font.ClearFontAssetData();
        var all = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + Extra;
        font.TryAddCharacters(all, out var missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        EditorUtility.SetDirty(font);
        AssetDatabase.SaveAssets();
        return $"{font.characterTable.Count} characters, {font.atlasTextures.Length} atlas, missing: {string.Join(" ", (missing ?? "").Select(c => $"U+{(int)c:X4}"))}";
    }
}
