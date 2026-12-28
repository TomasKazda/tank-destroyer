using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TankDestroyer.Game
{
    /// <summary>The land from above, drawn once in the editor. Without it the map uses a live camera.</summary>
    public sealed class MapPicture : MonoBehaviour
    {
        public static MapPicture Active { get; private set; }

        public Texture2D Picture;
        [Tooltip("Metres from the middle to the edge of the picture")] public float Half = 600;

        void OnEnable() => Active = this;
        void OnDisable() => Active = Active == this ? null : Active;

        /// <summary>The part of the picture seen in the view, in shares of the picture.</summary>
        public Rect Part(in MapProjection projection, float aspect)
        {
            var size = new Vector2(projection.MetersPerView * aspect, projection.MetersPerView) / (2 * Half);
            var middle = projection.Center / (2 * Half) + Vector2.one * .5f;
            return new Rect(middle - size / 2, size);
        }

        public void Show(RawImage image, in MapProjection projection, float aspect)
        {
            image.texture = Picture;
            image.uvRect = Part(projection, aspect);
        }
    }
}
