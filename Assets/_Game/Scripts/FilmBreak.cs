using System;
using System.Collections;
using UnityEngine;

namespace ProtectTheKing
{
    /// The ad between two missions (an interstitial): nobody asks for it and it gives nothing. It never holds the game up: when there is none, or it does not come at once, the game simply goes on.
    public sealed partial class Films
    {
        /// Google's own id for TESTS. Put the id of one's own AdMob account here before the game goes into a shop.
        public const string BreakUnit = "ca-app-pub-3940256099942544/1033173712";
        const float Comes = 3, Ends = 20; // seconds of the running game: until an ad that does not appear is given up, and one that appeared but never says that it is closed

        static Action after;
        static bool breakThere, breakSeen;
        /// How many have been shown, for tests.
        internal static int Breaks { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewBreaks() { after = null; breakThere = breakSeen = false; Breaks = 0; }

        /// Fetches one while there is time for it.
        public static void PrepareBreak() { if (!breakThere) FetchBreak(One); }

        /// Shows the ad if there is one, and then goes on in any case. done is called exactly once.
        public static void Break(Action done)
        {
            if (after != null) return;
            if (!breakThere) { PrepareBreak(); done(); return; }
            after = done;
            breakThere = breakSeen = false;
            One.StartCoroutine(One.Watchdog());
            ShowBreak(One);
        }

        /// While the ad covers the screen of a phone the game stands still, so only frames that are really drawn count here.
        IEnumerator Watchdog()
        {
            for (float t = 0; after != null && (!Phone || t < (breakSeen ? Ends : Comes)); t += Mathf.Min(Time.unscaledDeltaTime, 0.1f)) yield return null;
            GoOn();
        }

        static void GoOn()
        {
            var then = after;
            after = null;
            then?.Invoke();
        }

        /// From BreakFilms.java.
        void ToldBreak(string words)
        {
            if (words == "ready") breakThere = true;
            else if (words == "shown") { breakSeen = true; Breaks++; }
            else if (words == "closed" || words.StartsWith("failed")) GoOn();
            if (words.StartsWith("none") || words.StartsWith("failed")) { breakThere = false; Debug.Log("PTK no break: " + words); }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaClass breaks;
        static void FetchBreak(Films who)
        {
            try { breaks ??= new AndroidJavaClass("com.protecttheking.ads.BreakFilms"); breaks.CallStatic("prepare", BreakUnit, who.name); }
            catch (Exception e) { who.ToldBreak("none " + e.Message); }
        }
        static void ShowBreak(Films who) { try { breaks.CallStatic("show"); } catch (Exception e) { who.ToldBreak("failed " + e.Message); } }
#else
        static void FetchBreak(Films who) => who.ToldBreak(Fake == "" ? "ready" : "none " + Fake);
        static void ShowBreak(Films who) { who.ToldBreak("shown"); TestFilm.Begin(who.transform, _ => who.ToldBreak("closed"), true); }
#endif
    }
}
