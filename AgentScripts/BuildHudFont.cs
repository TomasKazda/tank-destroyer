using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>The font of the screen: every letter the game uses baked once, the arrows come from Liberation Sans.</summary>
public static class BuildHudFont
{
    const string Source = "Assets/Game/Fonts/RobotoCondensed.ttf", Target = "Assets/Game/Resources/Fonts/Hud SDF.asset", Shade = "Assets/Game/Resources/Fonts/Hud SDF Shade.mat";
    const string Extra = "áčďéěíňóřšťúůýžÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ„“–—…°×·•÷±≥≤€\u00a0²³«»№’ʼ”";
    const string Cyrillic = "АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюяҐґЄєІіЇї";
    const float Weight = .08f; // the file holds the regular weight, the screen wants a little more

    public static string Run()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Target));
        AssetDatabase.Refresh();
        AssetDatabase.DeleteAsset(Target);
        var font = TMP_FontAsset.CreateFontAsset(AssetDatabase.LoadAssetAtPath<Font>(Source), 90, 9, GlyphRenderMode.SDFAA, 2048, 2048);
        font.name = "Hud SDF";
        AssetDatabase.CreateAsset(font, Target);
        font.material.name = "Hud SDF Material";
        font.atlasTextures[0].name = "Hud SDF Atlas";
        AssetDatabase.AddObjectToAsset(font.material, font);
        AssetDatabase.AddObjectToAsset(font.atlasTextures[0], font);
        var all = new string(Enumerable.Range(32, 95).Select(i => (char)i).ToArray()) + Extra + Cyrillic;
        font.TryAddCharacters(all, out var missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        font.material.SetFloat(ShaderUtilities.ID_FaceDilate, Weight);
        font.fallbackFontAssetTable = new List<TMP_FontAsset> { AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset") };
        font.boldSpacing = 1; // the letters are narrow, wide gaps tear the words apart
        var shade = new Material(font.material) { name = "Hud SDF Shade" }; // for words straight on the picture; as a file, or the build leaves its shader out
        shade.EnableKeyword(ShaderUtilities.Keyword_Underlay);
        shade.SetColor(ShaderUtilities.ID_UnderlayColor, Color.black);
        shade.SetFloat(ShaderUtilities.ID_UnderlayDilate, 1);
        shade.SetFloat(ShaderUtilities.ID_UnderlaySoftness, .15f);
        AssetDatabase.DeleteAsset(Shade);
        AssetDatabase.CreateAsset(shade, Shade);
        EditorUtility.SetDirty(font);
        EditorUtility.SetDirty(font.material);
        AssetDatabase.SaveAssets();
        return $"{font.characterTable.Count} characters, {font.atlasTextures.Length} atlas, missing: {string.Join(" ", (missing ?? "").Select(c => $"U+{(int)c:X4}"))}";
    }
}
