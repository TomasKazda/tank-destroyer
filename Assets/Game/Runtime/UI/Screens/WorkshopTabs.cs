using System;
using System.Collections.Generic;
using System.Linq;
using TankDestroyer.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>The left side of the workshop. Each row only chooses, the big button on the right acts.</summary>
    static class WorkshopTabs
    {
        static readonly ArmorZone[] Zones = (ArmorZone[])Enum.GetValues(typeof(ArmorZone));

        /// <summary>A row or a card that can be chosen.</summary>
        static Button Cell(BaseScreens s, Transform box, string name, float x, float y, float width, float height, Item item, int step, bool filled)
        {
            var chosen = s.Workshop.Item.Equals(item) && s.Workshop.Step == step;
            if (chosen) Ui.Fill(Ui.Rect("Frame", box, Vector2.up, new Vector2(x - 3, 3 - y), new Vector2(width + 6, height + 6)), Ui.Accent);
            var button = s.Button(box, name, "", x, y, width, () => WorkshopScreen.Choose(s, item, step), height: height);
            s.Explain(button, item.Kind switch { ItemKind.Material => "note.material." + ((ArmorMaterial)item.Index).ToString().ToLowerInvariant(), ItemKind.Training => "note.training." + ((CrewRole)item.Index).ToString().ToLowerInvariant(), _ => "note.item." + item.Kind.ToString().ToLowerInvariant() });
            button.targetGraphic.color = filled ? Ui.Accent : WorkshopScreen.Row;
            return button;
        }

        /// <summary>"použito", "máš", "za 400" or "od stupně 3"</summary>
        static (string, Color) State(BaseScreens s, Item item, bool worn)
        {
            var garage = s.Campaign.Garage;
            if (worn) return (s.Text("workshop.state.worn"), Ui.Accent);
            if (garage.Level < garage.NeededLevel(item)) return (s.Text("workshop.state.level", garage.NeededLevel(item)), DamagePanel.Worse);
            return garage.Owns(item) ? (s.Text("workshop.state.owned"), DamagePanel.Good) : (s.Text("workshop.state.price", garage.Price(item)), Ui.Accent);
        }

        /// <summary>Name of the chosen thing with its price.</summary>
        public static string Title(BaseScreens s)
        {
            var item = s.Workshop.Item;
            return item.Kind switch
            {
                ItemKind.Thickness => s.Text("item.thickness", Ui.Capital(s.Zone(item.Index)), s.Combat.Of((ArmorZone)item.Index).Thickness(s.Workshop.Step)),
                ItemKind.Training => s.Text("item.training", s.Text("role." + ((CrewRole)item.Index).ToString().ToLowerInvariant()), Mathf.Min(GarageRules.TopTraining, s.Campaign.Garage.Data.Training[item.Index] + 1)),
                ItemKind.Level => s.Text("item.level", Mathf.Min(GarageRules.TopLevel, s.Campaign.Garage.Level + 1)),
                _ => s.Name(item)
            };
        }

        public static void Armor(BaseScreens s, Transform box)
        {
            var garage = s.Campaign.Garage;
            var build = garage.Build;
            BaseScreens.Label(box, $"<b>{s.Text("workshop.material")}</b>", 30, 14, 400, 26);
            for (var i = 0; i < 3; i++)
            {
                var item = new Item(ItemKind.Material, i);
                var key = "material." + ((ArmorMaterial)i).ToString().ToLowerInvariant();
                var card = Cell(s, box, "Material_" + (ArmorMaterial)i, 30 + 283 * i, 56, 270, 110, item, 0, false).transform;
                var (state, color) = State(s, item, (int)build.Material == i);
                BaseScreens.Label(card, $"<b>{Ui.Capital(s.Text(key))}</b>", 18, 6, 240, 25);
                BaseScreens.Label(card, s.Text(key + ".detail"), 18, 44, 245, 17, WorkshopScreen.Grey);
                BaseScreens.Label(card, state, 18, 74, 240, 19, color);
            }

            BaseScreens.Label(box, $"<b>{s.Text("workshop.thickness")}</b>", 30, 186, 400, 26);
            BaseScreens.Label(box, s.Text("workshop.thickness.hint"), 430, 194, 440, 17, WorkshopScreen.Grey, TextAlignmentOptions.TopRight);
            for (var i = 0; i < Zones.Length; i++)
            {
                var item = new Item(ItemKind.Thickness, i);
                var y = 232 + 57 * i;
                BaseScreens.Label(box, Ui.Capital(s.Zone(i)), 40, y + 6, 200, 22);
                for (var step = 1; step <= GarageRules.TopThickness; step++)
                {
                    var worn = build.Thickness[i] == step;
                    var cell = Cell(s, box, $"{Zones[i]}_{step}", 240 + 150 * (step - 1), y, 138, 44, item, step, worn).transform;
                    BaseScreens.Label(cell, s.Text("workshop.mm", s.Combat.Of(Zones[i]).Thickness(step) * build.ThicknessScale), 0, 6, 138, 21, worn ? Ui.Ink : step <= garage.Data.Thickness[i] ? Ui.Bright : Ui.Dim, TextAlignmentOptions.Top);
                }
                BaseScreens.Label(box, garage.Owns(item) ? s.Text("workshop.state.all") : s.Text("workshop.next", garage.Price(item)), 690, y + 8, 180, 19, garage.Owns(item) ? DamagePanel.Good : Ui.Accent, TextAlignmentOptions.TopRight);
            }
        }

        public static void AddOns(BaseScreens s, Transform box)
        {
            var build = s.Campaign.Garage.Build;
            var y = 14f;
            Part("workshop.era", Garage.EraZones.Select(z => (new Item(ItemKind.Era, (int)z), build.Era[(int)z], Ui.Capital(s.Zone((int)z)))));
            Part("workshop.slats", Garage.SlatZones.Select(z => (new Item(ItemKind.Slats, (int)z), build.Slats[(int)z], Ui.Capital(s.Zone((int)z)))));
            Part("workshop.others", new[] { (new Item(ItemKind.Aps), build.Aps, s.Text("item.aps")), (new Item(ItemKind.Camouflage), build.Camouflage, s.Text("item.camouflage")) });

            void Part(string title, IEnumerable<(Item item, bool worn, string name)> things)
            {
                BaseScreens.Label(box, $"<b>{s.Text(title)}</b>", 30, y, 400, 26);
                BaseScreens.Label(box, s.Text(title + ".detail"), 330, y + 6, 540, 17, WorkshopScreen.Grey, TextAlignmentOptions.TopRight);
                y += 44;
                foreach (var (item, worn, name) in things)
                {
                    var row = Cell(s, box, $"{item.Kind}_{item.Index}", 30, y, 840, 46, item, 0, false).transform;
                    var (state, color) = State(s, item, worn);
                    BaseScreens.Label(row, name, 18, 7, 500, 21);
                    BaseScreens.Label(row, state, 560, 8, 262, 19, color, TextAlignmentOptions.TopRight);
                    y += 54;
                }
                y += 14;
            }
        }

        /// <summary>Numbers of one crew member at two levels.</summary>
        public static IEnumerable<(string name, string before, string after)> Skill(BaseScreens s, CrewRole role, int before, int after)
        {
            var skills = s.Skills;
            string Percent(float share) => s.Text("workshop.percent", share * 100);
            string Times(float x) => s.Text("workshop.times", x);
            string Zoom(int level) => s.Text("hud.magnification", Magnifier.Gunner(level - 1)[^1]);
            string Metres(int level) => s.Text("hud.distance", AutoNavigator.BaseSpotRange * CrewSkills.At(skills.NavigatorRange, level));
            switch (role)
            {
                case CrewRole.Driver:
                    yield return (s.Text("workshop.skill.speed"), Percent(CrewSkills.At(skills.DriverSpeed, before)), Percent(CrewSkills.At(skills.DriverSpeed, after)));
                    break;
                case CrewRole.Gunner:
                    yield return (s.Text("workshop.skill.spread"), Times(CrewSkills.At(skills.GunnerSpread, before)), Times(CrewSkills.At(skills.GunnerSpread, after)));
                    yield return (s.Text("workshop.skill.reload"), Times(CrewSkills.At(skills.GunnerDelay, before)), Times(CrewSkills.At(skills.GunnerDelay, after)));
                    yield return (s.Text("workshop.skill.zoom"), Zoom(before), Zoom(after));
                    break;
                default:
                    yield return (s.Text("workshop.skill.range"), Metres(before), Metres(after));
                    break;
            }
        }

        public static void Crew(BaseScreens s, Transform box)
        {
            var training = s.Campaign.Garage.Data.Training;
            BaseScreens.Label(box, $"<b>{s.Text("workshop.crew")}</b>", 30, 14, 400, 26);
            BaseScreens.Label(box, s.Text("workshop.crew.detail"), 30, 52, 840, 19, WorkshopScreen.Grey);
            for (var role = CrewRole.Driver; role <= CrewRole.Navigator; role++)
            {
                var item = new Item(ItemKind.Training, (int)role);
                var card = Cell(s, box, "Training_" + role, 30, 96 + 196 * (int)role, 840, 180, item, 0, false).transform;
                var key = role.ToString().ToLowerInvariant();
                BaseScreens.Label(card, $"<b>{s.Text("role." + key)}</b>", 20, 10, 300, 27);
                var owned = s.Campaign.Garage.Owns(item);
                BaseScreens.Label(card, owned ? s.Text("workshop.state.all") : s.Text("workshop.next", s.Campaign.Garage.Price(item)), 560, 16, 260, 20, owned ? DamagePanel.Good : Ui.Accent, TextAlignmentOptions.TopRight);
                for (var level = 1; level <= GarageRules.TopTraining; level++)
                {
                    var x = 20 + 268 * (level - 1);
                    var now = training[(int)role] == level;
                    var step = Ui.Rect("Level", card, Vector2.up, new Vector2(x, -56), new Vector2(256, 112));
                    Ui.Fill(step, now ? Ui.Accent : new Color(.15f, .17f, .15f, 1));
                    var ink = now ? Ui.Ink : level < training[(int)role] ? Ui.Bright : WorkshopScreen.Grey;
                    BaseScreens.Label(step, $"<b>{s.Text("workshop.crew.level", level)}</b>", 12, 4, 236, 18, ink);
                    var rows = string.Join("\n", Skill(s, role, level, level).Select(r => $"{r.name}: {r.before}"));
                    BaseScreens.Label(step, rows, 12, 32, 240, 15, ink, lines: 3);
                }
            }
        }

        public static void Vehicle(BaseScreens s, Transform box)
        {
            var garage = s.Campaign.Garage;
            BaseScreens.Label(box, $"<b>{s.Text("workshop.levels")}</b>", 30, 14, 400, 26);
            BaseScreens.Label(box, s.Text("workshop.levels.detail"), 30, 52, 840, 19, WorkshopScreen.Grey);
            for (var level = 1; level <= GarageRules.TopLevel; level++)
            {
                var now = level == garage.Level;
                var row = Ui.Rect("Level_" + level, box, Vector2.up, new Vector2(30, -96 - 148 * (level - 1)), new Vector2(840, 134));
                Ui.Fill(row, now ? Ui.Accent : WorkshopScreen.Row);
                var ink = now ? Ui.Ink : level < garage.Level ? Ui.Bright : WorkshopScreen.Grey;
                BaseScreens.Label(row, $"<b>{s.Text("workshop.level", level)}</b>", 20, 10, 300, 26, ink);
                BaseScreens.Label(row, s.Text("workshop.level.numbers", s.Combat.CapacityKg[level - 1] / 1000, s.Prices.EnginePower[level - 1] * 100, s.Weapons.PenetrationMm[0] * s.Prices.Penetration[level - 1]), 20, 54, 800, 20, ink);
                BaseScreens.Label(row, s.Text("workshop.battle.level." + level), 20, 90, 800, 19, ink);
                var price = level == garage.Level + 1 ? s.Text("workshop.state.price", garage.Price(new Item(ItemKind.Level))) : now ? s.Text("workshop.state.worn") : null;
                if (price != null) BaseScreens.Label(row, $"<b>{price}</b>", 540, 14, 280, 21, now ? Ui.Ink : Ui.Accent, TextAlignmentOptions.TopRight);
            }
        }

        public static void Store(BaseScreens s, Transform box)
        {
            var c = s.Campaign;
            var stored = c.Garage.Stored;
            BaseScreens.Label(box, $"<b>{s.Text("workshop.store")}</b>", 30, 14, 600, 26);
            if (stored.Count == 0) BaseScreens.Label(box, s.Text("workshop.store.empty"), 30, 60, 840, 21, WorkshopScreen.Grey);
            for (var i = 0; i < stored.Count; i++)
            {
                var item = stored[i];
                var y = 58 + 37 * i; // up to 17 things
                BaseScreens.Label(box, s.Name(item), 40, y + 4, 420, 19);
                var build = c.Garage.With(item);
                if (item.Kind == ItemKind.Thickness) build.Thickness[item.Index] = c.Garage.Data.Thickness[item.Index];
                var fits = c.Garage.Check(build);
                Small(s, box, "Wear_" + i, s.Text(fits switch { UseResult.Ok => "workshop.wear", UseResult.TooHeavy => "workshop.too_heavy", _ => "workshop.from_level" }, c.Garage.NeededLevel(item)), 470, y, 200, () => c.Use(build), fits == UseResult.Ok);
                Small(s, box, "Sell_" + i, s.Text("workshop.sell", c.Garage.SellPrice(item)), 680, y, 190, () => c.Sell(item), true);
            }
        }

        static void Small(BaseScreens s, Transform box, string name, string text, float x, float y, float width, Action act, bool enabled)
        {
            var button = s.Button(box, name, "", x, y, width, () =>
            {
                act();
                s.Show(BaseScreens.Page.Workshop);
            }, enabled: enabled, height: 32);
            BaseScreens.Label(button.transform, text, 0, 4, width, 17, enabled ? Ui.Bright : Ui.Dim, TextAlignmentOptions.Top);
        }
    }
}
