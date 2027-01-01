using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Which version this is. A build carries the number it was made with, in the editor it is counted when the game starts.</summary>
    public static class GameVersion
    {
        public static string InEditor { get; set; }
        public static string Number => InEditor ?? Application.version;
    }
}
