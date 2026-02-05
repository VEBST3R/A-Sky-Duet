using UnityEngine;
using UnityEngine.InputSystem;

namespace SkyDuet.Core.Input
{
    // New Input System implementation. Requires "Active Input Handling" = Input System Package (or Both).
    public class InputSystemService : IInputService
    {
        public bool IsPressedThisFrame { get; private set; }
        public bool IsHeld { get; private set; }

        public void Tick()
        {
            IsPressedThisFrame = false;
            IsHeld = false;

            // Mouse
            if (Mouse.current != null)
            {
                IsPressedThisFrame |= Mouse.current.leftButton.wasPressedThisFrame;
                IsHeld |= Mouse.current.leftButton.isPressed;
            }

            // Keyboard
            if (Keyboard.current != null)
            {
                IsPressedThisFrame |= Keyboard.current.spaceKey.wasPressedThisFrame;
                IsHeld |= Keyboard.current.spaceKey.isPressed;
            }

            // Touchscreen (primary)
            if (Touchscreen.current != null)
            {
                var press = Touchscreen.current.primaryTouch.press;
                IsPressedThisFrame |= press.wasPressedThisFrame;
                IsHeld |= press.isPressed;
            }

            // Gamepad (optional)
            if (Gamepad.current != null)
            {
                IsPressedThisFrame |= Gamepad.current.buttonSouth.wasPressedThisFrame; // A / Cross
                IsHeld |= Gamepad.current.buttonSouth.isPressed;
            }
        }
    }
}
