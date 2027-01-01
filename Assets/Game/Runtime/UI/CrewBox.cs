using System;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Lower left corner: who sits where, what everyone does and when the gunner may fire. The seat of the player is a bright field.</summary>
    public sealed class CrewBox : MonoBehaviour
    {
        const float Width = 470, Row = 64, FireRow = 50, Left = 56;

        sealed class Seat
        {
            public RectTransform Box;
            public Image Back;
            public KeyCap Key;
            public TMP_Text Name, Line;
        }

        readonly Seat[] _seats = new Seat[3];
        CrewStation _station;
        AutoGunner _gunner;
        KeyCap _fireKey;
        TMP_Text _fireTitle;
        int _player = -1;

        public RectTransform Panel { get; private set; }
        internal Selector Fire { get; private set; }
        public string LineOf(CrewRole role) => _seats[(int)role].Line.text;
        public string Text => string.Join("\n", Array.ConvertAll(_seats, s => $"{s.Name.text}: {s.Line.text}"));
        internal TMP_Text Line(CrewRole role) => _seats[(int)role].Line;
        internal Component Place(CrewRole role) => _seats[(int)role].Box;

        public void Init(CrewStation station)
        {
            _station = station;
            _gunner = station.GetComponent<AutoGunner>();
            Panel = Ui.Pane("Crew", transform, Vector2.zero, new Vector2(24, 24), new Vector2(Width, 3 * Row + FireRow));
            for (var i = 0; i < _seats.Length; i++)
            {
                var box = Ui.Rect("Seat" + (i + 1), Panel, Vector2.up, new Vector2(0, -i * Row), new Vector2(Width, Row));
                var seat = _seats[i] = new Seat { Box = box, Back = Ui.Fill(box, Color.clear) };
                seat.Key = new KeyCap(box, new Vector2(0, .5f), new Vector2(14, 0));
                seat.Name = Ui.Label(box, new Vector2(Left, -6), Width - Left - 12, 21, 28, Vector2.up);
                seat.Line = Ui.Label(box, new Vector2(Left, 7), Width - Left - 12, 18, 26);
                Ui.Fill(Ui.Rect("Line", box, Vector2.zero, Vector2.zero, new Vector2(Width, 1)), Ui.Line);
            }
            _fireKey = new KeyCap(Panel, Vector2.zero, new Vector2(14, (FireRow - KeyCap.Height) / 2));
            _fireTitle = Ui.Label(Panel, new Vector2(Left, 0), 110, 19, FireRow);
            _fireTitle.color = Ui.Dim;
            Fire = new Selector(Panel, Vector2.right, new Vector2(-14, (FireRow - 32) / 2), 3, 310);
            NameAll();
        }

        /// <summary>Other keys or another language.</summary>
        public void NameAll()
        {
            var t = _station.Texts;
            for (var i = 0; i < _seats.Length; i++) _seats[i].Key.Show(Controls.Name("Common/Role" + (i + 1), t));
            _fireKey.Show(Controls.Name("Common/FireMode", t));
            _fireTitle.text = t.Get("fire.title");
            Fire.Name(t.Get("fire.hold.short"), t.Get("fire.defend.short"), t.Get("fire.free.short"));
            _player = -1;
        }

        public void Show(string driver, string gunner, string navigator)
        {
            (_seats[0].Line.text, _seats[1].Line.text, _seats[2].Line.text) = (driver, gunner, navigator);
            Fire.Select((int)_gunner.Mode);
            if (_player == (int)_station.Role) return;
            _player = (int)_station.Role;
            for (var i = 0; i < _seats.Length; i++)
            {
                var (seat, own) = (_seats[i], i == _player);
                var name = _station.Texts.Get("role." + ((CrewRole)i).ToString().ToLowerInvariant());
                seat.Name.text = $"<b>{(own ? _station.Texts.Get("crew.you", name) : name)}</b>";
                seat.Back.color = own ? Ui.Bright : Color.clear;
                seat.Name.color = own ? Ui.Ink : Ui.Bright;
                seat.Line.color = own ? Ui.Ink : Ui.Dim;
                seat.Key.Paint(own ? Ui.Ink : Ui.Bright);
            }
        }

        public bool TakesClick(Vector2 pixel)
        {
            if (!Ui.Contains(Panel, pixel)) return false;
            for (var i = 0; i < _seats.Length; i++)
                if (Ui.Contains(_seats[i].Box, pixel)) _station.SwitchTo((CrewRole)i);
            if (Fire.At(pixel) is { } mode) _gunner.Choose((FireMode)mode);
            return true;
        }
    }
}
