using System;
using UnityEngine;

namespace PetRescue
{
    /// <summary>UI sprites drawn in code: circles, rings, rounded panels and an arrow.</summary>
    public static class ProcSprites
    {
        static Sprite circle, ring, white, rounded, triangle;

        public static Sprite Circle => circle != null ? circle : (circle = Radial(128, d => 1f - Smooth(0.95f, 1f, d)));
        public static Sprite Ring => ring != null ? ring : (ring = Radial(256, d => Smooth(0.76f, 0.80f, d) * (1f - Smooth(0.96f, 1f, d))));
        public static Sprite White => white != null ? white : (white = Make(4, 4, (x, y) => 1f, Vector4.zero));
        public static Sprite Rounded => rounded != null ? rounded : (rounded = MakeRounded(64, 28));
        public static Sprite Triangle => triangle != null ? triangle : (triangle = MakeTriangle(128));

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        static Sprite Radial(int size, Func<float, float> alpha)
        {
            return Make(size, size, (x, y) =>
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                return alpha(Mathf.Sqrt(dx * dx + dy * dy));
            }, Vector4.zero);
        }

        static Sprite MakeRounded(int size, int radius)
        {
            return Make(size, size, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float cx = Mathf.Clamp(px, radius, size - radius);
                float cy = Mathf.Clamp(py, radius, size - radius);
                float dist = Vector2.Distance(new Vector2(px, py), new Vector2(cx, cy));
                return 1f - Mathf.Clamp01(dist - (radius - 1f));
            }, new Vector4(radius, radius, radius, radius));
        }

        // Points up; rotate the Image to aim it.
        static Sprite MakeTriangle(int size)
        {
            float top = size * 0.94f, bottom = size * 0.12f, half = size * 0.42f, mid = size * 0.5f;
            return Make(size, size, (x, y) =>
            {
                float py = y + 0.5f;
                if (py < bottom || py > top)
                    return 0f;
                float width = (top - py) / (top - bottom) * half;
                return Mathf.Clamp01(width - Mathf.Abs(x + 0.5f - mid) + 0.5f);
            }, Vector4.zero);
        }

        static Sprite Make(int w, int h, Func<int, int, float> alpha, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha(x, y)) * 255f));
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
