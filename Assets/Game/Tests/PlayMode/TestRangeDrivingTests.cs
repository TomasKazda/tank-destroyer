using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>The crew driver on the real scene: random places, houses, posts, ramps and all.</summary>
    public class TestRangeDrivingTests : PlayTest
    {
        [UnityTest, Timeout(170000)] public IEnumerator Random_routes_end_at_the_goal_without_bumping_into_anything()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/TestRange.unity", new LoadSceneParameters(LoadSceneMode.Single));
            foreach (var target in Object.FindObjectsByType<RangeTarget>()) Object.Destroy(target.gameObject);
            var station = Object.FindAnyObjectByType<CrewStation>(); var tank = station.GetComponent<TankChassis>(); var driver = station.GetComponent<AutoDriver>();
            tank.Engine.Toggle(); station.SwitchTo(CrewRole.Navigator);
            var problems = new List<string>(); var driven = 0;
            foreach (Transform part in GameObject.Find("World").transform)
                if (part.name != "Ground" && !part.name.StartsWith("Ramp"))
                    part.gameObject.AddComponent<BumpReporter>().Report = text => problems.Add($"{text}, tank {tank.transform.position} yaw {tank.transform.eulerAngles.y:0} v {tank.SpeedKmh:0}");

            Random.InitState(7);
            for (var i = 0; i < 20; i++)
            {
                var goal = new Vector3(Random.Range(-140f, 120f), 0, Random.Range(-90f, 110f));
                if (!driver.TryAddWaypoint(goal)) continue;
                goal = station.Orders.Route[0];
                for (var t = 0f; t < 90 && station.Orders.Kind != DriveOrderKind.None; t += .02f) yield return new WaitForFixedUpdate();
                if (station.Orders.LastEnd != OrderEndReason.Completed) problems.Add($"route {i} to {goal}: {station.Orders.Kind} {station.Orders.LastEnd} at {tank.transform.position}");
                else driven++;
                station.Orders.ClearRoute();
            }
            SceneManager.CreateScene("Empty"); yield return SceneManager.UnloadSceneAsync("TestRange");
            Assert.Greater(driven, 12, "too few routes accepted");
            Assert.IsEmpty(problems, $"{problems.Count} problems:\n" + string.Join("\n", problems));
        }
    }

    public class BumpReporter : MonoBehaviour
    {
        public System.Action<string> Report;
        void OnCollisionEnter(Collision hit) => Report($"{name} touched at {hit.GetContact(0).point} by {hit.GetContact(0).otherCollider.name}");
    }
}
