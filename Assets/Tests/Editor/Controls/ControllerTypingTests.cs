using System.Collections;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Monopoly.Tests
{
    // Types in the main menu with a controller that has no hardware.
    public sealed class ControllerTypingTests : ControllerFlowFixture
    {
        [UnitySetUp]
        public IEnumerator OpenALocalGame()
        {
            SceneManager.LoadScene("MainMenu");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && EventSystem.current != null);
            yield return PlugIn();
            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Player Count Slider"));
        }

        [UnityTest]
        public IEnumerator ANameIsTypedWithTheKeyboardOnTheScreen()
        {
            for (int step = 0; step < 3 && SelectedField == null; step++) yield return Tap(GamepadButton.DpadDown);
            TMP_InputField field = SelectedField;
            Assert.That(field, Is.Not.Null, "The stick does not get to a name.");

            yield return Tap(GamepadButton.South);
            Assert.That(Selected, Is.EqualTo("Key G"));

            yield return Tap(GamepadButton.South);
            yield return Tap(GamepadButton.DpadLeft);
            yield return Tap(GamepadButton.South);
            Assert.That(field.text, Is.EqualTo("Gf"), "Only the first letter is a capital.");

            yield return Tap(GamepadButton.West);
            Assert.That(field.text, Is.EqualTo("G"));
            Assert.That(Selected, Is.EqualTo("Key F"));

            yield return Tap(GamepadButton.East);
            Assert.That(field.text, Is.EqualTo("G"), "Going back must keep the name.");
            Assert.That(SelectedField, Is.SameAs(field));
        }

        private static TMP_InputField SelectedField
        {
            get
            {
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                return selected == null ? null : selected.GetComponent<TMP_InputField>();
            }
        }
    }
}
