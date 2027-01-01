using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Two or three big cards from which the commander picks one. The world nearly stands still meanwhile. Never open while they are attacked.
    /// The fingers of a phone find them through Choices; "Leave it" is the last card there.
    public static class Choice
    {
        public const float Slow = 0.045f;

        public static bool Open { get; private set; }
        public static bool MayLeave { get; private set; }

        internal static string Title, Words;
        internal static readonly string[] Names = new string[3], Texts = new string[3];
        internal static int Many;
        static Action<int> then;
        static float openedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Open = false; then = null; }

        /// cards: name, words, name, words ... picked: gets the number of the card from 0, or -1 when he leaves it.
        /// False when it cannot be opened just now.
        internal static bool Ask(string title, string words, bool mayLeave, Action<int> picked, params string[] cards)
        {
            if (Open || !Adventures.Calm || Journey.Over || Time.timeScale < 0.9f || AdventureScreen.Instance == null) return false;
            Title = title;
            Words = words;
            MayLeave = mayLeave;
            Many = Mathf.Min(3, cards.Length / 2);
            for (int i = 0; i < Many; i++) { Names[i] = cards[i * 2]; Texts[i] = cards[i * 2 + 1]; }
            then = picked;
            Open = Choices.Open = true;
            Choices.Count = 0; // until they have found their places
            Choices.Choose = card => { if (card < Many) Choose(card); else Leave(); };
            openedAt = Time.unscaledTime;
            Time.timeScale = Slow;
            AdventureScreen.Instance.Show();
            Sounds.Play(Noise.Release, 0.35f);
            return true;
        }

        /// Picks a card, counted from 0. A moment passes first, so that the finger that opened it does not choose.
        public static void Choose(int card)
        {
            if (!Open || card < 0 || card >= Many || Time.unscaledTime < openedAt + 0.35f) return;
            var what = then;
            Close();
            Sounds.Play(Noise.Chime, 0.5f);
            what?.Invoke(card);
        }

        public static void Leave()
        {
            if (!Open || !MayLeave || Time.unscaledTime < openedAt + 0.35f) return;
            var what = then;
            Close();
            what?.Invoke(-1);
        }

        /// Closed without an answer, because something else happens.
        internal static void Close()
        {
            if (!Open) return;
            Open = Choices.Open = false;
            Choices.Count = 0;
            Choices.Choose = null;
            then = null;
            if (Mathf.Approximately(Time.timeScale, Slow)) Time.timeScale = 1;
            if (AdventureScreen.Instance != null) AdventureScreen.Instance.Hide();
        }
    }

    /// What the adventures write on the screen: the tale, what is to be done, and the cards of a choice.
    public sealed class AdventureScreen : MonoBehaviour
    {
        static readonly Color Bone = new Color(0.9f, 0.87f, 0.8f), Dim = new Color(0.66f, 0.67f, 0.68f), Gold = new Color(0.94f, 0.75f, 0.4f), Night = new Color(0.02f, 0.03f, 0.045f, 0.62f), Dark = new Color(0.045f, 0.05f, 0.065f, 0.97f);

        public static AdventureScreen Instance { get; private set; }

        struct Line { public string words; public float seconds; public bool big; }
        readonly Queue<Line> lines = new Queue<Line>();
        Canvas tale, choice;
        Text told, aim, title, words, leave;
        CanvasGroup toldFade, aimFade, choiceFade;
        RectTransform toldBack;
        readonly RectTransform[] cards = new RectTransform[3];
        readonly Image[] edges = new Image[3], rules = new Image[3];
        readonly Text[] names = new Text[3], texts = new Text[3], keys = new Text[3];
        readonly Vector3[] corners = new Vector3[4];
        Font plain, serif;
        float toldUntil, aimUntil;
        int wide, high; // the screen for which the cards found their places

        /// The tale: shown one line after the other.
        public static void Tell(string words, float seconds = 0, bool big = false) { if (Instance != null && !string.IsNullOrEmpty(words)) Instance.lines.Enqueue(new Line { words = words, seconds = seconds > 0 ? seconds : 2.2f + words.Length * 0.05f, big = big }); }
        /// What the commander should do now, for some seconds under the king's name.
        public static void Aim(string words) { if (Instance != null) { Instance.aim.text = words; Instance.aimUntil = Time.unscaledTime + 9; } if (words.Length == 0) CastleWays.Done(); }
        /// Everything that was still to be told.
        internal static void Hush() { if (Instance != null) { Instance.lines.Clear(); Instance.toldUntil = 0; } }

        void Awake()
        {
            Instance = this;
            plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Noto Serif", "Droid Serif", "Liberation Serif" }, 26);
            if (serif == null) serif = plain;
            tale = Layer("Tale", 16);
            choice = Layer("Choice", 18);
            var top = new Vector2(0.5f, 1);
            var middle = new Vector2(0.5f, 0.5f);

            var back = Box("Told", tale.transform, middle, new Vector2(0, 172), new Vector2(860, 74), new Color(0.02f, 0.03f, 0.045f, 0.42f));
            toldBack = back.rectTransform;
            toldFade = back.gameObject.AddComponent<CanvasGroup>();
            told = Label("Words", back.transform, middle, Vector2.zero, new Vector2(820, 70), 23, Bone, serif);
            var goal = Box("Aim", tale.transform, top, new Vector2(0, -110), new Vector2(520, 26), None);
            aimFade = goal.gameObject.AddComponent<CanvasGroup>();
            aim = Label("Words", goal.transform, middle, Vector2.zero, new Vector2(520, 26), 16, Gold, plain);
            toldFade.alpha = aimFade.alpha = 0;

            var dark = Box("Dark", choice.transform, middle, Vector2.zero, Vector2.zero, new Color(0, 0, 0, 0.68f));
            dark.rectTransform.anchorMin = Vector2.zero;
            dark.rectTransform.anchorMax = Vector2.one;
            choiceFade = dark.gameObject.AddComponent<CanvasGroup>();
            title = Label("Title", dark.transform, middle, new Vector2(0, 212), new Vector2(1000, 48), 34, Bone, serif);
            words = Label("Words", dark.transform, middle, new Vector2(0, 154), new Vector2(940, 72), 21, Bone, serif);
            for (int i = 0; i < 3; i++)
            {
                edges[i] = Box("Card " + i, dark.transform, middle, Vector2.zero, new Vector2(300, 232), new Color(Gold.r, Gold.g, Gold.b, 0.55f));
                cards[i] = edges[i].rectTransform;
                Box("Face", cards[i], middle, Vector2.zero, new Vector2(296, 228), Dark);
                names[i] = Label("Name", cards[i], middle, new Vector2(0, 68), new Vector2(272, 60), 25, Gold, serif);
                rules[i] = Box("Line", cards[i], middle, new Vector2(0, 32), new Vector2(60, 1), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
                texts[i] = Label("Words", cards[i], middle, new Vector2(0, -34), new Vector2(268, 116), 20, Bone, plain);
                keys[i] = Label("Key", cards[i], middle, new Vector2(0, -100), new Vector2(60, 22), 15, Dim, plain);
                keys[i].text = (i + 1).ToString();
            }
            leave = Label("Leave", dark.transform, middle, new Vector2(0, -186), new Vector2(300, 56), 20, Dim, plain);
            choice.enabled = false;
            tale.enabled = false;
        }

        static readonly Color None = new Color(0, 0, 0, 0);

        void OnDestroy() { if (Instance == this) Instance = null; Choice.Close(); }

        internal void Show()
        {
            title.text = Choice.Title;
            words.text = Choice.Words ?? "";
            for (int i = 0; i < 3; i++)
            {
                bool on = i < Choice.Many;
                cards[i].gameObject.SetActive(on);
                if (!on) continue;
                names[i].text = Choice.Names[i];
                texts[i].text = Choice.Texts[i];
                names[i].rectTransform.anchoredPosition = new Vector2(0, string.IsNullOrEmpty(Choice.Texts[i]) ? 0 : 68);
                rules[i].enabled = !string.IsNullOrEmpty(Choice.Texts[i]);
                keys[i].enabled = !Controls.Touch;
                cards[i].anchoredPosition = new Vector2((i - (Choice.Many - 1) * 0.5f) * 322, 0);
            }
            leave.gameObject.SetActive(Choice.MayLeave);
            leave.text = Choice.MayLeave ? Controls.Tell(Act.Cancel, "leave it") : "";
            choiceFade.alpha = 0;
            choice.enabled = true;
            wide = 0;
        }

        internal void Hide() { choice.enabled = false; }

        void Update()
        {
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            if (Choice.Open)
            {
                choiceFade.alpha = Mathf.MoveTowards(choiceFade.alpha, 1, dt * 5);
                if (wide != Screen.width || high != Screen.height)
                {
                    wide = Screen.width; high = Screen.height;
                    Canvas.ForceUpdateCanvases();
                    for (int i = 0; i < Choice.Many; i++) Choices.Cards[i] = OnScreen(cards[i]);
                    if (Choice.MayLeave) Choices.Cards[Choice.Many] = OnScreen(leave.rectTransform);
                    Choices.Count = Choice.Many + (Choice.MayLeave ? 1 : 0);
                }
                if (Journey.Over || Guard.Alarmed) { Choice.Close(); return; }
                if (Time.timeScale == 1) Time.timeScale = Choice.Slow; // somebody closed the pause
                if (Controls.Down(Act.One)) Choice.Choose(0);
                else if (Controls.Down(Act.Two)) Choice.Choose(1);
                else if (Controls.Down(Act.Three)) Choice.Choose(2);
                else if (Controls.Down(Act.Cancel)) Choice.Leave();
            }

            bool wheel = Commander.Instance != null && Commander.Instance.WheelOpen; // the orders need this place, the line waits
            if (wheel && now < toldUntil) toldUntil += dt;
            bool tells = now < toldUntil && !Choice.Open;
            if (!tells && toldFade.alpha <= 0 && lines.Count > 0 && !Choice.Open)
            {
                var line = lines.Dequeue();
                told.text = line.words;
                told.fontSize = line.big ? 34 : 23;
                told.color = line.big ? Gold : Bone;
                toldBack.sizeDelta = new Vector2(860, line.words.Length > 74 || line.big ? 74 : 44);
                toldUntil = now + line.seconds;
                tells = true;
            }
            toldFade.alpha = Mathf.MoveTowards(toldFade.alpha, tells ? 1 : 0, dt * 3);
            if (tells && now < aimUntil) aimUntil += dt; // both stand in the same place: the aim waits until all is told
            aimFade.alpha = Mathf.MoveTowards(aimFade.alpha, now < aimUntil && !tells && !Choice.Open && !Journey.Over && !Story.Plays ? 1 : 0, dt * 2);
            bool shows = !wheel && (toldFade.alpha > 0 || aimFade.alpha > 0 || tells);
            if (tale.enabled != shows) tale.enabled = shows;
        }

        Rect OnScreen(RectTransform box)
        {
            box.GetWorldCorners(corners); // pixels: the canvas lies over the screen
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        Canvas Layer(string name, int order)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(transform, false);
            var canvas = layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = layer.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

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

        static Image Box(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, Color colour)
        {
            var image = Place<Image>(name, parent, corner, at, size);
            image.color = colour;
            return image;
        }

        static Text Label(string name, Transform parent, Vector2 corner, Vector2 at, Vector2 size, int height, Color colour, Font font)
        {
            var text = Place<Text>(name, parent, corner, at, size);
            text.font = font;
            text.fontSize = height;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = colour;
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            return text;
        }
    }
}
