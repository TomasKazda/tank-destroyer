namespace TankDestroyer.Core
{
    public enum ChassisSource { Repair, Player, Broken, EngineOff, HoldPosition, Order, LastDirection, AimHull, DefensiveTurn, Idle }

    public struct ChassisContext
    {
        public bool Repairing, Broken, EngineOn, ElectricDrive, HoldPosition, HasLastDirection, Stationary, UnderFire, GunNeedsHull;
        public CrewRole PlayerRole;
        public DriveOrderKind Order;
    }

    /// <summary>Decides who moves the hull. Order of checks = priority table in part 4 of the design.</summary>
    public static class ChassisArbiter
    {
        public static ChassisSource Resolve(in ChassisContext c)
        {
            if (c.Repairing) return ChassisSource.Repair;
            if (c.PlayerRole == CrewRole.Driver) return ChassisSource.Player;
            if (c.Broken) return ChassisSource.Broken; // orders wait for the repair

            var turnFront = c.UnderFire && c.Stationary && !c.HoldPosition;
            if (!c.EngineOn) return c.ElectricDrive && turnFront ? ChassisSource.DefensiveTurn : ChassisSource.EngineOff;
            if (c.HoldPosition) return ChassisSource.HoldPosition;
            if (c.Order != DriveOrderKind.None) return ChassisSource.Order;
            if (c.HasLastDirection) return ChassisSource.LastDirection;
            if (c.GunNeedsHull && c.Stationary) return ChassisSource.AimHull; // the hand crank alone is too slow
            return turnFront ? ChassisSource.DefensiveTurn : ChassisSource.Idle;
        }
    }
}
