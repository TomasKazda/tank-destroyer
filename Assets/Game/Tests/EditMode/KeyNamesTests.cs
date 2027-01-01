using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TankDestroyer.Tests
{
    public class KeyNamesTests
    {
        static InputActionAsset Asset => AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Game/Input/TankControls.inputactions");
        static TextTable Texts { get { Controls.Use(Asset); return Controls.Attach(TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text)); } }

        [Test] public void Marks_are_filled_and_other_brackets_stay() => Assert.AreEqual("Stiskni <X>, [ne] a <Drive:up>", KeyNames.Fill("Stiskni [Common/Engine], [ne] a [Driver/Drive:up]", id => id == "Common/Engine" ? "<X>" : "<" + id.Split('/')[1] + ">"));

        [Test] public void Rows_split_keys_from_words()
        { var rows = KeyNames.Rows("[Gunner/AmmoNext] další munice | [Driver/Drive:left] [Driver/Drive:right] zatáčení | jen text"); Assert.AreEqual(3, rows.Count); Assert.AreEqual("další munice", rows[0].label); CollectionAssert.AreEqual(new[] { "Driver/Drive:left", "Driver/Drive:right" }, rows[1].keys); Assert.IsEmpty(rows[2].keys); Assert.AreEqual("jen text", rows[2].label); }

        [TestCase("Common/Engine", "X")] [TestCase("Common/Role2", "2")] [TestCase("Driver/Brake", "mezerník")] [TestCase("Driver/Drive:up", "W")] [TestCase("Common/ToggleView", "Tab")] [TestCase("System/Help", "F1")] [TestCase("Gunner/FireCannon", "levé tlačítko")] [TestCase("Common/PanelUp", "šipka nahoru")]
        public void Default_keys_have_czech_names(string id, string name) => Assert.AreEqual(name, Controls.Name(id, Texts));

        [Test] public void Every_mark_in_the_texts_is_a_real_key()
        { var texts = Texts; foreach (var key in texts.Keys) { StringAssert.DoesNotMatch(@"\[[A-Z]\w*/", texts.Get(key), key); foreach (var id in KeyNames.In(texts.Raw(key))) { var name = Controls.Name(id, texts); Assert.AreNotEqual("?", name, $"{key}: {id}"); StringAssert.DoesNotContain("#", name, $"{key}: {id}"); } } Assert.Greater(texts.Keys.Count(k => KeyNames.In(texts.Raw(k)).Any()), 15); }

        [Test] public void No_text_names_a_changeable_key_itself()
        { var texts = Texts; var bad = texts.Keys.Where(k => !k.StartsWith("key.") && !k.StartsWith("settings.") && !k.EndsWith(".mark") /* letters on a scale */ && System.Text.RegularExpressions.Regex.IsMatch(texts.Raw(k), @"(^|[ (|,])([XHFTRCGWSADQE]|Tab|F1|mezerník)([ ,|)]|$)")).Select(k => $"{k}: {texts.Raw(k)}").ToArray(); CollectionAssert.IsEmpty(bad); }
    }
}
