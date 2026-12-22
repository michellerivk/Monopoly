using System;
using System.Collections;
using GameControls.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.LowLevel;

namespace Monopoly.Tests
{
    // Plays with a controller that has no hardware.
    public abstract class ControllerFlowFixture : PlayModeFlowFixture
    {
        private const float Patience = 10f;

        private VirtualController controller;

        protected static string Selected
        {
            get
            {
                GameObject selected = EventSystem.current.currentSelectedGameObject;
                return selected == null ? null : selected.name;
            }
        }

        [TearDown]
        public void Unplug() => controller?.Dispose();

        protected IEnumerator PlugIn()
        {
            controller = new VirtualController();
            yield return Frames(3);
        }

        protected IEnumerator Tap(GamepadButton button)
        {
            controller.Press(button);
            yield return Frames(3);
            controller.Release(button);
            yield return Frames(3);
        }

        protected static IEnumerator WaitFor(Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + Patience;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
            Assert.That(condition(), Is.True, "The game did not get there in time.");
        }

        // Counts frames of the game. The Editor can update more often than the game does.
        private static IEnumerator Frames(int count)
        {
            int last = Time.frameCount + count;
            yield return WaitFor(() => Time.frameCount >= last);
        }
    }
}
