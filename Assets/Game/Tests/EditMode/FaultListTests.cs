using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using static TankDestroyer.Core.VehiclePart;

namespace TankDestroyer.Tests
{
    public class FaultListTests
    {
        CombatRules _rules;
        PartsState _parts;
        [SetUp] public void SetUp() { _rules = ScriptableObject.CreateInstance<CombatRules>(); _parts = new PartsState(_rules); }
        [TearDown] public void TearDown() => UnityEngine.Object.DestroyImmediate(_rules);

        string[] Faults(Func<ArmorZone, float> armor = null, bool aps = true, float heat = 0, bool hot = false)
        { var found = new List<Fault>(); FaultList.Collect(_parts, armor ?? (_ => 1), aps, heat, hot, found); return found.Select(f => (f.Severe ? "red " : "orange ") + (f.Kind == FaultKind.Part ? f.Part.ToString() : f.Kind == FaultKind.Armor ? f.Zone.ToString() : f.Kind.ToString())).ToArray(); }

        [Test] public void Red_faults_come_first()
        { _parts.Damage(RightTrack, 2); _parts.Damage(Engine, 1); CollectionAssert.AreEqual(new[] { "red RightTrack", "red HullRight", "orange Engine", "orange HullFront" }, Faults(z => z == ArmorZone.HullRight ? .5f : z == ArmorZone.HullFront ? .7f : 1)); }

        [Test] public void Borders_are_those_of_the_picture() => CollectionAssert.AreEqual(new[] { "red HullRear", "orange HullLeft" }, Faults(z => z == ArmorZone.HullRear ? .6f : z == ArmorZone.HullLeft ? .8f : .81f));

        [Test] public void Overheated_engine_is_red_and_a_hot_one_orange()
        { CollectionAssert.AreEqual(new[] { "red EngineOverheated" }, Faults(heat: .9f, hot: true)); CollectionAssert.AreEqual(new[] { "orange EngineHot" }, Faults(heat: .85f)); CollectionAssert.IsEmpty(Faults(heat: .8f)); }

        [Test] public void Missing_protection_is_no_fault() { _parts.Damage(Aps, 2); CollectionAssert.IsEmpty(Faults(aps: false)); CollectionAssert.AreEqual(new[] { "red Aps" }, Faults()); }
        [Test] public void Whole_tank_has_none() => CollectionAssert.IsEmpty(Faults());
        [Test] public void Every_part_can_be_listed() { foreach (VehiclePart part in Enum.GetValues(typeof(VehiclePart))) _parts.Damage(part, 1); Assert.AreEqual(9, Faults().Length); }

        [Test] public void Six_faults_leave_a_row_for_the_rest() { Assert.AreEqual(0, FaultList.Shown(0)); Assert.AreEqual(5, FaultList.Shown(5)); Assert.AreEqual(4, FaultList.Shown(6)); Assert.AreEqual(4, FaultList.Shown(17)); }
    }
}
