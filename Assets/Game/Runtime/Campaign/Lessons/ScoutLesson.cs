using System.Collections.Generic;
using TankDestroyer.Core;

namespace TankDestroyer.Game
{
    /// <summary>Lesson 3: the map, the periscope, a hidden target and what the crew gunner may shoot.</summary>
    sealed class ScoutLesson : LessonScript
    {
        const int ShowPlaceAfterReminders = 2;
        EnemyVehicle _site;
        AutoNavigator _navigator;

        // Places: end of the route, hidden site
        protected override void Set()
        {
            _navigator = Player.GetComponent<AutoNavigator>();
            if (!Tank.Engine.IsOn) Tank.Engine.Toggle();
            Turret.Ammo.SetPermission(AmmoType.HighExplosive, CrewUse.No); // something to put right
            _site = Dummy("EnemyLauncher", Places[1], 180);
        }

        public override IReadOnlyList<LessonStep> Steps() => new[]
        {
            Step("1", () => Station.Orders.Kind == DriveOrderKind.Route || Near(Places[0], 25) || Found, () => Goal = Places[0], HintSpot.Crew),
            Step("2", () => Station.OnPeriscope || Found, () => Goal = null),
            Step("3", () => Found),
            Step("4", () => Station.Marks.IsMarked(_site.Id) || Out),
            Step("5", () => Turret.Ammo.Permission(AmmoType.HighExplosive) != CrewUse.No || Out, spot: HintSpot.Ammo),
            Step("6", () => Out, spot: HintSpot.Crew)
        };

        bool Out => !_site || !_site.Alive;
        bool Found => Out || _navigator.IsSpotted(_site.Id);

        public override void Tick(float dt)
        {
            if (Director.Progress.Current is { Key: "3" } && Director.Progress.Reminders >= ShowPlaceAfterReminders) Goal = _site.AimPoint;
            else if (Director.Progress.Index > 2) Goal = Out ? null : _site.AimPoint;
        }
    }
}
