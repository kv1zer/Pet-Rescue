using System.Collections;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Мурка: hides behind a prop on the far side from the player, and the first
    /// time she is half-revealed she usually bolts to a nearby spot.
    /// A treat or a poke at her prop brings her out.
    /// </summary>
    public class CatPet : Pet
    {
        bool calm;

        protected override void OnRevealProgress(float before, float after)
        {
            if (calm || before >= 0.55f || after < 0.55f)
                return;
            calm = true;
            if (Random.value < 0.75f)
                Flee();
        }

        void Flee()
        {
            if (!Game.Surfaces.TrySampleNear(transform.position, 0.45f, out var target))
                return;
            ReturnToHidden(0.25f);
            LeaveProp();
            Fx.Puff(Center);
            Model.Play("Fear", 0.5f);
            PlayVoice();
            Game.UI.Toast("Мурка отпрыгнула! Она совсем рядом");
            StartAction(WalkTo(target, 1.1f));
        }

        public override void OnPropPoked()
        {
            base.OnPropPoked();
            if (State != PetState.Hidden || IsBusy)
                return;
            Game.UI.Toast("Мурка выскочила из укрытия!");
            StartAction(StepOut());
        }

        IEnumerator StepOut()
        {
            if (!Game.Surfaces.TrySampleNear(transform.position, 0.45f, out var target))
                yield break;
            LeaveProp();
            yield return WalkTo(target, 0.8f);
        }

        public override void OnTreat(Treat treat)
        {
            if (State != PetState.Hidden)
                return;
            calm = true; // a fed cat stops running away
            LeaveProp();
            StartAction(GoEat(treat));
        }
    }
}
