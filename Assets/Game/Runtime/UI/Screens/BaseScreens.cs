using System;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Everything outside the battle. Shows one page at a time and builds it anew from the state of the campaign.</summary>
    public sealed class BaseScreens : MonoBehaviour
    {
        public enum Page { Menu, NewGameQuestion, QuitQuestion, Base, Briefing, Debriefing }

        [Serializable] public struct MissionCard { public MissionDefinition Mission; public Texture2D Picture; }

        const float IgnoreClicksSeconds = .3f;

        public MissionCard[] Missions;
        public Texture2D Background;
        public TextAsset TextSource;
        public EconomyRules Rules;
        public WeaponSpec Weapons;
        public GarageRules Prices;
        public CombatRules Combat;

        TextTable _texts;
        RectTransform _page;
        float _shownAt;

        public Page Current { get; private set; }
        /// <summary>1920 x 1080 units that fit any screen.</summary>
        public RectTransform Area { get; private set; }
        public int Selected { get; private set; }
        internal TextTable Texts => _texts ??= TextTable.Parse(TextSource.text);
        internal CampaignState Campaign => GameSession.Campaign;
        public Difficulty Difficulty { get; private set; }
        internal MissionDefinition Mission => Missions[Selected].Mission;

        void Awake()
        {
            Time.timeScale = 1;
            if (GameSession.Campaign == null) GameSession.LoadGame(key => Array.Find(Missions, m => m.Mission.TextKey == key).Mission, Rules, Weapons.Stock, Prices, Combat);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var canvas = new GameObject("Screens").AddComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.gameObject.AddComponent<GraphicRaycaster>();
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var cover = Ui.Rect("Cover", canvas.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            cover.gameObject.AddComponent<RawImage>().texture = Background;
            var fill = cover.gameObject.AddComponent<AspectRatioFitter>();
            fill.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fill.aspectRatio = 1920f / 1080;
            Area = Ui.Rect("Area", canvas.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
        }

        void Start()
        {
            var debriefing = GameSession.ShowDebriefing && Campaign?.LastResult != null;
            if (debriefing) Select(Campaign.LastResult.Mission, Campaign.LastResult.Difficulty);
            Show(debriefing ? Page.Debriefing : Page.Menu);
            GameSession.ShowDebriefing = false;
        }

        void Select(MissionDefinition mission, Difficulty difficulty)
        {
            Selected = Mathf.Max(0, Array.FindIndex(Missions, m => m.Mission == mission));
            Difficulty = difficulty;
        }

        public void Show(Page page)
        {
            Current = page;
            if (_page) DestroyImmediate(_page.gameObject);
            _page = Ui.Rect("Page", Area, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            switch (page)
            {
                case Page.Menu: MenuScreen.Build(this, _page); break;
                case Page.NewGameQuestion: MenuScreen.BuildQuestion(this, _page); break;
                case Page.QuitQuestion: MenuScreen.BuildQuit(this, _page); break;
                case Page.Base: BaseScreen.Build(this, _page); break;
                case Page.Briefing: BriefingScreen.Build(this, _page); break;
                case Page.Debriefing: DebriefScreen.Build(this, _page); break;
            }
            _shownAt = Time.unscaledTime;
        }

        internal void Choose(int mission, Difficulty difficulty)
        {
            Selected = mission;
            Difficulty = difficulty;
            Show(Page.Base);
        }

        internal void NewGame()
        {
            GameSession.NewGame(Rules, Weapons.Stock, Prices, Combat);
            Selected = 0;
            Difficulty = Difficulty.Easy;
            Show(Page.Base);
        }

        internal string Text(string key, params object[] args) => Texts.Get(key, args);
        internal string MissionText(string part) => Texts.Get($"{Mission.TextKey}.{part}");

        // --- small helpers of the pages, positions from the upper left corner of the area ---

        /// <summary>The second half of a double click must not press what has just appeared in the same place.</summary>
        internal Button Button(Transform parent, string name, string text, float x, float y, float width, Action click, bool main = false, bool enabled = true) =>
            UiButton.Add(parent, name, text, new Vector2(x, -y), new Vector2(width, 64), main, enabled, () =>
            {
                if (Time.unscaledTime - _shownAt >= IgnoreClicksSeconds) click();
            });

        internal static RectTransform Box(Transform parent, string name, float x, float y, float width, float height, float dark = .8f)
        {
            var rect = Ui.Rect(name, parent, Vector2.up, new Vector2(x, -y), new Vector2(width, height));
            Ui.Fill(rect, new Color(.04f, .05f, .04f, dark));
            return rect;
        }

        internal static TMP_Text Label(Transform parent, string text, float x, float y, float width, float size, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, int lines = 1)
        {
            var label = Ui.Label(parent, new Vector2(x, -y), width, size, size * 1.45f * lines, Vector2.up, align);
            label.text = text;
            label.color = color ?? Ui.Bright;
            return label;
        }

        /// <summary>Damage of the tank in words, worst first.</summary>
        internal string Damage(VehicleCondition tank)
        {
            const float worthSaying = .95f;
            var lines = new System.Collections.Generic.List<string>();
            foreach (var status in new[] { PartStatus.Disabled, PartStatus.Damaged })
                foreach (var part in DamagePanel.Listed)
                    if (tank.Parts[(int)part] == status)
                        lines.Add(Ui.Tint(Ui.Capital(CrewStatus.PartName(part, status == PartStatus.Disabled ? "disabled" : "damaged", Texts)), TankPicture.Of(status)));
            for (var i = 0; i < tank.Zones.Length; i++)
                if (tank.Zones[i] < worthSaying)
                    lines.Add(Ui.Tint($"{Ui.Capital(Text("zone." + ((ArmorZone)i).ToString().ToLowerInvariant()))} {Mathf.RoundToInt(tank.Zones[i] * 100)} %", TankPicture.Of(tank.Zones[i])));
            return lines.Count == 0 ? Text("tank.undamaged") : string.Join("\n", lines);
        }

        internal static void Picture(Transform parent, VehicleCondition tank, float x, float y, float scale) =>
            new TankPicture(parent, Vector2.up, new Vector2(x, -y), scale).Show(zone => tank.Zones[(int)zone], part => tank.Parts[(int)part], false, 0);
    }
}
