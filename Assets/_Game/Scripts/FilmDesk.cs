using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Speaks with the player who wants to watch a film for a reward: waits with him, says why there is none, and asks again when he has closed one too early. See Films.Ask.
    sealed class FilmDesk : MonoBehaviour
    {
        enum Step { Waits, Gone, Here, Shows, Early }

        static FilmDesk one;
        static int leftAt = -1;
        internal static bool Open => one != null || Time.frameCount == leftAt;

        string why;
        Action<bool> done;
        Step step;
        int since; // the frame in which this step began: the key that led to it does not count again
        float waits;
        GameObject sheet;
        Text title, words;
        MenuButton yes, no;
        CursorLockMode lockedBefore;
        bool seenBefore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { one = null; leftAt = -1; }

        internal static void Begin(Transform parent, string why, Action<bool> done)
        {
            one = new GameObject("Film Desk").AddComponent<FilmDesk>();
            one.transform.SetParent(parent, false);
            one.why = why;
            one.done = done;
            one.Build();
            Films.Changed += one.OnFilms;
            one.Play();
        }

        void OnDestroy()
        {
            Films.Changed -= OnFilms;
            if (one == this) one = null;
        }

        void Build()
        {
            lockedBefore = Cursor.lockState;
            seenBefore = Cursor.visible;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (EventSystem.current == null || !EventSystem.current.isActiveAndEnabled) MenuKit.Events(transform);
            var middle = Vector2.one * 0.5f;
            Vector2 top = new Vector2(0.5f, 1), low = new Vector2(0.5f, 0);
            MenuKit.Layer("Film Desk Screen", 390, transform, out var root);
            var dark = MenuKit.Sheet("Dark", root.parent, new Color(0, 0, 0, 0.62f));
            dark.raycastTarget = true; // nothing behind it can be touched
            sheet = dark.gameObject;
            var card = MenuKit.Box("Card", dark.transform, middle, Vector2.zero, new Vector2(660, 344), new Color(0.045f, 0.056f, 0.075f, 1)).transform;
            MenuKit.Box("Line", card, top, Vector2.zero, new Vector2(660, 4), MenuKit.Gold);
            MenuKit.Label("Why", card, top, new Vector2(0, -20), new Vector2(620, 30), 21, TextAnchor.MiddleCenter, MenuKit.Gold, why).fontStyle = FontStyle.Bold;
            title = MenuKit.Label("Title", card, top, new Vector2(0, -58), new Vector2(630, 50), 35, TextAnchor.MiddleCenter, Color.white, "", true);
            words = MenuKit.Label("Words", card, top, new Vector2(0, -122), new Vector2(590, 100), 21, TextAnchor.UpperCenter, new Color(0.88f, 0.89f, 0.9f), "", false, true);
            yes = MenuKit.Button("Yes", card, low, new Vector2(-152, 24), new Vector2(288, 76), 26, Yes, TextAnchor.MiddleCenter);
            yes.Golden = true;
            no = MenuKit.Button("No", card, low, new Vector2(152, 24), new Vector2(288, 76), 26, () => Leave(false), TextAnchor.MiddleCenter);
        }

        void Say(Step now, string head, string text, string first, string second)
        {
            step = now;
            since = Time.frameCount;
            sheet.SetActive(now != Step.Shows);
            title.text = head;
            words.text = text;
            yes.gameObject.SetActive(first != null);
            if (first != null) { yes.Text = first; yes.Paint(); }
            no.Text = second ?? "Close";
            no.GetComponent<RectTransform>().anchoredPosition = new Vector2(first != null ? 152 : 0, 24);
        }

        void Play()
        {
            if (Films.Ready)
            {
                Say(Step.Shows, "", "", null, null);
                Films.Show(Over);
                return;
            }
            waits = 0;
            Films.Prepare();
            Say(Step.Waits, "Loading the ad", "It starts by itself as soon as it is here.", null, "Close");
        }

        void Over(bool earned)
        {
            if (earned) { Leave(true); return; }
            if (Films.State == FilmState.None || Films.State == FilmState.Failed) Missing();
            else Say(Step.Early, "Not watched to the end", "The ad was closed too early, so there is no reward yet. Nothing is lost: you can watch it again.", "Watch again", "Close");
        }

        void Missing() => Say(Step.Gone, "No ad available right now", (Films.State == FilmState.Failed ? "The ad could not be played." : Films.Offline ? "You seem to be offline. Please check your internet connection." : "Nobody has an ad to show at this moment. That happens, a little later there is one again.") + "\nIt is tried again by itself, too.", "Try again", "Close");

        void OnFilms()
        {
            if (step == Step.Waits)
            {
                if (Films.Ready) Play();
                else if (Films.State == FilmState.None || Films.State == FilmState.Failed) Missing();
            }
            // He has read that there is none, so the film does not jump at him.
            else if (step == Step.Gone && Films.Ready) Say(Step.Here, "The ad is here", "It takes about half a minute. Watch it to the end for your reward.", "Watch now", "Close");
        }

        void Yes() { if (step != Step.Shows && step != Step.Waits) Play(); }

        /// The only way out: hands over the answer, once.
        void Leave(bool earned)
        {
            var tell = done;
            done = null;
            one = null;
            leftAt = Time.frameCount;
            Films.Changed -= OnFilms;
            Cursor.lockState = lockedBefore;
            Cursor.visible = seenBefore;
            Destroy(gameObject);
            tell?.Invoke(earned);
        }

        void Update()
        {
            if (step == Step.Shows) return;
            if (step == Step.Waits)
            {
                waits += Time.unscaledDeltaTime;
                title.text = "Loading the ad" + "...".Substring(0, (int)(waits * 2.5f) % 4);
                if (waits > 8) words.text = "This takes longer than usual. You can wait, or close this and try it later.";
            }
            if (Time.frameCount == since) return;
            if (Input.GetKeyDown(KeyCode.Escape)) Leave(false);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Yes();
        }
    }
}
