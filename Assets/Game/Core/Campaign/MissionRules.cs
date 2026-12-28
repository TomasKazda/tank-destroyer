namespace TankDestroyer.Core
{
    public enum MissionEnd { None, Success, NoMovement, NoWeapon, Abandoned, BridgeCrossed, Withdrawn }

    /// <summary>Everything the verdict depends on, at one moment.</summary>
    public struct MissionView
    {
        public bool SiteDestroyed, SiteInSight;
        public float DistanceToSite;
        public bool MainTankOut, MainTankImmobile, MainTankRetreats, MainTankCrossed;
        /// <summary>One of ours has not landed yet, it may still decide.</summary>
        public bool ShellInFlight;
        public bool Abandoned, Withdrawn, EngineWorks, CannonWorks;
        public int Kits, Shells;
    }

    /// <summary>When a mission ends and why. Parts 6 and 8 of the design.</summary>
    public static class MissionRules
    {
        public const float FireRange = 600;

        public static MissionEnd Evaluate(MissionGoal goal, in MissionView v)
        {
            var bridge = goal == MissionGoal.HoldBridge;
            if (bridge && v.MainTankCrossed) return MissionEnd.BridgeCrossed;
            if (bridge ? v.MainTankOut || v.MainTankImmobile || v.MainTankRetreats : v.SiteDestroyed) return MissionEnd.Success;
            if (v.Abandoned) return MissionEnd.Abandoned;
            if (v.Withdrawn) return MissionEnd.Withdrawn;
            if (v.ShellInFlight) return MissionEnd.None;
            if (v.Shells <= 0 || !v.CannonWorks && v.Kits <= 0) return MissionEnd.NoWeapon;

            // Only a lost engine is for good, a track can always be mended.
            var mustDrive = !bridge && !(v.DistanceToSite <= FireRange && v.SiteInSight);
            return mustDrive && !v.EngineWorks && v.Kits <= 0 ? MissionEnd.NoMovement : MissionEnd.None;
        }
    }
}
