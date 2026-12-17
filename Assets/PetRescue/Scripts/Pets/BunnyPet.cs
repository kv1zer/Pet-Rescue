using System.Collections;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Пуня (a pudu fawn): hops around non-stop, which halves how fast he reveals.
    /// Once found he waits a few seconds, then hops off if not tapped.
    /// </summary>
    public class BunnyPet : Pet
    {
        const float FoundPatience = 7f;
        float nextHop;

        public override float RevealSpeed => IsBusy ? 0.3f : 0.65f;
        protected override float SoundInterval => 8f;

        protected override void Behave()
        {
            if (State == PetState.Found)
            {
                if (Time.time - FoundTime > FoundPatience)
                {
                    ReturnToHidden(0.5f);
                    Game.UI.Toast("Пуня ускакал! В следующий раз касайся быстрее");
                    StartAction(HopAway(3));
                }
                return;
            }

            if (IsBusy || Time.time < nextHop)
                return;
            nextHop = Time.time + Random.Range(1.2f, 2.8f);
            StartAction(HopAway(1));
        }

        IEnumerator HopAway(int hops)
        {
            for (int i = 0; i < hops; i++)
            {
                if (!Game.Surfaces.TrySampleNear(transform.position, 0.6f, out var target))
                    yield break;
                GameAudio.Instance.PlayAt("boing", Center, 0.4f);
                yield return WalkTo(target, 0.9f, hop: true);
            }
        }

        public override void OnTreat(Treat treat)
        {
            if (State != PetState.Hidden)
                return;
            StartAction(EatThenRest(treat));
        }

        IEnumerator EatThenRest(Treat treat)
        {
            yield return GoEat(treat);
            nextHop = Time.time + 6f;
        }
    }
}
