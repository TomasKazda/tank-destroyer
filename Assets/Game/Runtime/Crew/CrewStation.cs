using System;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    public enum NavigatorView { Map, Periscope }

    /// <summary>Where the player sits, plus the orders shared by the whole crew.</summary>
    [DefaultExecutionOrder(-200)]
    public sealed class CrewStation : MonoBehaviour
    {
        [SerializeField] TextAsset _texts;
        [SerializeField] CrewSkills _skills;
        CrewSkills _trained;
        TankChassis _chassis;
        VehicleHealth _health;
        TextTable _table;

        public CrewRole Role { get; private set; } = CrewRole.Driver;
        public NavigatorView View { get; private set; } = NavigatorView.Map;
        public DriveOrders Orders { get; } = new();
        public TargetMarks Marks { get; } = new();
        public TextTable Texts => _table ??= Languages.Open(_texts);
        public CrewSkills Skills => _trained ? _trained : _skills;

        /// <summary>This crew only, the shared numbers stay as they are.</summary>
        /// <param name="levels">1 to 3 by CrewRole.</param>
        public void Train(int[] levels)
        {
            if (!_trained) _trained = Instantiate(_skills);
            (_trained.DriverLevel, _trained.GunnerLevel, _trained.NavigatorLevel) = (levels[(int)CrewRole.Driver], levels[(int)CrewRole.Gunner], levels[(int)CrewRole.Navigator]);
            _trained.GunnerZoomLevel = levels[(int)CrewRole.Gunner] - 1;
        }

        void OnDestroy()
        {
            if (_trained) Destroy(_trained);
        }
        public bool OnMap => Role == CrewRole.Navigator && View == NavigatorView.Map;
        public bool OnPeriscope => Role == CrewRole.Navigator && View == NavigatorView.Periscope;

        /// <summary>Old role, new role. Also raised when the navigator changes view.</summary>
        public event Action<CrewRole, CrewRole> RoleChanged;

        /// <summary>Short message for the player, already translated.</summary>
        public event Action<string> Announced;

        void Awake()
        {
            _chassis = GetComponent<TankChassis>();
            _health = GetComponent<VehicleHealth>();
        }

        void OnEnable() => _health.PartChanged += OnPartChanged;
        void OnDisable() => _health.PartChanged -= OnPartChanged;

        void OnPartChanged(VehiclePart part)
        {
            if (part != VehiclePart.Optics || OpticsWork) return;
            if (OnPeriscope) ToggleNavigatorView();
            else if (Role == CrewRole.Gunner) Announce("gunner.no_optics");
        }

        bool OpticsWork => _health.Parts.Works(VehiclePart.Optics);

        static readonly string[] Important = { "crew.helpless", "mission.", "pursuit.", "lesson.", "aps." };

        /// <summary>The message being announced should not be written over at once.</summary>
        public bool IsImportant { get; private set; }

        public void Announce(string textKey, params object[] args) => Say(Texts.Get(textKey, args), Array.Exists(Important, textKey.StartsWith));

        public void Say(string text, bool important = false)
        {
            IsImportant = important;
            Announced?.Invoke(text);
            IsImportant = false;
        }

        public void SwitchTo(CrewRole role)
        {
            if (role == Role) return;
            var old = Role;
            if (old == CrewRole.Driver) Orders.LeaveDriverSeat(_chassis.transform.forward, _chassis.Engine.IsOn ? _chassis.Input.Throttle : 0);
            if (role == CrewRole.Navigator && !OpticsWork) View = NavigatorView.Map; // they may have been lost while the player sat elsewhere
            Role = role;
            RoleChanged?.Invoke(old, role);
        }

        public void ToggleNavigatorView()
        {
            if (Role != CrewRole.Navigator) return;
            if (!OpticsWork) Announce("navigator.no_optics");
            if (!OpticsWork && View == NavigatorView.Map) return;
            View = View == NavigatorView.Map ? NavigatorView.Periscope : NavigatorView.Map;
            RoleChanged?.Invoke(Role, Role);
        }
    }
}
