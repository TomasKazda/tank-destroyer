using System.Collections.Generic;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>On the map: what the crew gunner has, what he may use and how far the loading is. A click on a row goes to its next permission.</summary>
    public sealed class CrewAmmoList : MonoBehaviour
    {
        const float Width = 400, RowHeight = 56, Title = 38, Left = 74;

        sealed class Row
        {
            public Image Back;
            public ShapeGraphic Icon;
            public TMP_Text Name, Use, Count;
            public bool? Chosen;
        }

        readonly Row[] _rows = new Row[AmmoBar.Shown.Length];
        CrewStation _station;
        TankTurret _turret;
        TMP_Text _title, _state;
        RectTransform _bar, _fill;

        public RectTransform Panel { get; private set; }

        public IEnumerable<(Component place, AmmoType type)> Columns
        {
            get
            {
                for (var i = 0; i < _rows.Length; i++) yield return (_rows[i].Back, AmmoBar.Shown[i]);
            }
        }

        internal static CrewAmmoList Add(Transform parent, CrewStation station)
        {
            var rect = Ui.Rect("CrewAmmo", parent, Vector2.one, new Vector2(-24, -84), new Vector2(Width, Title + AmmoBar.Shown.Length * RowHeight + 44));
            var list = rect.gameObject.AddComponent<CrewAmmoList>();
            list.Panel = rect;
            list._station = station;
            list._turret = station.GetComponent<TankTurret>();
            list._title = Ui.Label(rect, Vector2.zero, Width, 21, 30, Vector2.up);
            for (var i = 0; i < list._rows.Length; i++)
            {
                var box = Ui.Rect("Ammo" + i, rect, Vector2.up, new Vector2(0, -Title - i * RowHeight), new Vector2(Width, RowHeight));
                var row = list._rows[i] = new Row { Back = Ui.Fill(box, Color.clear) };
                Ui.Fill(Ui.Rect("Line", box, Vector2.up, Vector2.zero, new Vector2(Width, 1)), Ui.Line);
                row.Icon = Ui.Shape("Icon", box, new Vector2(0, .5f), new Vector2(38, 0), new Vector2(54, 24));
                row.Name = Ui.Label(box, new Vector2(Left, -4), 220, 20, 28, Vector2.up);
                row.Use = Ui.Label(box, new Vector2(Left, 4), 260, 18, 24);
                row.Count = Ui.Label(box, new Vector2(-12, 0), 90, 24, RowHeight, Vector2.right, TextAlignmentOptions.Right);
            }
            list._state = Ui.Label(rect, new Vector2(0, 2), 170, 18, 30);
            list._state.color = Ui.Dim;
            list._bar = Ui.Rect("Loading", rect, Vector2.right, new Vector2(0, 11), new Vector2(Width - 184, 12));
            list._fill = Ui.Rect("Fill", list._bar, Vector2.zero, Vector2.zero, new Vector2(0, 12));
            Ui.Fill(list._fill, Ui.Bright);
            Ui.Border(list._bar, Ui.Line);
            return list;
        }

        /// <param name="gun">State of the gun in words.</param>
        public void Show(string gun, bool works)
        {
            var t = _station.Texts;
            _title.text = $"<b>{t.Get("panel.title")}</b>";
            _state.text = gun;
            _fill.sizeDelta = new Vector2(_bar.sizeDelta.x * (works ? _turret.ReloadShare : 0), 12);
            for (var i = 0; i < _rows.Length; i++)
            {
                var (row, type) = (_rows[i], AmmoBar.Shown[i]);
                row.Name.text = AmmoBar.Name(type, t);
                row.Use.text = t.Get("use." + _turret.Ammo.Permission(type).ToString().ToLowerInvariant());
                row.Count.text = $"<b>{_turret.Ammo.Count(type)}</b>";
                var chosen = type == _turret.Ammo.Loaded;
                if (row.Chosen == chosen) continue;
                row.Chosen = chosen;
                row.Back.color = chosen ? Ui.Bright : Color.clear;
                row.Name.color = row.Count.color = chosen ? Ui.Ink : Ui.Bright;
                row.Use.color = chosen ? Ui.Ink : Ui.Dim;
                row.Icon.Clear();
                Icons.Shell(row.Icon, type, chosen ? Ui.Ink : Ui.Bright);
            }
        }

        public bool TakesClick(Vector2 pixel)
        {
            if (!Ui.Contains(Panel, pixel)) return false;
            for (var i = 0; i < _rows.Length; i++)
                if (Ui.Contains(_rows[i].Back, pixel))
                    _turret.Ammo.SetPermission(AmmoBar.Shown[i], (CrewUse)(((int)_turret.Ammo.Permission(AmmoBar.Shown[i]) + 1) % 3));
            return true;
        }
    }
}
