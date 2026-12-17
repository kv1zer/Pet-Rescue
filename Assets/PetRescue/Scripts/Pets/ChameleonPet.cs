using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Хамми: invisible except in the very centre of the lens.
    /// Faint twinkles give away where he is.
    /// </summary>
    public class ChameleonPet : Pet
    {
        float visibility;
        float nextTwinkle;
        float nextMove;
        float peekUntil;

        public override float LensAngle => 7f;
        public override float RevealSpeed => 0.5f;
        public override float MaxRevealDistance => 3f;
        protected override float SoundInterval => 12f;

        protected override void Update()
        {
            base.Update();
            if (Model == null)
                return;
            bool show = State != PetState.Hidden || Time.time < peekUntil || InLensCenter(9f, 3f);
            visibility = Mathf.MoveTowards(visibility, show ? 1f : 0f, Time.deltaTime * 2.5f);
            Model.VisibleScale = visibility;
        }

        protected override void Behave()
        {
            if (State != PetState.Hidden)
                return;

            if (Time.time > nextTwinkle && visibility < 0.5f)
            {
                nextTwinkle = Time.time + Random.Range(2.5f, 4.5f);
                Fx.Twinkle(Center);
            }

            if (IsBusy || Time.time < nextMove)
                return;
            nextMove = Time.time + Random.Range(5f, 9f);
            if (Game.Surfaces.TrySampleNear(transform.position, 0.35f, out var target))
                StartAction(WalkTo(target, 0.06f));
        }

        protected override void OnPokedWhileHidden()
        {
            peekUntil = Time.time + 1.5f;
            Model.Play("Fear", 1f);
            Game.UI.Toast("Ой! Тут кто-то невидимый!");
        }

        public override void OnTreat(Treat treat)
        {
            if (State == PetState.Hidden)
                StartAction(GoEat(treat));
        }
    }
}
