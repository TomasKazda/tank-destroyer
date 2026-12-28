using System;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using static TankDestroyer.Core.ArmorZone;

namespace TankDestroyer.Tests
{
    public class GarageTests
    {
        static readonly int[] Stock = { 30, 8, 8, 1500, 0 };
        static readonly Item Level = new(ItemKind.Level), Aps = new(ItemKind.Aps), Camouflage = new(ItemKind.Camouflage), Composite = new(ItemKind.Material, 2), Alloy = new(ItemKind.Material, 0);
        static Item Thicker(ArmorZone z) => new(ItemKind.Thickness, (int)z); static Item Era(ArmorZone z) => new(ItemKind.Era, (int)z); static Item Slats(ArmorZone z) => new(ItemKind.Slats, (int)z); static Item Train(CrewRole r) => new(ItemKind.Training, (int)r);
        MissionDefinition _mission; CampaignState _state; CombatRules _combat; GarageRules _prices; EconomyRules _economy;

        [SetUp] public void SetUp()
        {
            _combat = ScriptableObject.CreateInstance<CombatRules>(); _prices = ScriptableObject.CreateInstance<GarageRules>(); _economy = ScriptableObject.CreateInstance<EconomyRules>(); _mission = ScriptableObject.CreateInstance<MissionDefinition>(); _mission.TextKey = "a"; _mission.Harder = new[] { new DifficultySetup { Reward = 1500 }, new DifficultySetup { Reward = 2200 } }; New();
        }
        void New() => _state = new CampaignState(_economy, Stock, _prices, _combat);
        static VehicleCondition Wreck() { var c = VehicleCondition.Fresh(Stock); for (var i = 0; i < c.Parts.Length; i++) c.Parts[i] = PartStatus.Disabled; for (var i = 0; i < c.Zones.Length; i++) c.Zones[i] = .5f; return c; }
        void Earn(int money) { _mission.Reward = 2 * money; while (_state.Money < money) { _state.Begin(_mission); _state.Finish(new MissionResult { End = MissionEnd.Success }, VehicleCondition.Fresh(Stock)); } _state.Spend(_state.Money - money); }
        void Fail() { _state.Begin(_mission); _state.Finish(new MissionResult { End = MissionEnd.NoWeapon }, Wreck()); }
        void Buy(params Item[] items) { foreach (var i in items) Assert.AreEqual(BuyResult.Ok, _state.Buy(i), i.ToString()); }

        [Test] public void Purchase_costs_its_price_and_is_put_on_at_once()
        {
            Earn(1000); Buy(Thicker(TurretFront)); Assert.AreEqual(790, _state.Money); Assert.AreEqual(2, _state.Garage.Build.Thickness[(int)TurretFront]); Buy(Alloy); Assert.AreEqual(390, _state.Money); Assert.AreEqual(ArmorMaterial.Alloy, _state.Garage.Build.Material); Assert.AreEqual(BuyResult.AlreadyOwned, _state.Buy(Alloy)); Assert.AreEqual(390, _state.Money);
        }

        [Test] public void Nothing_changes_without_money_or_with_a_damaged_tank()
        { Earn(100); Assert.AreEqual(BuyResult.NoMoney, _state.Buy(Alloy)); Assert.AreEqual(100, _state.Money); Earn(5000); Fail(); Assert.AreEqual(BuyResult.RepairFirst, _state.Buy(Alloy)); Assert.AreEqual(5000, _state.Money); Assert.IsFalse(_state.Garage.Owns(Alloy)); }

        [Test] public void Levels_open_the_better_protection()
        {
            Earn(20000); foreach (var (item, level) in new[] { (Era(HullFront), 2), (Composite, 3), (Aps, 4) }) { while (_state.Garage.Level < level) { Assert.AreEqual(BuyResult.LevelTooLow, _state.Buy(item), item.ToString()); Buy(Level); } Buy(item); }
            Assert.AreEqual(4, _state.Garage.Level); Assert.AreEqual(BuyResult.AlreadyOwned, _state.Buy(Level)); Assert.AreEqual(20000 - 5400 - 200 - 900 - 600, _state.Money);
        }

        [Test] public void Too_heavy_a_thing_is_not_sold()
        { Earn(5000); Buy(Thicker(TurretFront)); Assert.AreEqual(BuyResult.TooHeavy, _state.Buy(Thicker(HullFront))); Buy(Alloy, Thicker(HullFront)); var build = _state.Garage.Build; build.Material = ArmorMaterial.Steel; Assert.AreEqual(UseResult.TooHeavy, _state.Use(build)); Assert.AreEqual(ArmorMaterial.Alloy, _state.Garage.Build.Material); Buy(Level); Assert.AreEqual(UseResult.Ok, _state.Use(build)); }

        [Test] public void Only_owned_things_can_be_put_on()
        { var build = _state.Garage.Build; build.Thickness[0] = 2; Assert.AreEqual(UseResult.NotOwned, _state.Use(build)); build = _state.Garage.Build; build.Camouflage = true; Assert.AreEqual(UseResult.NotOwned, _state.Use(build)); build = _state.Garage.Build; build.Aps = true; Assert.AreEqual(UseResult.LevelTooLow, _state.Use(build)); }

        [Test] public void Stored_things_sell_for_half_and_worn_ones_do_not()
        {
            Earn(1000); Buy(Camouflage, Thicker(HullLeft)); Assert.IsFalse(_state.Sell(Camouflage)); Assert.IsFalse(_state.Sell(Alloy)); var build = _state.Garage.Build; build.Camouflage = false; build.Thickness[(int)HullLeft] = 1; _state.Use(build); CollectionAssert.AreEquivalent(new[] { Camouflage, Thicker(HullLeft) }, _state.Garage.Stored); var money = _state.Money;
            Assert.IsTrue(_state.Sell(Camouflage)); Assert.IsTrue(_state.Sell(Thicker(HullLeft))); Assert.AreEqual(money + 125 + 60, _state.Money); Assert.IsFalse(_state.Sell(Camouflage)); Assert.IsEmpty(_state.Garage.Stored);
        }

        [Test] public void Training_has_two_steps() { Earn(3000); Buy(Train(CrewRole.Gunner), Train(CrewRole.Gunner)); Assert.AreEqual(3, _state.Garage.Data.Training[1]); Assert.AreEqual(1600, _state.Money); Assert.AreEqual(BuyResult.AlreadyOwned, _state.Buy(Train(CrewRole.Gunner))); }

        [Test] public void Reserve_covers_two_repairs_after_a_failure_on_the_hardest_open_difficulty()
        { Assert.AreEqual(400, _state.SafeReserve); Earn(10); Assert.AreEqual(Difficulty.Medium, _state.HighestUnlocked); Assert.AreEqual(600, _state.SafeReserve); }

        [Test] public void Downgrade_is_offered_only_when_the_money_is_short_and_there_is_a_level_to_give()
        {
            Fail(); Assert.IsFalse(_state.CanDowngrade, "level 1 has the emergency repair"); _state.Repair(); Earn(1300); Buy(Level); Assert.IsFalse(_state.CanDowngrade, "nothing to repair"); Fail(); Assert.IsTrue(_state.CanDowngrade); Assert.IsFalse(_state.EmergencyRepair); _state.Repair(); Assert.IsFalse(_state.CanStart, "a level or money, nothing in between"); _state.RepairByDowngrade(); Assert.AreEqual(1, _state.Garage.Level); Assert.AreEqual(100, _state.Money); Assert.IsTrue(_state.CanStart);
            Assert.AreEqual(480, _state.Garage.Price(Level)); Earn(2000); Fail(); Assert.IsFalse(_state.CanDowngrade, "enough money");
        }

        [Test] public void Downgrade_stores_what_the_lower_level_may_not_have_and_gives_it_back()
        {
            Earn(20000); Buy(Level, Level, Level, Composite, Aps, Era(HullFront), Camouflage, Train(CrewRole.Driver)); _state.Spend(_state.Money); Fail(); _state.RepairByDowngrade(); var build = _state.Garage.Build; Assert.IsFalse(build.Aps); Assert.AreEqual(ArmorMaterial.Composite, build.Material); CollectionAssert.Contains(_state.Garage.Stored, Aps); Assert.AreEqual(2, _state.Garage.Data.Training[0]);
            Fail(); _state.RepairByDowngrade(); Assert.AreEqual(ArmorMaterial.Steel, _state.Garage.Build.Material); Assert.IsTrue(_state.Garage.Build.Era[0]); Fail(); _state.RepairByDowngrade(); Assert.IsFalse(_state.Garage.Build.Era[0]); Assert.IsTrue(_state.Garage.Build.Camouflage); Earn(20000); Buy(Level, Level, Level); build = _state.Garage.Build; build.Aps = true; build.Material = ArmorMaterial.Composite; build.Era[0] = true; Assert.AreEqual(UseResult.Ok, _state.Use(build));
        }

        [Test] public void Overweight_after_a_downgrade_thins_the_rear_first_and_the_turret_front_last()
        {
            Earn(20000); Buy(Level); foreach (var z in new[] { TurretFront, HullRear, Roof, TurretRear, HullFront, HullLeft }) if (_state.CanBuy(Thicker(z)) == BuyResult.Ok) Buy(Thicker(z)); Buy(Slats(TurretRear)); var before = _state.Garage.Build; _state.Spend(_state.Money); Fail(); CollectionAssert.AreEqual(_state.Garage.AfterDowngrade.Thickness, Shown()); int[] Shown() { var shown = _state.Garage.AfterDowngrade; _state.RepairByDowngrade(); CollectionAssert.AreEqual(shown.Thickness, _state.Garage.Build.Thickness); return shown.Thickness; }
            var after = _state.Garage.Build; Assert.IsTrue(after.Fits(_combat, 1)); Assert.IsFalse(after.Slats[(int)TurretRear]); Assert.AreEqual(1, after.Thickness[(int)HullRear]); Assert.AreEqual(before.Thickness[(int)TurretFront], after.Thickness[(int)TurretFront]);
        }

        [Test] public void Every_loss_of_a_downgrade_is_named_even_when_a_thicker_plate_is_already_stored()
        {
            Earn(20000); Buy(Level, Thicker(TurretFront), Thicker(HullFront), Thicker(HullFront)); var build = _state.Garage.Build; build.Thickness[0] = 2; Assert.AreEqual(UseResult.Ok, _state.Use(build)); CollectionAssert.Contains(_state.Garage.Stored, Thicker(HullFront)); Assert.IsFalse(build.Fits(_combat, 1)); CollectionAssert.Contains(_state.Garage.LostByDowngrade, Thicker(HullFront)); Assert.AreEqual(1, _state.Garage.AfterDowngrade.Thickness[0]);
        }

        [Test] public void Any_build_level_and_damage_ends_in_a_playable_state()
        {
            var random = new System.Random(7); var all = Enumerable.Range(0, 3).Select(i => new Item(ItemKind.Material, i)).Concat(Garage.EraZones.Select(Era)).Concat(Garage.SlatZones.Select(Slats)).Concat(Enumerable.Range(0, 8).Select(z => Thicker((ArmorZone)z))).Concat(new[] { Level, Level, Level, Aps, Camouflage, Train(CrewRole.Driver) }).ToArray();
            for (var i = 0; i < 5000; i++)
            {
                New(); Earn(20000); for (var n = random.Next(40); n > 0; n--) _state.Buy(all[random.Next(all.Length)]); _state.Spend(random.Next(2) == 0 ? _state.Money : random.Next(_state.Money)); Fail();
                if (_state.CanDowngrade) { var level = _state.Garage.Level; _state.RepairByDowngrade(); Assert.AreEqual(level - 1, _state.Garage.Level); } else _state.Repair(); Assert.IsTrue(_state.CanStart); Assert.IsTrue(_state.IsUnlocked(_mission, Difficulty.Easy)); Assert.AreEqual(UseResult.Ok, _state.Garage.Check(_state.Garage.Build), $"run {i}"); Assert.AreEqual(30, _state.Tank.Ammo[0]);
            }
        }

        [Test] public void Coming_back_costs_more_than_the_repair_it_avoided()
        { for (var level = 1; level < 4; level++) Assert.Greater(_prices.LevelPrice[level] * _prices.ReturnShare, _economy.Reward[2] * _economy.MostOfReward * _economy.AfterFailure); }

        [Test] public void Nine_tasks_do_not_pay_for_everything()
        { var income = 3 * _economy.Reward.Sum(); var all = _prices.LevelPrice.Sum() + _prices.MaterialPrice.Sum() + 2 * _prices.ThicknessPrice.Sum() + 3 * _prices.EraPrice + 4 * _prices.SlatsPrice + _prices.ApsPrice + _prices.CamouflagePrice + 3 * _prices.TrainingPrice.Sum(); Assert.AreEqual(14100, income); Assert.Greater(all, income); }
    }
}
