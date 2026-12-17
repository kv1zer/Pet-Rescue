using System.Collections;
using UnityEngine;

namespace PetRescue
{
    public class Treat : MonoBehaviour
    {
        public bool Eaten { get; private set; }
        public bool Landed { get; private set; }
        public Vector3 Spot { get; private set; }

        public void Drop(Vector3 spot)
        {
            Spot = spot;
            var shape = gameObject.AddComponent<SphereCollider>();
            shape.center = Vector3.up * 0.035f;
            shape.radius = 0.037f;
            StartCoroutine(Land());
        }

        // AR meshes can change mid-flight. Land on the selected point without a collider.
        IEnumerator Land()
        {
            const float duration = 0.32f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = t / duration;
                transform.position = Spot + Vector3.up * (0.32f * (1f - k * k));
                yield return null;
            }
            transform.position = Spot;
            Landed = true;
            GameAudio.Instance.PlayAt("pop", Spot, 1f);
            Fx.Puff(Spot);
            GameManager.Instance.Anchor(gameObject);
        }

        public void Eat()
        {
            if (Eaten || !Landed)
                return;
            Eaten = true;
            GameManager.Instance.AppleEaten(this);
            Fx.Puff(transform.position);
            Destroy(gameObject);
        }
    }
}
