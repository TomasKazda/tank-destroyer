using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>A ready-made armor build to try out before the workshop exists.</summary>
    [CreateAssetMenu(menuName = "Tank Destroyer/Build Preset")]
    public sealed class BuildPreset : ScriptableObject
    {
        public string TextKey;
        [Range(1, 4), Tooltip("Vehicle level whose chassis carries it")] public int Level = 1;
        public VehicleBuild Build = new();
    }
}
