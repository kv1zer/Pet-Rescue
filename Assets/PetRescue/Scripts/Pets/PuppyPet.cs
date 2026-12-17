using UnityEngine;

namespace PetRescue
{
    /// <summary>Бублик: never hides, just wanders around the room and barks.</summary>
    public class PuppyPet : Pet
    {
        protected override float SoundInterval => 7f;
        float nextMove;

        protected override void Behave()
        {
            if (State != PetState.Hidden || IsBusy || Time.time < nextMove)
                return;
            nextMove = Time.time + Random.Range(2.5f, 5f);
            if (Game.Surfaces.TrySampleNear(transform.position, 0.9f, out var target))
                StartAction(WalkTo(target, 0.3f));
        }

        public override void OnTreat(Treat treat)
        {
            if (State == PetState.Hidden)
                StartAction(GoEat(treat));
        }
    }
}
