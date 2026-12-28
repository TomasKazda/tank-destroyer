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
        [Tooltip("How many tanks of each wave drive around the player to shoot at his sides")] public int Flankers;
        [Tooltip("How much farther they keep in sight whom they have seen")] public float KeepSight = 1;
        [Tooltip("Everybody tells the others where the player is, not only scouts")] public bool Radio;
        [Tooltip("Seconds a hidden player is searched for")] public float EnemyMemory = 15;
        [Range(0, 1), Tooltip("Share of shots aimed at the tracks from the front and at the hull from the side")] public float WeakSpots;
        [Tooltip("Hits in the ammunition that blow a tank up, the main tank takes one more")] public int RackHits = 1;
        [Tooltip("Inner walls of the main tank or the target of the pursuit: no single shell puts a part out")] public bool MainProtected;
        [Tooltip("The target of the pursuit, km/h")] public float FleeKmh = 25;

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
