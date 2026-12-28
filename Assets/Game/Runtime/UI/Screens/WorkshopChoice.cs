using System;
using TankDestroyer.Core;

namespace TankDestroyer.Game
{
    enum WorkshopTab { Armor, AddOns, Crew, Vehicle, Store }

    /// <summary>The open tab and the chosen thing.</summary>
    sealed class WorkshopChoice
    {
        public WorkshopTab Tab { get; private set; }
        public Item Item { get; private set; } = new(ItemKind.Thickness, (int)ArmorZone.TurretFront);
        /// <summary>Thickness only, 1 to 3.</summary>
        public int Step { get; private set; } = 2;

        public void Open(WorkshopTab tab)
        {
            Tab = tab;
            Item = tab switch
            {
                WorkshopTab.Armor => new Item(ItemKind.Thickness, (int)ArmorZone.TurretFront), WorkshopTab.AddOns => new Item(ItemKind.Era, (int)ArmorZone.HullFront),
                WorkshopTab.Crew => new Item(ItemKind.Training, (int)CrewRole.Gunner), _ => new Item(ItemKind.Level)
            };
            Step = tab == WorkshopTab.Armor ? 2 : 0;
        }

        public void Choose(Item item, int step = 0) => (Item, Step) = (item, step);
    }

    /// <summary>What the big button would do with the chosen thing.</summary>
    sealed class WorkshopOffer
    {
        public VehicleBuild After;
        public int LevelAfter;
        /// <summary>Text of the button; when it is off, the reason why.</summary>
        public string Button;
        public Action Do;
        public int Price;
        public bool Changes;

        public static WorkshopOffer For(BaseScreens s)
        {
            var c = s.Campaign;
            var garage = c.Garage;
            var choice = s.Workshop;
            var item = choice.Item;
            var offer = new WorkshopOffer { After = garage.Build, LevelAfter = garage.Level, Changes = true };
            if (item.Kind == ItemKind.Thickness)
            {
                var owned = garage.Data.Thickness[item.Index];
                offer.After.Thickness[item.Index] = choice.Step;
                if (choice.Step == garage.Build.Thickness[item.Index]) return offer.Off(s, "workshop.worn", false);
                if (choice.Step <= owned) return offer.Wear(s);
                if (choice.Step > owned + 1) return offer.Off(s, "workshop.thinner_first");
                return offer.Buy(s);
            }
            if (item.Kind == ItemKind.Level)
            {
                offer.LevelAfter = Math.Min(GarageRules.TopLevel, garage.Level + 1);
                return garage.Owns(item) ? offer.Off(s, "workshop.top", false) : offer.Buy(s);
            }
            if (item.Kind == ItemKind.Training) return garage.Owns(item) ? offer.Off(s, "workshop.trained", false) : offer.Buy(s);

            offer.After = garage.With(item);
            if (!garage.Owns(item)) return offer.Buy(s);
            if (item.Kind == ItemKind.Material) return (int)garage.Build.Material == item.Index ? offer.Off(s, "workshop.worn", false) : offer.Wear(s);
            var on = item.Kind switch { ItemKind.Era => garage.Build.Era[item.Index], ItemKind.Slats => garage.Build.Slats[item.Index], ItemKind.Aps => garage.Build.Aps, _ => garage.Build.Camouflage };
            if (!on) return offer.Wear(s);
            switch (item.Kind)
            {
                case ItemKind.Era: offer.After.Era[item.Index] = false; break;
                case ItemKind.Slats: offer.After.Slats[item.Index] = false; break;
                case ItemKind.Aps: offer.After.Aps = false; break;
                default: offer.After.Camouflage = false; break;
            }
            return offer.Wear(s, "workshop.take_off");
        }

        WorkshopOffer Off(BaseScreens s, string reason, bool changes = true, params object[] args)
        {
            (Button, Do, Changes) = (s.Text(reason, args), null, changes);
            return this;
        }

        WorkshopOffer Wear(BaseScreens s, string text = "workshop.wear")
        {
            var garage = s.Campaign.Garage;
            switch (garage.Check(After))
            {
                case UseResult.LevelTooLow: return Off(s, "workshop.from_level", true, garage.NeededLevel(s.Workshop.Item));
                case UseResult.TooHeavy: return Off(s, "workshop.too_heavy");
            }
            Button = s.Text(text);
            Do = () =>
            {
                s.Campaign.Use(After);
                s.Show(BaseScreens.Page.Workshop);
            };
            return this;
        }

        WorkshopOffer Buy(BaseScreens s)
        {
            var c = s.Campaign;
            var item = s.Workshop.Item;
            Price = c.Garage.Price(item);
            switch (c.CanBuy(item))
            {
                case BuyResult.LevelTooLow: return Off(s, "workshop.from_level", true, c.Garage.NeededLevel(item));
                case BuyResult.RepairFirst: return Off(s, "workshop.repair_first");
                case BuyResult.NoMoney: return Off(s, "workshop.no_money", true, Price, Price - c.Money);
                case BuyResult.TooHeavy: return Off(s, "workshop.too_heavy");
            }
            Button = s.Text("workshop.buy", Price);
            Do = () =>
            {
                if (c.Money - Price < c.SafeReserve) s.Show(BaseScreens.Page.ReserveQuestion);
                else Confirm(s);
            };
            return this;
        }

        public static void Confirm(BaseScreens s)
        {
            s.Campaign.Buy(s.Workshop.Item);
            s.Show(BaseScreens.Page.Workshop);
        }
    }
}
