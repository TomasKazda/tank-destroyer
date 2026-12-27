namespace TankDestroyer.Core
{
    public enum ArmorZone { HullFront, HullLeft, HullRight, HullRear, Roof, TurretFront, TurretSides, TurretRear }
    public enum ArmorMaterial { Alloy, Steel, Composite }
    public enum AmmoType { ArmorPiercing, Heat, HighExplosive, MachineGun, Missile }
    public enum HitOutcome { Bounced, Dud, Stopped, Penetrated }

    /// <summary>What arrives: penetration is the value at the muzzle, distance the way it has flown.</summary>
    public struct Shot
    {
        public AmmoType Ammo;
        public float PenetrationMm, Distance;
    }

    /// <summary>Where it lands. The angle is measured from the perpendicular, a block is a quarter of the zone.</summary>
    public struct ZoneHit
    {
        public ArmorZone Zone;
        public float AngleDeg;
        public int Block;
    }

    public struct ArmorResult
    {
        public HitOutcome Outcome;
        public float EffectiveMm, PenetrationMm;
        public bool EraUsed, SlatsHit;
    }
}
