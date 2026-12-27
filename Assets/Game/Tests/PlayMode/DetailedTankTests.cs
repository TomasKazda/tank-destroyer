namespace TankDestroyer.Tests
{
    /// <summary>The finished model has to drive and shoot exactly like the placeholder.</summary>
    public class DetailedChassisTests : TankChassisTests { protected override string BareTank => "TankDetailed"; }
    public class DetailedTurretTests : TankTurretTests { protected override string BareTank => "TankDetailed"; }
}
