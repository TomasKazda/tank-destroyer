using System.Collections;
using System.Linq;
using NUnit.Framework;
using TankDestroyer.Core;
using TankDestroyer.Game;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace TankDestroyer.Tests
{
    /// <summary>The screens of the base and a simulated mouse.</summary>
    public abstract class ScreenTest : InputTest
    {
        protected static BaseScreens Screens => Object.FindAnyObjectByType<BaseScreens>();
        protected static string Shown => string.Join("\n", Object.FindObjectsByType<TMP_Text>().Select(t => t.text));

        protected IEnumerator Open()
        { GameSession.Reset(); Time.timeScale = 1; UnityEngine.InputSystem.InputSystem.settings.backgroundBehavior = UnityEngine.InputSystem.InputSettings.BackgroundBehavior.IgnoreFocus; yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Game/Scenes/Base.unity", new LoadSceneParameters(LoadSceneMode.Single)); yield return Ready(); }

        [TearDown] public override void TearDown()
        {
            GameSession.Reset(); base.TearDown(); var last = SceneManager.GetActiveScene(); if (!last.path.StartsWith("Assets/Game/Scenes")) return; SceneManager.CreateScene("Empty" + Time.frameCount); SceneManager.UnloadSceneAsync(last);
        }

        protected static IEnumerator Ready() { for (var until = Time.realtimeSinceStartup + .4f; Time.realtimeSinceStartup < until;) yield return null; }
        protected static Button Find(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name == name);

        protected IEnumerator Click(string name, int times = 1)
        {
            var button = Find(name); Assert.IsNotNull(button, $"{name} is not among {string.Join(", ", Object.FindObjectsByType<Button>().Select(b => b.name))}"); Devices.Set(Mouse.position, (Vector2)((RectTransform)button.transform).TransformPoint(((RectTransform)button.transform).rect.center)); yield return null; yield return null;
            for (var i = 0; i < times; i++) { Devices.Press(Mouse.leftButton); yield return null; Devices.Release(Mouse.leftButton); yield return null; }
            yield return Ready();
        }

        protected IEnumerator InMission() { for (var i = 0; i < 600 && !(Object.FindAnyObjectByType<MissionDirector>() is { Mission: not null }); i++) yield return null; Director = Object.FindAnyObjectByType<MissionDirector>(); Assert.IsNotNull(Director, "mission did not start"); Time.timeScale = 20; yield return Seconds(1); }
        protected MissionDirector Director;
        protected IEnumerator BackAtBase() { for (var i = 0; i < 3000 && !Screens; i++) yield return null; Assert.IsNotNull(Screens, "base did not open"); yield return Ready(); }

        protected IEnumerator StartMission(string card) { yield return Click(card); yield return Click("Go"); Assert.AreEqual(BaseScreens.Page.Briefing, Screens.Current); yield return Click("Start"); yield return InMission(); }

        protected static string Folder(string name) { var folder = "Temp/SaveTests/" + name; if (System.IO.Directory.Exists(folder)) System.IO.Directory.Delete(folder, true); return SaveFile.Folder = folder; }
    }
}
