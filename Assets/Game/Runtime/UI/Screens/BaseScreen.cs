using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>Choice of a mission, repair and ammunition.</summary>
    static class BaseScreen
    {
        public static void Build(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            BaseScreens.Label(page, $"<b>{s.Text("base.title")}</b>", 60, 40, 800, 54);
            BaseScreens.Label(page, $"<b>{s.Text("base.money", c.Money)}</b>", 1060, 52, 800, 34, Ui.Accent, TextAlignmentOptions.TopRight);
            for (var i = 0; i < s.Missions.Length; i++) Card(s, page, i, 60 + 590 * i);
            Tank(s, page);

            var note = BaseScreens.Box(page, "Note", 60, 730, 1150, 130);
            var damaged = c.Tank.NeedsRepair;
            BaseScreens.Label(note, $"<b>{s.Text(damaged ? "base.repair_first" : "base.ready")}</b>", 30, 22, 1090, 26, damaged ? DamagePanel.Worse : DamagePanel.Good);
            BaseScreens.Label(note, s.Text(damaged ? c.EmergencyRepair ? "base.repair_first.poor" : "base.repair_first.detail" : "base.ready.detail"), 30, 68, 1090, 22, Ui.Bright);
            s.Button(page, "ToMenu", s.Text("base.to_menu"), 60, 900, 260, () => s.Show(BaseScreens.Page.Menu));
            s.Button(page, "Go", s.Text("base.go"), 1450, 900, 410, () => s.Show(BaseScreens.Page.Briefing), true, c.CanStart);
        }

        static void Card(BaseScreens s, Transform page, int index, float x)
        {
            var mission = s.Missions[index].Mission;
            var selected = index == s.Selected;
            var frame = Ui.Rect("Frame", page, Vector2.up, new Vector2(x, -140), new Vector2(560, 560));
            Ui.Fill(frame, selected ? Ui.Accent : new Color(.35f, .38f, .35f));
            var card = Ui.Rect("Card_" + mission.name, page, Vector2.up, new Vector2(x + 3, -143), new Vector2(554, 554));
            var image = card.gameObject.AddComponent<Image>();
            image.color = new Color(.06f, .075f, .06f, 1);
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => s.Choose(index, Difficulty.Easy));

            string T(string part) => s.Text($"{mission.TextKey}.{part}");
            BaseScreens.Label(card, $"<b>{T("title")}</b>", 27, 20, 500, 36);
            BaseScreens.Label(card, s.Text("difficulty.easy"), 27, 76, 500, 22, Ui.Dim);
            var picture = Ui.Rect("Picture", card, Vector2.up, new Vector2(27, -119), new Vector2(500, 190)).gameObject.AddComponent<RawImage>();
            picture.texture = s.Missions[index].Picture;
            picture.raycastTarget = false;
            BaseScreens.Label(card, $"<b>{T("goal")}</b>", 27, 326, 500, 24);
            BaseScreens.Label(card, $"{T("hint1")}\n{T("hint2")}", 27, 366, 500, 21, new Color(.75f, .78f, .75f), lines: 3);
            BaseScreens.Label(card, $"<b>{s.Text("base.reward", s.Campaign.RewardFor(mission, Difficulty.Easy))}</b>", 27, 488, 280, 26, Ui.Accent);
            var done = s.Campaign.IsDone(mission, Difficulty.Easy);
            BaseScreens.Label(card, s.Text(done ? "base.done" : "base.not_done"), 307, 492, 220, 22, done ? DamagePanel.Good : Ui.Dim, TextAlignmentOptions.TopRight);
        }

        static void Tank(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            var tank = c.Tank;
            var box = BaseScreens.Box(page, "Tank", 1240, 140, 620, 720);
            BaseScreens.Label(box, $"<b>{s.Text("base.tank")}</b>", 30, 20, 560, 36);
            BaseScreens.Label(box, s.Text("base.tank.build"), 30, 76, 560, 22, Ui.Dim);
            BaseScreens.Picture(box, tank, 150, 270, 1.05f);
            var damage = BaseScreens.Label(box, s.Damage(tank), 285, 120, 320, 21, lines: 10);
            damage.enableAutoSizing = true; // a tank shot to pieces has up to 17 lines
            (damage.fontSizeMin, damage.fontSizeMax) = (11, 21);

            var price = c.RepairPrice;
            var failed = c.LastResult is { Success: false };
            BaseScreens.Label(box, !tank.NeedsRepair ? s.Text("base.repair.none") : c.EmergencyRepair ? s.Text("base.repair.emergency", price) : s.Text(failed ? "base.repair.half" : "base.repair.full"), 30, 434, 560, 21, Ui.Dim);
            s.Button(box, "Repair", !tank.NeedsRepair ? s.Text("base.repair.done") : s.Text("base.repair", Mathf.Min(price, c.Money)), 30, 468, 560, () =>
            {
                c.Repair();
                s.Show(BaseScreens.Page.Base);
            }, true, tank.NeedsRepair);

            BaseScreens.Label(box, s.Text("base.ammo.free", tank.Ammo[(int)AmmoType.ArmorPiercing], tank.Ammo[(int)AmmoType.MachineGun]), 30, 558, 560, 21, Ui.Dim);
            BaseScreens.Label(box, s.Text("base.ammo.bought", tank.Ammo[(int)AmmoType.Heat], s.Weapons.Stock[(int)AmmoType.Heat], tank.Ammo[(int)AmmoType.HighExplosive], s.Weapons.Stock[(int)AmmoType.HighExplosive]), 30, 590, 560, 21);
            var refill = c.RefillPrice;
            s.Button(box, "Refill", refill == 0 ? s.Text("base.refill.done") : s.Text("base.refill", refill), 30, 630, 560, () =>
            {
                c.Refill();
                s.Show(BaseScreens.Page.Base);
            }, false, refill > 0 && !tank.NeedsRepair && c.Money >= refill);
        }
    }
}
