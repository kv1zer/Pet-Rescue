using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace PetRescue.EditorTools
{
    /// <summary>
    /// One-click project setup: shared materials, the URP AR background
    /// feature, Android player settings and the game scene.
    /// </summary>
    public static class PetRescueSetup
    {
        const string Root = "Assets/PetRescue";
        const string Resources = Root + "/Resources/PetRescue";
        const string ScenePath = "Assets/Scenes/PetRescue.unity";

        [MenuItem("Pet Rescue/Setup Project")]
        public static void SetupAll()
        {
            CreateMaterials();
            BuildCatalog();
            AddArBackgroundFeature();
            ConfigurePlayer();
            ConfigureScene();
            OrganizeScene();
            ConfigureBuildScenes();
            AssetDatabase.SaveAssets();
            Debug.Log("[PetRescue] Project setup complete.");
        }

        // ------------------------------------------------------------ hierarchy

        /// <summary>
        /// Lays the game out in the Hierarchy: one object per manager under "Managers",
        /// plus "UI", "EventSystem" and "Level", and links them in the GameManager Inspector.
        /// </summary>
        [MenuItem("Pet Rescue/Organize Scene")]
        public static void OrganizeScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath);

            var managers = Child(null, "Managers");
            var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
            if (game == null)
                game = new GameObject("GameManager").AddComponent<GameManager>();
            game.name = "GameManager";
            game.transform.SetParent(managers, false);
            game.transform.SetAsFirstSibling();

            var link = new SerializedObject(game);
            link.FindProperty("audioManager").objectReferenceValue = Single<GameAudio>(managers, "AudioManager");
            link.FindProperty("surfaceManager").objectReferenceValue = Single<SurfaceProvider>(managers, "SurfaceManager");
            link.FindProperty("lens").objectReferenceValue = Single<Lens>(managers, "Lens");
            link.FindProperty("manipulator").objectReferenceValue = Single<Manipulator>(managers, "Manipulator");
            link.FindProperty("ui").objectReferenceValue = Single<GameUI>(null, "UI");
            link.FindProperty("levelRoot").objectReferenceValue = Child(null, "Level");
            link.ApplyModifiedPropertiesWithoutUndo();

            if (UnityEngine.Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[PetRescue] Scene organized: Managers, UI, EventSystem, Level.");
        }

        /// <summary>Runs <see cref="OrganizeScene"/> once, the first time the project opens with the old layout.</summary>
        [InitializeOnLoadMethod]
        static void OrganizeOnce()
        {
            if (Application.isBatchMode || EditorPrefs.GetBool("PetRescue.SceneOrganized"))
                return;
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    return;
                EditorPrefs.SetBool("PetRescue.SceneOrganized", true);
                OrganizeScene();
            };
        }

        /// <summary>The scene object with this component; created under the parent if missing.</summary>
        static T Single<T>(Transform parent, string name) where T : Component
        {
            var found = UnityEngine.Object.FindFirstObjectByType<T>();
            if (found != null && found.GetComponent<GameManager>() != null)
            {
                UnityEngine.Object.DestroyImmediate(found); // old layout kept every manager on the GameManager object
                found = null;
            }
            if (found == null)
                found = Child(parent, name).gameObject.AddComponent<T>();
            found.name = name;
            found.transform.SetParent(parent, false);
            return found;
        }

        /// <summary>A child (or root object) with this name; created if missing.</summary>
        static Transform Child(Transform parent, string name)
        {
            var existing = parent != null ? parent.Find(name) : GameObject.Find(name)?.transform;
            if (existing != null)
                return existing;
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        // ------------------------------------------------------------ materials

        static void CreateMaterials()
        {
            EnsureFolder(Resources);

            var dot = SaveTexture("Dot", 64, d => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.35f, d)), TextureWrapMode.Repeat);
            var soft = SaveTexture("Soft", 64, d => Mathf.Pow(Mathf.Clamp01(1f - d), 1.6f), TextureWrapMode.Clamp);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var unlit = Shader.Find("Universal Render Pipeline/Unlit");
            var particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");

            Mat("PetLit", lit, m =>
            {
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.35f);
            });
            Mat("Particle", particles, m =>
            {
                m.SetTexture("_BaseMap", soft);
                m.SetColor("_BaseColor", Color.white);
                MakeTransparent(m);
            });
            Mat("PlaneDots", unlit, m =>
            {
                m.SetTexture("_BaseMap", dot);
                m.SetTextureScale("_BaseMap", new Vector2(12f, 12f));
                m.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.55f));
                m.SetFloat("_Cull", (float)CullMode.Off);
                MakeTransparent(m);
            });
        }

        // ------------------------------------------------------------ Asset Store content

        const string Quirky = "Assets/Quirky Series Ultimate/FREE/Prefabs/";
        const string Ithappy = "Assets/ithappy/Animals_FREE/Prefabs/";
        const string Room = Root + "/LowPolyLivingRoomPack/Prefabs/";
        const string Sounds = "Assets/Casual Game Sounds U6/CasualGameSounds/DM-CGS-";

        // Species → imported prefab, the scale that makes it pet-sized in a real room, and a tint.
        static readonly (PetSpecies species, string path, float scale, Color tint)[] PetSources =
        {
            (PetSpecies.Puppy, Ithappy + "Dog_001.prefab", 0.42f, Color.white),
            (PetSpecies.Cat, Ithappy + "Kitty_001.prefab", 0.8f, Color.white),
            (PetSpecies.Bird, Quirky + "Sparrow.prefab", 0.28f, Color.white),
            (PetSpecies.Chameleon, Quirky + "Gecko.prefab", 0.32f, Color.white),
            (PetSpecies.Bunny, Quirky + "Pudu.prefab", 0.3f, Color.white),
            (PetSpecies.Hedgehog, Quirky + "Muskrat.prefab", 0.35f, Color.white),
            (PetSpecies.InkBlot, "Assets/RPG Monster DUO PBR Polyart/Prefabs/PolyartDefault/SlimePolyart.prefab", 0.38f,
                new Color(0.32f, 0.2f, 0.55f)),
        };

        // Hiding places → living-room furniture, scaled up from dollhouse size.
        static readonly (PropKind kind, string name, string[] parts, float scale)[] PropSources =
        {
            (PropKind.Box, "Коробка", new[] { "Box_1" }, 2f),
            (PropKind.Bush, "Куст в горшке", new[] { "PottedPlant_Tall_1" }, 1.6f),
            (PropKind.Pillows, "Подушки", new[] { "Pillow_Square_1", "Pillow_Square_2", "Pillow_Square_1" }, 3f),
            (PropKind.Bucket, "Кресло", new[] { "Armchair_Classic" }, 2.6f),
        };

        // Game sound id → Dustyroom clip number, picked by length and pitch contour.
        static readonly (string id, int clip, float volume)[] SoundSources =
        {
            ("tap", 21, 0.6f), ("ping", 15, 0.5f), ("reveal", 7, 0.9f), ("rescue", 28, 1f),
            ("victory", 11, 1f), ("star", 31, 0.9f), ("fail", 2, 0.8f), ("pop", 32, 0.9f),
            ("whoosh", 39, 0.8f), ("splash", 46, 1f),
        };

        static void BuildCatalog()
        {
            var sketch = Shader.Find("PetRescue/Sketch");
            Mat("Sketch", sketch, m => m.SetFloat("_Saturation", 1f));

            string path = $"{Resources}/PetCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<PetCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<PetCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }
            catalog.sketchMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Resources}/Sketch.mat");

            var pets = new System.Collections.Generic.List<PetCatalog.PetEntry>();
            foreach (var (species, prefabPath, scale, tint) in PetSources)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab != null)
                    pets.Add(new PetCatalog.PetEntry { species = species, prefab = prefab, scale = scale, tint = tint });
                else
                    Debug.LogWarning($"[PetRescue] {prefabPath} not found; {species} uses the built-in model.");
            }
            catalog.pets = pets.ToArray();

            var props = new System.Collections.Generic.List<PetCatalog.PropEntry>();
            foreach (var (kind, displayName, parts, scale) in PropSources)
            {
                var prefabs = new System.Collections.Generic.List<GameObject>();
                foreach (var part in parts)
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Room}{part}.prefab");
                    if (prefab != null)
                        prefabs.Add(prefab);
                }
                if (prefabs.Count > 0)
                    props.Add(new PetCatalog.PropEntry { kind = kind, displayName = displayName, parts = prefabs.ToArray(), scale = scale });
            }
            catalog.props = props.ToArray();

            var sounds = new System.Collections.Generic.List<PetCatalog.SoundEntry>();
            foreach (var (id, number, volume) in SoundSources)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{Sounds}{number:00}.wav");
                if (clip != null)
                    sounds.Add(new PetCatalog.SoundEntry { id = id, clip = clip, volume = volume });
            }
            catalog.sounds = sounds.ToArray();

            EditorUtility.SetDirty(catalog);
            Debug.Log($"[PetRescue] Catalog: {pets.Count} imported pets, {props.Count} props, {sounds.Count} sounds.");
        }

        static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        static void Mat(string name, Shader shader, Action<Material> configure)
        {
            string path = $"{Resources}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.shader = shader;
            }
            configure(material);
            EditorUtility.SetDirty(material);
        }

        static Texture2D SaveTexture(string name, int size, Func<float, float> alphaByDistance, TextureWrapMode wrap)
        {
            string path = $"{Resources}/{name}.png";
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f;
                    float dy = (y + 0.5f) / size * 2f - 1f;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alphaByDistance(Mathf.Sqrt(dx * dx + dy * dy)))));
                }
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = wrap;
            importer.mipmapEnabled = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------ URP

        /// <summary>Without this renderer feature the camera feed is black on Android.</summary>
        static void AddArBackgroundFeature()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:UniversalRendererData", new[] { "Assets" }))
            {
                var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(guid));
                if (data == null || data.rendererFeatures.Exists(f => f is ARBackgroundRendererFeature))
                    continue;

                var feature = ScriptableObject.CreateInstance<ARBackgroundRendererFeature>();
                feature.name = "ARBackgroundRendererFeature";
                AssetDatabase.AddObjectToAsset(feature, data);
                AssetDatabase.SaveAssets();
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId);

                var so = new SerializedObject(data);
                var features = so.FindProperty("m_RendererFeatures");
                var map = so.FindProperty("m_RendererFeatureMap");
                int index = features.arraySize;
                features.InsertArrayElementAtIndex(index);
                features.GetArrayElementAtIndex(index).objectReferenceValue = feature;
                map.InsertArrayElementAtIndex(index);
                map.GetArrayElementAtIndex(index).longValue = localId;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(data);
                Debug.Log($"[PetRescue] Added ARBackgroundRendererFeature to {data.name}.");
            }
        }

        // ------------------------------------------------------------ player

        internal static void ConfigurePlayer()
        {
            // ARCore with Vulkan needs API 29+ and an extra renderer feature; GLES3 works everywhere.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.artpetrescue.game");
            PlayerSettings.productName = "Art Pet Rescue";

            var arCore = ARCoreSettings.GetOrCreateSettings();
            arCore.requirement = ARCoreSettings.Requirement.Optional;
            arCore.depth = ARCoreSettings.Requirement.Optional;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            if ((int)PlayerSettings.Android.minSdkVersion < 25)
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;
        }

        // ------------------------------------------------------------ scene

        static void ConfigureScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath);

            // The old prototype scripts read the legacy Input class, which throws
            // because the project uses the Input System only.
            foreach (var behaviour in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string type = behaviour.GetType().Name;
                if (type is "PetPlacement" or "PetInteraction" or "PrototypePetRescue")
                    UnityEngine.Object.DestroyImmediate(behaviour);
            }

            foreach (var canvas in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (canvas.name == "Canvas")
                    canvas.gameObject.SetActive(false);

            if (UnityEngine.Object.FindFirstObjectByType<GameManager>() == null)
                new GameObject("PetRescue").AddComponent<GameManager>();

            var planes = UnityEngine.Object.FindFirstObjectByType<ARPlaneManager>();
            if (planes != null)
            {
                planes.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
                planes.planePrefab = null;
                EditorUtility.SetDirty(planes);
            }

            var cam = Camera.main;
            if (cam != null)
            {
                cam.nearClipPlane = 0.05f;
                var occlusion = cam.GetComponent<AROcclusionManager>();
                if (occlusion == null)
                    occlusion = cam.gameObject.AddComponent<AROcclusionManager>();
                occlusion.requestedEnvironmentDepthMode = EnvironmentDepthMode.Medium;
                occlusion.requestedOcclusionPreferenceMode = OcclusionPreferenceMode.PreferEnvironmentOcclusion;
                EditorUtility.SetDirty(cam.gameObject);
            }

            var sun = UnityEngine.Object.FindFirstObjectByType<Light>();
            if (sun != null && sun.type == LightType.Directional && sun.GetComponent<ARLightEstimator>() == null)
                sun.gameObject.AddComponent<ARLightEstimator>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static void ConfigureBuildScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene> { new(ScenePath, true) };
            foreach (var s in scenes)
                if (s.path != ScenePath)
                    list.Add(new EditorBuildSettingsScene(s.path, false));
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
