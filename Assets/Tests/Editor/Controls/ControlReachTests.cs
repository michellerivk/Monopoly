using System.Collections.Generic;
using System.Linq;
using GameControls;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Monopoly.Tests
{
    // Walks through each window as a controller would, and names every button that it cannot get to.
    public sealed class ControlReachTests
    {
        private static readonly Vector2[] Directions = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };

        private Scene scene;

        [TearDown]
        public void CloseTheCopy() => EditorSceneManager.ClosePreviewScene(scene);

        [TestCase("MenuCard"), TestCase("HostOrJoin"), TestCase("Settings Window"), TestCase("How To Play Window")]
        [TestCase("Player Setup Screen"), TestCase("Pawn Choice Dialog"), TestCase("Online Room Setup"), TestCase("Region Options")]
        [TestCase("Keyboard/Window")]
        public void EveryButtonOfAMenuCanBeReached(string window) => CheckReach("MainMenu", window);

        [TestCase("PlayerHUD/Canvas"), TestCase("PropertiesPanel"), TestCase("PurchaseUI/Canvas"), TestCase("ChanceCardPopup Variant")]
        [TestCase("CommunityChestCardPopup Variant"), TestCase("Jail Choice Panel"), TestCase("Property Auction Panel")]
        [TestCase("Property Finance Panel"), TestCase("Property Development Window"), TestCase("Property Details Card")]
        [TestCase("Trade Window"), TestCase("Game Finished Screen"), TestCase("Local Match Exit/Window"), TestCase("Number Pad/Window")]
        [TestCase("Online Match Panel")]
        public void EveryButtonOfAMatchWindowCanBeReached(string window) => CheckReach("Gameplay", window);

        [TestCase("PurchaseUI/Canvas"), TestCase("Jail Choice Panel"), TestCase("Property Auction Panel")]
        public void GoingBackNeverDecides(string window)
        {
            OpenACopy("Gameplay");
            var area = new SerializedObject(Find<ControlArea>(window));
            Assert.That(area.FindProperty("backButton").objectReferenceValue, Is.Null);
        }

        [Test]
        public void NobodyLeavesByAccidentWhileWaitingForPlayers()
        {
            OpenACopy("Gameplay");
            ControlArea area = Find<ControlArea>("Online Match Panel/Waiting");
            area.transform.parent.gameObject.SetActive(true);

            Assert.That(area.FindSelected(), Is.Null);
            Assert.That(area.FindFirst().name, Is.EqualTo("Leave Button"));
        }

        private void OpenACopy(string name)
        {
            scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{name}.unity");
            foreach (Canvas canvas in All<Canvas>().Where(canvas => canvas.transform.parent == null ||
                canvas.transform.parent.GetComponentInParent<Canvas>(true) == null))
            {
                // A copy has no screen, so each canvas gets the size of one.
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.transform.localScale = Vector3.one;
                ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920f, 1080f);
            }
        }

        private void CheckReach(string sceneName, string window)
        {
            OpenACopy(sceneName);
            ControlArea area = Find<ControlArea>(window);
            for (Transform parent = area.transform; parent != null; parent = parent.parent) parent.gameObject.SetActive(true);
            foreach (CanvasGroup group in area.GetComponentsInParent<CanvasGroup>().Concat(area.GetComponentsInChildren<CanvasGroup>()))
                group.interactable = true;
            Canvas.ForceUpdateCanvases();

            Selectable start = area.FindSelected();
            Assert.That(start, Is.Not.Null, "Nothing is selected when the window opens.");
            Assert.That(area.GetComponentsInChildren<Selectable>().Where(area.Allows).Except(Walk(area, start))
                .Select(control => control.name), Is.Empty);
        }

        // Some names occur more than once, so the parent can be named as well.
        private T Find<T>(string name) where T : Component => All<T>().First(found =>
            found.name == name || (found.transform.parent != null && $"{found.transform.parent.name}/{found.name}" == name));

        private IEnumerable<T> All<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true));

        private static HashSet<Selectable> Walk(ControlArea area, Selectable start)
        {
            var reached = new HashSet<Selectable> { start };
            var open = new Queue<Selectable>(reached);
            while (open.Count > 0)
            {
                Selectable from = open.Dequeue();
                foreach (Selectable next in Directions.Select(direction => Step(area, from, direction)))
                    if (next != null && reached.Add(next)) open.Enqueue(next);
            }
            return reached;
        }

        // Unity looks at the whole screen first. The area corrects it when it leaves the window.
        private static Selectable Step(ControlArea area, Selectable from, Vector2 direction)
        {
            Selectable next = direction == Vector2.up ? from.FindSelectableOnUp()
                : direction == Vector2.down ? from.FindSelectableOnDown()
                : direction == Vector2.left ? from.FindSelectableOnLeft()
                : from.FindSelectableOnRight();
            return next == null || area.Allows(next) ? next : area.FindNeighbour(from, direction, _ => true);
        }
    }
}
