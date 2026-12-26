namespace TankDestroyer.Core
{
    /// <summary>The only way anyone drives a tank: player, crew and enemies fill in the same values.</summary>
    public struct DriveInput
    {
        /// <summary>-1 full reverse .. 1 full ahead.</summary>
        public float Throttle;
        /// <summary>-1 turn left .. 1 turn right, works on the spot too.</summary>
        public float Steer;
        public bool Brake;
    }
}
