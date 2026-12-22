using System.Collections.Generic;
using System.Linq;
using GameControls;
using NUnit.Framework;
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

        [SetUp]
        public void OpenACopyOfTheMenu()
        {
            scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/MainMenu.unity");
            Canvas canvas = Find<Canvas>("Canvas");
            // A copy has no screen, so the canvas gets the size of one.
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.localScale = Vector3.one;
            ((RectTransform)canvas.transform).sizeDelta = new Vector2(1920f, 1080f);
        }

        [TearDown]
        public void CloseTheCopy() => EditorSceneManager.ClosePreviewScene(scene);

        [TestCase("MenuCard"), TestCase("HostOrJoin"), TestCase("Settings Window"), TestCase("How To Play Window")]
        [TestCase("Player Setup Screen"), TestCase("Pawn Choice Dialog"), TestCase("Online Room Setup"), TestCase("Region Options")]
        public void EveryButtonOfAWindowCanBeReached(string window)
        {
            ControlArea area = Find<ControlArea>(window);
            for (Transform parent = area.transform; parent != null; parent = parent.parent) parent.gameObject.SetActive(true);
            foreach (CanvasGroup group in area.GetComponentsInChildren<CanvasGroup>()) group.interactable = true;
            Canvas.ForceUpdateCanvases();

            Selectable start = area.FindStart();
            Assert.That(start, Is.Not.Null, "Nothing is selected when the window opens.");
            Assert.That(area.GetComponentsInChildren<Selectable>().Where(area.Allows).Except(Walk(area, start))
                .Select(control => control.name), Is.Empty);
        }

        private T Find<T>(string name) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).First(found => found.name == name);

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
            return next == null || area.Allows(next) ? next : area.FindNeighbour(from, direction);
        }
    }
}
