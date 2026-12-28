using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Practice target: may drive a circuit, aim at the player or fire blanks.</summary>
    public sealed class RangeTarget : MonoBehaviour, IBattleTarget, IHittable
    {
        const float ShotInterval = 4, TurnDegPerSec = 90;

        public bool Aims, Shoots, Hidden;
        public int HitPoints = 1;
        public float SpeedKmh, RespawnSeconds;
        [SerializeField] TargetKind _kind = TargetKind.Tank;
        [Tooltip("Closed circuit, height is ignored")] public Vector3[] Path;
        public Vector3 AimOffset;

        Rigidbody _body;
        int _hitsLeft, _nextPoint;
        float _nextShotIn = 1, _respawnIn, _shotAt = float.NegativeInfinity;

        public int Id { get; private set; }
        public Vector3 AimPoint => transform.position + AimOffset;
        public Vector3 Velocity { get; private set; }
        public bool AimingAtPlayer => Alive && Aims;
        public bool Alive { get; private set; } = true;
        public TargetCondition Condition => TargetCondition.OfBuilding(1 - _hitsLeft / (float)Mathf.Max(1, HitPoints));
        public bool MachineGunHurts(Vector3 from, float penetrationMm) => true;
        public Visibility Visibility => new() { EngineOn = true, Mode = DriveMode.Normal, SpeedKmh = 10, Hidden = Hidden, SecondsSinceShot = Time.time - _shotAt };
        public int CannonHits { get; private set; }
        public int MachineGunHits { get; private set; }
        public Shot LastShot { get; private set; }
        public TargetKind Kind { get => _kind; set => _kind = value; }

        void Awake()
        {
            Id = BattleRegistry.NewId();
            foreach (var part in GetComponentsInChildren<Transform>()) part.gameObject.layer = LayerMask.NameToLayer("Enemy");
            _body = gameObject.AddComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
        }

        void Start() => _hitsLeft = HitPoints;
        void OnEnable() { if (Alive) BattleRegistry.Active.Register(this); }
        void OnDisable() { if (BattleRegistry.Exists) BattleRegistry.Active.Unregister(this); }

        public void OnHit(in HitInfo hit)
        {
            if (!Alive) return;
            LastShot = hit.Shot;
            if (hit.MachineGun)
            {
                MachineGunHits++;
                return;
            }
            CannonHits++;
            if (--_hitsLeft > 0) return;
            SetAlive(false);
            _respawnIn = RespawnSeconds;
        }

        void SetAlive(bool alive)
        {
            Alive = alive;
            Velocity = Vector3.zero;
            if (alive) BattleRegistry.Active.Register(this);
            else BattleRegistry.Active.Unregister(this);

            var burnt = new MaterialPropertyBlock();
            burnt.SetColor("_BaseColor", new Color(.05f, .05f, .05f));
            foreach (var part in GetComponentsInChildren<Renderer>()) part.SetPropertyBlock(alive ? null : burnt);
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            if (!Alive)
            {
                if (RespawnSeconds <= 0 || (_respawnIn -= dt) > 0) return;
                _hitsLeft = HitPoints;
                SetAlive(true);
            }
            Drive(dt);
            if (Shoots) Shoot(dt);
        }

        void Drive(float dt)
        {
            if (Path == null || Path.Length == 0 || SpeedKmh <= 0) return;
            var way = Vector3.ProjectOnPlane(Path[_nextPoint] - _body.position, Vector3.up);
            if (way.magnitude < .5f)
            {
                _nextPoint = (_nextPoint + 1) % Path.Length;
                return;
            }
            Velocity = way.normalized * (SpeedKmh / 3.6f);
            _body.MovePosition(_body.position + Velocity * dt);
            _body.MoveRotation(Quaternion.RotateTowards(_body.rotation, Quaternion.LookRotation(way), TurnDegPerSec * dt));
        }

        void Shoot(float dt)
        {
            _nextShotIn -= dt;
            var player = BattleRegistry.Active.Player;
            if (_nextShotIn > 0 || !player) return;
            if (!player.CanBeSeenFrom(AimPoint, _body)) return;
            _nextShotIn = ShotInterval;
            _shotAt = Time.time;
            player.ReportIncomingShot(Id, AimPoint);
        }
    }
}
