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
        const float HoldSeconds = .35f;

        float _repairHeld, _wheel, _wheelIdle;
        bool _suspended, _cannonClicked, _machineGunClicked;

        public DriveInput PlayerDrive { get; private set; }
        public GunInput PlayerGun { get; private set; }
        public Vector2 Look { get; private set; }
        /// <summary>Wheel steps since the last frame, positive = closer.</summary>
        public int Zoom { get; private set; }
        public Vector2 MapPan { get; private set; }
        public Vector2 Pointer { get; private set; }

        public event Action FollowPressed, HoldPressed, FireModePressed, RepairPressed, PausePressed, HelpPressed, NewBattlePressed, WithdrawPressed;
        /// <summary>Up = -1, down = 1.</summary>
        public event Action<int> MenuMoved;
        public event Action MagnifyPressed, MarkPressed, MapRemoveLastPressed, MapClearPressed, MapAcceptPressed, DriveTherePressed;
        public event Action CrewPanelPressed, RepairHeld, RepairReleased, RepairAborted;
        public event Action<Vector2> MapSelectPressed;
        /// <summary>Arrow keys, up = +y.</summary>
        public event Action<Vector2Int> PanelMoved;

        void Awake()
        {
            _station = GetComponent<CrewStation>();
            _chassis = GetComponent<TankChassis>();
            _turret = GetComponent<TankTurret>();
            _rig = GetComponent<CameraRig>();
            _asset = Controls.Copy(_controls);

            On("System/Pause", () => PausePressed?.Invoke());
            On("System/NewBattle", () => NewBattlePressed?.Invoke());
            On("System/Withdraw", () => WithdrawPressed?.Invoke());
            On("System/MenuUp", () => MenuMoved?.Invoke(-1));
            On("System/MenuDown", () => MenuMoved?.Invoke(1));
            On("System/Help", () => HelpPressed?.Invoke());
            On("Common/Role1", () => _station.SwitchTo(CrewRole.Driver));
            On("Common/Role2", () => _station.SwitchTo(CrewRole.Gunner));
            On("Common/Role3", () => _station.SwitchTo(CrewRole.Navigator));
            On("Common/ToggleView", () => _station.ToggleNavigatorView());
            On("Common/Engine", () => _chassis.Engine.Toggle());
            On("Common/Hold", () => { _station.Orders.ToggleHold(); HoldPressed?.Invoke(); });
            On("Common/FireMode", () => FireModePressed?.Invoke());
            On("Common/Follow", () => FollowPressed?.Invoke());
            On("Common/CrewPanel", () => CrewPanelPressed?.Invoke());
            On("Common/PanelUp", () => PanelMoved?.Invoke(Vector2Int.up));
            On("Common/PanelDown", () => PanelMoved?.Invoke(Vector2Int.down));
            On("Common/PanelLeft", () => PanelMoved?.Invoke(Vector2Int.left));
            On("Common/PanelRight", () => PanelMoved?.Invoke(Vector2Int.right));
            On("Driver/ModeDown", () => _chassis.Engine.ShiftMode(-1));
            On("Driver/ModeUp", () => _chassis.Engine.ShiftMode(1));
            On("Gunner/FireCannon", () => _cannonClicked = true);
            On("Gunner/FireMachineGun", () => _machineGunClicked = true);
            On("Gunner/AmmoPrevious", () => ChangeAmmo(-1));
            On("Gunner/AmmoNext", () => ChangeAmmo(1));
            On("Gunner/Magnify", () => MagnifyPressed?.Invoke());
            On("Periscope/Magnify", () => MagnifyPressed?.Invoke());
            On("Periscope/Mark", () => MarkPressed?.Invoke());
            On("Periscope/DriveThere", () => DriveTherePressed?.Invoke());
            On("Periscope/ClearRoute", () => MapClearPressed?.Invoke());
            On("Map/Select", () => MapSelectPressed?.Invoke(_asset["Map/Point"].ReadValue<Vector2>()));
            On("Map/RemoveLast", () => MapRemoveLastPressed?.Invoke());
            On("Map/AcceptRoute", () => MapAcceptPressed?.Invoke());
            On("Map/ClearRoute", () => MapClearPressed?.Invoke());
        }

        void ChangeAmmo(int step)
        {
            _turret.CycleAmmo(step);
            _station.Say(AmmoBar.Describe(_turret.Ammo.Loaded, _station.Texts));
        }

        void On(string path, Action handler)
        {
            var action = _asset.FindAction(path, true);
            action.performed += c => { if (!_waitForRelease.Contains(action) && !SwitchesWindows(c.control)) handler(); };
        }

        /// <summary>Alt+Tab is not for the game.</summary>
        static bool SwitchesWindows(InputControl control) => control.device is Keyboard keys && control == keys.tabKey && keys.altKey.isPressed;

        void OnEnable()
        {
            _station.RoleChanged += OnRoleChanged;
            Controls.Changed += TakeKeys;
            _asset.FindActionMap("System").Enable();
            SetSuspended(false);
        }

        void OnDisable()
        {
            _station.RoleChanged -= OnRoleChanged;
            Controls.Changed -= TakeKeys;
            _asset.Disable();
        }

        void TakeKeys() => Controls.TakeOver(_asset);

        void OnDestroy() => Destroy(_asset);

        /// <summary>Pause: only the System map keeps working. Coming back, held keys count as not pressed.</summary>
        public void SetSuspended(bool suspended)
        {
            _suspended = suspended;
            if (_repairHeld > 0) RepairAborted?.Invoke();
            _repairHeld = 0;
            if (_asset["Common/Repair"].IsPressed()) _waitForRelease.Add(_asset["Common/Repair"]);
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
            _waitForRelease.RemoveWhere(action => action.actionMap.name != "Common"); // R may still be down after a pause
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
            if (!_suspended) ReadRepair(_asset["Common/Repair"]);
            if (_seat == null) return;

            Look = _station.OnMap ? Vector2.zero : _seat["Look"].ReadValue<Vector2>();
            Zoom = WheelSteps(_seat["Zoom"].ReadValue<float>());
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

        /// <summary>A short press repairs what matters most, holding the key opens a choice.</summary>
        void ReadRepair(InputAction key)
        {
            if (_waitForRelease.Contains(key)) return;
            var before = _repairHeld;
            if (key.IsPressed())
            {
                _repairHeld += Mathf.Max(Time.unscaledDeltaTime, .0001f);
                if (before < HoldSeconds && _repairHeld >= HoldSeconds) RepairHeld?.Invoke();
                return;
            }
            _repairHeld = 0;
            if (before >= HoldSeconds) RepairReleased?.Invoke();
            else if (before > 0 || key.WasPressedThisFrame()) RepairPressed?.Invoke();
        }

        /// <summary>One notch is one step. A touchpad sends many small pieces, they add up to a notch.</summary>
        int WheelSteps(float value)
        {
            const float notch = 120, forgetAfter = .4f;
            if (Mathf.Abs(value) >= notch / 2) value /= notch; // some mice report raw Windows units
            _wheelIdle = value == 0 ? _wheelIdle + Time.unscaledDeltaTime : 0;
            if (_wheelIdle > forgetAfter || value * _wheel < 0) _wheel = 0;
            _wheel += value;
            var steps = (int)(_wheel + Mathf.Sign(_wheel) * .001f);
            _wheel -= steps;
            return Mathf.Clamp(steps, -1, 1);
        }

        bool Held(string name) => !_waitForRelease.Contains(_seat[name]) && _seat[name].IsPressed();
        Vector2 Read(string name) => _waitForRelease.Contains(_seat[name]) ? Vector2.zero : _seat[name].ReadValue<Vector2>();
    }
}
