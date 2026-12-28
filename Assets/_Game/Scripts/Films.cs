using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// Unasked: nobody wanted one yet. Coming: it is being fetched. None: there is none now, because there is no internet or because nobody has one to show. Failed: there was one, but it could not be played.
    public enum FilmState { Unasked, Coming, Ready, Playing, None, Failed }

    /// The short films (ads) that a player may watch for a reward. The game talks to nobody else about them, and mostly it only needs Ask.
    /// On Android they come from Google (Plugins/Android/RewardFilms.java, put into the APK by Editor/PhoneFilms.cs), in the Editor and on a computer a stand-in takes their place.
    public sealed partial class Films : MonoBehaviour
    {
        /// Google's own ids for TESTS. They show test films and earn nothing. Before the game goes into a shop, put the ids of one's own AdMob account here, both of them, and nowhere else.
        /// Never watch real films in one's own game: that closes the account. The PhoneFilms builder reads AppId from here.
        public const string AppId = "ca-app-pub-3940256099942544~3347511713", RewardUnit = "ca-app-pub-3940256099942544/5224354917";

        const float Patience = 25, First = 5, Longest = 120, Stuck = 15; // seconds: until a film that does not come is given up, the pauses between two tries, and until one that does not begin or end is given up

        public static FilmState State { get; private set; }
        public static bool Ready => State == FilmState.Ready;
        /// There is none, and the reason is the internet.
        public static bool Offline => State == FilmState.None && (Application.internetReachability == NetworkReachability.NotReachable || Trouble.StartsWith("none offline"));
        /// State is another one now.
        public static event Action Changed;
        /// Why there was none, for the log and for tests.
        public static string Trouble { get; private set; } = "";
        /// For tests on a computer: "" as usual, or why there is none: "offline", "empty", "failed", "slow".
        internal static string Fake = "";

        static Films one;
        static Action<bool> asked;
        static float askedAt, retryAt, shownFor;
        static int tries, watchers;
        static bool online, begun;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { State = FilmState.Unasked; Changed = null; asked = null; one = null; Trouble = ""; Fake = ""; tries = watchers = 0; }

        static Films One
        {
            get
            {
                if (one != null) return one;
                one = new GameObject("Reward Films").AddComponent<Films>();
                DontDestroyOnLoad(one.gameObject);
                return one;
            }
        }

        // ---- Asking for a reward

        /// The question or the film is on the screen (also still in the frame in which it goes, so that its last key means nothing to others).
        public static bool Asking => FilmDesk.Open;

        /// The player wants a reward and will watch a film for it. why: what he gets, for example "Unlock: Archer".
        /// Plays a film at once if there is one, and otherwise waits with him, says why there is none and lets him try again: all on a screen of its own, by mouse, key and finger, also while time stands still.
        /// done is called exactly once: true only after the whole film, false if he gave up. The game does not stand still by itself meanwhile: whoever asks sees to that.
        public static void Ask(string why, Action<bool> done)
        {
            if (Asking) { done(false); return; }
            FilmDesk.Begin(One.transform, why, done);
        }

        /// Fetches a film, so that it is there when the player wants one. Costs nothing if there is one, or if one is coming.
        public static void Prepare() { tries = 0; Fetch(One); }

        /// Somebody shows the player whether there is a film (FilmButton). As long as anybody does, it is tried again and again, with longer and longer pauses.
        internal static void Watch(bool on)
        {
            watchers = Mathf.Max(0, watchers + (on ? 1 : -1));
            if (on && State == FilmState.Unasked) Prepare();
        }

        static void Fetch(Films who)
        {
            if (State == FilmState.Coming || State == FilmState.Playing || State == FilmState.Ready && !Phone) return;
            askedAt = Time.realtimeSinceStartup;
            online = Application.internetReachability != NetworkReachability.NotReachable;
            if (State != FilmState.Ready) Now(FilmState.Coming); // a film that lay about for too long is fetched anew
            Fetch();
        }

        /// Shows the film that is ready. rewarded is called once when it is over: true only if the player has really earned the reward.
        /// If no film can be shown, State becomes None or Failed, and rewarded hears false. Better use Ask, which speaks with the player.
        public static void Show(Action<bool> rewarded)
        {
            if (!Ready) { Prepare(); rewarded(false); return; }
            asked = rewarded;
            shownFor = 0;
            begun = false;
            Now(FilmState.Playing);
            Begin();
        }

        static void Now(FilmState state)
        {
            if (State == state) return;
            State = state;
            Changed?.Invoke();
        }

        static void End(bool earned, FilmState then)
        {
            var who = asked;
            asked = null;
            Now(then);
            who?.Invoke(earned);
        }

        static void Give(string trouble, FilmState then)
        {
            Trouble = trouble;
            Debug.Log("PTK no film: " + trouble);
            retryAt = Time.realtimeSinceStartup + Mathf.Min(First * (1 << Mathf.Min(tries++, 6)), Longest);
            End(false, then);
        }

        void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (State == FilmState.Coming) { if (now > askedAt + Patience) Give("none, it did not come", FilmState.None); }
            else if (State == FilmState.Playing)
            {
                // While a film runs on the phone the game stands still, so this only counts when the game is to be seen instead of the film.
                if (!Phone) return;
                shownFor += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
                if (shownFor > (begun ? Stuck * 2 : Stuck)) Give("failed, nothing was shown", FilmState.Failed);
            }
            else if ((State == FilmState.None || State == FilmState.Failed) && (watchers > 0 || Asking))
            {
                bool net = Application.internetReachability != NetworkReachability.NotReachable, back = net && !online;
                online = net;
                if (back) tries = 0;
                if (back || now > retryAt) Fetch(this);
            }
        }

        /// From RewardFilms.java.
        void Told(string words)
        {
            if (words == "ready") { tries = 0; if (State != FilmState.Playing) Now(FilmState.Ready); }
            else if (words == "shown") { begun = true; shownFor = 0; }
            else if (words.StartsWith("closed")) { askedAt = Time.realtimeSinceStartup; End(words == "closed yes", FilmState.Coming); } // the next one is being fetched already
            else if (words.StartsWith("failed")) Give(words, FilmState.Failed);
            else if (words.StartsWith("none") && State != FilmState.Playing) Give(words, FilmState.None);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const bool Phone = true;
        static AndroidJavaClass java;

        static void Fetch()
        {
            try
            {
                java ??= new AndroidJavaClass("com.protecttheking.ads.RewardFilms");
                java.CallStatic("begin", RewardUnit, one.name);
            }
            catch (Exception e) { one.Told("none " + e.Message); }
        }

        static void Begin() { try { java.CallStatic("show"); } catch (Exception e) { one.Told("failed " + e.Message); } }
#else
        const bool Phone = false;
        static void Fetch() { one.StopCoroutine(nameof(Soon)); if (Fake != "slow") one.StartCoroutine(nameof(Soon)); }
        System.Collections.IEnumerator Soon() { yield return new WaitForSecondsRealtime(0.8f); Found(); } // also while the game stands still
        void Found() { if (State == FilmState.Coming) Told(Fake == "" || Fake == "failed" ? "ready" : "none " + Fake); }

        static void Begin()
        {
            if (Fake == "failed") { one.Told("failed test"); return; }
            TestFilm.Begin(one.transform, earned => { one.Told(earned ? "closed yes" : "closed no"); Fetch(); });
        }
#endif
    }
}
