using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class LanguageTableTests
    {
        static readonly TextTable Czech = TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text);
        static TextTable Table(string file) => TextTable.Parse(Resources.Load<TextAsset>("Texts/" + file).text);
        static string Marks(string text) => string.Join(" ", Regex.Matches(text, @"\{\d[^}]*\}|\[[A-Z][^\]]*\]").Select(m => m.Value).OrderBy(m => m));

        [Test] public void Every_language_has_every_text_with_the_same_numbers_and_keys([Values("en", "ru", "uk")] string file)
        {
            var table = Table(file); var wanted = Czech.Keys.Where(k => !k.StartsWith("log.")).ToArray(); CollectionAssert.IsEmpty(wanted.Except(table.Keys), "missing"); CollectionAssert.IsEmpty(table.Keys.Except(wanted), "not used any more");
            CollectionAssert.IsEmpty(wanted.Where(k => Marks(Czech.Raw(k)) != Marks(table.Raw(k)) || Czech.Raw(k).Count(c => c == '|') != table.Raw(k).Count(c => c == '|')));
        }

        [Test] public void Font_has_every_letter([Values(null, "en", "ru", "uk")] string file)
        {
            var font = Resources.Load<TMP_FontAsset>("Fonts/Hud SDF"); Assert.IsNotNull(font, "run AgentScripts/BuildHudFont.cs"); var table = file == null ? Czech : Table(file); var letters = new HashSet<char>(table.Keys.SelectMany(table.Raw).Concat(Languages.All.SelectMany(l => l.name))); CollectionAssert.IsEmpty(letters.Where(c => c >= ' ' && !font.HasCharacter(c, true)));
        }

        [Test] public void Font_is_baked_and_borrows_only_the_arrows()
        {
            var font = Resources.Load<TMP_FontAsset>("Fonts/Hud SDF"); Assert.IsNotNull(font, "run AgentScripts/BuildHudFont.cs"); Assert.AreEqual(AtlasPopulationMode.Static, font.atlasPopulationMode);
            foreach (var c in "ĚščřžŮҐєЇыЭ0°×") Assert.IsTrue(font.HasCharacter(c), c.ToString()); foreach (var c in "←↑→↓") { Assert.IsFalse(font.characterTable.Any(x => x.unicode == c), "HasCharacter remembers what was once found in the other font"); Assert.IsTrue(font.HasCharacter(c, true), c.ToString()); }
        }

        [Test] public void Numbers_are_written_as_the_language_does()
        { var table = TextTable.Parse("key;cs\na;{0:0.0}"); Assert.AreEqual("1,5", table.Get("a", 1.5f)); table.Become(TextTable.Parse("key;en\na;{0:0.0}"), "en-GB"); Assert.AreEqual("1.5", table.Get("a", 1.5f)); table.Become(table, "ru-RU"); Assert.AreEqual("1,5", table.Get("a", 1.5f)); table.Become(table, "xx-nonsense-1234567890"); Assert.AreEqual("1.5", table.Get("a", 1.5f)); }

        [Test] public void Language_of_Windows_decides_the_first_time()
        { Assert.AreEqual(Language.Czech, Languages.Suitable(SystemLanguage.Slovak)); Assert.AreEqual(Language.Czech, Languages.Suitable(SystemLanguage.Czech)); Assert.AreEqual(Language.Russian, Languages.Suitable(SystemLanguage.Belarusian)); Assert.AreEqual(Language.Ukrainian, Languages.Suitable(SystemLanguage.Ukrainian)); Assert.AreEqual(Language.English, Languages.Suitable(SystemLanguage.German)); Assert.AreEqual(Language.English, Languages.Suitable(SystemLanguage.Unknown)); }

        [Test] public void Keys_of_a_Cyrillic_keyboard_have_short_Latin_names()
        { foreach (var (key, name) in new[] { ("w", "W"), ("leftBracket", "["), ("semicolon", ";"), ("quote", "'"), ("comma", ","), ("period", "."), ("backquote", "`"), ("backslash", "\\") }) Assert.AreEqual(name, Controls.LatinName(key)); }

        [Test] public void Settings_without_a_language_or_with_nonsense_mean_the_one_of_Windows()
        { Assert.AreEqual(Language.Auto, GameSettings.Parse("{\"Volume\": 1}").Language); Assert.AreEqual(Language.Auto, GameSettings.Parse("{\"Language\": 77}").Language); Assert.AreEqual(Language.Russian, GameSettings.Parse("{\"Language\": 3}").Language); }
    }
}
