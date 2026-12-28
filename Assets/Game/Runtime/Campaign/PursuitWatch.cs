using System;
using System.Linq;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Leads the target of the pursuit: three legs along the roads, a halt with its escort after each of the first two.</summary>
    [RequireComponent(typeof(EnemyVehicle))]
    public sealed class PursuitWatch : MonoBehaviour
    {
        public const float HaltSeconds = 40;
        const float Reached = 10, AfterHitSeconds = 6, StuckSeconds = 60, StuckMetres = 5;

        EnemyVehicle _target;
        Vector3[] _path;
        int[] _halts;
        float _best, _idle;

        /// <summary>1 to 3.</summary>
        public int Leg { get; private set; } = 1;
        public int Legs => _halts.Length + 1;
        /// <summary>What is left of the halt; 0 = on the way.</summary>
        public float HaltLeft { get; private set; }
        public bool Escaped { get; private set; }
        /// <summary>It should drive but gets nowhere, nobody will come for it.</summary>
        public bool Stuck => _idle > StuckSeconds;
        /// <summary>The road of this leg, for the map. Never tells where on it the target is.</summary>
        public ArraySegment<Vector3> Road => new(_path, From, To - From + 1);
        int From => Leg == 1 ? 0 : _halts[Leg - 2];
        int To => Leg == Legs ? _path.Length - 1 : _halts[Leg - 1];
        public event Action<string> Said;

        public void Begin(EnemyVehicle target, int[] halts)
        {
            _target = target;
            _path = target.Path;
            _halts = halts;
            Send();
        }

        void Send()
        {
            _target.Path = Road.ToArray();
            _target.Halted = false;
            _best = float.PositiveInfinity;
            _idle = 0;
        }

        void OnEnable() => GetComponent<VehicleHealth>().WasHit += OnHit;
        void OnDisable() => GetComponent<VehicleHealth>().WasHit -= OnHit;
        void OnHit(HitReport hit) => HaltLeft = Mathf.Min(HaltLeft, AfterHitSeconds);

        void FixedUpdate()
        {
            if (_target == null || !_target.Alive || Escaped) return;
            if (HaltLeft > 0)
            {
                HaltLeft -= Time.fixedDeltaTime;
                if (HaltLeft > 0) return;
                HaltLeft = 0;
                Leg++;
                Send();
                Said?.Invoke(Leg == Legs ? "pursuit.last_leg" : "pursuit.leaves");
                return;
            }
            var left = Vector3.ProjectOnPlane(_path[To] - transform.position, Vector3.up).magnitude;
            _idle = left < _best - StuckMetres ? 0 : _idle + Time.fixedDeltaTime;
            if (_idle == 0) _best = left;
            if (left > Reached) return;
            if (Leg == Legs)
            {
                Escaped = true;
                return;
            }
            _target.Halted = true;
            HaltLeft = HaltSeconds;
            Said?.Invoke("pursuit.halts");
        }
    }
}
