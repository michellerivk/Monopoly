using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace GameControls.Editor
{
    // A controller without hardware. The game cannot tell it from a real one.
    public sealed class VirtualController : IDisposable
    {
        private readonly Gamepad device;
        private GamepadState state;

        public VirtualController(string layout = "Gamepad") => device = (Gamepad)InputSystem.AddDevice(layout);

        public InputDevice Device => device;

        public void Press(GamepadButton button) => Send(state.WithButton(button));

        public void Release(GamepadButton button) => Send(state.WithButton(button, false));

        public void MoveLeftStick(Vector2 direction)
        {
            state.leftStick = direction;
            Send(state);
        }

        public void MoveRightStick(Vector2 direction)
        {
            state.rightStick = direction;
            Send(state);
        }

        // Unity may have removed the device already, for example when Play Mode ends.
        public void Dispose()
        {
            if (device.added) InputSystem.RemoveDevice(device);
        }

        private void Send(GamepadState next)
        {
            state = next;
            if (device.added) InputSystem.QueueStateEvent(device, state);
        }
    }
}
