using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>The middle of the lower row at the gun: what is left of each ammunition and what it is for, the loaded one is a bright field, and how far the loading is.</summary>
    public sealed class AmmoBar : MonoBehaviour
    {
        public static readonly AmmoType[] Shown = { AmmoType.ArmorPiercing, AmmoType.Heat, AmmoType.HighExplosive, AmmoType.MachineGun };
        const float Column = 180, CellHeight = 128, LoadHeight = 48, StateWidth = 170;

        readonly TMP_Text[] _texts = new TMP_Text[Shown.Length];
        readonly Image[] _backs = new Image[Shown.Length];
        readonly ShapeGraphic[] _icons = new ShapeGraphic[Shown.Length];
        readonly (AmmoType loaded, int count)[] _drawn = new (AmmoType, int)[Shown.Length];
        TankTurret _turret;
        CrewStation _station;
        KeyCap _previous, _next;
        RectTransform _bar, _fill;
        TMP_Text _state;

        public RectTransform Panel { get; private set; }

        public System.Collections.Generic.IEnumerable<(Component place, AmmoType type)> Columns
        {
            get
            {
                for (var i = 0; i < Shown.Length; i++) yield return (_backs[i], Shown[i]);
            }
        }

        public string Text => string.Join("\n", System.Array.ConvertAll(_texts, t => t.text));
        public AmmoType Highlighted => _turret.Ammo.Loaded;
        /// <summary>1 = the gun can fire.</summary>
        public float Loaded { get; private set; }

        /// <summary>One sentence: "Tříštivá: na stavby, …"</summary>
        public static string Describe(AmmoType type, TextTable t) => $"{Name(type, t)}: {t.Get($"ammo.{type.ToString().ToLowerInvariant()}.detail")}";
        public static string Name(AmmoType type, TextTable t) => t.Get("ammo." + type.ToString().ToLowerInvariant());

        public void Init(CrewStation station)
        {
            _station = station;
            _turret = station.GetComponent<TankTurret>();
            Panel = Ui.Box("Ammo", transform, new Vector2(.5f, 0), new Vector2(0, 24), new Vector2(Column * Shown.Length, CellHeight + LoadHeight));
            for (var i = 0; i < Shown.Length; i++)
            {
                var cell = Ui.Rect("Cell", Panel, Vector2.zero, new Vector2(Column * i, LoadHeight), new Vector2(Column, CellHeight));
                _backs[i] = Ui.Fill(cell, Color.clear);
                _icons[i] = Ui.Shape("Icon", cell, new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(54, 24));
                _texts[i] = Ui.Label(cell, new Vector2(0, 6), Column, 20, 86, align: TextAlignmentOptions.Center);
                if (i > 0) Ui.Fill(Ui.Rect("Line", cell, Vector2.zero, Vector2.zero, new Vector2(1, CellHeight)), Ui.Line);
            }
            Ui.Fill(Ui.Rect("Line", Panel, Vector2.zero, new Vector2(0, LoadHeight), new Vector2(Column * Shown.Length, 1)), Ui.Line);
            _previous = new KeyCap(Panel, Vector2.zero, new Vector2(14, (LoadHeight - KeyCap.Height) / 2));
            _next = new KeyCap(Panel, Vector2.zero, Vector2.zero);
            _bar = Ui.Rect("Loading", Panel, Vector2.zero, Vector2.zero, new Vector2(100, 12));
            _fill = Ui.Rect("Fill", _bar, Vector2.zero, Vector2.zero, new Vector2(0, 12));
            Ui.Fill(_fill, Ui.Bright);
            Ui.Border(_bar, Ui.Line);
            _state = Ui.Label(Panel, new Vector2(-14, 0), StateWidth, 19, LoadHeight, Vector2.right, TextAlignmentOptions.Right);
            Ui.Border(Panel, Ui.Line);
            NameAll();
        }

        public void NameAll()
        {
            _previous.Show(Controls.Name("Gunner/AmmoPrevious", _station.Texts));
            _next.Show(Controls.Name("Gunner/AmmoNext", _station.Texts));
            _next.Box.anchoredPosition = new Vector2(14 + _previous.Width + 8, (LoadHeight - KeyCap.Height) / 2);
            var left = 14 + _previous.Width + 8 + _next.Width + 16;
            _bar.anchoredPosition = new Vector2(left, (LoadHeight - 12) / 2);
            _bar.sizeDelta = new Vector2(Column * Shown.Length - left - StateWidth - 30, 12);
            for (var i = 0; i < _drawn.Length; i++) _drawn[i] = (default, -1);
        }

        /// <param name="gun">State of the gun in words.</param>
        public void Show(bool shown, string gun, bool works)
        {
            Panel.gameObject.SetActive(shown);
            if (!shown) return;
            Loaded = works ? _turret.ReloadShare : 0;
            _fill.sizeDelta = new Vector2(_bar.sizeDelta.x * Loaded, 12);
            _state.text = gun;
            for (var i = 0; i < Shown.Length; i++)
            {
                var (type, now) = (Shown[i], (Highlighted, _turret.Ammo.Count(Shown[i])));
                if (now == _drawn[i]) continue;
                _drawn[i] = now;
                var chosen = type == Highlighted;
                var color = chosen ? Ui.Ink : now.Item2 == 0 ? Ui.Dim : Ui.Bright;
                _backs[i].color = chosen ? Ui.Bright : Color.clear;
                _texts[i].color = color;
                _texts[i].text = $"{Name(type, _station.Texts)}<size=28>\n<b>{now.Item2}</b></size>\n<size=15>{_station.Texts.Get($"ammo.{type.ToString().ToLowerInvariant()}.use")}";
                _icons[i].Clear();
                Icons.Shell(_icons[i], type, color);
            }
        }
    }
}
