using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>What to do and three short pieces of advice.</summary>
    static class BriefingScreen
    {
        public static void Build(BaseScreens s, Transform page)
        {
            var box = BaseScreens.Box(page, "Briefing", 310, 90, 1300, 900, .88f);
            BaseScreens.Label(box, $"{s.Text("briefing.title")}, {s.Text("difficulty." + s.Difficulty.ToString().ToLowerInvariant()).ToLowerInvariant()}: {s.MissionText(s.Difficulty.ToString().ToLowerInvariant())}", 50, 28, 1200, 28, Ui.Dim);
            BaseScreens.Label(box, $"<b>{s.MissionText("title")}</b>", 50, 66, 1200, 60);
            var picture = Ui.Rect("Picture", box, Vector2.up, new Vector2(50, -170), new Vector2(1200, 300)).gameObject.AddComponent<RawImage>();
            picture.texture = s.Missions[s.Selected].Picture;
            picture.uvRect = new Rect(0, .17f, 1, .66f); // the strip is wider than the picture
            BaseScreens.Label(box, $"<b>{s.MissionText("goal")}</b>", 50, 496, 1200, 34, Ui.Accent);
            BaseScreens.Label(box, $"1. {s.MissionText("hint1")}\n2. {s.MissionText("hint2")}\n3. {s.MissionText("hint3")}", 50, 556, 1200, 25, lines: 4);
            BaseScreens.Label(box, s.Text("briefing.controls"), 50, 712, 1200, 22, Ui.Dim, lines: 2);
            s.Button(box, "Back", s.Text("briefing.back"), 50, 800, 300, () => s.Show(BaseScreens.Page.Base));
            s.Button(box, "Start", s.Text("briefing.start"), 840, 800, 410, () => GameSession.StartMission(s.Mission, s.Difficulty), true);
        }
    }
}
