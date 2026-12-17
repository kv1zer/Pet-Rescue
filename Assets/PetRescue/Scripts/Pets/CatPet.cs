using System.Collections;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Мурка: hides behind a prop on the far side from the player, and the first
    /// time she is half-revealed she usually bolts to another hiding place.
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
            ReturnToHidden(0f);
            var old = Prop;
            LeaveProp();
            // A different hideout (or the open floor), never the same box again.
            var hideout = Game.FindFreeProp(old, PropKind.Box, PropKind.Pillows, PropKind.Bucket);
            Vector3 target;
            if (hideout != null)
            {
                target = Game.BehindProp(hideout);
                Prop = hideout;
                hideout.Occupant = this;
            }
            else
            {
                target = Game.FindSpot(1.4f, 0.5f, reserve: false);
            }
            Fx.Puff(Center);
            Model.Play("Fear", 0.5f);
            PlayVoice();
            Game.UI.Toast("Мурка испугалась и убежала! Прислушайся, где мяукает…");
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
            var side = Vector3.Cross(Vector3.up, Cam.position - transform.position).normalized;
            if (Random.value < 0.5f)
                side = -side;
            var target = transform.position + side * 0.45f;
            if (Game.Surfaces.TrySampleNear(target, 0.15f, out var onSurface))
                target = onSurface;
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
