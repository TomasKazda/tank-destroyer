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

        /// <summary>The controls of the game. Called by whoever has them, more calls do nothing.</summary>
        public static void Use(InputActionAsset source)
        {
            if (_mine && _source == source) return;
            _source = source;
            _mine = Object.Instantiate(source);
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
                _mine.RemoveAllBindingOverrides();
                if (!string.IsNullOrEmpty(value)) _mine.LoadBindingOverridesFromJson(value);
                Changed?.Invoke();
            }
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
            if (key.Length == 1 && char.IsLetter(key[0])) // the letter printed on the key, Y and Z change places on a Czech keyboard
                return InputSystem.FindControl(path)?.displayName is { Length: 1 } printed && char.IsLetter(printed[0]) ? printed.ToUpperInvariant() : key.ToUpperInvariant();
            if (key.Length == 1 || key[0] == 'f' && char.IsDigit(key[^1])) return key.ToUpperInvariant();
            var name = "key." + key.ToLowerInvariant();
            return texts.Has(name) ? texts.Get(name) : InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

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

        internal static IEnumerable<InputActionMap> Maps => _mine.actionMaps;
    }
}
