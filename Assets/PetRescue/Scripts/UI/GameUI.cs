using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PetRescue
{
    /// <summary>Every screen of the game, built in code on one overlay canvas.</summary>
    public class GameUI : MonoBehaviour
    {
        GameManager game;
        RectTransform safe;

        GameObject message, menu, chapters, album, howTo, story, scanning, hud, complete, confirm;

        Text messageText;
        Button messageButton;
        Action messageAction;
        Button playButton;
        Text menuProgress;
        RectTransform chapterList;
        RectTransform albumGrid;
        RectTransform albumView;

        Text storyText;
        string[] storyLines;
        int storyIndex;
        Action storyDone;

        Text trackingWarning;
        Image scanFill;
        Text scanHint;
        Button scanGo;
        Action scanAction;
        Action scanVirtualAction;
        GameObject virtualMovement;
        bool scanReady;

        Text chapterLabel, counterLabel, timerLabel, warmthLabel;
        Image warmthFill;
        Button treatButton, hintButton;
        RectTransform reticle;
        Image reticleRing, reticleFill;
        RectTransform bubble;
        Text bubbleText;
        RectTransform guideArrow, guideMarker;

        CanvasGroup toastGroup;
        Text toastText;
        readonly Queue<string> toasts = new();
        string toastCurrent;
        float toastUntil;

        Text completeTitle, completeStars, completeBody;
        Button completeNext;
        Action completeNextAction;

        static readonly Color[] Palette = { UIKit.Coral, UIKit.Teal, UIKit.Grape, UIKit.Sun, UIKit.Sky };

        // ================================================================ build

        public void Build(GameManager owner)
        {
            game = owner;
            EnsureEventSystem();

            var go = new GameObject("GameUI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            // Everything lives inside the screen's safe area (away from the notch).
            safe = UIKit.Rect(go.transform, "Safe");
            var area = Screen.safeArea;
            safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            safe.offsetMin = safe.offsetMax = Vector2.zero;

            BuildHud();
            BuildScanning();
            BuildStory();
            BuildMenu();
            BuildChapters();
            BuildAlbum();
            BuildHowTo();
            BuildComplete();
            BuildConfirm();
            BuildMessage();
            BuildToast();
            HideAll();
        }

        static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
                return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(es);
        }

        GameObject MakeScreen(string name, Color backdrop, Action onBackdropTap = null)
        {
            var root = UIKit.Fill(UIKit.Rect(safe, name));
            if (backdrop.a > 0f || onBackdropTap != null)
            {
                var bg = UIKit.Img(root, "Backdrop", backdrop, ProcSprites.White);
                UIKit.Fill(bg.rectTransform, -400f, -400f, -400f, -400f);
                bg.raycastTarget = true;
                if (onBackdropTap != null)
                    bg.gameObject.AddComponent<Button>().onClick.AddListener(() => onBackdropTap());
            }
            return root.gameObject;
        }

        // One grid for every screen: side margin, gap between elements, button heights.
        const float M = 40f;
        const float Gap = 24f;
        const float PrimaryH = 150f;
        const float SecondaryH = 130f;
        const float BottomY = 60f;

        Text Header(Transform parent, string text)
        {
            var label = UIKit.Label(parent, text, 84, UIKit.Ink, style: FontStyle.Bold);
            UIKit.Row(label.rectTransform, 1f, -60f, 130f, M);
            return label;
        }

        void BackButton(Transform parent)
        {
            var back = UIKit.Button(parent, "Назад", UIKit.Muted, () => game.ShowMenu(), 48);
            UIKit.Bottom((RectTransform)back.transform, BottomY, 560f, SecondaryH);
        }

        /// <summary>A vertically scrolling, clipped area between a top and bottom inset.</summary>
        RectTransform ScrollArea(Transform parent, float top, float bottom, out RectTransform view)
        {
            view = UIKit.Fill(UIKit.Rect(parent, "Scroll"), M, bottom, M, top);
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear; // catches drags between items
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;

            var content = UIKit.Row(UIKit.Rect(view, "Content"), 1f, 0f, 0f, 0f); // grows down from the top
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = view;
            scroll.content = content;
            return content;
        }

        static RectTransform AddVertical(RectTransform rt, float spacing)
        {
            var layout = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = spacing;
            layout.childControlHeight = true;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            layout.childForceExpandWidth = true;
            return rt;
        }

        static void Height(Component c, float height) => c.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        void BuildMenu()
        {
            menu = MakeScreen("Menu", new Color(1f, 0.965f, 0.9f, 0.94f));
            var t = menu.transform;
            var title = UIKit.Label(t, Rainbow("Art Pet Rescue"), 92, UIKit.Ink, style: FontStyle.Bold);
            UIKit.Row(title.rectTransform, 1f, -200f, 150f, M);
            var subtitle = UIKit.Label(t, "Спасение нарисованных зверят", 48, new Color(0.4f, 0.33f, 0.3f));
            UIKit.Row(subtitle.rectTransform, 1f, -350f, 70f, M);

            // Five equal buttons in a column, above the progress line.
            const float buttonsBottom = 120f;
            var buttons = AddVertical(UIKit.Row(UIKit.Rect(t, "Buttons"), 0f, buttonsBottom, PrimaryH * 5f + Gap * 4f, 110f), Gap);
            playButton = UIKit.Button(buttons, "Играть", UIKit.Coral, () => game.ContinueGame(), 56);
            Height(playButton, PrimaryH);
            Height(UIKit.Button(buttons, "Главы", UIKit.Teal, ShowChapters), PrimaryH);
            Height(UIKit.Button(buttons, "Альбом зверят", UIKit.Grape, ShowAlbum), PrimaryH);
            Height(UIKit.Button(buttons, "Как играть", UIKit.Sun, () => Show(howTo)), PrimaryH);
            Height(UIKit.Button(buttons, "Выход", UIKit.Muted, QuitGame), PrimaryH);

            menuProgress = UIKit.Label(t, "", 36, UIKit.Muted);
            UIKit.Row(menuProgress.rectTransform, 0f, 40f, 56f, M);
        }

        /// <summary>Closes the game on the phone; in the Unity Editor (where Application.Quit is ignored) stops Play mode.</summary>
        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Colours each letter with the next palette colour.</summary>
        static string Rainbow(string text)
        {
            string result = "";
            for (int i = 0; i < text.Length; i++)
                result += $"<color=#{ColorUtility.ToHtmlStringRGB(Palette[i % Palette.Length])}>{text[i]}</color>";
            return result;
        }

        const float ListTop = 210f;
        const float ListBottom = BottomY + SecondaryH + Gap;

        void BuildChapters()
        {
            chapters = MakeScreen("Chapters", new Color(1f, 0.965f, 0.9f, 0.96f));
            Header(chapters.transform, "Главы");
            chapterList = AddVertical(ScrollArea(chapters.transform, ListTop, ListBottom, out _), Gap);
            BackButton(chapters.transform);
        }

        void BuildAlbum()
        {
            album = MakeScreen("Album", new Color(1f, 0.965f, 0.9f, 0.96f));
            Header(album.transform, "Альбом зверят");
            albumGrid = ScrollArea(album.transform, ListTop, ListBottom, out albumView);
            var grid = albumGrid.gameObject.AddComponent<GridLayoutGroup>();
            grid.spacing = new Vector2(Gap, Gap);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 2;
            grid.childAlignment = TextAnchor.UpperCenter;
            BackButton(album.transform);
        }

        void BuildHowTo()
        {
            howTo = MakeScreen("HowTo", new Color(1f, 0.965f, 0.9f, 0.96f));
            Header(howTo.transform, "Как играть");
            var body = UIKit.Label(howTo.transform,
                "<b>1.</b> Медленно поводи телефоном над полом: Кисточка отсканирует комнату.\n\n" +
                "<b>2.</b> Ищи серых зверят. Шкала «тепло — холодно», писк радара и голоса зверят подскажут, где они.\n\n" +
                "<b>3.</b> Наведи кружок линзы на зверька и держи, пока он не проявится.\n\n" +
                "<b>4.</b> Коснись проявившегося зверька, и он снова станет цветным!\n\n" +
                "<b>5.</b> Угощение выманивает спрятавшихся, подсказка показывает направление. Коснись укрытия, чтобы проверить его.\n\n" +
                "<b>6.</b> Укрытие можно двигать пальцем по полу, крутить двумя пальцами и менять размер щипком (кроме коробки). Задержи палец на яблоке, чтобы убрать его.\n\n" +
                "<b>7.</b> Чем быстрее найдёшь всех, тем больше звёзд.",
                42, UIKit.Ink, TextAnchor.UpperLeft);
            UIKit.Fit(body, 28);
            UIKit.Fill(body.rectTransform, M + 16f, ListBottom, M + 16f, ListTop);
            BackButton(howTo.transform);
        }

        void BuildStory()
        {
            story = MakeScreen("Story", new Color(0f, 0f, 0f, 0.35f), AdvanceStory);
            var card = UIKit.Panel(story.transform, "Card", UIKit.Paper);
            UIKit.Row(card.rectTransform, 0f, BottomY, 520f, M);

            var avatar = UIKit.Img(card.transform, "Avatar", UIKit.Coral, ProcSprites.Circle);
            UIKit.Place(avatar.rectTransform, new Vector2(0f, 1f), new Vector2(130f, 0f), new Vector2(180f, 180f));
            var face = UIKit.Label(avatar.transform, "К", 68, Color.white, style: FontStyle.Bold, shadow: true);
            UIKit.Fill(face.rectTransform);

            var name = UIKit.Label(card.transform, LevelDatabase.Guide, 46, UIKit.Coral, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(240f, -50f), new Vector2(600f, 64f), new Vector2(0f, 0.5f));

            storyText = UIKit.Label(card.transform, "", 46, UIKit.Ink, TextAnchor.UpperLeft);
            UIKit.Fit(storyText, 32);
            UIKit.Fill(storyText.rectTransform, 56f, 90f, 56f, 120f);

            var hint = UIKit.Label(card.transform, "коснись, чтобы продолжить ▸", 32, UIKit.Muted, TextAnchor.MiddleRight);
            UIKit.Place(hint.rectTransform, new Vector2(1f, 0f), new Vector2(-48f, 46f), new Vector2(700f, 50f), new Vector2(1f, 0.5f));
        }

        void BuildScanning()
        {
            scanning = MakeScreen("Scanning", Color.clear);
            var card = UIKit.Panel(scanning.transform, "Card", new Color(1f, 0.965f, 0.9f, 0.93f));
            UIKit.Row(card.rectTransform, 1f, -24f, 330f, M);
            var title = UIKit.Label(card.transform, "План комнаты", 48, UIKit.Ink, style: FontStyle.Bold);
            UIKit.Fit(title, 34);
            UIKit.Row(title.rectTransform, 1f, -28f, 70f, 32f);
            scanHint = UIKit.Label(card.transform, "", 38, UIKit.Ink);
            UIKit.Fit(scanHint, 28);
            UIKit.Row(scanHint.rectTransform, 1f, -104f, 120f, 48f);

            var barBack = UIKit.Img(card.transform, "Bar", new Color(0f, 0f, 0f, 0.12f), ProcSprites.White);
            UIKit.Row(barBack.rectTransform, 0f, 48f, 30f, 48f);
            scanFill = UIKit.Img(barBack.transform, "Fill", UIKit.Teal, ProcSprites.White);
            UIKit.Fill(scanFill.rectTransform);
            scanFill.type = Image.Type.Filled;
            scanFill.fillMethod = Image.FillMethod.Horizontal;

            var map = UIKit.Panel(scanning.transform, "План комнаты", UIKit.Paper);
            UIKit.Place(map.rectTransform, Vector2.up, new Vector2(M, -370), new Vector2(260, 260), Vector2.up);
            var view = UIKit.Fill(UIKit.Rect(map.transform, "Границы")).gameObject.AddComponent<RoomMap>();
            view.raycastTarget = false;

            scanGo = UIKit.Button(scanning.transform, "Начать поиски!", UIKit.Coral, () =>
            {
                if (scanReady)
                    scanAction?.Invoke();
                else
                    Toast("Сначала поводи телефоном над полом");
            }, 54);
            UIKit.Row((RectTransform)scanGo.transform, 0f, BottomY + PrimaryH + Gap, PrimaryH, M);
            var retry = UIKit.Button(scanning.transform, "Сканировать заново", UIKit.Teal,
                () => game.RetryScan(), 38);
            UIKit.Row((RectTransform)retry.transform, 0f, BottomY + 2f * (PrimaryH + Gap), PrimaryH, M);
            var virtualButton = UIKit.Button(scanning.transform, "Играть без AR", UIKit.Teal,
                () => scanVirtualAction?.Invoke(), 42);
            UIKit.Row((RectTransform)virtualButton.transform, 0f, BottomY, PrimaryH, M);
        }

        void BuildHud()
        {
            hud = MakeScreen("HUD", Color.clear);
            var t = hud.transform;

            const float barH = 170f, pad = 36f, pauseSize = 110f;
            var top = UIKit.Panel(t, "TopBar", new Color(1f, 0.965f, 0.9f, 0.88f));
            UIKit.Row(top.rectTransform, 1f, -24f, barH, M);
            chapterLabel = UIKit.Label(top.transform, "", 32, UIKit.Muted, TextAnchor.MiddleLeft);
            UIKit.Place(chapterLabel.rectTransform, new Vector2(0f, 1f), new Vector2(pad, -44f), new Vector2(720f, 48f), new Vector2(0f, 0.5f));
            counterLabel = UIKit.Label(top.transform, "", 52, UIKit.Ink, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIKit.Place(counterLabel.rectTransform, new Vector2(0f, 0f), new Vector2(pad, 52f), new Vector2(620f, 68f), new Vector2(0f, 0.5f));
            timerLabel = UIKit.Label(top.transform, "0:00", 50, UIKit.Ink, TextAnchor.MiddleRight, FontStyle.Bold);
            UIKit.Place(timerLabel.rectTransform, new Vector2(1f, 0f), new Vector2(-(pad + pauseSize + Gap), 52f), new Vector2(240f, 68f), new Vector2(1f, 0.5f));
            var pause = UIKit.Button(top.transform, "II", UIKit.Muted, () =>
            {
                SetVirtualMove(0f);
                confirm.SetActive(true);
                game.SetPaused(true);
            }, 46);
            UIKit.Place((RectTransform)pause.transform, new Vector2(1f, 0.5f), new Vector2(-pad, 0f), new Vector2(pauseSize, pauseSize), new Vector2(1f, 0.5f));

            trackingWarning = UIKit.Label(t, "Верни камеру к знакомому участку комнаты", 38, Color.white);
            UIKit.Row(trackingWarning.rectTransform, 1f, -210f, 105f, M);
            trackingWarning.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
            ShowTrackingWarning(false);

            reticle = UIKit.Rect(t, "Reticle");
            UIKit.Place(reticle, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230f, 230f));
            reticleRing = UIKit.Img(reticle, "Ring", new Color(1f, 1f, 1f, 0.55f), ProcSprites.Ring);
            UIKit.Fill(reticleRing.rectTransform);
            reticleFill = UIKit.Img(reticle, "Fill", UIKit.Sun, ProcSprites.Ring);
            UIKit.Fill(reticleFill.rectTransform, -14f, -14f, -14f, -14f);
            reticleFill.type = Image.Type.Filled;
            reticleFill.fillMethod = Image.FillMethod.Radial360;
            reticleFill.fillOrigin = (int)Image.Origin360.Top;
            reticleFill.fillClockwise = true;
            reticleFill.fillAmount = 0f;
            var dot = UIKit.Img(reticle, "Dot", new Color(1f, 1f, 1f, 0.85f), ProcSprites.Circle);
            UIKit.Place(dot.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16f, 16f));

            guideMarker = UIKit.Img(t, "Marker", UIKit.Sun, ProcSprites.Ring).rectTransform;
            UIKit.Place(guideMarker, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 200f));
            guideArrow = UIKit.Img(t, "Arrow", UIKit.Sun, ProcSprites.Triangle).rectTransform;
            UIKit.Place(guideArrow, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(130f, 130f));

            var bubbleImg = UIKit.Panel(t, "Bubble", new Color(UIKit.Teal.r, UIKit.Teal.g, UIKit.Teal.b, 0.95f));
            bubble = bubbleImg.rectTransform;
            UIKit.Place(bubble, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(340f, 130f));
            bubbleText = UIKit.Label(bubble, "", 38, Color.white, style: FontStyle.Bold);
            UIKit.Fill(bubbleText.rectTransform, 12f, 0f, 12f, 0f);

            // The warmth meter sits exactly one gap above the button row, same width.
            var warm = UIKit.Panel(t, "Warmth", new Color(1f, 0.965f, 0.9f, 0.85f));
            UIKit.Row(warm.rectTransform, 0f, BottomY + PrimaryH + Gap, 110f, M);
            warmthLabel = UIKit.Label(warm.transform, "", 36, UIKit.Ink, style: FontStyle.Bold);
            UIKit.Row(warmthLabel.rectTransform, 1f, -10f, 50f, 32f);
            var bar = UIKit.Img(warm.transform, "Bar", new Color(0f, 0f, 0f, 0.12f), ProcSprites.White);
            UIKit.Row(bar.rectTransform, 0f, 24f, 28f, 32f);
            warmthFill = UIKit.Img(bar.transform, "Fill", UIKit.Sky, ProcSprites.White);
            UIKit.Fill(warmthFill.rectTransform);
            warmthFill.type = Image.Type.Filled;
            warmthFill.fillMethod = Image.FillMethod.Horizontal;

            treatButton = UIKit.Button(t, "Угощение", UIKit.Coral, () => game.ThrowTreat(), 44);
            HalfWidth((RectTransform)treatButton.transform, 0f);
            Icon(treatButton, ProcSprites.Circle); // an apple
            hintButton = UIKit.Button(t, "Подсказка", UIKit.Teal, () => game.UseHint(), 44);
            HalfWidth((RectTransform)hintButton.transform, 0.5f);
            Icon(hintButton, ProcSprites.Triangle); // the hint arrow

            var movement = UIKit.Rect(t, "VirtualMovement");
            UIKit.Row(movement, 0f, BottomY + PrimaryH + 110f + 2f * Gap, 90f, M);
            virtualMovement = movement.gameObject;
            AddMoveButton(movement, "Назад", -1f, 0f);
            AddMoveButton(movement, "Вперёд", 1f, 1f);
        }

        void AddMoveButton(RectTransform parent, string label, float direction, float side)
        {
            var button = UIKit.Button(parent, label, UIKit.Muted, () => { }, 38);
            UIKit.Place((RectTransform)button.transform, new Vector2(side, 0.5f),
                Vector2.zero, new Vector2(250f, 88f), new Vector2(side, 0.5f));
            var trigger = button.gameObject.AddComponent<EventTrigger>();
            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => SetVirtualMove(direction));
            trigger.triggers.Add(down);
            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => SetVirtualMove(0f));
            trigger.triggers.Add(up);
        }

        void SetVirtualMove(float direction)
        {
            if (game.Cam.TryGetComponent<FallbackCameraController>(out var controller))
                controller.SetMovement(direction);
        }

        /// <summary>A small white icon at the left edge of a button.</summary>
        static void Icon(Button button, Sprite sprite)
        {
            var img = UIKit.Img(button.transform, "Icon", Color.white, sprite);
            UIKit.Place(img.rectTransform, new Vector2(0f, 0.5f), new Vector2(30f, 0f), new Vector2(48f, 48f), new Vector2(0f, 0.5f));
        }

        // Bottom button taking the left (from 0) or right (from 0.5) half: outer edge on the
        // screen margin, inner edges half a gap from the centre line.
        static void HalfWidth(RectTransform rt, float from)
        {
            rt.anchorMin = new Vector2(from, 0f);
            rt.anchorMax = new Vector2(from + 0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(from == 0f ? M : Gap * 0.5f, BottomY);
            rt.offsetMax = new Vector2(from == 0f ? -Gap * 0.5f : -M, BottomY + PrimaryH);
        }

        /// <summary>A paper card in the middle of a dimmed screen.</summary>
        Transform Dialog(string name, Vector2 size, out GameObject screen)
        {
            screen = MakeScreen(name, new Color(0f, 0f, 0f, 0.45f));
            var card = UIKit.Panel(screen.transform, "Card", UIKit.Paper);
            UIKit.Place(card.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return card.transform;
        }

        void BuildComplete()
        {
            var card = Dialog("Complete", new Vector2(900f, 960f), out complete);
            completeTitle = UIKit.Label(card.transform, "", 64, UIKit.Ink, style: FontStyle.Bold);
            UIKit.Fit(completeTitle, 40);
            UIKit.Row(completeTitle.rectTransform, 1f, -56f, 120f, 48f);
            completeStars = UIKit.Label(card.transform, "", 150, UIKit.Sun);
            UIKit.Row(completeStars.rectTransform, 1f, -190f, 170f, 48f);
            completeBody = UIKit.Label(card.transform, "", 44, UIKit.Ink);
            UIKit.Row(completeBody.rectTransform, 1f, -380f, 140f, 48f);
            var toMenu = UIKit.Button(card.transform, "В меню", UIKit.Muted, () => game.ShowMenu(), 46);
            UIKit.Bottom((RectTransform)toMenu.transform, BottomY, 740f, SecondaryH);
            completeNext = UIKit.Button(card.transform, "Дальше", UIKit.Coral, () => completeNextAction?.Invoke(), 54);
            UIKit.Bottom((RectTransform)completeNext.transform, BottomY + SecondaryH + Gap, 740f, PrimaryH);
        }

        void BuildConfirm()
        {
            var card = Dialog("Confirm", new Vector2(860f, 640f), out confirm);
            var text = UIKit.Label(card.transform, "Выйти в меню?\n<size=36>Прогресс этой главы пропадёт.</size>", 56, UIKit.Ink, style: FontStyle.Bold);
            UIKit.Row(text.rectTransform, 1f, -48f, 180f, 40f);
            var leave = UIKit.Button(card.transform, "Выйти", UIKit.Coral, () => game.ShowMenu(), 46);
            UIKit.Bottom((RectTransform)leave.transform, BottomY, 700f, SecondaryH);
            var stay = UIKit.Button(card.transform, "Продолжить игру", UIKit.Teal, () =>
            {
                confirm.SetActive(false);
                game.SetPaused(false);
            }, 50);
            UIKit.Bottom((RectTransform)stay.transform, BottomY + SecondaryH + Gap, 700f, PrimaryH);
        }

        /// <summary>Full-screen text with an optional button: the loading screen and the "no AR" notice.</summary>
        void BuildMessage()
        {
            message = MakeScreen("Message", UIKit.Paper);
            messageText = UIKit.Fit(UIKit.Label(message.transform, "", 46, UIKit.Ink), 30);
            UIKit.Fill(messageText.rectTransform, M + 40f, BottomY + PrimaryH + Gap * 3f, M + 40f, 220f);
            messageButton = UIKit.Button(message.transform, "Играть в волшебной комнате", UIKit.Coral, () => messageAction?.Invoke(), 46);
            UIKit.Row((RectTransform)messageButton.transform, 0f, BottomY, PrimaryH, M);
        }

        void BuildToast()
        {
            var panel = UIKit.Panel(safe, "Toast", new Color(0.15f, 0.12f, 0.12f, 0.88f));
            UIKit.Row(panel.rectTransform, 1f, -(24f + 170f + 16f), 140f, M);
            toastGroup = panel.gameObject.AddComponent<CanvasGroup>();
            toastGroup.alpha = 0f;
            toastGroup.blocksRaycasts = false;
            toastText = UIKit.Label(panel.transform, "", 40, Color.white);
            UIKit.Fill(toastText.rectTransform, 30f, 10f, 30f, 10f);
        }

        // ================================================================ screens

        public void HideAll()
        {
            SetVirtualMove(0f);
            toasts.Clear();
            toastCurrent = null;
            toastUntil = 0;
            if (toastGroup != null)
                toastGroup.alpha = 0;
            foreach (var screen in new[] { message, menu, chapters, album, howTo, story, scanning, hud, complete, confirm })
                screen.SetActive(false);
        }

        /// <summary>Hides every screen and shows just this one.</summary>
        void Show(GameObject screen)
        {
            HideAll();
            screen.SetActive(true);
        }

        public void ShowLoading(string text) => ShowMessage($"{Rainbow("Art Pet Rescue")}\n\n<size=44>{text}</size>", null);

        public void ShowARProblem(string reason, Action onPlay) => ShowMessage(
            $"<b>Режим AR недоступен</b>\n\n{reason}\n\nМожно продолжить в виртуальной комнате.", onPlay);

        void ShowMessage(string text, Action onButton)
        {
            messageText.text = text;
            messageAction = onButton;
            messageButton.gameObject.SetActive(onButton != null);
            Show(message);
        }

        public void ShowMenu(SaveData save)
        {
            int chapterCount = LevelDatabase.Chapters.Length;
            string label;
            if (save.FreePlayUnlocked)
                label = "Свободная охота";
            else if (save.unlocked == 1 && save.stars[0] == 0)
                label = "Начать приключение";
            else
                label = $"Глава {save.unlocked}";
            UIKit.SetLabel(playButton, label);

            int rescued = 0, stars = 0;
            foreach (int r in save.rescued) rescued += r;
            foreach (int s in save.stars) stars += s;
            menuProgress.text = $"Спасено зверят: {rescued}    Звёзд: {stars} из {chapterCount * 3}";
            Show(menu);
        }

        void ShowChapters()
        {
            Show(chapters);
            Clear(chapterList);
            var save = game.Save;
            for (int i = 0; i < LevelDatabase.Chapters.Length; i++)
            {
                int index = i;
                bool open = i < save.unlocked;
                string text = open
                    ? $"{LevelDatabase.Chapters[i].Title}\n<size=40>{UIKit.Stars(save.stars[i])}</size>"
                    : $"Глава {i + 1}. ???\n<size=34>закрыто</size>";
                AddListButton(text, open ? Palette[i % Palette.Length] : UIKit.Muted, open, () => game.StartChapter(index));
            }
            bool free = save.FreePlayUnlocked;
            AddListButton(free ? "Свободная охота\n<size=34>случайные зверята</size>" : "Свободная охота\n<size=34>откроется после главы 5</size>",
                free ? UIKit.Sky : UIKit.Muted, free, () => game.StartFreePlay());
        }

        void AddListButton(string text, Color color, bool interactable, Action onClick)
        {
            var b = UIKit.Button(chapterList, text, color, onClick, 44);
            b.interactable = interactable;
            Height(b, 160f);
        }

        void ShowAlbum()
        {
            Show(album);
            Clear(albumGrid);

            // Two columns that exactly fill the scroll area, whatever the screen width.
            Canvas.ForceUpdateCanvases();
            albumGrid.GetComponent<GridLayoutGroup>().cellSize = new Vector2((albumView.rect.width - Gap) * 0.5f, 340f);

            var save = game.Save;
            for (int i = 0; i < PetInfo.SpeciesCount; i++)
            {
                var species = (PetSpecies)i;
                bool boss = species == PetSpecies.InkBlot;
                bool known = boss ? save.bossDefeated : save.rescued[i] > 0;
                string status = boss ? "побеждена!" : $"{PetInfo.Kind(species)}, спасён ×{save.rescued[i]}";
                string text = known
                    ? $"<b><size=44>{PetInfo.Name(species)}</size></b>\n{status}\n\n{PetInfo.Description(species)}"
                    : "<b><size=44>???</size></b>\nещё не найден\n\nПродолжай искать: этот зверёк ещё прячется.";

                var color = known ? Color.Lerp(PetInfo.Main(species), Color.white, 0.75f) : new Color(1f, 1f, 1f, 0.9f);
                var card = UIKit.Panel(albumGrid, species.ToString(), color);
                var label = UIKit.Label(card.transform, text, 30, UIKit.Ink, TextAnchor.UpperLeft);
                UIKit.Fill(label.rectTransform, 24f, 24f, 24f, 24f);
            }
        }

        static void Clear(Transform parent)
        {
            // Detach first so the layout rebuilt this frame no longer counts them.
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
        }

        // ------------------------------------------------------------ story

        /// <summary>Shows the lines one by one; each tap goes to the next, then calls <paramref name="done"/>.</summary>
        public void ShowStory(string[] lines, Action done)
        {
            storyLines = lines;
            storyIndex = 0;
            storyDone = done;
            storyText.text = lines[0];
            Show(story);
        }

        void AdvanceStory()
        {
            if (storyLines == null)
                return;
            storyIndex++;
            if (storyIndex < storyLines.Length)
            {
                storyText.text = storyLines[storyIndex];
                return;
            }
            story.SetActive(false);
            storyLines = null;
            storyDone?.Invoke();
        }

        // ------------------------------------------------------------ scanning

        public void ShowScanning(Action onGo, Action onVirtualRoom)
        {
            scanAction = onGo;
            scanVirtualAction = onVirtualRoom;
            Show(scanning);
            SetScanProgress(0f, false, "");
        }

        public void SetScanProgress(float progress, bool ready, string hint)
        {
            scanFill.fillAmount = progress;
            scanHint.text = hint;
            // A solid grey "waiting" button instead of a dimmed one (dimming looks muddy on camera).
            scanReady = ready;
            scanGo.targetGraphic.color = ready ? UIKit.Coral : UIKit.Muted;
            UIKit.SetLabel(scanGo, ready ? "Начать поиски!" : "Сканирую…");
        }

        // ------------------------------------------------------------ HUD

        public void ShowTrackingWarning(bool show) => trackingWarning.gameObject.SetActive(show);

        public void ShowHud(string title)
        {
            virtualMovement.SetActive(game.Surfaces.IsFallback);
            chapterLabel.text = title;
            Show(hud);
            SetGuide(false, default);
            SetTapBubble(false, default, null);
        }

        public void SetCounter(int rescued, int total) => counterLabel.text = $"Спасено: {rescued} из {total}";
        public void SetTimer(float seconds) => timerLabel.text = UIKit.Time(seconds);

        public void SetTreats(int count)
        {
            UIKit.SetLabel(treatButton, $"Угощение ×{count}");
            treatButton.interactable = count > 0;
        }

        public void SetHints(int count)
        {
            UIKit.SetLabel(hintButton, $"Подсказка ×{count}");
            hintButton.interactable = count > 0;
        }

        /// <param name="mode">0 = nothing in the lens, 1 = revealing a pet, 2 = a found pet is in view.</param>
        public void SetReticle(float progress, int mode)
        {
            reticleFill.fillAmount = progress;
            switch (mode)
            {
                case 1:
                    reticleRing.color = new Color(UIKit.Sun.r, UIKit.Sun.g, UIKit.Sun.b, 0.9f);
                    reticleFill.color = UIKit.Sun;
                    reticle.localScale = Vector3.one * 1.05f;
                    break;
                case 2:
                    // Wider and see-through, so the ring frames the found pet instead of covering it.
                    reticleRing.color = new Color(UIKit.Teal.r, UIKit.Teal.g, UIKit.Teal.b, 0.6f);
                    reticleFill.color = new Color(UIKit.Teal.r, UIKit.Teal.g, UIKit.Teal.b, 0.35f);
                    reticle.localScale = Vector3.one * (1.6f + Mathf.Sin(Time.time * 8f) * 0.06f);
                    break;
                default:
                    reticleRing.color = new Color(1f, 1f, 1f, 0.55f);
                    reticle.localScale = Vector3.one;
                    break;
            }
        }

        public void SetWarmth(float warmth)
        {
            warmthFill.fillAmount = Mathf.Max(0.04f, warmth);
            warmthFill.color = warmth < 0.5f
                ? Color.Lerp(UIKit.Sky, UIKit.Sun, warmth * 2f)
                : Color.Lerp(UIKit.Sun, UIKit.Coral, (warmth - 0.5f) * 2f);
            warmthLabel.text = warmth < 0.25f ? "Холодно…" : warmth < 0.5f ? "Теплее" : warmth < 0.75f ? "Тепло!" : "Горячо!!!";
        }

        public void SetTapBubble(bool show, Vector3 screenPoint, string text)
        {
            bubble.gameObject.SetActive(show);
            if (!show)
                return;
            bubbleText.text = text;
            var parent = (RectTransform)bubble.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screenPoint, null, out var local);

            // Above the pet, but never under the top bar and the toast, and never off the sides of the screen.
            const float TopReserved = 24f + 170f + 16f + 140f + 10f; // top bar + gap + toast + gap
            var area = parent.rect;
            var half = bubble.sizeDelta * 0.5f;
            var pos = local + new Vector2(0f, 80f);
            pos.y = Mathf.Min(pos.y, area.yMax - TopReserved - half.y);
            pos.x = Mathf.Clamp(pos.x, area.xMin + M + half.x, area.xMax - M - half.x);
            bubble.anchoredPosition = pos;
        }

        /// <summary>Points at a hinted pet: a ring when on screen, an edge arrow when not.</summary>
        public void SetGuide(bool show, Vector3 viewport)
        {
            guideMarker.gameObject.SetActive(false);
            guideArrow.gameObject.SetActive(false);
            if (!show)
                return;

            var size = ((RectTransform)hud.transform).rect.size;
            bool onScreen = viewport.z > 0f && viewport.x > 0.06f && viewport.x < 0.94f && viewport.y > 0.12f && viewport.y < 0.85f;
            if (onScreen)
            {
                guideMarker.gameObject.SetActive(true);
                guideMarker.anchoredPosition = new Vector2((viewport.x - 0.5f) * size.x, (viewport.y - 0.5f) * size.y);
                guideMarker.localScale = Vector3.one * (1f + Mathf.Sin(Time.time * 6f) * 0.12f);
                return;
            }

            var dir = new Vector2(viewport.x - 0.5f, viewport.y - 0.5f);
            if (viewport.z < 0f)
                dir = -dir;
            if (dir.sqrMagnitude < 1e-4f)
                dir = Vector2.down;
            float angle = Mathf.Atan2(dir.y, dir.x);
            guideArrow.gameObject.SetActive(true);
            guideArrow.anchoredPosition = new Vector2(Mathf.Cos(angle) * size.x * 0.4f, Mathf.Sin(angle) * size.y * 0.3f);
            guideArrow.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg - 90f);
        }

        // ------------------------------------------------------------ toast

        public void Toast(string message)
        {
            if (string.IsNullOrEmpty(message) || (message == toastCurrent && Time.time < toastUntil) || toasts.Contains(message))
                return;
            toasts.Enqueue(message);
        }

        // ------------------------------------------------------------ complete

        public void ShowComplete(string title, int stars, string body, string nextLabel, Action onNext)
        {
            completeTitle.text = title;
            completeBody.text = body;
            completeStars.text = UIKit.Stars(stars);
            UIKit.SetLabel(completeNext, nextLabel);
            completeNextAction = onNext;
            Show(complete);
            GameAudio.Instance.Play("star");
        }

        // ================================================================ update

        /// <summary>Toasts: fade the current one out, then show the next from the queue.</summary>
        void Update()
        {
            if (toastGroup == null)
                return;
            bool showing = Time.time < toastUntil;
            toastGroup.alpha = Mathf.MoveTowards(toastGroup.alpha, showing ? 1f : 0f, Time.deltaTime * 5f);
            if (!showing && toastGroup.alpha <= 0f && toasts.Count > 0)
            {
                toastCurrent = toasts.Dequeue();
                toastText.text = toastCurrent;
                toastUntil = Time.time + 2.8f;
            }
        }
    }
}
