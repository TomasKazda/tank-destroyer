using System;
using System.Diagnostics;
using System.Linq;
using TankDestroyer.Game;
using UnityEditor;

namespace TankDestroyer.Editor
{
    /// <summary>
    /// The version 0.X.Y counted from the history, so nobody has to remember to raise it: X = branches merged into main
    /// that changed the game, Y = all commits since the last of them. Tools, tests and documents alone make no new X. A branch goes on from the version main had where the branch left it.
    /// </summary>
    public static class GitVersion
    {
        const string TheGame = "-- Assets Packages ProjectSettings \":(exclude)Assets/Game/Editor\" \":(exclude)Assets/Game/Tests\"";

        /// <summary>null = no git or no history here.</summary>
        public static string Of(string folder)
        {
            if (Git(folder, "rev-parse HEAD") is not { } head) return null;
            var main = Git(folder, "rev-parse --verify -q refs/heads/main") ?? Git(folder, "rev-parse --verify -q refs/remotes/origin/main") ?? head;
            var start = Git(folder, $"merge-base {main} HEAD") ?? head;
            var merges = (Git(folder, $"rev-list --first-parent --merges {start} {TheGame}") ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()).ToArray();
            var commits = Git(folder, "rev-list --count " + (merges.Length == 0 ? "HEAD" : merges[0] + "..HEAD"));
            return commits == null ? null : $"0.{merges.Length}.{commits}";
        }

        static string Git(string folder, string arguments)
        {
            try
            {
                using var git = Process.Start(new ProcessStartInfo("git", arguments)
                {
                    WorkingDirectory = folder, UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
                });
                git.ErrorDataReceived += (_, _) => { }; // read, or a long message would block git
                git.BeginErrorReadLine();
                var said = git.StandardOutput.ReadToEnd().Trim();
                git.WaitForExit();
                return git.ExitCode == 0 ? said : null;
            }
            catch (System.ComponentModel.Win32Exception) // git is not installed
            {
                return null;
            }
        }

        /// <summary>In the editor there is no build to carry the number.</summary>
        [InitializeOnEnterPlayMode]
        static void TellTheGame() => GameVersion.InEditor = Of(".");
    }
}
