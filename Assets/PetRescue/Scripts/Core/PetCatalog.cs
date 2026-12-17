using System;
using UnityEngine;

namespace PetRescue
{
    /// <summary>
    /// Links the game to imported Asset Store content: animated pet prefabs and
    /// sound clips. Species without a prefab fall back to the built-in models,
    /// and sounds without a clip fall back to the synthesized ones.
    /// Filled by the "Pet Rescue/Setup Project" menu.
    /// </summary>
    [CreateAssetMenu(menuName = "Pet Rescue/Pet Catalog")]
    public class PetCatalog : ScriptableObject
    {
        [Serializable]
        public class PetEntry
        {
            public PetSpecies species;
            public GameObject prefab;
            [Tooltip("Uniform scale applied to the prefab, so it is pet-sized in a real room.")]
            public float scale = 0.3f;
            [Tooltip("Multiplied into the texture: lets the slime become an inky blot.")]
            public Color tint = Color.white;
        }

        [Serializable]
        public class PropEntry
        {
            public PropKind kind;
            public string displayName;
            [Tooltip("Stacked bottom to top, e.g. a pile of pillows.")]
            public GameObject[] parts = new GameObject[0];
            public float scale = 1f;
        }

        [Serializable]
        public class SoundEntry
        {
            public string id;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume = 1f;
        }

        public Material sketchMaterial;
        public PetEntry[] pets = new PetEntry[0];
        public PropEntry[] props = new PropEntry[0];
        public SoundEntry[] sounds = new SoundEntry[0];

        static PetCatalog instance;
        static bool loaded;

        public static PetCatalog Instance
        {
            get
            {
                if (!loaded)
                {
                    loaded = true;
                    instance = Resources.Load<PetCatalog>("PetRescue/PetCatalog");
                }
                return instance;
            }
        }

        public PetEntry Find(PetSpecies species)
        {
            foreach (var entry in pets)
                if (entry.species == species && entry.prefab != null)
                    return entry;
            return null;
        }

        public PropEntry Find(PropKind kind)
        {
            foreach (var entry in props)
                if (entry.kind == kind && entry.parts.Length > 0 && entry.parts[0] != null)
                    return entry;
            return null;
        }
    }
}
