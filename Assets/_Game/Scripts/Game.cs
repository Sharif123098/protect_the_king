using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// Out: from the castle to the village, with the medicine. Home: from the village back to the castle.
    public enum Leg { Out, Home }

    /// The whole game, seen from outside of the world: a new one, the saved one, the way back to the menu. What must outlive a change of scene lies here.
    public static class Game
    {
        public const string World = "World", Menu = "Menu";

        /// Which half of the journey is played now.
        public static Leg Leg { get; internal set; }
        public static bool Homeward => Leg == Leg.Home;

        const string LongKey = "ptk.long", SaveKey = "ptk.save";
        /// The long night plays every stretch of the road, about two and a half hours. The short night leaves some out, others in every game: about an hour and a quarter.
        public static bool LongNight { get => PlayerPrefs.GetInt(LongKey, 0) == 1; set { PlayerPrefs.SetInt(LongKey, value ? 1 : 0); PlayerPrefs.Save(); } }

        [Serializable]
        sealed class Saved { public int leg, at, score, renown, skip; public string saga; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() => Leg = Leg.Out;

        // ---- For the menu

        public static bool CanContinue => Read() != null;
        /// One line for the button, such as "On the way to the village. Score 340."
        public static string ContinueWords
        {
            get
            {
                var s = Read();
                return s == null ? "" : ((Leg)s.leg == Leg.Out ? "On the way to the village" : "On the way home") + "   Score " + s.score;
            }
        }
        public static int BestScore => Score.Best;

        /// Sets out from the castle.
        public static void Begin()
        {
            Forget();
            Leg = Leg.Out;
            Journey.StartAt(0);
            Renown.Clear();
            Score.Clear();
            Saga.Fresh();
            Curtain.Load(World, "The Grey Fever", "In the village at the end of the forest road a girl is dying. Her mother once saved the king's life. Tonight he brings the medicine himself.");
        }

        /// Goes on from the last resting place.
        public static void Continue()
        {
            var s = Read();
            if (s == null) { Begin(); return; }
            Leg = (Leg)s.leg;
            Journey.StartAt(s.at, s.skip);
            Renown.Set(s.renown);
            Score.Set(s.score);
            Saga.Restore(s.saga);
            Curtain.Load(World, Homeward ? "The Way Home" : "The Grey Fever", Homeward ? "The girl lives. Now the king has to get home before those who hate him close the road." : "The medicine must reach the village before dawn.");
        }

        public static void ToMenu() => Curtain.Load(Menu);

        // ---- For the journey

        internal static void Save(int at, int skip)
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new Saved { leg = (int)Leg, at = at, skip = skip, score = Score.Points, renown = Renown.Points, saga = Saga.Write() }));
            PlayerPrefs.Save();
        }

        internal static void Forget() { PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save(); }

        static Saved Read()
        {
            string words = PlayerPrefs.GetString(SaveKey, "");
            if (words.Length == 0) return null;
            try { return JsonUtility.FromJson<Saved>(words); } catch (ArgumentException) { return null; }
        }
    }

    /// What the player has achieved in this game. Unlike renown it is never spent.
    public static class Score
    {
        const string BestKey = "ptk.bestscore";
        public static int Points { get; private set; }
        public static int Best => PlayerPrefs.GetInt(BestKey, 0);
        /// points now, points won, why
        public static event Action<int, int, string> Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Points = 0; Changed = null; }

        internal static void Clear() => Set(0);
        internal static void Set(int points) { Points = points; Changed?.Invoke(Points, 0, null); }

        public static void Win(int points, string why)
        {
            Points += points;
            if (Points > Best) PlayerPrefs.SetInt(BestKey, Points);
            Changed?.Invoke(Points, points, why);
        }
    }
}

