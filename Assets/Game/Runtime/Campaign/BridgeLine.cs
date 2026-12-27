using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Line behind the bridge, its forward points to the side that must be protected.</summary>
    public sealed class BridgeLine : MonoBehaviour
    {
        public bool Crossed(Vector3 place) => Vector3.Dot(place - transform.position, transform.forward) > 0;
    }
}
