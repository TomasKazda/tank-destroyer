using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Four lessons, the combat range and the way past all of it.</summary>
    static class LessonsScreen
    {
        const float CardWidth = 435, CardStep = 455;
        static readonly Color Grey = new(.75f, .78f, .75f);

        static int Left(BaseScreens s) => s.Lessons.Where(l => !s.Campaign.IsLessonDone(l.Lesson.TextKey)).Sum(l => l.Lesson.Reward);

        public static void Build(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            BaseScreens.Label(page, $"<b>{s.Text("lessons.title")}</b>", 60, 36, 800, 54);
            BaseScreens.Label(page, $"<b>{s.Text("base.money", c.Money)}</b>", 1060, 48, 800, 34, Ui.Accent, TextAlignmentOptions.TopRight);
            BaseScreens.Label(page, s.Text("lessons.subtitle"), 60, 116, 1500, 23, Grey);
            var next = System.Array.FindIndex(s.Lessons, l => !c.IsLessonDone(l.Lesson.TextKey));
            for (var i = 0; i < s.Lessons.Length; i++) Card(s, page, i, i == next);

            var range = BaseScreens.Box(page, "Range box", 60, 720, 1800, 140);
            BaseScreens.Label(range, $"<b>{s.Text("lessons.range")}</b>", 30, 16, 1300, 26);
            BaseScreens.Label(range, s.Text("lessons.range.detail"), 30, 64, 1300, 22, Grey);
            s.Button(range, "Range", s.Text("lessons.range.go"), 1390, 38, 380, GameSession.OpenRange);

            s.Button(page, "ToBase", s.Text("lessons.to_base"), 60, 900, 300, () => s.Show(BaseScreens.Page.Base), next < 0);
            var left = Left(s);
            s.Button(page, "Skip", left > 0 ? s.Text("lessons.skip", left) : s.Text("lessons.skipped"), 1010, 900, 850, () => s.Show(BaseScreens.Page.SkipQuestion), false, left > 0);
        }

        static void Card(BaseScreens s, Transform page, int index, bool next)
        {
            var lesson = s.Lessons[index].Lesson;
            var done = s.Campaign.IsLessonDone(lesson.TextKey);
            var x = 60 + CardStep * index;
            Ui.Fill(Ui.Rect("Frame", page, Vector2.up, new Vector2(x, -170), new Vector2(CardWidth, 520)), next ? Ui.Accent : new Color(.35f, .38f, .35f));
            var card = Ui.Rect("Card", page, Vector2.up, new Vector2(x + 3, -173), new Vector2(CardWidth - 6, 514));
            Ui.Fill(card, new Color(.06f, .075f, .06f, 1));
            BaseScreens.Label(card, $"<b>{s.Text(lesson.TextKey + ".title")}</b>", 21, 12, 390, 31);
            var picture = Ui.Rect("Picture", card, Vector2.up, new Vector2(21, -69), new Vector2(387, 170)).gameObject.AddComponent<RawImage>();
            picture.texture = s.Lessons[index].Picture;
            picture.raycastTarget = false;
            BaseScreens.Label(card, $"<b>{s.Text(lesson.TextKey + ".role")}</b>", 21, 250, 390, 24, Ui.Accent);
            BaseScreens.Label(card, s.Text(lesson.TextKey + ".short"), 21, 292, 390, 21, lines: 2);
            BaseScreens.Label(card, done ? s.Text("lessons.length.paid") : s.Text("lessons.length", lesson.Reward), 21, 378, 300, 19, Grey);
            if (done) BaseScreens.Label(card, $"<b>{s.Text("base.done")}</b>", 250, 378, 158, 19, DamagePanel.Good, TextAlignmentOptions.TopRight);
            s.Button(card, "Lesson_" + lesson.Kind, s.Text(done ? "lessons.again" : "lessons.start"), 21, 428, 387, () => GameSession.StartLesson(lesson), next, height: 62);
        }

        public static void BuildQuestion(BaseScreens s, Transform page) =>
            MenuScreen.Question(s, page, s.Text("lessons.skip.question"), s.Text("lessons.skip.detail", Left(s)), s.Text("lessons.skip.yes"), () =>
            {
                s.Campaign.SkipLessons(s.Lessons.Select(l => (l.Lesson.TextKey, l.Lesson.Reward)));
                s.Show(BaseScreens.Page.Base);
            }, BaseScreens.Page.Lessons, 3);
    }
}
