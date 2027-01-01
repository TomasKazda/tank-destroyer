using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using TankDestroyer.Editor;

namespace TankDestroyer.Tests
{
    /// <summary>0.X.Y: X = branches merged into main that changed the game, Y = commits since the last of them. In a small repository of its own.</summary>
    public class VersionTests
    {
        string _folder;

        [SetUp] public void SetUp() { _folder = Path.GetFullPath("Temp/VersionTests/" + System.Guid.NewGuid().ToString("N")); Directory.CreateDirectory(_folder); }

        void Git(string arguments)
        {
            using var git = Process.Start(new ProcessStartInfo("git", "-c user.name=Test -c user.email=test@example.com -c commit.gpgsign=false " + arguments) { WorkingDirectory = _folder, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
            git.StandardOutput.ReadToEnd(); var error = git.StandardError.ReadToEnd(); git.WaitForExit(); Assert.AreEqual(0, git.ExitCode, $"{arguments}: {error}");
        }
        int _commits;
        void Commit(string file = "Assets/Game/Runtime/Tank.cs")
        { var path = Path.Combine(_folder, file); Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(path, "" + _commits); Git("add -A"); Git("commit -q -m " + _commits++); }
        string Version => GitVersion.Of(_folder);

        [Test] public void Commits_and_merges_are_counted()
        {
            Git("init -q -b main"); Commit(); Assert.AreEqual("0.0.1", Version); Commit(); Assert.AreEqual("0.0.2", Version);
            Git("switch -q -c hud"); Commit(); Assert.AreEqual("0.0.3", Version); Git("switch -q main"); Git("merge -q --no-ff -m m hud"); Assert.AreEqual("0.1.0", Version); Commit(); Assert.AreEqual("0.1.1", Version);
            Git("switch -q -c other"); Commit(); Commit(); Assert.AreEqual("0.1.3", Version, "a branch goes on from main"); Git("switch -q main"); Git("merge -q --no-ff -m m other"); Assert.AreEqual("0.2.0", Version);
        }

        [TestCase("docs/release.md")] [TestCase("AgentScripts/pack.py")] [TestCase("Assets/Game/Editor/GitVersion.cs")] [TestCase("Assets/Game/Tests/EditMode/VersionTests.cs")]
        public void Branch_that_leaves_the_game_alone_is_no_new_version(string file)
        {
            Git("init -q -b main"); Commit(); Git("switch -q -c hud"); Commit(); Git("switch -q main"); Git("merge -q --no-ff -m m hud"); Assert.AreEqual("0.1.0", Version);
            Git("switch -q -c tools"); Commit(file); Git("switch -q main"); Git("merge -q --no-ff -m m tools"); Assert.AreEqual("0.1.2", Version, "the commit and the merge"); Git("switch -q -c game"); Commit(file); Commit("ProjectSettings/Quality.asset"); Git("switch -q main"); Git("merge -q --no-ff -m m game"); Assert.AreEqual("0.2.0", Version);
        }

        [Test] public void Taking_main_into_a_branch_is_no_new_version()
        {
            Git("init -q -b main"); Commit(); Git("switch -q -c long"); Commit(); Git("switch -q main"); Commit("Assets/Game/Runtime/Other.cs"); Git("switch -q long"); Git("merge -q --no-ff -m m main"); StringAssert.StartsWith("0.0.", Version); Git("switch -q main"); Git("merge -q --no-ff -m m long"); Assert.AreEqual("0.1.0", Version);
        }

        [Test] public void Without_a_repository_there_is_no_version() => Assert.IsNull(GitVersion.Of(Path.GetTempPath()));
        [Test] public void This_project_has_one() => StringAssert.IsMatch(@"^0\.\d+\.\d+$", GitVersion.Of("."));
    }
}
