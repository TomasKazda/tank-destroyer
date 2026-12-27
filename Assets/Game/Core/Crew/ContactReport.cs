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
            var metres = Mathf.Max(1, Mathf.RoundToInt(way.magnitude / Step)) * Step;
            return texts.Get("contact", texts.Get("side." + Side(forward, way)), metres);
        }

        /// <summary>"Raketa zprava": where from, never how far.</summary>
        public static string Missile(Vector3 from, Vector3 forward, Vector3 launcher, TextTable texts) =>
            texts.Get("missile.from." + Side(forward, launcher - from));

        public static string Fire(Vector3 from, Vector3 forward, Vector3 shooter, TextTable texts) =>
            texts.Get("fire.from." + Side(forward, shooter - from));

        static string Side(Vector3 forward, Vector3 way)
        {
            var angle = RouteFollower.AngleTo(forward, way);
            return Mathf.Abs(angle) <= 45 ? "front" : Mathf.Abs(angle) >= 135 ? "back" : angle > 0 ? "right" : "left";
        }
    }
}
