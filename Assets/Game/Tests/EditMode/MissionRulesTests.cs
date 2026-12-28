using System;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;
using static TankDestroyer.Core.MissionEnd;
using static TankDestroyer.Core.MissionGoal;

namespace TankDestroyer.Tests
{
    /// <summary>Table in part 16 of the design.</summary>
    public class MissionRulesTests
    {
        static MissionView Fine() => new() { EngineWorks = true, CannonWorks = true, Kits = 2, Shells = 30, DistanceToSite = 900 };
        static MissionEnd End(MissionGoal goal, Func<MissionView, MissionView> change) => MissionRules.Evaluate(goal, change(Fine()));

        [Test] public void Broken_track_without_kits_goes_on() => Assert.AreEqual(None, End(DestroySite, v => { v.Kits = 0; return v; }));
        [Test] public void Lost_engine_far_from_the_site_fails() => Assert.AreEqual(NoMovement, End(DestroySite, v => { v.EngineWorks = false; v.Kits = 0; v.DistanceToSite = 700; v.SiteInSight = true; return v; }));
        [Test] public void Lost_engine_with_a_kit_goes_on() => Assert.AreEqual(None, End(DestroySite, v => { v.EngineWorks = false; v.Kits = 1; return v; }));
        [Test] public void Lost_engine_within_600_m_goes_on_while_the_cannon_works() => Assert.AreEqual(None, End(DestroySite, v => { v.EngineWorks = false; v.Kits = 0; v.DistanceToSite = 590; v.SiteInSight = true; return v; }));
        [Test] public void Lost_engine_behind_a_hill_fails() => Assert.AreEqual(NoMovement, End(DestroySite, v => { v.EngineWorks = false; v.Kits = 0; v.DistanceToSite = 300; return v; }));
        [Test] public void Lost_engine_at_the_bridge_goes_on_with_a_cannon() => Assert.AreEqual(None, End(HoldBridge, v => { v.EngineWorks = false; v.Kits = 0; return v; }));
        [Test] public void Immobile_main_tank_is_success() => Assert.AreEqual(Success, End(HoldBridge, v => { v.MainTankImmobile = true; return v; }));
        [Test] public void Main_tank_out_is_success() => Assert.AreEqual(Success, End(HoldBridge, v => { v.MainTankOut = true; return v; }));
        [Test] public void Retreating_main_tank_is_success() => Assert.AreEqual(Success, End(HoldBridge, v => { v.MainTankRetreats = true; return v; }));
        [Test] public void Main_tank_means_nothing_for_the_other_goal() => Assert.AreEqual(None, End(DestroySite, v => { v.MainTankOut = v.MainTankCrossed = true; return v; }));
        [Test] public void Destroyed_site_is_success_even_when_abandoned_at_once() => Assert.AreEqual(Success, End(DestroySite, v => { v.SiteDestroyed = v.Abandoned = true; return v; }));
        [Test] public void Crossing_and_knock_out_in_one_step_is_failure() => Assert.AreEqual(BridgeCrossed, End(HoldBridge, v => { v.MainTankOut = v.MainTankCrossed = true; return v; }));

        [Test] public void No_shells_fails_and_a_broken_cannon_with_a_kit_does_not()
        {
            foreach (var goal in new[] { DestroySite, HoldBridge })
            {
                Assert.AreEqual(NoWeapon, End(goal, v => { v.Shells = 0; return v; })); Assert.AreEqual(None, End(goal, v => { v.CannonWorks = false; v.Kits = 1; return v; }));
                Assert.AreEqual(NoWeapon, End(goal, v => { v.CannonWorks = false; v.Kits = 0; return v; }));
            }
        }

        [Test] public void Last_shell_still_counts_while_it_flies()
        { foreach (var goal in new[] { DestroySite, HoldBridge }) { Assert.AreEqual(None, End(goal, v => { v.Shells = 0; v.ShellInFlight = true; return v; })); Assert.AreEqual(None, End(goal, v => { v.CannonWorks = false; v.Kits = 0; v.ShellInFlight = true; return v; })); } }

        [Test] public void Withdrawal_and_abandoned_tank_have_their_own_reasons()
        { Assert.AreEqual(Withdrawn, End(DestroySite, v => { v.Withdrawn = true; return v; })); Assert.AreEqual(Abandoned, End(HoldBridge, v => { v.Abandoned = true; v.CannonWorks = false; v.Kits = 0; return v; })); }

        [Test] public void Every_end_has_an_explanation_and_advice_in_texts()
        {
            var keys = TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text).Keys;
            var needed = Enum.GetNames(typeof(MissionEnd)).Where(n => n != "None").SelectMany(n => new[] { "mission.end." + n.ToLowerInvariant(), "mission.advice." + n.ToLowerInvariant() }); CollectionAssert.IsEmpty(needed.Except(keys));
        }
    }

    public class WaveScheduleTests
    {
        const float Dt = .1f;
        static float Until(WaveSchedule w, int alive, float limit) { for (var t = Dt; t <= limit; t += Dt) if (w.Tick(Dt, alive)) return t; return -1; }

        [Test] public void Next_wave_comes_8_s_after_the_last_one_is_out() { var w = new WaveSchedule(3, 150, 8); Assert.AreEqual(1, w.Current); Assert.AreEqual(-1, Until(w, 2, 60)); Assert.AreEqual(8, Until(w, 0, 20), .2f); Assert.AreEqual(2, w.Current); }
        [Test] public void Or_after_the_limit_even_when_somebody_is_left() { var w = new WaveSchedule(3, 150, 8); Assert.AreEqual(150, Until(w, 1, 200), .3f); Assert.AreEqual(2, w.Current); Assert.AreEqual(150, Until(w, 1, 200), .3f); Assert.AreEqual(3, w.Current); }
        [Test] public void After_the_last_wave_nothing_comes() { var w = new WaveSchedule(2, 10, 1); Until(w, 0, 5); Assert.AreEqual(2, w.Current); Assert.AreEqual(-1, Until(w, 0, 60)); Assert.AreEqual(2, w.Current); }

        [Test] public void Pursuit_ends_with_the_target_stopped_or_gone()
        {
            MissionEnd Chase(System.Func<MissionView, MissionView> change) => MissionRules.Evaluate(MissionGoal.Pursuit, change(new MissionView { EngineWorks = true, CannonWorks = true, Kits = 2, Shells = 30 }));
            Assert.AreEqual(MissionEnd.None, Chase(v => v)); Assert.AreEqual(MissionEnd.Success, Chase(v => { v.MainTankOut = true; return v; })); Assert.AreEqual(MissionEnd.Success, Chase(v => { v.MainTankImmobile = true; return v; })); Assert.AreEqual(MissionEnd.TargetEscaped, Chase(v => { v.MainTankCrossed = v.MainTankOut = true; return v; }));
            Assert.AreEqual(MissionEnd.NoMovement, Chase(v => { v.EngineWorks = false; v.Kits = 0; return v; })); Assert.AreEqual(MissionEnd.None, Chase(v => { v.EngineWorks = false; return v; }), "a kit is left"); Assert.AreEqual(MissionEnd.NoWeapon, Chase(v => { v.Shells = 0; return v; })); Assert.AreEqual(MissionEnd.None, Chase(v => { v.SiteDestroyed = true; return v; }));
        }
    }
}
