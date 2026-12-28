using System.Text;
using TankDestroyer.Core;

namespace TankDestroyer.Game
{
    /// <summary>One short sentence about every hit, with the reason.</summary>
    public static class HitText
    {
        /// <summary>"Průraz, pravý bok, motor poškozen"</summary>
        public static string Own(HitReport hit, PartsState parts, TextTable t)
        {
            var text = new StringBuilder(t.Get("hit." + Name(hit.Armor.Outcome))).Append(", ").Append(t.Get("zone." + Name(hit.Zone)));
            if (hit.Armor.EraUsed) text.Append(", ").Append(t.Get("hit.era"));
            if (hit.Armor.SlatsHit) text.Append(", ").Append(t.Get("hit.slats"));
            foreach (var part in hit.Parts)
                text.Append(", ").Append(CrewStatus.PartName(part, parts.Works(part) ? "damaged" : "disabled", t));
            if (hit.AmmoLost) text.Append(", ").Append(t.Get("hit.ammo_lost"));
            return text.ToString();
        }

        /// <summary>"Zásah: průraz, cíl těsně před vyřazením"</summary>
        public static string OnTarget(HitReport hit, TargetCondition condition, TextTable t)
        {
            var text = t.Get("target." + Name(hit.Armor.Outcome));
            return condition.Shape == TargetShape.Intact ? text : $"{text}, {t.Get("target.is")} {t.Get("shape." + Name(condition.Shape))}";
        }

        static string Name<T>(T value) => value.ToString().ToLowerInvariant();
    }
}
