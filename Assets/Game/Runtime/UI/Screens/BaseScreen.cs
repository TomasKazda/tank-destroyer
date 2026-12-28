using System.Linq;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Choice of a mission and its difficulty, repair and ammunition.</summary>
    static class BaseScreen
    {
        const float CardWidth = 380, CardStep = 395;
        static readonly Color Row = new(.24f, .26f, .24f, 1), Locked = new(.12f, .13f, .12f, 1), Grey = new(.75f, .78f, .75f);

        public static void Build(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            BaseScreens.Label(page, $"<b>{s.Text("base.title")}</b>", 60, 40, 800, 54);
            s.Explain(BaseScreens.Label(page, $"<b>{s.Text("base.money", c.Money)}</b>", 1460, 52, 400, 34, Ui.Accent, TextAlignmentOptions.TopRight), "note.money");
            if (GameSession.Notice != null) BaseScreens.Label(page, s.Text(GameSession.Notice), 420, 62, 900, 20, DamagePanel.Worse, lines: 2);
            for (var i = 0; i < s.Missions.Length; i++) Card(s, page, i, 60 + CardStep * i);
            Tank(s, page);

            var unlocked = c.IsUnlocked(s.Mission, s.Difficulty);
            var difficulty = Key(s.Difficulty);
            var note = BaseScreens.Box(page, "Note", 60, 730, 1800, 130);
            var (title, detail, color) = !unlocked ? (s.Text("base.locked"), s.Text("base.locked.detail", s.Text("difficulty." + Key(s.Difficulty - 1))), DamagePanel.Worse)
                : c.Tank.NeedsRepair ? (s.Text("base.repair_first"), s.Text(c.CanDowngrade ? "base.repair_first.downgrade" : c.EmergencyRepair ? "base.repair_first.poor" : "base.repair_first.detail"), DamagePanel.Worse)
                : ($"{s.Text("difficulty." + difficulty)}: {s.MissionText(difficulty)}", s.Text($"difficulty.{difficulty}.tip"), Ui.Bright);
            BaseScreens.Label(note, $"<b>{title}</b>", 30, 22, 1740, 26, color);
            BaseScreens.Label(note, detail, 30, 68, 1740, 22, Grey);
            s.Button(page, "ToMenu", s.Text("base.to_menu"), 60, 900, 260, () => s.Show(BaseScreens.Page.Menu));
            var done = 0;
            foreach (var lesson in s.Lessons)
                if (c.IsLessonDone(lesson.Lesson.TextKey)) done++;
            s.Explain(s.Button(page, "Lessons", done < s.Lessons.Length ? s.Text("base.lessons.left", done, s.Lessons.Length) : s.Text("base.lessons"), 640, 900, 340, () => s.Show(BaseScreens.Page.Lessons)), "note.lessons");
            s.Explain(s.Button(page, "Workshop", s.Text("base.workshop"), 1010, 900, 410, () => s.Show(BaseScreens.Page.Workshop)), "note.workshop");
            s.Button(page, "Go", s.Text("base.go"), 1450, 900, 410, () => s.Show(BaseScreens.Page.Briefing), true, c.CanStart && unlocked);
        }

        static string Key(Difficulty difficulty) => difficulty.ToString().ToLowerInvariant();

        static void Card(BaseScreens s, Transform page, int index, float x)
        {
            var mission = s.Missions[index].Mission;
            var frame = Ui.Rect("Frame", page, Vector2.up, new Vector2(x, -140), new Vector2(CardWidth, 560));
            Ui.Fill(frame, index == s.Selected ? Ui.Accent : new Color(.35f, .38f, .35f));
            var card = Ui.Rect("Card", page, Vector2.up, new Vector2(x + 3, -143), new Vector2(CardWidth - 6, 554));
            Ui.Fill(card, new Color(.06f, .075f, .06f, 1));

            string T(string part) => s.Text($"{mission.TextKey}.{part}");
            BaseScreens.Label(card, $"<b>{T("title")}</b>", 20, 14, 340, 31);
            var picture = Ui.Rect("Picture", card, Vector2.up, new Vector2(20, -69), new Vector2(334, 150)).gameObject.AddComponent<RawImage>();
            picture.texture = s.Missions[index].Picture;
            picture.uvRect = new Rect(.08f, 0, .84f, 1); // narrower than the picture
            picture.raycastTarget = false;
            BaseScreens.Label(card, $"<b>{T("short")}</b>", 20, 230, 340, 20);
            BaseScreens.Label(card, T("hint1"), 20, 260, 340, 17, Grey, lines: 2);
            for (var d = Difficulty.Easy; d <= Difficulty.Hard; d++) Task(s, card, index, d, 316 + 78 * (int)d);
        }

        static void Task(BaseScreens s, Transform card, int index, Difficulty difficulty, float y)
        {
            var c = s.Campaign;
            var mission = s.Missions[index].Mission;
            var open = c.IsUnlocked(mission, difficulty);
            var chosen = index == s.Selected && difficulty == s.Difficulty;
            var name = $"Card_{mission.name}" + (difficulty == Difficulty.Easy ? "" : "_" + difficulty);
            var button = s.Button(card, name, "", 20, y, 334, () => s.Choose(index, difficulty));
            s.Explain(button, open ? c.IsDone(mission, difficulty) ? "note.difficulty.done" : "note.difficulty" : "note.difficulty.locked");
            button.targetGraphic.color = chosen ? Ui.Accent : open ? Row : Locked;
            var ink = chosen ? Ui.Ink : open ? Ui.Bright : Ui.Dim;
            BaseScreens.Label(button.transform, $"<b>{s.Text("difficulty." + Key(difficulty))}</b>", 16, 4, 180, 22, ink);
            BaseScreens.Label(button.transform, s.Text("base.reward", c.RewardFor(mission, difficulty)), 16, 34, 180, 17, ink);
            var state = c.IsDone(mission, difficulty) ? "base.done" : open ? null : "base.is_locked";
            if (state != null) BaseScreens.Label(button.transform, s.Text(state), 180, 20, 138, 18, chosen ? Ui.Ink : state == "base.done" ? DamagePanel.Good : Ui.Dim, TextAlignmentOptions.TopRight);
        }

        static void Tank(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            var tank = c.Tank;
            var garage = c.Garage;
            var build = garage.Build;
            var box = BaseScreens.Box(page, "Tank", 1255, 140, 605, 560);
            BaseScreens.Label(box, $"<b>{s.Text("base.tank", garage.Level)}</b>", 30, 14, 560, 31);
            BaseScreens.Label(box, s.Text("base.tank.build", Ui.Capital(s.Text("material." + build.Material.ToString().ToLowerInvariant())), build.MassKg(s.Combat) / 1000, s.TopSpeed(build, garage.Level)), 30, 64, 560, 21, Ui.Dim);
            BaseScreens.Picture(box, tank, 145, 232, .82f, build.Aps);
            s.Explain(Ui.Rect("PictureNote", box, Vector2.up, new Vector2(30, -110), new Vector2(230, 230)), "note.tank");
            var training = garage.Data.Training;
            var crew = s.Text("base.crew", training[0], training[1], training[2]);
            var state = BaseScreens.Label(box, $"{s.Damage(tank)}\n<color=#BFC7BF>{crew}</color>", 275, 106, 315, 21, lines: 8);
            s.Explain(state, "note.crew");
            state.enableAutoSizing = true; // a tank shot to pieces has up to 17 lines
            (state.fontSizeMin, state.fontSizeMax) = (9, 21);

            var price = c.RepairPrice;
            var failed = c.LastResult is { Success: false };
            BaseScreens.Label(box, !tank.NeedsRepair ? s.Text("base.repair.none") : c.CanDowngrade ? s.Text("base.repair.short", price) : c.EmergencyRepair ? s.Text("base.repair.emergency", price) : s.Text(failed ? "base.repair.half" : "base.repair.full"), 30, 344, 560, 20, Ui.Dim);
            if (c.CanDowngrade) s.Button(box, "Downgrade", s.Text("base.downgrade"), 30, 376, 545, () => s.Show(BaseScreens.Page.DowngradeQuestion), true);
            else s.Explain(s.Button(box, "Repair", !tank.NeedsRepair ? s.Text("base.repair.done") : s.Text("base.repair", Mathf.Min(price, c.Money)), 30, 376, 545, () =>
            {
                c.Repair();
                s.Show(BaseScreens.Page.Base);
            }, true, tank.NeedsRepair), "note.repair");

            var refill = c.RefillPrice;
            s.Explain(s.Button(box, "Refill", refill == 0 ? s.Text("base.refill.done") : s.Text("base.refill", refill), 30, 454, 545, () =>
            {
                c.Refill();
                s.Show(BaseScreens.Page.Base);
            }, false, refill > 0 && !tank.NeedsRepair && c.Money >= refill), "note.refill");
            BaseScreens.Label(box, s.Text("base.ammo", tank.Ammo[(int)AmmoType.Heat], s.Weapons.Stock[(int)AmmoType.Heat], tank.Ammo[(int)AmmoType.HighExplosive], s.Weapons.Stock[(int)AmmoType.HighExplosive]), 30, 526, 560, 17, Ui.Dim);
        }

        /// <summary>Shows what goes to the store before the player agrees.</summary>
        public static void BuildDowngradeQuestion(BaseScreens s, Transform page)
        {
            var garage = s.Campaign.Garage;
            var lost = garage.LostByDowngrade;
            var things = lost.Count == 0 ? s.Text("downgrade.nothing") : s.Text("downgrade.stored", string.Join(", ", lost.Select(Lost)));
            string Lost(Item item) => item.Kind != ItemKind.Thickness ? s.Name(item)
                : s.Text("downgrade.thinner", s.Zone(item.Index), garage.Build.ThicknessMm(s.Combat, (ArmorZone)item.Index), garage.AfterDowngrade.ThicknessMm(s.Combat, (ArmorZone)item.Index));
            MenuScreen.Question(s, page, s.Text("downgrade.title", garage.Level - 1), $"{things}\n{s.Text("downgrade.back", garage.ReturnPrice)}", s.Text("downgrade.yes"), () =>
            {
                s.Campaign.RepairByDowngrade();
                s.Show(BaseScreens.Page.Base);
            }, BaseScreens.Page.Base, 6);
        }
    }
}
