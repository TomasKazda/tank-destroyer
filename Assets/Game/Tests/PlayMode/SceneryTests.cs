using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>The look of the map lies over the shapes the rules use and changes nothing about them.</summary>
    public class SceneryTests : InputTest
    {
        IEnumerator Load()
        {
            GameSession.Reset();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Mission.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
        }

        static IEnumerator Leave() { GameSession.Reset(); SceneManager.CreateScene("Empty" + Time.frameCount); yield return SceneManager.UnloadSceneAsync("Mission"); }

        [UnityTest] public IEnumerator Ground_is_drawn_where_the_wheels_feel_it()
        {
            yield return Load();
            var land = GameObject.Find("Land").GetComponent<Terrain>(); var felt = GameObject.Find("World/Ground").GetComponent<MeshCollider>();
            Assert.IsNull(land.GetComponent<Collider>()); Assert.IsFalse(felt.GetComponent<Renderer>().enabled);
            float worst = 0, atRiver = 0; var water = Object.FindObjectsByType<Water>(); Random.InitState(1);
            for (var i = 0; i < 4000; i++)
            {
                var at = new Vector3(Random.Range(-590f, 590f), 200, Random.Range(-590f, 590f));
                Assert.IsTrue(felt.Raycast(new Ray(at, Vector3.down), out var hit, 400));
                var off = Mathf.Abs(land.SampleHeight(at) + land.transform.position.y - hit.point.y);
                if (water.Any(w => Flat(w.transform.position, at) < 32)) atRiver = Mathf.Max(atRiver, off); else worst = Mathf.Max(worst, off); // the banks have sharp edges and nobody drives there
            }
            Assert.Less(worst, .05f); Assert.Less(atRiver, .15f); yield return Leave();
        }

        [UnityTest] public IEnumerator Houses_and_banks_look_no_bigger_than_what_shells_hit()
        {
            yield return Load(); var world = GameObject.Find("World").transform; var look = GameObject.Find("Look").transform;
            Physics.SyncTransforms();
            foreach (var name in new[] { "House", "Barrier" })
            {
                var models = look.Cast<Transform>().Where(t => t.name.StartsWith(name)).ToArray(); Assert.Greater(models.Length, 5, name);
                foreach (var model in models)
                {
                    var seen = model.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
                    var solid = world.Cast<Transform>().Where(t => t.name.StartsWith(name == "House" ? "House" : "Bank")).OrderBy(t => (t.position - seen.center).sqrMagnitude).First().GetComponent<Collider>().bounds;
                    solid.Expand(.35f); Assert.IsTrue(solid.Contains(new Vector3(seen.max.x, solid.center.y, seen.max.z)) && solid.Contains(new Vector3(seen.min.x, solid.center.y, seen.min.z)) && seen.max.y < solid.max.y, $"{model.name} {seen} in {solid}");
                }
            }
            yield return Leave();
        }

        [UnityTest] public IEnumerator Nothing_added_by_the_look_stops_a_shell_or_a_view()
        {
            yield return Load();
            var solid = GameObject.Find("Look").GetComponentsInChildren<Collider>().Where(c => !c.isTrigger).Select(c => c.name).ToArray(); yield return Leave(); CollectionAssert.IsEmpty(solid);
        }

        [UnityTest] public IEnumerator Grass_cannot_hide_a_vehicle()
        {
            yield return Load(); var field = Object.FindAnyObjectByType<GrassField>(); const float tallestTuft = 1.3f * 1.3f;
            foreach (var level in field.Levels) foreach (var mesh in level.Meshes) Assert.Less(mesh.bounds.max.y * tallestTuft, 1.3f, mesh.name); yield return Leave();
        }

        [UnityTest] public IEnumerator Bushes_hide_from_as_far_as_anybody_can_see()
        {
            yield return Load(); var bushes = GameObject.Find("World").GetComponentsInChildren<LODGroup>().Where(g => g.name.StartsWith("Shrub")).ToArray(); Assert.Greater(bushes.Length, 200);
            foreach (var bush in bushes) { var gone = bush.size * bush.transform.lossyScale.y / (2 * bush.GetLODs()[^1].screenRelativeTransitionHeight * Mathf.Tan(30 * Mathf.Deg2Rad)); Assert.Greater(gone, 700, "with the plain picture and the driver's wide view"); } yield return Leave();
        }

        [UnityTest] public IEnumerator Something_stands_where_the_edge_of_the_map_stops_everybody()
        {
            yield return Load(); var blocks = GameObject.Find("Look").transform.Cast<Transform>().Where(t => t.name == "RoadBlock").ToArray(); var ends = blocks.Select(b => b.position).ToArray(); Assert.AreEqual(4, blocks.Length, "roads leave the map in four places");
            foreach (var at in ends) Assert.That(Mathf.Max(Mathf.Abs(at.x), Mathf.Abs(at.z)), Is.InRange(596f, 600f)); var hedge = Object.FindAnyObjectByType<Woods>().Kinds.SelectMany(k => k.Plants).Where(p => Mathf.Max(Mathf.Abs(p.Place.x), Mathf.Abs(p.Place.z)) is > 596 and < 600).Select(p => p.Place).ToArray();
            for (var i = -580f; i < 580; i += 10) foreach (var at in new[] { new Vector3(i, 0, 598), new Vector3(i, 0, -598), new Vector3(598, 0, i), new Vector3(-598, 0, i) }) if (!Water.Covers(new Vector3(at.x, -4, at.z)) && ends.Min(e => Flat(e, at)) > 14) Assert.Less(hedge.Min(h => Flat(h, at)), 9, $"nothing at {at}"); yield return Leave();
        }

        [UnityTest] public IEnumerator Navigator_reads_a_picture_of_the_land()
        {
            yield return Load(); var picture = MapPicture.Active; Assert.IsNotNull(picture); Assert.IsNotNull(picture.Picture); Assert.AreEqual(600, picture.Half);
            var part = picture.Part(new MapProjection { Center = new Vector2(300, -300), MetersPerView = 600 }, 1); Assert.AreEqual(.75f, part.center.x, .001f); Assert.AreEqual(.25f, part.center.y, .001f); Assert.AreEqual(.5f, part.width, .001f);
            var wide = picture.Part(new MapProjection { MetersPerView = 300 }, 2); Assert.AreEqual(.5f, wide.width, .001f); Assert.AreEqual(.25f, wide.height, .001f); yield return Leave();
        }

        [UnityTest] public IEnumerator Pole_falls_when_a_vehicle_touches_it_and_stays_down()
        {
            var pole = Track(new GameObject("Pole")).AddComponent<Knockable>(); var touch = pole.gameObject.AddComponent<BoxCollider>(); touch.isTrigger = true; touch.size = new Vector3(.3f, 7, .3f); touch.center = Vector3.up * 3.5f; var wire = Track(new GameObject("Wire")); pole.Attached = new[] { wire };
            var car = Box("Car", new Vector3(0, 1, -5), Vector3.one * 2).AddComponent<Rigidbody>(); car.useGravity = false; car.linearVelocity = Vector3.forward * 5;
            yield return Until(() => pole.Fallen, 5, "touched"); yield return Seconds(4);
            Assert.Greater(pole.transform.up.z, .9f, "in the direction of the vehicle"); Assert.IsFalse(wire.activeSelf); Assert.IsFalse(pole.enabled); Assert.AreEqual(5, car.linearVelocity.magnitude, .1f, "does not slow anybody");
        }

        [Test] public void Levels_of_a_tree_take_turns_without_a_gap()
        {
            var levels = new[] { new Woods.Level { Distance = 50 }, new Woods.Level { Distance = 150 }, new Woods.Level { Distance = 2600 } }; Vector4 first = Woods.Range(levels, 0), second = Woods.Range(levels, 1), third = Woods.Range(levels, 2);
            Assert.AreEqual(0, first.y); Assert.AreEqual(first.z, second.x); Assert.AreEqual(first.w, second.y); Assert.AreEqual(second.z, third.x); Assert.AreEqual(second.w, third.y); Assert.Less(first.z, first.w); Assert.Less(second.y, second.z);
        }

        [Test] public void Magnified_view_sees_better_trees() { Assert.AreEqual(1, Woods.Closer(60), .001f); Assert.Less(Woods.Closer(20), .4f); }

        [UnityTest] public IEnumerator Simpler_trees_have_their_leaves_where_the_detailed_ones_have_them()
        {
            yield return Load(); var trees = Object.FindAnyObjectByType<Woods>().Kinds.Where(k => k.Levels.Length == 3).ToArray(); Assert.AreEqual(5, trees.Length);
            foreach (var tree in trees) for (var level = 1; level < 3; level++)
            {
                Vector3[] Leaves(Mesh m) { var part = Enumerable.Range(0, m.subMeshCount).First(i => tree.Levels[0].Materials[i].name is "FirTwigs" or "Leaves"); using var data = UnityEditor.MeshUtility.AcquireReadOnlyMeshData(m); using var v = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp); data[0].GetVertices(v); using var t = new Unity.Collections.NativeArray<int>((int)m.GetIndexCount(part), Unity.Collections.Allocator.Temp); data[0].GetIndices(t, part); return t.ToArray().Distinct().Select(i => v[i]).ToArray(); }
                var best = Leaves(tree.Levels[0].Mesh); var simple = Leaves(tree.Levels[level].Mesh); var middle = simple.Where((_, i) => i % 7 == 0).Average(p => best.Min(b => (b - p).magnitude)); Assert.Less(middle, .5f, $"{tree.Name} {level}");
                var (big, small) = (tree.Levels[level].Mesh.bounds.size, tree.Levels[0].Mesh.bounds.size); Assert.That(big.y / small.y, Is.InRange(.9f, 1.15f), tree.Name); Assert.That((big.x + big.z) / (small.x + small.z), Is.InRange(.85f, 1.25f), tree.Name);
            }
            yield return Leave();
        }

        [UnityTest] public IEnumerator Trunks_in_the_woods_stand_where_a_tree_is_drawn()
        {
            yield return Load(); var trunks = GameObject.Find("World").GetComponentsInChildren<CapsuleCollider>(); Assert.Greater(trunks.Length, 200); var drawn = Object.FindAnyObjectByType<Woods>().Kinds.Where(k => k.Name.StartsWith("Fir")).SelectMany(k => k.Plants).Select(p => p.Place).ToArray();
            foreach (var trunk in trunks) { Assert.IsFalse(trunk.GetComponentsInChildren<Renderer>().Any(r => r.enabled)); Assert.IsTrue(drawn.Any(p => (p - trunk.transform.position).sqrMagnitude < .01f), $"{trunk.transform.position}"); } yield return Leave();
        }
    }
}
