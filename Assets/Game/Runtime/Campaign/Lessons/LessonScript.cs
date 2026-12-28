using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace TankDestroyer.Game
{
    /// <summary>The steps of one lesson and what stands on the map for them.</summary>
    public abstract class LessonScript : IDisposable
    {
        readonly List<GameObject> _things = new();

        protected LessonDirector Director { get; private set; }
        protected VehicleHealth Player { get; private set; }
        protected CrewStation Station { get; private set; }
        protected TankChassis Tank { get; private set; }
        protected TankTurret Turret { get; private set; }
        protected Vector3[] Places => Director.Lesson.Places;

        /// <summary>Marked on the screen and on the map.</summary>
        public Vector3? Goal { get; protected set; }

        public static LessonScript For(LessonKind kind) => kind switch
        {
            LessonKind.Drive => new DriveLesson(), LessonKind.Shoot => new ShootLesson(), LessonKind.Scout => new ScoutLesson(), _ => new UnderFireLesson()
        };

        public void Prepare(LessonDirector director, VehicleHealth player)
        {
            Director = director;
            Player = player;
            Station = player.GetComponent<CrewStation>();
            Tank = player.GetComponent<TankChassis>();
            Turret = player.GetComponent<TankTurret>();
            BattleRegistry.Active.TargetHit += OnHit;
            Set();
        }

        /// <summary>Before the first step.</summary>
        protected virtual void Set() { }
        public abstract IReadOnlyList<LessonStep> Steps();
        public virtual void Tick(float dt) { }
        /// <summary>Somebody's shell or bullet has hit a target.</summary>
        protected virtual void OnHit(IBattleTarget target, HitReport hit) { }

        public void Dispose()
        {
            if (BattleRegistry.Exists) BattleRegistry.Active.TargetHit -= OnHit;
        }

        protected static LessonStep Step(string key, Func<bool> done, Action begin = null, HintSpot spot = HintSpot.None) => new() { Key = key, Done = done, Begin = begin, Spot = spot };

        protected float DistanceTo(Vector3 place) => Vector3.ProjectOnPlane(place - Player.transform.position, Vector3.up).magnitude;
        protected bool Near(Vector3 place, float metres) => DistanceTo(place) < metres;

        /// <summary>On the ground, or on the bridge.</summary>
        protected static Vector3 Ground(Vector3 place) =>
            Physics.Raycast(place + Vector3.up * 100, Vector3.down, out var hit, 300, ~LayerMask.GetMask("Enemy"), QueryTriggerInteraction.Ignore) ? hit.point : place;

        protected T Keep<T>(T thing) where T : Component
        {
            thing.transform.SetParent(Director.transform, true);
            _things.Add(thing.gameObject);
            return thing;
        }

        /// <summary>What belonged to the last step goes away.</summary>
        protected void Clear()
        {
            foreach (var thing in _things)
                if (thing) Object.Destroy(thing);
            _things.Clear();
        }

        /// <summary>An enemy that only stands there, or drives along its path, until the lesson wakes it up.</summary>
        protected EnemyVehicle Dummy(string name, Vector3 place, float yaw, params Vector3[] path)
        {
            var enemy = Keep(Object.Instantiate(Director.Prefab(name), Ground(place) + Vector3.up * .3f, Quaternion.Euler(0, yaw, 0)).GetComponent<EnemyVehicle>());
            enemy.Passive = true;
            enemy.Path = path;
            return enemy;
        }

        /// <summary>Two posts with a banner, wide enough for the tank.</summary>
        protected void Gate(Vector3 place, Vector3 comingFrom)
        {
            var way = Vector3.ProjectOnPlane(place - comingFrom, Vector3.up);
            Keep(Object.Instantiate(Director.Prefab("LessonGate"), Ground(place), Quaternion.LookRotation(way)).transform);
        }
    }
}
