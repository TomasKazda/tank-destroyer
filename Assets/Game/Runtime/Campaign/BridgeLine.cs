using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Line behind the bridge, its forward points to the side that must be protected.</summary>
    public sealed class BridgeLine : MonoBehaviour
    {
        [Tooltip("Half width and half length of the deck in front of the line")] public Vector2 Deck = new(8, 34);

        /// <summary>On the bridge, where a wreck would close the only way.</summary>
        public bool OnDeck(Vector3 place)
        {
            var local = transform.InverseTransformPoint(place);
            return Mathf.Abs(local.x) < Deck.x && local.z < 0 && local.z > -2 * Deck.y;
        }

        public bool Crossed(Vector3 place) => Vector3.Dot(place - transform.position, transform.forward) > 0;
    }
}
