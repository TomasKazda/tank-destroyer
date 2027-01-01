using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The desk of the navigator around the map. The map itself is drawn by <see cref="MapView"/> into the free rectangle in the middle.</summary>
    public sealed class MapTable : MonoBehaviour
    {
        const float Left = 518, Right = 448, Top = 96, Bottom = 150, Side = 24;

        readonly Vector3[] _corners = new Vector3[4];
        readonly (TMP_Text title, TMP_Text text)[] _help = new (TMP_Text, TMP_Text)[3];
        static readonly string[] HelpKeys = { "map.left", "map.right", "map.clear" };
        CrewStation _station;
        RectTransform _root, _area;
        Selector _views;
        TMP_Text _switch;

        public bool Shown => _root.gameObject.activeSelf;
        public EnemyList Enemies { get; private set; }
        public CrewAmmoList Ammo { get; private set; }

        /// <summary>Where the map is, in pixels of the screen.</summary>
        public Rect AreaPixels
        {
            get
            {
                _area.GetWorldCorners(_corners);
                return new Rect(_corners[0], _corners[2] - _corners[0]);
            }
        }

        public void Init(CrewStation station)
        {
            _station = station;
            _root = Stretch("MapTable", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _area = Stretch("Area", _root, Vector2.zero, Vector2.one, new Vector2(Left, Bottom), new Vector2(-Right, -Top));
            foreach (var (from, to, low, high) in new[]
                     {
                         (Vector2.zero, Vector2.up, Vector2.zero, new Vector2(Left, 0)), (Vector2.right, Vector2.one, new Vector2(-Right, 0), Vector2.zero),
                         (Vector2.up, Vector2.one, new Vector2(Left, -Top), new Vector2(-Right, 0)), (Vector2.zero, Vector2.right, new Vector2(Left, 0), new Vector2(-Right, Bottom))
                     }) Ui.Fill(Stretch("Desk", _root, from, to, low, high), Ui.Desk);
            Ui.Border(_area, Ui.Line);

            var head = Stretch("Head", _root, Vector2.up, Vector2.one, new Vector2(Left, -Top), new Vector2(-Right, 0));
            _views = new Selector(head, new Vector2(0, .5f), new Vector2(Side, 0), 2, 400, 40);
            _switch = Ui.Label(head, new Vector2(-Side, 0), 300, 18, 30, new Vector2(1, .5f), TextAlignmentOptions.Right);
            _switch.color = Ui.Dim;

            var foot = Stretch("Foot", _root, Vector2.zero, Vector2.right, new Vector2(Left + Side, Side), new Vector2(-Right - Side, Bottom - Side));
            Ui.Border(foot, Ui.Line);
            for (var i = 0; i < 3; i++)
            {
                var cell = Stretch("Help", foot, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), new Vector2(16, 6), new Vector2(-8, -8));
                _help[i] = (Words(cell, 28, 20), Words(cell, 0, 18));
                _help[i].text.rectTransform.offsetMax = new Vector2(0, -28);
                _help[i].text.color = Ui.Dim;
                if (i > 0) Ui.Fill(Stretch("Line", foot, new Vector2(i / 3f, 0), new Vector2(i / 3f, 1), Vector2.zero, new Vector2(1, 0)), Ui.Line);
            }
            Enemies = EnemyList.Add(_root, station);
            Ammo = CrewAmmoList.Add(_root, station);
            NameAll();
            _root.gameObject.SetActive(false);
        }

        static RectTransform Stretch(string name, Transform parent, Vector2 from, Vector2 to, Vector2 low, Vector2 high)
        {
            var rect = Ui.Rect(name, parent, Vector2.zero, Vector2.zero, Vector2.zero);
            (rect.anchorMin, rect.anchorMax, rect.offsetMin, rect.offsetMax) = (from, to, low, high);
            return rect;
        }

        /// <param name="height">0 = the whole cell.</param>
        static TMP_Text Words(RectTransform cell, float height, float size)
        {
            var label = Ui.Label(cell, Vector2.zero, 0, size, 0, align: TextAlignmentOptions.TopLeft);
            var rect = label.rectTransform;
            (rect.anchorMin, rect.anchorMax, rect.pivot) = (height > 0 ? Vector2.up : Vector2.zero, Vector2.one, Vector2.up);
            (rect.offsetMin, rect.offsetMax) = (new Vector2(0, height > 0 ? -height : 0), Vector2.zero);
            return label;
        }

        public void NameAll()
        {
            var t = _station.Texts;
            _views.Name(t.Get("map.view.map"), t.Get("map.view.periscope"));
            _views.Select(0);
            _switch.text = t.Get("map.view.switch");
            for (var i = 0; i < 3; i++) (_help[i].title.text, _help[i].text.text) = ($"<b>{Ui.Capital(t.Get(HelpKeys[i]))}</b>", t.Get(HelpKeys[i] + ".text"));
        }

        /// <param name="gun">State of the gun in words.</param>
        /// <param name="covered">A hint or a piece of advice is over the list of enemies.</param>
        public void Show(bool shown, string gun, bool works, bool covered)
        {
            _root.gameObject.SetActive(shown);
            if (!shown) return;
            Enemies.Show(covered);
            Ammo.Show(gun, works);
        }

        /// <summary>Everything outside the map belongs to the desk.</summary>
        public bool TakesClick(Vector2 pixel)
        {
            if (!Shown || AreaPixels.Contains(pixel)) return false;
            if (_views.At(pixel) == 1) _station.ToggleNavigatorView();
            else if (!Enemies.TakesClick(pixel)) Ammo.TakesClick(pixel);
            return true;
        }
    }
}
