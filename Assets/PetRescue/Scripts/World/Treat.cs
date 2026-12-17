using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// An apple thrown onto a surface to lure hiding pets out. It falls with real
    /// physics (Rigidbody) and lands on the collider of the scanned floor.
    /// </summary>
    public class Treat : MonoBehaviour
    {
        public bool Eaten { get; private set; }

        /// <summary>Where the apple lands: pets walk here.</summary>
        public Vector3 Spot { get; private set; }

        bool landed;

        public void Drop(Vector3 spot)
        {
            Spot = spot;
            transform.position = spot + Vector3.up * 0.5f;
            var shape = gameObject.AddComponent<SphereCollider>();
            shape.center = Vector3.up * 0.035f; // the apple model sits 3.5 cm above its pivot
            shape.radius = 0.037f;
            var body = gameObject.AddComponent<Rigidbody>();
            body.mass = 0.2f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            Destroy(gameObject, 25f);
        }

        void OnCollisionEnter()
        {
            if (landed)
                return;
            landed = true;
            GetComponent<Rigidbody>().isKinematic = true; // from now on the anchor holds it, not physics
            GameAudio.Instance.PlayAt("pop", transform.position, 1f);
            Fx.Puff(transform.position);
            GameManager.Instance.Anchor(gameObject); // stays put on the real floor
        }

        public void Eat()
        {
            if (Eaten)
                return;
            Eaten = true;
            Fx.Puff(transform.position);
            Destroy(gameObject, 0.1f);
        }
    }
}
