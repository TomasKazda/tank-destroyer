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
        public enum Page { Menu, NewGameQuestion, QuitQuestion, Base, Briefing, Debriefing, Workshop, ReserveQuestion, DowngradeQuestion, Lessons, SkipQuestion, Settings, About }

        [Serializable] public struct MissionCard { public MissionDefinition Mission; public Texture2D Picture; }

        [Serializable] public struct LessonCard { public LessonDefinition Lesson; public Texture2D Picture; }

        const float IgnoreClicksSeconds = .3f;

        public MissionCard[] Missions;
        public LessonCard[] Lessons = Array.Empty<LessonCard>();
        public Texture2D Background;
        public TextAsset TextSource;
        public EconomyRules Rules;
        public WeaponSpec Weapons;
        public GarageRules Prices;
        public CombatRules Combat;
        public VehicleSpec Vehicle;
        public CrewSkills Skills;
        public UnityEngine.InputSystem.InputActionAsset Keys;

        TextTable _texts;
        RectTransform _page;
        float _shownAt;

        public Page Current { get; private set; }
        /// <summary>1920 x 1080 units that fit any screen.</summary>
        public RectTransform Area { get; private set; }
        public int Selected { get; private set; }
        public TooltipLayer Notes { get; private set; }
        /// <summary>So a player who reports something can say what he played.</summary>
        public TMP_Text Version { get; private set; }
        internal TextTable Texts => _texts ??= Languages.Open(TextSource);
        internal CampaignState Campaign => GameSession.Campaign;
        public Difficulty Difficulty { get; private set; }
        internal MissionDefinition Mission => Missions[Selected].Mission;

        void Awake()
        {
            Time.timeScale = 1;
            if (Keys) Controls.Use(Keys);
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
            Notes = TooltipLayer.Add(canvas);
            Area = Ui.Rect("Area", canvas.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            Version = Ui.OverPicture(Ui.Label(canvas.transform, new Vector2(-24, 8), 300, 18, 26, Vector2.right, TextAlignmentOptions.Right)); // over every page, in the corner of the screen
            Version.color = Ui.Soft;
            NameVersion();
            Controls.Changed += NameVersion;
        }

        void OnDestroy() => Controls.Changed -= NameVersion;

        /// <summary>Again after a change of the language.</summary>
        void NameVersion() => Version.text = Text("menu.version", GameVersion.Number);

        void Start()
        {
            var debriefing = GameSession.ShowDebriefing && Campaign?.LastResult != null;
            if (debriefing) Select(Campaign.LastResult.Mission, Campaign.LastResult.Difficulty);
            var lesson = GameSession.LastLesson;
            GameSession.LastLesson = null;
            var first = lesson && lesson.Kind == LessonKind.UnderFire && GameSession.LessonPaid > 0; // the last lesson ends in the workshop, once
            if (first) Tour = 1;
            Show(debriefing ? Page.Debriefing : first ? Page.Workshop : lesson || GameSession.BackToLessons ? Page.Lessons : Page.Menu);
            GameSession.ShowDebriefing = GameSession.BackToLessons = false;
        }

        void Update()
        {
            if (Current == Page.Settings && SettingsScreen.Shown && UnityEngine.InputSystem.Keyboard.current is { } keys && keys.escapeKey.wasPressedThisFrame) SettingsScreen.Shown.Escape();
        }

        void Select(MissionDefinition mission, Difficulty difficulty)
        {
            Selected = Mathf.Max(0, Array.FindIndex(Missions, m => m.Mission == mission));
            Difficulty = difficulty;
        }

        public void Show(Page page)
        {
            Current = page;
            if (page is not (Page.Workshop or Page.ReserveQuestion)) Tour = 0;
            if (_page) DestroyImmediate(_page.gameObject);
            _page = Ui.Rect("Page", Area, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1920, 1080));
            switch (page)
            {
                case Page.Menu: MenuScreen.Build(this, _page); break;
                case Page.NewGameQuestion: MenuScreen.BuildQuestion(this, _page); break;
                case Page.About: MenuScreen.BuildAbout(this, _page); break;
                case Page.QuitQuestion: MenuScreen.BuildQuit(this, _page); break;
                case Page.Base: BaseScreen.Build(this, _page); break;
                case Page.Briefing: BriefingScreen.Build(this, _page); break;
                case Page.Workshop: WorkshopScreen.Build(this, _page); break;
                case Page.ReserveQuestion: WorkshopScreen.BuildReserveQuestion(this, _page); break;
                case Page.DowngradeQuestion: BaseScreen.BuildDowngradeQuestion(this, _page); break;
                case Page.Lessons: LessonsScreen.Build(this, _page); break;
                case Page.Settings: SettingsScreen.Open(_page, Texts, () => Show(Page.Menu)); break;
                case Page.SkipQuestion: LessonsScreen.BuildQuestion(this, _page); break;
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
            Show(Lessons.Length > 0 ? Page.Lessons : Page.Base);
        }

        /// <summary>Which note of the first visit to the workshop is shown, from 1; 0 = none.</summary>
        internal int Tour { get; set; }

        /// <summary>What is open and chosen in the workshop, survives the page being built anew.</summary>
        internal readonly WorkshopChoice Workshop = new();

        internal string Text(string key, params object[] args) => Texts.Get(key, args);
        internal string MissionText(string part) => Texts.Get($"{Mission.TextKey}.{part}");

        // --- small helpers of the pages, positions from the upper left corner of the area ---

        /// <summary>The second half of a double click must not press what has just appeared in the same place.</summary>
        internal Button Button(Transform parent, string name, string text, float x, float y, float width, Action click, bool main = false, bool enabled = true, float height = 64) =>
            UiButton.Add(parent, name, text, new Vector2(x, -y), new Vector2(width, height), main, enabled, () =>
            {
                if (Time.unscaledTime - _shownAt >= IgnoreClicksSeconds) click();
            });

        /// <summary>A note for the mouse. Not under the notes of the first visit, those come first.</summary>
        internal void Explain(Component place, string key, params object[] args)
        {
            if (Tour == 0) Tooltip.On(place, () => Text(key, args));
        }

        internal static RectTransform Box(Transform parent, string name, float x, float y, float width, float height, float dark = .94f)
        {
            var rect = Ui.Rect(name, parent, Vector2.up, new Vector2(x, -y), new Vector2(width, height));
            Ui.Fill(rect, new Color(Ui.Panel.r, Ui.Panel.g, Ui.Panel.b, Mathf.Max(dark, .94f)));
            return rect;
        }

        internal static TMP_Text Label(Transform parent, string text, float x, float y, float width, float size, Color? color = null, TextAlignmentOptions align = TextAlignmentOptions.TopLeft, int lines = 1)
        {
            var label = Ui.Label(parent, new Vector2(x, -y), width, size, size * 1.45f * lines, Vector2.up, align);
            label.text = text;
            label.color = color ?? Ui.Bright;
            if (color == Ui.Ink) label.fontStyle = FontStyles.Bold; // thin dark letters get lost on a bright field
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

        internal static TankPicture Picture(Transform parent, VehicleCondition tank, float x, float y, float scale, bool aps = false)
        {
            var picture = new TankPicture(parent, Vector2.up, new Vector2(x, -y), scale);
            picture.Show(zone => tank.Zones[(int)zone], part => tank.Parts[(int)part], aps, 0);
            return picture;
        }

        internal string Zone(int zone) => Text("zone." + ((ArmorZone)zone).ToString().ToLowerInvariant());

        /// <summary>"Čelo věže 190 mm", "Reaktivní bloky: čelo"</summary>
        internal string Name(Item item)
        {
            var key = "item." + item.Kind.ToString().ToLowerInvariant();
            return item.Kind switch
            {
                ItemKind.Material => Text("material." + ((ArmorMaterial)item.Index).ToString().ToLowerInvariant()),
                ItemKind.Thickness => Text(key, Ui.Capital(Zone(item.Index)), Combat.Of((ArmorZone)item.Index).Thickness(Campaign.Garage.Data.Thickness[item.Index])),
                ItemKind.Era or ItemKind.Slats => Text(key, Zone(item.Index)),
                _ => Text(key)
            };
        }

        internal float TopSpeed(VehicleBuild build, int level) => Vehicle.TopSpeedAt(build.MassKg(Combat) / Prices.EnginePower[level - 1]);
    }
}
