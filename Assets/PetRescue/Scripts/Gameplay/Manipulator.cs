using UnityEngine;
using UnityEngine.InputSystem;

namespace PetRescue
{
    /// <summary>
    /// Gestures for AR objects:
    /// tap a hiding prop to check it, drag it with one finger to move it along the floor,
    /// twist two fingers to rotate it, pinch to resize it,
    /// and hold a finger on an apple to remove it.
    /// In the editor: left-drag moves, mouse wheel resizes, Shift + wheel rotates.
    /// </summary>
    public class Manipulator : MonoBehaviour
    {
        const float DragThreshold = 25f; // pixels before a touch counts as a drag, not a tap
        const float HoldToRemove = 0.6f;

        GameManager game;
        HidingProp held;
        Treat heldTreat;
        Vector2 pressAt;
        float pressTime;
        Vector3 grabOffset;
        bool dragging;
        Vector2 lastSpan; // vector between two fingers in the previous frame

        void Awake() => game = FindFirstObjectByType<GameManager>(); // lives on its own object in the scene

        public void Tick()
        {
            if (InputUtil.TryGetTap(out var tap) && !InputUtil.IsOverUI(tap))
                Grab(tap);
            if (held == null && heldTreat == null)
                return;

            var touch = Touchscreen.current;
            var mouse = Mouse.current;
            bool touching = touch != null && touch.primaryTouch.press.isPressed;
            if (!touching && (mouse == null || !mouse.leftButton.isPressed))
            {
                Release();
                return;
            }
            Vector2 finger = touching ? touch.primaryTouch.position.ReadValue() : mouse.position.ReadValue();

            // Hold on an apple: remove it.
            if (heldTreat != null)
            {
                if (Time.time - pressTime > HoldToRemove)
                {
                    Fx.Puff(heldTreat.transform.position);
                    GameAudio.Instance.Play("pop");
                    game.UI.Toast("Яблоко убрано");
                    Destroy(heldTreat.gameObject);
                    heldTreat = null;
                }
                return;
            }

            // Two fingers: twist to rotate, pinch to resize.
            if (touching && touch.touches[1].press.isPressed)
            {
                var span = touch.touches[1].position.ReadValue() - finger;
                if (lastSpan != Vector2.zero)
                {
                    held.transform.Rotate(0f, -Vector2.SignedAngle(lastSpan, span), 0f);
                    Resize(span.magnitude / Mathf.Max(1f, lastSpan.magnitude));
                }
                lastSpan = span;
                dragging = true; // don't jump back to the first finger afterwards
                return;
            }
            lastSpan = Vector2.zero;

            // Mouse wheel in the editor: resize, or rotate with Shift.
            float wheel = mouse != null ? mouse.scroll.ReadValue().y : 0f;
            if (wheel != 0f)
            {
                if (Keyboard.current != null && Keyboard.current.shiftKey.isPressed)
                    held.transform.Rotate(0f, Mathf.Sign(wheel) * 15f, 0f);
                else
                    Resize(wheel > 0f ? 1.1f : 0.9f);
            }

            // One finger: drag along the scanned surface.
            dragging |= (finger - pressAt).magnitude > DragThreshold;
            if (dragging && game.Surfaces.RaycastScreen(finger, out var point))
                Move(point + grabOffset);
        }

        /// <summary>Picks up the prop or apple under the finger, if any.</summary>
        void Grab(Vector2 screen)
        {
            var picked = InputUtil.PickObject(game.Cam, screen, 0.05f); // a fat ray: apples are small
            if (picked != null && !game.Surfaces.CanReach(game.Cam.transform.position, picked.transform.position, 0f))
                return;
            pressAt = screen;
            pressTime = Time.time;
            dragging = false;
            heldTreat = picked as Treat;
            held = picked as HidingProp;
            if (held == null)
                return;
            game.Unanchor(held.gameObject); // an anchored object is moved by tracking, so unpin it while dragging
            grabOffset = game.Surfaces.RaycastScreen(screen, out var floor) ? held.transform.position - floor : Vector3.zero;
            grabOffset.y = 0f;
        }

        void Move(Vector3 target)
        {
            if (!game.Surfaces.IsOverSurface(target) || !game.Surfaces.CanReach(held.transform.position, target, held.Radius))
                return;
            var delta = target - held.transform.position;
            held.transform.position = target;
            if (held.Occupant != null && held.Occupant.State == PetState.Hidden)
                held.Occupant.transform.position += delta; // whoever hides there moves along
        }

        void Resize(float factor)
        {
            if (held.Kind == PropKind.Box) return;
            float size = Mathf.Clamp(held.transform.localScale.x * factor, 0.5f, 2f);
            held.Radius *= size / held.transform.localScale.x;
            held.transform.localScale = Vector3.one * size;
        }

        void Release()
        {
            if (held != null && !dragging)
                held.Poke(); // a short tap checks the hideout
            if (held != null)
                game.Anchor(held.gameObject); // pin it again at its new place
            held = null;
            heldTreat = null;
        }
    }
}
