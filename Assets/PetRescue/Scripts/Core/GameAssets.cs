using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Shared materials. The assets live in Resources/PetRescue (created by the
    /// "Pet Rescue/Setup Project" menu) so the shaders they use ship in the build.
    /// </summary>
    public static class GameAssets
    {
        static Material lit, particle, plane;

        public static Material Lit => lit != null ? lit : (lit = Load("PetLit", "Universal Render Pipeline/Lit"));
        public static Material Particle => particle != null ? particle : (particle = Load("Particle", "Universal Render Pipeline/Particles/Unlit"));

        // A runtime copy, because the plane colour is faded in and out during play.
        public static Material Plane => plane != null ? plane : (plane = new Material(Load("PlaneDots", "Universal Render Pipeline/Unlit")));

        static Material Load(string name, string fallbackShader)
        {
            var material = Resources.Load<Material>("PetRescue/" + name);
            if (material != null)
                return material;

            Debug.LogWarning($"[PetRescue] Material '{name}' is missing. Run the menu 'Pet Rescue/Setup Project'.");
            var shader = Shader.Find(fallbackShader);
            return new Material(shader != null ? shader : Shader.Find("Sprites/Default"));
        }
    }
}
