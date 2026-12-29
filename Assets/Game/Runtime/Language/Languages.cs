using System;
using System.Collections.Generic;
using System.Linq;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>
    /// The languages of the game. Czech is the original and the table everybody holds; choosing another language changes its
    /// contents, so whatever is written next is in the new one.
    /// </summary>
    public static class Languages
    {
        const int Remembered = 400;

        /// <summary>Own name of the language, the file in Resources/Texts and how numbers are written.</summary>
        public static readonly (Language id, string name, string file, string culture)[] All =
        {
            (Language.Czech, "Čeština", null, "cs-CZ"), (Language.English, "English", "en", "en-GB"), (Language.Russian, "Русский", "ru", "ru-RU"), (Language.Ukrainian, "Українська", "uk", "uk-UA")
        };

        static readonly List<WeakReference<TextTable>> Tables = new();
        static readonly Dictionary<string, (string key, object[] args)> Said = new();
        static readonly Queue<string> Order = new();
        static TextTable _czech;

        public static Language Used { get; private set; } = Language.Czech;
        /// <summary>The original table, whatever the player reads.</summary>
        public static TextTable Czech => _czech;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void Forget()
        {
            Tables.Clear();
            Said.Clear();
            Order.Clear();
            _czech = null;
            Used = Language.Czech;
        }

        /// <summary>In the editor always Czech, so that tests do not depend on the computer.</summary>
        public static Language Suitable() => Application.isEditor ? Language.Czech : Suitable(Application.systemLanguage);

        internal static Language Suitable(SystemLanguage windows) => windows switch
        {
            SystemLanguage.Czech or SystemLanguage.Slovak => Language.Czech, SystemLanguage.Russian or SystemLanguage.Belarusian => Language.Russian, SystemLanguage.Ukrainian => Language.Ukrainian, _ => Language.English
        };

        public static string NameOf(Language language) => Array.Find(All, l => l.id == language).name;

        /// <summary>The table for a part of the game, in the language of the player.</summary>
        public static TextTable Open(TextAsset czech)
        {
            _czech ??= Controls.Attach(TextTable.Parse(czech.text));
            var table = Controls.Attach(TextTable.Parse(czech.text));
            Used = Chosen;
            Fill(table);
            Tables.RemoveAll(t => !t.TryGetTarget(out _));
            Tables.Add(new WeakReference<TextTable>(table));
            return table;
        }

        static Language Chosen => SettingsFile.Current.Language == Language.Auto ? Suitable() : SettingsFile.Current.Language;

        /// <summary>What the player has chosen, everywhere at once.</summary>
        public static void Apply()
        {
            if (Used == Chosen) return;
            Used = Chosen;
            foreach (var table in Tables)
                if (table.TryGetTarget(out var target)) Fill(target);
            Controls.Announce(); // whoever has written a text down writes it again
        }

        static void Fill(TextTable table)
        {
            var (_, _, file, culture) = Array.Find(All, l => l.id == Used);
            table.Become(file == null ? _czech : TextTable.Parse(Resources.Load<TextAsset>("Texts/" + file).text), culture);
            table.Given = file == null ? null : Remember;
        }

        // --- the record of the session is always Czech -------------------------------------
        static void Remember(string text, string key, object[] args)
        {
            if (text.Length < 3) return;
            var known = Said.TryGetValue(text, out var before);
            if (known && before.key == key) return;
            Said[text] = (key, Array.ConvertAll(args, a => a is string s && Said.TryGetValue(s, out var inner) ? Again(inner) : a)); // of two equal texts the later one was meant
            if (known) return;
            Order.Enqueue(text);
            if (Order.Count > Remembered) Said.Remove(Order.Dequeue());
        }

        /// <summary>For a text that was changed after it came from the table.</summary>
        public static void Means(string text, string czech)
        {
            if (Used != Language.Czech && _czech != null) Remember(text, null, new object[] { czech });
        }

        /// <summary>What the player has just read, in Czech. A sentence put together from several texts is translated piece by piece.</summary>
        public static string InCzech(string text)
        {
            if (Used == Language.Czech || _czech == null) return text;
            if (Said.TryGetValue(text, out var whole)) return Again(whole);
            foreach (var piece in Said.Keys.Where(text.Contains).OrderByDescending(p => p.Length).ToArray())
                if (text.Contains(piece)) text = text.Replace(piece, Again(Said[piece]));
            return text;
        }

        static string Again((string key, object[] args) said) => said.key == null ? (string)said.args[0] : _czech.Get(said.key, said.args);
    }
}
