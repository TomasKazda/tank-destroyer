using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class CampaignTests
    {
        static readonly int[] Stock = { 30, 8, 8, 1500, 0 };
        MissionDefinition _find, _hold; CampaignState _state;

        static MissionDefinition Mission(string key) { var m = ScriptableObject.CreateInstance<MissionDefinition>(); m.TextKey = key; m.Harder = new[] { new DifficultySetup { Reward = 1500 }, new DifficultySetup { Reward = 2200 } }; return m; }
        [SetUp] public void SetUp() { _find = Mission("a"); _hold = Mission("b"); _state = new CampaignState(ScriptableObject.CreateInstance<EconomyRules>(), Stock); }
        void Play(MissionDefinition m, Difficulty d, MissionEnd end = MissionEnd.Success) { _state.Begin(m, d); _state.Finish(new MissionResult { End = end }, VehicleCondition.Fresh(Stock)); }
        bool[] Open(MissionDefinition m) => new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard }.Select(d => _state.IsUnlocked(m, d)).ToArray();

        [Test] public void Each_success_unlocks_the_next_difficulty_of_the_same_mission()
        {
            CollectionAssert.AreEqual(new[] { true, false, false }, Open(_find)); Play(_find, Difficulty.Easy); CollectionAssert.AreEqual(new[] { true, true, false }, Open(_find)); CollectionAssert.AreEqual(new[] { true, false, false }, Open(_hold)); Play(_find, Difficulty.Medium); CollectionAssert.AreEqual(new[] { true, true, true }, Open(_find));
        }

        [Test] public void Failure_and_withdrawal_unlock_nothing([Values(MissionEnd.NoWeapon, MissionEnd.Withdrawn)] MissionEnd end) { Play(_find, Difficulty.Easy, end); CollectionAssert.AreEqual(new[] { true, false, false }, Open(_find)); Assert.AreEqual(0, _state.Money); }

        [Test] public void Every_difficulty_pays_its_own_reward_once_in_full()
        {
            var expected = 0; foreach (var (d, reward) in new[] { (Difficulty.Easy, 1000), (Difficulty.Medium, 1500), (Difficulty.Hard, 2200) }) { Assert.AreEqual(reward, _state.RewardFor(_find, d)); Play(_find, d); Assert.AreEqual(expected += reward, _state.Money); Play(_find, d); Assert.AreEqual(expected += reward / 2, _state.Money); }
        }

        [Test] public void Repair_after_a_failure_is_limited_by_the_reward_of_that_difficulty()
        {
            var wreck = VehicleCondition.Fresh(Stock); for (var i = 0; i < wreck.Parts.Length; i++) wreck.Parts[i] = PartStatus.Disabled; for (var i = 0; i < 8; i++) wreck.Zones[i] = .5f;
            foreach (var (d, most) in new[] { (Difficulty.Easy, 200), (Difficulty.Medium, 300), (Difficulty.Hard, 440) }) { _state.Begin(_find, d); _state.Finish(new MissionResult { End = MissionEnd.NoWeapon }, wreck); Assert.AreEqual(most, _state.RepairPrice, d.ToString()); Assert.AreEqual(d, _state.LastResult.Difficulty); }
        }

        [Test] public void Two_failures_never_cost_more_than_one_success([Values] Difficulty difficulty)
        {
            var worst = VehicleCondition.Fresh(Stock); for (var i = 0; i < worst.Parts.Length; i++) worst.Parts[i] = PartStatus.Disabled; for (var i = 0; i < 8; i++) worst.Zones[i] = .4f; var reward = _find.At(difficulty).Reward; var rules = ScriptableObject.CreateInstance<EconomyRules>(); Assert.LessOrEqual(2 * Economy.RepairCost(worst, reward, true, rules), reward - Economy.RepairCost(worst, reward, false, rules)); Assert.AreEqual(reward, rules.Reward[(int)difficulty]);
        }

        static MissionDefinition Real(string name) => AssetDatabase.LoadAssetAtPath<MissionDefinition>($"Assets/Game/Data/Missions/{name}.asset");

        [Test] public void No_two_vehicles_of_a_wave_start_at_the_same_place([Values("FindAndDestroy", "HoldTheBridge", "Pursuit")] string name, [Values] Difficulty difficulty)
        { var all = Real(name).At(difficulty).Enemies; foreach (var a in all) foreach (var b in all) if (a != b && a.Wave == b.Wave) Assert.Greater(Vector3.Distance(a.Path[0], b.Path[0]), 15, $"{a.Prefab.name} and {b.Prefab.name}"); }

        [Test] public void Enemies_get_cleverer_with_the_difficulty([Values("FindAndDestroy", "HoldTheBridge", "Pursuit")] string name)
        { DifficultySetup easy = Real(name).At(Difficulty.Easy), medium = Real(name).At(Difficulty.Medium), hard = Real(name).At(Difficulty.Hard); Assert.AreEqual(0, easy.Flankers); Assert.AreEqual(2, medium.Flankers); Assert.Greater(hard.Flankers, 3, "everybody"); Assert.AreEqual(1, easy.RackHits); Assert.AreEqual(2, medium.RackHits); Assert.Greater(medium.EnemyMemory, easy.EnemyMemory); Assert.Greater(hard.EnemyMemory, medium.EnemyMemory); }

        [Test] public void First_shell_never_gets_through_the_front_of_the_main_tank([Values(Difficulty.Medium, Difficulty.Hard)] Difficulty difficulty)
        {
            var rules = AssetDatabase.LoadAssetAtPath<CombatRules>("Assets/Game/Data/CombatRules.asset"); var garage = AssetDatabase.LoadAssetAtPath<GarageRules>("Assets/Game/Data/GarageRules.asset"); var main = Real("HoldTheBridge").At(difficulty).Enemies.Single(e => e.MainTank); var build = new VehicleBuild { ThicknessScale = main.Armor }; foreach (var zone in new[] { ArmorZone.HullFront, ArmorZone.TurretFront }) build.Thickness[(int)zone] = main.Front; var level = difficulty == Difficulty.Hard ? 4 : 2;
            foreach (var zone in new[] { ArmorZone.HullFront, ArmorZone.TurretFront }) { var armor = new ArmorState(build, rules); var shot = new Shot { Ammo = AmmoType.Heat, PenetrationMm = 240 * garage.Penetration[level - 1] }; if (zone == ArmorZone.HullFront) { build.Era[0] = main.Era; armor = new ArmorState(build, rules); } var where = new ZoneHit { Zone = zone, Block = 1 }; Assert.AreEqual(HitOutcome.Stopped, armor.Hit(shot, where).Outcome, $"{zone}"); var more = 0; while (armor.Hit(shot, where).Outcome != HitOutcome.Penetrated) Assert.Less(++more, 4, $"{zone} wears off"); }
        }

        [Test] public void Real_missions_are_unchanged_on_easy()
        {
            foreach (var name in new[] { "FindAndDestroy", "HoldTheBridge" }) { var m = AssetDatabase.LoadAssetAtPath<MissionDefinition>($"Assets/Game/Data/Missions/{name}.asset"); var easy = m.At(Difficulty.Easy); Assert.AreSame(m.Enemies, easy.Enemies); Assert.AreEqual(1000, easy.Reward); Assert.AreEqual(1, easy.TankPenetration); Assert.IsFalse(easy.TakesCover); foreach (var e in easy.Enemies) { Assert.AreEqual(1, e.Front); Assert.IsFalse(e.Era); } }
        }
    }
}
