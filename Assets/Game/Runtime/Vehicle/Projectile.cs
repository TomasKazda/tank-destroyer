using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>A shell in flight. Checks the whole path of each step, so it cannot skip through a thin wall.</summary>
    public sealed class Projectile : MonoBehaviour
    {
        const float LifeSeconds = 5;

        static Material _tracer;
        public static Material TracerMaterial => _tracer ? _tracer : _tracer = new Material(Shader.Find("Sprites/Default"));

        static readonly System.Collections.Generic.List<Projectile> Flying = new();

        public static bool InFlight(int shooterId) => Flying.Exists(shell => shell._shooterId == shooterId);

        void OnEnable() => Flying.Add(this);
        void OnDisable() => Flying.Remove(this);

        Rigidbody _ownBody;
        Vector3 _velocity;
        Shot _shot;
        int _shooterId;
        float _age;

        public static void Launch(Vector3 position, Vector3 velocity, Rigidbody ownBody, int shooterId, in Shot shot)
        {
            var go = new GameObject("Shell");
            go.transform.position = position;
            var shell = go.AddComponent<Projectile>();
            shell._velocity = velocity;
            shell._ownBody = ownBody;
            shell._shooterId = shooterId;
            shell._shot = shot;

            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = TracerMaterial;
            trail.time = .06f;
            trail.startWidth = .14f;
            trail.endWidth = .02f;
            trail.startColor = new Color(1f, .82f, .5f);
            trail.endColor = new Color(1f, .5f, .2f, 0);
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            var step = _velocity * dt + Physics.gravity * (.5f * dt * dt);
            var direction = step.normalized;
            if (Ballistics.Raycast(transform.position, direction, step.magnitude, _ownBody, out var hit))
            {
                _shot.Distance += hit.distance;
                Ballistics.Report(hit, direction, _shot, _shooterId);
                Flash.Show(hit.point, _shot.Ammo == AmmoType.HighExplosive ? 1.8f : .7f, new Color(1f, .8f, .45f, .9f));
                enabled = false; // out of the list at once
                Destroy(gameObject);
                return;
            }
            transform.position += step;
            _shot.Distance += step.magnitude;
            _velocity += Physics.gravity * dt;
            _age += dt;
            if (_age > LifeSeconds) Destroy(gameObject);
        }
    }
}
