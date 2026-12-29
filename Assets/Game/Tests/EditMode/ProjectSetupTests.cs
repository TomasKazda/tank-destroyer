using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace TankDestroyer.Tests
{
    public class ProjectSetupTests
    {
        [Test]
        public void Core_does_not_reference_game_or_packages()
        {
            var refs = Assembly.Load("TankDestroyer.Core").GetReferencedAssemblies().Select(a => a.Name);
            // Unity.Scripting ships inside the engine next to UnityEngine.CoreModule, it is not a package.
            Assert.That(refs.Where(n => n != "Unity.Scripting"),
                Has.None.Matches<string>(n => n == "TankDestroyer.Game" || n.StartsWith("Unity.")));
        }

        [Test]
        public void Game_has_its_own_icon_in_every_size()
        {
            var target = UnityEditor.Build.NamedBuildTarget.Standalone;
            var icons = UnityEditor.PlayerSettings.GetIcons(target, UnityEditor.IconKind.Any);
            Assert.IsNotEmpty(icons);
            Assert.That(icons, Has.None.Null);
            CollectionAssert.AreEqual(UnityEditor.PlayerSettings.GetIconSizes(target, UnityEditor.IconKind.Any), icons.Select(i => i.width));
        }

        [Test]
        public void Navigation_plans_for_a_tank_not_a_person()
        {
            var agent = UnityEngine.AI.NavMesh.GetSettingsByID(0);
            Assert.GreaterOrEqual(agent.agentRadius, 2.2f);
            Assert.LessOrEqual(agent.agentSlope, 30);
        }
    }
}
