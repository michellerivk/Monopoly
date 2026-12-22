using System.Collections;
using GameControls;
using GameControls.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    // Plays the main menu with a controller that has no hardware.
    public sealed class ControllerMenuTests : PlayModeFlowFixture
    {
        private const float Patience = 10f;

        private VirtualController controller;

        [UnitySetUp]
        public IEnumerator OpenTheMenu()
        {
            SceneManager.LoadScene("MainMenu");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && EventSystem.current != null);
            controller = new VirtualController();
            yield return Frames(3);
        }

        [TearDown]
        public void Unplug() => controller?.Dispose();

        [UnityTest]
        public IEnumerator ALocalGameStartsWithoutAMouse()
        {
            Assert.That(Selected, Is.Null, "Nothing is selected before the controller is touched.");

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Play Local Button"));

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Player Count Slider"));

            for (int step = 0; step < 12 && Selected != "Start Game Button"; step++) yield return Tap(GamepadButton.DpadDown);
            Assert.That(Selected, Is.EqualTo("Start Game Button"));

            yield return Tap(GamepadButton.South);
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Gameplay");
        }

        [UnityTest]
        public IEnumerator GoingBackReturnsToTheButtonThatOpenedTheWindow()
        {
            yield return Tap(GamepadButton.South);
            for (int step = 0; step < 6 && Selected != "Settings Button"; step++)
                yield return Tap(step == 0 ? GamepadButton.DpadLeft : GamepadButton.DpadDown);
            Assert.That(Selected, Is.EqualTo("Settings Button"));

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Level"));

            yield return Tap(GamepadButton.East);
            Assert.That(Selected, Is.EqualTo("Settings Button"));
            Assert.That(Object.FindAnyObjectByType<AudioSettingsWindow>(), Is.Null);
        }

        private static string Selected
        {
            get
            {
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                return selected == null ? null : selected.name;
            }
        }

        private IEnumerator Tap(GamepadButton button)
        {
            controller.Press(button);
            yield return Frames(3);
            controller.Release(button);
            yield return Frames(3);
        }

        // Counts frames of the game. The Editor can update more often than the game does.
        private static IEnumerator Frames(int count)
        {
            int last = Time.frameCount + count;
            yield return WaitFor(() => Time.frameCount >= last);
        }

        private static IEnumerator WaitFor(System.Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + Patience;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "The game did not get there in time.");
        }
    }
}
