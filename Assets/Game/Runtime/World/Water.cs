using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>One straight piece of a river. The object's scale is the size of the box, its top is the surface.</summary>
    public sealed class Water : MonoBehaviour
    {
        static readonly List<Water> All = new();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static bool Covers(Vector3 point)
        {
            foreach (var water in All)
            {
                var local = water.transform.InverseTransformPoint(point);
                if (Mathf.Abs(local.x) <= .5f && Mathf.Abs(local.y) <= .5f && Mathf.Abs(local.z) <= .5f) return true;
            }
            return false;
        }

        /// <summary>Middle of the river closest to the given x.</summary>
        public static Vector3 PlaceIn(float x)
        {
            var best = All[0].transform.position;
            foreach (var water in All)
                if (Mathf.Abs(water.transform.position.x - x) < Mathf.Abs(best.x - x)) best = water.transform.position;
            return best;
        }
    }
}
