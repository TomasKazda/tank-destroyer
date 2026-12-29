using NUnit.Framework;
using TankDestroyer.Core;
using static TankDestroyer.Core.AmmoType;

namespace TankDestroyer.Tests
{
    public class AmmoRackTests
    {
        static AmmoRack Rack(int ap = 30, int heat = 8, int he = 8, int mg = 1500) => new(new[] { ap, heat, he, mg, 0 });

        static int ShootAll(AmmoRack rack, TargetKind kind, bool marked)
        {
            var shots = 0;
            while (rack.BestFor(kind, marked, 600) is { } ammo && shots < 100) { rack.Select(ammo); Assert.IsTrue(rack.TryUse(ammo)); shots++; }
            return shots;
        }

        [Test] public void Crew_leaves_15_free_shells()
        {
            var rack = Rack(); Assert.AreEqual(15, ShootAll(rack, TargetKind.Tank, false)); Assert.AreEqual(15, rack.Count(ArmorPiercing)); Assert.AreEqual(8, rack.Count(Heat));
            Assert.AreEqual(23, ShootAll(rack, TargetKind.Tank, true)); Assert.AreEqual(0, rack.Count(ArmorPiercing));
        }

        [Test] public void Marked_only_ammo_is_not_used_on_unmarked()
        {
            var rack = Rack(); Assert.AreEqual(ArmorPiercing, rack.BestFor(TargetKind.Tank, false, 300)); Assert.AreEqual(Heat, rack.BestFor(TargetKind.Tank, true, 300));
            Assert.AreEqual(HighExplosive, rack.BestFor(TargetKind.Structure, true, 300)); rack.SetPermission(Heat, CrewUse.Yes); Assert.AreEqual(Heat, rack.BestFor(TargetKind.Tank, false, 300));
        }

        [Test] public void Forbidden_ammo_is_never_used()
        {
            var rack = Rack(); rack.SetPermission(ArmorPiercing, CrewUse.No); rack.SetPermission(Heat, CrewUse.No);
            Assert.IsNull(rack.BestFor(TargetKind.Tank, true, 300)); Assert.IsNull(rack.BestFor(TargetKind.Tank, false, 300));
        }

        [Test] public void Light_target_gets_the_machine_gun_up_close()
        {
            var rack = Rack(); Assert.AreEqual(MachineGun, rack.BestFor(TargetKind.Light, false, 500)); Assert.AreEqual(ArmorPiercing, rack.BestFor(TargetKind.Light, false, 501));
            Assert.AreEqual(ArmorPiercing, Rack(mg: 0).BestFor(TargetKind.Light, false, 100));
        }

        [Test] public void Lose_never_goes_below_zero()
        {
            var rack = Rack(1); for (var i = 0; i < 20; i++) rack.Lose(.3f);
            foreach (var type in new[] { ArmorPiercing, Heat, HighExplosive, MachineGun }) Assert.GreaterOrEqual(rack.Count(type), 0);
            Assert.AreEqual(0, rack.Count(ArmorPiercing)); var full = Rack(); full.Lose(.3f); Assert.AreEqual(21, full.Count(ArmorPiercing)); Assert.AreEqual(1050, full.Count(MachineGun));
        }

        [Test] public void SelectNext_skips_empty_types()
        {
            var rack = Rack(heat: 0); Assert.AreEqual(ArmorPiercing, rack.Loaded); rack.SelectNext(1); Assert.AreEqual(HighExplosive, rack.Loaded);
            rack.SelectNext(1); Assert.AreEqual(ArmorPiercing, rack.Loaded); rack.SelectNext(-1); Assert.AreEqual(HighExplosive, rack.Loaded);
            var empty = Rack(0, 0, 0); empty.SelectNext(1); Assert.AreEqual(ArmorPiercing, empty.Loaded); Assert.IsFalse(empty.TryUse(empty.Loaded));
        }

        [Test] public void New_rack_keeps_what_the_crew_may_use_and_what_is_loaded()
        {
            var old = Rack(); old.SetPermission(Heat, CrewUse.Yes); old.SetPermission(HighExplosive, CrewUse.No); old.Select(Heat); var rack = Rack(); rack.Keep(old);
            Assert.AreEqual(CrewUse.Yes, rack.Permission(Heat)); Assert.AreEqual(CrewUse.No, rack.Permission(HighExplosive)); Assert.AreEqual(Heat, rack.Loaded); var none = Rack(heat: 0); none.Keep(old); Assert.AreEqual(ArmorPiercing, none.Loaded);
        }

        [Test] public void Next_type_is_loaded_when_one_runs_out()
        { var rack = Rack(heat: 1); rack.Select(Heat); Assert.IsTrue(rack.TryUse(Heat)); Assert.AreEqual(ArmorPiercing, rack.Loaded); Assert.AreEqual(0, rack.Count(Heat)); }
    }
}
