using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// A golden button with the sign of a film: "watch an ad and you get this". It shows by itself whether an ad is there, coming or missing, and it always answers when it is pressed. Films.Ask does the rest.
    sealed class FilmButton : MonoBehaviour
    {
        static Sprite reel;

        MenuButton button;
        Image sign;
        Text under;
        string words, usual, why;
        Action<bool> done;
        float high;
        bool offers = true;

        /// words: what is on it, for example "WATCH AD - UNLOCK". usual: a smaller line below, or "". why: what the player gets, for the question. done: as in Films.Ask.
        internal static FilmButton Make(Transform parent, Vector2 corner, Vector2 at, Vector2 size, int height, string words, string usual, string why, Action<bool> done)
        {
            var button = MenuKit.Button(words, parent, corner, at, size, height, () => { }, TextAnchor.MiddleCenter);
            button.gameObject.SetActive(false); // OnEnable needs everything below
            var film = button.gameObject.AddComponent<FilmButton>();
            film.button = button;
            film.words = words; film.usual = usual; film.why = why; film.done = done;
            film.high = size.y;
            button.Golden = true;
            button.Words.font = MenuKit.Plain;
            button.Words.fontStyle = FontStyle.Bold;
            if (reel == null) reel = MenuKit.Paint(64, 64, Reel);
            float wide = size.y * 0.62f, left = size.y * 0.2f, room = size.x - wide - left * 3;
            film.sign = MenuKit.Box("Film", button.transform, new Vector2(0, 0.5f), new Vector2(left, 0), new Vector2(wide, wide), MenuKit.Ink, reel);
            button.Words.rectTransform.sizeDelta = new Vector2(room, size.y);
            button.Words.rectTransform.anchoredPosition = new Vector2((wide + left) / 2, 0);
            film.under = MenuKit.Label("Under", button.transform, Vector2.one * 0.5f, new Vector2((wide + left) / 2, -size.y * 0.26f), new Vector2(room, size.y * 0.4f), Mathf.RoundToInt(height * 0.74f), TextAnchor.MiddleCenter, MenuKit.Ink);
            button.Along = new Graphic[] { film.sign, film.under };
            button.onClick.AddListener(film.Press);
            button.gameObject.SetActive(true);
            return film;
        }

        /// Other words, and whether there is something to win at all.
        internal void Set(string words, string usual, bool offers = true)
        {
            this.words = words; this.usual = usual; this.offers = offers;
            Paint();
        }

        void OnEnable() { if (button == null) return; Films.Changed += Paint; Films.Watch(true); Paint(); }
        void OnDisable() { if (button == null) return; Films.Changed -= Paint; Films.Watch(false); }

        void Press() { if (offers && !Films.Asking) Films.Ask(why, done); }

        void Paint()
        {
            if (this == null) return;
            var state = Films.State;
            string note = !offers || state == FilmState.Ready || state == FilmState.Playing ? usual : state == FilmState.None ? (Films.Offline ? "OFFLINE - TRY AGAIN" : "NO AD - TRY AGAIN") : state == FilmState.Failed ? "FAILED - TRY AGAIN" : "LOADING AD...";
            bool two = note.Length > 0;
            button.Text = words;
            button.Words.rectTransform.anchoredPosition = new Vector2(button.Words.rectTransform.anchoredPosition.x, two ? high * 0.13f : 0);
            under.text = note;
            button.Pale = offers && state != FilmState.Ready && state != FilmState.Playing;
            under.fontSize = Mathf.RoundToInt(button.Words.fontSize * (button.Pale ? 0.88f : 0.74f)); // what is wrong has to be seen at once
            under.fontStyle = button.Pale ? FontStyle.Bold : FontStyle.Normal;
            button.Allow(offers);
            button.Paint();
        }

        /// A piece of film: holes along both edges, and a sign in the middle that says "play".
        static float Reel(float x, float y)
        {
            float body = Soft(0.95f - Mathf.Abs(x)) * Soft(0.82f - Mathf.Abs(y)), hole = 0;
            for (int i = 0; i < 4; i++) hole = Mathf.Max(hole, Soft(0.11f - Mathf.Abs(Mathf.Abs(x) - 0.76f)) * Soft(0.11f - Mathf.Abs(y + 0.6f - i * 0.4f)));
            float play = Soft(0.46f - (x + 0.32f) * 0.62f - Mathf.Abs(y)) * Soft(x + 0.32f);
            return body * (1 - hole) * (1 - play);
        }

        static float Soft(float inside) => Mathf.Clamp01(inside * 22 + 0.5f);
    }
}
