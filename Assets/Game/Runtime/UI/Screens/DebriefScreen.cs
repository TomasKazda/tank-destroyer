using TankDestroyer.Core;
using TMPro;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>How the mission ended, why, and what to try next time.</summary>
    static class DebriefScreen
    {
        static readonly Color Panel = new(1, 1, 1, .03f), Grey = new(.75f, .78f, .75f);

        public static void Build(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            var r = c?.LastResult;
            if (r == null) return;
            var end = r.End.ToString().ToLowerInvariant();
            var box = BaseScreens.Box(page, "Debriefing", 260, 90, 1400, 900, .88f);
            BaseScreens.Label(box, $"{s.Text(r.Mission.TextKey + ".title")}, {s.Text("difficulty." + r.Difficulty.ToString().ToLowerInvariant()).ToLowerInvariant()}", 50, 24, 1300, 28, Ui.Dim);
            BaseScreens.Label(box, $"<b>{s.Text(r.Success ? "debrief.success" : "debrief.failure")}</b>", 50, 60, 1300, 60, r.Success ? DamagePanel.Good : DamagePanel.Bad);
            BaseScreens.Label(box, $"<b>{s.Text("mission.end." + end)}</b>", 50, 156, 1300, 32);
            BaseScreens.Label(box, s.Text("mission.advice." + end), 50, 206, 1300, 24, Ui.Accent);

            var goals = Part(box, "Goals", 50, 270, 620, 230, s.Text("debrief.goals"));
            Row(goals, 0, s.Text(r.Mission.TextKey + ".goal"), s.Text(r.Success ? "debrief.yes" : "debrief.no"), r.Success ? DamagePanel.Good : DamagePanel.Bad);
            Row(goals, 1, s.Text("debrief.enemies"), s.Text("debrief.of", r.Knocked, r.Enemies), Ui.Bright);
            Row(goals, 2, s.Text("debrief.hits"), s.Text("debrief.of", r.Hits, r.Shots), Ui.Bright);
            Row(goals, 3, s.Text("debrief.time"), $"{(int)r.Seconds / 60}:{(int)r.Seconds % 60:00}", Ui.Bright);

            var money = Part(box, "Money", 50, 525, 620, 215, s.Text("debrief.money"));
            var needsRepair = c.Tank.NeedsRepair;
            Row(money, 0, s.Text("debrief.reward"), r.Reward.ToString(), Ui.Bright);
            Row(money, 1, s.Text(r.Success ? "debrief.repair" : "debrief.repair.half"), c.RepairPrice.ToString(), needsRepair ? DamagePanel.Worse : Ui.Bright);
            Row(money, 2, s.Text("debrief.account"), c.Money.ToString(), Ui.Accent);

            var damage = Part(box, "Damage", 705, 270, 645, 470, s.Text("debrief.damage"));
            BaseScreens.Picture(damage, c.Tank, 145, 250, .98f);
            var list = BaseScreens.Label(damage, s.Damage(c.Tank), 280, 66, 350, 23, lines: 11);
            list.enableAutoSizing = true;
            (list.fontSizeMin, list.fontSizeMax) = (12, 23);

            if (c.CanDowngrade) BaseScreens.Label(box, s.Text("debrief.downgrade"), 50, 748, 1300, 20, Grey);
            if (!r.Success && c.EmergencyRepair) BaseScreens.Label(box, s.Text("debrief.emergency"), 50, 748, 1300, 20, Grey);
            if (c.CanDowngrade) s.Button(box, "Downgrade", s.Text("base.downgrade"), 50, 790, 420, () => s.Show(BaseScreens.Page.DowngradeQuestion), true);
            else if (!r.Success)
                s.Button(box, "Retry", s.Text(needsRepair ? "debrief.repair_and_retry" : "debrief.retry"), 50, 790, 420, () =>
                {
                    c.Repair();
                    GameSession.StartMission(r.Mission, r.Difficulty);
                }, true);
            s.Button(box, "ToBase", s.Text("debrief.to_base"), r.Success ? 50 : 500, 790, 380, () => s.Show(BaseScreens.Page.Base), r.Success);
        }

        static RectTransform Part(Transform parent, string name, float x, float y, float width, float height, string title)
        {
            var part = Ui.Rect(name, parent, Vector2.up, new Vector2(x, -y), new Vector2(width, height));
            Ui.Fill(part, Panel);
            BaseScreens.Label(part, $"<b>{title}</b>", 25, 14, width - 50, 26);
            return part;
        }

        static void Row(Transform part, int index, string name, string value, Color color)
        {
            var y = 60 + 40 * index;
            BaseScreens.Label(part, name, 25, y, 440, 22, Grey);
            BaseScreens.Label(part, $"<b>{value}</b>", 420, y, 175, 23, color, TextAlignmentOptions.TopRight);
        }
    }
}
