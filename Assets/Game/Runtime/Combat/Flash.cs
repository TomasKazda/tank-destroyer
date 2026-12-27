using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Provisional burst of light where something hit or blew up. Real effects come in stage 7.</summary>
    public sealed class Flash : MonoBehaviour
    {
        const float Seconds = .25f;

        static readonly int BaseColor = Shader.PropertyToID("_Color");
        Renderer _renderer;
        MaterialPropertyBlock _tint;
        Color _color;
        float _radius, _age;

        public static void Show(Vector3 at, float radius, Color color)
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Flash";
            DestroyImmediate(ball.GetComponent<Collider>()); // must not stop the next shell
            ball.transform.position = at;
            ball.transform.localScale = Vector3.zero;
            var flash = ball.AddComponent<Flash>();
            flash._renderer = ball.GetComponent<Renderer>();
            flash._renderer.sharedMaterial = Projectile.TracerMaterial;
            flash._renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            flash._tint = new MaterialPropertyBlock();
            flash._color = color;
            flash._radius = radius;
        }

        void Update()
        {
            _age += Time.deltaTime;
            var t = _age / Seconds;
            if (t >= 1)
            {
                Destroy(gameObject);
                return;
            }
            transform.localScale = Vector3.one * (2 * _radius * Mathf.Sqrt(t));
            _tint.SetColor(BaseColor, new Color(_color.r, _color.g, _color.b, _color.a * (1 - t)));
            _renderer.SetPropertyBlock(_tint);
        }
    }
}
