using System.Collections.Generic;
using System.Linq;
using System.Text;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;

/// <summary>2000 duels per armor build, from the rules alone: how often it is penetrated and how a tank ends.</summary>
public static class SimulateDuels
{
    const int Duels = 2000, MostHits = 60;

    // the same boxes as the colliders of the tank prefab; the turret box in turret coordinates
    static readonly (bool turret, Vector3 centre, Vector3 size)[] Shape =
    {
        (false, new Vector3(0, .8f, 0), new Vector3(2.4f, .7f, 6.4f)), (false, new Vector3(0, 1.3f, 0), new Vector3(3.6f, .4f, 7)),
        (true, new Vector3(0, .42f, -.1f), new Vector3(2.4f, .84f, 3.4f)),
        (false, new Vector3(-1.5f, .55f, 0), new Vector3(.5f, .9f, 6.6f)), (false, new Vector3(1.5f, .55f, 0), new Vector3(.5f, .9f, 6.6f))
    };

    sealed class Tank
    {
        public ArmorState Armor;
        public PartsState Parts;
        public float Penetrations;
        public bool Rack;
        readonly List<VehiclePart> _line = new();

        /// <returns>Null = missed the tank.</returns>
        public bool? Hit(CombatRules rules, in Shot shot, Vector3 from, Vector3 way, float turretYaw)
        {
            var nearest = float.MaxValue;
            var normal = Vector3.zero;
            var turret = false;
            var into = Quaternion.Euler(0, -turretYaw, 0);
            foreach (var (onTurret, centre, size) in Shape)
            {
                var a = onTurret ? into * (from - PartLayout.TurretPivot) : from;
                var d = onTurret ? into * way : way;
                if (!Enter(a, d, centre - size / 2, centre + size / 2, out var at, out var n) || at >= nearest) continue;
                (nearest, normal, turret) = (at, n, onTurret);
            }
            if (nearest == float.MaxValue) return null;

            var point = from + way * nearest;
            var direction = turret ? into * way : way;
            var zone = PartLayout.ZoneOf(turret, normal);
            var result = Armor.Hit(shot, new ZoneHit { Zone = zone, AngleDeg = Vector3.Angle(-direction, normal), Block = PartLayout.BlockOf(turret, zone, turret ? into * (point - PartLayout.TurretPivot) : point) });
            PartLayout.Along(point - way * rules.ReachOutside, way, rules.ReachOutside + .3f, turretYaw, true, _line);
            foreach (var part in _line) Parts.Damage(part, 1);
            if (result.Outcome != HitOutcome.Penetrated) return false;
            Penetrations++;
            PartLayout.Along(point, way, rules.ReachInside, turretYaw, false, _line);
            foreach (var part in _line.Take(rules.PartsPerPenetration))
            {
                Parts.Damage(part, result.PenetrationMm >= result.EffectiveMm * rules.Overmatch ? 2 : 1);
                Rack |= part == VehiclePart.AmmoRack;
            }
            return true;
        }

        static bool Enter(Vector3 from, Vector3 way, Vector3 min, Vector3 max, out float at, out Vector3 normal)
        {
            at = 0;
            normal = Vector3.zero;
            var leave = float.MaxValue;
            for (var axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(way[axis]) < 1e-6f)
                {
                    if (from[axis] < min[axis] || from[axis] > max[axis]) return false;
                    continue;
                }
                float a = (min[axis] - from[axis]) / way[axis], b = (max[axis] - from[axis]) / way[axis];
                if (Mathf.Min(a, b) > at)
                {
                    at = Mathf.Min(a, b);
                    normal = Vector3.zero;
                    normal[axis] = -Mathf.Sign(way[axis]);
                }
                leave = Mathf.Min(leave, Mathf.Max(a, b));
            }
            return at > 0 && at <= leave;
        }
    }

    /// <returns>Penetrations per 10 hits, hits until the enemy rules would call it out, share that ended only by the number of penetrations.</returns>
    static (float per10, float hits, float byCount, float byRack, float byParts) Fight(VehicleBuild build, CombatRules rules, AmmoType ammo, float mm, float limit, System.Random random)
    {
        float R() => (float)random.NextDouble() * 2 - 1;
        int hits = 0, through = 0, count = 0, rack = 0, parts = 0;
        for (var duel = 0; duel < Duels; duel++)
        {
            var tank = new Tank { Armor = new ArmorState(build, rules), Parts = new PartsState(rules) };
            float distance = 450 + 350 * R(), yaw = 60 * R();
            for (var i = 0; i < MostHits; i++)
            {
                var way = Quaternion.Euler(0, yaw + 180 + 5 * R(), 0) * Vector3.forward; // the turret keeps facing the shooter
                var aim = new Vector3(0, 1.3f, 0) + Quaternion.LookRotation(way) * new Vector3(R() * 3, R() * 1.1f, 0);
                var hit = tank.Hit(rules, new Shot { Ammo = ammo, PenetrationMm = mm, Distance = distance }, aim - way * 20, way, yaw);
                if (hit == null) continue;
                hits++;
                if (hit.Value) through++;
                if (!KnockOut.EnemyIsOut(tank.Parts, tank.Penetrations, tank.Rack, limit)) continue;
                if (tank.Rack) rack++;
                else if (!tank.Parts.CannonWorks && !tank.Parts.CanDrive) parts++;
                else count++;
                break;
            }
        }
        return (10f * through / hits, (float)hits / Duels, 100f * count / Duels, 100f * rack / Duels, 100f * parts / Duels);
    }

    public static string Run()
    {
        var rules = AssetDatabase.LoadAssetAtPath<CombatRules>("Assets/Game/Data/CombatRules.asset");
        var tank = AssetDatabase.LoadAssetAtPath<VehicleSpec>("Assets/Game/Data/PlayerTank.asset");
        var gun = AssetDatabase.LoadAssetAtPath<WeaponSpec>("Assets/Game/Data/Enemies/EnemyTankGun.asset");
        var text = new StringBuilder("| Sestava | Hmotnost | Nejvyšší rychlost | Tank: průrazů na 10 zásahů | Tank: zásahů do vyřazení | Raketa: průrazů na 10 | Raketa: zásahů do vyřazení |\n|---|---|---|---|---|---|---|\n");
        foreach (var name in new[] { "1_Basic", "2_Alloy", "3_Steel", "4_Composite", "5_SteelEra" })
        {
            var build = AssetDatabase.LoadAssetAtPath<BuildPreset>($"Assets/Game/Data/Builds/{name}.asset").Build;
            var shell = Fight(build, rules, AmmoType.ArmorPiercing, gun.PenetrationMm[(int)AmmoType.ArmorPiercing], rules.PenetrationsToKnockOut, new System.Random(1));
            var missile = Fight(build, rules, AmmoType.Missile, 320, rules.PenetrationsToKnockOut, new System.Random(2));
            var mass = build.MassKg(rules);
            text.AppendLine($"| {name} | {mass / 1000:0.0} t | {tank.TopSpeedAt(mass):0} km/h | {shell.per10:0.0} | {shell.hits:0.0} | {missile.per10:0.0} | {missile.hits:0.0} |");
        }
        text.AppendLine().AppendLine("Jak končí nepřátelský tank (základní ocel) při střelbě hráče:").AppendLine().AppendLine("| Limit průrazů | Munice | Jen počtem průrazů | Sklad munice | Kanón a pohyb | Zásahů do vyřazení |").AppendLine("|---|---|---|---|---|---|");
        foreach (var limit in new[] { 3f, 4f, 5f })
            foreach (var (ammo, mm, label) in new[] { (AmmoType.ArmorPiercing, 200f, "průbojná"), (AmmoType.Heat, 240f, "kumulativní") })
            {
                var end = Fight(new VehicleBuild(), rules, ammo, mm, limit, new System.Random(3));
                text.AppendLine($"| {limit:0} | {label} | {end.byCount:0} % | {end.byRack:0} % | {end.byParts:0} % | {end.hits:0.0} |");
            }
        System.IO.File.WriteAllText("Temp/duels.md", text.ToString());
        return "done";
    }
}
