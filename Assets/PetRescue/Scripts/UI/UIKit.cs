using System;
using UnityEngine;
using UnityEngine.UI;

namespace PetRescue
{
    /// <summary>Small helpers for building uGUI in code, plus the game's palette.</summary>
    public static class UIKit
    {
        public static readonly Color Paper = new(1f, 0.965f, 0.9f);
        public static readonly Color Ink = new(0.24f, 0.18f, 0.15f);
        public static readonly Color Coral = new(1f, 0.45f, 0.42f);
        public static readonly Color Teal = new(0.18f, 0.66f, 0.64f);
        public static readonly Color Sun = new(1f, 0.74f, 0.2f);
        public static readonly Color Grape = new(0.55f, 0.42f, 0.85f);
        public static readonly Color Sky = new(0.35f, 0.62f, 0.95f);
        public static readonly Color Muted = new(0.62f, 0.58f, 0.55f);

        static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Fill(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        /// <summary>Stretches horizontally between margins, anchored at a vertical position.</summary>
        public static RectTransform Row(RectTransform rt, float anchorY, float y, float height, float margin)
        {
            rt.anchorMin = new Vector2(0f, anchorY);
            rt.anchorMax = new Vector2(1f, anchorY);
            rt.pivot = new Vector2(0.5f, anchorY);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(-margin * 2f, height);
            return rt;
        }

        public static Image Img(Transform parent, string name, Color color, Sprite sprite = null)
        {
            var img = Rect(parent, name).gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Image Panel(Transform parent, string name, Color color)
        {
            var img = Img(parent, name, color, ProcSprites.Rounded);
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 0.5f;
            return img;
        }

        public static Text Label(Transform parent, string content, int size, Color color,
            TextAnchor anchor = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal, bool shadow = false)
        {
            var text = Rect(parent, "Text").gameObject.AddComponent<Text>();
            text.font = Font;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.fontStyle = style;
            text.raycastTarget = false;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            if (shadow)
            {
                var s = text.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0f, 0f, 0f, 0.45f);
                s.effectDistance = new Vector2(2f, -3f);
            }
            return text;
        }

        public static Button Button(Transform parent, string label, Color color, Action onClick, int fontSize = 52)
        {
            var img = Panel(parent, label, color);
            img.raycastTarget = true;
            var button = img.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            // Faded, not darkened: a disabled coral button stays coral, just pale.
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                GameAudio.Instance?.Play("tap", 0.6f);
                onClick?.Invoke();
            });

            var text = Label(img.transform, label, fontSize, Color.white, style: FontStyle.Bold, shadow: true);
            Fill(text.rectTransform, 24f, 0f, 24f, 0f);
            return button;
        }

        /// <summary>Places a rect by its bottom-centre edge: y is the gap from the parent's bottom.</summary>
        public static RectTransform Bottom(RectTransform rt, float y, float width, float height) =>
            Place(rt, new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(width, height), new Vector2(0.5f, 0f));

        /// <summary>Lets long text shrink to fit its box on short screens.</summary>
        public static Text Fit(Text text, int minSize)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = minSize;
            text.resizeTextMaxSize = text.fontSize;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        public static void SetLabel(Button button, string label) => button.GetComponentInChildren<Text>().text = label;

        public static string Stars(int count, int max = 3)
        {
            var on = ColorUtility.ToHtmlStringRGB(Sun);
            var off = ColorUtility.ToHtmlStringRGB(Muted);
            string s = "";
            for (int i = 0; i < max; i++)
                s += i < count ? $"<color=#{on}>★</color>" : $"<color=#{off}>☆</color>";
            return s;
        }

        public static string Time(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60}:{s % 60:00}";
        }
    }
}
