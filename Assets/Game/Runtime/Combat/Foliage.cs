using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Bushes or tall grass. The object's scale is the size of the covered box, nothing blocks the way.</summary>
    public sealed class Foliage : MonoBehaviour
    {
        static readonly List<Foliage> All = new();

        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);

        public static bool Covers(Vector3 point)
        {
            foreach (var foliage in All)
            {
                var local = foliage.transform.InverseTransformPoint(point);
                if (Mathf.Abs(local.x) <= .5f && Mathf.Abs(local.y) <= .5f && Mathf.Abs(local.z) <= .5f) return true;
            }
            return false;
        }
    }
}
