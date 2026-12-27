using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// How much a button matters: small things, the usual one, and the one golden button that the player should see first.
    enum Worth { Small, Usual, Main }

    /// One button of any menu: a plate in a forged frame. It lights up under the mouse and when the keys have come to it, and gives way a little when it is pressed.
    sealed class MenuButton : Button
    {
        const float Quick = 14;

        internal Text Words, Under;
        internal Image Frame, Sign;
        internal Color Usual = MenuKit.Bone;
        /// Golden: a golden plate with dark letters. Pale: it can be pressed, but is not ready yet. Small: quieter than the others.
        internal bool Golden, Pale, Small;
        /// Other signs that take the colour of the words.
        internal Graphic[] Along;

        float size = 1, wants = 1;
        bool moves;

        internal string Text { set { if (Words.text != value) Words.text = value; } }
        internal string Below { set { if (Under != null && Under.text != value) Under.text = value; } }
        internal Crest Shows { set { if (Sign != null) Sign.sprite = MenuArt.Of(value); } }
        internal void Paint() => DoStateTransition(currentSelectionState, true);
        internal void Allow(bool may) { if (interactable != may) interactable = may; }

        /// How it looks: its worth, a sign on the left, and a smaller line below the words. The main button glows.
        internal MenuButton Dress(Worth worth, Crest sign = Crest.None, string under = null)
        {
            var box = (RectTransform)transform;
            float high = box.sizeDelta.y, wide = box.sizeDelta.x, icon = Mathf.Round(Mathf.Min(high * 0.56f, 46)), left = Mathf.Min(16, high * 0.24f);
            Golden = worth == Worth.Main;
            Small = worth == Worth.Small;
            if (sign != Crest.None && Sign == null) Sign = MenuKit.Box("Sign", transform, new Vector2(0, 0.5f), new Vector2(left, 0), Vector2.one * icon, Color.white, MenuArt.Of(sign));
            bool centred = Words.alignment == TextAnchor.MiddleCenter;
            float from = Sign != null ? left + icon + left * 0.7f : left + 4, to = centred && under == null ? from : left;
            if (centred && Sign == null) from = to = 6;
            var line = Words.rectTransform;
            line.sizeDelta = new Vector2(wide - from - to, high);
            line.anchoredPosition = new Vector2((from - to) / 2, under != null ? high * 0.14f : 0);
            if (under != null)
            {
                int small = Mathf.Max(14, Mathf.RoundToInt(Words.fontSize * 0.56f));
                Under = MenuKit.Label("Under", transform, Vector2.one * 0.5f, new Vector2(line.anchoredPosition.x, -high * 0.225f), new Vector2(line.sizeDelta.x, high * 0.4f), small, Words.alignment, MenuKit.Dim, under);
            }
            if (Golden) MenuGlow.On(this);
            Paint();
            return this;
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (Words == null || Frame == null || targetGraphic == null) return;
            bool off = state == SelectionState.Disabled, down = state == SelectionState.Pressed, lit = !off && !down && state != SelectionState.Normal;
            Color plate, letters, below, rim;
            if (Golden)
            {
                letters = off ? new Color(0.62f, 0.62f, 0.62f) : Pale ? new Color(1, 0.93f, 0.76f) : MenuKit.Ink;
                below = off || Pale ? letters : new Color(0.2f, 0.12f, 0.03f);
                plate = off ? new Color(0.2f, 0.21f, 0.23f) : down ? new Color(0.78f, 0.56f, 0.23f) : Pale ? new Color(0.46f, 0.34f, 0.15f) : lit ? new Color(1, 0.84f, 0.43f) : new Color(1, 0.78f, 0.37f);
                rim = off ? new Color(0.45f, 0.47f, 0.5f) : Pale ? new Color(0.75f, 0.72f, 0.66f) : Color.white;
            }
            else
            {
                letters = off ? new Color(0.48f, 0.5f, 0.53f, 0.8f) : lit || down ? new Color(1, 0.87f, 0.56f) : Usual;
                below = off ? letters : new Color(0.72f, 0.74f, 0.76f);
                plate = off ? new Color(0.09f, 0.1f, 0.12f) : down ? new Color(0.2f, 0.14f, 0.07f) : lit ? new Color(0.44f, 0.31f, 0.13f) : Small ? new Color(0.14f, 0.175f, 0.24f) : new Color(0.2f, 0.26f, 0.37f);
                rim = off ? new Color(0.3f, 0.32f, 0.35f) : lit || down ? Color.white : Small ? new Color(0.6f, 0.58f, 0.55f) : new Color(0.9f, 0.88f, 0.84f);
            }
            Words.color = letters;
            if (Under != null) Under.color = below;
            if (Sign != null) Sign.color = Golden || off || lit || down ? letters : MenuKit.Gold;
            if (Along != null) foreach (var one in Along) one.color = letters;
            targetGraphic.color = plate;
            Frame.color = rim;
            wants = down ? 0.955f : lit ? 1.015f : 1;
            if (instant && !down) return;
            if (!moves && size != wants && isActiveAndEnabled) StartCoroutine(Give());
        }

        /// Only as long as something moves.
        IEnumerator Give()
        {
            moves = true;
            while (Mathf.Abs(size - wants) > 0.0008f)
            {
                size = Mathf.Lerp(size, wants, 1 - Mathf.Exp(-Quick * Mathf.Min(Time.unscaledDeltaTime, 0.05f)));
                transform.localScale = new Vector3(size, size, 1);
                yield return null;
            }
            size = wants;
            transform.localScale = new Vector3(size, size, 1);
            moves = false;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            moves = false;
            size = wants = 1;
            transform.localScale = Vector3.one;
        }

        /// Mouse and keys share one light.
        public override void OnPointerEnter(PointerEventData eventData)
        {
            base.OnPointerEnter(eventData);
            if (interactable && !Controls.Touch) Select();
        }

        /// Where no keys walk through the buttons, none stays lit behind the mouse. A finger leaves none lit at all.
        public override void OnPointerExit(PointerEventData eventData)
        {
            base.OnPointerExit(eventData);
            if (EventSystem.current != null && !EventSystem.current.sendNavigationEvents) Leave();
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (Controls.Touch) Leave();
        }

        void Leave() { var events = EventSystem.current; if (events != null && !events.alreadySelecting && events.currentSelectedGameObject == gameObject) events.SetSelectedGameObject(null); }
    }

    /// The main button breathes in a warm light, and now and then a shine runs over it. It has a canvas of its own, so that nothing else is drawn anew.
    sealed class MenuGlow : MonoBehaviour
    {
        const float Every = 6.5f, Runs = 1.5f;

        Image halo, shine;
        MenuButton button;
        float seed, wide;

        internal static void On(MenuButton button)
        {
            if (button.GetComponentInChildren<MenuGlow>(true) != null) return;
            var part = new GameObject("Glow", typeof(RectTransform), typeof(Canvas));
            var box = (RectTransform)part.transform;
            box.SetParent(button.transform, false);
            box.SetSiblingIndex(1); // over the plate and its frame, below the words
            box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one;
            box.offsetMin = box.offsetMax = Vector2.zero;
            var glow = part.AddComponent<MenuGlow>();
            glow.button = button;
            glow.halo = MenuKit.Sheet("Halo", box, new Color(1, 0.62f, 0.2f), MenuArt.Glow);
            glow.halo.type = Image.Type.Sliced;
            glow.halo.fillCenter = false;
            glow.halo.rectTransform.offsetMin = Vector2.one * -MenuArt.Reach; glow.halo.rectTransform.offsetMax = Vector2.one * MenuArt.Reach;
            var window = new GameObject("Window", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            window.SetParent(box, false);
            window.anchorMin = Vector2.zero; window.anchorMax = Vector2.one;
            window.offsetMin = Vector2.one * 5; window.offsetMax = Vector2.one * -5;
            float high = ((RectTransform)button.transform).sizeDelta.y;
            glow.wide = ((RectTransform)button.transform).sizeDelta.x;
            glow.shine = MenuKit.Box("Shine", window, new Vector2(0, 0.5f), Vector2.zero, new Vector2(high * 1.5f, high), new Color(1, 0.98f, 0.86f, 0.5f), MenuArt.Sheen);
            glow.shine.enabled = false;
        }

        void OnEnable() => seed = Time.unscaledTime - 1.6f;

        void Update()
        {
            float t = Time.unscaledTime - seed, k = (t % Every - Every + Runs) / Runs;
            halo.canvasRenderer.SetAlpha(button.interactable ? 0.62f + 0.28f * Mathf.Sin(t * 1.5f) : 0);
            bool runs = k > 0 && button.interactable;
            if (shine.enabled != runs) shine.enabled = runs;
            if (runs) shine.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-shine.rectTransform.sizeDelta.x, wide, k * k * (3 - 2 * k)), 0);
        }
    }

    /// The parts of a menu come in quietly, one after the other.
    sealed class MenuEntrance : MonoBehaviour
    {
        const float Each = 0.55f, After = 0.075f, Way = 26;

        RectTransform[] parts;
        CanvasGroup[] seen;
        Vector2[] home;
        float time;

        void Start()
        {
            int n = transform.childCount;
            parts = new RectTransform[n]; seen = new CanvasGroup[n]; home = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                parts[i] = (RectTransform)transform.GetChild(i);
                home[i] = parts[i].anchoredPosition;
                seen[i] = parts[i].gameObject.AddComponent<CanvasGroup>();
                seen[i].alpha = 0;
            }
        }

        void Update()
        {
            if (Curtain.Covers) return;
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (int i = 0; i < parts.Length; i++)
            {
                float k = Mathf.Clamp01((time - i * After) / Each);
                k = 1 - (1 - k) * (1 - k) * (1 - k);
                seen[i].alpha = k;
                parts[i].anchoredPosition = home[i] + new Vector2(-Way * (1 - k), 0);
            }
            if (time < parts.Length * After + Each) return;
            foreach (var one in seen) Destroy(one);
            Destroy(this);
        }
    }
}
