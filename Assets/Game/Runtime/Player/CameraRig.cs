using System;
using TankDestroyer.Core;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using UnityEngine;
using UnityEngine.Rendering;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Three views: behind the tank, gun sight, periscope. Both optics look exactly where the player
    /// points them; the gun then catches up with the sight.
    /// </summary>
    [DefaultExecutionOrder(-140)]
    public sealed class CameraRig : MonoBehaviour
    {
        const float SightRange = 2000, EmptyAimDistance = 1000, NearLeadDeg = 1.5f;

        [SerializeField] float _orbitSensitivity = .12f, _sightSensitivity = .06f;

        readonly Sight _gunSight = new(), _periscope = new();
        CrewStation _station;
        AutoNavigator _navigator;
        TankTurret _turret;
        TankInput _input;
        TankSockets _sockets;
        Rigidbody _body;
        Renderer[] _renderers;
        CinemachineCamera _chase, _optics;
        CinemachineOrbitalFollow _orbit;

        /// <summary>World direction and magnification of one optical device.</summary>
        sealed class Sight
        {
            public float Yaw, Pitch;
            public Func<int[]> Steps;
            int _step, _favourite = 1;

            public int Magnification => Steps()[Mathf.Min(_step, Steps().Length - 1)];
            public float FieldOfView => Magnifier.FieldOfView(Magnification);

            public void Zoom(int steps)
            {
                _step = Mathf.Clamp(Mathf.Min(_step, Steps().Length - 1) + steps, 0, Steps().Length - 1);
                if (_step > 0) _favourite = _step;
            }

            /// <summary>Between the naked eye and the magnification used last.</summary>
            public void Toggle() => _step = _step > 0 ? 0 : _favourite;

            public Vector3 Direction => Quaternion.Euler(-Pitch, Yaw, 0) * Vector3.forward;

            public void PointAt(Vector3 direction)
            {
                Yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                Pitch = Mathf.Asin(Mathf.Clamp(direction.normalized.y, -1, 1)) * Mathf.Rad2Deg;
            }

            public void Turn(Vector2 look, float sensitivity)
            {
                var scale = sensitivity * FieldOfView / Magnifier.FieldOfView(1);
                Yaw = Mathf.Repeat(Yaw + look.x * scale, 360);
                Pitch = Mathf.Clamp(Pitch + look.y * scale, -30, 40);
            }
        }

        public int Magnification => Current.Magnification;
        public float FieldOfView => InOptics ? Current.FieldOfView : _chase.Lens.FieldOfView;
        /// <summary>What the gun sight's cross rests on.</summary>
        public Vector3 AimPoint { get; private set; }
        /// <summary>Distance under the cross of the active optics; null when it points at nothing.</summary>
        public float? MeasuredDistance { get; private set; }
        public Vector3 SightOrigin => _optics.transform.position;
        public Vector3 SightDirection => Current.Direction;
        /// <summary>Where a place is in the picture of the optics: x and y from 0 to 1, z metres ahead, negative behind.</summary>
        public Vector3 ToView(Vector3 world)
        {
            var local = Quaternion.Inverse(Quaternion.LookRotation(Current.Direction)) * (world - SightOrigin);
            var half = Mathf.Tan(Current.FieldOfView / 2 * Mathf.Deg2Rad) * local.z;
            return new Vector3(.5f + local.x / (2 * half * Screen.width / Screen.height), .5f + local.y / (2 * half), local.z);
        }

        public bool InOptics => _station.Role == CrewRole.Gunner || _station.OnPeriscope;
        Sight Current => _station.Role == CrewRole.Gunner ? _gunSight : _periscope;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _input = GetComponent<TankInput>();
            _navigator = GetComponent<AutoNavigator>();
            _turret = GetComponent<TankTurret>();
            _sockets = GetComponent<TankSockets>();
            _body = GetComponent<Rigidbody>();
            _gunSight.Steps = () => Magnifier.Gunner(_station.Skills.GunnerZoomLevel);
            _periscope.Steps = () => Magnifier.Periscope;
            _renderers = GetComponentsInChildren<Renderer>(true);

            _chase = NewCamera("ChaseCamera", 60);
            _chase.Target.TrackingTarget = _sockets.CameraTarget;
            _orbit = _chase.gameObject.AddComponent<CinemachineOrbitalFollow>();
            _orbit.OrbitStyle = CinemachineOrbitalFollow.OrbitStyles.Sphere;
            _orbit.Radius = 10;
            _orbit.TrackerSettings.BindingMode = BindingMode.LockToTargetWithWorldUp;
            _orbit.TrackerSettings.PositionDamping = new Vector3(.2f, .3f, .2f);
            _orbit.VerticalAxis.Range = new Vector2(-5, 70);
            _orbit.VerticalAxis.Value = 16;
            _chase.gameObject.AddComponent<CinemachineHardLookAt>();
            var walls = _chase.gameObject.AddComponent<CinemachineDeoccluder>();
            walls.IgnoreTag = "Player";
            walls.MinimumDistanceFromTarget = 2.5f;

            _optics = NewCamera("OpticsCamera", Magnifier.FieldOfView(1));
            gameObject.AddComponent<CameraShake>();
        }

        static CinemachineCamera NewCamera(string name, float fov)
        {
            var camera = new GameObject(name).AddComponent<CinemachineCamera>();
            camera.Lens.FieldOfView = fov;
            camera.Lens.NearClipPlane = .1f;
            camera.Lens.FarClipPlane = 2500;
            return camera;
        }

        void OnEnable()
        {
            _station.RoleChanged += OnRoleChanged;
            _input.MagnifyPressed += ToggleMagnification;
        }

        void OnDisable()
        {
            _station.RoleChanged -= OnRoleChanged;
            _input.MagnifyPressed -= ToggleMagnification;
        }

        void Start()
        {
            _periscope.PointAt(transform.forward);
            OnRoleChanged(_station.Role, _station.Role);
        }

        void OnDestroy()
        {
            if (_chase) Destroy(_chase.gameObject);
            if (_optics) Destroy(_optics.gameObject);
        }

        /// <summary>Points the active optics at a place.</summary>
        public void LookAt(Vector3 world)
        {
            Current.PointAt(world - SightOrigin);
            PlaceOptics();
        }

        void ToggleMagnification() => Current.Toggle();

        void OnRoleChanged(CrewRole from, CrewRole to)
        {
            if (to == CrewRole.Gunner && from != CrewRole.Gunner) _gunSight.PointAt(_sockets.Gun.forward);
            _optics.Priority = InOptics ? 10 : 0;
            _chase.Priority = 5;
            foreach (var part in _renderers) // the optics sit inside the turret, so our own tank must not block the view
                part.shadowCastingMode = InOptics ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            PlaceOptics();
        }

        void Update()
        {
            if (InOptics)
            {
                Current.Turn(Look(SettingsFile.Current.AimSpeed), _sightSensitivity);
                if (_input.Zoom != 0) Current.Zoom(_input.Zoom);
                PlaceOptics();
            }
            else if (_station.Role == CrewRole.Driver)
            {
                var look = Look(SettingsFile.Current.LookSpeed);
                _orbit.HorizontalAxis.Value = Mathf.DeltaAngle(0, _orbit.HorizontalAxis.Value + look.x * _orbitSensitivity);
                _orbit.VerticalAxis.Value = _orbit.VerticalAxis.ClampValue(_orbit.VerticalAxis.Value - look.y * _orbitSensitivity);
                _orbit.Radius = Mathf.Clamp(_orbit.Radius - _input.Zoom, 6, 16);
            }
        }

        Vector2 Look(float speed) => new Vector2(_input.Look.x, SettingsFile.Current.InvertY ? -_input.Look.y : _input.Look.y) * speed;

        void PlaceOptics()
        {
            var position = _station.Role == CrewRole.Gunner
                ? _sockets.Gun.position + transform.up * .35f
                : _sockets.Periscope.position;
            _optics.transform.SetPositionAndRotation(position, Quaternion.LookRotation(Current.Direction));
            _optics.Lens.FieldOfView = Current.FieldOfView;
            if (!InOptics) return;

            var hitSomething = Ballistics.Raycast(position, Current.Direction, SightRange, _body, out var hit);
            MeasuredDistance = hitSomething ? hit.distance : null;
            if (_station.Role != CrewRole.Gunner) return;
            // Leading a precisely aimed target the cross rests on the ground or the sky behind it; the gun is raised for the target.
            if (_navigator.TryLead(position, _turret.Weapons.MuzzleSpeed, out var lead, out var distance) && Vector3.Angle(Current.Direction, lead - position) < NearLeadDeg)
                AimPoint = position + Current.Direction * distance;
            else AimPoint = hitSomething ? hit.point : position + Current.Direction * EmptyAimDistance;
        }
    }
}
