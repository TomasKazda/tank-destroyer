using System;
using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TankDestroyer.Game
{
    /// <summary>
    /// Reads the keyboard and mouse for the seat the player is in. Anything still held down while
    /// changing seats is ignored until it is released, so a held button never acts in the new role.
    /// </summary>
    [DefaultExecutionOrder(-150)]
    [RequireComponent(typeof(CrewStation))]
    public sealed class TankInput : MonoBehaviour
    {
        [SerializeField] InputActionAsset _controls;

        readonly HashSet<InputAction> _waitForRelease = new();
        CrewStation _station;
        TankChassis _chassis;
        TankTurret _turret;
        CameraRig _rig;
        InputActionAsset _asset;
        InputActionMap _seat;
        bool _suspended, _cannonClicked, _machineGunClicked;

        public DriveInput PlayerDrive { get; private set; }
        public GunInput PlayerGun { get; private set; }
        public Vector2 Look { get; private set; }
        /// <summary>Wheel steps since the last frame, positive = closer.</summary>
        public int Zoom { get; private set; }
        public Vector2 MapPan { get; private set; }
        public Vector2 Pointer { get; private set; }

        public event Action FollowPressed, HoldPressed, FireModePressed, RepairPressed, PausePressed, HelpPressed;
        public event Action MagnifyPressed, MarkPressed, MapRemoveLastPressed, MapClearPressed;
        public event Action<Vector2> MapSelectPressed;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
            _rig = GetComponent<CameraRig>();
            _asset = Instantiate(_controls);

            On("System/Pause", () => PausePressed?.Invoke());
            On("System/Help", () => HelpPressed?.Invoke());
            On("Common/Role1", () => _station.SwitchTo(CrewRole.Driver));
            On("Common/Role2", () => _station.SwitchTo(CrewRole.Gunner));
            On("Common/Role3", () => _station.SwitchTo(CrewRole.Navigator));
            On("Common/ToggleView", () => _station.ToggleNavigatorView());
            On("Common/Engine", () => _chassis.Engine.Toggle());
            On("Common/Hold", () => { _station.Orders.ToggleHold(); HoldPressed?.Invoke(); });
            On("Common/FireMode", () => FireModePressed?.Invoke());
            On("Common/Follow", () => FollowPressed?.Invoke());
            On("Common/Repair", () => RepairPressed?.Invoke());
            On("Driver/ModeDown", () => _chassis.Engine.ShiftMode(-1));
            On("Driver/ModeUp", () => _chassis.Engine.ShiftMode(1));
            On("Gunner/FireCannon", () => _cannonClicked = true);
            On("Gunner/FireMachineGun", () => _machineGunClicked = true);
            On("Gunner/AmmoPrevious", () => _turret.CycleAmmo(-1));
            On("Gunner/AmmoNext", () => _turret.CycleAmmo(1));
            On("Gunner/Magnify", () => MagnifyPressed?.Invoke());
            On("Periscope/Magnify", () => MagnifyPressed?.Invoke());
            On("Periscope/Mark", () => MarkPressed?.Invoke());
            On("Map/Select", () => MapSelectPressed?.Invoke(_asset["Map/Point"].ReadValue<Vector2>()));
            On("Map/RemoveLast", () => MapRemoveLastPressed?.Invoke());
            On("Map/ClearRoute", () => MapClearPressed?.Invoke());
        }

        void On(string path, Action handler)
        {
            var action = _asset.FindAction(path, true);
            action.performed += _ => { if (!_waitForRelease.Contains(action)) handler(); };
        }

        void OnEnable()
        {
            _station.RoleChanged += OnRoleChanged;
            _asset.FindActionMap("System").Enable();
            SetSuspended(false);
        }

        void OnDisable()
        {
            _station.RoleChanged -= OnRoleChanged;
            _asset.Disable();
        }

        void OnDestroy() => Destroy(_asset);

        /// <summary>Pause: only the System map keeps working. Coming back, held keys count as not pressed.</summary>
        public void SetSuspended(bool suspended)
        {
            _suspended = suspended;
            if (suspended) _asset.FindActionMap("Common").Disable();
            else _asset.FindActionMap("Common").Enable();
            EnterSeat();
        }

        /// <summary>Called once per physics step. A click too short for any step still counts as one.</summary>
        public GunInput TakeGun()
        {
            var gun = PlayerGun;
            gun.FireCannon |= _cannonClicked;
            gun.FireMachineGun |= _machineGunClicked;
            _cannonClicked = _machineGunClicked = false;
            return gun;
        }

        void OnRoleChanged(CrewRole from, CrewRole to) => EnterSeat();

        void EnterSeat()
        {
            _seat?.Disable();
            _waitForRelease.Clear();
            PlayerDrive = default;
            PlayerGun = default;
            _cannonClicked = _machineGunClicked = false;
            Look = MapPan = Vector2.zero;
            Zoom = 0;
            _seat = _suspended ? null : _asset.FindActionMap(_station.OnMap ? "Map" : _station.OnPeriscope ? "Periscope" : _station.Role.ToString());
            if (_seat == null) return;
            _seat.Enable();
            foreach (var action in _seat.actions)
                if (IsHeldControl(action) && IsDown(action)) _waitForRelease.Add(action);
        }

        static bool IsHeldControl(InputAction action) => action.name is not ("Look" or "Point" or "Zoom");

        static bool IsDown(InputAction action)
        {
            foreach (var control in action.controls)
                if (control.IsActuated()) return true;
            return false;
        }

        void Update()
        {
            _waitForRelease.RemoveWhere(action => !IsDown(action));
            if (_seat == null) return;

            Look = _station.OnMap ? Vector2.zero : _seat["Look"].ReadValue<Vector2>();
            Zoom = Math.Sign(_seat["Zoom"].ReadValue<float>());
            switch (_seat.name)
            {
                case "Driver":
                    var drive = Read("Drive");
                    PlayerDrive = new DriveInput { Throttle = drive.y, Steer = drive.x, Brake = Held("Brake") };
                    break;
                case "Gunner":
                    PlayerGun = new GunInput
                    {
                        AimPoint = _rig.AimPoint, FireCannon = Held("FireCannon"), FireMachineGun = Held("FireMachineGun")
                    };
                    break;
                case "Map":
                    MapPan = Read("Pan");
                    Pointer = _seat["Point"].ReadValue<Vector2>();
                    break;
            }
        }

        bool Held(string name) => !_waitForRelease.Contains(_seat[name]) && _seat[name].IsPressed();
        Vector2 Read(string name) => _waitForRelease.Contains(_seat[name]) ? Vector2.zero : _seat[name].ReadValue<Vector2>();
    }
}
