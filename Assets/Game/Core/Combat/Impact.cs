using System;
using System.Collections.Generic;

namespace TankDestroyer.Core
{
    /// <summary>What a shell does behind the armor. Shared by the game and by the balance simulation.</summary>
    public static class Impact
    {
        /// <summary>
        /// The first part takes the full force, the ones behind it are only damaged. Parts already out do not stop anything.
        /// </summary>
        /// <param name="line">Parts on the way, nearest first.</param>
        /// <returns>True when the ammunition was hit.</returns>
        public static bool Inside(CombatRules rules, in ArmorResult armor, IReadOnlyList<VehiclePart> line, Func<VehiclePart, bool> works,
            Action<VehiclePart, int> damage)
        {
            var rack = false;
            var hurt = 0;
            foreach (var part in line)
            {
                if (hurt == rules.PartsPerPenetration) break;
                var isRack = part == VehiclePart.AmmoRack;
                if (!isRack && !works(part)) continue;
                damage(part, hurt == 0 && armor.PenetrationMm >= armor.EffectiveMm * rules.Overmatch ? 2 : 1);
                rack |= isRack;
                hurt++;
            }
            return rack;
        }
    }
}
