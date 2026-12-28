using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Game;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    /// <summary>Flat ground, a real tank prefab and time running up to 100x faster with an unchanged physics step.</summary>
    public abstract class PlayTest
    {
        protected const float Dt = .02f;
        protected virtual string BareTank => "TankPlaceholder";
        readonly List<GameObject> _spawned = new();
        float _maxDelta;

        [SetUp]
        public virtual void SetUp()
        {
            SaveFile.Folder = null; // no test touches a saved game unless it asks for a folder of its own
            _maxDelta = Time.maximumDeltaTime;
            Time.fixedDeltaTime = Dt;
            Time.maximumDeltaTime = 1f;
            Time.timeScale = 100f;
        }

        [TearDown]
        public virtual void TearDown()
        {
            Time.timeScale = 1f;
            Time.maximumDeltaTime = _maxDelta;
            foreach (var go in _spawned) if (go) Object.DestroyImmediate(go);
            _spawned.Clear();
            Speak(TankDestroyer.Core.Language.Auto);
        }

        /// <summary>The player chooses a language.</summary>
        protected static void Speak(TankDestroyer.Core.Language language) { TankDestroyer.Game.SettingsFile.Current.Language = language; TankDestroyer.Game.Languages.Apply(); }

        protected T Track<T>(T go) where T : Object
        {
            _spawned.Add(go as GameObject);
            return go;
        }

        protected GameObject Box(string name, Vector3 center, Vector3 size, Quaternion? rotation = null)
        {
            var go = Track(GameObject.CreatePrimitive(PrimitiveType.Cube));
            go.name = name;
            go.transform.SetPositionAndRotation(center, rotation ?? Quaternion.identity);
            go.transform.localScale = size;
            return go;
        }

        protected GameObject Ground() => Box("Ground", new Vector3(0, -.5f, 0), new Vector3(3000, 1, 3000));

        protected TankChassis SpawnTank(Vector3 position = default, float yaw = 0, bool engineOn = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{BareTank}.prefab");
            Assert.IsNotNull(prefab, BareTank + ".prefab is missing");
            var tank = Track(Object.Instantiate(prefab, position + Vector3.up * .05f, Quaternion.Euler(0, yaw, 0)))
                .GetComponent<TankChassis>();
            if (engineOn) tank.Engine.Toggle();
            return tank;
        }

        /// <summary>Call before spawning tanks, their colliders would end up in the mesh.</summary>
        protected void BuildNavMesh()
        {
            var surface = Track(new GameObject("NavMesh")).AddComponent<NavMeshSurface>();
            surface.useGeometry = UnityEngine.AI.NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();
        }

        /// <summary>The tank with the player's seat, controls and crew.</summary>
        protected CrewStation SpawnPlayer(Vector3 position = default, float yaw = 0, bool engineOn = true)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/PlayerTank.prefab");
            Assert.IsNotNull(prefab, "PlayerTank.prefab is missing");
            var station = Track(Object.Instantiate(prefab, position + Vector3.up * .05f, Quaternion.Euler(0, yaw, 0)))
                .GetComponent<CrewStation>();
            if (engineOn) station.GetComponent<TankChassis>().Engine.Toggle();
            return station;
        }

        protected static IEnumerator Seconds(float seconds)
        {
            for (var i = Mathf.RoundToInt(seconds / Dt); i > 0; i--) yield return new WaitForFixedUpdate();
        }

        /// <summary>Lets the screen catch up with the physics.</summary>
        protected static IEnumerator Frame() { yield return null; yield return null; }

        /// <summary>Waits until the condition holds; fails the test when it does not happen in time.</summary>
        protected static IEnumerator Until(System.Func<bool> condition, float seconds, string what)
        {
            for (var i = Mathf.RoundToInt(seconds / Dt); i > 0; i--)
            {
                if (condition()) yield break;
                yield return new WaitForFixedUpdate();
            }
            Assert.Fail($"Not within {seconds} s: {what}");
        }

        protected static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));
    }
}
