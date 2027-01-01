using System.Collections;
using System.IO;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace TankDestroyer.Tests
{
    /// <summary>Not a test: pictures of every seat from the real mission for a person to look at, in Temp/hud. Runs only when asked for by name.</summary>
    [Explicit]
    public class HudPictures : ScreenTest
    {
        static IEnumerator Save(string name) { yield return Frame(); yield return new WaitForEndOfFrame(); var picture = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes($"Temp/hud/{name}.png", picture.EncodeToPNG()); Object.Destroy(picture); }

        IEnumerator Seats(string name, Language language = Language.Czech, int width = 1920, int height = 1080)
        {
            Directory.CreateDirectory("Temp/hud"); PlayModeWindow.SetCustomRenderingResolution((uint)width, (uint)height, "hud"); Speak(language); SettingsFile.Current.Tips = false;
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); yield return Save(name + "-zakladna"); yield return StartMission("Card_HoldTheBridge"); Time.timeScale = 1;
            var station = Director.Player.GetComponent<CrewStation>(); var tank = station.transform; var health = Director.Player; if (!station.GetComponent<TankChassis>().Engine.IsOn) station.GetComponent<TankChassis>().Engine.Toggle();
            var place = tank.position + tank.forward * 160 + tank.right * 12; Physics.Raycast(place + Vector3.up * 80, Vector3.down, out var ground, 200); var enemy = Track(Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/EnemyTank.prefab"), ground.point + Vector3.up * .1f, tank.rotation * Quaternion.Euler(0, 90, 0))).GetComponent<EnemyVehicle>(); enemy.Passive = true;
            yield return new WaitForSeconds(2); yield return Save(name + "-ridic"); station.SwitchTo(CrewRole.Gunner); yield return null; station.GetComponent<CameraRig>().LookAt(enemy.AimPoint); yield return new WaitForSeconds(3); yield return Save(name + "-strelec");
            station.GetComponent<AutoDriver>().TryAddWaypoint(tank.position + tank.forward * 60); station.SwitchTo(CrewRole.Navigator); yield return new WaitForSeconds(1); yield return Save(name + "-mapa"); station.ToggleNavigatorView(); yield return null; station.GetComponent<CameraRig>().LookAt(enemy.AimPoint); yield return new WaitForSeconds(2); yield return Save(name + "-periskop");
            health.Parts.Damage(VehiclePart.RightTrack, 1); health.Parts.Damage(VehiclePart.Cannon, 2); health.Parts.Damage(VehiclePart.Optics, 1); station.SwitchTo(CrewRole.Driver); yield return new WaitForSeconds(1); yield return Save(name + "-poskozeny"); station.SwitchTo(CrewRole.Gunner); yield return new WaitForSeconds(.5f); yield return Save(name + "-poskozeny-strelec");
        }

        /// <summary>An open place around the tank where the whole enemy is seen from the gun and from the periscope.</summary>
        static Vector3 OpenPlace(Transform tank, float metres, float from, float to)
        {
            for (var more = 0; more <= 60; more += 10) for (var deg = from; deg <= to; deg += 3)
            {
                var at = tank.position + Quaternion.Euler(0, deg, 0) * tank.forward * (metres + more); if (!Physics.Raycast(at + Vector3.up * 80, Vector3.down, out var ground, 200) || ground.normal.y < .97f || Mathf.Abs(ground.point.y - tank.position.y) > 4) continue;
                var clear = true; foreach (var eye in new[] { 2.2f, 5f }) foreach (var side in new[] { -4f, 0, 4f }) clear &= !Physics.Linecast(tank.position + Vector3.up * eye + tank.forward * 6, ground.point + Vector3.up * 1.2f + Quaternion.Euler(0, deg + 90, 0) * tank.forward * side); if (clear) return ground.point;
            }
            Assert.Fail($"no open place at {metres} m"); return default;
        }

        static EnemyVehicle Put(string name, Transform tank, Vector3 at, float yaw) { var enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Prefabs/{name}.prefab"), at + Vector3.up * .1f, tank.rotation * Quaternion.Euler(0, yaw, 0)).GetComponent<EnemyVehicle>(); enemy.Passive = true; return enemy; }

        /// <summary>English pictures for the page of the game.</summary>
        [UnityTest] public IEnumerator Store()
        {
            Directory.CreateDirectory("Temp/hud"); PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "hud"); Speak(Language.English); SettingsFile.Current.Tips = false; PictureQuality.Use(Quality.Full); GameVersion.InEditor = "0.2.0"; /* the version the pictures go with */
            yield return Open(); yield return Click("NewGame"); yield return Click("ToBase"); GameSession.Campaign.Spend(-3000); Screens.Workshop.Open(WorkshopTab.Armor); Screens.Show(BaseScreens.Page.Workshop); yield return Save("store-5-workshop"); Screens.Show(BaseScreens.Page.Base); yield return Ready(); yield return StartMission("Card_HoldTheBridge"); Time.timeScale = 1;
            var station = Director.Player.GetComponent<CrewStation>(); var tank = station.transform; var rig = station.GetComponent<CameraRig>(); var chassis = station.GetComponent<TankChassis>(); if (!chassis.Engine.IsOn) chassis.Engine.Toggle(); var crew = station.GetComponent<AutoGunner>(); crew.Choose(FireMode.Defend);
            var near = Put("EnemyTank", tank, OpenPlace(tank, 150, -60, 60), 60); var far = Put("EnemyScout", tank, OpenPlace(tank, 210, -60, 60), 120); yield return new WaitForSeconds(2);
            chassis.Engine.ShiftMode(1); Devices.Press(Keys.wKey); yield return new WaitForSeconds(4.5f); yield return Save("store-1-driver"); Devices.Release(Keys.wKey); Devices.Press(Keys.spaceKey); yield return new WaitForSeconds(2); Devices.Release(Keys.spaceKey);
            var skills = station.Skills; var level = skills.GunnerZoomLevel; skills.GunnerZoomLevel = 2; station.SwitchTo(CrewRole.Gunner); yield return null; Devices.Set(Mouse.scroll, new Vector2(0, 1)); yield return null; Devices.Set(Mouse.scroll, Vector2.zero); yield return null; Devices.Set(Mouse.scroll, new Vector2(0, 1)); yield return null; Devices.Set(Mouse.scroll, Vector2.zero); station.GetComponent<TankTurret>().CycleAmmo(1); for (var t = 0f; t < 9; t += Time.deltaTime) { rig.LookAt(near.AimPoint); yield return null; } yield return Save("store-2-gunner"); Devices.Press(Mouse.leftButton); yield return null; yield return null; Devices.Release(Mouse.leftButton); for (var t = 0f; t < .55f; t += Time.deltaTime) { rig.LookAt(near.AimPoint); yield return null; } yield return Save("store-2-hit"); skills.GunnerZoomLevel = level; crew.Choose(FireMode.HoldFire);
            station.SwitchTo(CrewRole.Navigator); station.Marks.Toggle(near.Id); var driver = station.GetComponent<AutoDriver>(); foreach (var (x, z) in new[] { (30f, 50f), (60f, 20f) }) driver.TryAddWaypoint(tank.TransformPoint(x, 0, z)); yield return new WaitForSeconds(1.5f); yield return Save("store-3-map"); station.Orders.ClearRoute();
            station.ToggleNavigatorView(); yield return null; yield return Tap(Mouse.rightButton); for (var t = 0f; t < 9; t += Time.deltaTime) { rig.LookAt(near.AimPoint); yield return null; } /* until the messages are gone */ yield return Save("store-4-periscope");
            Director.Player.Parts.Damage(VehiclePart.LeftTrack, 1); Director.Player.Parts.Damage(VehiclePart.Optics, 2); Director.Player.Parts.Damage(VehiclePart.MachineGun, 1); station.SwitchTo(CrewRole.Driver); yield return new WaitForSeconds(1); yield return Save("store-6-damage"); Object.Destroy(near.gameObject); Object.Destroy(far.gameObject);
        }

        [UnityTest] public IEnumerator Pages()
        {
            Directory.CreateDirectory("Temp/hud"); PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "hud"); Speak(Language.Czech); yield return Open(); yield return Save("s-menu"); yield return Click("NewGame"); GameSession.Campaign.Spend(-3000);
            foreach (BaseScreens.Page page in System.Enum.GetValues(typeof(BaseScreens.Page))) { if (page.ToString() is "Debriefing" or "Settings") continue; Screens.Show(page); yield return Save("s-" + page); }
            foreach (WorkshopTab tab in System.Enum.GetValues(typeof(WorkshopTab))) { Screens.Workshop.Open(tab); Screens.Show(BaseScreens.Page.Workshop); yield return Save("s-dilna-" + tab); }
            Screens.Show(BaseScreens.Page.Base); yield return Ready(); yield return StartMission("Card_HoldTheBridge"); Time.timeScale = 1; var station = Director.Player.GetComponent<CrewStation>(); yield return Tap(Keys.cKey); yield return Tap(Keys.f1Key); yield return Save("s-napoveda"); yield return Tap(Keys.f1Key); Director.Player.Parts.Damage(VehiclePart.LeftTrack, 2); Director.Player.Parts.Damage(VehiclePart.Optics, 2); Devices.Press(Keys.rKey); yield return new WaitForSeconds(.8f); yield return Save("s-oprava"); Devices.Release(Keys.rKey); yield return null; yield return Tap(Keys.escapeKey); yield return Ready(); yield return Save("s-pauza"); yield return Click("Settings"); yield return Save("s-nastaveni");
        }

        [UnityTest] public IEnumerator Czech() { yield return Seats("cs"); }
        [UnityTest] public IEnumerator Languages([Values(Language.English, Language.Russian, Language.Ukrainian)] Language language) { yield return Seats(language.ToString().ToLowerInvariant(), language); }
        [UnityTest] public IEnumerator Sizes([Values(1728, 1440, 2560)] int width) { yield return Seats("sirka-" + width, width: width); }
    }
}
