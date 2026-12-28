using System.IO;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;

namespace TankDestroyer.Tests
{
    /// <summary>Real files in a folder under Temp.</summary>
    public class SaveTests
    {
        static readonly int[] Stock = { 30, 8, 8, 1500, 0 };
        const string Folder = "Temp/SaveTests/files", Main = Folder + "/postup.json", Backup = Folder + "/postup.zaloha.json";
        readonly MissionDefinition _mission = ScriptableObject.CreateInstance<MissionDefinition>(); EconomyRules _economy; GarageRules _prices; CombatRules _combat;

        [SetUp] public void SetUp()
        { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); SaveFile.Folder = Folder; _mission.TextKey = "mission.a"; _economy = ScriptableObject.CreateInstance<EconomyRules>(); _prices = ScriptableObject.CreateInstance<GarageRules>(); _combat = ScriptableObject.CreateInstance<CombatRules>(); }
        [TearDown] public void TearDown() => SaveFile.Folder = null;

        CampaignState Load(SaveData data) => CampaignState.From(data, key => key == _mission.TextKey ? _mission : null, _economy, Stock, _prices, _combat);
        CampaignState Random(System.Random random)
        {
            var state = new CampaignState(_economy, Stock, _prices, _combat);
            for (var n = random.Next(1, 25); n > 0; n--)
            {
                var tank = VehicleCondition.Fresh(Stock); if (random.Next(2) == 0) { tank.Parts[random.Next(9)] = (PartStatus)random.Next(3); tank.Zones[random.Next(8)] = .4f + .6f * (float)random.NextDouble(); tank.Ammo[1] = random.Next(9); }
                state.Begin(_mission); state.Finish(new MissionResult { End = (MissionEnd)random.Next(1, 7), Knocked = random.Next(4), Seconds = random.Next(900) }, tank); if (state.CanDowngrade && random.Next(2) == 0) state.RepairByDowngrade(); else if (random.Next(5) > 0) state.Repair();
                for (var i = 0; i < 6; i++) { var kind = (ItemKind)random.Next(8); state.Buy(new Item(kind, kind switch { ItemKind.Era => (int)Garage.EraZones[random.Next(3)], ItemKind.Slats => (int)Garage.SlatZones[random.Next(4)], ItemKind.Material or ItemKind.Training => random.Next(3), _ => random.Next(8) })); }
            }
            return state;
        }

        [Test] public void Saved_and_loaded_progress_is_the_same()
        {
            var random = new System.Random(3);
            for (var i = 0; i < 200; i++)
            {
                var state = Random(random); var json = state.ToSave().ToJson(); Assert.IsTrue(SaveFile.Save(state.ToSave())); Assert.AreEqual(LoadResult.Ok, SaveFile.Load(out var data)); var loaded = Load(data);
                Assert.AreEqual(json, loaded.ToSave().ToJson()); Assert.AreEqual(state.RepairPrice, loaded.RepairPrice); Assert.AreEqual(state.HighestUnlocked, loaded.HighestUnlocked); Assert.AreEqual(state.CanStart, loaded.CanStart); CollectionAssert.AreEqual(state.Garage.Stored, loaded.Garage.Stored);
            }
        }

        [Test] public void Cut_file_is_replaced_by_the_backup_and_two_bad_ones_are_kept()
        {
            Assert.AreEqual(LoadResult.Nothing, SaveFile.Load(out _)); var state = new CampaignState(_economy, Stock); SaveFile.Save(state.ToSave()); state.Begin(_mission); state.Finish(new MissionResult { End = MissionEnd.Success }, VehicleCondition.Fresh(Stock)); SaveFile.Save(state.ToSave());
            var whole = File.ReadAllText(Main); File.WriteAllText(Main, whole.Substring(0, whole.Length / 2)); Assert.AreEqual(LoadResult.FromBackup, SaveFile.Load(out var data)); Assert.AreEqual(0, data.Money);
            File.WriteAllText(Backup, "nonsense"); Assert.AreEqual(LoadResult.Damaged, SaveFile.Load(out data)); Assert.IsNull(data); Assert.IsTrue(File.Exists(Main)); Assert.IsTrue(File.Exists(Backup)); Assert.IsTrue(SaveFile.Save(state.ToSave())); Assert.AreEqual(LoadResult.Ok, SaveFile.Load(out _)); Assert.AreEqual(2, Directory.GetFiles(Folder, "postup.odlozeny-*").Length); for (var i = 0; i < 3; i++) SaveFile.Save(state.ToSave()); Assert.IsTrue(Directory.GetFiles(Folder, "postup.odlozeny-*").Any(f => File.ReadAllText(f) == "nonsense"), "the damaged backup is kept too"); Assert.AreEqual(2, Directory.GetFiles(Folder, "postup.odlozeny-*").Length);
        }

        [Test] public void Newer_version_is_not_overwritten()
        {
            Directory.CreateDirectory(Folder); File.WriteAllText(Main, "{ \"Version\": 99, \"Something\": 1 }"); Assert.AreEqual(LoadResult.Newer, SaveFile.Load(out _)); Assert.IsTrue(SaveFile.Save(new CampaignState(_economy, Stock).ToSave())); StringAssert.Contains("99", File.ReadAllText(Directory.GetFiles(Folder, "postup.odlozeny-*").Single()));
        }

        [Test] public void Disk_that_refuses_does_not_stop_the_game() { Directory.CreateDirectory(Folder); File.WriteAllText(Folder + "/wall", ""); SaveFile.Folder = Folder + "/wall/inside"; Assert.IsFalse(SaveFile.Save(new CampaignState(_economy, Stock).ToSave())); Assert.AreEqual(LoadResult.Nothing, SaveFile.Load(out _)); }

        [Test] public void Game_closed_in_the_middle_of_a_mission_counts_as_one_withdrawal()
        {
            var state = new CampaignState(_economy, Stock); state.Begin(_mission, Difficulty.Easy); SaveFile.Save(state.ToSave()); SaveFile.Load(out var data); var loaded = Load(data); Assert.AreEqual(MissionEnd.Withdrawn, loaded.LastResult.End); Assert.IsTrue(loaded.CanStart); Assert.AreEqual(0, loaded.Money); Assert.AreEqual("", loaded.ToSave().Running); Assert.IsFalse(loaded.IsDone(_mission, Difficulty.Easy));
        }

        [Test] public void Nonsense_numbers_are_refused_and_a_forbidden_build_is_replaced()
        {
            var data = new CampaignState(_economy, Stock).ToSave(); data.Garage.Build.Aps = true; SaveFile.Save(data); SaveFile.Load(out var loaded); Assert.IsFalse(Load(loaded).Garage.Build.Aps);
            foreach (var spoil in new System.Action<SaveData>[] { d => d.Money = -5, d => d.Garage.Level = 9, d => d.Garage.Thickness = new int[2], d => d.Tank.Parts = new PartStatus[1], d => d.Garage.Training[0] = 0, d => d.Garage.Build.Material = (ArmorMaterial)7, d => d.LastEnd = (MissionEnd)99, d => d.LastDifficulty = (Difficulty)5, d => d.Tank.Parts[2] = (PartStatus)8 }) { data = new CampaignState(_economy, Stock).ToSave(); spoil(data); Assert.IsNull(SaveData.Parse(data.ToJson())); }
        }
    }
}
