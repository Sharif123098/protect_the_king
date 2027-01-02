using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What the men say: one line at a time at the lower edge of the screen, with the name of who speaks. Keeps the rhythm for all: small talk is rare, a warning comes at once.
    public sealed class Speech : MonoBehaviour
    {
        const float Hearing = 45, Memory = 60; // metres, seconds until the same words may be heard again
        const int Recent = 24, Waiting = 4;

        static readonly Color Bone = new Color(0.93f, 0.91f, 0.85f);

        struct Later { public Guard who; public string words; public float at, urgency; }

        static Speech instance;
        static readonly string[] heard = new string[Recent];
        static readonly float[] heardAt = new float[Recent];
        static int next;

        /// How many lines were spoken so far, and when the last one was.
        public static int Lines { get; private set; }
        public static float LastAt { get; private set; } = -99;
        public static Guard Speaker { get; private set; }
        public static string Last { get; private set; }

        readonly Later[] waiting = new Later[Waiting];
        Canvas canvas;
        CanvasGroup fade;
        Text text;
        float shownAt = -99, hideAt = -99, quietUntil, urgent;

        /// One line of a guard. urgency: 0 small talk, 0.5 something he should know, 1 a cry that cannot wait. False if there was no room for it just now.
        public static bool Say(Guard who, string words, float urgency = 0.3f)
        {
            if (string.IsNullOrEmpty(words) || !Ready()) return false;
            return instance.Take(who, words, urgency);
        }

        /// A line of somebody who is no guard, such as the king, the queen or a villager. Story lines use urgency 0.9.
        public static bool Say(string name, Vector3 place, string words, float urgency = 0.3f)
        {
            if (string.IsNullOrEmpty(words) || !Ready()) return false;
            return instance.Take(null, words, urgency, name, place);
        }

        /// Would small talk be heard now, or is it better to keep quiet?
        public static bool Quiet => instance == null || Time.time >= instance.quietUntil;

        /// An answer that comes after some seconds, if nothing more important happens.
        public static void Then(Guard who, string words, float after, float urgency = 0.4f)
        {
            if (!Ready()) return;
            for (int i = 0; i < Waiting; i++)
            {
                if (instance.waiting[i].words != null) continue;
                instance.waiting[i] = new Later { who = who, words = words, at = Time.time + after, urgency = urgency };
                instance.enabled = true;
                return;
            }
        }

        /// Builds the line on the screen, so that it does not have to be done in the middle of a fight.
        public static bool Ready()
        {
            if (instance != null) return true;
            if (!Application.isPlaying) return false;
            instance = new GameObject("Speech").AddComponent<Speech>();
            for (int i = 0; i < Recent; i++) heard[i] = null;
            LastAt = -99;
            Speaker = null;
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { instance = null; Lines = next = 0; LastAt = -99; Speaker = null; }

        void Awake()
        {
            canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 21; // above the dark of the end: the last cry is still read
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            text = new GameObject("Line").AddComponent<Text>();
            text.raycastTarget = false;
            var box = text.rectTransform;
            box.SetParent(transform, false);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0);
            box.anchoredPosition = new Vector2(0, 98);
            box.sizeDelta = new Vector2(570, 64);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 23;
            text.alignment = TextAnchor.LowerCenter;
            text.color = Bone;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            var edge = text.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0, 0, 0, 0.85f);
            edge.effectDistance = new Vector2(1.3f, -1.3f);
            fade = text.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            canvas.enabled = enabled = false;
        }

        void OnDestroy() { if (instance == this) instance = null; }

        bool Take(Guard who, string words, float urgency, string name = null, Vector3 place = default)
        {
            if (Story.Plays) return false; // now the king has the word
            float now = Time.time;
            bool known = who != null || name != null;
            if (who != null) { name = who.Title; place = who.Position; }
            if (urgency < 0.5f ? now < quietUntil || now < hideAt : now < hideAt && (urgency < urgent || now < shownAt + (urgency > 0.8f ? 0.7f : 1.6f))) return false;
            var eye = Ambushes.Eye;
            Vector3 way = known && eye != null ? place - eye.position : Vector3.zero;
            if (way.sqrMagnitude > Hearing * Hearing) return false;
            for (int i = 0; i < Recent; i++) if (heard[i] == words && now < heardAt[i] + (urgency > 0.8f ? 12 : Memory)) return false;
            heard[next] = words;
            heardAt[next] = now;
            next = (next + 1) % Recent;

            // Who cannot be seen is heard from his side.
            string line = words;
            if (known)
            {
                line = "<color=#EBB85C>" + name + ":</color> " + words;
                if (eye != null)
                {
                    float side = Vector3.SignedAngle(Walker.Flat(eye.forward), Walker.Flat(way), Vector3.up);
                    if (side < -48) line = "<color=#EBB85C>\u2039</color> " + line; else if (side > 48) line += " <color=#EBB85C>\u203A</color>";
                }
            }
            text.text = line;
            text.fontSize = urgency > 0.8f ? 27 : 23;
            shownAt = now;
            hideAt = now + 1.7f + words.Length * 0.055f;
            quietUntil = hideAt + Random.Range(5f, 13f);
            urgent = urgency;
            LastAt = now;
            if (known) Figure.SpeaksAt(place, 0.6f + words.Length * 0.055f);
            Speaker = who;
            Last = words;
            if (known) Sounds.Play(who != null && urgency > 0.8f ? Noise.ManShout : Noise.ManTalk, place + Vector3.up * 1.6f, urgency > 0.8f ? 1.3f : 0.55f);
            Lines++;
            canvas.enabled = enabled = true;
            return true;
        }

        void Update()
        {
            float now = Time.time;
            if (Story.Plays) hideAt = Mathf.Min(hideAt, now + 0.2f);
            bool more = false;
            for (int i = 0; i < Waiting; i++)
            {
                if (waiting[i].words == null) continue;
                if (now < waiting[i].at) { more = true; continue; }
                var one = waiting[i];
                waiting[i].words = null;
                if (one.who != null && one.who.isActiveAndEnabled && one.who.Life != null && one.who.Life.Standing && (!Guard.Alarmed || one.urgency > 0.5f)) Take(one.who, one.words, one.urgency < 0.5f && now >= hideAt - 0.3f ? 0.5f : one.urgency);
            }
            float alpha = Mathf.Clamp01(Mathf.Min((now - shownAt) / 0.12f, (hideAt - now) / 0.45f));
            if (fade.alpha != alpha) fade.alpha = alpha;
            // Below the cards of a choice and the words under them; on the big screen beside the soldiers' panel.
            var place = Choice.Open ? new Vector2(0, 34) : new Vector2(Controls.Touch ? 0 : 122, 98);
            if (text.rectTransform.anchoredPosition != place) text.rectTransform.anchoredPosition = place;
            if (now <= hideAt) return;
            canvas.enabled = false;
            if (!more) enabled = false;
        }
    }
}
