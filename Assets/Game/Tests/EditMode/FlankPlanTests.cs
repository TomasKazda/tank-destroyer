using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class FlankPlanTests
    {
        static float Score(float off, float way = 150, bool clear = true, float friend = 500) => FlankPlan.Score(new FlankView { OffFront = off, Way = way, ClearShot = clear, ToFriend = friend });

        [Test] public void Side_is_better_than_front() { Assert.Greater(Score(90), Score(0) + 50); Assert.AreEqual(Score(90), Score(150), .01f, "the rear is as good as the side"); }
        [Test] public void Side_is_worth_a_drive_but_not_any_drive() { Assert.Greater(Score(90, 300), Score(10, 50)); Assert.Less(Score(90, 1100), Score(10, 50)); }
        [Test] public void Place_without_a_shot_loses_to_a_poorer_one_with_it() => Assert.Greater(Score(60), Score(90, clear: false));
        [Test] public void Keeps_away_from_friends() { Assert.Greater(Score(60, friend: 300), Score(90, friend: 10)); Assert.AreEqual(Score(90, friend: 130), Score(90, friend: 900), .01f); }
    }
}
