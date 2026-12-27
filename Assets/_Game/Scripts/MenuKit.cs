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
            var back = Plate(words.Length > 0 ? words : "Button", parent, corner, at, size, Night, out var frame);
            back.raycastTarget = true;
            back.rectTransform.pivot = Vector2.one * 0.5f; // it gives way towards its middle
            back.rectTransform.anchoredPosition = at + (Vector2.one * 0.5f - corner) * size;
            var button = back.gameObject.AddComponent<MenuButton>();
            button.targetGraphic = back;
            button.transition = Selectable.Transition.None;
            button.Frame = frame;
            button.Words = Label("Words", back.transform, Vector2.one * 0.5f, Vector2.zero, size, height, align, Bone, words, true);
            button.Words.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.35f);
            button.onClick.AddListener(() => { Sounds.Play(Noise.WoodHit, 0.2f); if (button.Golden) Sounds.Play(Noise.Chime, 0.16f); act(); });
            return button.Dress(Worth.Usual);
        }

        /// A plate in a forged frame, as all buttons and boards have it.
        internal static Image Plate(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, Color colour, out Image frame)
        {
            var back = Box(name, parent, corner, at, size, colour, MenuArt.Fill);
            back.type = Image.Type.Sliced;
            frame = Framed(back);
            return back;
        }

        internal static Image Framed(Image back)
        {
            var frame = Sheet("Frame", back.transform, Color.white, MenuArt.Frame);
            frame.type = Image.Type.Sliced;
            frame.fillCenter = false;
            frame.rectTransform.offsetMin = Vector2.one * -MenuArt.Rim;
            frame.rectTransform.offsetMax = Vector2.one * MenuArt.Rim;
            return frame;
        }

        /// A quiet dark board for other things to lie on.
        internal static Image Board(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size)
        {
            var board = Plate(name, parent, corner, at, size, new Color(0.052f, 0.066f, 0.095f, 0.97f), out var frame);
            frame.color = new Color(0.62f, 0.59f, 0.54f);
            return board;
        }

        /// How fast the view turns, with a button for less and one for more. The answer shows the number.
        internal static Text Speed(Transform parent, Vector2 corner, Vector2 at, Vector2 size, int height, Action changed)
        {
            var row = Board("Turning Speed", parent, corner, at, size);
            Vector2 start = new Vector2(0, 0.5f), end = new Vector2(1, 0.5f);
            float icon = Mathf.Round(Mathf.Min(size.y * 0.5f, 34)), one = size.y - 12;
            Box("Sign", row.transform, start, new Vector2(14, 0), Vector2.one * icon, Gold, MenuArt.Of(Crest.Wheel));
            Label("Words", row.transform, start, new Vector2(icon + 22, 0), new Vector2(200, size.y), height, TextAnchor.MiddleLeft, Bone, "Turning speed", true);
            Button("-", row.transform, end, new Vector2(-one - 48, 0), new Vector2(one, one), 28, () => { Phone.Feel(-0.1f); changed(); }, TextAnchor.MiddleCenter).Dress(Worth.Small);
            var number = Label("Speed", row.transform, end, new Vector2(-one - 6, 0), new Vector2(42, size.y), 21, TextAnchor.MiddleCenter, Bone);
            Button("+", row.transform, end, new Vector2(-6, 0), new Vector2(one, one), 28, () => { Phone.Feel(0.1f); changed(); }, TextAnchor.MiddleCenter).Dress(Worth.Small);
            return number;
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
}
