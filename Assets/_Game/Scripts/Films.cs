using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// Unasked: nobody wanted one yet. Coming: it is being fetched. None: there is none now, most often because there is no internet.
    public enum FilmState { Unasked, Coming, Ready, Playing, None }

    /// The short films (ads) that a player may watch for a reward. The game talks to nobody else about them.
    /// On Android they come from Google (Plugins/Android/RewardFilms.java, put into the APK by Editor/PhoneFilms.cs), in the Editor and on a computer a stand-in takes their place.
    public sealed class Films : MonoBehaviour
    {
        /// Google's own ids for TESTS. They show test films and earn nothing. Before the game goes into a shop, put the ids of one's own AdMob account here, both of them, and nowhere else.
        /// Never watch real films in one's own game: that closes the account. The PhoneFilms builder reads AppId from here.
        public const string AppId = "ca-app-pub-3940256099942544~3347511713", RewardUnit = "ca-app-pub-3940256099942544/5224354917";

        const float Patience = 30; // seconds until a film that does not come is given up

        public static FilmState State { get; private set; }
        public static bool Ready => State == FilmState.Ready;
        /// State is another one now.
        public static event Action Changed;
        /// Why there was none, for the log and for tests.
        public static string Trouble { get; private set; } = "";
        /// For tests on a computer: as if there were no internet.
        internal static bool Missing;

        static Films one;
        static Action<bool> asked;
        static float askedAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { State = FilmState.Unasked; Changed = null; asked = null; one = null; Trouble = ""; Missing = false; }

        /// Fetches a film, so that it is there when the player wants one. Costs nothing if there is one, or if one is coming.
        public static void Prepare()
        {
            if (State == FilmState.Coming || State == FilmState.Playing || State == FilmState.Ready && !Phone) return;
            if (one == null)
            {
                one = new GameObject("Reward Films").AddComponent<Films>();
                DontDestroyOnLoad(one.gameObject);
            }
            if (State != FilmState.Ready) Now(FilmState.Coming); // a film that lay about for too long is fetched anew
            askedAt = Time.realtimeSinceStartup;
            Fetch();
        }

        /// Shows the film that is ready. rewarded is called once when it is over: true only if the player has really earned the reward.
        /// If no film can be shown, State becomes None, and rewarded hears false.
        public static void Show(Action<bool> rewarded)
        {
            if (!Ready) { Prepare(); rewarded(false); return; }
            asked = rewarded;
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

        void Update()
        {
            if (State != FilmState.Coming || Time.realtimeSinceStartup < askedAt + Patience) return;
            Trouble = "it did not come";
            Now(FilmState.None);
        }

        /// From RewardFilms.java.
        void Told(string words)
        {
            if (words == "ready") { if (State != FilmState.Playing) Now(FilmState.Ready); }
            else if (words.StartsWith("closed")) End(words == "closed yes", FilmState.Coming); // the next one is being fetched already
            else if (words.StartsWith("none"))
            {
                Trouble = words;
                Debug.Log("PTK no film: " + words);
                End(false, FilmState.None);
            }
            askedAt = Time.realtimeSinceStartup;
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

        static void Begin() { try { java.CallStatic("show"); } catch (Exception e) { one.Told("none " + e.Message); } }
#else
        const bool Phone = false;
        static void Fetch() => one.Invoke(nameof(Found), Missing ? 1.5f : 0.8f);
        void Found() => Told(Missing ? "none test" : "ready");

        static void Begin()
        {
            if (Missing) { one.Told("none test"); return; }
            TestFilm.Begin(one.transform, earned => { one.Told(earned ? "closed yes" : "closed no"); Fetch(); });
        }
#endif
    }
}
