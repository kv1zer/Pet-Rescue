using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace PetRescue
{
    /// <summary>
    /// The surfaces ARCore found: floors and tables (where things stand) and walls.
    /// Every plane gets a visible dotted mesh.
    /// Without AR it builds a virtual room instead (editor, unsupported phones).
    /// </summary>
    public class SurfaceProvider : MonoBehaviour
    {
        public class Area
        {
            public Transform Transform;
            public Vector2[] Polygon;
            public float Size;
            public Vector2 Min, Max;
        }

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        ARPlaneManager planeManager;
        ARRaycastManager raycasts;
        readonly List<ARRaycastHit> hits = new();
        readonly List<Area> virtualAreas = new();
        readonly List<Area> cache = new();
        readonly List<Area> walls = new();
        public IReadOnlyList<Area> Ground => Areas();
        public IReadOnlyList<Area> Walls { get { Areas(); return walls; } }
        const PlaneDetectionMode Room = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
        int cacheFrame = -1;
        bool fallback;
        Camera cam;

        public bool IsFallback => fallback;
        public bool IsDetecting => planeManager != null && planeManager.subsystem?.running == true;
        public int HorizontalCount => Areas().Count;

        public void StartScanning()
        {
            if (fallback || planeManager == null)
                return;
            planeManager.requestedDetectionMode = Room;
            planeManager.enabled = true;
            ShowPlanes(true);
        }

        // Test the feet and the head, not just the pivot at ground level.
        public bool InView(Vector3 feet, float height = 0.32f, float radius = 0.12f)
        {
            var a = cam.WorldToViewportPoint(feet);
            var b = cam.WorldToViewportPoint(feet + Vector3.up * height);
            if (Mathf.Min(a.z, b.z) <= cam.nearClipPlane + radius)
                return false;
            float margin = Mathf.Abs(cam.WorldToViewportPoint(feet + cam.transform.right * radius).x - a.x);
            return a.x > margin + 0.04f && a.x < 0.96f - margin
                && a.y > 0.14f && b.y < 0.87f;
        }

        /// <summary>Extra rule for where a pet may walk (e.g. not into a prop). Set by the game.</summary>
        public System.Func<Vector3, bool> IsBlocked;

        const float UnderClearance = 0.25f;
        const float FurnitureMargin = 0.15f;

        void Awake()
        {
            cam = Camera.main;
            raycasts = FindFirstObjectByType<ARRaycastManager>();
            planeManager = FindFirstObjectByType<ARPlaneManager>();
            if (planeManager != null)
            {
                planeManager.requestedDetectionMode = Room;
                planeManager.trackablesChanged.AddListener(OnPlanesChanged);
            }
            ShowPlanes(true);
        }

        void OnDestroy()
        {
            if (planeManager != null)
                planeManager.trackablesChanged.RemoveListener(OnPlanesChanged);
        }

        void OnPlanesChanged(ARTrackablesChangedEventArgs<ARPlane> args)
        {
            foreach (var plane in args.added)
            {
                if (plane.GetComponent<MeshRenderer>() != null)
                    continue;
                plane.gameObject.AddComponent<MeshFilter>();
                var renderer = plane.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = GameAssets.Plane;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                plane.gameObject.AddComponent<ARPlaneMeshVisualizer>(); // keeps mesh in sync with the plane
            }
        }

        /// <summary>Dotted plane overlay: bright while scanning, faint during play (so the found surfaces stay visible).</summary>
        public void ShowPlanes(bool bright) =>
            GameAssets.Plane.SetColor(BaseColorId, new Color(1f, 1f, 1f, bright ? 0.55f : 0.12f));

        // ------------------------------------------------------------ queries

        List<Area> Areas()
        {
            if (cacheFrame == Time.frameCount)
                return cache;
            cacheFrame = Time.frameCount;
            cache.Clear();
            walls.Clear();

            if (fallback)
            {
                cache.AddRange(virtualAreas);
                return cache;
            }
            if (planeManager == null)
                return cache;

            foreach (var plane in planeManager.trackables)
            {
                if (plane.subsumedBy != null || plane.trackingState != TrackingState.Tracking
                    || (plane.alignment != PlaneAlignment.HorizontalUp && plane.alignment != PlaneAlignment.Vertical))
                    continue;
                var destination = plane.alignment == PlaneAlignment.Vertical ? walls : cache;
                var boundary = plane.boundary;
                if (boundary.IsCreated && boundary.Length >= 3)
                {
                    var polygon = new Vector2[boundary.Length];
                    for (int i = 0; i < polygon.Length; i++)
                        polygon[i] = boundary[i];
                    var area = MakeArea(plane.transform, polygon);
                    if (area.Size > 0.001f)
                    {
                        destination.Add(area);
                        continue;
                    }
                }

                // Bounds can be available a few frames before the polygon.
                Vector2 extents = plane.extents;
                if (extents.x > 0.01f && extents.y > 0.01f)
                    destination.Add(MakeArea(plane.transform, Rectangle(plane.centerInPlaneSpace, extents)));
            }
            return cache;
        }

        static Area MakeArea(Transform t, Vector2[] polygon)
        {
            var area = new Area { Transform = t, Polygon = polygon, Min = polygon[0], Max = polygon[0] };
            float doubled = 0f;
            for (int i = 0; i < polygon.Length; i++)
            {
                var a = polygon[i];
                var b = polygon[(i + 1) % polygon.Length];
                doubled += a.x * b.y - b.x * a.y;
                area.Min = Vector2.Min(area.Min, a);
                area.Max = Vector2.Max(area.Max, a);
            }
            area.Size = Mathf.Abs(doubled) * 0.5f;
            return area;
        }

        public float TotalArea()
        {
            float total = 0f;
            foreach (var area in Areas())
                total += area.Size;
            return total;
        }

        public float FloorHeight()
        {
            float y = float.MaxValue;
            foreach (var area in Areas())
                y = Mathf.Min(y, area.Transform.position.y);
            return y < float.MaxValue ? y : cam.transform.position.y - 1.3f;
        }

        public bool TrySample(out Vector3 position)
        {
            var areas = Areas();
            float total = 0f;
            foreach (var area in areas)
                total += area.Size;
            if (total <= 0f)
            {
                position = default;
                return false;
            }

            float pick = Random.value * total;
            Area chosen = areas[areas.Count - 1];
            foreach (var area in areas)
            {
                pick -= area.Size;
                if (pick <= 0f)
                {
                    chosen = area;
                    break;
                }
            }

            for (int i = 0; i < 15; i++)
            {
                var local = new Vector2(Random.Range(chosen.Min.x, chosen.Max.x), Random.Range(chosen.Min.y, chosen.Max.y));
                if (!Inside(chosen.Polygon, local))
                    continue;
                var p = chosen.Transform.TransformPoint(new Vector3(local.x, 0f, local.y));
                if (UnderFurniture(p, chosen) || !CanReach(cam.transform.position, p))
                    continue;
                position = p;
                return true;
            }
            position = default;
            return false;
        }

        /// <summary>
        /// True when a higher surface (a table top) hangs over this floor point:
        /// nothing should spawn or walk inside a table or its legs.
        /// </summary>
        bool UnderFurniture(Vector3 point, Area own)
        {
            foreach (var area in Areas())
            {
                if (area == own || area.Transform.position.y < point.y + UnderClearance)
                    continue;
                var local = area.Transform.InverseTransformPoint(point);
                var flat = new Vector2(local.x, local.z);
                if (Inside(area.Polygon, flat) || DistanceToPolygon(area.Polygon, flat) < FurnitureMargin)
                    return true;
            }
            return false;
        }

        /// <summary>Is there a detected surface under this point (at any height below it)?</summary>
        public bool IsOverSurface(Vector3 point)
        {
            foreach (var area in Areas())
            {
                if (area.Transform.position.y > point.y + 0.05f)
                    continue;
                var local = area.Transform.InverseTransformPoint(point);
                if (Inside(area.Polygon, new Vector2(local.x, local.z)))
                    return true;
            }
            return false;
        }

        /// <summary>The surface this point stands on, or null.</summary>
        Area AreaUnder(Vector3 point) => Areas().Find(area =>
        {
            var local = area.Transform.InverseTransformPoint(point);
            return Mathf.Abs(local.y) < 0.2f && Inside(area.Polygon, new Vector2(local.x, local.z));
        });

        /// <summary>Reject paths through detected walls and positions too close to them.</summary>
        public bool CanReach(Vector3 from, Vector3 to, float padding = 0.12f)
        {
            foreach (var wall in Walls)
            {
                var t = wall.Transform;
                var normal = t.up;
                float a = Vector3.Dot(from - t.position, normal);
                float b = Vector3.Dot(to - t.position, normal);
                if (a * b > 0f && Mathf.Abs(b) > padding)
                    continue;
                // Project the scanned wall down to the floor, even if its base is hidden.
                var cross = Vector3.Lerp(from, to, Mathf.InverseLerp(a, b, 0f));
                var axis = Vector3.Cross(Vector3.up, normal).normalized;
                float offset = Vector3.Dot(cross - t.position, axis);
                float lo = float.PositiveInfinity, hi = float.NegativeInfinity;
                foreach (var p in wall.Polygon)
                {
                    float x = Vector3.Dot(t.TransformVector(p.x, 0, p.y), axis);
                    lo = Mathf.Min(lo, x);
                    hi = Mathf.Max(hi, x);
                }
                if (offset >= lo - padding && offset <= hi + padding)
                    return false;
            }
            return true;
        }

        public bool IsFreeSpot(Vector3 point)
        {
            var area = AreaUnder(point);
            return area != null && CanReach(cam.transform.position, point) && !UnderFurniture(point, area) && (IsBlocked == null || !IsBlocked(point));
        }

        static float DistanceToPolygon(Vector2[] polygon, Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[j];
                var ab = polygon[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-6f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        /// <summary>A point within <paramref name="radius"/> on the same surface as <paramref name="origin"/>.</summary>
        public bool TrySampleNear(Vector3 origin, float radius, out Vector3 position)
        {
            var home = AreaUnder(origin);
            for (int i = 0; home != null && i < 15; i++)
            {
                var offset = Random.insideUnitCircle * radius;
                var p = home.Transform.TransformPoint(home.Transform.InverseTransformPoint(origin) + new Vector3(offset.x, 0f, offset.y));
                p.y = home.Transform.position.y;
                if (IsFreeSpot(p) && InView(p))
                {
                    position = p;
                    return true;
                }
            }
            position = origin;
            return false;
        }

        public bool RaycastScreen(Vector2 screenPoint, out Vector3 hit)
        {
            if (!fallback && raycasts != null && raycasts.isActiveAndEnabled &&
                raycasts.Raycast(screenPoint, hits, TrackableType.PlaneWithinPolygon))
            {
                foreach (var result in hits)
                {
                    if (result.trackable is ARPlane plane && plane.alignment == PlaneAlignment.HorizontalUp
                        && plane.trackingState == TrackingState.Tracking && plane.subsumedBy == null)
                    {
                        hit = result.pose.position;
                        return CanReach(cam.transform.position, hit);
                    }
                }
            }
            return ProjectScreen(screenPoint, out hit);
        }

        // A narrow patch of floor can be visible without touching the exact centre pixel.
        public bool HasVisibleSurface()
        {
            for (int row = 0; row < 4; row++)
                for (int col = 0; col < 5; col++)
                {
                    var screen = new Vector2((0.2f + col * 0.15f) * Screen.width,
                        (0.22f + row * 0.12f) * Screen.height);
                    if (ProjectScreen(screen, out var point) && InView(point))
                        return true;
                }
            return false;
        }

        // Use cached polygons for bulk spawn queries instead of calling ARCore in a loop.
        public bool ProjectScreen(Vector2 screenPoint, out Vector3 hit)
        {
            var ray = cam.ScreenPointToRay(screenPoint);
            float best = float.MaxValue;
            hit = default;
            foreach (var area in Areas())
            {
                var plane = new Plane(area.Transform.up, area.Transform.position);
                if (!plane.Raycast(ray, out float distance) || distance <= 0f || distance >= best)
                    continue;
                var point = ray.GetPoint(distance);
                var local = area.Transform.InverseTransformPoint(point);
                if (!Inside(area.Polygon, new Vector2(local.x, local.z)))
                    continue;
                best = distance;
                hit = point;
            }
            return best < float.MaxValue && CanReach(cam.transform.position, hit);
        }

        static bool Inside(Vector2[] polygon, Vector2 p)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                var a = polygon[i];
                var b = polygon[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)
                    inside = !inside;
            }
            return inside;
        }

        // ------------------------------------------------------------ fallback room

        /// <summary>Builds a small furnished room so the game is playable without AR.</summary>
        public void EnableFallbackRoom()
        {
            if (fallback)
                return;

            fallback = true;
            cacheFrame = -1;
            if (planeManager != null)
            {
                foreach (var plane in planeManager.trackables)
                    plane.gameObject.SetActive(false);
                planeManager.enabled = false;
            }
            var room = new GameObject("VirtualRoom").transform;

            ModelBuilder.Solid(room, PrimitiveType.Cube, new Vector3(0f, -0.01f, 0f), new Vector3(7f, 0.02f, 7f), new Color(0.82f, 0.68f, 0.52f));
            ModelBuilder.Solid(room, PrimitiveType.Cylinder, new Vector3(0f, 0.002f, 1.4f), new Vector3(2.4f, 0.002f, 1.8f), new Color(0.45f, 0.72f, 0.72f));
            var wall = new Color(0.96f, 0.92f, 0.84f);
            ModelBuilder.Solid(room, PrimitiveType.Cube, new Vector3(0f, 1.3f, 3.5f), new Vector3(7f, 2.6f, 0.1f), wall);
            ModelBuilder.Solid(room, PrimitiveType.Cube, new Vector3(0f, 1.3f, -3.5f), new Vector3(7f, 2.6f, 0.1f), wall);
            ModelBuilder.Solid(room, PrimitiveType.Cube, new Vector3(3.5f, 1.3f, 0f), new Vector3(0.1f, 2.6f, 7f), wall * 0.95f);
            ModelBuilder.Solid(room, PrimitiveType.Cube, new Vector3(-3.5f, 1.3f, 0f), new Vector3(0.1f, 2.6f, 7f), wall * 0.95f);

            var tableTop = new Vector3(1.2f, 0.72f, 1.9f);
            var wood = new Color(0.62f, 0.42f, 0.28f);
            ModelBuilder.Solid(room, PrimitiveType.Cube, tableTop - Vector3.up * 0.03f, new Vector3(1.2f, 0.06f, 0.7f), wood);
            foreach (float x in new[] { -0.52f, 0.52f })
                foreach (float z in new[] { -0.28f, 0.28f })
                    ModelBuilder.Solid(room, PrimitiveType.Cylinder, new Vector3(tableTop.x + x, 0.35f, tableTop.z + z), new Vector3(0.06f, 0.35f, 0.06f), wood);

            // Floor, walls and table top are solid, like the colliders on real AR planes.
            foreach (Transform part in room)
                if (part.GetComponent<MeshFilter>().sharedMesh.name == "Cube")
                    part.gameObject.AddComponent<BoxCollider>();

            // Keep the walkable floor well inside the walls (at ±3.5) so nothing clips into them.
            AddVirtualArea(room, Vector3.zero, new Vector2(2.7f, 2.7f));
            AddVirtualArea(room, tableTop, new Vector2(0.55f, 0.3f));
        }

        void AddVirtualArea(Transform parent, Vector3 center, Vector2 halfSize)
        {
            var t = new GameObject("Surface").transform;
            t.SetParent(parent, false);
            t.localPosition = center;
            virtualAreas.Add(MakeArea(t, Rectangle(Vector2.zero, halfSize)));
        }

        static Vector2[] Rectangle(Vector2 center, Vector2 halfSize) => new[]
        {
            center + new Vector2(-halfSize.x, -halfSize.y),
            center + new Vector2(halfSize.x, -halfSize.y),
            center + new Vector2(halfSize.x, halfSize.y),
            center + new Vector2(-halfSize.x, halfSize.y),
        };
    }
}
