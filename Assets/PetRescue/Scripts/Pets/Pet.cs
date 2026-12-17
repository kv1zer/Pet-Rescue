using System.Collections;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// A runaway painted pet. Holding it in the lens raises <see cref="Reveal"/>;
    /// at 1 it is Found, and tapping a Found pet paints it back and rescues it.
    /// Species subclasses override the hooks to hide, flee, hop or fly.
    /// </summary>
    public class Pet : MonoBehaviour
    {
        public PetSpecies Species { get; private set; }
        public PetModel Model { get; private set; }
        public PetState State { get; protected set; } = PetState.Hidden;
        public float Reveal { get; protected set; }
        public HidingProp Prop { get; protected set; }

        // Tuning that species override.
        public virtual bool CountsAsPet => true;
        public virtual float RevealSpeed => 0.6f;
        public virtual float MaxRevealDistance => 3.5f;
        public virtual float LensAngle => 9f;
        public virtual bool CanBeRevealedNow => true;
        protected virtual float SoundInterval => 9f;
        protected virtual float EatSpeed => 0.35f;

        public float Radius => Model.Radius;
        public Vector3 Center => Model.transform.position + Vector3.up * (Model.Height * 0.5f);
        public string DisplayName => PetInfo.Name(Species);
        public bool IsBusy => action != null;

        protected GameManager Game => GameManager.Instance;
        protected Transform Cam => Game.Cam.transform;
        protected float FoundTime;

        Coroutine action;
        float nextSound;

        public void Setup(PetSpecies species, PetModel model, HidingProp prop)
        {
            Species = species;
            Model = model;
            Prop = prop;
            if (prop != null)
                prop.Occupant = this;
            ApplyColor(0f);
            nextSound = Time.time + Random.Range(3f, 8f);
            OnSpawned();
        }

        protected virtual void OnSpawned() { }

        protected virtual void ApplyColor(float amount) => Model.SetColorAmount(amount);

        // ------------------------------------------------------------ reveal

        /// <summary>Called every frame by the lens: grows while the pet is in the lens, fades otherwise.</summary>
        public void UpdateReveal(bool inLens, float dt)
        {
            if (State != PetState.Hidden)
                return;
            float before = Reveal;
            SetReveal(inLens ? Mathf.Min(1f, Reveal + dt * RevealSpeed) : Mathf.Max(0f, Reveal - dt * 0.25f));
            if (!inLens)
                return;
            OnRevealProgress(before, Reveal);
            if (State == PetState.Hidden && Reveal >= 1f)
                BecomeFound();
        }

        /// <summary>Sets the reveal progress; a hidden pet shows at most 30% of its colour.</summary>
        public void SetReveal(float value)
        {
            Reveal = value;
            ApplyColor(value * 0.3f);
        }

        protected virtual void OnRevealProgress(float before, float after) { }

        protected virtual void BecomeFound()
        {
            State = PetState.Found;
            FoundTime = Time.time;
            StopAction();
            LeaveProp();
            ApplyColor(0.45f);
            Model.Excited = true;
            GameAudio.Instance.Play("reveal");
            PlayVoice();
            Fx.Sparkle(Center, PetInfo.Main(Species));
            Game.UI.Toast(PetInfo.FoundLine(Species));
            Haptics.Tap();
        }

        protected void ReturnToHidden(float reveal)
        {
            State = PetState.Hidden;
            Model.Excited = false;
            SetReveal(reveal);
        }

        // ------------------------------------------------------------ interaction

        /// <summary>Tap: a found pet is rescued; a hidden one squeaks and shows a bit more.</summary>
        public virtual void OnTapped()
        {
            if (State == PetState.Found)
            {
                Rescue();
            }
            else if (State == PetState.Hidden)
            {
                SetReveal(Mathf.Min(0.95f, Reveal + 0.2f));
                PlayVoice();
                Model.Squash();
                Model.Play("Clicked", 0.6f);
                OnPokedWhileHidden();
            }
        }

        protected virtual void OnPokedWhileHidden() { }

        /// <summary>The player tapped the prop this pet hides in.</summary>
        public virtual void OnPropPoked() => Model.Squash();

        /// <summary>A treat landed nearby.</summary>
        public virtual bool AcceptsApple => CountsAsPet;
        public virtual void OnTreat(Treat treat) => StartAction(GoEat(treat));

        protected void LeaveProp()
        {
            if (Prop != null && Prop.Occupant == this)
                Prop.Occupant = null;
            Prop = null;
        }

        protected void Rescue()
        {
            State = PetState.Rescued;
            StopAction();
            StartCoroutine(RescueRoutine());
        }

        /// <summary>Paints the pet back, two happy jumps, then it spins up and away.</summary>
        IEnumerator RescueRoutine()
        {
            GameAudio.Instance.Play("rescue");
            Haptics.Success();
            Fx.Confetti(Center);
            Game.UI.Toast(PetInfo.RescuedLine(Species));
            Model.Play("Spin", 2.5f);

            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                ApplyColor(Mathf.Lerp(0.45f, 1f, t / 0.8f));
                Model.Punch = 1f + 0.25f * Mathf.Sin(t / 0.8f * Mathf.PI);
                FaceCamera(Time.deltaTime);
                yield return null;
            }
            ApplyColor(1f);
            Model.Punch = 1f;
            yield return Jump(0.12f, 0.35f);
            yield return Jump(0.12f, 0.35f);

            Vector3 start = transform.position;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                transform.position = start + Vector3.up * (t / 0.7f * 0.8f);
                transform.Rotate(0f, 720f * Time.deltaTime, 0f);
                Model.Punch = 1f - t / 0.7f;
                yield return null;
            }
            Fx.Sparkle(transform.position, Color.white);
            Game.OnPetRescued(this);
            Destroy(gameObject);
        }

        // ------------------------------------------------------------ update

        protected virtual void Update()
        {
            if (Model == null)
                return;
            Model.Tick(Time.deltaTime);
            if (State == PetState.Rescued || !Game.IsPlaying || Game.IsPaused)
                return;

            if (Time.time > nextSound)
            {
                PlayVoice();
                nextSound = Time.time + SoundInterval * Random.Range(0.7f, 1.4f);
            }
            if (State == PetState.Found)
                FaceCamera(Time.deltaTime);
            Behave();
        }

        /// <summary>Species-specific behaviour, called every frame while the hunt runs.</summary>
        protected virtual void Behave() { }

        public void PlayVoice() => GameAudio.Instance.PlayAt(PetInfo.Voice(Species), Center, 1f);

        // ------------------------------------------------------------ movement helpers

        /// <summary>Runs one movement at a time; a new one replaces the old.</summary>
        protected void StartAction(IEnumerator routine)
        {
            StopAction();
            action = StartCoroutine(Run(routine));
        }

        IEnumerator Run(IEnumerator routine)
        {
            yield return routine;
            action = null;
        }

        protected void StopAction()
        {
            if (action != null)
                StopCoroutine(action);
            action = null;
            if (Model != null)
                Model.Walking = Model.Hopping = Model.Running = false;
        }

        /// <summary>Walks (or hops, if the target is higher or lower) to a point at a given speed.</summary>
        protected IEnumerator WalkTo(Vector3 target, float speed, bool hop = false, Treat food = null)
        {
            if (!Game.Surfaces.IsFreeSpot(target) || !Game.Surfaces.CanReach(transform.position, target, Radius))
                yield break;
            Vector3 start = transform.position;
            Vector3 flat = new(target.x - start.x, 0f, target.z - start.z);
            float distance = flat.magnitude;
            if (distance < 0.01f)
                yield break;

            hop |= Mathf.Abs(target.y - start.y) > 0.15f;
            Model.Walking = !hop;
            Model.Hopping = hop;
            Model.Running = speed > 0.6f;
            var look = Quaternion.LookRotation(flat / distance);
            bool followingFood = food != null;
            bool keepInFrame = InFrame(start);
            for (float t = 0f; ; t += Time.deltaTime)
            {
                if (followingFood && food == null)
                    break;
                float k = Mathf.Min(1f, t * speed / distance);
                var p = Vector3.Lerp(start, target, k);
                bool visible = InFrame(p);
                if (keepInFrame && !visible)
                    break;
                keepInFrame |= visible;
                if (hop)
                {
                    var peak = p + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.09f);
                    if (InFrame(peak))
                        p = peak;
                }
                transform.SetPositionAndRotation(p, Quaternion.Slerp(transform.rotation, look, Time.deltaTime * 10f));
                if (k >= 1f)
                    break;
                yield return null;
            }
            // Settle on the surface if the camera moved during a hop.
            if (hop && Mathf.Abs(start.y - target.y) < 0.05f)
            {
                var feet = transform.position;
                feet.y = target.y;
                transform.position = feet;
            }
            Model.Walking = Model.Hopping = Model.Running = false;
        }

        protected bool InFrame(Vector3 point) => Game.Surfaces.InView(point, Model.Height, Radius);

        protected IEnumerator Jump(float height, float duration)
        {
            Vector3 start = transform.position;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                transform.position = start + Vector3.up * (Mathf.Sin(t / duration * Mathf.PI) * height);
                yield return null;
            }
            transform.position = start;
        }

        /// <summary>Walks next to the treat, eats it and becomes a bit easier to reveal.</summary>
        protected IEnumerator GoEat(Treat treat)
        {
            if (treat == null || treat.Eaten)
                yield break;
            Vector3 food = treat.Spot;
            Vector3 away = new Vector3(transform.position.x - food.x, 0f, transform.position.z - food.z).normalized;
            if (away == Vector3.zero)
                away = Vector3.back;
            var stop = food + away * (Radius + 0.06f);
            if (!Game.Surfaces.IsFreeSpot(stop) || !InFrame(stop))
                stop = food;
            yield return WalkTo(stop, EatSpeed, food: treat);
            while (treat != null && !treat.Landed)
                yield return null;
            if (Vector3.Distance(transform.position, food) > Radius + 0.09f)
                yield break;
            if (treat == null || treat.Eaten)
                yield break;

            transform.rotation = Quaternion.LookRotation(-away);
            treat.Eat();
            Model.Play("Eat", 1.2f);
            GameAudio.Instance.PlayAt("munch", food, 1f);
            Model.Excited = true;
            yield return new WaitForSeconds(1.2f);
            if (State == PetState.Hidden)
            {
                Model.Excited = false;
                SetReveal(Mathf.Max(Reveal, 0.35f));
            }
        }

        protected void FaceCamera(float dt)
        {
            var d = Cam.position - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude > 1e-4f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), dt * 4f);
        }

        protected float FlatDistanceToCamera() => new Vector2(Cam.position.x - transform.position.x, Cam.position.z - transform.position.z).magnitude;

        protected bool InLensCenter(float angle, float distance)
        {
            var to = Center - Cam.position;
            return to.magnitude < distance && Vector3.Angle(Cam.forward, to) < angle;
        }
    }
}
