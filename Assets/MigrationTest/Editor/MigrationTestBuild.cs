using Fusion.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Monopoly.MigrationTest
{
    internal sealed class MigrationTestBuild : IProcessSceneWithReport
    {
        private const string StateScene = "Assets/MigrationTest/MigrationState.unity";
        private const string Output = "Builds/MigrationTest/MigrationTest.exe";

        public int callbackOrder => 0;

        [MenuItem("Monopoly/Build Migration Test")]
        private static void Build()
        {
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { "Assets/MigrationTest/MigrationTest.unity", "Assets/Scenes/OnlineRunner.unity", StateScene },
                locationPathName = Output,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });

            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"Migration test built at {Output}. Next, run Tools/run-migration-test.ps1.");
            else
                Debug.LogError($"The migration test build ended with {report.summary.result}.");
        }

        // Fusion prepares scene objects when a scene is saved. This prepares the build's copy and leaves the asset alone.
        public void OnProcessScene(Scene scene, BuildReport report)
        {
            if (report == null || scene.path != StateScene) return;

            NetworkObjectBakerEditTime baker = new();
            foreach (GameObject root in scene.GetRootGameObjects()) baker.Bake(root);
        }
    }
}
