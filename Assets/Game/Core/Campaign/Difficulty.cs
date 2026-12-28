using System;
using UnityEngine;

namespace TankDestroyer.Core
{
    public enum Difficulty { Easy, Medium, Hard }

    /// <summary>What one difficulty of a mission changes. The map and the goal stay the same.</summary>
    [Serializable]
    public sealed class DifficultySetup
    {
        public EnemyGroup[] Enemies = Array.Empty<EnemyGroup>();
        public int Reward = 1000;
        [Tooltip("Seconds")] public float WaveTimeout = 150;
        [Tooltip("Shells and missiles of the enemy, 1 = as on their prefabs")] public float EnemyPenetration = 1;
        [Range(1, 3), Tooltip("Front of the hull and turret of enemy tanks")] public int EnemyFront = 1;
        [Tooltip("Reactive armor on the front of the main tank")] public bool MainTankEra;
        [Tooltip("The target of the pursuit, share of its top speed")] public float FleeSpeed = .45f;

        public int Waves
        {
            get
            {
                var last = 1;
                foreach (var group in Enemies) last = Mathf.Max(last, group.Wave);
                return last;
            }
        }
    }
}
