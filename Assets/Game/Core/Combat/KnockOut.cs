namespace TankDestroyer.Core
{
    public static class KnockOut
    {
        /// <summary>Enemies do not repair in the field, so any of these ends the fight for them.</summary>
        public static bool EnemyIsOut(PartsState parts, float penetrations, bool ammoRackHit, float limit) =>
            ammoRackHit || penetrations > limit - .01f || Helpless(parts);

        /// <summary>Can neither shoot nor move.</summary>
        public static bool Helpless(PartsState parts) => !parts.CannonWorks && !parts.CanDrive;

        /// <summary>A broken track can always be mended without a kit, an engine cannot.</summary>
        public static bool MobilityLostForGood(PartsState parts, int kits) => !parts.Works(VehiclePart.Engine) && kits <= 0;
    }
}
