using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace PetRescue
{
    /// <summary>Taps from the touchscreen or mouse (the project uses the Input System only).</summary>
    public static class InputUtil
    {
        static readonly List<RaycastResult> uiHits = new();

        public static bool TryGetTap(out Vector2 position)
        {
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.wasPressedThisFrame)
            {
                position = touch.primaryTouch.position.ReadValue();
                return true;
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                position = mouse.position.ReadValue();
                return true;
            }

            position = default;
            return false;
        }

        public static bool IsOverUI(Vector2 position)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
                return false;
            uiHits.Clear();
            eventSystem.RaycastAll(new PointerEventData(eventSystem) { position = position }, uiHits);
            return uiHits.Count > 0;
        }

        /// <summary>
        /// The nearest pet, prop or apple under the finger. Floors, tables and walls
        /// (the scanned surfaces' colliders) are skipped, so they never swallow a tap.
        /// </summary>
        public static Component PickObject(Camera cam, Vector2 screen, float radius)
        {
            var hits = Physics.SphereCastAll(cam.ScreenPointToRay(screen), radius, 10f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                Component found = hit.collider.GetComponentInParent<Pet>();
                if (found == null) found = hit.collider.GetComponentInParent<HidingProp>();
                if (found == null) found = hit.collider.GetComponentInParent<Treat>();
                if (found != null)
                    return found;
            }
            return null;
        }
    }

    public static class Haptics
    {
        public static void Tap() => Vibrate(25);
        public static void Success() => Vibrate(70);

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static bool initialized;

        static void Vibrate(long milliseconds)
        {
            try
            {
                if (!initialized)
                {
                    initialized = true;
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                }
                vibrator?.Call("vibrate", milliseconds);
            }
            catch (System.Exception)
            {
                // Haptics are a nicety; never let them break the game.
            }
        }
#else
        static void Vibrate(long milliseconds) { }
#endif

        // Never called: referencing Handheld.Vibrate makes Unity add the VIBRATE permission.
        internal static void RequestPermission() => Handheld.Vibrate();
    }
}
