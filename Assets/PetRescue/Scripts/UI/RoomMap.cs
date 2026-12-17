using UnityEngine;
using UnityEngine.UI;

namespace PetRescue
{
    // Top-down projection of measured boundaries. Blank space is unscanned.
    public class RoomMap : MaskableGraphic
    {
        float nextRefresh;

        void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.15f;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var game = GameManager.Instance;
            if (game == null || game.Cam == null) return;
            var camera = game.Cam.transform;
            Vector2 Project(Vector3 world)
            {
                var d = world - camera.position;
                return new Vector2(d.x, d.z);
            }

            var surfaces = game.Surfaces;
            float range = 2f;
            Vector2 Point(SurfaceProvider.Area area, Vector2 p) =>
                Project(area.Transform.TransformPoint(p.x, 0, p.y));

            foreach (var list in new[] { surfaces.Ground, surfaces.Walls })
                foreach (var area in list)
                    foreach (var p in area.Polygon)
                        range = Mathf.Max(range, Point(area, p).magnitude);
            float scale = (rectTransform.rect.width * 0.5f - 10f) / range;
            void Outline(SurfaceProvider.Area area, Color tint, float width)
            {
                var prev = Point(area, area.Polygon[^1]) * scale;
                foreach (var p in area.Polygon)
                {
                    var next = Point(area, p) * scale;
                    Line(mesh, prev, next, tint, width);
                    prev = next;
                }
            }
            foreach (var floor in surfaces.Ground) Outline(floor, UIKit.Teal, 3f);
            foreach (var wall in surfaces.Walls) Outline(wall, UIKit.Coral, 6f);
            var forward = new Vector2(camera.forward.x, camera.forward.z).normalized;
            var side = Vector2.Perpendicular(forward);
            Line(mesh, -forward * 7 + side * 7, forward * 10, UIKit.Ink, 5);
            Line(mesh, -forward * 7 - side * 7, forward * 10, UIKit.Ink, 5);
        }

        static void Line(VertexHelper mesh, Vector2 a, Vector2 b, Color tint, float width)
        {
            var n = Vector2.Perpendicular(b - a).normalized * (width * 0.5f);
            int i = mesh.currentVertCount;
            mesh.AddVert(a - n, tint, Vector2.zero);
            mesh.AddVert(a + n, tint, Vector2.zero);
            mesh.AddVert(b + n, tint, Vector2.zero);
            mesh.AddVert(b - n, tint, Vector2.zero);
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
