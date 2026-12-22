using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    // Plays the main menu with a controller that has no hardware.
    public sealed class ControllerMenuTests : ControllerFlowFixture
    {
        [UnitySetUp]
        public IEnumerator OpenTheMenu()
        {
            SceneManager.LoadScene("MainMenu");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && EventSystem.current != null);
            yield return PlugIn();
        }

        [UnityTest]
        public IEnumerator ALocalGameStartsWithoutAMouse()
        {
            Assert.That(Selected, Is.Null, "Nothing is selected before the controller is touched.");
            Assert.That(GameObject.Find("Hints"), Is.Null, "Nobody needs hints for a controller yet.");

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Play Local Button"));
            Assert.That(GameObject.Find("Hints"), Is.Not.Null);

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
    }
}
