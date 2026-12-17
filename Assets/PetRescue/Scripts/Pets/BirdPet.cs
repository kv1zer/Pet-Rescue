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
        const float RadiusOfFlight = 0.22f;
        float groundY;
        float speed = 0.6f;
        float fleeCooldown;

        public override float RevealSpeed => 0.45f;
        public override float MaxRevealDistance => 4.5f;
        public override float LensAngle => 10f;
        protected override float SoundInterval => 5f;

        protected override void OnSpawned()
        {
            var ground = transform.position;
            groundY = ground.y;
            circleCenter = ground + Vector3.up * 0.85f;
            while (circleCenter.y > groundY + 0.25f && !InFrame(circleCenter))
                circleCenter.y -= 0.1f;
            transform.position = CirclePoint();
        }

        Vector3 CirclePoint()
        {
            var point = circleCenter + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * RadiusOfFlight;
            return InFrame(point) && Game.Surfaces.IsOverSurface(point) && Game.Surfaces.CanReach(circleCenter, point) ? point : circleCenter;
        }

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
                    Flee("Чирик снова кружит рядом!");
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
            var next = Vector3.MoveTowards(transform.position, target, speed * dt);
            if ((InFrame(next) || !InFrame(transform.position)) && Game.Surfaces.CanReach(transform.position, next))
                transform.position = next;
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
            angle += Mathf.PI;
            speed = 2f;
            PlayVoice();
            Fx.Puff(Center);
            Game.UI.Toast(message);
        }

        public override bool AcceptsApple => false;
    }
}
