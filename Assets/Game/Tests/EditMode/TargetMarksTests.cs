using NUnit.Framework;
using TankDestroyer.Core;

namespace TankDestroyer.Tests
{
    public class TargetMarksTests
    {
        readonly TargetMarks _marks = new();

        [SetUp] public void Clear() { foreach (var id in new[] { 1, 2, 3 }) _marks.Remove(id); }

        [Test] public void Second_toggle_unmarks()
        {
            _marks.Toggle(1); Assert.IsTrue(_marks.IsMarked(1));
            _marks.Toggle(1); Assert.IsFalse(_marks.IsMarked(1)); Assert.IsNull(_marks.Last);
        }

        [Test] public void Last_falls_back_to_previous_mark()
        {
            _marks.Toggle(1); _marks.Toggle(2); _marks.Toggle(3); Assert.AreEqual(3, _marks.Last);
            _marks.Remove(2); _marks.Remove(3); Assert.AreEqual(1, _marks.Last);
        }

        [Test] public void Clicking_an_older_mark_makes_it_the_first_choice_and_keeps_both()
        {
            _marks.Toggle(1); _marks.Toggle(2); _marks.Toggle(1); Assert.AreEqual(1, _marks.Last); Assert.IsTrue(_marks.IsMarked(2));
            _marks.Toggle(1); Assert.IsFalse(_marks.IsMarked(1)); Assert.AreEqual(2, _marks.Last);
        }

        [Test] public void Removing_unknown_target_is_harmless() { _marks.Remove(9); Assert.IsNull(_marks.Last); }

        [Test] public void Unmarking_is_announced()
        {
            var gone = 0; _marks.Unmarked += id => gone = id;
            _marks.Toggle(2); Assert.AreEqual(0, gone); _marks.Toggle(2); Assert.AreEqual(2, gone);
        }
    }
}
