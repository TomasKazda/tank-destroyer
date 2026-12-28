using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>How well the crew does the jobs the player is not doing. The player always counts as 1.</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Crew Skills")]
    public sealed class CrewSkills : ScriptableObject
    {
        public float[] GunnerSpread = { 2f, 1.6f, 1.25f }, GunnerDelay = { 2f, 1.5f, 1.2f };
        public float[] DriverSpeed = { .65f, .78f, .9f }, NavigatorRange = { .75f, .9f, 1.05f };
        [Tooltip("Metres kept from a followed target")] public float FollowGap = 60;
        [Tooltip("Seconds")] public float UnderFireSeconds = 5, RememberShooterSeconds = 10, RememberCannonSeconds = 15;
        [Range(0, 2), Tooltip("0 = 2x, 1 = up to 4x, 2 = up to 8x")] public int GunnerZoomLevel;
        [Range(1, 3)] public int DriverLevel = 1, GunnerLevel = 1, NavigatorLevel = 1;

        public static float At(float[] table, int level) => table[Mathf.Clamp(level, 1, table.Length) - 1];
    }
}
