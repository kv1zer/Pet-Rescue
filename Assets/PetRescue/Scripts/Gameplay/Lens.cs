using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// The Magic Lens: reveals whatever pet sits in the centre of the screen,
    /// drives the warm/cold meter and the radar ping, and handles taps.
    /// </summary>
    public class Lens : MonoBehaviour
    {
        GameManager game;
        float warmth;
        float pingIn;
        float nextTooFarTip;

        public Pet Target { get; private set; }

        void Awake() => game = FindFirstObjectByType<GameManager>(); // lives on its own object in the scene

        public void ResetState()
        {
            warmth = 0f;
            Target = null;
            nextTooFarTip = 0f;
        }

        public void Tick(float dt)
        {
            var cam = game.Cam.transform;
            Vector3 eye = cam.position;
            Vector3 forward = cam.forward;

            Pet best = null;
            float bestAngle = float.MaxValue;
            Pet found = null;
            float foundAngle = float.MaxValue;
            float hot = 0f;
            bool tooFar = false;

            foreach (var pet in game.Pets)
            {
                if (pet == null || pet.State == PetState.Rescued)
                    continue;
                Vector3 to = pet.Center - eye;
                float distance = to.magnitude;
                if (distance < 0.01f || !game.Surfaces.CanReach(eye, pet.Center, 0f))
                    continue;
                float angle = Vector3.Angle(forward, to);

                if (pet.State == PetState.Found)
                {
                    if (angle < foundAngle)
                    {
                        foundAngle = angle;
                        found = pet;
                    }
                    continue;
                }

                hot = Mathf.Max(hot, Mathf.Clamp01(1f - angle / 70f) * Mathf.Clamp01(1.3f - distance / 5f));
                if (!pet.CanBeRevealedNow)
                    continue;
                float slack = Mathf.Atan2(pet.Radius, distance) * Mathf.Rad2Deg;
                if (angle > pet.LensAngle + slack || angle >= bestAngle || !LineOfSight(eye, pet))
                    continue;
                tooFar |= distance > pet.MaxRevealDistance;
                if (distance > pet.MaxRevealDistance)
                    continue;
                bestAngle = angle;
                best = pet;
            }

            foreach (var pet in game.Pets)
            {
                if (pet != null)
                    pet.UpdateReveal(pet == best, dt);
            }
            Target = best;

            // A pet is in the lens but too far away: tell the player to come closer.
            if (tooFar && best == null && Time.time > nextTooFarTip)
            {
                nextTooFarTip = Time.time + 5f;
                game.UI.Toast("Кто-то прячется вон там! Подойди поближе");
            }
            if (found != null && foundAngle < 15f)
                hot = 1f; // a found pet in the crosshair is "hot"

            if (best != null)
                game.UI.SetReticle(best.Reveal, 1);
            else if (found != null && foundAngle < 15f)
                game.UI.SetReticle(1f, 2);
            else
                game.UI.SetReticle(0f, 0);

            warmth = Mathf.MoveTowards(warmth, hot, dt * 1.5f);
            game.UI.SetWarmth(warmth);
            pingIn -= dt;
            if (warmth > 0.25f && pingIn <= 0f)
            {
                GameAudio.Instance.Play("ping", Mathf.Lerp(0.12f, 0.5f, warmth));
                pingIn = Mathf.Lerp(1.6f, 0.35f, warmth);
            }

            UpdateTapBubble(found);

            if (InputUtil.TryGetTap(out var tap) && !InputUtil.IsOverUI(tap))
                HandleTap(tap);
        }

        /// <summary>The pet counts as visible if its centre, top or either side peeks out from behind a prop.</summary>
        static bool LineOfSight(Vector3 eye, Pet pet)
        {
            var c = pet.Center;
            var side = Vector3.Cross(Vector3.up, c - eye).normalized * pet.Radius * 0.8f;
            var top = Vector3.up * pet.Model.Height * 0.35f;
            return Visible(eye, pet, c) || Visible(eye, pet, c + top) || Visible(eye, pet, c + side) || Visible(eye, pet, c - side);
        }

        static bool Visible(Vector3 eye, Pet pet, Vector3 point)
        {
            if (!Physics.Linecast(eye, point, out var hit))
                return true;
            return hit.collider.GetComponentInParent<Pet>() == pet || hit.collider.GetComponentInParent<HidingProp>() == null;
        }

        void UpdateTapBubble(Pet found)
        {
            if (found == null)
            {
                game.UI.SetTapBubble(false, default, null);
                return;
            }
            var screen = game.Cam.WorldToScreenPoint(found.Center + Vector3.up * (found.Model.Height * 0.8f));
            game.UI.SetTapBubble(screen.z > 0f, screen, $"{found.DisplayName}\nКоснись!");
        }

        void HandleTap(Vector2 screenPoint)
        {
            var picked = InputUtil.PickObject(game.Cam, screenPoint, 0.04f);
            if (picked is Pet pet && game.Surfaces.CanReach(game.Cam.transform.position, pet.Center, 0f))
                pet.OnTapped();
            else if (picked == null)
                GameAudio.Instance.Play("tap", 0.3f);
            // Props and apples are handled by the Manipulator (tap to check, drag to move, hold to remove).
        }
    }
}
