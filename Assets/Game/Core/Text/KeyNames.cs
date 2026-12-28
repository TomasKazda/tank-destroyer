using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace TankDestroyer.Core
{
    /// <summary>
    /// Texts never name a key themselves, the player may change it. They say "[Common/Engine]" or "[Driver/Drive:up]"
    /// and the game fills in what the player really has to press.
    /// </summary>
    public static class KeyNames
    {
        static readonly Regex Mark = new(@"\[([A-Z][A-Za-z0-9]*/[A-Za-z0-9]+(?::[a-z]+)?)\]");

        public static string Fill(string text, Func<string, string> name) =>
            text.IndexOf('[') < 0 ? text : Mark.Replace(text, m => name(m.Groups[1].Value));

        public static IEnumerable<string> In(string text)
        {
            foreach (Match m in Mark.Matches(text)) yield return m.Groups[1].Value;
        }

        /// <summary>"[Gunner/AmmoNext] další munice | [Gunner/FireCannon] výstřel": the keys and what they do. Several keys may stand together.</summary>
        public static List<(string[] keys, string label)> Rows(string text)
        {
            var rows = new List<(string[], string)>();
            foreach (var part in text.Split('|'))
            {
                var keys = new List<string>(In(part)).ToArray();
                var label = Mark.Replace(part, "").Trim();
                if (keys.Length > 0 || label.Length > 0) rows.Add((keys, label));
            }
            return rows;
        }
    }
}
