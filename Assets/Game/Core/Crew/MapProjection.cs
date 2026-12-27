using UnityEngine;

namespace TankDestroyer.Core
{
    /// <summary>North-up map. View coordinates run from 0,0 bottom left to 1,1 top right.</summary>
    public struct MapProjection
    {
        /// <summary>World x and z in the middle of the view.</summary>
        public Vector2 Center;
        /// <summary>Height of the view in metres.</summary>
        public float MetersPerView;

        public Vector2 WorldToView(Vector3 world, float aspect) => new(
            .5f + (world.x - Center.x) / (MetersPerView * aspect),
            .5f + (world.z - Center.y) / MetersPerView);

        public Vector3 ViewToWorld(Vector2 view01, float aspect) => new(
            Center.x + (view01.x - .5f) * MetersPerView * aspect, 0,
            Center.y + (view01.y - .5f) * MetersPerView);
    }
}
