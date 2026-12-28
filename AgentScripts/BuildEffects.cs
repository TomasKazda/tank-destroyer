using System.IO;
using System.Linq;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;

/// <summary>Materials of the effects and the bank of sounds. Safe to run again.</summary>
public static class BuildEffects
{
    const string Pictures = "Assets/Art/Effects/", Ready = "Assets/Game/Resources/Effects/", Sounds = "Assets/Art/Sounds/";

    static void Paint(string name, string shader, string picture, System.Action<Material> set = null)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(Pictures + picture + ".png");
        importer.sRGBTexture = picture is "TrackMark" or "Scorch";
        importer.alphaIsTransparency = false;
        importer.anisoLevel = picture is "TrackMark" or "Scorch" ? 8 : 1;
        importer.wrapMode = picture == "TrackMark" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
        if (AssetDatabase.WriteImportSettingsIfDirty(importer.assetPath)) importer.SaveAndReimport();
        var path = Ready + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!m) AssetDatabase.CreateAsset(m = new Material(Shader.Find(shader)), path);
        m.shader = Shader.Find(shader);
        m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Pictures + picture + ".png"));
        set?.Invoke(m);
        EditorUtility.SetDirty(m);
    }

    static SoundBank.Entry Entry(string key, SoundGroup group, float volume, float near = 8, float far = 900)
    {
        var clips = Directory.GetFiles(Sounds, "*.ogg").Select(f => f.Replace('\\', '/')).Where(f => System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileNameWithoutExtension(f), $"^{key}(_\\d)?$")).OrderBy(f => f, System.StringComparer.Ordinal).ToArray();
        if (clips.Length == 0) throw new System.Exception("no sound for " + key);
        foreach (var file in clips)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(file);
            importer.forceToMono = true;
            var settings = importer.defaultSampleSettings;
            var seconds = AssetDatabase.LoadAssetAtPath<AudioClip>(file).length;
            (settings.loadType, settings.compressionFormat, settings.quality) = seconds > 10 ? (AudioClipLoadType.Streaming, AudioCompressionFormat.Vorbis, .6f)
                : seconds > 1 ? (AudioClipLoadType.CompressedInMemory, AudioCompressionFormat.Vorbis, .8f) : (AudioClipLoadType.DecompressOnLoad, AudioCompressionFormat.ADPCM, 1);
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            if (AssetDatabase.WriteImportSettingsIfDirty(file)) importer.SaveAndReimport();
        }
        return new SoundBank.Entry { Key = key, Group = group, Volume = volume, Near = near, Far = far, Clips = clips.Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray() };
    }

    public static string Run()
    {
        Directory.CreateDirectory(Ready);
        AssetDatabase.Refresh();
        Paint("Smoke", "Tank Destroyer/Smoke", "Smoke");
        Paint("Fire", "Tank Destroyer/Smoke", "Smoke", m => m.SetFloat("_Hot", 1));
        Paint("Glow", "Tank Destroyer/Glow", "Glow");
        Paint("TrackMark", "Tank Destroyer/Ground Mark", "TrackMark", m => m.SetColor("_Color", new Color(.3f, .235f, .155f)));
        Paint("Scorch", "Tank Destroyer/Ground Mark", "Scorch", m => m.SetColor("_Color", new Color(.5f, .45f, .4f)));

        const string path = "Assets/Game/Resources/Sounds.asset";
        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(path);
        if (!bank) AssetDatabase.CreateAsset(bank = ScriptableObject.CreateInstance<SoundBank>(), path);
        const SoundGroup battle = SoundGroup.Battle, around = SoundGroup.Surroundings, signal = SoundGroup.Signals;
        bank.Entries = new[]
        {
            Entry("EngineIdle", battle, .5f, 5, 180), Entry("EngineDrive", battle, .6f, 6, 320), Entry("Tracks", battle, .5f, 6, 260), Entry("OtherEngine", battle, .75f, 9, 420), Entry("EngineStart", battle, .8f, 6, 250), Entry("EngineStop", battle, .7f, 6, 250),
            Entry("EngineFail", battle, .8f, 6, 250), Entry("TurretLoop", battle, .28f, 3, 60), Entry("TurretStop", battle, .22f, 3, 60),
            Entry("CannonFire", battle, 1, 26, 1800), Entry("CannonFar", battle, .95f, 120, 2500), Entry("Reload", battle, .5f, 3, 40), Entry("ReloadDone", battle, .55f, 3, 40), Entry("MachineGun", battle, .7f, 14, 1000), Entry("MachineGunEnd", battle, .7f, 14, 1000),
            Entry("MissileFire", battle, .95f, 22, 1600), Entry("MissileFly", battle, .8f, 9, 500), Entry("Explosion", battle, .9f, 22, 1500), Entry("ExplosionBig", battle, 1, 45, 2400), Entry("ExplosionFar", battle, .9f, 110, 2500), Entry("HitGround", battle, .8f, 15, 900),
            Entry("Ricochet", battle, .8f, 12, 700), Entry("ArmorHit", battle, .9f, 16, 900), Entry("Penetration", battle, 1, 20, 1100), Entry("HitInside", battle, 1, 10, 100), Entry("Pebble", battle, .35f, 6, 200), Entry("Splash", battle, .7f, 12, 600), Entry("PoleFalls", battle, .8f, 9, 300),
            Entry("Repair", battle, .5f, 4, 60), Entry("Fire", around, .8f, 7, 170), Entry("Wind", around, .9f), Entry("Birds", around, .9f),
            Entry("RadioIn", signal, .35f), Entry("Warning", signal, .3f), Entry("Click", signal, .45f), Entry("Buy", signal, .6f), Entry("Mark", signal, .5f), Entry("Won", signal, .55f), Entry("Lost", signal, .55f)
        };
        EditorUtility.SetDirty(bank);
        AssetDatabase.SaveAssets();
        return $"effects and {bank.Entries.Length} sounds ready";
    }
}
