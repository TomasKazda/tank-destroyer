using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Import settings and materials for everything in Assets/Art. Safe to run again.</summary>
public static class ImportArt
{
    const string Tank = "Assets/Art/Tank/", World = "Assets/Art/Environment/";

    static Texture2D Texture(string path, bool color, bool normal = false, int size = 2048, bool cutout = false)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (!importer) throw new System.Exception(path + " is missing");
        importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        importer.sRGBTexture = color;
        importer.maxTextureSize = size;
        importer.mipmapEnabled = true;
        importer.streamingMipmaps = true;
        importer.anisoLevel = 8;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.alphaIsTransparency = false;
        importer.mipMapsPreserveCoverage = cutout;
        importer.alphaTestReferenceValue = .4f;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        if (AssetDatabase.WriteImportSettingsIfDirty(path)) importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material Lit(string path, Texture2D color, Texture2D normal, Texture2D mask, float smoothness, Color? tint = null, bool cutout = false)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
        m.SetTexture("_BaseMap", color);
        m.SetColor("_BaseColor", tint ?? Color.white);
        m.SetTexture("_BumpMap", normal);
        Keyword(m, "_NORMALMAP", normal);
        m.SetTexture("_MetallicGlossMap", mask);
        m.SetTexture("_OcclusionMap", mask);
        Keyword(m, "_METALLICSPECGLOSSMAP", mask);
        Keyword(m, "_OCCLUSIONMAP", mask);
        m.SetFloat("_OcclusionStrength", 1);
        m.SetFloat("_Smoothness", smoothness);
        m.SetFloat("_AlphaClip", cutout ? 1 : 0);
        m.SetFloat("_Cutoff", .4f);
        Keyword(m, "_ALPHATEST_ON", cutout);
        m.SetFloat("_Cull", cutout ? 0 : 2);
        m.SetFloat("_AlphaToMask", cutout ? 1 : 0);
        m.renderQueue = cutout ? 2450 : 2000;
        m.SetOverrideTag("RenderType", cutout ? "TransparentCutout" : "Opaque");
        // leaves in the shade would otherwise get a grey sheen from the sky
        m.SetFloat("_SpecularHighlights", cutout ? 0 : 1);
        m.SetFloat("_EnvironmentReflections", cutout ? 0 : 1);
        Keyword(m, "_SPECULARHIGHLIGHTS_OFF", cutout);
        Keyword(m, "_ENVIRONMENTREFLECTIONS_OFF", cutout);
        m.doubleSidedGI = cutout;
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static void Keyword(Material m, string name, bool on)
    {
        if (on) m.EnableKeyword(name);
        else m.DisableKeyword(name);
    }

    static void Model(string path, params Material[] materials)
    {
        var importer = (ModelImporter)AssetImporter.GetAtPath(path);
        importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
        importer.importNormals = ModelImporterNormals.Import;
        importer.importTangents = ModelImporterTangents.CalculateMikk;
        importer.importAnimation = false;
        importer.animationType = ModelImporterAnimationType.None;
        importer.preserveHierarchy = true;
        importer.importCameras = importer.importLights = false;
        importer.isReadable = path.Contains("Grass") || path.Contains("Mast") || path.Contains("Fern") || path.Contains("House"); // the terrain combines detail meshes, a test looks for gaps in the mast
        foreach (var m in materials) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), m);
        importer.SaveAndReimport();
    }

    static Material Load(string path) => AssetDatabase.LoadAssetAtPath<Material>(path);

    /// <summary>The navigator's mast and the slat cages, painted with a plain patch of the tank's texture.</summary>
    public static string AddOns()
    {
        AssetDatabase.Refresh();
        var glass = Lit(Tank + "Materials/MastGlass.mat", null, null, null, .92f, new Color(.015f, .03f, .04f));
        Model(Tank + "Mast.fbx", Load(Tank + "Materials/TankBody.mat"), glass);
        Model(Tank + "Slats.fbx", Load(Tank + "Materials/TankBody.mat"));
        return "mast and slats imported";
    }

    public static string Run()
    {
        AssetDatabase.Refresh();
        foreach (var name in new[] { "TankBody", "TankRunning" })
        {
            var size = name == "TankBody" ? 4096 : 2048;
            var t = Tank + "Textures/" + name;
            Lit(Tank + $"Materials/{name}.mat", Texture(t + "_BaseColor.png", true, size: size), Texture(t + "_Normal.png", false, true, size), Texture(t + "_Mask.png", false, size: size), 1);
        }
        AddOns();
        Model(Tank + "Tank.fbx", Load(Tank + "Materials/TankBody.mat"), Load(Tank + "Materials/TankRunning.mat"));

        Material Nature(string name, string color, string normal, string mask, float smooth, Color? tint = null, bool cutout = false) =>
            Lit(World + $"Materials/{name}.mat", Texture(World + "Textures/" + color, true, cutout: cutout), normal == null ? null : Texture(World + "Textures/" + normal, false, true),
                mask == null ? null : Texture(World + "Textures/" + mask, false), smooth, tint, cutout);
        Material twigs, grass, shrub, bark;
        var rock = Nature("Rock", "Rock_BaseColor.jpg", "Rock_Normal.jpg", null, .12f);
        var trunk = Nature("Trunk", "Trunk_BaseColor.jpg", "Trunk_Normal.jpg", null, .1f);
        var brick = Nature("Brick", "Brick_BaseColor.jpg", "Brick_Normal.jpg", "Brick_Mask.png", .5f, new Color(1f, .84f, .7f));
        var plaster = Nature("Plaster", "Plaster_BaseColor.jpg", "Plaster_Normal.jpg", "Plaster_Mask.png", .8f, new Color(.74f, .69f, .59f));
        var others = new System.Collections.Generic.List<Material>();
        Material Leafy(string name, string color, Color tint, float sway, float flutter, float height, bool press = false, float vary = .25f, bool bark = false)
        {
            var path = World + $"Materials/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find("Tank Destroyer/Plant")), path);
            m.shader = Shader.Find("Tank Destroyer/Plant");
            m.SetTexture("_BaseMap", Texture(World + "Textures/" + color, true, cutout: !bark));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Sway", sway);
            m.SetFloat("_Flutter", flutter);
            m.SetFloat("_Height", height);
            m.SetFloat("_Press", press ? 1 : 0);
            m.SetFloat("_Vary", vary);
            m.SetFloat("_Through", bark ? 0 : .5f);
            m.SetFloat("_Cull", bark ? 2 : 0);
            m.renderQueue = 2450;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }
        twigs = Leafy("FirTwigs", "FirTwigs_BaseColor.png", new Color(.95f, 1f, .82f), .22f, .02f, 9);
        grass = Leafy("Grass", "Grass_BaseColor.png", new Color(1f, .97f, .7f), .1f, .012f, .6f, true, .35f);
        shrub = Leafy("Shrub", "Shrub_BaseColor.png", new Color(.85f, .9f, .7f), .12f, .025f, 2.5f);
        others.Add(Leafy("Leaves", "Leaves_BaseColor.png", new Color(.6f, .66f, .42f), .25f, .035f, 9));
        others.Add(Leafy("Fern", "Fern_BaseColor.png", new Color(.9f, .95f, .75f), .04f, .012f, .6f));
        others.Add(Leafy("LeafBark", "LeafBark_BaseColor.jpg", Color.white, .25f, 0, 9, vary: .1f, bark: true)); // moves and changes together with its leaves
        bark = Leafy("FirBark", "FirBark_BaseColor.jpg", Color.white, .22f, 0, 9, vary: .1f, bark: true);
        others.Add(Nature("Crate", "Crate_BaseColor.jpg", null, null, .12f));
        others.Add(Nature("Barrel", "Barrel_BaseColor.jpg", "Barrel_Normal.jpg", null, .3f, new Color(.55f, .62f, .5f)));
        others.Add(Nature("PoleWood", "PoleWood_BaseColor.jpg", null, null, .1f));
        others.Add(Nature("PolePieces", "PolePieces_BaseColor.jpg", null, null, .3f));
        foreach (var (name, smooth, tint) in new[] { ("Concrete", .55f, new Color(.8f, .78f, .74f)), ("RoofTiles", .6f, new Color(.72f, .66f, .62f)), ("Planks", .5f, new Color(.95f, .95f, .95f)), ("Iron", .75f, new Color(.9f, .86f, .82f)),
                     ("DryMud", .5f, Color.white), ("Hessian", .4f, new Color(.95f, .92f, .82f)) })
            others.Add(Nature(name, name + "_BaseColor.jpg", name + "_Normal.jpg", name + "_Mask.png", smooth, tint));
        others.Add(Lit(World + "Materials/Glass.mat", null, null, null, .9f, new Color(.03f, .035f, .04f)));
        others.Add(Lit(World + "Materials/Steel.mat", null, null, null, .35f, new Color(.16f, .15f, .14f)));
        others.Add(Nature("Track", "Track_BaseColor.jpg", "Track_Normal.jpg", "Track_Mask.png", .4f, new Color(.92f, .86f, .78f)));
        Nature("Cliff", "Cliff_BaseColor.jpg", "Cliff_Normal.jpg", "Cliff_Mask.png", .8f);
        foreach (var name in new[] { "Meadow", "ForestFloor", "Mud", "Track" })
        {
            Texture(World + $"Textures/{name}_BaseColor.jpg", true);
            Texture(World + $"Textures/{name}_Normal.jpg", false, true);
            Texture(World + $"Textures/{name}_Mask.png", false);
        }
        foreach (var path in Directory.GetFiles(World + "Models", "*.fbx").Select(p => p.Replace('\\', '/')))
            Model(path, new[] { twigs, bark, grass, shrub, rock, trunk, brick, plaster }.Concat(others).ToArray());

        var sky = (TextureImporter)AssetImporter.GetAtPath(World + "Textures/Sky.exr");
        sky.maxTextureSize = 4096;
        sky.mipmapEnabled = false;
        sky.sRGBTexture = false;
        sky.wrapMode = TextureWrapMode.Repeat;
        sky.textureCompression = TextureImporterCompression.CompressedHQ;
        sky.SaveAndReimport();
        AssetDatabase.SaveAssets();
        return "art imported";
    }
}
