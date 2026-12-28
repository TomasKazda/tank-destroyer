using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>One rigid body on 14 ray springs, pushed by a separate force on each track.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(TankSockets))]
    public sealed class TankChassis : MonoBehaviour
    {
        const float WheelRadius = .35f, RayHeight = .5f, StaticSag = .12f, BumpTravel = .3f;

        public VehicleSpec Spec;
        public DriveInput Input;
        public bool ElectricDrive;
        [Tooltip("Stronger engine of a higher vehicle level")] public float EngineBoost = 1;
        [Tooltip("1 = undamaged, 0 = does not work")] public float PowerFactor = 1, SpeedFactor = 1;

        static readonly System.Collections.Generic.List<TankChassis> Everyone = new();
        public static System.Collections.Generic.IReadOnlyList<TankChassis> All => Everyone;

        void OnEnable() => Everyone.Add(this);
        void OnDisable() => Everyone.Remove(this);

        /// <summary>From the middle to a track and from the first wheel to the last; 0 = a building.</summary>
        public float HalfTrack { get; private set; }
        public float TrackLength { get; private set; }

        EngineModel _engine;
        Rigidbody _body;
        float _trackThickness, _massKg;
        Wheel[] _wheels;
        static readonly RaycastHit[] Hits = new RaycastHit[8];

        struct Wheel
        {
            public Transform Visual;
            public Vector3 RestLocal;
            public bool Left, Grounded;
            public Vector3 Point, Normal;
            public float Load, Spin;
        }

        public EngineModel Engine => _engine ??= new EngineModel(Spec.Engine);
        /// <summary>Neither the engine nor a track is out.</summary>
        public bool CanMove => PowerFactor > 0 && SpeedFactor > 0;
        /// <summary>The engine runs and is able to give power.</summary>
        public bool Powered => Engine.IsOn && PowerFactor > 0;
        public float SpeedKmh { get; private set; }
        public bool Stationary => Mathf.Abs(SpeedKmh) < 1f;
        public int GroundedWheels { get; private set; }

        public float MassKg => _massKg > 0 ? _massKg : Spec.MassKg;
        /// <summary>What the engine and the weight allow at full throttle in the current mode.</summary>
        public float TopSpeedKmh => Spec.MaxSpeedKmh * SpeedShare;
        float SpeedShare => Engine.SpeedLimitFactor * SpeedFactor * Spec.TopSpeedAt(MassKg / EngineBoost) / Spec.MaxSpeedKmh;

        /// <summary>The spec gives the weight the vehicle was designed for, armor changes it.</summary>
        public void SetMass(float kg)
        {
            _massKg = kg;
            GetComponent<Rigidbody>().mass = kg;
        }

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.mass = MassKg;
            _body.centerOfMass = new Vector3(0, .9f, 0);
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _body.collisionDetectionMode = CollisionDetectionMode.Continuous;
            _body.linearDamping = 0;
            _body.angularDamping = .5f;

            var sockets = GetComponent<TankSockets>();
            _trackThickness = sockets.TrackThickness;
            _wheels = new Wheel[sockets.WheelsLeft.Length + sockets.WheelsRight.Length];
            for (var i = 0; i < _wheels.Length; i++)
            {
                var left = i < sockets.WheelsLeft.Length;
                var visual = left ? sockets.WheelsLeft[i] : sockets.WheelsRight[i - sockets.WheelsLeft.Length];
                var rest = transform.InverseTransformPoint(visual.position) - Vector3.up * _trackThickness;
                _wheels[i] = new Wheel { Visual = visual, Left = left, RestLocal = rest };
                HalfTrack = Mathf.Max(HalfTrack, Mathf.Abs(rest.x));
                TrackLength = Mathf.Max(TrackLength, 2 * Mathf.Abs(rest.z));
            }
        }

        void FixedUpdate()
        {
            var dt = Time.fixedDeltaTime;
            var load = Mathf.Clamp01(Mathf.Abs(Input.Throttle) + Mathf.Abs(Input.Steer));
            Engine.Tick(dt, load);

            SpeedKmh = Vector3.Dot(_body.linearVelocity, transform.forward) * 3.6f;
            if (_wheels.Length == 0) return; // a building
            Suspend();

            var unsupported = 1 - (float)GroundedWheels / _wheels.Length;
            var extraGravity = Physics.gravity * ((Spec.FallGravity - 1) * unsupported);
            _body.AddForce(extraGravity, ForceMode.Acceleration);
            if (GroundedWheels > 0) Drive((Physics.gravity + extraGravity) * MassKg);
        }

        void Suspend()
        {
            GroundedWheels = 0;
            var up = transform.up;
            var spring = MassKg * 9.81f / _wheels.Length / StaticSag;
            var damper = 1.5f * Mathf.Sqrt(spring * MassKg / _wheels.Length);
            var restLength = RayHeight + WheelRadius + StaticSag;

            for (var i = 0; i < _wheels.Length; i++)
            {
                ref var wheel = ref _wheels[i];
                var origin = transform.TransformPoint(wheel.RestLocal) + up * RayHeight;
                wheel.Grounded = CastDown(origin, -up, restLength, out var hit);
                if (!wheel.Grounded) // hangs at the end of its travel
                {
                    wheel.Load = 0;
                    wheel.Visual.position = transform.TransformPoint(wheel.RestLocal) - up * (StaticSag - _trackThickness);
                    continue;
                }

                GroundedWheels++;
                var compression = restLength - hit.distance;
                var force = compression * spring + Mathf.Max(0, compression - BumpTravel) * spring * 4
                            - Vector3.Dot(_body.GetPointVelocity(hit.point), up) * damper;
                wheel.Load = Mathf.Max(0, force);
                wheel.Point = hit.point;
                wheel.Normal = hit.normal;
                _body.AddForceAtPosition(up * wheel.Load, origin);
                wheel.Visual.position = hit.point + up * (WheelRadius + _trackThickness);
            }
        }

        /// <summary>
        /// The tracks can push only as hard as the weight on them allows. Not slipping sideways comes first,
        /// driving and braking get the rest, and what is left keeps a tank nobody is driving from rolling downhill.
        /// </summary>
        void Drive(Vector3 gravity)
        {
            var yaw = Vector3.Dot(_body.angularVelocity, transform.up) * Mathf.Rad2Deg;
            var tracksWork = SpeedFactor > 0;
            var power = tracksWork ? Engine.PowerFactor * PowerFactor * EngineBoost : 0;
            var (left, right) = TrackForces.Compute(Input, SpeedKmh, yaw, Spec, power, SpeedShare);
            if (ElectricDrive && !Powered && tracksWork)
            {
                var turn = TrackForces.SteerPerTrack(Mathf.Clamp(Input.Steer, -1, 1) * Spec.ElectricPivotDegPerSec, yaw, Spec);
                var along = (left + right) / 2; // the brakes work without the engine
                left = along + turn;
                right = along - turn;
            }

            var normal = Vector3.zero;
            var contact = Vector3.zero;
            var totalLoad = 0f;
            foreach (var wheel in _wheels)
            {
                if (!wheel.Grounded) continue;
                normal += wheel.Normal;
                contact += wheel.Point;
                totalLoad += wheel.Load;
            }
            normal.Normalize();
            contact /= GroundedWheels;
            var forward = Vector3.ProjectOnPlane(transform.forward, normal).normalized;
            var side = Vector3.Cross(normal, forward);

            var pull = gravity + transform.up * totalLoad; // what moves the hull if the tracks do nothing
            var fullGrip = totalLoad * Spec.TrackGrip;
            var sideForce = Mathf.Clamp(-Vector3.Dot(_body.linearVelocity, side) * MassKg * 6 - Vector3.Dot(pull, side), -fullGrip, fullGrip);
            var alongGrip = Mathf.Sqrt(Mathf.Max(0, fullGrip * fullGrip - sideForce * sideForce));

            var spareGrip = alongGrip;
            foreach (var wheel in _wheels)
            {
                if (!wheel.Grounded || totalLoad <= 0) continue;
                var grip = alongGrip * wheel.Load / totalLoad;
                var push = Mathf.Clamp((wheel.Left ? left : right) * 2 / _wheels.Length, -grip, grip);
                spareGrip -= Mathf.Abs(push);
                _body.AddForceAtPosition(forward * push, wheel.Point);
            }

            var hold = side * sideForce;
            var driven = power > 0 && Mathf.Abs(Input.Throttle) > .01f && !Input.Brake;
            if (!driven)
            {
                var limit = Mathf.Min(Spec.BrakeForceN, Mathf.Max(0, spareGrip));
                var counter = -Vector3.Dot(pull, forward);
                if (Stationary) counter -= Vector3.Dot(_body.linearVelocity, forward) * MassKg * 6;
                hold += forward * Mathf.Clamp(counter, -limit, limit);
            }
            _body.AddForceAtPosition(hold, contact);
        }

        /// <summary>How fast the track of one side runs, in m/s.</summary>
        public float TrackSpeed(bool left) =>
            SpeedKmh / 3.6f + Vector3.Dot(_body.angularVelocity, transform.up) * (left ? 1.5f : -1.5f);

        void LateUpdate()
        {
            for (var i = 0; i < _wheels.Length; i++)
            {
                ref var wheel = ref _wheels[i];
                var speed = TrackSpeed(wheel.Left);
                wheel.Spin = Mathf.Repeat(wheel.Spin + speed * Time.deltaTime / WheelRadius * Mathf.Rad2Deg, 360);
                wheel.Visual.localRotation = Quaternion.Euler(wheel.Spin, 0, 0);
            }
        }

        bool CastDown(Vector3 origin, Vector3 direction, float length, out RaycastHit best)
        {
            best = default;
            var found = false;
            var count = Physics.RaycastNonAlloc(origin, direction, Hits, length, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (Hits[i].rigidbody == _body || found && Hits[i].distance >= best.distance) continue;
                best = Hits[i];
                found = true;
            }
            return found;
        }
    }
}
