using System.Collections.Generic;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>
    /// The workshop: what can be bought or put on is on the left, what it does to the tank and to the next battle on the right.
    /// </summary>
    static class WorkshopScreen
    {
        internal static readonly Color Row = new(.24f, .26f, .24f, 1), Grey = new(.75f, .78f, .75f);

        public static void Build(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            BaseScreens.Label(page, $"<b>{s.Text("workshop.title")}</b>", 60, 36, 800, 54);
            BaseScreens.Label(page, $"<b>{s.Text("base.money", c.Money)}</b>", 1060, 36, 800, 34, Ui.Accent, TextAlignmentOptions.TopRight);
            s.Explain(BaseScreens.Label(page, s.Text("workshop.reserve", c.SafeReserve), 1460, 88, 400, 21, c.Money < c.SafeReserve ? DamagePanel.Worse : Grey, TextAlignmentOptions.TopRight), "note.reserve");
            var stored = c.Garage.Stored.Count;
            for (var tab = WorkshopTab.Armor; tab <= WorkshopTab.Store; tab++)
            {
                var open = tab;
                var name = s.Text("workshop.tab." + tab.ToString().ToLowerInvariant(), stored);
                s.Button(page, "Tab_" + tab, name, 60 + 200 * (int)tab, 122, 190, () =>
                {
                    s.Workshop.Open(open);
                    s.Show(BaseScreens.Page.Workshop);
                }, s.Workshop.Tab == tab, height: 54);
            }

            var left = BaseScreens.Box(page, "Left", 60, 190, 900, 700);
            switch (s.Workshop.Tab)
            {
                case WorkshopTab.Armor: WorkshopTabs.Armor(s, left); break;
                case WorkshopTab.AddOns: WorkshopTabs.AddOns(s, left); break;
                case WorkshopTab.Crew: WorkshopTabs.Crew(s, left); break;
                case WorkshopTab.Vehicle: WorkshopTabs.Vehicle(s, left); break;
                default: WorkshopTabs.Store(s, left); break;
            }
            Result(s, BaseScreens.Box(page, "Right", 990, 190, 870, 700));
            s.Button(page, "ToBase", s.Text("workshop.to_base"), 60, 930, 300, () => s.Show(BaseScreens.Page.Base));
            if (s.Tour > 0) Tour(s, page);
            BaseScreens.Label(page, s.Text(c.Tank.NeedsRepair ? "workshop.hint.repair" : "workshop.hint"), 400, 948, 1400, 22, c.Tank.NeedsRepair ? DamagePanel.Worse : Grey);
        }

        /// <summary>Three notes for the first visit, each next to what it talks about.</summary>
        static void Tour(BaseScreens s, Transform page)
        {
            const int notes = 3;
            var (x, y) = s.Tour switch { 1 => (380f, 360f), 2 => (1010f, 560f), _ => (1010f, 240f) };
            var frame = Ui.Rect("TourFrame", page, Vector2.up, new Vector2(x - 4, 4 - y), new Vector2(608, 238));
            Ui.Fill(frame, Ui.Accent);
            var box = BaseScreens.Box(page, "Tour", x, y, 600, 230, 1);
            BaseScreens.Label(box, $"<b>{s.Text("workshop.tour." + s.Tour)}</b>", 24, 14, 480, 26, Ui.Accent);
            BaseScreens.Label(box, s.Text("lesson.of", s.Tour, notes), 480, 20, 96, 18, Ui.Dim, TextAlignmentOptions.TopRight);
            BaseScreens.Label(box, s.Text($"workshop.tour.{s.Tour}.text"), 24, 58, 552, 21, lines: 3);
            s.Button(box, "TourNext", s.Text(s.Tour < notes ? "workshop.tour.next" : "workshop.tour.end"), 24, 164, 260, () =>
            {
                s.Tour = s.Tour < notes ? s.Tour + 1 : 0;
                s.Show(BaseScreens.Page.Workshop);
            }, true, height: 50);
        }

        internal static void Choose(BaseScreens s, Item item, int step = 0)
        {
            s.Workshop.Choose(item, step);
            s.Show(BaseScreens.Page.Workshop);
        }

        static void Result(BaseScreens s, Transform box)
        {
            var c = s.Campaign;
            var garage = c.Garage;
            var now = garage.Build;
            var choice = s.Workshop;
            var offer = choice.Tab == WorkshopTab.Store ? null : WorkshopOffer.For(s);
            var picture = BaseScreens.Picture(box, c.Tank, 200, 210, 1.2f, now.Aps);
            picture.OnZone(zone =>
            {
                if (choice.Tab != WorkshopTab.Armor) s.Workshop.Open(WorkshopTab.Armor);
                Choose(s, new Item(ItemKind.Thickness, (int)zone), Mathf.Min(GarageRules.TopThickness, garage.Data.Thickness[(int)zone] + 1));
            });
            if (choice.Item.Kind is ItemKind.Thickness or ItemKind.Era or ItemKind.Slats && offer != null) picture.Mark((ArmorZone)choice.Item.Index);
            BaseScreens.Label(box, $"<b>{s.Text("workshop.level", garage.Level)}</b>", 0, 374, 400, 24, align: TextAlignmentOptions.Top);

            if (offer == null)
            {
                BaseScreens.Label(box, $"<b>{s.Text("workshop.store")}</b>", 410, 20, 430, 26);
                BaseScreens.Label(box, s.Text("workshop.store.detail"), 410, 64, 430, 21, Grey, lines: 6);
                return;
            }

            BaseScreens.Label(box, $"<b>{s.Text(offer.Changes ? "workshop.now_and_then" : "workshop.now")}</b>", 410, 20, 430, 26);
            BaseScreens.Label(box, WorkshopTabs.Title(s), 410, 60, 430, 21, Ui.Accent);
            var y = 106f;
            foreach (var (name, before, after, better) in Numbers(s, now, offer))
            {
                var same = !offer.Changes || before == after;
                s.Explain(BaseScreens.Label(box, name, 410, y, 210, 20, Grey), NoteOf(s, name));
                BaseScreens.Label(box, before, 590, y, 110, 20, align: TextAlignmentOptions.TopRight);
                if (!same) BaseScreens.Label(box, $"<b>{after}</b>", 710, y, 130, 20, better ? DamagePanel.Good : DamagePanel.Worse, TextAlignmentOptions.TopRight);
                y += 44;
            }

            Ui.Fill(Ui.Rect("Line", box, Vector2.up, new Vector2(20, -426), new Vector2(830, 2)), new Color(.47f, .49f, .47f));
            BaseScreens.Label(box, $"<b>{s.Text("workshop.battle")}</b>", 30, 442, 800, 24);
            y = 482;
            foreach (var (text, color) in Battle(s, now, offer))
            {
                BaseScreens.Label(box, text, 30, y, 810, 20, color);
                y += 34;
            }
            s.Button(box, "Do", offer.Button, 30, 620, 810, () => offer.Do(), true, offer.Do != null, 58);
        }

        /// <summary>Which note belongs to a row; the rows are made of texts.</summary>
        static string NoteOf(BaseScreens s, string name)
        {
            foreach (var key in new[] { "mass", "load", "capacity", "speed", "shell", "power" })
                if (s.Text("workshop." + key) == name) return "note.workshop." + key;
            return "note.workshop.zone";
        }

        /// <summary>Name, now, after, whether the change is for the better.</summary>
        static IEnumerable<(string, string, string, bool)> Numbers(BaseScreens s, VehicleBuild now, WorkshopOffer offer)
        {
            var garage = s.Campaign.Garage;
            var item = s.Workshop.Item;
            if (item.Kind == ItemKind.Training)
            {
                foreach (var row in WorkshopTabs.Skill(s, (CrewRole)item.Index, garage.Data.Training[item.Index], Mathf.Min(GarageRules.TopTraining, garage.Data.Training[item.Index] + 1))) yield return (row.name, row.before, row.after, true);
                yield break;
            }

            string Tons(float kg) => s.Text("workshop.tons", kg / 1000);
            float massNow = now.MassKg(s.Combat), massThen = offer.After.MassKg(s.Combat), loadNow = now.LoadKg(s.Combat), loadThen = offer.After.LoadKg(s.Combat);
            float speedNow = s.TopSpeed(now, garage.Level), speedThen = s.TopSpeed(offer.After, offer.LevelAfter);
            yield return (s.Text("workshop.mass"), Tons(massNow), Tons(massThen), massThen < massNow);
            yield return (s.Text("workshop.load"), Tons(loadNow), Tons(loadThen), loadThen < loadNow);
            yield return (s.Text("workshop.capacity"), Tons(s.Combat.CapacityKg[garage.Level - 1]), Tons(s.Combat.CapacityKg[offer.LevelAfter - 1]), true);
            yield return (s.Text("workshop.speed"), s.Text("hud.speed", speedNow.ToString("0")), s.Text("hud.speed", speedThen.ToString("0")), speedThen > speedNow);
            if (item.Kind == ItemKind.Thickness)
            {
                string Mm(VehicleBuild b) => s.Text("workshop.mm", b.ThicknessMm(s.Combat, (ArmorZone)item.Index));
                yield return (Ui.Capital(s.Zone(item.Index)), Mm(now), Mm(offer.After), offer.After.Thickness[item.Index] > now.Thickness[item.Index]);
            }
            if (item.Kind != ItemKind.Level) yield break;
            string Shell(int level) => s.Text("workshop.mm", s.Weapons.PenetrationMm[(int)AmmoType.ArmorPiercing] * s.Prices.Penetration[level - 1]);
            string Power(int level) => s.Text("workshop.percent", s.Prices.EnginePower[level - 1] * 100);
            yield return (s.Text("workshop.shell"), Shell(garage.Level), Shell(offer.LevelAfter), true);
            yield return (s.Text("workshop.power"), Power(garage.Level), Power(offer.LevelAfter), true);
        }

        /// <summary>What the numbers mean against the enemies of the hardest difficulty the player can go to.</summary>
        static IEnumerable<(string, Color)> Battle(BaseScreens s, VehicleBuild now, WorkshopOffer offer)
        {
            var c = s.Campaign;
            var item = s.Workshop.Item;
            switch (item.Kind)
            {
                case ItemKind.Training:
                    yield return (s.Text("workshop.battle.training." + ((CrewRole)item.Index).ToString().ToLowerInvariant()), Ui.Bright);
                    yield return (s.Text("workshop.battle.training"), Grey);
                    yield break;
                case ItemKind.Level:
                    yield return (s.Text("workshop.battle.level." + offer.LevelAfter), Ui.Bright);
                    yield return (s.Text("workshop.battle.level"), Grey);
                    yield break;
                case ItemKind.Aps or ItemKind.Camouflage:
                    yield return (s.Text("workshop.battle." + item.Kind.ToString().ToLowerInvariant(), s.Combat.ApsCharges), Ui.Bright);
                    break;
                default:
                    foreach (var zone in item.Kind == ItemKind.Material ? new[] { ArmorZone.HullFront } : new[] { (ArmorZone)item.Index })
                    {
                        var shell = s.Prices.EnemyShell[(int)c.HighestUnlocked];
                        yield return Forecast(s, "workshop.forecast.shell", now, offer, zone, AmmoType.ArmorPiercing, shell);
                        yield return Forecast(s, "workshop.forecast.missile", now, offer, zone, AmmoType.Missile, s.Prices.EnemyMissile);
                    }
                    break;
            }
            var spare = s.Combat.CapacityKg[offer.LevelAfter - 1] - offer.After.LoadKg(s.Combat);
            yield return spare < 0 ? (s.Text("workshop.over", -spare / 1000), DamagePanel.Bad) : (s.Text("workshop.spare", spare / 1000), spare < 1000 ? DamagePanel.Worse : Grey);
        }

        static (string, Color) Forecast(BaseScreens s, string key, VehicleBuild now, WorkshopOffer offer, ArmorZone zone, AmmoType ammo, float mm)
        {
            bool before = ArmorForecast.Stops(now, s.Combat, zone, ammo, mm), after = offer.Changes ? ArmorForecast.Stops(offer.After, s.Combat, zone, ammo, mm) : before;
            var change = before == after ? after ? "stops" : "holes" : after ? "will_stop" : "will_not_stop";
            return ($"{s.Text(key, mm)}, {s.Zone((int)zone)}: {s.Text("workshop.forecast." + change)}", before == after ? Grey : after ? DamagePanel.Good : DamagePanel.Bad);
        }

        public static void BuildReserveQuestion(BaseScreens s, Transform page)
        {
            var c = s.Campaign;
            var price = c.Garage.Price(s.Workshop.Item);
            MenuScreen.Question(s, page, s.Text("workshop.below_reserve"), s.Text("workshop.below_reserve.detail", c.Money - price, c.SafeReserve), s.Text("workshop.buy", price), () => WorkshopOffer.Confirm(s), BaseScreens.Page.Workshop);
        }
    }
}
