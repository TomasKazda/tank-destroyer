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
            var go = Instantiate(Resources.Load<GameObject>("Missile"));
            go.name = "Missile";
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(velocity));
            var missile = go.AddComponent<Missile>();
            missile._ownBody = ownBody;
            missile._shot = shot;
            missile._speed = velocity.magnitude;
            missile.ShooterId = shooterId;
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
                BattleEvents.Land(hit, transform.forward, AmmoType.Missile);
                Remove();
                return;
            }
            transform.position += transform.forward * step;
            _shot.Distance += step;
            Effects.Instance.MissileSmoke(transform.position - transform.forward * step, transform.position - transform.forward * .5f);
            _age += dt;
            if (_age > LifeSeconds) Remove();
        }

        public void ShootDown()
        {
            BattleEvents.Explode(transform.position, 1.1f);
            Remove();
        }

        void Remove()
        {
            enabled = false; // out of the list at once, not at the end of the frame
            Destroy(gameObject);
        }
    }
}
