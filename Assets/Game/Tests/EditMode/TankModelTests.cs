using System.Linq;
using NUnit.Framework;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class TankModelTests
    {
        GameObject _tank;
        Transform[] _parts;

        [SetUp] public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/TankDetailed.prefab");
            Assert.IsNotNull(prefab, "TankDetailed.prefab is missing");
            _tank = Object.Instantiate(prefab); _parts = _tank.GetComponentsInChildren<Transform>(true);
        }

        [TearDown] public void TearDown() => Object.DestroyImmediate(_tank);

        Transform Part(string name) => _parts.FirstOrDefault(p => p.name == name);

        Bounds Box(params string[] names)
        {
            var boxes = names.Select(n => Part(n).GetComponent<Renderer>().bounds).ToArray(); var all = boxes[0];
            foreach (var b in boxes) all.Encapsulate(b);
            return all;
        }

        [Test] public void Detailed_prefab_has_all_named_parts()
        {
            var names = new[] { "Hull", "Turret", "Gun", "Muzzle", "CoaxMuzzle", "Periscope", "CameraTarget", "Sprocket_L", "Sprocket_R", "Idler_L", "Idler_R", "Track_L", "Track_R",
                    "Armor_HullFront", "Armor_HullLeft", "Armor_HullRight", "Armor_HullRear", "Armor_HullTop", "Armor_TurretFront", "Armor_TurretSides", "Armor_TurretRear", "APS_L", "APS_R", "Slat_Turret", "ERA_01" }
                .Concat(Enumerable.Range(1, 7).SelectMany(i => new[] { $"Wheel_L_{i:00}", $"Wheel_R_{i:00}" }));
            CollectionAssert.IsEmpty(names.Where(n => !Part(n)));
        }

        [Test] public void Size_matches_contract()
        {
            var hull = Box("Hull", "Armor_HullFront", "Armor_HullLeft", "Armor_HullRight", "Armor_HullRear");
            Assert.AreEqual(7, hull.size.z, .14f); Assert.AreEqual(3.6f, hull.size.x, .072f);
            Assert.Greater(Part("Muzzle").position.z, hull.max.z);
        }

        [Test] public void Left_side_is_left() { Assert.Less(Part("Wheel_L_01").position.x, 0); Assert.Greater(Part("Wheel_L_01").position.z, 0); Assert.Less(Part("Armor_HullLeft").GetComponent<Renderer>().bounds.center.x, 0); }

        [Test] public void All_sockets_are_assigned()
        {
            var s = _tank.GetComponent<TankSockets>();
            foreach (var t in new[] { s.Turret, s.Gun, s.Muzzle, s.CoaxMuzzle, s.Periscope, s.CameraTarget }.Concat(s.WheelsLeft).Concat(s.WheelsRight)) Assert.IsTrue(t);
            Assert.AreEqual(7, s.WheelsLeft.Length); Assert.AreEqual(7, s.WheelsRight.Length);
            Assert.Less(Vector3.Angle(s.Gun.forward, _tank.transform.forward), .01f); Assert.Less(Vector3.Angle(s.Turret.up, Vector3.up), .01f);
        }

        [Test] public void Tracks_touch_the_ground()
        {
            var tracks = _tank.GetComponentsInChildren<TankTrack>(); Assert.AreEqual(2, tracks.Length);
            var wheel = Part("Wheel_L_04"); Assert.AreEqual(.35f + _tank.GetComponent<TankSockets>().TrackThickness, wheel.position.y, .005f);
        }

        [Test] public void Hiding_ERA_and_slats_leaves_no_errors()
        {
            foreach (var p in _parts.Where(p => p.name.StartsWith("ERA_") || p.name.StartsWith("Slat_") || p.name.StartsWith("APS_"))) p.gameObject.SetActive(false);
            Assert.IsTrue(Part("Muzzle").gameObject.activeInHierarchy); UnityEngine.TestTools.LogAssert.NoUnexpectedReceived();
        }

        [Test] public void Has_three_lods()
        {
            var lods = _tank.GetComponent<LODGroup>().GetLODs(); Assert.AreEqual(3, lods.Length);
            var tris = lods.Select(l => l.renderers.Sum(r => (int)r.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3)).ToArray();
            Assert.Greater(tris[0], tris[1]); Assert.Greater(tris[1], tris[2]); Assert.Less(tris[2], 8000);
        }

        [Test] public void Every_renderer_has_the_painted_material() =>
            CollectionAssert.IsEmpty(_tank.GetComponentsInChildren<Renderer>(true).Where(r => r.sharedMaterials.Any(m => !m || !m.name.StartsWith("Tank"))).Select(r => r.name));
    }
}
