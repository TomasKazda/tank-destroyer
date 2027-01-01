using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TankDestroyer.Tests
{
    public class CreditsTests
    {
        static readonly string[] Ours = { "House", "Bridge", "Barrier", "Site", "Ruin" };

        [Test] public void Origin_of_every_picture_and_model_of_the_landscape_is_written_down()
        {
            var credits = File.ReadAllText("Assets/CREDITS.md");
            var missing = new[] { "Textures", "Models" }.SelectMany(d => Directory.GetFiles("Assets/Art/Environment/" + d)).Where(f => !f.EndsWith(".meta") && !f.EndsWith(".prefab")).Select(Path.GetFileNameWithoutExtension)
                .Where(n => !Ours.Any(n.StartsWith) && !credits.Contains(n) && !credits.Contains(n.Split('_')[0] + "_*")).ToArray();
            CollectionAssert.IsEmpty(missing);
        }

        [Test] public void Font_of_the_screen_has_its_licence()
        { StringAssert.Contains("Roboto Condensed", File.ReadAllText("Assets/CREDITS.md")); Assert.IsTrue(File.Exists("Assets/Game/Fonts/RobotoCondensed - OFL.txt")); StringAssert.Contains("RobotoCondensed", File.ReadAllText("AgentScripts/BuildPlayer.cs")); }

        [Test] public void Original_recordings_are_not_in_the_project() => Assert.IsEmpty(Directory.GetFiles("Assets", "*.mp3", SearchOption.AllDirectories));

        [Test] public void No_screen_uses_the_old_yellow() => CollectionAssert.IsEmpty(Directory.GetFiles("Assets/Game/Runtime", "*.cs", SearchOption.AllDirectories).Where(f => File.ReadAllText(f).Contains("Accent")));
    }
}
