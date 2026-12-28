using System.Collections;
using NUnit.Framework;
using TankDestroyer.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class GrassFieldTests : PlayTest
    {
        static readonly GrassField.Detail[] Levels = { new() { Distance = 18, Share = 1 }, new() { Distance = 45, Share = 1 }, new() { Distance = 100, Share = .5f } };

        [Test] public void Far_grass_is_simpler_and_thinner()
        {
            Assert.AreEqual(0, GrassField.LevelAt(10, 60, Levels)); Assert.AreEqual(1, GrassField.LevelAt(30, 60, Levels));
            Assert.AreEqual(2, GrassField.LevelAt(90, 60, Levels)); Assert.AreEqual(-1, GrassField.LevelAt(110, 60, Levels));
        }

        [Test] public void Magnified_view_sees_grass_further() => Assert.AreEqual(1, GrassField.LevelAt(90, 20, Levels));

        [UnityTest] public IEnumerator One_tuft_grows_on_every_marked_spot()
        {
            var data = new TerrainData { heightmapResolution = 33, size = new Vector3(40, 10, 40) };
            var heights = new float[33, 33]; for (var i = 0; i < 33; i++) for (var j = 0; j < 33; j++) heights[i, j] = .5f;
            data.SetHeights(0, 0, heights); data.SetDetailResolution(64, 32); data.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            var tuft = Box("Tuft", Vector3.down * 50, Vector3.one);
            data.detailPrototypes = new[] { new DetailPrototype { prototype = tuft, usePrototypeMesh = true, useInstancing = true, renderMode = DetailRenderMode.VertexLit } };
            var layer = new int[64, 64]; layer[10, 20] = layer[40, 5] = layer[63, 63] = 1; data.SetDetailLayer(0, 0, 0, layer);
            var field = Track(Terrain.CreateTerrainGameObject(data)).AddComponent<GrassField>();
            var mesh = tuft.GetComponent<MeshFilter>().sharedMesh;
            field.Levels = new[] { new GrassField.Detail { Distance = 100, Share = 1, Meshes = new[] { mesh } } }; field.Material = tuft.GetComponent<Renderer>().sharedMaterial;
            yield return null; yield return null;
            Assert.AreEqual(3, System.Linq.Enumerable.Count(field.Places));
            foreach (var place in field.Places) Assert.AreEqual(5, place.y, .05f);
        }
    }
}
