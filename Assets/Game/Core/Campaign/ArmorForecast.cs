namespace TankDestroyer.Core
{
    /// <summary>What the next hit straight on would do, asked from the same rules the battle uses.</summary>
    public static class ArmorForecast
    {
        const float Metres = 200;

        public static bool Stops(VehicleBuild build, CombatRules rules, ArmorZone zone, AmmoType ammo, float penetrationMm) =>
            new ArmorState(build, rules).Hit(new Shot { Ammo = ammo, PenetrationMm = penetrationMm, Distance = Metres }, new ZoneHit { Zone = zone }).Outcome != HitOutcome.Penetrated;
    }
}
