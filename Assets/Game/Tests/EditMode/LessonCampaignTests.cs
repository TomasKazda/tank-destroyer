using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class LessonCampaignTests
    {
        static readonly int[] Stock = { 30, 8, 8, 1500, 0 };
        static readonly (string, int)[] All = { ("lesson.a", 100), ("lesson.b", 100), ("lesson.c", 100), ("lesson.d", 100) };
        CampaignState _state; int _saves;

        [SetUp] public void SetUp() { _state = new CampaignState(ScriptableObject.CreateInstance<EconomyRules>(), Stock); _saves = 0; _state.Changed += () => _saves++; }

        [Test] public void Lesson_pays_once() { Assert.AreEqual(100, _state.FinishLesson("lesson.a", 100)); Assert.IsTrue(_state.IsLessonDone("lesson.a")); Assert.AreEqual(1, _saves); Assert.AreEqual(0, _state.FinishLesson("lesson.a", 100)); Assert.AreEqual(100, _state.Money); }

        [Test] public void Skipping_pays_what_is_left()
        { _state.FinishLesson("lesson.a", 100); _state.FinishLesson("lesson.c", 100); Assert.AreEqual(200, _state.SkipLessons(All)); Assert.AreEqual(400, _state.Money); Assert.AreEqual(3, _saves); Assert.AreEqual(0, _state.SkipLessons(All)); Assert.AreEqual(400, _state.Money); Assert.IsTrue(All.All(l => _state.IsLessonDone(l.Item1))); }

        [Test] public void Damaged_tank_and_the_last_result_stay_as_they_were()
        {
            var mission = ScriptableObject.CreateInstance<MissionDefinition>(); mission.TextKey = "mission.a"; var wreck = VehicleCondition.Fresh(Stock); wreck.Parts[0] = PartStatus.Disabled; wreck.Ammo[1] = 2; _state.Begin(mission); _state.Finish(new MissionResult { End = MissionEnd.NoWeapon }, wreck); var price = _state.RepairPrice; var before = JsonUtility.ToJson(_state.Tank);
            _state.FinishLesson("lesson.a", 100); Assert.AreEqual(before, JsonUtility.ToJson(_state.Tank)); Assert.AreEqual(price, _state.RepairPrice); Assert.AreEqual(MissionEnd.NoWeapon, _state.LastResult.End); Assert.IsFalse(_state.CanStart);
        }

        [Test] public void Lessons_are_saved_and_a_save_from_before_them_still_loads()
        {
            _state.FinishLesson("lesson.b", 100); var json = _state.ToSave().ToJson(); CampaignState Load(string text) => CampaignState.From(SaveData.Parse(text), _ => null, ScriptableObject.CreateInstance<EconomyRules>(), Stock); Assert.IsTrue(Load(json).IsLessonDone("lesson.b")); Assert.IsFalse(Load(json).IsLessonDone("lesson.a"));
            var old = System.Text.RegularExpressions.Regex.Replace(json, "\\s*\"Lessons\": \\[[^\\]]*\\],", ""); StringAssert.DoesNotContain("Lessons", old); var loaded = Load(old); Assert.AreEqual(100, loaded.Money); Assert.IsFalse(loaded.IsLessonDone("lesson.b"));
        }

        [Test] public void Payments_are_announced() { var said = ""; _state.Paid += (what, amount) => said += $"{what} {amount};"; _state.FinishLesson("lesson.a", 100); _state.SkipLessons(All); Assert.AreEqual("lesson -100;lessons -300;", said); }
    }
}
