using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class TargetConditionTests
    {
        readonly CombatRules _rules = ScriptableObject.CreateInstance<CombatRules>();
        PartsState Parts(VehiclePart part, int steps) { var parts = new PartsState(_rules); parts.Damage(part, steps); return parts; }

        [TestCase(0, TargetShape.Intact)] [TestCase(.1f, TargetShape.Damaged)] [TestCase(2, TargetShape.Damaged)] [TestCase(3, TargetShape.NearlyOut)]
        public void Penetrations_decide(float penetrations, TargetShape expected) => Assert.AreEqual(expected, TargetCondition.Of(new PartsState(_rules), penetrations, 4, true).Shape);

        [Test] public void Parts_count_too()
        {
            Assert.AreEqual(TargetShape.Damaged, TargetCondition.Of(Parts(VehiclePart.LeftTrack, 1), 0, 4, true).Shape);
            var stuck = TargetCondition.Of(Parts(VehiclePart.LeftTrack, 2), 0, 4, true); Assert.AreEqual(TargetShape.Damaged, stuck.Shape); Assert.IsTrue(stuck.Immobile); Assert.IsFalse(stuck.Unarmed);
            var silent = TargetCondition.Of(Parts(VehiclePart.Cannon, 2), 3, 4, false); Assert.AreEqual(TargetShape.NearlyOut, silent.Shape); Assert.IsTrue(silent.Unarmed); Assert.IsFalse(silent.Immobile);
        }

        [TestCase(0, TargetShape.Intact)] [TestCase(.25f, TargetShape.Damaged)] [TestCase(.6f, TargetShape.NearlyOut)]
        public void Building_has_only_its_damage(float damage, TargetShape expected) => Assert.AreEqual(expected, TargetCondition.OfBuilding(damage).Shape);
    }
}
