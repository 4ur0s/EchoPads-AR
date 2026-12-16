using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EchoPads
{
    public sealed partial class GameHud : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(240, 246, 255, 255);
        private static readonly Color Muted = new Color32(154, 178, 203, 255);
        private static readonly Color Accent = new Color32(112, 233, 255, 255);
        private static readonly Color Panel = new Color32(15, 24, 38, 240);
        private readonly List<RaycastResult> uiHits = new(2);
        private Font font;
        private RectTransform safeRoot;
        private RectTransform progress;
        private GraphicRaycaster raycaster;
        private Text status, detail, round, record, actionText, controls;
        private Button action, relocate, place;
        private Rect safeArea;
        private GameObject gameHeader, gameFeedback, placementReticle, progressTrack;

        public void Initialize(UnityAction start, UnityAction rePlace, UnityAction pause, UnityAction confirmPlacement, bool mobile)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasObject = new GameObject("Echo Pads HUD", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            raycaster = canvasObject.GetComponent<GraphicRaycaster>();
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = mobile ? new Vector2(440, 850) : new Vector2(1200, 760);
            scaler.matchWidthOrHeight = mobile ? 0f : 1f;

            safeRoot = Rect("Safe area", canvasObject.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var top = Rect("Header", safeRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                new Vector2(mobile ? -192 : -300, -134), new Vector2(mobile ? 192 : 300, -16));
            gameHeader = top.gameObject;
            Image(top, Panel).raycastTarget = true;
            MakeButton(top, "Pause", "Пауза", SecondaryButton, Ink, pause, Vector2.one, Vector2.one,
                new Vector2(-114, -63), new Vector2(-17, -16), out _);
            Label(top, "Echo Pads", "ECHO PADS", 34, Ink, TextAnchor.MiddleLeft,
                new Vector2(20, -58), new Vector2(-16, -11), true);
            Label(top, "Mode", mobile ? "ДОПОЛНЕННАЯ РЕАЛЬНОСТЬ" : "ДЕМО ДЛЯ ПК", 12, Accent,
                TextAnchor.MiddleLeft, new Vector2(22, -80), new Vector2(-16, -57), true);
            round = Label(top, "Round", "", 15, Ink, TextAnchor.MiddleLeft,
                new Vector2(22, -111), new Vector2(-16, -85), true);
            record = Label(top, "Record", "", 15, Accent, TextAnchor.MiddleRight,
                new Vector2(20, -111), new Vector2(-20, -85), true);

            var bottom = Rect("Feedback", safeRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(mobile ? -192 : -300, 22), new Vector2(mobile ? 192 : 300, 182));
            gameFeedback = bottom.gameObject;
            Image(bottom, Panel).raycastTarget = true;
            status = Label(bottom, "Game status", "", 23, Ink, TextAnchor.MiddleCenter,
                new Vector2(16, -44), new Vector2(-16, -8), true);
            detail = Label(bottom, "Instructions", "", 15, Muted, TextAnchor.MiddleCenter,
                new Vector2(16, -89), new Vector2(-16, -45));
            var track = Rect("Input progress", bottom, new Vector2(0, 1), Vector2.one,
                new Vector2(20, -98), new Vector2(-20, -94));
            progressTrack = track.gameObject;
            Image(track, new Color32(46, 60, 78, 255));
            progress = Rect("Completed progress", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
            Image(progress, Accent);

            var actions = Rect("Actions", bottom, new Vector2(0, 1), Vector2.one,
                new Vector2(20, -145), new Vector2(-20, -106));
            action = MakeButton(actions, "Start", "Начать", Accent, new Color32(7, 23, 30, 255),
                start, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-81, 0), new Vector2(81, 0), out actionText);
            relocate = MakeButton(actions, "Relocate", "Переставить", new Color32(43, 60, 80, 255), Ink,
                rePlace, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(8, 0), new Vector2(172, 0), out _);
            controls = Label(bottom, "Controls", mobile ? "" : "КЛАВИШИ 1–4  ·  МЫШЬ",
                13, Muted, TextAnchor.MiddleCenter, new Vector2(0, -143), new Vector2(0, -108), true);
            var middle = new Vector2(0.5f, 0.5f);
            var reticle = Rect("Placement aim point", canvasObject.transform, middle, middle,
                Vector2.one * -5, Vector2.one * 5);
            Image(reticle, new Color32(7, 12, 22, 220));
            Image(Rect("Center", reticle, Vector2.zero, Vector2.one, Vector2.one * 2, Vector2.one * -2), Ink);
            placementReticle = reticle.gameObject;
            placementReticle.SetActive(false);
            place = MakeButton(actions, "Place board", "Поставить здесь", Accent, AccentInk, confirmPlacement,
                new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-119, -4), new Vector2(119, 4), out _);
            place.gameObject.SetActive(false);
            FitSafeArea();
        }

        internal void Render(string title, string instructions, int roundNumber, int best, float fraction,
            string startLabel = null, bool canRelocate = false, PlacementStatus? placement = null)
        {
            status.text = title;
            detail.text = instructions;
            round.text = roundNumber > 0 ? $"РАУНД  {roundNumber:00}" : "РАУНД  —";
            record.text = $"РЕКОРД  {best:00}";
            progress.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1);
            action.gameObject.SetActive(startLabel != null);
            if (startLabel != null)
            {
                actionText.text = startLabel;
                var rect = (RectTransform)action.transform;
                rect.offsetMin = new Vector2(canRelocate ? -172 : -81, 0);
                rect.offsetMax = new Vector2(canRelocate ? -8 : 81, 0);
            }
            relocate.gameObject.SetActive(canRelocate);
            progressTrack.SetActive(!placement.HasValue);
            place.gameObject.SetActive(placement == PlacementStatus.Ready);
            placementReticle.SetActive(placement.HasValue && placement != PlacementStatus.Unsupported);
            controls.gameObject.SetActive(!placement.HasValue && startLabel == null && !canRelocate);
        }

        public bool BlocksPointer(Vector2 position)
        {
            if (EventSystem.current == null)
                return false;

            uiHits.Clear();
            raycaster.Raycast(new PointerEventData(EventSystem.current) { position = position }, uiHits);
            return uiHits.Count > 0;
        }

        private void Update()
        {
            if (safeArea != Screen.safeArea)
                FitSafeArea();
            AnimatePreview();
        }

        private void FitSafeArea()
        {
            safeArea = Screen.safeArea;
            var screen = new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));
            safeRoot.anchorMin = safeArea.min / screen;
            safeRoot.anchorMax = safeArea.max / screen;
        }

        private static RectTransform Rect(string elementName, Transform parent, Vector2 min, Vector2 max,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = new GameObject(elementName, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }

        private static Image Image(RectTransform rect, Color color)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(RectTransform parent, string elementName, string value, int size, Color color,
            TextAnchor align, Vector2 min, Vector2 max, bool bold = false)
        {
            var label = Rect(elementName, parent, new Vector2(0, 1), Vector2.one, min, max).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.alignment = align;
            label.color = color;
            label.text = value;
            label.raycastTarget = false;
            return label;
        }

        private Button MakeButton(RectTransform parent, string elementName, string label, Color fill, Color ink,
            UnityAction run, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax, out Text buttonText)
        {
            var rect = Rect(elementName, parent, min, max, offsetMin, offsetMax);
            var image = Image(rect, fill);
            image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color32(221, 244, 255, 255);
            colors.pressedColor = new Color32(168, 201, 224, 255);
            button.colors = colors;
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(run);
            buttonText = Label(rect, "Label", label, 16, ink, TextAnchor.MiddleCenter,
                new Vector2(3, 0), new Vector2(-3, 0), true);
            buttonText.rectTransform.anchorMin = Vector2.zero;
            buttonText.rectTransform.offsetMin = new Vector2(3, 0);
            return button;
        }
    }
}
