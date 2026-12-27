using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Whoever launched the missile and can still tell it where to fly.</summary>
    public interface IMissileGuide
    {
        /// <summary>Null = the target is not seen, the missile keeps its direction.</summary>
        Vector3? GuidePoint { get; }
    }

    /// <summary>Slow guided missile. Without guidance it flies straight on until it hits something or burns out.</summary>
    public sealed class Missile : MonoBehaviour
    {
        const float LifeSeconds = 12, TurnDegPerSec = 25;

        static readonly List<Missile> Flying = new();
        public static IReadOnlyList<Missile> InFlight => Flying;

        Rigidbody _ownBody;
        Shot _shot;
        float _speed, _age;

        public int ShooterId { get; private set; }

        public static Missile Launch(Vector3 position, Vector3 velocity, Rigidbody ownBody, int shooterId, in Shot shot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Missile";
            DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            go.transform.localScale = new Vector3(.18f, .18f, 1.2f);
            var missile = go.AddComponent<Missile>();
            missile._ownBody = ownBody;
            missile._shot = shot;
            missile._speed = velocity.magnitude;
            missile.ShooterId = shooterId;

            var smoke = go.AddComponent<TrailRenderer>();
            smoke.sharedMaterial = Projectile.TracerMaterial;
            smoke.time = 1.2f;
            smoke.startWidth = .25f;
            smoke.endWidth = 1.1f;
            smoke.startColor = new Color(1f, .9f, .75f, .9f);
            smoke.endColor = new Color(.8f, .8f, .8f, 0);
            return missile;
        }

        void OnEnable() => Flying.Add(this);
        void OnDisable() => Flying.Remove(this);

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            if (BattleRegistry.Active.Find(ShooterId) is IMissileGuide { GuidePoint: { } target })
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(target - transform.position), TurnDegPerSec * dt);

            var step = _speed * dt;
            if (Ballistics.Raycast(transform.position, transform.forward, step, _ownBody, out var hit))
            {
                _shot.Distance += hit.distance;
                Ballistics.Report(hit, transform.forward, _shot, ShooterId);
                Flash.Show(hit.point, 1.6f, new Color(1f, .7f, .3f, .9f));
                Remove();
                return;
            }
            transform.position += transform.forward * step;
            _shot.Distance += step;
            _age += dt;
            if (_age > LifeSeconds) Remove();
        }

        public void ShootDown()
        {
            Flash.Show(transform.position, 1.2f, new Color(1f, .9f, .6f, .9f));
            Remove();
        }

        void Remove()
        {
            enabled = false; // out of the list at once, not at the end of the frame
            Destroy(gameObject);
        }
    }
}
