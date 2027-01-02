using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The commander's slow motion: a button at the left of the screen, and everything goes three times slower until he presses it again.
    /// The rest of the game keeps setting time to 1 when it has held it; this only ever turns a plain 1 into its own speed and back.
    [DefaultExecutionOrder(900)] // after everybody who stops or frees time
    public sealed class SlowMotion : MonoBehaviour
    {
        internal const float Speed = 0.33331f; // a third; nobody else uses this number

        static SlowMotion instance;
        static bool wanted;
        Canvas canvas;
        Text words;
        Image back;
        bool shownOn;

        /// The commander has switched it on.
        public static bool On => wanted;
        /// Time runs as the player wants it: at full speed, or slowed by his own button. Not held by a menu, a choice or a blow.
        public static bool Runs => Time.timeScale > 0.9f || Time.timeScale == Speed;
        /// Sounds are a little deeper while it lasts.
        public static float Pitch => Time.timeScale == Speed ? 0.72f : 1;

        static bool Allowed => King.Instance != null && !Story.Plays && !Journey.Over && !Curtain.Covers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            wanted = false;
            instance = new GameObject("Slow Motion").AddComponent<SlowMotion>();
            DontDestroyOnLoad(instance.gameObject);
        }

        public static void Turn() { if (Allowed && Time.timeScale != 0) wanted = !wanted; }

        void Update()
        {
            if (Controls.Down(Act.Slow) && !Choices.Open) Turn();
            if (wanted && (King.Instance == null || Journey.Over)) wanted = false; // the next journey begins at full speed
        }

        void LateUpdate()
        {
            bool slow = wanted && Allowed;
            float now = Time.timeScale;
            if (slow && now == 1) Time.timeScale = Speed; else if (!slow && now == Speed) Time.timeScale = 1;
            Sign(Allowed && !Controls.Touch);
        }

        /// On a computer there is no glass to press: a small sign at the left names the key and lights up.
        void Sign(bool shows)
        {
            if (canvas == null) { if (!shows) return; Draw(); }
            if (canvas.enabled != shows) canvas.enabled = shows;
            if (!shows || shownOn == wanted && words.text.Length > 0) return;
            shownOn = wanted;
            words.text = Controls.Tell(Act.Slow, wanted ? "normal speed" : "slow motion");
            words.color = wanted ? new Color(1, 0.82f, 0.45f) : new Color(0.86f, 0.84f, 0.78f, 0.85f);
            back.color = wanted ? new Color(0.35f, 0.22f, 0.05f, 0.7f) : new Color(0.02f, 0.03f, 0.045f, 0.42f);
        }

        void Draw()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 11;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1;
            back = new GameObject("Back").AddComponent<Image>();
            back.raycastTarget = false;
            var box = back.rectTransform;
            box.SetParent(transform, false);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0, 0.5f);
            box.anchoredPosition = new Vector2(16, 40);
            box.sizeDelta = new Vector2(150, 32);
            words = new GameObject("Words").AddComponent<Text>();
            words.raycastTarget = false;
            words.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            words.fontSize = 16;
            words.alignment = TextAnchor.MiddleCenter;
            words.text = "";
            var place = words.rectTransform;
            place.SetParent(box, false);
            place.anchorMin = Vector2.zero; place.anchorMax = Vector2.one; place.offsetMin = place.offsetMax = Vector2.zero;
        }
    }
}
