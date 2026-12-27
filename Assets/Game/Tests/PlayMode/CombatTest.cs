using System.Collections;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEngine;

namespace TankDestroyer.Tests
{
    /// <summary>A player's tank and practice targets on a flat field.</summary>
    public abstract class CombatTest : PlayTest
    {
        protected CrewStation Station;
        protected TankChassis Tank;
        protected TankTurret Turret;
        protected AutoGunner Gunner;

        protected IEnumerator Player(CrewRole role)
        {
            Station = SpawnPlayer(); Tank = Station.GetComponent<TankChassis>();
            Turret = Station.GetComponent<TankTurret>(); Gunner = Station.GetComponent<AutoGunner>();
            Station.SwitchTo(role);
            yield return Seconds(1);
        }

        protected RangeTarget Target(Vector3 position, bool aims = false, bool shoots = false, int hitPoints = 100, TargetKind kind = TargetKind.Tank)
        {
            var go = Box("Target", position + Vector3.up * 1.25f, new Vector3(3.2f, 2.5f, 3.2f));
            var target = go.AddComponent<RangeTarget>();
            target.Aims = aims; target.Shoots = shoots; target.HitPoints = hitPoints; target.Kind = kind;
            return target;
        }

        protected void SetMode(FireMode mode) { while (Gunner.Mode != mode) Gunner.CycleMode(); }
    }
}
