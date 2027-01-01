using System.Collections.Generic;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>The enemies of the map in words, the nearest first. Exactly those the map shows, so it gives nothing away. A click marks one for the gunner.</summary>
    public sealed class EnemyList : MonoBehaviour
    {
        public const float NameWidth = 296, MarkWidth = 84;
        const float Width = 470, RowHeight = 42, Title = 38;
        const int Rows = 8;
        static readonly Color Enemy = new(.95f, .3f, .2f), Faint = new(.95f, .3f, .2f, .45f);

        sealed class Row
        {
            public RectTransform Box;
            public Image Edge, Sign;
            public TMP_Text Name, Mark, Distance;
        }

        readonly Row[] _rows = new Row[Rows];
        readonly List<int> _ids = new();
        readonly List<(float distance, IBattleTarget target)> _sorted = new();
        CrewStation _station;
        MapView _map;
        RectTransform _panel;
        TMP_Text _title, _rest;

        /// <summary>Written out now, in the order of the rows.</summary>
        public IReadOnlyList<int> Ids => _ids;
        /// <summary>The last line: none yet, or how many more there are.</summary>
        public string Rest => _rest.text;
        public string TextOf(int id) => _rows[_ids.IndexOf(id)] is var row ? $"{row.Name.text} {row.Mark.text} {row.Distance.text}" : "";
        internal Vector2 PlaceOf(int id) => _rows[_ids.IndexOf(id)].Box.TransformPoint(_rows[_ids.IndexOf(id)].Box.rect.center);

        internal static EnemyList Add(Transform parent, CrewStation station)
        {
            var rect = Ui.Rect("Enemies", parent, Vector2.up, new Vector2(24, -190), new Vector2(Width, Title + Rows * RowHeight));
            var list = rect.gameObject.AddComponent<EnemyList>();
            list._station = station;
            list._map = station.GetComponent<MapView>();
            list._panel = rect;
            list._title = Ui.Label(rect, Vector2.zero, Width, 21, 30, Vector2.up);
            for (var i = 0; i < Rows; i++)
            {
                var box = Ui.Rect("Enemy" + i, rect, Vector2.up, new Vector2(0, -Title - i * RowHeight), new Vector2(Width, RowHeight));
                Ui.Fill(Ui.Rect("Line", box, Vector2.up, Vector2.zero, new Vector2(Width, 1)), Ui.Line);
                var row = list._rows[i] = new Row { Box = box };
                row.Edge = Diamond(box, 19, Ui.Mark);
                row.Sign = Diamond(box, 13, Enemy);
                row.Name = Ui.Label(box, new Vector2(30, 0), NameWidth, 18, RowHeight);
                row.Mark = Ui.Label(box, new Vector2(30 + NameWidth, 0), MarkWidth, 18, RowHeight, align: TextAlignmentOptions.Right);
                row.Mark.color = Ui.Mark;
                row.Distance = Ui.Label(box, Vector2.zero, Width - 30 - NameWidth - MarkWidth, 19, RowHeight, Vector2.right, TextAlignmentOptions.Right);
            }
            list._rest = Ui.Label(rect, Vector2.zero, Width, 18, RowHeight, Vector2.up);
            list._rest.color = Ui.Dim;
            return list;
        }

        static Image Diamond(Transform parent, float size, Color color)
        {
            var rect = Ui.Rect("Sign", parent, new Vector2(0, .5f), new Vector2(13, 0), Vector2.one * size);
            rect.pivot = new Vector2(.5f, .5f);
            rect.localRotation = Quaternion.Euler(0, 0, 45);
            return Ui.Fill(rect, color);
        }

        /// <param name="covered">A hint or a piece of advice has the place.</param>
        public void Show(bool covered)
        {
            gameObject.SetActive(!covered);
            if (covered) return;
            var t = _station.Texts;
            _title.text = $"<b>{t.Get("enemies.title")}</b>";
            _sorted.Clear();
            foreach (var target in BattleRegistry.Active.Targets)
            {
                var seen = Contains(_map.ShownEnemies, target.Id);
                if (!seen && !Contains(_map.RememberedEnemies, target.Id)) continue;
                _sorted.Add((seen ? Vector3.Distance(_station.transform.position, target.AimPoint) : float.PositiveInfinity, target));
            }
            _sorted.Sort((a, b) => a.distance != b.distance ? a.distance.CompareTo(b.distance) : a.target.Id.CompareTo(b.target.Id));

            _ids.Clear();
            var written = _sorted.Count <= Rows ? _sorted.Count : Rows - 1;
            for (var i = 0; i < Rows; i++)
            {
                _rows[i].Box.gameObject.SetActive(i < written);
                if (i < written) Write(_rows[i], _sorted[i].target, _sorted[i].distance, t);
            }
            _rest.text = _sorted.Count == 0 ? t.Get("enemies.none") : written < _sorted.Count ? t.Get("hud.more", _sorted.Count - written) : "";
            _rest.rectTransform.anchoredPosition = new Vector2(0, -Title - written * RowHeight);
        }

        void Write(Row row, IBattleTarget target, float distance, TextTable t)
        {
            _ids.Add(target.Id);
            var seen = !float.IsInfinity(distance);
            var marked = _station.Marks.IsMarked(target.Id);
            var kind = t.Get("kind." + target.Kind.ToString().ToLowerInvariant());
            var condition = target.Condition;
            row.Name.text = !seen ? t.Get("enemies.last_seen", kind)
                : $"{kind}, {t.Get(condition.Immobile ? "shape.immobile" : condition.Unarmed ? "shape.unarmed" : "shape." + condition.Shape.ToString().ToLowerInvariant())}";
            row.Name.color = seen ? Ui.Bright : Ui.Dim;
            row.Sign.color = seen ? Enemy : Faint;
            row.Edge.enabled = marked;
            row.Mark.text = marked ? t.Get("enemies.marked") : "";
            row.Distance.text = seen ? t.Get("hud.distance", distance) : "";
        }

        static bool Contains(IReadOnlyList<int> ids, int id)
        {
            for (var i = 0; i < ids.Count; i++)
                if (ids[i] == id) return true;
            return false;
        }

        public bool TakesClick(Vector2 pixel)
        {
            if (!Ui.Contains(_panel, pixel)) return false;
            for (var i = 0; i < _ids.Count; i++)
            {
                if (!Ui.Contains(_rows[i].Box, pixel)) continue;
                foreach (var target in BattleRegistry.Active.Targets) // it may be gone since the last picture
                    if (target.Id == _ids[i])
                    {
                        _station.Marks.Toggle(target.Id);
                        break;
                    }
            }
            return true;
        }
    }
}
