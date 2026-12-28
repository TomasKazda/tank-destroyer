using System;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    public enum HitSurface { Ground, Vehicle, Building, Water }

    /// <summary>What can be seen and heard on the battlefield. Effects and sounds listen, the rules do not know about them.</summary>
    public static class BattleEvents
    {
        public struct Shot
        {
            public TankTurret Gun;
            public Vector3 Muzzle, Direction;
            public AmmoType Ammo;
        }

        public struct Hit
        {
            public Vector3 Point, Normal, Direction;
            public AmmoType Ammo;
            public HitSurface Surface;
            public Rigidbody Body;
            /// <summary>Went through the armor.</summary>
            public bool Pierced;
        }

        public static event Action<Shot> Fired;
        public static event Action<Hit> Landed;
        /// <summary>A place and how big it is in metres.</summary>
        public static event Action<Vector3, float> Exploded;
        /// <summary>A pole or a tree fell.</summary>
        public static event Action<Vector3> Toppled;
        /// <summary>What has been knocked out.</summary>
        public static event Action<EnemyVehicle, bool> Destroyed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget()
        {
            Fired = null;
            Landed = null;
            Exploded = null;
            Toppled = null;
            Destroyed = null;
        }

        internal static void Fire(TankTurret gun, Vector3 muzzle, Vector3 direction, AmmoType ammo) => Fired?.Invoke(new Shot { Gun = gun, Muzzle = muzzle, Direction = direction, Ammo = ammo });

        internal static void Land(in RaycastHit hit, Vector3 direction, AmmoType ammo) => Landed?.Invoke(new Hit
        {
            Point = hit.point, Normal = hit.normal, Direction = direction, Ammo = ammo, Body = hit.rigidbody, Surface = SurfaceOf(hit),
            Pierced = hit.collider.GetComponentInParent<VehicleHealth>() is { LastHit: { } last } && last.Armor.Outcome == HitOutcome.Penetrated
        });

        internal static void Explode(Vector3 at, float size) => Exploded?.Invoke(at, size);
        internal static void Topple(Vector3 at) => Toppled?.Invoke(at);
        internal static void Destroy(EnemyVehicle vehicle, bool exploded) => Destroyed?.Invoke(vehicle, exploded);

        static HitSurface SurfaceOf(in RaycastHit hit)
        {
            if (Water.Covers(hit.point)) return HitSurface.Water;
            if (hit.collider.GetComponentInParent<VehicleHealth>() is { } health) return health.Structure ? HitSurface.Ground : HitSurface.Vehicle;
            return hit.collider.name is "Ground" or "Border" || hit.collider.GetComponent<LowCover>() || hit.collider.name == "Bank" ? HitSurface.Ground : HitSurface.Building;
        }
    }
}
