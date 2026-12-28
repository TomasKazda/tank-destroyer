using System.IO;
using NUnit.Framework;
using TankDestroyer.Core;
using UnityEditor;
using UnityEngine;

namespace TankDestroyer.Tests
{
    public class PlayLogTests
    {
        static readonly TextTable Texts = TextTable.Parse(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Data/texts.csv").text);

        [Test] public void Lines_carry_the_time_and_keep_their_order()
        { var log = new PlayLogBook(Texts); Assert.AreEqual("[00:00] Mise: Najdi a znič", log.Line(0, "Mise: Najdi a znič")); Assert.AreEqual("[12:05] Konec", log.Line(725.4f, "Konec")); }

        [Test] public void Time_in_roles_is_summed_up()
        {
            var log = new PlayLogBook(Texts); log.StartMission(100, CrewRole.Driver); log.SwitchRole(130, CrewRole.Gunner); log.SwitchRole(190, CrewRole.Driver); log.SwitchRole(200, CrewRole.Navigator); log.SwitchRole(200, CrewRole.Navigator);
            Assert.AreEqual("Čas v rolích: řidič 0:40, střelec 1:00, navigátor 0:20. Přepnutí: 3, nejvíc v jedné roli 50 %", log.RolesUntil(220)); log.StartMission(300, CrewRole.Driver); Assert.AreEqual("Čas v rolích: řidič 0:10, střelec 0:00, navigátor 0:00. Přepnutí: 0, nejvíc v jedné roli 100 %", log.RolesUntil(310));
        }

        [Test] public void File_that_cannot_be_written_stops_nothing()
        { Assert.IsFalse(PlayLogBook.TryAppend("Z:\\nowhere\\<bad>|name\\log.txt", "x")); var path = Path.Combine(Path.GetTempPath(), "tank-log-test", "a.txt"); Assert.IsTrue(PlayLogBook.TryAppend(path, "první")); Assert.IsTrue(PlayLogBook.TryAppend(path, "druhá")); StringAssert.StartsWith("první", File.ReadAllText(path)); StringAssert.Contains("druhá", File.ReadAllText(path)); Directory.Delete(Path.GetDirectoryName(path), true); }
    }
}
