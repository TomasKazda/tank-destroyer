using NUnit.Framework;
using TankDestroyer.Core;
using static TankDestroyer.Core.ChassisSource;

namespace TankDestroyer.Tests
{
    /// <summary>Spec part 4, table "Priorita povelů pro podvozek".</summary>
    public class ChassisArbiterTests
    {
        static ChassisContext Running() => new()
            { PlayerRole = CrewRole.Gunner, EngineOn = true, Stationary = true };

        static void Expect(ChassisSource expected, ChassisContext c) => Assert.AreEqual(expected, ChassisArbiter.Resolve(c));

        [Test] public void Repair_beats_player_and_order()
        { var c = Running(); c.Repairing = true; c.PlayerRole = CrewRole.Driver; c.Order = DriveOrderKind.Route; Expect(Repair, c); }

        [Test] public void Player_in_driver_seat_beats_everything_but_repair()
        {
            var c = Running(); c.PlayerRole = CrewRole.Driver; c.HoldPosition = true; c.Order = DriveOrderKind.Follow; c.UnderFire = true;
            Expect(Player, c);
            c.EngineOn = false; Expect(Player, c);
        }

        [Test] public void Engine_off_makes_order_wait()
        { var c = Running(); c.EngineOn = false; c.Order = DriveOrderKind.Route; Expect(EngineOff, c); }

        [Test] public void Electric_drive_may_turn_front_with_engine_off()
        {
            var c = Running(); c.EngineOn = false; c.UnderFire = true;
            Expect(EngineOff, c);
            c.ElectricDrive = true; Expect(DefensiveTurn, c);
            c.HoldPosition = true; Expect(EngineOff, c);
            c.HoldPosition = false; c.UnderFire = false; Expect(EngineOff, c);
        }

        [Test] public void Hold_beats_order_and_defensive_turn()
        {
            var c = Running(); c.HoldPosition = true; c.UnderFire = true; Expect(HoldPosition, c);
            c.Order = DriveOrderKind.Follow; Expect(HoldPosition, c);
        }

        [Test] public void Order_beats_last_direction_and_defensive_turn()
        { var c = Running(); c.Order = DriveOrderKind.Route; c.HasLastDirection = true; c.UnderFire = true; Expect(Order, c); }

        [Test] public void Last_direction_beats_defensive_turn()
        { var c = Running(); c.HasLastDirection = true; c.UnderFire = true; Expect(LastDirection, c); }

        [Test] public void Standing_tank_under_fire_turns_front()
        { var c = Running(); c.UnderFire = true; Expect(DefensiveTurn, c); }

        [Test] public void Coasting_tank_under_fire_does_not_turn()
        { var c = Running(); c.UnderFire = true; c.Stationary = false; Expect(Idle, c); }

        [Test] public void Broken_hull_keeps_orders_waiting()
        { var c = Running(); c.Broken = true; c.Order = DriveOrderKind.Route; Expect(Broken, c); c.PlayerRole = CrewRole.Driver; Expect(Player, c); c.Repairing = true; Expect(Repair, c); }

        [Test] public void Nothing_to_do_is_idle() => Expect(Idle, Running());
    }
}
