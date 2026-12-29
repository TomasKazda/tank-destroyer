using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace TankDestroyer.Game
{
    /// <summary>The keys as the player has them, and their names for the texts.</summary>
    public static class Controls
    {
        static InputActionAsset _source, _mine;

        /// <summary>Keys were changed, everybody with a copy of their own takes them over.</summary>
        public static event Action Changed;
        /// <summary>The names of the keys have changed without the keys: another language.</summary>
        internal static void Announce() => Changed?.Invoke();

        /// <summary>The controls of the game. Called by whoever has them, more calls do nothing.</summary>
        public static void Use(InputActionAsset source)
        {
            if (_mine && _source == source) return;
            _source = source;
            _mine = Object.Instantiate(source);
            Load(SettingsFile.Current.Keys);
        }

        /// <summary>A copy with the player's keys, to be enabled and thrown away by its owner.</summary>
        public static InputActionAsset Copy(InputActionAsset source)
        {
            Use(source);
            var copy = Object.Instantiate(source);
            TakeOver(copy);
            return copy;
        }

        public static void TakeOver(InputActionAsset copy) => copy.LoadBindingOverridesFromJson(Overrides);

        /// <summary>Only what differs from the default keys, for the settings.</summary>
        public static string Overrides
        {
            get => _mine ? _mine.SaveBindingOverridesAsJson() : "";
            set
            {
                Load(value);
                Changed?.Invoke();
            }
        }

        /// <summary>How many actions the player has moved to another key.</summary>
        public static int ChangedCount
        {
            get
            {
                var count = 0;
                foreach (var (id, _) in Changeable)
                    if (Find(id) is { } found && !string.IsNullOrEmpty(found.action.bindings[found.binding].overridePath)) count++;
                return count;
            }
        }

        static void Load(string keys)
        {
            _mine.RemoveAllBindingOverrides();
            if (string.IsNullOrEmpty(keys)) return;
            try
            {
                _mine.LoadBindingOverridesFromJson(keys);
            }
            catch (Exception e) when (e is ArgumentException or FormatException or InvalidOperationException or NullReferenceException)
            {
                _mine.RemoveAllBindingOverrides(); // nonsense in the file
            }
            PartClashing();
        }

        /// <summary>A newer version may have put something new on a key the player already uses. The changed keys give way.</summary>
        static void PartClashing()
        {
            foreach (var one in new List<string>(All))
            {
                if (!Clash()) return;
                if (Find(one) is { } found && !string.IsNullOrEmpty(found.action.bindings[found.binding].overridePath) && Clashes(one)) found.action.RemoveBindingOverride(found.binding);
            }
            if (Clash()) _mine.RemoveAllBindingOverrides();
        }

        static bool Clashes(string id)
        {
            foreach (var other in All)
                if (other != id && Meet(other, id) && Path(other) == Path(id)) return true;
            return false;
        }

        /// <summary>What the player may change, in the order of the screen, and what changes with it.</summary>
        public static readonly (string id, string[] twins)[] Changeable =
        {
            ("Common/Role1", null), ("Common/Role2", null), ("Common/Role3", null), ("Common/ToggleView", null), ("Common/Engine", null), ("Common/Hold", null), ("Common/FireMode", null),
            ("Common/Follow", null), ("Common/Repair", null), ("Common/CrewPanel", null), ("System/Help", null),
            ("Driver/Drive:up", new[] { "Map/Pan:up" }), ("Driver/Drive:down", new[] { "Map/Pan:down" }), ("Driver/Drive:left", new[] { "Map/Pan:left" }), ("Driver/Drive:right", new[] { "Map/Pan:right" }),
            ("Driver/Brake", null), ("Driver/ModeDown", null), ("Driver/ModeUp", null), ("Gunner/FireMachineGun", null), ("Gunner/AmmoPrevious", null), ("Gunner/AmmoNext", null), ("Map/AcceptRoute", new[] { "Periscope/DriveThere" })
        };

        /// <summary>Keys with a fixed place that others must not take in the same seat.</summary>
        static readonly string[] Fixed = { "Map/ClearRoute", "Periscope/ClearRoute" };
        /// <summary>Move with nobody: the arrows of the panels work in every seat.</summary>
        static readonly string[] Rooted = { "Common/PanelUp", "Common/PanelDown", "Common/PanelLeft", "Common/PanelRight" };

        static string Path(string id) => Find(id) is { } found ? found.action.bindings[found.binding].effectivePath : null;

        /// <summary>Both work at the same time: in one seat, or one of them in every seat.</summary>
        static bool Meet(string a, string b)
        {
            string x = a[..a.IndexOf('/')], y = b[..b.IndexOf('/')];
            return x == y || x is "Common" or "System" || y is "Common" or "System";
        }

        static IEnumerable<string> All
        {
            get
            {
                foreach (var (id, twins) in Changeable)
                {
                    yield return id;
                    if (twins == null) continue;
                    foreach (var twin in twins) yield return twin;
                }
                foreach (var id in Fixed) yield return id;
                foreach (var id in Rooted) yield return id;
            }
        }

        static IEnumerable<string> With(string id)
        {
            yield return id;
            foreach (var (key, twins) in Changeable)
                if (key == id && twins != null)
                    foreach (var twin in twins) yield return twin;
        }

        /// <summary>
        /// Gives an action another key. Whoever had that key in the same seat gets the old one, so no action is ever left without a key.
        /// </summary>
        /// <param name="others">Who had the key: exchanged when it worked, in the way when it did not.</param>
        /// <returns>False when an exchange would only move the trouble elsewhere. Nothing has changed then.</returns>
        public static bool Rebind(string id, string path, out string[] others)
        {
            others = Array.Empty<string>();
            var old = Path(id);
            if (old == path) return true;
            var before = Overrides;
            var losers = new List<string>();
            foreach (var one in All)
                foreach (var mine in With(id))
                    if (one != mine && !losers.Contains(one) && Path(one) == path && Meet(one, mine)) losers.Add(one);
            others = losers.ConvertAll(Owner).ToArray();
            others = Array.FindAll(others, o => o != id);
            if (losers.Exists(l => Array.IndexOf(Rooted, l) >= 0)) return false;
            foreach (var mine in With(id)) Put(mine, path);
            foreach (var loser in losers)
                foreach (var one in With(Owner(loser))) Put(one, old);
            if (!Clash())
            {
                Changed?.Invoke();
                return true;
            }
            Load(before);
            return false;
        }

        static string Owner(string id)
        {
            foreach (var (key, twins) in Changeable)
                if (twins != null && Array.IndexOf(twins, id) >= 0) return key;
            return id;
        }

        static void Put(string id, string path)
        {
            if (Find(id) is { } found) found.action.ApplyBindingOverride(found.binding, path);
        }

        /// <summary>Two actions of one seat on the same key.</summary>
        internal static bool Clash()
        {
            var all = new List<string>(All);
            for (var i = 0; i < all.Count; i++)
                for (var k = i + 1; k < all.Count; k++)
                    if (Meet(all[i], all[k]) && Path(all[i]) == Path(all[k])) return true;
            return false;
        }

        /// <summary>Texts of this table name the player's keys from now on.</summary>
        public static TextTable Attach(TextTable texts)
        {
            texts.KeyName = id => Name(id, texts);
            return texts;
        }

        /// <param name="id">"Common/Engine", or "Driver/Drive:up" for one direction.</param>
        public static string Name(string id, TextTable texts)
        {
            if (!_mine || Find(id) is not { } found) return "?";
            return Name(found.action.bindings[found.binding].effectivePath, id, texts);
        }

        static string Name(string path, string id, TextTable texts)
        {
            if (string.IsNullOrEmpty(path)) return "?";
            var key = path[(path.LastIndexOf('/') + 1)..];
            if (path.StartsWith("<Mouse>")) return texts.Get("key.mouse." + key.ToLowerInvariant());
            if (key.Length == 1 && char.IsDigit(key[0])) return key; // the upper row says + ě š on a Czech keyboard
            var name = "key." + key.ToLowerInvariant();
            if (texts.Has(name)) return texts.Get(name);
            var printed = InputSystem.FindControl(path)?.displayName; // Y and Z change places there, and there are Ů and Ú
            if (!string.IsNullOrEmpty(printed) && printed[0] is >= '\u0400' and <= '\u052F') return LatinName(key); // Russian and Ukrainian keys carry both alphabets, everybody says WASD
            return string.IsNullOrEmpty(printed) ? key.ToUpperInvariant() : printed.Length == 1 ? printed.ToUpperInvariant() : printed;
        }

        internal static string LatinName(string key) => key switch
        {
            "leftBracket" => "[", "rightBracket" => "]", "semicolon" => ";", "quote" => "'", "comma" => ",", "period" => ".", "slash" => "/", "backslash" => "\\", "backquote" => "`", "minus" => "-", "equals" => "=",
            _ => key.ToUpperInvariant()
        };

        internal static (InputAction action, int binding)? Find(string id) => _mine ? Find(_mine, id) : null;

        static (InputAction action, int binding)? Find(InputActionAsset asset, string id)
        {
            var colon = id.IndexOf(':');
            var action = asset.FindAction(colon < 0 ? id : id[..colon]);
            if (action == null) return null;
            for (var i = 0; i < action.bindings.Count; i++)
                if (colon < 0 ? !action.bindings[i].isComposite : action.bindings[i].isPartOfComposite && action.bindings[i].name == id[(colon + 1)..]) return (action, i);
            return null;
        }

        /// <summary>For tests: the default keys again.</summary>
        internal static void Forget()
        {
            if (_mine) Object.DestroyImmediate(_mine);
            _source = _mine = null;
        }
    }
}
