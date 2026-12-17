using UnityEngine;

namespace PetRescue
{
    /// <summary>One-shot particle effects built in code.</summary>
    public static class Fx
    {
        public static void Sparkle(Vector3 position, Color color) =>
            Burst(position, Solid(color, Color.white), 18, 0.6f, 0.025f, -0.05f, 0.8f);

        public static void Twinkle(Vector3 position) =>
            Burst(position, Solid(new Color(1f, 1f, 1f, 0.7f), new Color(0.7f, 1f, 0.8f, 0.5f)), 5, 0.15f, 0.018f, -0.02f, 1f);

        public static void Puff(Vector3 position) =>
            Burst(position, Solid(new Color(0.85f, 0.85f, 0.9f, 0.8f), new Color(1f, 1f, 1f, 0.6f)), 14, 0.4f, 0.05f, -0.1f, 0.6f);

        public static void Confetti(Vector3 position) =>
            Burst(position, Rainbow(), 60, 1.6f, 0.03f, 0.9f, 1.4f);

        public static void Ink(Vector3 position) =>
            Burst(position, Solid(new Color(0.12f, 0.06f, 0.2f), new Color(0.3f, 0.15f, 0.4f)), 30, 1.2f, 0.05f, 1.2f, 0.9f);

        public static void ColorExplosion(Vector3 position) =>
            Burst(position, Rainbow(), 180, 2.8f, 0.05f, 0.7f, 2f);

        static ParticleSystem.MinMaxGradient Solid(Color a, Color b) => new(a, b);

        static ParticleSystem.MinMaxGradient Rainbow()
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.35f, 0.4f), 0f),
                    new GradientColorKey(new Color(1f, 0.75f, 0.2f), 0.25f),
                    new GradientColorKey(new Color(0.4f, 0.85f, 0.4f), 0.5f),
                    new GradientColorKey(new Color(0.3f, 0.7f, 1f), 0.75f),
                    new GradientColorKey(new Color(0.75f, 0.45f, 1f), 1f),
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return new ParticleSystem.MinMaxGradient(gradient) { mode = ParticleSystemGradientMode.RandomColor };
        }

        static void Burst(Vector3 position, ParticleSystem.MinMaxGradient colors, int count,
            float speed, float size, float gravity, float lifetime)
        {
            var go = new GameObject("Fx");
            go.transform.position = position;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.6f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = colors;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;
            main.maxParticles = count * 2;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.04f;

            var sizeOverLife = ps.sizeOverLifetime;
            sizeOverLife.enabled = true;
            sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = GameAssets.Particle;
            ps.Play();
        }
    }
}
