using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>What is left of each ammunition, the loaded one highlighted.</summary>
    public sealed class AmmoBar : MonoBehaviour
    {
        public static readonly AmmoType[] Shown = { AmmoType.ArmorPiercing, AmmoType.Heat, AmmoType.HighExplosive, AmmoType.MachineGun };
        const float Column = 150;

        readonly TMP_Text[] _texts = new TMP_Text[Shown.Length];
        TankTurret _turret;
        CrewStation _station;
        RectTransform _underline;

        public RectTransform Panel { get; private set; }

        public System.Collections.Generic.IEnumerable<(Component place, AmmoType type)> Columns
        {
            get
            {
                for (var i = 0; i < Shown.Length; i++) yield return (_texts[i], Shown[i]);
            }
        }

        public string Text => string.Join("\n", System.Array.ConvertAll(_texts, t => t.text));
        public AmmoType Highlighted => _turret.Ammo.Loaded;

        /// <summary>One sentence: "Tříštivá: na stavby, …"</summary>
        public static string Describe(AmmoType type, TextTable t) => $"{Name(type, t)}: {t.Get($"ammo.{type.ToString().ToLowerInvariant()}.detail")}";
        public static string Name(AmmoType type, TextTable t) => t.Get("ammo." + type.ToString().ToLowerInvariant());

        public void Init(CrewStation station)
        {
            _station = station;
            _turret = station.GetComponent<TankTurret>();
            var panel = Panel = Ui.Box("Ammo", transform, new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(Column * Shown.Length, 112));
            for (var i = 0; i < Shown.Length; i++)
                _texts[i] = Ui.Label(panel, new Vector2(Column * i, 10), Column, 20, 96, align: TextAlignmentOptions.Center);
            _underline = Ui.Rect("Loaded", panel, Vector2.zero, Vector2.zero, new Vector2(Column - 16, 3));
            Ui.Fill(_underline, Ui.Accent);
        }

        void LateUpdate()
        {
            for (var i = 0; i < Shown.Length; i++)
            {
                var type = Shown[i];
                _texts[i].text = $"{Name(type, _station.Texts)}\n<b>{_turret.Ammo.Count(type)}</b>\n<size=15><alpha=#AA>{_station.Texts.Get($"ammo.{type.ToString().ToLowerInvariant()}.use")}";
                _texts[i].color = type == Highlighted ? Ui.Accent : _turret.Ammo.Count(type) == 0 ? Ui.Dim : Ui.Bright;
                if (type == Highlighted) _underline.anchoredPosition = new Vector2(Column * i + 8, 6);
            }
        }
    }
}
