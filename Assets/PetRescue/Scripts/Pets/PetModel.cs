using System.Collections.Generic;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// The visual of a pet: fades it from grey "pencil sketch" to full colour,
    /// picks the animation clip and adds a little squash-and-stretch.
    /// </summary>
    public class PetModel : MonoBehaviour
    {
        static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        static readonly int VertId = Animator.StringToHash("Vert");
        static readonly int StateId = Animator.StringToHash("State");

        // Packs name the same motion differently: Quirky "Walk", the slime "WalkFWD"…
        static readonly Dictionary<string, string[]> Aliases = new()
        {
            { "Idle_A", new[] { "Idle_A", "IdleNormal" } },
            { "Walk", new[] { "Walk", "WalkFWD" } },
            { "Run", new[] { "Run", "RunFWD" } },
            { "Bounce", new[] { "Bounce", "Victory" } },
            { "Spin", new[] { "Spin", "Victory" } },
            { "Fear", new[] { "Fear", "GetHit" } },
            { "Clicked", new[] { "Clicked", "GetHit" } },
            { "Taunt", new[] { "Taunt", "Bounce" } },
            { "Dizzy", new[] { "Dizzy", "Fear" } },
        };

        public readonly List<Renderer> Sketched = new();
        public float Height = 0.3f;
        public float Radius = 0.15f;
        public Transform Shadow;

        // Set by the pet's behaviour.
        public bool Walking, Running, Hopping, Flying, Excited;
        public float VisibleScale = 1f;
        public float Punch = 1f;

        Animator animator;
        bool blendTree; // ithappy animals: one blend tree driven by Vert (idle→move) and State (walk→run)
        float vert, gait;
        string baseState, overrideState;
        float overrideUntil;
        float clock;
        float squashLeft;

        public bool IsAnimated => animator != null;

        public void UseAnimator(Animator a)
        {
            animator = a;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var p in animator.parameters)
                blendTree |= p.nameHash == VertId;
        }

        /// <summary>0 = grey pencil sketch, 1 = fully painted.</summary>
        public void SetColorAmount(float amount)
        {
            var block = new MaterialPropertyBlock();
            block.SetFloat(SaturationId, amount);
            foreach (var renderer in Sketched)
                if (renderer != null)
                    renderer.SetPropertyBlock(block);
        }

        /// <summary>Plays a one-off animation (Eat, Fear, Spin…) for a while.</summary>
        public void Play(string state, float duration)
        {
            overrideState = state;
            overrideUntil = Time.time + duration;
        }

        public void Squash() => squashLeft = 0.25f;

        public void Tick(float dt)
        {
            clock += dt * (Excited ? 1.8f : 1f);
            if (animator != null)
                Animate(dt);

            // Gentle breathing, a squash when poked, plus Punch and VisibleScale from the behaviour.
            float breathe = Mathf.Sin(clock * 2.6f) * 0.02f;
            var scale = new Vector3(1f - breathe * 0.5f, 1f + breathe, 1f - breathe * 0.5f);
            if (squashLeft > 0f)
            {
                squashLeft -= dt;
                float k = Mathf.Sin(Mathf.Clamp01(squashLeft / 0.25f) * Mathf.PI);
                scale = Vector3.Scale(scale, new Vector3(1f + 0.15f * k, 1f - 0.2f * k, 1f + 0.15f * k));
            }
            transform.localScale = scale * Punch * Mathf.Max(0.0001f, VisibleScale);
        }

        void Animate(float dt)
        {
            bool moving = Walking || Running || Hopping;
            if (blendTree)
            {
                vert = Mathf.MoveTowards(vert, moving ? 1f : 0f, dt * 6f);
                gait = Mathf.MoveTowards(gait, Running || Hopping ? 1f : 0f, dt * 6f);
                animator.SetFloat(VertId, vert);
                animator.SetFloat(StateId, gait);
                animator.speed = Excited && !moving ? 1.8f : 1f;
                return;
            }

            string wanted = Time.time < overrideUntil ? overrideState
                : Flying ? "Fly"
                : Hopping ? "Jump"
                : Walking ? (Running ? "Run" : "Walk")
                : Excited ? "Bounce"
                : "Idle_A";
            if (wanted == baseState)
                return;
            baseState = wanted;
            CrossFade(wanted, 0);
            if (animator.layerCount > 1)
                CrossFade(Excited ? "Eyes_Happy" : "Eyes_Blink", 1);
        }

        void CrossFade(string state, int layer)
        {
            var names = Aliases.TryGetValue(state, out var list) ? list : new[] { state };
            foreach (var name in names)
            {
                int hash = Animator.StringToHash(name);
                if (animator.HasState(layer, hash))
                {
                    animator.CrossFadeInFixedTime(hash, 0.15f, layer);
                    return;
                }
            }
            if (layer == 0 && state != "Idle_A")
                CrossFade("Idle_A", 0); // no such clip (e.g. Eat): idle so nothing freezes
        }
    }
}
