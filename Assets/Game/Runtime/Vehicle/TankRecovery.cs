using System.Collections.Generic;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Puts an overturned or fallen tank back where it last stood safely, so the player is never stuck.</summary>
    [RequireComponent(typeof(TankChassis), typeof(CrewStation))]
    public sealed class TankRecovery : MonoBehaviour
    {
        const float RememberEvery = 1, OverturnedSeconds = 4, FallDepth = 30, DropHeight = .3f;
        const int Remembered = 4; // the oldest place is used, the newest may already be the brink

        readonly Queue<Pose> _safe = new();
        TankChassis _chassis;
        CrewStation _station;
        Rigidbody _body;
        float _rememberIn, _overturnedFor;

        void Awake()
        {
            _chassis = GetComponent<TankChassis>();
            _station = GetComponent<CrewStation>();
            _body = GetComponent<Rigidbody>();
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            var upright = transform.up.y;
            _rememberIn -= dt;
            if (_rememberIn <= 0 && upright > .85f && _chassis.GroundedWheels >= 12)
            {
                _rememberIn = RememberEvery;
                _safe.Enqueue(new Pose(_body.position, Quaternion.Euler(0, _body.rotation.eulerAngles.y, 0)));
                if (_safe.Count > Remembered) _safe.Dequeue();
            }

            _overturnedFor = upright < .3f ? _overturnedFor + dt : 0;
            if (_safe.Count == 0) return;
            var place = _safe.Peek();
            if (_overturnedFor < OverturnedSeconds && _body.position.y > place.position.y - FallDepth) return;

            _body.position = place.position + Vector3.up * DropHeight;
            _body.rotation = place.rotation;
            _body.linearVelocity = _body.angularVelocity = Vector3.zero;
            _overturnedFor = 0;
            _station.Orders.ClearLastDirection();
            _station.Announce("recovery.done");
        }
    }
}
