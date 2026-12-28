using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Lesson 4: front to the enemy, repair, cover. The enemy's shells go through the side of the player's tank and never through its front.</summary>
    sealed class UnderFireLesson : LessonScript
    {
        const float FrontWithinDeg = 25, OverSide = 1.2f, Sight = 600;
        EnemyVehicle _enemy;

        // Places: enemy, cover
        protected override void Set()
        {
            if (!Tank.Engine.IsOn) Tank.Engine.Toggle();
            _enemy = Dummy("EnemyTank", Places[0], 0, Places[0]);
            var way = Player.transform.position - _enemy.transform.position;
            _enemy.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(way, Vector3.up));
            _enemy.Learn().SpotRange = Sight;
            var gun = _enemy.GetComponent<TankTurret>();
            gun.PenetrationFactor = WeakShellMm(Player.Build, Player.Rules) / gun.Weapons.PenetrationMm[(int)AmmoType.ArmorPiercing];
        }

        /// <summary>A little more than the thicker side holds.</summary>
        public static float WeakShellMm(VehicleBuild build, CombatRules rules) =>
            OverSide * rules.Of(build.Material).AgainstKinetic * Mathf.Max(build.ThicknessMm(rules, ArmorZone.HullLeft), build.ThicknessMm(rules, ArmorZone.HullRight));

        public override IReadOnlyList<LessonStep> Steps() => new[]
        {
            Step("1", () => Vector3.Angle(Flat(Player.transform.forward), Flat(_enemy.transform.position - Player.transform.position)) < FrontWithinDeg || Out, () => _enemy.Passive = false, HintSpot.Vehicle),
            Step("2", () => Player.Parts.Works(VehiclePart.LeftTrack), () =>
            {
                _enemy.Passive = true; // time to learn it in peace
                Player.Parts.Damage(VehiclePart.LeftTrack, 2);
            }, HintSpot.Vehicle),
            Step("3", () => Near(Places[1], 7) || Out, () =>
            {
                _enemy.Passive = false;
                Goal = Places[1];
            }),
            Step("4", () => Out, () =>
            {
                _enemy.Passive = false;
                Goal = null;
            }, HintSpot.Crew)
        };

        bool Out => !_enemy || !_enemy.Alive;
        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v, Vector3.up);
    }
}
