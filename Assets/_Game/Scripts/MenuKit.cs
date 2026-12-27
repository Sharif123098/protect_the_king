using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What the loading screen and all menus share: colours, fonts, and the few parts they are made of.
    static class MenuKit
    {
        internal static readonly Color Bone = new Color(0.86f, 0.84f, 0.78f), Dim = new Color(0.62f, 0.64f, 0.66f), Gold = new Color(0.92f, 0.72f, 0.36f), Red = new Color(0.95f, 0.42f, 0.32f),
            Night = new Color(0.02f, 0.03f, 0.045f, 0.72f), Black = new Color(0.012f, 0.016f, 0.024f), Ink = new Color(0.1f, 0.065f, 0.015f);

        static Font serif, plain;
        /// The letters of titles, as in the rest of the game.
        internal static Font Serif => serif != null ? serif : serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Noto Serif", "Droid Serif", "Liberation Serif" }, 46);
        internal static Font Plain => plain != null ? plain : plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        /// A canvas over the whole screen. root is the part of it without holes and round corners.
        internal static Canvas Layer(string name, int order, Transform parent, out RectTransform root)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent, false);
            var canvas = layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = layer.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            layer.AddComponent<GraphicRaycaster>();
            root = new GameObject("Safe", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(layer.transform, false);
            Rect safe = Screen.safeArea;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
            root.anchorMax = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
            root.offsetMin = root.offsetMax = Vector2.zero;
            return canvas;
        }

        /// corner: the point of the parent, and of the part itself, from which its place is measured.
        static T Place<T>(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size) where T : Graphic
        {
            var part = new GameObject(name).AddComponent<T>();
            part.raycastTarget = false;
            var box = part.rectTransform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = corner;
            box.anchoredPosition = at;
            box.sizeDelta = size;
            return part;
        }

        internal static Image Box(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, Color colour, Sprite shape = null)
        {
            var image = Place<Image>(name, parent, corner, at, size);
            image.sprite = shape;
            image.color = colour;
            return image;
        }

        /// Fills its parent.
        internal static Image Sheet(string name, Transform parent, Color colour, Sprite shape = null)
        {
            var image = Box(name, parent, Vector2.zero, Vector2.zero, Vector2.zero, colour, shape);
            image.rectTransform.anchorMax = Vector2.one;
            return image;
        }

        internal static Text Label(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, int height, TextAnchor align, Color colour, string words = "", bool title = false, bool wraps = false)
        {
            var text = Place<Text>(name, parent, corner, at, size);
            text.font = title ? Serif : Plain;
            text.fontSize = height;
            text.alignment = align;
            text.color = colour;
            text.supportRichText = false;
            text.horizontalOverflow = wraps ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = words;
            return text;
        }

        internal static MenuButton Button(string words, Transform parent, Vector2 corner, Vector2 at, Vector2 size, int height, Action act, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var back = Box(words.Length > 0 ? words : "Button", parent, corner, at, size, Night);
            back.raycastTarget = true;
            var button = back.gameObject.AddComponent<MenuButton>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.Edge = Box("Edge", back.transform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(3, size.y), Gold);
            button.Words = Label("Words", back.transform, Vector2.one * 0.5f, Vector2.zero, new Vector2(align == TextAnchor.MiddleLeft ? size.x - 40 : size.x, size.y), height, align, Bone, words, true);
            button.onClick.AddListener(() => { Sounds.Play(Noise.WoodHit, 0.22f); act(); });
            button.Paint();
            return button;
        }

        /// Without this nobody notices mouse, keys and fingers on the buttons.
        internal static EventSystem Events(Transform parent)
        {
            var events = new GameObject("Events", typeof(EventSystem), typeof(StandaloneInputModule));
            events.transform.SetParent(parent, false);
            return events.GetComponent<EventSystem>();
        }

        /// A small picture made of numbers: x and y from -1 to 1 give how much is there. Whoever asks for it destroys sprite and texture.
        internal static Sprite Paint(int wide, int high, Func<float, float, float> cover)
        {
            var picture = new Texture2D(wide, high, TextureFormat.RGBA32, false) { name = "Menu Picture", wrapMode = TextureWrapMode.Clamp };
            var dots = new Color32[wide * high];
            for (int y = 0; y < high; y++)
                for (int x = 0; x < wide; x++)
                    dots[y * wide + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(cover((x + 0.5f) / wide * 2 - 1, (y + 0.5f) / high * 2 - 1))));
            picture.SetPixels32(dots);
            picture.Apply(false, true);
            return Sprite.Create(picture, new Rect(0, 0, wide, high), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        }

        internal static void Drop(Sprite picture)
        {
            if (picture == null) return;
            UnityEngine.Object.Destroy(picture.texture);
            UnityEngine.Object.Destroy(picture);
        }

        internal static string Number(float value) => value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// One entry of a menu. It lights up under the mouse and when the keys have come to it.
    sealed class MenuButton : Button
    {
        internal Text Words;
        internal Image Edge;
        internal Color Usual = MenuKit.Bone;
        /// A golden plate with dark letters, for what the player should see first. Pale: it can be pressed, but is not ready yet.
        internal bool Golden, Pale;
        /// Raised: a plate that stands out from a dark panel.
        internal bool Raised;
        /// Signs that take the colour of the words.
        internal Graphic[] Along;

        internal string Text { set { if (Words.text != value) Words.text = value; } }
        internal void Paint() => DoStateTransition(currentSelectionState, true);
        internal void Allow(bool may) { if (interactable != may) interactable = may; }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (Words == null || Edge == null || targetGraphic == null) return;
            bool off = state == SelectionState.Disabled, lit = !off && state != SelectionState.Normal;
            if (Golden)
            {
                Words.color = off ? new Color(0.62f, 0.62f, 0.62f) : Pale ? new Color(0.98f, 0.9f, 0.72f) : MenuKit.Ink;
                if (Along != null) foreach (var one in Along) one.color = Words.color;
                Edge.enabled = false;
                targetGraphic.color = off ? new Color(0.16f, 0.17f, 0.19f, 1) : state == SelectionState.Pressed ? new Color(0.75f, 0.55f, 0.2f) : Pale ? new Color(0.36f, 0.27f, 0.12f) : lit ? new Color(1, 0.84f, 0.48f) : new Color(0.96f, 0.74f, 0.32f);
                return;
            }
            Words.color = off ? new Color(0.4f, 0.41f, 0.43f, 0.7f) : lit ? MenuKit.Gold : Usual;
            Edge.enabled = lit;
            targetGraphic.color = state == SelectionState.Pressed ? new Color(0.2f, 0.15f, 0.07f, 0.95f) : lit ? new Color(0.1f, 0.085f, 0.06f, 0.88f) : Raised ? new Color(0.17f, 0.205f, 0.265f, off ? 0.3f : 1) : new Color(0.02f, 0.03f, 0.045f, off ? 0.35f : 0.6f);
        }

        /// Mouse and keys share one light.
        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (interactable && !Controls.Touch) Select();
        }
    }
}
