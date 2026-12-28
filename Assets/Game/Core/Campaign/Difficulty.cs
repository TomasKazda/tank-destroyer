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
        [Tooltip("Shells of enemy tanks, 1 = 120 mm")] public float TankPenetration = 1;
        [Tooltip("How far enemies see, never over 600 m")] public float EnemySight = 1;
        [Tooltip("2 = aims in half the time and twice as well")] public float EnemySkill = 1;
        [Tooltip("Hits the hidden site survives, 1 = two high explosive shells")] public float SiteStrength = 1;
        [Tooltip("2 = shoots half as often")] public float SiteReload = 1;
        [Tooltip("A tank hit twice looks for a low bank")] public bool TakesCover;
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
