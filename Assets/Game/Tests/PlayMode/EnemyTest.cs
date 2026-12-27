using System.Collections;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    /// <summary>The player against real enemies.</summary>
    public abstract class EnemyTest : InputTest
    {
        protected VehicleHealth Health;
        protected TankCrew Crew;

        protected EnemyVehicle Enemy(string name, Vector3 at, float yaw = 180, params Vector3[] path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{name}.prefab"); Assert.IsNotNull(prefab, name + ".prefab is missing");
            var enemy = Track(Object.Instantiate(prefab, at + Vector3.up * .05f, Quaternion.Euler(0, yaw, 0))).GetComponent<EnemyVehicle>(); enemy.Path = path; Physics.SyncTransforms();
            return enemy;
        }

        /// <summary>Ground, navigation and the player with a gunner who holds fire.</summary>
        protected IEnumerator Field(CrewRole role = CrewRole.Driver, VehicleBuild build = null)
        {
            Box("Ground", new Vector3(0, -.5f, 0), new Vector3(1600, 1, 1600)); BuildNavMesh(); yield return PlayerOnly(role, build);
        }

        protected IEnumerator PlayerOnly(CrewRole role, VehicleBuild build = null)
        {
            yield return Player(role); SetMode(FireMode.HoldFire); Health = Station.GetComponent<VehicleHealth>(); Crew = Station.GetComponent<TankCrew>(); if (build != null) Health.Equip(build);
        }

        /// <summary>An enemy that sees as far as the test needs.</summary>
        protected static EnemyVehicle Eyes(EnemyVehicle enemy, float metres) { enemy.Spec = Object.Instantiate(enemy.Spec); enemy.Spec.SpotRange = metres; return enemy; }

        /// <summary>A shell straight at a place on the enemy, given in its own coordinates.</summary>
        protected static void ShootAt(Component enemy, Vector3 from, Vector3 to, AmmoType ammo = AmmoType.ArmorPiercing, float mm = 200)
        {
            Vector3 start = enemy.transform.TransformPoint(from), way = enemy.transform.TransformPoint(to) - start;
            Projectile.Launch(start, way.normalized * 900, null, 0, new Shot { Ammo = ammo, PenetrationMm = mm });
        }
    }
}
