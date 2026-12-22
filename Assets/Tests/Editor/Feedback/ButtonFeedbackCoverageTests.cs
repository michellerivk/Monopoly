using System.Collections.Generic;
using System.Linq;
using GameFeedback;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static Monopoly.Tests.SerializedFields;

namespace Monopoly.Tests
{
    // Names every button that does not react to the player.
    public sealed class ButtonFeedbackCoverageTests
    {
        [Test]
        public void EveryButtonInAPrefabReacts()
        {
            IEnumerable<GameObject> prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" })
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<GameObject>);

            Assert.That(ButtonsWithoutFeedback(prefabs), Is.Empty);
        }

        [TestCase("Assets/Scenes/MainMenu.unity")]
        [TestCase("Assets/Scenes/Gameplay.unity")]
        public void EveryButtonInASceneReacts(string path)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                Assert.That(ButtonsWithoutFeedback(scene.GetRootGameObjects()), Is.Empty);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static string[] ButtonsWithoutFeedback(IEnumerable<GameObject> roots) => roots
            .SelectMany(root => root.GetComponentsInChildren<Selectable>(true))
            // An invisible button, such as the area around a dialog, has nothing to show.
            .Where(control => control is Button or Toggle && control.transition != Selectable.Transition.None)
            .Where(control => control.targetGraphic == null || !control.TryGetComponent(out ButtonFeedback feedback) ||
                Reference<ButtonFeelSO>(feedback, "settings") == null)
            .Select(control => $"{control.transform.root.name}: {control.name}").ToArray();
    }
}
