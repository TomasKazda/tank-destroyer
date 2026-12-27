using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>How well the crew does the jobs the player is not doing. The player always counts as 1.</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Crew Skills")]
    public sealed class CrewSkills : ScriptableObject
    {
        public float[] GunnerSpread = { 2f, 1.6f, 1.25f }, GunnerDelay = { 2f, 1.5f, 1.2f };
        public float[] DriverSpeed = { .65f, .78f, .9f }, NavigatorRange = { .6f, .75f, .9f };
        [Range(1, 3)] public int DriverLevel = 1, GunnerLevel = 1, NavigatorLevel = 1;

        public static float At(float[] table, int level) => table[Mathf.Clamp(level, 1, table.Length) - 1];
    }
}
