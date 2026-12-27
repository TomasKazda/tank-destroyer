using NUnit.Framework;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class ContactReportTests
    {
        static string Report(Vector3 target) => ContactReport.Format(Vector3.zero, Vector3.forward, target,
            TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text));

        [Test] public void Right() => Assert.AreEqual("Nepřítel vpravo, 300 metrů", Report(new Vector3(290, 0, 0)));
        [Test] public void Left() => Assert.AreEqual("Nepřítel vlevo, 100 metrů", Report(new Vector3(-100, 0, 20)));
        [Test] public void Back() => Assert.AreEqual("Nepřítel vzadu, 200 metrů", Report(new Vector3(20, 0, -200)));
        [Test] public void Never_zero_metres() => Assert.AreEqual("Nepřítel vpředu, 50 metrů", Report(new Vector3(0, 0, 10)));
    }
}
