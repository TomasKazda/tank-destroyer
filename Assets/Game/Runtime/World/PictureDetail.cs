using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>How much of the small things is drawn. Set by the chosen quality of the picture; nothing in the rules reads it.</summary>
    public static class PictureDetail
    {
        /// <summary>Distance of grass compared to the full picture, 0 = none.</summary>
        public static float Grass = 1;
        /// <summary>Part of the tufts.</summary>
        public static float GrassShare = 1;
        /// <summary>Distance at which trees get simpler.</summary>
        public static float Trees = 1;
        /// <summary>Part of the particles in smoke and dust.</summary>
        public static float Particles = 1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Grass = GrassShare = Trees = Particles = 1;
            Shader.SetGlobalFloat("_WindStrength", 1);
        }
    }
}
