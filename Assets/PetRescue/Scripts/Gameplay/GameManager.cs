using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace PetRescue
{
    /// <summary>
    /// Runs the game: menu → story → room scan → hunt → results.
    /// Spawns props and pets on the scanned surfaces and tracks progress.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene objects (set in the Inspector)")]
        [SerializeField] GameAudio audioManager;
        [SerializeField] SurfaceProvider surfaceManager;
        [SerializeField] Lens lens;
        [SerializeField] Manipulator manipulator;
        [SerializeField] GameUI ui;
        [Tooltip("Pets, props and apples of the current level are spawned here.")]
        [SerializeField] Transform levelRoot;

        public Camera Cam { get; private set; }
        public GameUI UI => ui;
        public SurfaceProvider Surfaces => surfaceManager;
        public SaveData Save { get; private set; }
        public bool IsPlaying { get; private set; }

        public readonly List<Pet> Pets = new();
        readonly List<HidingProp> props = new();
        readonly List<Vector3> occupied = new();
        readonly Queue<PetSpecies> captives = new();

        ARSession arSession;
        ARAnchorManager anchors;
        bool paused;
        bool trackingLost;
        public bool IsPaused => paused || trackingLost;
        ChapterDef chapter;
        int chapterIndex;
        bool freePlay;
        int rescued, total, treats, hints;
        Treat apple;
        float timer;
        bool bossDefeated;
        Pet hintTarget;
        float hintUntil;

        void Awake()
        {
            Instance = this;
            Save = SaveData.Load();
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        IEnumerator Start()
        {
            Cam = Camera.main;
            Cam.nearClipPlane = 0.05f;
            // Normally these are set in the Inspector; if one is empty, add it here so the game still runs.
            if (audioManager == null) audioManager = gameObject.AddComponent<GameAudio>();
            if (surfaceManager == null) surfaceManager = gameObject.AddComponent<SurfaceProvider>();
            if (lens == null) lens = gameObject.AddComponent<Lens>();
            if (manipulator == null) manipulator = gameObject.AddComponent<Manipulator>();
            if (ui == null) ui = gameObject.AddComponent<GameUI>();
            if (levelRoot == null) levelRoot = new GameObject("Level").transform;
            Surfaces.IsBlocked = InsideProp;
            UI.Build(this);
            UI.ShowLoading("Кисточка готовит Волшебную Линзу…");

            arSession = FindFirstObjectByType<ARSession>();
            yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.NeedsInstall)
                yield return ARSession.Install();

            var origin = FindFirstObjectByType<XROrigin>();
            string arProblem = arSession == null || origin == null || ARSession.state != ARSessionState.Ready
                ? "Дополненная реальность недоступна. На Android проверь поддержку ARCore и наличие «Сервисов Google Play для AR»."
                : null;

            if (arProblem == null)
            {
                yield return RequestCameraAccess();
                if (!HasCameraAccess())
                    arProblem = "Камера недоступна. Разреши доступ к камере в настройках телефона и перезапусти игру для режима AR.";
            }

            if (arProblem != null)
            {
                Debug.Log($"[PetRescue] AR unavailable: state={ARSession.state}, camera={HasCameraAccess()}");
                if (!Application.isEditor)
                {
                    bool chosen = false;
                    UI.ShowARProblem(arProblem, () => chosen = true);
                    yield return new WaitUntil(() => chosen);
                }
                EnableFallback();
            }
            else
            {
                anchors = origin.GetComponent<ARAnchorManager>();
                if (anchors == null)
                    anchors = origin.gameObject.AddComponent<ARAnchorManager>();
                arSession.enabled = true;
            }

            GameAudio.Instance.PlayMusic();
            ShowMenu();
        }

        static bool HasCameraAccess()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return Permission.HasUserAuthorizedPermission(Permission.Camera);
#elif UNITY_IOS && !UNITY_EDITOR
            return Application.HasUserAuthorization(UserAuthorization.WebCam);
#else
            return true;
#endif
        }

        static IEnumerator RequestCameraAccess()
        {
            if (HasCameraAccess())
                yield break;
#if UNITY_ANDROID && !UNITY_EDITOR
            bool finished = false;
            var callbacks = new PermissionCallbacks();
            callbacks.PermissionGranted += _ => finished = true;
            callbacks.PermissionDenied += _ => finished = true;
            Permission.RequestUserPermission(Permission.Camera, callbacks);
            float timeout = Time.realtimeSinceStartup + 30f;
            yield return new WaitUntil(() => finished || HasCameraAccess() || Time.realtimeSinceStartup >= timeout);
#elif UNITY_IOS && !UNITY_EDITOR
            yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
#endif
        }

        /// <summary>No AR: a virtual room and a drag-to-look camera.</summary>
        void EnableFallback()
        {
            if (arSession != null)
                arSession.enabled = false;
            anchors = null;
            Surfaces.EnableFallbackRoom();
            foreach (var behaviour in Cam.GetComponents<Behaviour>())
                if (behaviour.GetType().Name is "TrackedPoseDriver" or "ARCameraBackground" or "ARCameraManager" or "AROcclusionManager")
                    behaviour.enabled = false;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color(0.8f, 0.87f, 0.95f);
            Cam.transform.SetPositionAndRotation(new Vector3(0f, 1.4f, -1.2f), Quaternion.Euler(20f, 0f, 0f));
            Cam.gameObject.AddComponent<FallbackCameraController>();
        }

        /// <summary>Pins an object to the real world with an AR anchor (no-op in the virtual room).</summary>
        public void Anchor(GameObject go)
        {
            if (anchors != null && go.GetComponent<ARAnchor>() == null)
                go.AddComponent<ARAnchor>();
        }

        /// <summary>Unpins an object so it can be moved; <see cref="Anchor"/> pins it again.</summary>
        public void Unanchor(GameObject go)
        {
            if (go.TryGetComponent<ARAnchor>(out var anchor))
                Destroy(anchor);
        }

        // ================================================================ menu flow

        /// <summary>Freezes the hunt (pets, timer, effects) while the pause dialog is open.</summary>
        public void SetPaused(bool value)
        {
            paused = value;
            Time.timeScale = IsPaused ? 0f : 1f;
        }

        void SetTrackingLost(bool lost)
        {
            if (trackingLost == lost)
                return;
            trackingLost = lost;
            UI.ShowTrackingWarning(lost);
            SetPaused(paused);
        }

        public void ShowMenu()
        {
            SetTrackingLost(false);
            SetPaused(false);
            StopAllCoroutines();
            ClearLevel();
            Surfaces.ShowPlanes(false);
            UI.ShowMenu(Save);
        }

        public void ContinueGame()
        {
            if (Save.FreePlayUnlocked)
                StartFreePlay();
            else
                StartChapter(Save.unlocked - 1);
        }

        public void StartChapter(int index)
        {
            freePlay = false;
            chapterIndex = Mathf.Clamp(index, 0, LevelDatabase.Chapters.Length - 1);
            Begin(LevelDatabase.Chapters[chapterIndex]);
        }

        public void StartFreePlay()
        {
            freePlay = true;
            Begin(LevelDatabase.CreateFreePlay(Save.freeRuns));
        }

        void Begin(ChapterDef def)
        {
            StopAllCoroutines();
            ClearLevel();
            chapter = def;
            UI.ShowStory(def.Intro, () => StartCoroutine(ScanThenPlay()));
        }

        public void RetryScan()
        {
            if (IsPlaying || Surfaces.IsFallback || arSession == null)
                return;
            arSession.enabled = true;
            if (arSession.subsystem != null)
                arSession.Reset();
            Surfaces.StartScanning();
            UI.Toast("Сканирование начато заново. Смести телефон в сторону на 20–30 см");
        }

        IEnumerator ScanThenPlay()
        {
            Surfaces.StartScanning();
            bool go = false;
            bool virtualRoom = false;
            const float requiredArea = 0.35f;
            UI.ShowScanning(() => go = true, () => virtualRoom = true);
            while (!Surfaces.IsFallback)
            {
                if (virtualRoom)
                {
                    EnableFallback();
                    break;
                }

                float area = Surfaces.TotalArea();
                bool tracking = Surfaces.IsDetecting && ARSession.state == ARSessionState.SessionTracking;
                bool ready = tracking && area >= requiredArea;
                if (go && ready)
                {
                    if (Surfaces.HasVisibleSurface())
                        break;
                    UI.Toast("Наклони телефон вниз, чтобы видеть отмеченный пол или стол");
                }
                go = false;

                string hint = ScanHint(tracking, ready, area);
                if (tracking)
                    hint += $"\n<color=#167B77>Пол и столы: {area:0.00} м²</color>   <color=#BF4940>Стен: {Surfaces.Walls.Count}</color>";
                float progress = tracking ? Mathf.Clamp01(area / requiredArea) : 0f;
                UI.SetScanProgress(ready ? 1f : progress, ready, hint);
                yield return null;
            }

            Debug.Log($"[PetRescue] Hunt started: virtual={Surfaces.IsFallback}, state={ARSession.state}, " +
                $"planes={Surfaces.HorizontalCount}, area={Surfaces.TotalArea():0.00} m2");

            Surfaces.ShowPlanes(false);
            SpawnLevel();
            IsPlaying = true;
            UI.ShowHud(chapter.Title);
            RefreshHud();
            foreach (var tip in chapter.Tips)
                UI.Toast(tip);
        }

        string ScanHint(bool tracking, bool ready, float area)
        {
            if (ready)
                return Surfaces.Walls.Count == 0
                    ? "Пол найден. Медленно осмотри стены по кругу"
                    : "Проверь границы на плане и наведи камеру на пол";
            if (tracking && area > 0f)
                return "Наведи камеру на соседний участок пола или стол";
            if (tracking)
                return "Направь камеру вниз и смести телефон вбок на 20–30 см над полом с рисунком.";
            if (!HasCameraAccess())
                return "Разреши доступ к камере в настройках телефона";
            return ARSession.notTrackingReason switch
            {
                NotTrackingReason.InsufficientLight => "Слишком темно. Включи свет и наведи камеру на пол.",
                NotTrackingReason.InsufficientFeatures => "Наведи камеру на ковёр или участок пола с рисунком.",
                NotTrackingReason.ExcessiveMotion => "Двигай телефон медленнее.",
                NotTrackingReason.CameraUnavailable => "Камера занята или недоступна. Закрой другие приложения с камерой.",
                _ => "Камера настраивается. Наведи её на хорошо освещённый пол и медленно двигай телефон.",
            };
        }

        // ================================================================ level

        void ClearLevel()
        {
            if (levelRoot != null)
                foreach (Transform child in levelRoot)
                    Destroy(child.gameObject); // the Level object stays in the scene, only its content goes
            apple = null;
            IsPlaying = false;
            Pets.Clear();
            props.Clear();
            occupied.Clear();
            captives.Clear();
            bossDefeated = false;
            hintTarget = null;
            hintUntil = 0f;
            lens?.ResetState();
        }

        void SpawnLevel()
        {
            foreach (var kind in chapter.Props)
            {
                var spot = FindSpot(1f, 0.8f);
                var prop = ModelBuilder.BuildProp(kind, levelRoot, spot, FacingCamera(spot));
                Anchor(prop.gameObject);
                props.Add(prop);
            }
            foreach (var species in chapter.Pets)
                SpawnPet(species, null);
            foreach (var species in chapter.Captives)
                captives.Enqueue(species);
            if (chapter.Boss)
                SpawnPet(PetSpecies.InkBlot, null);

            rescued = 0;
            total = chapter.Pets.Length + chapter.Captives.Length;
            treats = chapter.Treats;
            hints = chapter.Hints;
            timer = 0f;
        }

        /// <summary>Шуршик starts in a bush, Мурка behind a box; everyone else on a free spot.</summary>
        Pet SpawnPet(PetSpecies species, Vector3? at)
        {
            HidingProp prop = null;
            Vector3 position;
            if (at.HasValue)
                position = at.Value;
            else if (species == PetSpecies.Hedgehog && (prop = FindFreeProp(null, PropKind.Bush)) != null)
                position = prop.transform.position;
            else if (species == PetSpecies.Cat && (prop = FindFreeProp(null, PropKind.Box, PropKind.Pillows, PropKind.Bucket)) != null)
                position = BehindProp(prop);
            else
                position = FindSpot(1f, 0.7f);

            var pet = ModelBuilder.BuildPet(species, levelRoot, position, FacingCamera(position));
            pet.Setup(species, pet.GetComponentInChildren<PetModel>(), prop);
            Pets.Add(pet);
            return pet;
        }

        Quaternion FacingCamera(Vector3 position)
        {
            var d = Flat(Cam.transform.position - position);
            return d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d) : Quaternion.identity;
        }

        /// <summary>A free prop of one of the kinds, other than <paramref name="except"/>.</summary>
        public HidingProp FindFreeProp(HidingProp except, params PropKind[] kinds) =>
            props.Find(p => p != null && p != except && p.Occupant == null && System.Array.IndexOf(kinds, p.Kind) >= 0);

        /// <summary>A free spot on the far side of a prop as seen from the player (or the nearest free side).</summary>
        public Vector3 BehindProp(HidingProp prop)
        {
            var away = Flat(prop.transform.position - Cam.transform.position).normalized;
            float distance = prop.Radius + 0.14f;
            foreach (float turn in new[] { 0f, 45f, -45f, 90f, -90f, 135f, -135f, 180f })
            {
                var spot = prop.transform.position + Quaternion.Euler(0f, turn, 0f) * away * distance;
                if (Surfaces.IsFreeSpot(spot) && Surfaces.InView(spot))
                    return spot;
            }
            return FindSpot(0.5f, 0.2f, reserve: false);
        }

        /// <summary>Pets must not walk into props.</summary>
        bool InsideProp(Vector3 point) =>
            props.Exists(p => p != null && Flat(point - p.transform.position).magnitude < p.Radius + 0.05f);

        /// <summary>
        /// Prefer visible points, then maximize clearance between objects.
        /// </summary>
        /// <param name="reserve">Remember the spot so later spawns keep away from it.</param>
        public Vector3 FindSpot(float minFromCamera, float minSeparation, bool reserve = true)
        {
            Vector3 eye = Cam.transform.position;
            Vector3 best = eye + Flat(Cam.transform.forward).normalized * 1.5f; // fallback: in front of the player
            best.y = Surfaces.FloorHeight();
            float bestScore = float.MinValue;
            for (int i = 0; i < 64; i++)
            {
                Vector2 screen = new Vector2(Random.Range(0.16f, 0.84f) * Screen.width,
                    Random.Range(0.22f, 0.73f) * Screen.height);
                if (!Surfaces.ProjectScreen(screen, out var p) && !Surfaces.TrySample(out p))
                    continue;
                float fromCamera = Flat(p - eye).magnitude;
                float separation = 3f;
                foreach (var o in occupied)
                    separation = Mathf.Min(separation, Vector3.Distance(o, p));

                float score = Mathf.Min(separation, 2f) + Mathf.Min(fromCamera, 3f) * 0.5f + Random.value * 0.5f;
                if (Surfaces.InView(p)) score += 30f;
                if (InsideProp(p)) score -= 20f;
                if (fromCamera < minFromCamera) score -= 2f;
                if (separation < minSeparation) score -= 2f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = p;
                }
            }
            if (reserve)
                occupied.Add(best);
            return best;
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0f, v.z);

        // ================================================================ play

        void Update()
        {
            if (!IsPlaying)
                return;
            SetTrackingLost(!Surfaces.IsFallback && ARSession.state != ARSessionState.SessionTracking);
            if (IsPaused)
                return;
            timer += Time.deltaTime;
            UI.SetTimer(timer);
            lens.Tick(Time.deltaTime);
            manipulator.Tick();
            bool guide = hintTarget != null && hintTarget.State != PetState.Rescued && Time.time < hintUntil;
            UI.SetGuide(guide, guide ? Cam.WorldToViewportPoint(hintTarget.Center) : default);
        }

        void RefreshHud()
        {
            UI.SetCounter(rescued, total);
            UI.SetTreats(treats);
            UI.SetHints(hints);
        }

        /// <summary>Drops an apple where the lens points; hidden pets nearby come out to eat it.</summary>
        public void ThrowTreat()
        {
            if (!IsPlaying || IsPaused || treats <= 0)
                return;
            if (!Surfaces.RaycastScreen(new Vector2(Screen.width, Screen.height) * 0.5f, out var point))
            {
                UI.Toast("Наведи линзу на пол или стол, чтобы бросить угощение");
                GameAudio.Instance.Play("fail");
                return;
            }

            if (!Surfaces.IsFreeSpot(point))
            {
                UI.Toast("Выбери свободное место рядом с укрытием");
                return;
            }

            var nearest = FindHungryPet(point);
            if (nearest == null)
            {
                UI.Toast("Рядом нет желающих. Яблоко осталось у тебя");
                return;
            }

            if (apple != null)
                Destroy(apple.gameObject);
            apple = ModelBuilder.BuildTreat(levelRoot);
            apple.Drop(point);
            GameAudio.Instance.Play("whoosh", 0.6f);
            nearest.OnTreat(apple);
        }

        Pet FindHungryPet(Vector3 point)
        {
            Pet nearest = null;
            float best = float.MaxValue;
            foreach (var pet in Pets)
            {
                if (pet == null || !pet.AcceptsApple || pet.State != PetState.Hidden)
                    continue;
                float distance = Vector3.Distance(pet.transform.position, point);
                if (distance > (pet.Prop != null ? 2.5f : 2f) || !Surfaces.CanReach(pet.transform.position, point))
                    continue;
                if (pet is HedgehogPet h && h.IsInside)
                    return pet;
                if (distance >= best)
                    continue;
                best = distance;
                nearest = pet;
            }
            return nearest;
        }

        public void AppleEaten(Treat eaten)
        {
            if (eaten != apple)
                return;
            apple = null;
            treats--;
            if (treats == 0 && Pets.Exists(p => p is HedgehogPet h && h.IsInside))
                treats = 1;
            RefreshHud();
        }

        /// <summary>Shows an arrow to the nearest pet that is not rescued yet.</summary>
        public void UseHint()
        {
            if (!IsPlaying || IsPaused || hints <= 0)
                return;
            Pet nearest = null;
            foreach (var pet in Pets)
                if (pet != null && pet.State != PetState.Rescued && (nearest == null
                    || Vector3.Distance(pet.transform.position, Cam.transform.position) < Vector3.Distance(nearest.transform.position, Cam.transform.position)))
                    nearest = pet;
            if (nearest == null)
                return;

            hints--;
            RefreshHud();
            hintTarget = nearest;
            hintUntil = Time.time + 6f;
            nearest.PlayVoice();
            Fx.Sparkle(nearest.Center, Color.white);
            UI.Toast("Кисточка: «Смотри, куда показывает стрелка!»");
        }

        /// <summary>Called by the boss on each strike. Returns the freed pet's name.</summary>
        public string ReleaseCaptive(Vector3 near)
        {
            if (captives.Count == 0)
                return null;
            var species = captives.Dequeue();
            if (!Surfaces.TrySampleNear(near, 0.6f, out var spot))
                spot = FindSpot(0.8f, 0.3f, reserve: false);
            var pet = SpawnPet(species, spot);
            pet.SetReveal(0.5f);
            Fx.Confetti(pet.Center);
            return PetInfo.Name(species);
        }

        public void OnPetRescued(Pet pet)
        {
            if (!Pets.Remove(pet) || !pet.CountsAsPet)
                return;
            rescued++;
            Save.rescued[(int)pet.Species]++;
            Save.Store();
            RefreshHud();
            CheckComplete();
        }

        public void OnBossDefeated(InkBlotBoss boss)
        {
            bossDefeated = Save.bossDefeated = true;
            Save.Store();
            while (captives.Count > 0)
                ReleaseCaptive(boss.transform.position);
            Pets.Remove(boss);
            CheckComplete();
        }

        void CheckComplete()
        {
            if (!IsPlaying || rescued < total || (chapter.Boss && !bossDefeated))
                return;
            apple = null;
            IsPlaying = false;
            StartCoroutine(CompleteRoutine());
        }

        IEnumerator CompleteRoutine()
        {
            yield return new WaitForSeconds(1.5f);
            GameAudio.Instance.Play("victory");
            UI.SetGuide(false, default);

            // Stars for speed; unlock the next chapter.
            int stars = timer <= chapter.ThreeStarSeconds ? 3 : timer <= chapter.TwoStarSeconds ? 2 : 1;
            bool last = !freePlay && chapterIndex == LevelDatabase.Chapters.Length - 1;
            if (freePlay)
            {
                Save.freeRuns++;
            }
            else
            {
                Save.stars[chapterIndex] = Mathf.Max(Save.stars[chapterIndex], stars);
                Save.unlocked = Mathf.Max(Save.unlocked, chapterIndex + 2);
            }
            Save.Store();

            string title = freePlay ? "Охота окончена!" : last ? "Альбом спасён!" : "Глава пройдена!";
            string body = $"Время: {UIKit.Time(timer)}\nСпасено зверят: {total}";
            UI.ShowStory(chapter.Outro, () => UI.ShowComplete(title, stars, body,
                freePlay || last ? "Свободная охота" : "Следующая глава",
                () => { if (freePlay || last) StartFreePlay(); else StartChapter(chapterIndex + 1); }));
        }
    }
}
