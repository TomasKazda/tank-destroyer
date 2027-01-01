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
