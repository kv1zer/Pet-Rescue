using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PetRescue
{
    /// <summary>
    /// Creates the game objects: pets and hiding props from the imported prefabs
    /// listed in <see cref="PetCatalog"/>, plus the apple treat and soft shadows.
    /// </summary>
    public static class ModelBuilder
    {
        static readonly Dictionary<(Material, Color), Material> sketchCache = new();

        // ---------------------------------------------------------------- pets

        public static Pet BuildPet(PetSpecies species, Transform parent, Vector3 position, Quaternion rotation)
        {
            var root = new GameObject(PetInfo.Name(species));
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(position, rotation);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var model = visual.gameObject.AddComponent<PetModel>();
            var entry = PetCatalog.Instance.Find(species);

            // The prefab is re-skinned with the sketch shader, so it can fade from grey to colour.
            var instance = InstantiateStripped(entry.prefab, visual);
            instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            instance.transform.localScale = Vector3.one * entry.scale;
            if (instance.TryGetComponent<LODGroup>(out var lod))
                lod.enabled = false;
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.name.Contains("_LOD") && !renderer.name.EndsWith("_LOD0"))
                {
                    renderer.gameObject.SetActive(false); // keep only the best LOD
                    continue;
                }
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                    materials[i] = SketchFor(materials[i], entry.tint);
                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (renderer is SkinnedMeshRenderer skinned)
                    skinned.updateWhenOffscreen = true;
                model.Sketched.Add(renderer);
            }
            var animator = instance.GetComponentInChildren<Animator>();
            if (animator != null)
                model.UseAnimator(animator);
            model.Flying = species == PetSpecies.Bird;

            // Stand the model on the floor and measure it.
            var bounds = RendererBounds(instance);
            instance.transform.localPosition = Vector3.up * (visual.position.y - bounds.min.y);
            model.Height = Mathf.Max(0.08f, bounds.size.y);
            model.Radius = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.8f;
            model.Shadow = Shadow(root.transform, model.Radius * 2.6f, species == PetSpecies.Chameleon ? 0.2f : 0.4f);

            var collider = root.AddComponent<SphereCollider>();
            collider.center = Vector3.up * (model.Height * 0.5f);
            collider.radius = Mathf.Max(model.Height, model.Radius * 2f) * 0.6f;

            return species switch
            {
                PetSpecies.Puppy => root.AddComponent<PuppyPet>(),
                PetSpecies.Cat => root.AddComponent<CatPet>(),
                PetSpecies.Bunny => root.AddComponent<BunnyPet>(),
                PetSpecies.Hedgehog => root.AddComponent<HedgehogPet>(),
                PetSpecies.Bird => root.AddComponent<BirdPet>(),
                PetSpecies.Chameleon => root.AddComponent<ChameleonPet>(),
                _ => root.AddComponent<InkBlotBoss>(),
            };
        }

        static Material SketchFor(Material source, Color tint)
        {
            if (source == null)
                return null;
            if (sketchCache.TryGetValue((source, tint), out var cached) && cached != null)
                return cached;

            var material = new Material(PetCatalog.Instance.sketchMaterial) { name = source.name + " (Sketch)" };
            var texture = source.HasProperty("_BaseMap") ? source.GetTexture("_BaseMap") : null;
            if (texture == null && source.HasProperty("_MainTex"))
                texture = source.GetTexture("_MainTex");
            if (texture != null)
                material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Mono", tint == Color.white ? 0f : 1f); // a tinted model is recoloured, not darkened
            return sketchCache[(source, tint)] = material;
        }

        /// <summary>
        /// Instantiates a pack prefab without its scripts, colliders and rigidbodies:
        /// some ship demo controllers that would fight our movement code.
        /// </summary>
        static GameObject InstantiateStripped(GameObject prefab, Transform parent)
        {
            var holder = new GameObject("Holder");
            holder.SetActive(false); // nothing on the copy runs before it is stripped
            var instance = Object.Instantiate(prefab, holder.transform, false);
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            {
                var components = t.GetComponents<Component>();
                for (int i = components.Length - 1; i >= 0; i--) // dependents were added last, so remove them first
                    if (components[i] is MonoBehaviour or Collider or Rigidbody)
                        Object.DestroyImmediate(components[i]);
            }
            instance.transform.SetParent(parent, false);
            Object.Destroy(holder);
            return instance;
        }

        static Bounds RendererBounds(GameObject go)
        {
            var bounds = new Bounds(go.transform.position, Vector3.zero);
            bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                if (!r.gameObject.activeSelf)
                    continue;
                if (first)
                    bounds = r.bounds;
                else
                    bounds.Encapsulate(r.bounds);
                first = false;
            }
            return bounds;
        }

        // ---------------------------------------------------------------- props

        /// <summary>A hiding place: living-room furniture (parts stacked bottom to top).</summary>
        public static HidingProp BuildProp(PropKind kind, Transform parent, Vector3 position, Quaternion rotation)
        {
            var root = new GameObject(kind.ToString());
            root.transform.SetParent(parent, false);
            // Measure in local axes before facing the camera.
            root.transform.SetPositionAndRotation(position, Quaternion.identity);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var prop = root.AddComponent<HidingProp>();
            prop.Kind = kind;
            prop.Visual = visual;

            var entry = PetCatalog.Instance.Find(kind);
            prop.DisplayName = entry.displayName;
            float y = 0f;
            foreach (var part in entry.parts)
            {
                var instance = InstantiateStripped(part, visual);
                instance.transform.localScale = Vector3.one * entry.scale;
                instance.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                if (kind == PropKind.Box)
                {
                    float width = RendererBounds(instance).size.x;
                    if (width > 0.001f)
                        instance.transform.localScale *= 0.35f / width;
                }
                var b = RendererBounds(instance);
                instance.transform.localPosition = Vector3.up * (y - (b.min.y - visual.position.y));
                y += b.size.y * 0.8f;
                foreach (var r in instance.GetComponentsInChildren<Renderer>())
                    r.shadowCastingMode = ShadowCastingMode.Off;
            }

            var bounds = RendererBounds(visual.gameObject);
            var box = root.AddComponent<BoxCollider>();
            box.center = root.transform.InverseTransformPoint(bounds.center);
            box.size = bounds.size;
            prop.Radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
            Shadow(root.transform, prop.Radius * 2.4f, 0.35f);
            root.transform.rotation = rotation;
            return prop;
        }

        // ---------------------------------------------------------------- treat

        public static Treat BuildTreat(Transform parent)
        {
            var root = new GameObject("Treat").transform;
            root.SetParent(parent, false);
            Solid(root, PrimitiveType.Sphere, new Vector3(0f, 0.035f, 0f), new Vector3(0.075f, 0.07f, 0.075f), new Color(0.92f, 0.18f, 0.22f));
            Solid(root, PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(0.008f, 0.015f, 0.008f), new Color(0.45f, 0.3f, 0.2f));
            Shadow(root, 0.12f, 0.35f);
            return root.gameObject.AddComponent<Treat>();
        }

        // ---------------------------------------------------------------- shared

        /// <summary>A soft dark disk that grounds an object on the real floor.</summary>
        public static Transform Shadow(Transform parent, float diameter, float alpha)
        {
            var t = Solid(parent, PrimitiveType.Quad, new Vector3(0f, 0.004f, 0f), new Vector3(diameter, diameter, 1f), new Color(0f, 0f, 0f, alpha));
            t.name = "Shadow";
            t.localRotation = Quaternion.Euler(90f, 0f, 0f);
            t.GetComponent<MeshRenderer>().sharedMaterial = GameAssets.Particle;
            return t;
        }

        /// <summary>A coloured Unity primitive without a collider.</summary>
        public static Transform Solid(Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            Object.DestroyImmediate(go.GetComponent<Collider>()); // at once, before a Rigidbody may be added
            var t = go.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = GameAssets.Lit;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
            return t;
        }
    }
}
