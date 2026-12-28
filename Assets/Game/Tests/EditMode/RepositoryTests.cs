using System.IO;
using System.Linq;
using NUnit.Framework;

namespace TankDestroyer.Tests
{
    public class RepositoryTests
    {
        /// <summary>Git rewrites the line endings of text files; a binary file treated as text comes back damaged.</summary>
        [Test] public void Binary_assets_are_marked_as_binary_for_git()
        {
            var binary = File.ReadAllLines(".gitattributes").Where(l => l.Contains("-text") && l.Contains(".asset")).Select(l => l.Split(' ')[0].TrimStart('*')).ToArray();
            bool Text(string file) { using var s = File.OpenRead(file); return s.ReadByte() == '%' && s.ReadByte() == 'Y'; }
            CollectionAssert.IsEmpty(Directory.GetFiles("Assets", "*.asset", SearchOption.AllDirectories).Where(f => !Text(f) && !binary.Any(f.EndsWith)));
        }
    }
}
