using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    static class MenuScreen
    {
        const float X = 120, Width = 460;

        public static void Build(BaseScreens s, Transform page)
        {
            BaseScreens.Label(page, $"<b>{s.Text("menu.title")}</b>", X, 180, 1200, 90);
            BaseScreens.Label(page, s.Text("menu.subtitle"), X, 310, 1200, 28, Ui.Dim);
            var playing = s.Campaign != null;
            if (GameSession.Notice != null) BaseScreens.Label(page, s.Text(GameSession.Notice), X, 840, 1500, 24, DamagePanel.Worse, lines: 2);
            s.Button(page, "Continue", s.Text("menu.continue"), X, 420, Width, () => s.Show(BaseScreens.Page.Base), playing, playing);
            s.Button(page, "NewGame", s.Text("menu.new_game"), X, 504, Width, () =>
            {
                if (playing) s.Show(BaseScreens.Page.NewGameQuestion);
                else s.NewGame();
            }, !playing);
            s.Button(page, "Settings", s.Text("menu.settings"), X, 588, Width, () => s.Show(BaseScreens.Page.Settings));
            s.Button(page, "About", s.Text("menu.about"), X, 672, Width, () => s.Show(BaseScreens.Page.About));
            s.Button(page, "Quit", s.Text("menu.quit"), X, 756, Width, () =>
            {
                if (playing && !GameSession.Saved) s.Show(BaseScreens.Page.QuitQuestion);
                else Application.Quit();
            });
            for (var i = 0; i < Languages.All.Length; i++)
            {
                var language = Languages.All[i].id;
                s.Button(page, "Language_" + language, Languages.All[i].name, X + 236 * i, 960, 226, () =>
                {
                    SettingsFile.Current.Language = language;
                    SettingsFile.Save();
                    Languages.Apply();
                    s.Show(BaseScreens.Page.Menu);
                }, Languages.Used == language);
            }
        }

        /// <summary>Who made what the game is made of. The full list of files lies next to the game.</summary>
        public static void BuildAbout(BaseScreens s, Transform page)
        {
            BaseScreens.Label(page, $"<b>{s.Text("about.title")}</b>", 60, 36, 1200, 54);
            BaseScreens.Label(page, s.Text("about.game"), 60, 112, 1800, 24, lines: 2);
            Part(0, 0, 880, 330, "about.look", "Poly Haven (polyhaven.com), CC0", "Amal Kumar, Rob Tuytel, Dario Barresi, Rico Cilliers, Greg Zaal, Jarod Guest, Jenelle van Heerden, Kless Gyzen, Dimitrios Savva");
            Part(910, 0, 890, 330, "about.sounds", "Pixabay Content License", "qubodup, KieranKeegan, u_3rdmeaw7un, DennisH18, Kave_msri, chlund, ElGeorgia, ibirdfilm, SamsterBirdies, Bird_man, BBQGiraffe, aust_paul, Rickplayer, midimagician, caculo, Freesound Community");
            Part(910, 350, 890, 230, "about.sounds", "OpenGameArt (opengameart.org), CC0", "rubberduck, Luke.RUSTLTD, TinyWorlds");
            Part(0, 350, 880, 230, "about.font", "Roboto Condensed, Liberation Sans, SIL Open Font License 1.1", "Unity 6, TextMesh Pro, Blender");
            BaseScreens.Label(page, s.Text("about.files"), 60, 800, 1800, 22, Ui.Dim, lines: 2);
            s.Button(page, "Back", s.Text("settings.back"), 60, 910, 300, () => s.Show(BaseScreens.Page.Menu), true);

            void Part(float x, float y, float width, float height, string title, string source, string names)
            {
                var box = BaseScreens.Box(page, "Part", 60 + x, 200 + y, width, height, .85f);
                BaseScreens.Label(box, $"<b>{s.Text(title)}</b>", 30, 18, width - 60, 27, Ui.Bright);
                BaseScreens.Label(box, source, 30, 64, width - 60, 22);
                BaseScreens.Label(box, names, 30, 104, width - 60, 20, Ui.Dim, lines: height > 300 ? 5 : 3);
            }
        }

        public static void BuildQuestion(BaseScreens s, Transform page) =>
            Question(s, page, s.Text("menu.lose_progress"), s.Text("menu.lose_progress.detail", s.Campaign?.Money ?? 0), s.Text("menu.lose_progress.yes"), s.NewGame);

        public static void BuildQuit(BaseScreens s, Transform page) =>
            Question(s, page, s.Text("menu.quit_question"), s.Text("menu.quit_question.detail"), s.Text("menu.quit_question.yes"), Application.Quit);

        internal static void Question(BaseScreens s, Transform page, string title, string detail, string yes, System.Action confirm, BaseScreens.Page back = BaseScreens.Page.Menu, int lines = 2)
        {
            var more = 32 * (lines - 2);
            var box = BaseScreens.Box(page, "Question", 510, 370 - more / 2, 900, 300 + more, .9f);
            BaseScreens.Label(box, $"<b>{title}</b>", 40, 40, 820, 32, align: TextAlignmentOptions.Top);
            BaseScreens.Label(box, detail, 40, 100, 820, 24, Ui.Dim, TextAlignmentOptions.Top, lines);
            s.Button(box, "Yes", yes, 40, 196 + more, 400, confirm);
            s.Button(box, "No", s.Text("menu.lose_progress.no"), 460, 196 + more, 400, () => s.Show(back), true);
        }
    }
}
