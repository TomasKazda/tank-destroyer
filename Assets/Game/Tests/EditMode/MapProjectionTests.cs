using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class MapProjectionTests
    {
        readonly MapProjection _map = new() { Center = new Vector2(40, -25), MetersPerView = 300 };

        [Test] public void There_and_back([Values(16f / 9, 21f / 9)] float aspect)
        {
            var world = new Vector3(133.3f, 0, -87.7f);
            Assert.Less(Vector3.Distance(world, _map.ViewToWorld(_map.WorldToView(world, aspect), aspect)), .01f);
        }

        [Test] public void Centre_and_edges()
        {
            Assert.AreEqual(new Vector2(.5f, .5f), _map.WorldToView(new Vector3(40, 9, -25), 2));
            Assert.Less(Vector3.Distance(new Vector3(340, 0, 125), _map.ViewToWorld(Vector2.one, 2)), .01f);
        }
    }
}
