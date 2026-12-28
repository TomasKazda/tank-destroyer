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

        [Test] public void Original_recordings_are_not_in_the_project() => Assert.IsEmpty(Directory.GetFiles("Assets", "*.mp3", SearchOption.AllDirectories));
    }
}
