using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Random numbers for what is only seen and heard. The game's own sequence belongs to the rules and must not depend on smoke.</summary>
    static class Chance
    {
        static readonly System.Random Source = new(7);

        public static float value => (float)Source.NextDouble();
        public static float Range(float from, float to) => from + value * (to - from);

        public static Vector3 onUnitSphere
        {
            get
            {
                float up = Range(-1, 1), around = Range(0, 2 * Mathf.PI), flat = Mathf.Sqrt(Mathf.Max(0, 1 - up * up));
                return new Vector3(Mathf.Cos(around) * flat, up, Mathf.Sin(around) * flat);
            }
        }

        public static Vector3 insideUnitSphere => onUnitSphere * Mathf.Pow(value, 1 / 3f);
    }
}
