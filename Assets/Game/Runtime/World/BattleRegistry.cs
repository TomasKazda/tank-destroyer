using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    public interface IBattleTarget
    {
        int Id { get; }
        TargetKind Kind { get; }
        /// <summary>Whether machine gun fire from there does anything.</summary>
        bool MachineGunHurts(Vector3 from, float penetrationMm);
        Visibility Visibility { get; }
        Vector3 AimPoint { get; }
        Vector3 Velocity { get; }
        bool AimingAtPlayer { get; }
        bool Alive { get; }
        TargetCondition Condition { get; }
    }

    /// <summary>Everyone who can be spotted, marked and shot at. Created by whoever needs it first.</summary>
    public sealed class BattleRegistry : MonoBehaviour
    {
        static BattleRegistry _active;
        static int _lastId;

        readonly List<IBattleTarget> _targets = new();

        public static BattleRegistry Active => _active ? _active : _active = new GameObject("BattleRegistry").AddComponent<BattleRegistry>();
        /// <summary>Without creating one, for objects that are just being destroyed.</summary>
        public static bool Exists => _active;
        public static int NewId() => ++_lastId;

        public IReadOnlyList<IBattleTarget> Targets => _targets;
        public TankCrew Player { get; set; }
        /// <summary>Knocked out vehicles that stand in the way.</summary>
        public List<Transform> Wrecks { get; } = new();
        public event Action<int> Removed;
        public event Action<IBattleTarget, HitReport> TargetHit;
        public event Action<IBattleTarget> TargetKnockedOut;

        /// <summary>There were enemies and all of them are out.</summary>
        public bool Won => Wrecks.Exists(wreck => wreck) && !_targets.Exists(target => target is EnemyVehicle);

        public void ReportHit(IBattleTarget target, HitReport hit) => TargetHit?.Invoke(target, hit);
        public void ReportKnockOut(IBattleTarget target)
        {
            Wrecks.RemoveAll(old => !old);
            if (target is Component wreck) Wrecks.Add(wreck.transform);
            TargetKnockedOut?.Invoke(target);
        }

        public void Register(IBattleTarget target)
        {
            if (!_targets.Contains(target)) _targets.Add(target);
        }

        public void Unregister(IBattleTarget target)
        {
            if (_targets.Remove(target)) Removed?.Invoke(target.Id);
        }

        public IBattleTarget Find(int id)
        {
            foreach (var target in _targets)
                if (target.Id == id) return target;
            return null;
        }

        /// <summary>Nothing but the target itself stands on the line.</summary>
        public static bool ClearLine(Vector3 from, Vector3 to, IBattleTarget target, Rigidbody ownBody)
        {
            var way = to - from;
            return !Ballistics.Raycast(from, way.normalized, way.magnitude, ownBody, out var hit)
                   || hit.collider.GetComponentInParent<IBattleTarget>() == target;
        }
    }
}
