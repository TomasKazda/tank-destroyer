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
            if (GameSession.Notice != null) BaseScreens.Label(page, s.Text(GameSession.Notice), X, 780, 1500, 24, DamagePanel.Worse, lines: 2);
            s.Button(page, "Continue", s.Text("menu.continue"), X, 420, Width, () => s.Show(BaseScreens.Page.Base), playing, playing);
            s.Button(page, "NewGame", s.Text("menu.new_game"), X, 504, Width, () =>
            {
                if (playing) s.Show(BaseScreens.Page.NewGameQuestion);
                else s.NewGame();
            }, !playing);
            s.Button(page, "Settings", s.Text("menu.settings"), X, 588, Width, () => s.Show(BaseScreens.Page.Settings));
            s.Button(page, "Quit", s.Text("menu.quit"), X, 672, Width, () =>
            {
                if (playing && !GameSession.Saved) s.Show(BaseScreens.Page.QuitQuestion);
                else Application.Quit();
            });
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
