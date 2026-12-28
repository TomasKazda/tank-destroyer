using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    public enum MissionGoal { DestroySite, HoldBridge, Pursuit }

    [Serializable]
    public sealed class EnemyGroup
    {
        public GameObject Prefab;
        [Tooltip("The first point is where it starts")] public Vector3[] Path;
        [Tooltip("1 = there from the beginning")] public int Wave = 1;
        [Tooltip("2 = shoots half as often")] public float ReloadFactor = 1;
        [Range(1, 3), Tooltip("Armor of the front of the hull and the turret, tanks only")] public int Front = 1;
        [Tooltip("Reactive blocks on the front of the hull")] public bool Era;
        [Tooltip("Thickness of all its armor, 1 = as the player's")] public float Armor = 1;
        [Tooltip("Comes along the player's bank of the river, the crew is told")] public bool Behind;
        [Tooltip("Must not cross the bridge, or must not get away")] public bool MainTank;
    }

    /// <summary>One mission. Texts: TextKey + ".title", ".goal", ".hint1" to ".hint3".</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Mission")]
    public sealed class MissionDefinition : ScriptableObject
    {
        public string TextKey;
        public MissionGoal Goal;
        public Vector3 PlayerStart;
        public float PlayerYaw;
        public EnemyGroup[] Enemies = Array.Empty<EnemyGroup>();
        [Tooltip("The hidden launcher stands on one of them")] public GameObject SitePrefab;
        public Vector3[] SitePlaces = Array.Empty<Vector3>();
        [Tooltip("Pursuit: points of the target's path where it stops")] public int[] Halts = Array.Empty<int>();
        [Tooltip("What the navigator offers, longer but out of sight")] public Vector3[] SafeRoute = Array.Empty<Vector3>();
        [Tooltip("Easy: the fields above and these")] public int Reward = 1000;
        [Tooltip("Seconds")] public float WaveTimeout = 150, WavePause = 8;
        [Tooltip("Medium and hard")] public DifficultySetup[] Harder = Array.Empty<DifficultySetup>();

        /// <summary>A mission without harder setups is the same everywhere.</summary>
        public DifficultySetup At(Difficulty difficulty) => difficulty == Difficulty.Easy || Harder.Length < (int)difficulty
            ? new DifficultySetup { Enemies = Enemies, Reward = Reward, WaveTimeout = WaveTimeout } : Harder[(int)difficulty - 1];
    }
}
