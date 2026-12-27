using NUnit.Framework;
using TankDestroyer.Core;
using UnityEngine;
using static TankDestroyer.Core.EnemyState;

namespace TankDestroyer.Tests
{
    public class EnemyBrainTests
    {
        EnemySpec _spec;
        [SetUp] public void SetUp() { _spec = ScriptableObject.CreateInstance<EnemySpec>(); _spec.AimSeconds = 3; }
        [TearDown] public void TearDown() => Object.DestroyImmediate(_spec);

        static EnemyView View(bool sees = false, bool told = false, bool weapon = true, bool moves = true, float aiming = 0, float unseen = 1000) =>
            new() { SeesPlayer = sees, ToldAboutPlayer = told, WeaponWorks = weapon, CanMove = moves, SecondsAiming = aiming, SecondsSinceSeen = unseen };

        [Test] public void Aims_before_it_fires()
        {
            Assert.AreEqual(Aim, EnemyBrain.Next(Patrol, View(sees: true), _spec)); Assert.AreEqual(Aim, EnemyBrain.Next(Aim, View(sees: true, aiming: 2.9f), _spec));
            Assert.AreEqual(Fire, EnemyBrain.Next(Aim, View(sees: true, aiming: 3), _spec));
        }

        [Test] public void Searches_for_15_s_after_losing_the_player()
        {
            Assert.AreEqual(Search, EnemyBrain.Next(Fire, View(unseen: .1f, aiming: 5), _spec)); Assert.AreEqual(Search, EnemyBrain.Next(Search, View(unseen: 14.9f), _spec));
            Assert.AreEqual(Patrol, EnemyBrain.Next(Search, View(unseen: 15.1f), _spec)); Assert.AreEqual(Patrol, EnemyBrain.Next(Patrol, View(), _spec));
        }

        [Test] public void Being_told_is_not_enough_to_fire() => Assert.AreEqual(Search, EnemyBrain.Next(Patrol, View(told: true, aiming: 10), _spec));
        [Test] public void Retreats_without_a_weapon() => Assert.AreEqual(Retreat, EnemyBrain.Next(Fire, View(sees: true, weapon: false, aiming: 10), _spec));
        [Test] public void Fires_on_without_movement() => Assert.AreEqual(Fire, EnemyBrain.Next(Fire, View(sees: true, moves: false, aiming: 10), _spec));
        [Test] public void Is_out_without_both() => Assert.AreEqual(Out, EnemyBrain.Next(Fire, View(sees: true, weapon: false, moves: false), _spec));
        [Test] public void Stays_out() { var v = View(sees: true, aiming: 10); Assert.AreEqual(Out, EnemyBrain.Next(Out, v, _spec)); v.Out = true; Assert.AreEqual(Out, EnemyBrain.Next(Fire, v, _spec)); }
    }
}
