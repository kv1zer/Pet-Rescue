using System.Collections;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Великая Клякса: teleports around the room. Reveal her and tap to strike;
    /// every strike frees one captive pet, and the third one defeats her.
    /// </summary>
    public class InkBlotBoss : Pet
    {
        const int MaxHits = 3;
        int hitsLeft = MaxHits;
        float nextTeleport;
        bool teleporting;

        public override bool CountsAsPet => false;
        public override float RevealSpeed => 0.8f;
        public override float LensAngle => 14f;
        public override float MaxRevealDistance => 4.5f;
        public override bool CanBeRevealedNow => !teleporting;
        protected override float SoundInterval => 6f;

        protected override void OnSpawned() => nextTeleport = Time.time + Random.Range(5f, 7f);

        // The blot is ink-coloured all the time; she never fades to a sketch.
        protected override void ApplyColor(float amount) => Model.SetColorAmount(1f);

        protected override void Behave()
        {
            if (teleporting)
                return;
            if (State == PetState.Found && Time.time - FoundTime > 4f)
            {
                ReturnToHidden(0f);
                Game.UI.Toast("«Хи-хи! Не поймаешь!» — Клякса ускользнула");
                StartCoroutine(Teleport());
            }
            else if (State == PetState.Hidden && Time.time > nextTeleport)
            {
                StartCoroutine(Teleport());
            }
        }

        public override void OnTapped()
        {
            if (teleporting)
                return;
            if (State == PetState.Found)
            {
                Hit();
            }
            else if (State == PetState.Hidden)
            {
                PlayVoice();
                Model.Squash();
            }
        }

        void Hit()
        {
            hitsLeft--;
            Model.Play(hitsLeft <= 0 ? "Dizzy" : "Clicked", 0.8f);
            GameAudio.Instance.Play("splash");
            Haptics.Success();
            Fx.Ink(Center);
            Fx.Confetti(Center);
            string freed = Game.ReleaseCaptive(transform.position);

            if (hitsLeft <= 0)
            {
                State = PetState.Rescued;
                StartCoroutine(Defeat());
                return;
            }

            ReturnToHidden(0f);
            Game.UI.Toast(freed != null
                ? $"Бам! Клякса выронила: {freed}. Осталось ударов: {hitsLeft}"
                : $"Бам! Осталось ударов: {hitsLeft}");
            StartCoroutine(Teleport(0.4f));
        }

        IEnumerator Teleport(float delay = 0f)
        {
            teleporting = true;
            yield return new WaitForSeconds(delay);
            GameAudio.Instance.PlayAt("whoosh", Center, 1f);
            Fx.Ink(Center);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                Model.Punch = 1f - t / 0.3f;
                yield return null;
            }

            transform.position = Game.FindSpot(1.2f, 0.4f, reserve: false);
            Fx.Ink(Center);
            PlayVoice();
            Model.Play("Taunt", 1.5f);
            for (float t = 0f; t < 0.3f; t += Time.deltaTime)
            {
                Model.Punch = t / 0.3f;
                yield return null;
            }
            Model.Punch = 1f;
            nextTeleport = Time.time + Random.Range(5f, 8f);
            teleporting = false;
        }

        IEnumerator Defeat()
        {
            GameAudio.Instance.Play("victory");
            Game.UI.Toast("Клякса рассыпалась на тысячу цветных капель!");
            for (float t = 0f; t < 1f; t += Time.deltaTime)
            {
                Model.Punch = 1f + t * 0.6f + Mathf.Sin(t * 60f) * 0.05f;
                yield return null;
            }
            Fx.ColorExplosion(Center);
            Game.OnBossDefeated(this);
            Destroy(gameObject);
        }
    }
}
