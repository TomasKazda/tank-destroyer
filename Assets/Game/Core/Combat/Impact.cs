using System;
using System.Collections.Generic;

namespace TankDestroyer.Core
{
    /// <summary>What a shell does behind the armor. Shared by the game and by the balance simulation.</summary>
    public static class Impact
    {
        /// <summary>The first part takes the full force, the ones behind it are only damaged.</summary>
        /// <param name="line">Parts on the way, nearest first.</param>
        /// <returns>True when the ammunition was hit.</returns>
        public static bool Inside(CombatRules rules, in ArmorResult armor, IReadOnlyList<VehiclePart> line, Action<VehiclePart, int> damage)
        {
            var rack = false;
            for (var i = 0; i < Math.Min(line.Count, rules.PartsPerPenetration); i++)
            {
                damage(line[i], i == 0 && armor.PenetrationMm >= armor.EffectiveMm * rules.Overmatch ? 2 : 1);
                rack |= line[i] == VehiclePart.AmmoRack;
            }
            return rack;
        }
    }
}
