using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CookWorld
{
    /// <summary>
    /// Keyboard + gamepad input that works with either the new Input System package
    /// or the legacy Input Manager, so the project runs on Unity 2021.3 through Unity 6.
    /// Controls: A/D or Arrows to move, Space/W/Up to jump, Esc/P to pause, Enter to confirm.
    /// </summary>
    public static class GameInput
    {
        public static float Horizontal()
        {
#if ENABLE_INPUT_SYSTEM
            float x = 0f;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1f;
            }
            var g = Gamepad.current;
            if (g != null)
            {
                float gx = g.leftStick.ReadValue().x;
                if (Mathf.Abs(gx) > 0.35f) x = Mathf.Sign(gx);
                if (g.dpad.left.isPressed) x = -1f;
                if (g.dpad.right.isPressed) x = 1f;
            }
            return Mathf.Clamp(x, -1f, 1f);
#else
            return Input.GetAxisRaw("Horizontal");
#endif
        }

        public static bool JumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame))
                || (g != null && g.buttonSouth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)
                || Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
        }

        public static bool JumpHeld()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.spaceKey.isPressed || k.wKey.isPressed || k.upArrowKey.isPressed))
                || (g != null && g.buttonSouth.isPressed);
#else
            return Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)
                || Input.GetKey(KeyCode.JoystickButton0);
#endif
        }

        public static bool ConfirmPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame))
                || (g != null && g.buttonSouth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space)
                || Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
        }

        public static bool PausePressed()
        {
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var g = Gamepad.current;
            return (k != null && (k.escapeKey.wasPressedThisFrame || k.pKey.wasPressedThisFrame))
                || (g != null && g.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.JoystickButton7);
#endif
        }
    }

    /// <summary>Rigidbody2D velocity helpers that compile on Unity 2021+ and Unity 6 (linearVelocity).</summary>
    public static class Rb2D
    {
        public static Vector2 GetVelocity(Rigidbody2D rb)
        {
#if UNITY_6000_0_OR_NEWER
            return rb.linearVelocity;
#else
            return rb.velocity;
#endif
        }

        public static void SetVelocity(Rigidbody2D rb, Vector2 v)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = v;
#else
            rb.velocity = v;
#endif
        }
    }
}
