using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Lesson 4: front to the enemy, repair, cover. The enemy's shells go through the side of the player's tank and never through its front.</summary>
    sealed class UnderFireLesson : LessonScript
    {
        const float FrontWithinDeg = 25, OverSide = 1.2f, Sight = 600, LostSeconds = 20;
        EnemyVehicle _enemy;
        TankTurret _gun;
        AutoNavigator _navigator;
        float _lostFor;

        // Places: enemy, cover
        protected override void Set()
        {
            if (!Tank.Engine.IsOn) Tank.Engine.Toggle();
            _enemy = Dummy("EnemyTank", Places[0], 0, Places[0]);
            var way = Player.transform.position - _enemy.transform.position;
            _enemy.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(way, Vector3.up));
            _enemy.Learn().SpotRange = Sight;
            _navigator = Player.GetComponent<AutoNavigator>();
            _gun = _enemy.GetComponent<TankTurret>();
            _gun.PenetrationFactor = WeakShellMm(Player.Build, Player.Rules) / _gun.Weapons.PenetrationMm[(int)AmmoType.ArmorPiercing];
        }

        /// <summary>A little more than the thicker side holds, with its reactive blocks.</summary>
        public static float WeakShellMm(VehicleBuild build, CombatRules rules) =>
            OverSide / (build.Era[(int)ArmorZone.HullLeft] || build.Era[(int)ArmorZone.HullRight] ? rules.EraAgainstKinetic : 1) * rules.Of(build.Material).AgainstKinetic * Mathf.Max(build.ThicknessMm(rules, ArmorZone.HullLeft), build.ThicknessMm(rules, ArmorZone.HullRight));

        public override IReadOnlyList<LessonStep> Steps() => new[]
        {
            Step("1", () => Vector3.Angle(Flat(Player.transform.forward), Flat(_enemy.transform.position - Player.transform.position)) < FrontWithinDeg || Beaten, () => _enemy.Passive = false, HintSpot.Vehicle),
            Step("2", () => Player.Parts.Works(VehiclePart.LeftTrack), () =>
            {
                _enemy.Passive = true; // time to learn it in peace
                Director.Mend(); // only the track is to be repaired
                Player.Parts.Damage(VehiclePart.LeftTrack, 2);
            }, HintSpot.Vehicle),
            Step("3", () => Near(Places[1], 7) || Beaten, () =>
            {
                _enemy.Passive = false;
                Goal = Places[1];
            }),
            Step("4", () => Beaten, () =>
            {
                _enemy.Passive = false;
                Goal = null;
            }, HintSpot.Crew)
        };

        /// <summary>Without a gun it only runs away, nobody has to chase it.</summary>
        bool Beaten => !_enemy || !_enemy.Alive || !_enemy.Health.Parts.CannonWorks;

        public override void Tick(float dt)
        {
            if (Beaten) return;
            if (_gun.Ammo.Count(AmmoType.ArmorPiercing) < 2) _gun.Resupply();
            if (Director.Progress.Current is not { Key: "4" }) return;
            _lostFor = _navigator.IsSpotted(_enemy.Id) ? 0 : _lostFor + dt;
            Goal = _lostFor > LostSeconds ? _enemy.AimPoint : null;
        }

        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
    }
}
