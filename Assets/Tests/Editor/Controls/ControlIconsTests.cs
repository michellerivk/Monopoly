using GameControls;
using GameControls.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.Utilities;

namespace Monopoly.Tests
{
    public sealed class ControlIconsTests
    {
        private ControlIconsSO icons;

        [SetUp]
        public void LoadThePictures() =>
            icons = AssetDatabase.LoadAssetAtPath<ControlIconsSO>("Assets/GameControls/Control Icons.asset");

        // The names come from Unity, for the real controllers.
        [Test]
        public void EveryControllerHasAPictureForEachButton(
            [Values("Gamepad", "XInputController", "DualShockGamepad", "SwitchProControllerHID")] string layout,
            [Values("buttonSouth", "buttonEast", "buttonWest", "buttonNorth", "start")] string button)
        {
            InputControlLayout.ControlItem? control = InputSystem.LoadLayout(layout).FindControl(new InternedString(button));

            Assert.That(control, Is.Not.Null);
            Assert.That(icons.Find(control.Value.displayName), Is.Not.Null, $"{control.Value.displayName} has no picture.");
        }

        [TestCase("Gamepad", "Letter A", "Letter B")]
        [TestCase("DualShockGamepad", "Cross", "Circle")]
        [TestCase("OnScreenNintendoController", "Letter A", "Letter B")]
        public void ThePictureFollowsTheController(string layout, string select, string back)
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/GameControls/Game Controls.inputactions");
            InputActionAsset actions = Object.Instantiate(asset);
            ControllerModel model = System.Array.Find(ControllerModel.All, candidate => candidate.Layout == layout);
            using VirtualController controller = model.Connect();

            Assert.That(icons.Find(actions.FindAction("Select"), controller.Device).name, Is.EqualTo(select));
            Assert.That(icons.Find(actions.FindAction("Back"), controller.Device).name, Is.EqualTo(back));
            Object.DestroyImmediate(actions);
        }
    }
}
