using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class LessonProgressTests
    {
        readonly HashSet<string> _done = new(); readonly List<string> _begun = new();
        LessonProgress Steps(params string[] keys) { _done.Clear(); _begun.Clear(); return new LessonProgress(keys.Select(k => new LessonStep { Key = k, Begin = () => _begun.Add(k), Done = () => _done.Contains(k) }).ToArray()); }
        static int Changes(LessonProgress p, float seconds) { var n = 0; for (var t = 0f; t < seconds; t += .1f) if (p.Tick(.1f)) n++; return n; }

        [Test] public void Steps_come_one_after_another_with_a_moment_of_praise()
        { var p = Steps("a", "b"); Changes(p, 1); Assert.AreEqual("a", p.Current.Key); _done.Add("a"); p.Tick(.1f); Assert.IsTrue(p.Praises); Assert.AreEqual("a", p.Current.Key); Assert.AreEqual(1, Changes(p, 1)); Assert.AreEqual("b", p.Current.Key); CollectionAssert.AreEqual(new[] { "a", "b" }, _begun); }

        [Test] public void Step_done_in_advance_is_not_even_shown() { var p = Steps("a", "b", "c"); Changes(p, 1); _done.Add("b"); _done.Add("a"); Changes(p, 1); p.Tick(.1f); Assert.AreEqual("c", p.Current.Key); }

        [Test] public void Later_step_done_too_early_does_not_jump_over_the_present_one() { var p = Steps("a", "b"); Changes(p, 1); _done.Add("b"); Changes(p, 5); Assert.AreEqual("a", p.Current.Key); }

        [Test] public void End_comes_exactly_once() { var p = Steps("a"); Changes(p, 1); _done.Add("a"); Assert.AreEqual(1, Changes(p, 60)); Assert.IsTrue(p.Finished); Assert.IsNull(p.Current); Assert.AreEqual(1, p.Index); }

        [Test] public void Reminds_every_25_seconds_and_starts_again_with_the_next_step() { var p = Steps("a", "b"); Changes(p, 24); Assert.AreEqual(0, p.Reminders); Changes(p, 2); Assert.AreEqual(1, p.Reminders); Changes(p, 25); Assert.AreEqual(2, p.Reminders); _done.Add("a"); Changes(p, 2); Assert.AreEqual(0, p.Reminders); }
    }
}
