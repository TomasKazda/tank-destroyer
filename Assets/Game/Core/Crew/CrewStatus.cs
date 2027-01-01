using System;

namespace TankDestroyer.Core
{
    /// <summary>Why the crew gunner leaves a threat alone.</summary>
    public enum GunnerBlock { None, CannonBroken, SavingReserve, NoAllowedAmmo, TurretStuck, TurretStuckChoose, TurretStuckForGood, NoClearShot, BarrelStuck }

    /// <summary>What is wrong with the hull and what is being done about it.</summary>
    public struct RepairView
    {
        public VehiclePart? Repairing, Broken;
        public bool Running, CanFix, Delayed;
        public float SecondsLeft;
    }

    /// <summary>One line per crew member saying what they do and why.</summary>
    public static class CrewStatus
    {
        /// <param name="ended">What kind of order lastEnd belongs to.</param>
        public static string DriverLine(ChassisSource source, DriveOrderKind order, OrderEndReason lastEnd, bool engineOn,
            TextTable t, DriveOrderKind ended = DriveOrderKind.Route, RepairView repair = default)
        {
            if (source == ChassisSource.Repair && repair.Repairing is { } mended)
            {
                if (!repair.Running) return t.Get("driver.repair.stopping");
                if (repair.Delayed) return t.Get("driver.repair", PartName(mended, "of", t), (int)Math.Ceiling(repair.SecondsLeft)) + t.Get("driver.repair.delayed");
                var then = order switch { DriveOrderKind.Route => "driver.repair.then_route", DriveOrderKind.Follow => "driver.repair.then_follow", _ => null };
                return t.Get("driver.repair", PartName(mended, "of", t), (int)Math.Ceiling(repair.SecondsLeft)) + (then == null ? "" : t.Get(then));
            }
            var justCancelled = lastEnd == OrderEndReason.ManualDrive;
            if (source is ChassisSource.Player or ChassisSource.Broken && repair.Broken is { } broken && !justCancelled)
            {
                var key = !repair.CanFix ? "driver.broken.no_kit"
                    : order == DriveOrderKind.Route ? "driver.route.broken" : order == DriveOrderKind.Follow ? "driver.follow.broken" : "driver.broken";
                return t.Get(key, PartName(broken, "disabled", t));
            }
            return t.Get(DriverKey(source, order, lastEnd, engineOn, ended));
        }

        /// <summary>Why there is nothing to mend although something is wrong.</summary>
        public static string NothingToRepair(PartsState parts)
        {
            if (!parts.Works(VehiclePart.AmmoRack)) return "repair.rack";
            foreach (VehiclePart part in Enum.GetValues(typeof(VehiclePart)))
                if (parts[part] == PartStatus.Damaged) return "repair.only_damaged";
            return "repair.nothing";
        }

        /// <param name="form">null = name, "of" = genitive, "damaged" and "disabled" = with its state.</param>
        public static string PartName(VehiclePart part, string form, TextTable t) =>
            t.Get("part." + part.ToString().ToLowerInvariant() + (form == null ? "" : "." + form));

        public static string GunnerLine(FireMode mode, bool hasTarget, bool reloading, TextTable t, GunnerBlock block = GunnerBlock.None) => t.Get(
            mode == FireMode.HoldFire ? "gunner.hold_fire"
            : hasTarget && block == GunnerBlock.TurretStuck ? "gunner.turret_stuck"
            : hasTarget && block == GunnerBlock.TurretStuckChoose ? "gunner.turret_stuck.choose"
            : hasTarget && block == GunnerBlock.TurretStuckForGood ? "gunner.turret_stuck.no_kit"
            : hasTarget && block == GunnerBlock.BarrelStuck ? "gunner.barrel_stuck"
            : hasTarget && block == GunnerBlock.NoClearShot ? "gunner.no_clear_shot"
            : hasTarget ? reloading ? "gunner.reloading" : "gunner.aiming"
            : block == GunnerBlock.CannonBroken ? "gunner.cannon_broken"
            : block == GunnerBlock.SavingReserve ? "gunner.saves_reserve"
            : block == GunnerBlock.NoAllowedAmmo ? "gunner.no_ammo"
            : mode == FireMode.FreeFire ? "gunner.searching" : "gunner.watching");

        /// <param name="spotted">How many enemies the crew sees now.</param>
        public static string NavigatorLine(bool playerOnMap, bool playerOnPeriscope, bool opticsWork, int spotted, TextTable t) =>
            (playerOnMap || playerOnPeriscope) && !opticsWork ? t.Get("navigator.no_optics")
            : playerOnMap ? t.Get("navigator.map")
            : playerOnPeriscope ? t.Get("navigator.periscope")
            : spotted > 0 ? t.Get("navigator.reports", spotted) : t.Get("gunner.watching");

        /// <summary>What is in the gun, or why it cannot fire.</summary>
        public static string LoadedLine(bool cannonWorks, AmmoType loaded, int count, float reloadSeconds, TextTable t) =>
            cannonWorks && count > 0 && reloadSeconds <= 0 ? t.Get("hud.loaded", t.Get("ammo." + loaded.ToString().ToLowerInvariant()), count) : GunLine(cannonWorks, count, reloadSeconds, t);

        /// <summary>The same without the shell, where the shell is written next to it.</summary>
        public static string GunLine(bool cannonWorks, int count, float reloadSeconds, TextTable t)
        {
            if (!cannonWorks)
            {
                var broken = PartName(VehiclePart.Cannon, "disabled", t);
                return char.ToUpper(broken[0]) + broken[1..];
            }
            return count == 0 ? t.Get("hud.no_shells") : reloadSeconds > 0 ? t.Get("hud.reload", reloadSeconds) : t.Get("hud.ready");
        }

        static string DriverKey(ChassisSource source, DriveOrderKind order, OrderEndReason lastEnd, bool engineOn, DriveOrderKind ended)
        {
            var waiting = order switch
            {
                DriveOrderKind.Route => "driver.route",
                DriveOrderKind.Follow => "driver.follow",
                _ => null
            };
            switch (source)
            {
                case ChassisSource.Repair: return "driver.repair.stopping";
                case ChassisSource.Broken: return "driver.idle";
                case ChassisSource.LastDirection: return "driver.last_direction";
                case ChassisSource.AimHull: return "driver.aim_hull";
                case ChassisSource.DefensiveTurn when lastEnd == OrderEndReason.None: return "driver.defensive_turn";
                case ChassisSource.HoldPosition: return waiting == null ? "driver.hold" : waiting + ".hold";
                case ChassisSource.EngineOff: return waiting == null ? "driver.engine_off" : waiting + ".engine_off";
                case ChassisSource.Order when waiting != null: return waiting;
                case ChassisSource.Player:
                    if (!engineOn) return "driver.engine_off";
                    if (lastEnd == OrderEndReason.ManualDrive) return EndKey(lastEnd, ended);
                    return waiting == null ? "driver.player" : "driver.player.waits";
                default: return EndKey(lastEnd, ended);
            }
        }

        static string EndKey(OrderEndReason reason, DriveOrderKind ended) => reason switch
        {
            OrderEndReason.ManualDrive => ended == DriveOrderKind.Follow ? "end.follow.manual" : "end.route.manual",
            OrderEndReason.Completed => "end.completed",
            OrderEndReason.Blocked => "end.blocked",
            OrderEndReason.TargetLost => "end.target_lost",
            OrderEndReason.TargetDestroyed => "end.target_destroyed",
            OrderEndReason.Unmarked => "end.unmarked",
            OrderEndReason.Cancelled => "end.cancelled",
            OrderEndReason.ObstacleAhead => "end.obstacle_ahead",
            _ => "driver.idle"
        };
    }
}
