using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    public class LoadoutTests : EnemyTest
    {
        static readonly int[] Stock = { 30, 8, 8, 1500, 0 };
        CampaignState _state; GarageRules _prices;

        [SetUp] public override void SetUp()
        { base.SetUp(); _prices = ScriptableObject.CreateInstance<GarageRules>(); _state = new CampaignState(ScriptableObject.CreateInstance<EconomyRules>(), Stock, _prices, AssetDatabase.LoadAssetAtPath<CombatRules>("Assets/Game/Data/CombatRules.asset")); var rich = ScriptableObject.CreateInstance<MissionDefinition>(); rich.TextKey = "x"; rich.Reward = 100000; _state.Begin(rich); _state.Finish(new MissionResult { End = MissionEnd.Success }, VehicleCondition.Fresh(Stock)); }

        void Buy(ItemKind kind, int index = 0, int times = 1) { for (var i = 0; i < times; i++) Assert.AreEqual(BuyResult.Ok, _state.Buy(new Item(kind, index)), $"{kind} {index}"); }
        void Apply(VehicleCondition condition = null) => Loadout.Apply(Health, _state.Garage, condition ?? VehicleCondition.Fresh(Stock), _prices);

        [UnityTest] public IEnumerator Armor_add_ons_and_weight_come_from_the_garage()
        {
            yield return Field(); Buy(ItemKind.Level, times: 3); Buy(ItemKind.Material, 0); Buy(ItemKind.Thickness, (int)ArmorZone.TurretFront, 2); Buy(ItemKind.Era, (int)ArmorZone.HullLeft); Buy(ItemKind.Aps); Buy(ItemKind.Camouflage); var tank = VehicleCondition.Fresh(Stock); tank.Parts[(int)VehiclePart.Optics] = PartStatus.Damaged; tank.Zones[0] = .8f; tank.Ammo[1] = 3; Apply(tank);
            Assert.AreEqual(ArmorMaterial.Alloy, Health.Build.Material); Assert.AreEqual(3, Health.Build.Thickness[(int)ArmorZone.TurretFront]); Assert.IsTrue(Health.Armor.HasEra(ArmorZone.HullLeft, 0)); Assert.AreEqual(3, Station.GetComponent<ActiveProtection>().Charges); Assert.IsTrue(Station.GetComponent<VehicleSignature>().Current.Camouflage); Assert.AreEqual(_state.Garage.Build.MassKg(Health.Rules), Tank.GetComponent<Rigidbody>().mass, 1);
            Assert.AreEqual(.8f, Health.Armor.Condition(ArmorZone.HullFront), .001f); Assert.AreEqual(PartStatus.Damaged, Health.Parts[VehiclePart.Optics]); Assert.AreEqual(3, Turret.Ammo.Count(AmmoType.Heat));
        }

        [UnityTest] public IEnumerator Higher_level_shoots_through_more_and_pulls_better()
        {
            yield return Field(CrewRole.Driver); Tank.Engine.ShiftMode(1); float seconds = 0; IEnumerator Run() { Tank.transform.position = Tank.GetComponent<Rigidbody>().position = Vector3.up * .05f; Tank.GetComponent<Rigidbody>().linearVelocity = Vector3.zero; yield return Seconds(1); Crew.enabled = false; Tank.Input = new DriveInput { Throttle = 1 }; for (seconds = 0; Tank.SpeedKmh < 35 && seconds < 30; seconds += Dt) yield return new WaitForFixedUpdate(); Crew.enabled = true; }
            Apply(); Assert.IsFalse(Tank.ElectricDrive); yield return Run(); var basic = seconds; Buy(ItemKind.Level, times: 3); Apply(); Assert.IsTrue(Tank.ElectricDrive); Assert.AreEqual(1.25f, Tank.EngineBoost); yield return Run(); Assert.Less(seconds, basic * .95f, $"{basic} s before"); Assert.AreEqual(1.3f, Turret.PenetrationFactor);
            var enemy = Enemy("EnemyTank", new Vector3(0, 0, 60)); enemy.Path = new Vector3[0]; Shot last = default; Health.enabled = true; var wall = Target(new Vector3(0, 0, 30)); Station.SwitchTo(CrewRole.Gunner); Station.GetComponent<CameraRig>().LookAt(wall.AimPoint); Time.timeScale = 5; yield return Frame(); yield return Seconds(2); yield return Tap(Mouse.leftButton); yield return Seconds(.5f); last = wall.LastShot; Assert.AreEqual(260, last.PenetrationMm, .5f);
        }

        [UnityTest] public IEnumerator Training_changes_only_this_crew()
        {
            yield return Field(CrewRole.Navigator); var shared = AssetDatabase.LoadAssetAtPath<CrewSkills>("Assets/Game/Data/CrewSkills.asset"); Buy(ItemKind.Training, (int)CrewRole.Gunner, 2); Buy(ItemKind.Training, (int)CrewRole.Navigator); Apply(); Assert.AreEqual(3, Station.Skills.GunnerLevel); Assert.AreEqual(2, Station.Skills.GunnerZoomLevel); Assert.AreEqual(2, Station.Skills.NavigatorLevel); Assert.AreEqual(1, Station.Skills.DriverLevel); Assert.AreEqual(1, shared.GunnerLevel); Assert.AreEqual(0, shared.GunnerZoomLevel);
            CollectionAssert.AreEqual(new[] { 450f, 540f, 630f }, shared.NavigatorRange.Select(s => Mathf.Round(AutoNavigator.BaseSpotRange * s))); yield return Seconds(.1f); Assert.AreEqual(shared.GunnerSpread[2], Turret.SpreadFactor, .001f);
        }

        [UnityTest] public IEnumerator Slats_of_each_zone_are_seen_only_where_they_are()
        {
            var tank = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/PlayerTankDetailed.prefab"))); yield return null; Health = tank.GetComponent<VehicleHealth>(); string Seen() => string.Join(" ", tank.GetComponentsInChildren<Renderer>().Where(r => r.enabled && r.name.StartsWith("Slat_Hull")).Select(r => r.name).OrderBy(n => n));
            Assert.AreEqual("", Seen()); Buy(ItemKind.Slats, (int)ArmorZone.HullLeft); Buy(ItemKind.Slats, (int)ArmorZone.HullRear); Apply(); Assert.AreEqual("Slat_HullLeft Slat_HullRear", Seen());
            foreach (var (name, zone) in new[] { ("Slat_HullLeft", new Vector3(-1, 0, 0)), ("Slat_HullRear", new Vector3(0, 0, -1)) }) { var at = tank.transform.InverseTransformPoint(tank.GetComponentsInChildren<Renderer>().Single(r => r.name == name).bounds.center); Assert.Greater(Vector3.Dot(at, zone), 1.5f, name); }
        }
    }
}
