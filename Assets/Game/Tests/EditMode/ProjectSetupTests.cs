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
            Assert.That(refs, Has.None.Matches<string>(n => n == "TankDestroyer.Game" || n.StartsWith("Unity.")));
        }
    }
}
