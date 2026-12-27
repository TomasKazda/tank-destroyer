using UnityEngine;

namespace TankDestroyer.Core
{
    public static class ContactReport
    {
        const int Step = 50;

        /// <summary>"Nepřítel vpravo, 300 metrů", as seen from the hull.</summary>
        public static string Format(Vector3 from, Vector3 forward, Vector3 target, TextTable texts)
        {
            var way = Vector3.ProjectOnPlane(target - from, Vector3.up);
            var angle = RouteFollower.AngleTo(forward, way);
            var side = Mathf.Abs(angle) <= 45 ? "side.front" : Mathf.Abs(angle) >= 135 ? "side.back" : angle > 0 ? "side.right" : "side.left";
            var metres = Mathf.Max(1, Mathf.RoundToInt(way.magnitude / Step)) * Step;
            return texts.Get("contact", texts.Get(side), metres);
        }
    }
}
