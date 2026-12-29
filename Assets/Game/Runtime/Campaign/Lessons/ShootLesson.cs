using System.Collections.Generic;
using TankDestroyer.Core;
using UnityEngine;

namespace TankDestroyer.Game
{
    /// <summary>Lesson 2: aiming, magnification, where armor stops a shell and which ammunition is for what.</summary>
    sealed class ShootLesson : LessonScript
    {
        const float StrongArmor = 1.6f, TurnDegPerSec = 45, MovingShare = .35f;
        EnemyVehicle _target;
        bool _hit, _through;
        float _yaw;

        // Places: near, far, armored tank, bunker, light vehicle, two ends of the drive
        public override IReadOnlyList<LessonStep> Steps() => new[]
        {
            Step("1", Hit, () => Stand("EnemyTank", 0, 0), HintSpot.Crew),
            Step("2", Hit, () => Stand("EnemyTank", 1, 60)), // its side can be seen even at 2x
            Step("3", Hit, () => StandArmored(0), HintSpot.Ammo),
            Step("4", () => _through || !_target.Alive, () =>
            {
                if (_target && _target.Alive) _yaw = Facing(Places[2]) + 90;
                else StandArmored(90);
                _hit = _through = false;
            }),
            Step("5", Out, () => Stand("EnemyLauncher", 3, 0), HintSpot.Ammo),
            Step("6", Out, () => Stand("EnemyScout", 4, 60), HintSpot.Ammo),
            Step("7", Hit, () =>
            {
                Clear();
                _hit = _through = false;
                var way = Places[6] - Places[5];
                _target = Dummy("EnemyScout", Places[5], Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, Ground(Places[6]), Ground(Places[5]));
                _target.Learn().PatrolSpeed = MovingShare;
            })
        };

        bool Hit() => _hit || !_target || !_target.Alive;
        bool Out() => !_target || !_target.Alive;

        /// <summary>Yaw with which a target there looks at the player.</summary>
        float Facing(Vector3 place)
        {
            var way = Player.transform.position - place;
            return Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        }

        void Stand(string name, int place, float turned)
        {
            Clear();
            _hit = _through = false;
            _yaw = Facing(Places[place]) + turned;
            _target = Dummy(name, Places[place], _yaw);
        }

        /// <summary>A front no shell of the player gets through, the sides like anybody else's.</summary>
        void StandArmored(float turned)
        {
            Stand("EnemyTank", 2, turned);
            var build = _target.Health.Build.Copy();
            build.Thickness[(int)ArmorZone.HullFront] = build.Thickness[(int)ArmorZone.TurretFront] = GarageRules.TopThickness;
            build.ThicknessScale = StrongArmor;
            _target.Health.Equip(build);
            _target.RackHits = 9;
        }

        protected override void OnHit(IBattleTarget target, HitReport hit)
        {
            if (!ReferenceEquals(target, _target) || hit.ShooterId != Turret.OwnerId || hit.Ammo == AmmoType.MachineGun) return;
            _hit = true;
            _through |= hit.Armor.Outcome == HitOutcome.Penetrated;
        }

        public override void Tick(float dt)
        {
            Goal = _target && _target.Alive ? _target.AimPoint : null;
            if (!_target || _target.Path.Length > 0) return;
            var body = _target.GetComponent<Rigidbody>();
            var wanted = Quaternion.Euler(0, _yaw, 0);
            if (Quaternion.Angle(body.rotation, wanted) < 3) return;
            body.MoveRotation(Quaternion.RotateTowards(body.rotation, wanted, TurnDegPerSec * dt)); // the instructor shows its side
        }
    }
}
