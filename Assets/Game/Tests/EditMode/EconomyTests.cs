using System;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class EconomyTests
    {
        static readonly int[] Stock = { 30, 8, 8, 1500, 0 };
        EconomyRules _rules; MissionDefinition _find, _hold; CampaignState _state;

        [SetUp] public void SetUp()
        {
            _rules = ScriptableObject.CreateInstance<EconomyRules>(); _find = ScriptableObject.CreateInstance<MissionDefinition>(); _hold = ScriptableObject.CreateInstance<MissionDefinition>(); _find.TextKey = "a"; _hold.TextKey = "b"; _state = new CampaignState(_rules, Stock);
        }
        [TearDown] public void TearDown() { foreach (var o in new UnityEngine.Object[] { _rules, _find, _hold }) UnityEngine.Object.DestroyImmediate(o); }

        static VehicleCondition Wreck() { var c = VehicleCondition.Fresh(Stock); for (var i = 0; i < c.Parts.Length; i++) c.Parts[i] = PartStatus.Disabled; for (var i = 0; i < c.Zones.Length; i++) c.Zones[i] = .5f; c.Ammo[0] = 2; c.Ammo[1] = 5; return c; }
        void Play(MissionDefinition mission, MissionEnd end, VehicleCondition tank) { _state.Begin(mission); _state.Finish(new MissionResult { End = end }, tank); }

        [Test] public void Undamaged_tank_costs_nothing() => Assert.AreEqual(0, Economy.RepairCost(VehicleCondition.Fresh(Stock), 1000, false, _rules));

        [Test] public void Price_adds_up()
        {
            var c = VehicleCondition.Fresh(Stock); c.Parts[(int)VehiclePart.RightTrack] = PartStatus.Disabled; c.Parts[(int)VehiclePart.Engine] = c.Parts[(int)VehiclePart.Optics] = PartStatus.Damaged; c.Zones[0] = .7f; c.Zones[2] = .75f;
            Assert.AreEqual(100 + 80 + 40 + 40 + 60 + 50, Economy.RepairCost(c, 1000, false, _rules)); Assert.AreEqual(185, Economy.RepairCost(c, 1000, true, _rules));
        }

        [Test] public void Price_never_goes_over_the_limits()
        {
            var random = new System.Random(4);
            for (var i = 0; i < 1000; i++)
            {
                var c = VehicleCondition.Fresh(Stock); for (var p = 0; p < c.Parts.Length; p++) c.Parts[p] = (PartStatus)random.Next(3); for (var z = 0; z < c.Zones.Length; z++) c.Zones[z] = .4f + .6f * (float)random.NextDouble();
                int won = Economy.RepairCost(c, 1000, false, _rules), lost = Economy.RepairCost(c, 1000, true, _rules); Assert.That(won, Is.InRange(1, 400)); Assert.That(lost, Is.InRange(1, 200)); Assert.LessOrEqual(lost, won / 2 + 3);
            }
        }

        [Test] public void Reward_comes_first_so_a_won_mission_always_pays_its_repair()
        { Play(_find, MissionEnd.Success, Wreck()); Assert.AreEqual(1000, _state.Money); Assert.AreEqual(400, _state.RepairPrice); Assert.IsFalse(_state.EmergencyRepair); Assert.IsFalse(_state.CanStart); _state.Repair(); Assert.AreEqual(600, _state.Money); Assert.IsTrue(_state.CanStart); Assert.AreEqual(0, _state.RepairPrice); }

        [Test] public void Second_success_of_the_same_mission_pays_half()
        { Play(_find, MissionEnd.Success, VehicleCondition.Fresh(Stock)); Assert.IsTrue(_state.IsDone(_find, Difficulty.Easy)); Assert.AreEqual(500, _state.RewardFor(_find, Difficulty.Easy)); Play(_find, MissionEnd.Success, VehicleCondition.Fresh(Stock)); Assert.AreEqual(1500, _state.Money); Play(_hold, MissionEnd.Success, VehicleCondition.Fresh(Stock)); Assert.AreEqual(2500, _state.Money); }

        [Test] public void Repair_after_a_repeated_success_is_measured_by_what_was_earned()
        { Play(_find, MissionEnd.Success, VehicleCondition.Fresh(Stock)); Play(_find, MissionEnd.Success, Wreck()); Assert.AreEqual(500, _state.LastResult.Reward); Assert.AreEqual(200, _state.RepairPrice); }

        [Test] public void Mission_is_paid_only_once()
        { _state.Begin(_find); var r = new MissionResult { End = MissionEnd.Success }; _state.Finish(r, VehicleCondition.Fresh(Stock)); _state.Finish(r, Wreck()); Assert.AreEqual(1000, _state.Money); Assert.IsTrue(_state.CanStart); }

        [Test] public void Failure_pays_nothing_and_repairs_for_what_is_left()
        {
            Play(_hold, MissionEnd.BridgeCrossed, Wreck()); Assert.AreEqual(0, _state.Money); Assert.AreEqual(200, _state.RepairPrice); Assert.IsTrue(_state.EmergencyRepair); Assert.IsFalse(_state.IsDone(_hold, Difficulty.Easy)); _state.Repair(); Assert.AreEqual(0, _state.Money); Assert.IsTrue(_state.CanStart);
            Assert.AreEqual(30, _state.Tank.Ammo[0], "free shells every time");
        }

        [Test] public void Emergency_repair_takes_the_rest_and_a_second_click_nothing()
        { Play(_find, MissionEnd.Success, VehicleCondition.Fresh(Stock)); _state.Spend(950); Play(_find, MissionEnd.NoWeapon, Wreck()); Assert.IsTrue(_state.EmergencyRepair); _state.Repair(); Assert.AreEqual(0, _state.Money); Play(_find, MissionEnd.Success, VehicleCondition.Fresh(Stock)); _state.Repair(); _state.Repair(); Assert.AreEqual(500, _state.Money); }

        [Test] public void Bought_shells_are_refilled_after_the_repair_and_only_with_money()
        {
            Play(_find, MissionEnd.Withdrawn, Wreck()); Assert.AreEqual(60, _state.RefillPrice); Assert.IsFalse(_state.Refill()); _state.Repair(); Assert.IsFalse(_state.Refill()); Assert.AreEqual(5, _state.Tank.Ammo[1]);
            Play(_hold, MissionEnd.Success, _state.Tank); Assert.IsTrue(_state.Refill()); Assert.AreEqual(8, _state.Tank.Ammo[1]); Assert.AreEqual(940, _state.Money); Assert.IsFalse(_state.Refill()); Assert.AreEqual(940, _state.Money);
        }

        [Test] public void New_campaign_starts_with_nothing_but_a_ready_tank() { Assert.AreEqual(0, _state.Money); Assert.IsTrue(_state.CanStart); Assert.AreEqual(1000, _state.RewardFor(_find, Difficulty.Easy)); Assert.IsNull(_state.LastResult); }
    }
}
