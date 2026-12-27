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
        TankChassis _chassis;
        TextTable _table;

        public CrewRole Role { get; private set; } = CrewRole.Driver;
        public NavigatorView View { get; private set; } = NavigatorView.Map;
        public DriveOrders Orders { get; } = new();
        public TargetMarks Marks { get; } = new();
        public TextTable Texts => _table ??= TextTable.Parse(_texts.text);
        public CrewSkills Skills => _skills;
        public bool OnMap => Role == CrewRole.Navigator && View == NavigatorView.Map;
        public bool OnPeriscope => Role == CrewRole.Navigator && View == NavigatorView.Periscope;

        /// <summary>Old role, new role. Also raised when the navigator changes view.</summary>
        public event Action<CrewRole, CrewRole> RoleChanged;

        /// <summary>Short message for the player, already translated.</summary>
        public event Action<string> Announced;

        void Awake() => _chassis = GetComponent<TankChassis>();

        public void Announce(string textKey, params object[] args) => Announced?.Invoke(Texts.Get(textKey, args));

        public void SwitchTo(CrewRole role)
        {
            if (role == Role) return;
            var old = Role;
            if (old == CrewRole.Driver) Orders.LeaveDriverSeat(_chassis.transform.forward, _chassis.Engine.IsOn ? _chassis.Input.Throttle : 0);
            Role = role;
            RoleChanged?.Invoke(old, role);
        }

        public void ToggleNavigatorView()
        {
            if (Role != CrewRole.Navigator) return;
            View = View == NavigatorView.Map ? NavigatorView.Periscope : NavigatorView.Map;
            RoleChanged?.Invoke(Role, Role);
        }
    }
}
