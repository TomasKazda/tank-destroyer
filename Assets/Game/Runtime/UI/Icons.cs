using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Outlines of the ammunition, 54 × 24 around the middle.</summary>
    static class Icons
    {
        const float Thin = 1.8f;

        public static void Shell(ShapeGraphic g, AmmoType type, Color color)
        {
            switch (type)
            {
                case AmmoType.ArmorPiercing: // a dart with fins
                    g.Line(color, Thin, true, At(8, 10), At(14, 10), At(18, 8), At(38, 8), At(52, 12), At(38, 16), At(18, 16), At(14, 14), At(8, 14));
                    g.Line(color, Thin, false, At(1, 6), At(9, 11));
                    g.Line(color, Thin, false, At(1, 18), At(9, 13));
                    break;
                case AmmoType.Heat: // a body with a long thin nose
                    g.Line(color, Thin, true, At(2, 5), At(26, 5), At(38, 10), At(52, 10), At(52, 14), At(38, 14), At(26, 19), At(2, 19));
                    break;
                case AmmoType.HighExplosive:
                    g.Line(color, Thin, true, At(2, 5), At(28, 5), At(40, 7), At(52, 12), At(40, 17), At(28, 19), At(2, 19));
                    break;
                case AmmoType.MachineGun: // a belt
                    for (var x = 4; x <= 44; x += 10) g.Line(color, Thin, true, At(x, 6), At(x + 6, 6), At(x + 6, 19), At(x, 19));
                    break;
            }
        }

        static Vector2 At(float x, float y) => new(x - 27, 12 - y);
    }
}
