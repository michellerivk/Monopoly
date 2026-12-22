#if UNITY_MCP_READY
using com.IvanMurzak.Unity.MCP;
using Monopoly.Tests;
using NUnit.Framework.Interfaces;
using UnityEngine.TestRunner;
using LogLevel = com.IvanMurzak.Unity.MCP.Runtime.Utils.LogLevel;

[assembly: TestRunCallback(typeof(AiGameDevLogSilencer))]

namespace Monopoly.Tests
{
    // The AI Game Dev plugin reconnects after every Play Mode exit and logs an exception when the
    // next exit interrupts it. Only that plugin's own logger is silenced, and only during a run.
    internal sealed class AiGameDevLogSilencer : ITestRunCallback
    {
        public void RunStarted(ITest testsToRun) => Silence();

        public void TestStarted(ITest test) => Silence();

        public void TestFinished(ITestResult result) { }

        public void RunFinished(ITestResult testResults) =>
            UnityMcpPlugin.ApplyLogLevel(UnityMcpPluginEditor.LogLevel);

        // Changes the in-memory threshold only. The saved plugin setting stays as it is.
        private static void Silence() => UnityMcpPlugin.ApplyLogLevel(LogLevel.None);
    }
}
#endif
