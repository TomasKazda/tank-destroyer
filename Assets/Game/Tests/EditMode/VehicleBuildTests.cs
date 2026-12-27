using NUnit.Framework;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class VehicleBuildTests
    {
        CombatRules _rules;
        [SetUp] public void SetUp() => _rules = ScriptableObject.CreateInstance<CombatRules>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(_rules);

        static VehicleBuild All(ArmorMaterial material, int level)
        { var b = new VehicleBuild { Material = material }; for (var i = 0; i < b.Thickness.Length; i++) b.Thickness[i] = level; return b; }

        [Test] public void Basic_steel_tank_weighs_45_t_and_fits_tier_1()
        { var b = new VehicleBuild(); Assert.AreEqual(45000, b.MassKg(_rules), 500); Assert.IsTrue(b.Fits(_rules, 1)); }

        [Test] public void Alloy_weighs_half_of_steel() =>
            Assert.AreEqual(All(ArmorMaterial.Steel, 2).LoadKg(_rules) / 2, All(ArmorMaterial.Alloy, 2).LoadKg(_rules), 1);

        [Test] public void Thickest_steel_does_not_fit_tier_2() => Assert.IsFalse(All(ArmorMaterial.Steel, 3).Fits(_rules, 2));

        [Test] public void One_kilogram_over_the_limit_does_not_fit()
        {
            var b = new VehicleBuild(); var load = b.LoadKg(_rules);
            _rules.CapacityKg[0] = load; Assert.IsTrue(b.Fits(_rules, 1)); _rules.CapacityKg[0] = load - 1; Assert.IsFalse(b.Fits(_rules, 1));
        }

        [Test] public void Add_ons_weigh_what_the_rules_say()
        {
            var b = new VehicleBuild(); var bare = b.LoadKg(_rules); b.Era[0] = b.Era[1] = b.Slats[3] = b.Aps = b.Camouflage = true;
            Assert.AreEqual(bare + 250 * 2 + 150 + 800 + 200, b.LoadKg(_rules), 1);
        }

        [Test] public void Rules_asset_exists() => Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<CombatRules>("Assets/Game/Data/CombatRules.asset"));
    }
}
