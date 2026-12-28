using System;
using System.Collections.Generic;
using System.Globalization;

namespace TankDestroyer.Core
{
    /// <summary>All player-facing texts. Source: texts.csv, "key;cs" per line.</summary>
    public sealed class TextTable
    {
        readonly Dictionary<string, string> _texts = new();

        public IEnumerable<string> Keys => _texts.Keys;
        /// <summary>What to write instead of "[Common/Engine]"; null = leave it as it is.</summary>
        public Func<string, string> KeyName { get; set; }
        public bool Has(string key) => _texts.ContainsKey(key);
        /// <summary>As it is in the table, with the marks of keys.</summary>
        public string Raw(string key) => _texts.TryGetValue(key, out var text) ? text : "#" + key;

        public static TextTable Parse(string csv)
        {
            var table = new TextTable();
            var lines = csv.TrimStart('\uFEFF').Split('\n');
            for (var i = 1; i < lines.Length; i++) // line 0 is the header
            {
                var line = lines[i].TrimEnd('\r');
                if (string.IsNullOrWhiteSpace(line)) continue;
                var split = line.IndexOf(';');
                if (split <= 0) throw new FormatException($"texts.csv line {i + 1}: expected 'key;text', got '{line}'");
                var key = line.Substring(0, split).Trim();
                if (!AddUnique(table._texts, key, line.Substring(split + 1)))
                    throw new FormatException($"texts.csv line {i + 1}: duplicate key '{key}'");
            }
            return table;
        }

        /// <summary>A missing key shows up as "#key" so it is noticed without breaking the game.</summary>
        public string Get(string key, params object[] args)
        {
            if (!_texts.TryGetValue(key, out var text)) return "#" + key;
            if (args.Length > 0) text = string.Format(CultureInfo.GetCultureInfo("cs-CZ"), text, args);
            return KeyName == null ? text : KeyNames.Fill(text, KeyName);
        }

        static bool AddUnique(Dictionary<string, string> texts, string key, string text)
        {
            if (texts.ContainsKey(key)) return false;
            texts.Add(key, text);
            return true;
        }
    }
}
