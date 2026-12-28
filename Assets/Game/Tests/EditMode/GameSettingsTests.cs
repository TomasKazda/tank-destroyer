using System.IO;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TankDestroyer.Tests
{
    public class GameSettingsTests
    {
        const string Folder = "Temp/SaveTests/settings"; TextTable _texts;

        [SetUp] public void SetUp() { if (Directory.Exists(Folder)) Directory.Delete(Folder, true); SaveFile.Folder = Folder; Again(); _texts = Controls.Attach(TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text)); }
        [TearDown] public void TearDown() { SaveFile.Folder = null; Again(); }
        /// <summary>As if the game was started again.</summary>
        static void Again() { SettingsFile.Forget(); Controls.Forget(); Controls.Use(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Game/Input/TankControls.inputactions")); }
        string Key(string id) => Controls.Name(id, _texts);

        [Test] public void Values_out_of_range_are_put_right()
        { var s = GameSettings.Parse("{\"LookSpeed\": 90, \"AimSpeed\": -1, \"Width\": 10, \"Height\": 5000}"); Assert.AreEqual(3, s.LookSpeed); Assert.AreEqual(1, s.AimSpeed); Assert.AreEqual(0, s.Width); Assert.AreEqual(0, s.Height); Assert.IsTrue(s.Tips, "what is missing stays as made"); Assert.IsNotNull(s.Seen); Assert.IsNull(GameSettings.Parse("{ \"Look")); }

        [Test] public void Volume_and_quality_out_of_range_are_put_right() { var s = GameSettings.Parse("{\"Volume\": 7, \"BattleVolume\": -2, \"SignalVolume\": 0, \"Quality\": 9}"); Assert.AreEqual(1, s.Volume); Assert.AreEqual(1, s.BattleVolume); Assert.AreEqual(0, s.SignalVolume); Assert.AreEqual(.5f, s.AmbientVolume, "what is missing stays as made"); Assert.AreEqual(Quality.Auto, s.Quality); }

        [Test] public void Settings_are_there_again_after_a_restart() { SettingsFile.Current.AimSpeed = .7f; SettingsFile.Current.InvertY = true; SettingsFile.Save(); SettingsFile.Save(); Again(); Assert.AreEqual(.7f, SettingsFile.Current.AimSpeed); Assert.IsTrue(SettingsFile.Current.InvertY); }

        [Test] public void Damaged_file_means_default_settings_and_is_kept()
        { Directory.CreateDirectory(Folder); File.WriteAllText(Folder + "/nastaveni.json", "nonsense"); File.WriteAllText(Folder + "/postup.json", "progress"); Again(); Assert.AreEqual(1, SettingsFile.Current.LookSpeed); Assert.AreEqual("nonsense", File.ReadAllText(Directory.GetFiles(Folder, "nastaveni.odlozene-*").Single())); Assert.AreEqual("progress", File.ReadAllText(Folder + "/postup.json")); }

        [Test] public void Nonsense_instead_of_keys_gives_the_default_ones() { SettingsFile.Current.Keys = "{ \"bindings\": 7"; SettingsFile.Save(); Again(); Assert.AreEqual("X", Key("Common/Engine")); }

        [Test] public void Changed_key_shows_in_the_texts_and_survives_a_restart()
        { Assert.IsTrue(Controls.Rebind("Common/Engine", "<Keyboard>/v", out var others)); Assert.IsEmpty(others); StringAssert.Contains("V ho nastartuje", _texts.Get("driver.engine_off")); SettingsFile.Current.Keys = Controls.Overrides; SettingsFile.Save(); Again(); Assert.AreEqual("V", Key("Common/Engine")); }

        [Test] public void Taken_key_is_exchanged()
        { Assert.IsTrue(Controls.Rebind("Common/Engine", "<Keyboard>/h", out var others)); CollectionAssert.AreEqual(new[] { "Common/Hold" }, others); Assert.AreEqual("H", Key("Common/Engine")); Assert.AreEqual("X", Key("Common/Hold")); Assert.IsFalse(Controls.Clash()); }

        [Test] public void Same_key_in_another_seat_is_no_trouble()
        { Assert.IsTrue(Controls.Rebind("Gunner/AmmoNext", "<Keyboard>/w", out var others)); Assert.IsEmpty(others); Assert.AreEqual("W", Key("Driver/Drive:up")); Assert.IsFalse(Controls.Clash()); }

        [Test] public void Key_used_in_several_seats_changes_everywhere() { Assert.IsTrue(Controls.Rebind("Common/Engine", "<Keyboard>/space", out var others)); CollectionAssert.AreEquivalent(new[] { "Driver/Brake", "Gunner/FireMachineGun", "Map/ClearRoute", "Periscope/ClearRoute" }, others); foreach (var id in new[] { "Driver/Brake", "Gunner/FireMachineGun", "Map/ClearRoute", "Periscope/ClearRoute" }) Assert.AreEqual("X", Key(id), id); Assert.IsFalse(Controls.Clash()); }

        [Test] public void Exchange_that_would_only_move_the_trouble_is_refused()
        { Assert.IsFalse(Controls.Rebind("Driver/ModeUp", "<Keyboard>/x", out var others)); CollectionAssert.Contains(others, "Common/Engine"); Assert.AreEqual("E", Key("Driver/ModeUp")); Assert.AreEqual("X", Key("Common/Engine")); }

        [Test] public void Driving_keys_move_the_map_too() { Assert.IsTrue(Controls.Rebind("Driver/Drive:up", "<Keyboard>/i", out _)); Assert.AreEqual("I", Key("Map/Pan:up")); Assert.IsTrue(Controls.Rebind("Map/AcceptRoute", "<Keyboard>/b", out _)); Assert.AreEqual("B", Key("Periscope/DriveThere")); }

        [Test] public void Arrows_belong_to_the_panels([Values("up", "down", "left", "right")] string way)
        { Assert.IsFalse(Controls.Rebind("Driver/Drive:" + way, $"<Keyboard>/{way}Arrow", out var others)); Assert.AreEqual(1, others.Length); StringAssert.StartsWith("Common/Panel", others[0]); Assert.IsFalse(Controls.Rebind("Common/Engine", $"<Keyboard>/{way}Arrow", out _)); Assert.AreEqual("X", Key("Common/Engine")); }

        [Test] public void Saved_keys_that_clash_are_put_right_and_can_be_changed_again()
        { Controls.Rebind("Common/Follow", "<Keyboard>/v", out _); var json = Controls.Overrides.Replace("<Keyboard>/v", "<Keyboard>/x"); StringAssert.Contains("<Keyboard>/x", json); Controls.Overrides = json; Assert.IsFalse(Controls.Clash()); Assert.AreEqual("T", Key("Common/Follow")); Assert.AreEqual("X", Key("Common/Engine")); Assert.IsTrue(Controls.Rebind("Common/Follow", "<Keyboard>/v", out _)); }

        [Test] public void Hundreds_of_random_changes_never_leave_two_actions_on_one_key()
        { var random = new System.Random(8); var keys = "abcdefghijklmnopqrstuvwxyz1234567890".Select(c => "<Keyboard>/" + c).Concat(new[] { "<Keyboard>/space", "<Keyboard>/tab", "<Keyboard>/f1", "<Keyboard>/leftShift", "<Keyboard>/upArrow", "<Keyboard>/leftArrow" }).ToArray(); var done = 0; for (var i = 0; i < 400; i++) { if (Controls.Rebind(Controls.Changeable[random.Next(Controls.Changeable.Length)].id, keys[random.Next(keys.Length)], out _)) done++; Assert.IsFalse(Controls.Clash(), $"after {i}"); foreach (var (id, _) in Controls.Changeable) Assert.AreNotEqual("?", Key(id)); } Assert.Greater(done, 200); }
    }
}
