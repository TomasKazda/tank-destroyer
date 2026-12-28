using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>A bank that hides the hull while the gun shoots over it. Lies along its own x axis; the map shows it.</summary>
    public sealed class LowCover : MonoBehaviour
    {
        public static readonly List<LowCover> All = new();

        public float Length = 26;

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
