using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The loading screen between all scenes. It closes, loads the next scene behind itself, stays until that scene runs evenly, and opens again.
    /// The bar tells the truth: most of it is the loading, the last part is the waking up of the new scene.
    public sealed class Curtain : MonoBehaviour
    {
        const float Closing = 0.35f, Opening = 0.8f, Least = 1.5f, Longest = 5, Loaded = 0.82f, Wide = 420, Reading = 6; // seconds, share of the bar, width of the bar, seconds
        const int Even = 8; // so many pictures without a hitch, then the new scene is awake

        static readonly string[] advice =
        {
            "Your men follow your eyes. Look at the danger, and they will too.",
            "Sneak up on a sleeping beast, and it never wakes.",
            "A light in the fog may be a friend. It may be hungry, too.",
            "Raise your shield at the right moment, and the enemy stands open.",
            "The king is safest in his carriage. You are safest near your men.",
            "Run out of arrows? Wait a little. Your quiver fills again.",
            "Not every path beside the road is a trap. Some hide gold.",
            "Help a fallen guard up. He will not forget it.",
            "Where no torch burns, nobody sees what is coming. Place your torchbearers well.",
            "The axemen push the carriage free. You can lend them a hand.",
        };

        static Curtain closed;

        /// It covers the screen: nothing below it should react to keys.
        public static bool Covers { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Covers = false; closed = null; }

        /// Closes, loads a scene by its name behind itself, and opens again when that scene stands. Ignored while another scene is on its way.
        public static void Load(string scene, string title = null, string words = null)
        {
            if (closed != null) return;
            closed = new GameObject("Curtain").AddComponent<Curtain>();
            DontDestroyOnLoad(closed.gameObject);
            Covers = true;
            closed.Build(title ?? "Protect the King", words ?? "The night is long, and the forest does not sleep.");
            closed.StartCoroutine(closed.Change(scene));
        }

        CanvasGroup veil;
        GraphicRaycaster catches;
        RectTransform bar;
        Text hint;
        Sprite shine;
        float shown, goal, nextHint;
        int told;

        IEnumerator Change(string scene)
        {
            while (veil.alpha < 1) { veil.alpha += Step / Closing; yield return null; }
            yield return null; // the picture is there before the work begins
            float covered = Time.unscaledTime;
            var hurry = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.High;
            var loading = Begin(scene);
            if (loading == null) Debug.LogError("There is no scene " + scene);
            else
            {
                loading.allowSceneActivation = false;
                while (loading.progress < 0.9f) { goal = loading.progress / 0.9f * Loaded; yield return null; }
                goal = Loaded;
                while (shown < Loaded - 0.02f) yield return null;
                // Whoever left from a pause must not take it along.
                Time.timeScale = 1;
                AudioListener.pause = false;
                loading.allowSceneActivation = true;
                while (!loading.isDone) yield return null;
                float woke = Time.unscaledTime;
                for (int even = 0; even < Even && Time.unscaledTime < woke + Longest;)
                {
                    even = Time.unscaledDeltaTime < 0.12f ? even + 1 : 0;
                    goal = Mathf.Max(goal, Loaded + (1 - Loaded) * even / Even);
                    yield return null;
                }
            }
            Application.backgroundLoadingPriority = hurry;
            goal = 1;
            while (shown < 1 || Time.unscaledTime < covered + Least) yield return null;
            Covers = false;
            closed = null;
            catches.enabled = false;
            while (veil.alpha > 0) { veil.alpha -= Step / Opening; yield return null; }
            Destroy(gameObject);
        }

        /// Seconds since the last picture, but a hitch does not make the curtain jump.
        static float Step => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        static AsyncOperation Begin(string scene)
        {
#if UNITY_EDITOR
            // Also works for scenes that are not in the build list.
            string path = "Assets/_Game/Scenes/" + scene + ".unity";
            return System.IO.File.Exists(path) ? UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(path, new LoadSceneParameters(LoadSceneMode.Single)) : null;
#else
            return Application.CanStreamedLevelBeLoaded(scene) ? SceneManager.LoadSceneAsync(scene) : null;
#endif
        }

        void Update()
        {
            if (shown < goal)
            {
                shown = Mathf.MoveTowards(shown, goal, Step * (0.5f + 3 * (goal - shown)));
                bar.sizeDelta = new Vector2(Wide * shown, 3);
            }
            if (Time.unscaledTime < nextHint) return;
            nextHint = Time.unscaledTime + Reading;
            told = (told + Random.Range(1, advice.Length)) % advice.Length; // never the same twice in a row
            hint.text = advice[told];
        }

        void OnDestroy()
        {
            MenuKit.Drop(shine);
            if (closed != this) return;
            closed = null;
            Covers = false;
        }

        void Build(string title, string words)
        {
            var canvas = MenuKit.Layer("Screen", 100, transform, out var root);
            veil = canvas.gameObject.AddComponent<CanvasGroup>();
            veil.alpha = 0;
            catches = canvas.GetComponent<GraphicRaycaster>();
            var dark = MenuKit.Sheet("Dark", canvas.transform, MenuKit.Black);
            dark.transform.SetAsFirstSibling();
            dark.raycastTarget = true; // nothing below can be touched
            Vector2 middle = Vector2.one * 0.5f;
            shine = MenuKit.Paint(64, 64, (x, y) => { float k = Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y)); return k * k; });
            MenuKit.Box("Shine", root, middle, new Vector2(0, 90), new Vector2(1100, 460), new Color(0.75f, 0.42f, 0.16f, 0.1f), shine);
            MenuKit.Label("Title", root, middle, new Vector2(0, 110), new Vector2(1100, 80), 58, TextAnchor.MiddleCenter, MenuKit.Bone, title, true);
            MenuKit.Label("Story", root, middle, new Vector2(0, 0), new Vector2(760, 90), 22, TextAnchor.MiddleCenter, MenuKit.Dim, words, true, true);
            var left = new Vector2(0, 0.5f);
            MenuKit.Box("Line", root, middle, new Vector2(0, -130), new Vector2(Wide, 3), new Color(1, 1, 1, 0.1f));
            bar = MenuKit.Box("Bar", root, middle, new Vector2(-Wide / 2, -130), new Vector2(0, 3), MenuKit.Gold).rectTransform;
            bar.pivot = left;
            hint = MenuKit.Label("Advice", root, middle, new Vector2(0, -180), new Vector2(1100, 40), 17, TextAnchor.MiddleCenter, new Color(0.5f, 0.52f, 0.54f));
            told = Random.Range(0, advice.Length);
        }
    }
}

