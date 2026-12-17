using System.Collections;
using UnityEngine;

namespace PetRescue
{
    /// <summary>A virtual box, bush or pillow pile that pets hide behind or inside.</summary>
    public class HidingProp : MonoBehaviour
    {
        public PropKind Kind;
        public float Radius = 0.2f;
        public string DisplayName;
        public Transform Visual;
        public Pet Occupant;

        Coroutine shake;

        public void Rustle(float strength = 1f)
        {
            if (shake != null)
                StopCoroutine(shake);
            shake = StartCoroutine(Shake(strength));
            GameAudio.Instance.PlayAt(Kind == PropKind.Bush ? "rustle" : "tap", transform.position + Vector3.up * 0.2f, 1f);
        }

        /// <summary>The player tapped this prop to check it.</summary>
        public void Poke()
        {
            Rustle(1.3f);
            if (Occupant != null && Occupant.State == PetState.Hidden)
                Occupant.OnPropPoked();
            else
                GameManager.Instance.UI.Toast($"{DisplayName}: тут никого нет");
        }

        IEnumerator Shake(float strength)
        {
            const float duration = 0.5f;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = (1f - t / duration) * strength;
                Visual.localRotation = Quaternion.Euler(Mathf.Sin(t * 50f) * 4f * k, 0f, Mathf.Cos(t * 43f) * 4f * k);
                yield return null;
            }
            Visual.localRotation = Quaternion.identity;
            shake = null;
        }
    }
}
