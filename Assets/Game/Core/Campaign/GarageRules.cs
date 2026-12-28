using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>Prices in the workshop and what the levels bring. Part 9 of the design.</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Garage Rules")]
    public sealed class GarageRules : ScriptableObject
    {
        public const int TopLevel = 4, TopThickness = 3, TopTraining = 3;

        [Header("Vehicle levels 1 to 4")]
        public int[] LevelPrice = { 0, 1200, 1800, 2400 };
        [Tooltip("Of the price, for a level the player has already had")] public float ReturnShare = .4f;
        public float[] EnginePower = { 1, 1.08f, 1.16f, 1.25f }, Penetration = { 1, 1.1f, 1.2f, 1.3f };
        public int ElectricDriveLevel = 2, EraLevel = 2, CompositeLevel = 3, ApsLevel = 4;

        [Header("What the enemy shoots with, for the forecast in the workshop")]
        [Tooltip("By Difficulty, millimetres")] public float[] EnemyShell = { 120, 150, 180 };
        public float EnemyMissile = 240;

        [Header("Prices")]
        [Tooltip("ArmorMaterial")] public int[] MaterialPrice = { 400, 0, 900 };
        [Tooltip("ArmorZone, for each step")] public int[] ThicknessPrice = { 240, 120, 120, 90, 120, 210, 120, 90 };
        public int EraPrice = 200, SlatsPrice = 120, CamouflagePrice = 250, ApsPrice = 600;
        [Tooltip("To level 2 and 3, each crew member")] public int[] TrainingPrice = { 500, 900 };
        public float SellShare = .5f;
    }
}
