using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>One place a tank could shoot at the player from.</summary>
    public struct FlankView
    {
        /// <summary>Between the front of the player's hull and the place, 0 to 180 degrees.</summary>
        public float OffFront;
        /// <summary>Metres from the tank that is choosing, and from the nearest friend or the place it is heading for.</summary>
        public float Way, ToFriend;
        public bool ClearShot;
    }

    /// <summary>Where to go to get at the sides of the player's tank. The higher the score the better.</summary>
    public static class FlankPlan
    {
        public const float Near = 130, Far = 220, StepDeg = 30, LeastMove = 45, LongestWay = 1100;
        const float FrontDeg = 30, SideDeg = 90, PerMetre = .12f, FriendMetres = 120, HiddenPenalty = 70, FriendPenalty = 60;

        public static float Score(in FlankView place) =>
            100 * Mathf.InverseLerp(FrontDeg, SideDeg, place.OffFront)
            - PerMetre * place.Way
            - (place.ClearShot ? 0 : HiddenPenalty)
            - FriendPenalty * Mathf.Clamp01(1 - place.ToFriend / FriendMetres);
    }
}
