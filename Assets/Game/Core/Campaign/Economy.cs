using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    [CreateAssetMenu(menuName = "Tank Destroyer/Economy Rules")]
    public sealed class EconomyRules : ScriptableObject
    {
        [Header("Repair")]
        public int FixedCost = 100;
        public int DamagedPart = 40, DisabledPart = 80, PerTenPercentWear = 20;
        [Tooltip("Of the mission's reward")] public float MostOfReward = .4f;
        [Tooltip("Share of the price")] public float AfterFailure = .5f;

        [Header("Reward and ammunition")]
        public float RepeatedReward = .5f;
        public int HeatPrice = 20, HighExplosivePrice = 15;
    }

    /// <summary>Prices. Part 9 of the design.</summary>
    public static class Economy
    {
        public static int RepairCost(VehicleCondition condition, int missionReward, bool failed, EconomyRules rules)
        {
            if (!condition.NeedsRepair) return 0;
            float cost = rules.FixedCost;
            foreach (var part in condition.Parts) cost += part switch { PartStatus.Damaged => rules.DamagedPart, PartStatus.Disabled => rules.DisabledPart, _ => 0 };
            foreach (var zone in condition.Zones) cost += (1 - zone) * 10 * rules.PerTenPercentWear;
            cost = Mathf.Min(cost, missionReward * rules.MostOfReward);
            return Mathf.Max(1, Mathf.RoundToInt(cost * (failed ? rules.AfterFailure : 1)));
        }

        /// <summary>Armor piercing shells and machine gun belts are free, only the bought types cost something.</summary>
        public static int RefillCost(VehicleCondition condition, int[] stock, EconomyRules rules)
        {
            return Missing(AmmoType.Heat) * rules.HeatPrice + Missing(AmmoType.HighExplosive) * rules.HighExplosivePrice;

            int Missing(AmmoType type) => Math.Max(0, stock[(int)type] - condition.Ammo[(int)type]);
        }
    }
}
