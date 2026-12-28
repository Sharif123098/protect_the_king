using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Stands in for a reward film in the Editor and on a computer, so that everything around it can be tried there: five seconds, and a way out that costs the reward.
    sealed class TestFilm : MonoBehaviour
    {
        const float Lasts = 5;

        Action<bool> closed;
        Text left, words;
        RectTransform bar;
        MenuButton close, stay;
        float seen;
        bool asks, over, between;

        /// between: the ad between two missions. It gives nothing and may be closed after a moment.
        internal static void Begin(Transform parent, Action<bool> closed, bool between = false)
        {
            var film = new GameObject("Test Film").AddComponent<TestFilm>();
            film.transform.SetParent(parent, false);
            film.closed = closed;
            film.between = between;
        }

        /// For tests: as if somebody had watched it to the end and closed it, or had closed it before.
        internal static bool Finish(bool whole)
        {
            var film = FindFirstObjectByType<TestFilm>();
            if (film == null || film.closed == null) return false;
            film.over = whole;
            film.asks = true;
            film.Close();
            return true;
        }

        void Start()
        {
            AudioListener.pause = true;
            var middle = Vector2.one * 0.5f;
            MenuKit.Layer("Test Film Screen", 400, transform, out var root);
            MenuKit.Sheet("Back", root.parent, new Color(0.05f, 0.07f, 0.1f, 1)).raycastTarget = true;
            root.SetAsLastSibling();
            MenuKit.Label("Title", root, middle, new Vector2(0, 96), new Vector2(900, 90), 64, TextAnchor.MiddleCenter, MenuKit.Gold, between ? "Test ad" : "Test film", true);
            words = MenuKit.Label("Words", root, middle, new Vector2(0, 24), new Vector2(900, 60), 20, TextAnchor.MiddleCenter, MenuKit.Bone, "", false, true);
            MenuKit.Box("Way", root, middle, new Vector2(0, -44), new Vector2(520, 8), new Color(1, 1, 1, 0.12f));
            bar = MenuKit.Box("Seen", root, middle, new Vector2(0, -44), new Vector2(0, 8), MenuKit.Gold).rectTransform;
            left = MenuKit.Label("Left", root, middle, new Vector2(0, -84), new Vector2(520, 40), 22, TextAnchor.MiddleCenter, MenuKit.Bone);
            close = MenuKit.Button("X  Close", root, Vector2.one, new Vector2(-24, -24), new Vector2(150, 48), 20, Close, TextAnchor.MiddleCenter);
            stay = MenuKit.Button("Watch on", root, middle, new Vector2(0, -150), new Vector2(240, 52), 21, () => Ask(false), TextAnchor.MiddleCenter);
            Ask(false);
        }

        void OnDestroy() => AudioListener.pause = false;

        void Ask(bool now)
        {
            asks = now;
            stay.gameObject.SetActive(now);
            close.gameObject.SetActive(!between || over);
            if (between) { words.text = "Here a real ad would run between two missions."; return; }
            close.Text = now ? "Give it up" : "X  Close";
            words.text = now ? "The film is not over. If you close it now, there is no reward." : over ? "Thank you. The reward is yours." : "Here a real film would run on the phone. It earns nothing and stands only for the test.";
        }

        void Close()
        {
            if (!over && !asks) { Ask(true); return; }
            var tell = closed;
            closed = null;
            Destroy(gameObject);
            tell?.Invoke(over);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && (!between || over)) { Close(); return; }
            if (asks || over) return;
            seen += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            bar.sizeDelta = new Vector2(520 * Mathf.Clamp01(seen / Lasts), 8);
            over = seen >= (between ? 2 : Lasts);
            left.text = over || between ? "" : "Reward in " + Mathf.CeilToInt(Lasts - seen);
            if (over) Ask(false);
        }
    }
}
