namespace TankDestroyer.Core
{
    /// <summary>Notices when the battle cannot be finished any more, so the player is told instead of being stuck.</summary>
    public static class DeadEnd
    {
        /// <param name="lightTargetsOnly">All that is left can be finished with the machine gun.</param>
        /// <returns>Key of the explanation; null = play on.</returns>
        public static string Reason(PartsState parts, int kits, AmmoRack ammo, bool lightTargetsOnly)
        {
            if (KnockOut.MobilityLostForGood(parts, kits)) return "end.no_engine";
            var shells = ammo.Count(AmmoType.ArmorPiercing) + ammo.Count(AmmoType.Heat) + ammo.Count(AmmoType.HighExplosive);
            if (shells > 0 && Usable(VehiclePart.Cannon)) return null;
            if (lightTargetsOnly && ammo.Count(AmmoType.MachineGun) > 0 && Usable(VehiclePart.MachineGun)) return null;
            return "end.no_weapon";

            bool Usable(VehiclePart part) => parts.Works(part) || kits > 0;
        }
    }
}
