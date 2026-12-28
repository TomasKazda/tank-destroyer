using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Puts on the tank of the mission what the player has in the garage.</summary>
    public static class Loadout
    {
        public static void Apply(VehicleHealth tank, Garage garage, VehicleCondition condition, GarageRules rules)
        {
            var step = garage.Level - 1;
            var chassis = tank.GetComponent<TankChassis>();
            chassis.EngineBoost = rules.EnginePower[step];
            chassis.ElectricDrive = garage.Level >= rules.ElectricDriveLevel;
            tank.GetComponent<TankTurret>().PenetrationFactor = rules.Penetration[step];
            tank.Equip(garage.Build, condition);
            tank.GetComponent<CrewStation>().Train(garage.Data.Training);
        }
    }
}
