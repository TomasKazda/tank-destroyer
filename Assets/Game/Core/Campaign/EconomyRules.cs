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
        [Tooltip("By Difficulty, for the advised reserve")] public int[] Reward = { 1000, 1500, 2200 };
        public float RepeatedReward = .5f;
        public int HeatPrice = 20, HighExplosivePrice = 15;
    }
}
