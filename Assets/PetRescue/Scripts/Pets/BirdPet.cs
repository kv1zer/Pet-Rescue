using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Чирик: circles high above a surface and flies off if the player
    /// walks too close, so he has to be revealed from a distance.
    /// </summary>
    public class BirdPet : Pet
    {
        const float FleeDistance = 0.9f;
        const float FoundPatience = 8f;

        Vector3 circleCenter;
        float angle;
        float radius;
        float groundY;
        float speed = 0.6f;
        float fleeCooldown;

        public override float RevealSpeed => 0.45f;
        public override float MaxRevealDistance => 4.5f;
        public override float LensAngle => 10f;
        protected override float SoundInterval => 5f;

        protected override void OnSpawned()
        {
            groundY = transform.position.y;
            PickCircle(transform.position);
            transform.position = CirclePoint();
        }

        void PickCircle(Vector3 ground)
        {
            // Spots are chosen far from the player, often near an edge of the floor:
            // slide the circle inward to where a full circle fits.
            float wanted = Random.Range(0.35f, 0.6f);
            float best = FittingRadius(ground, wanted);
            for (int i = 0; i < 12 && best < wanted; i++)
            {
                if (!Game.Surfaces.TrySampleNear(ground, 1.2f, out var candidate))
                    continue;
                float r = FittingRadius(candidate, wanted);
                if (r > best)
                {
                    best = r;
                    ground = candidate;
                }
            }

            groundY = ground.y;
            circleCenter = ground + Vector3.up * Random.Range(1.1f, 1.5f);
            radius = best;
            angle = Random.Range(0f, Mathf.PI * 2f);
        }

        // The whole flight circle must stay above the scanned floor, or the bird
        // would fly through walls (real ones in AR, virtual ones without AR).
        float FittingRadius(Vector3 ground, float wanted)
        {
            for (float r = wanted; r >= 0.15f; r -= 0.1f)
            {
                bool fits = true;
                for (int i = 0; i < 8 && fits; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    var p = ground + new Vector3(Mathf.Cos(a), 0.05f, Mathf.Sin(a)) * r;
                    fits = Game.Surfaces.IsOverSurface(p);
                }
                if (fits)
                    return r;
            }
            return 0f; // no room to circle: hover in place
        }

        Vector3 CirclePoint() => circleCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;

        protected override void Update()
        {
            base.Update();
            if (Model != null && Model.Shadow != null)
            {
                var p = transform.position;
                Model.Shadow.position = new Vector3(p.x, groundY + 0.004f, p.z);
            }
        }

        protected override void Behave()
        {
            float dt = Time.deltaTime;
            if (State == PetState.Found)
            {
                if (Time.time - FoundTime > FoundPatience)
                {
                    ReturnToHidden(0.4f);
                    Flee("Чирик заскучал и улетел!");
                }
                return;
            }

            if (Time.time > fleeCooldown && FlatDistanceToCamera() < FleeDistance)
            {
                Flee("Чирик вспорхнул! Не подходи слишком близко");
                return;
            }

            angle += dt * 0.45f;
            var target = CirclePoint();
            transform.position = Vector3.MoveTowards(transform.position, target, speed * dt);
            speed = Mathf.MoveTowards(speed, 0.6f, dt * 0.5f);
            var dir = target - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 1e-5f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), dt * 5f);
        }

        void Flee(string message)
        {
            fleeCooldown = Time.time + 4f;
            SetReveal(0f);
            Vector3 spot = Game.FindSpot(1.8f, 0.4f, reserve: false);
            PickCircle(spot);
            speed = 2f;
            PlayVoice();
            Fx.Puff(Center);
            Game.UI.Toast(message);
        }

        public override void OnTreat(Treat treat) { } // birds don't care about apples
    }
}
