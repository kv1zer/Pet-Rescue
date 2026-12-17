using UnityEngine;
using UnityEngine.InputSystem;

namespace PetRescue
{
    /// <summary>
    /// Looks around the virtual room when AR is unavailable:
    /// right mouse drag / one-finger drag to look, WASD to walk.
    /// </summary>
    public class FallbackCameraController : MonoBehaviour
    {
        float yaw;
        float pitch;
        float movement;
        bool lookTouch;

        public void SetMovement(float direction) => movement = direction;

        void Start()
        {
            yaw = transform.eulerAngles.y;
            pitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x); // keep the starting tilt to the floor
        }

        void Update()
        {
            if (Time.timeScale == 0f)
                return;

            Vector2 delta = Vector2.zero;
            var mouse = Mouse.current;
            if (mouse != null && mouse.rightButton.isPressed)
                delta = mouse.delta.ReadValue() * 0.15f;
            var touch = Touchscreen.current;
            if (touch != null)
            {
                var primary = touch.primaryTouch;
                if (primary.press.wasPressedThisFrame)
                    lookTouch = !InputUtil.IsOverUI(primary.position.ReadValue());
                if (lookTouch && primary.press.isPressed)
                    delta = primary.delta.ReadValue() * 0.1f;
            }

            yaw += delta.x;
            pitch = Mathf.Clamp(pitch - delta.y, -80f, 80f);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);

            var keyboard = Keyboard.current;
            var move = Vector3.forward * movement;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed) move += Vector3.forward;
                if (keyboard.sKey.isPressed) move += Vector3.back;
                if (keyboard.aKey.isPressed) move += Vector3.left;
                if (keyboard.dKey.isPressed) move += Vector3.right;
            }
            var p = transform.position + Quaternion.Euler(0f, yaw, 0f)
                * Vector3.ClampMagnitude(move, 1f) * (1.5f * Time.deltaTime);
            transform.position = new Vector3(Mathf.Clamp(p.x, -3.2f, 3.2f), p.y, Mathf.Clamp(p.z, -3.2f, 3.2f)); // stay inside the walls
        }
    }
}
