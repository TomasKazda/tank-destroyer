using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Lesson 1: the engine, driving, engine modes, and a tank that drives on when the driver leaves his seat.</summary>
    sealed class DriveLesson : LessonScript
    {
        const float GateWidth = 11, SpotterRange = 130, SayAgainSeconds = 8, AloneSeconds = 2, MovingKmh = 5;
        EnemyVehicle _spotter;
        float _sayIn, _alone;
        bool _wasAway;

        // Places: gate, ring, gate, spotter, gate, end
        public override IReadOnlyList<LessonStep> Steps() => new[]
        {
            Step("1", () => Tank.Engine.IsOn),
            Step("2", () => Near(Places[0], GateWidth), () => GateAt(0, Player.transform.position)),
            Step("3", () => Near(Places[1], 8) && Tank.Stationary, () =>
            {
                Clear();
                Goal = Places[1];
                Keep(Object.Instantiate(Director.Prefab("LessonRing"), Ground(Places[1]) + Vector3.up * .05f, Quaternion.identity).transform);
            }),
            Step("4", () => Near(Places[2], GateWidth) && Tank.Engine.Mode == DriveMode.Power, () => GateAt(2, Places[1]), HintSpot.Vehicle),
            Step("5", () => Near(Places[4], GateWidth) && Tank.Engine.Mode == DriveMode.Quiet, () =>
            {
                GateAt(4, Places[2]);
                var way = Places[4] - Places[3];
                _spotter = Dummy("EnemyScout", Places[3], Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            }, HintSpot.Vehicle),
            Step("6", () => _alone >= AloneSeconds, () =>
            {
                Clear();
                Goal = null;
                _spotter = null;
            }, HintSpot.Crew),
            Step("7", () => Station.Role == CrewRole.Driver && Near(Places[5], GateWidth), () => GateAt(5, Places[4]))
        };

        void GateAt(int place, Vector3 from)
        {
            Clear();
            Goal = Places[place];
            Gate(Places[place], from);
        }

        public override void Tick(float dt)
        {
            // Only a driver who has something to do counts, not a tank rolling to a stop.
            var drives = Station.Orders.LastDirection.HasValue || Station.Orders.Kind == DriveOrderKind.Route;
            var away = Station.Role != CrewRole.Driver;
            if (away && !_wasAway && !drives && Director.Progress.Current is { Key: "6" }) Station.Announce("lesson.drive.let_go");
            _wasAway = away;
            _alone = Station.Role == CrewRole.Navigator && drives && Mathf.Abs(Tank.SpeedKmh) > MovingKmh ? _alone + dt : 0;
            _sayIn -= dt;
            if (!_spotter || !_spotter.Alive || _sayIn > 0) return;
            var crew = Player.GetComponent<TankCrew>();
            var eye = _spotter.AimPoint + Vector3.up;
            if (Vector3.Distance(eye, crew.AimPoint) > Detection.Range(SpotterRange, crew.Visibility) || !crew.CanBeSeenFrom(eye, _spotter.GetComponent<Rigidbody>())) return;
            _sayIn = SayAgainSeconds;
            Station.Announce("lesson.drive.seen");
        }
    }
}
