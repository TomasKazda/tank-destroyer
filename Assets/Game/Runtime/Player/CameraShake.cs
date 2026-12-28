using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>The driver's view trembles when something explodes near it. The optics stay still, somebody is aiming with them.</summary>
    [RequireComponent(typeof(CrewStation))]
    [DefaultExecutionOrder(1000)] // after the camera has been placed
    public sealed class CameraShake : MonoBehaviour
    {
        const float MostMetres = .22f, MostDegrees = 1.1f;

        CrewStation _station;
        float _strength;

        /// <summary>0 = still, 1 = the most.</summary>
        public float Strength => _strength;

        void Awake() => _station = GetComponent<CrewStation>();

        void OnEnable()
        {
            BattleEvents.Fired += OnFired;
            BattleEvents.Landed += OnLanded;
            BattleEvents.Exploded += OnExploded;
            BattleEvents.Destroyed += OnDestroyed;
        }

        void OnDisable()
        {
            BattleEvents.Fired -= OnFired;
            BattleEvents.Landed -= OnLanded;
            BattleEvents.Exploded -= OnExploded;
            BattleEvents.Destroyed -= OnDestroyed;
        }

        void OnFired(BattleEvents.Shot shot)
        {
            if (shot.Ammo != AmmoType.MachineGun) Shake(shot.Muzzle, .5f, 14);
        }

        void OnLanded(BattleEvents.Hit hit)
        {
            if (hit.Ammo != AmmoType.MachineGun) Shake(hit.Point, .75f, 16);
        }

        void OnExploded(Vector3 at, float size) => Shake(at, .7f, 12 * size);
        void OnDestroyed(EnemyVehicle vehicle, bool exploded) => Shake(vehicle.AimPoint, exploded ? 1 : .6f, exploded ? 60 : 30);

        void Shake(Vector3 at, float strength, float reach) => _strength = Mathf.Max(_strength, strength * Mathf.InverseLerp(reach * 2, reach * .4f, Vector3.Distance(at, transform.position)));

        void LateUpdate()
        {
            if (_strength <= .001f || _station.Role != CrewRole.Driver || Time.timeScale == 0)
            {
                _strength = Time.timeScale == 0 ? _strength : Mathf.Max(0, _strength - Time.deltaTime * 2);
                return;
            }
            _strength *= Mathf.Exp(-Time.deltaTime * 5);
            if (Camera.main is not { } camera || !camera) return;
            float Wave(float seed) => Mathf.PerlinNoise(Time.time * 24, seed) * 2 - 1;
            var view = camera.transform;
            view.position += view.TransformVector(new Vector3(Wave(3), Wave(7), 0)) * (_strength * MostMetres);
            view.rotation *= Quaternion.Euler(Wave(11) * _strength * MostDegrees, Wave(17) * _strength * MostDegrees, Wave(23) * _strength * MostDegrees);
        }
    }
}
