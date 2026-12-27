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
            s.Button(page, "Continue", s.Text("menu.continue"), X, 420, Width, () => s.Show(BaseScreens.Page.Base), playing, playing);
            s.Button(page, "NewGame", s.Text("menu.new_game"), X, 504, Width, () =>
            {
                if (playing) s.Show(BaseScreens.Page.NewGameQuestion);
                else s.NewGame();
            }, !playing);
            s.Button(page, "Range", s.Text("menu.range"), X, 588, Width, GameSession.OpenRange);
            s.Button(page, "Quit", s.Text("menu.quit"), X, 672, Width, Application.Quit);
        }

        public static void BuildQuestion(BaseScreens s, Transform page)
        {
            var box = BaseScreens.Box(page, "Question", 510, 370, 900, 300, .9f);
            BaseScreens.Label(box, $"<b>{s.Text("menu.lose_progress")}</b>", 40, 40, 820, 32, align: TextAlignmentOptions.Top);
            BaseScreens.Label(box, s.Text("menu.lose_progress.detail", s.Campaign?.Money ?? 0), 40, 100, 820, 24, Ui.Dim, TextAlignmentOptions.Top);
            s.Button(box, "Yes", s.Text("menu.lose_progress.yes"), 40, 196, 400, s.NewGame);
            s.Button(box, "No", s.Text("menu.lose_progress.no"), 460, 196, 400, () => s.Show(BaseScreens.Page.Menu), true);
        }
    }
}
