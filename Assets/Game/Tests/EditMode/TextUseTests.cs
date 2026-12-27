using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class TextUseTests
    {
        static readonly TextTable Texts = TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text);

        [Test] public void Every_text_used_in_the_code_exists()
        {
            var used = Directory.GetFiles("Assets/Game", "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains("Tests")).SelectMany(f => Regex.Matches(File.ReadAllText(f), "(?:Get|Announce)\\(\"([a-z0-9_.]+)\"[,)]").Select(m => m.Groups[1].Value)).Distinct().ToArray();
            Assert.Greater(used.Length, 20); CollectionAssert.IsEmpty(used.Except(Texts.Keys));
        }

        [Test] public void Every_zone_ammunition_outcome_and_permission_has_a_name()
        {
            var keys = Names<ArmorZone>("zone.").Concat(Names<HitOutcome>("hit.")).Concat(Names<HitOutcome>("target.")).Concat(Names<CrewUse>("use.")).Concat(Names<AmmoType>("ammo.").Where(k => k != "ammo.missile"));
            CollectionAssert.IsEmpty(keys.Except(Texts.Keys));
        }

        static System.Collections.Generic.IEnumerable<string> Names<T>(string prefix) => Enum.GetNames(typeof(T)).Select(n => prefix + n.ToLowerInvariant());
    }
}
