using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

/// <summary>Runs all tests matching the regular expression in Temp/test-request.txt ("editor|playmode;regex") in one go.</summary>
public static class RunTests
{
    const string Request = "Temp/test-request.txt", Results = "Temp/test-results.txt";

    sealed class Writer : ICallbacks
    {
        public TestRunnerApi Api;
        readonly StringBuilder _failed = new();
        readonly StringBuilder _slow = new();
        int _passed, _total;

        public void RunStarted(ITestAdaptor tests) { }
        public void TestStarted(ITestAdaptor test) { }

        public void TestFinished(ITestResultAdaptor result)
        {
            if (result.HasChildren || result.Test.IsSuite) return;
            if (result.TestStatus == TestStatus.Skipped) return; // measurements run only when asked for by name
            _total++;
            if (result.Duration > 2) _slow.Append($" {result.Test.Name} {result.Duration:0.0}");
            if (result.TestStatus == TestStatus.Passed) _passed++;
            else _failed.AppendLine($"FAIL {result.Test.FullName.Replace("TankDestroyer.Tests.", "")} [{result.TestStatus}]\n     "
                                    + (result.Message ?? "").Trim().Replace("\r", "").Replace("\n", "\n     ")
                                    + "\n     " + string.Join("\n     ", (result.StackTrace + "\n" + result.Output).Split('\n').Take(5)));
        }

        public void RunFinished(ITestResultAdaptor result)
        {
            File.WriteAllText(Results + ".new", $"{_failed}{_passed}/{_total} passed in {result.Duration:0} s\n");
            File.WriteAllText("Temp/test-slow.txt", _slow.ToString());
            File.Move(Results + ".new", Results);
            Api.UnregisterCallbacks(this);
        }
    }

    public static string Run()
    {
        UnityEditor.EditorUtility.audioMasterMute = true; // a battle a hundred times faster is not nice to hear
        var request = File.ReadAllText(Request).Trim().Split(new[] { ';' }, 2);
        File.Delete(Results);
        var api = ScriptableObject.CreateInstance<TestRunnerApi>();
        api.RegisterCallbacks(new Writer { Api = api });
        var filter = new Filter { testMode = request[0] == "editor" ? TestMode.EditMode : TestMode.PlayMode };
        if (request[1] != "") filter.groupNames = new[] { request[1] };
        api.Execute(new ExecutionSettings(filter));
        return "started";
    }
}
