using System.Collections;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Шуршик (a muskrat): sits inside a bush, which rustles now and then.
    /// The lens cannot see him there; only a treat lures him out.
    /// </summary>
    public class HedgehogPet : Pet
    {
        bool inside;
        float nextRustle;
        float nextMove;

        public bool IsInside => inside;
        public override bool CanBeRevealedNow => !inside;
        protected override float SoundInterval => 10f;
        protected override float EatSpeed => 0.2f;

        protected override void OnSpawned()
        {
            inside = Prop != null;
            nextRustle = Time.time + Random.Range(3f, 6f);
        }

        protected override void Update()
        {
            base.Update();
            // Hidden inside the plant: invisible, only the rustling gives him away.
            if (Model != null)
                Model.VisibleScale = Mathf.MoveTowards(Model.VisibleScale, inside ? 0f : 1f, Time.deltaTime * 3f);
        }

        protected override void Behave()
        {
            if (inside)
            {
                if (Time.time > nextRustle && Prop != null)
                {
                    nextRustle = Time.time + Random.Range(4f, 7f);
                    Prop.Rustle(0.7f);
                }
                return;
            }

            if (State != PetState.Hidden || IsBusy || Time.time < nextMove)
                return;
            nextMove = Time.time + Random.Range(4f, 7f);
            if (Game.Surfaces.TrySampleNear(transform.position, 0.4f, out var target))
                StartAction(WalkTo(target, 0.12f));
        }

        public override void OnPropPoked()
        {
            base.OnPropPoked();
            if (inside)
                Game.UI.Toast("В кусте кто-то пыхтит… Попробуй угощение!");
        }

        public override void OnTreat(Treat treat)
        {
            if (State != PetState.Hidden)
                return;
            if (inside)
            {
                inside = false;
                Prop?.Rustle(1.2f);
                LeaveProp();
                Game.UI.Toast("Шуршик учуял яблоко и вылез из куста!");
            }
            StartAction(GoEat(treat));
        }

        protected override void OnPokedWhileHidden()
        {
            if (!inside)
                StartAction(Curl());
        }

        IEnumerator Curl()
        {
            if (Model.IsAnimated)
            {
                Model.Play("Roll", 0.9f);
                yield return new WaitForSeconds(0.9f);
                yield break;
            }
            Model.Punch = 0.8f;
            yield return new WaitForSeconds(0.8f);
            Model.Punch = 1f;
        }
    }
}
