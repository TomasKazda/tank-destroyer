namespace TankDestroyer.Core
{
    public enum TargetShape { Intact, Damaged, NearlyOut }

    /// <summary>What the crew can tell about an enemy from its looks: three steps, never exact numbers.</summary>
    public struct TargetCondition
    {
        const float Rounding = .01f, BuildingNearlyOut = .6f;

        public TargetShape Shape;
        public bool Immobile, Unarmed;

        /// <param name="limit">Penetrations that knock it out.</param>
        /// <param name="armed">Its main weapon can shoot, a machine gun with light vehicles.</param>
        public static TargetCondition Of(PartsState parts, float penetrations, float limit, bool armed)
        {
            var condition = new TargetCondition { Immobile = !parts.CanDrive, Unarmed = !armed };
            var worse = penetrations > 0 || !armed;
            for (var part = VehiclePart.Engine; part <= VehiclePart.AmmoRack; part++) worse |= parts[part] != PartStatus.Ok;
            condition.Shape = penetrations > limit - 1 - Rounding ? TargetShape.NearlyOut
                : worse ? TargetShape.Damaged : TargetShape.Intact;
            return condition;
        }

        public static TargetCondition OfBuilding(float damage) => new()
        {
            Shape = damage > BuildingNearlyOut - Rounding ? TargetShape.NearlyOut : damage > 0 ? TargetShape.Damaged : TargetShape.Intact
        };
    }
}
