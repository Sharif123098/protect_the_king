using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// Out: from the castle to where the king is needed. Home: back to the castle.
    public enum Leg { Out, Home }

    /// The whole game, seen from outside of the world: a new one, the saved one, the way back to the menu. What must outlive a change of scene lies here.
    public static class Game
    {
        public const string World = "World", Menu = "Menu";

        /// Which half of the journey is played now.
        public static Leg Leg { get; internal set; }
        public static bool Homeward => Leg == Leg.Home;

        const string LongKey = "ptk.longnight", SaveKey = "ptk.save";
        /// The long night, which is the usual one, plays every stretch of the road. The short night leaves some out, others in every game.
        public static bool LongNight { get => PlayerPrefs.GetInt(LongKey, 1) == 1; set { PlayerPrefs.SetInt(LongKey, value ? 1 : 0); PlayerPrefs.Save(); } }

        [Serializable]
        sealed class Saved { public int leg, at, score, renown, skip, map, left, places, night; public string saga, errand, castle; }
        const int Map = 2; // the roads have become longer: points of an older game are converted

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Leg = Leg.Out; visiting = false; }

        // ---- For the menu

        public static bool CanContinue => Read() != null;
        /// One line for the button, such as "On the way to the village. Score 340."
        public static string ContinueWords
        {
            get
            {
                var s = Read();
                return s == null ? "" : Where(s) + "   Score " + s.score;
            }
        }
        static string Where(Saved s)
        {
            var parts = (s.errand ?? "").Split(';');
            if (parts.Length < 4) return (Leg)s.leg == Leg.Out ? "On the way to the village" : "On the way home";
            if (parts[1] != "2") return "In the castle, errands done: " + parts[2];
            foreach (var one in Campaign.Errands) if (one.Key == parts[0]) return one.Title + ((Leg)s.leg == Leg.Out ? ", on the way" : ", on the way home");
            return "On the road";
        }
        public static int BestScore => Score.Best;

        /// A new reign: an evening in the castle, where sooner or later somebody brings the first errand.
        public static void Begin()
        {
            visiting = false;
            Realms.Wish = null;
            Realms.Renew();
            Forget();
            Leg = Leg.Out;
            Journey.StartAt(0);
            Purse.SetLost(0);
            Renown.Clear();
            Score.Clear();
            Saga.Fresh();
            Chronicle.Fresh();
            Campaign.Begin();
            Summons.Straight = true;
            Curtain.Load(World, Campaign.Now.Title, Campaign.Now.Reason);
        }

        /// For the test version: straight to a place on the forest road, which is put there for the visit. The saved journey stays as it is, nothing of the visit is saved.
        public static readonly (string name, int at, RealmKind? kind)[] Places =
        {
            ("Castle Blossoms", 85, null), ("Valley of Fire", 215, RealmKind.Fire), ("Mushroom Wood", 350, RealmKind.Mushrooms), ("Crystal Cave", 490, RealmKind.Crystal), ("Blind Fog", 650, RealmKind.BlindFog), ("Black Wood", 793, RealmKind.Blackwood), ("Graveyard", 1034, RealmKind.Graveyard), ("Swamp", 1240, RealmKind.Swamp),
            ("Valley of Giants", 1592, RealmKind.Giants), ("Blossom Valley", 1915, RealmKind.Blossom), ("Dragons", 2264, RealmKind.Dragons), ("World's Edge", 2680, RealmKind.Edge), ("Frozen Pass", 3288, RealmKind.Frozen), ("Sunken Kingdom", 3800, RealmKind.Sunken), ("Cathedral", 5272, RealmKind.Cathedral), ("Silk Wood", 4112, RealmKind.Webs), ("Old Battlefield", 4970, RealmKind.War), ("Lantern Feast", 5512, RealmKind.Lanterns)
        };
        static bool visiting;
        static int visited;
        public static void Visit(int which)
        {
            visiting = true; visited = which; Realms.Wish = Places[which].kind; Summons.Straight = false;
            Leg = Leg.Out;
            Purse.SetLost(0);
            Renown.Clear();
            Score.Clear();
            Saga.Fresh();
            Chronicle.Fresh();
            Campaign.Begin();
            Campaign.Pick("fever"); // the places are counted along the forest road
            Campaign.Settle(Phase.Road);
            Journey.StartAt(Places[which].at, 0);
            Journey.Night = 0;
            Curtain.Load(World, Places[which].name, "A visit, to have a look. Your own journey waits where you left it.");
        }

        /// Goes on from the last resting place.
        public static void Continue()
        {
            visiting = false;
            var s = Read();
            if (s == null) { Begin(); return; }
            Realms.Wish = null;
            Realms.Seed = s.places;
            Leg = (Leg)s.leg;
            Campaign.Read(s.errand, Homeward);
            if (s.map != Map && Campaign.Travels) Journey.StartOlder(s.at); else Journey.StartAt(s.at, Campaign.Travels ? s.skip : -1);
            Journey.Night = s.night;
            Purse.SetLost(s.left);
            Renown.Set(s.renown);
            Score.Set(s.score);
            Saga.Restore(s.saga);
            Chronicle.Read(s.castle);
            Summons.Straight = Campaign.AtCastle && Campaign.Done == 0;
            if (Summons.Straight) Curtain.Load(World, Campaign.Now.Title, Campaign.Now.Reason);
            else if (Campaign.AtCastle) Curtain.Load(World, "The King's Evening", "The fires burn, the gates are shut, and the king walks up and down as he always does when nobody needs him.");
            else Curtain.Load(World, Homeward ? "The Way Home" : Campaign.Now.Title, Homeward ? Campaign.Now.Turning : Campaign.Now.Reason);
        }

        /// The king has slept at home, and life in the castle goes on. Points and renown stay.
        internal static void NextEvening()
        {
            Leg = Leg.Out;
            Journey.StartAt(0);
            Saga.Fresh();
            Campaign.Settle(Phase.Castle);
            Curtain.Load(World, Campaign.Done % 3 == 2 ? "A Week Later" : "The Next Evening", evenings[Campaign.Done % evenings.Length]);
        }

        static readonly string[] evenings =
        {
            "The horses have rested, the wounds are bandaged, and in the kitchen they still tell each other how it was. Each time it is a little more dangerous.",
            "It has rained all day. Now the fog comes up from the forest and lays its hands on the walls.",
            "The king has slept until noon. The queen says that he talked in his sleep, and that he gave orders to a captain.",
            "The smith has worked through the day, and the men have new straps and old jokes. The gate is shut before dark now.",
            "Somebody has scratched a sign into the outer gate during the night. They have planed it off, and nobody talks about it."
        };

        public static void ToMenu() => Curtain.Load(Menu);

        // ---- For the journey

        internal static void Save(int at, int skip, bool home = false)
        {
            if (home) Realms.Renew(); // the next journey finds other places on the road
            if (visiting) return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(new Saved { leg = (int)Leg, at = at, skip = skip, map = Map, places = Realms.Seed, left = Purse.LostMen, night = Journey.Night, score = Score.Points, renown = Renown.Points, saga = Saga.Write(), errand = Campaign.Write(home), castle = Chronicle.Write() }));
            PlayerPrefs.Save();
        }

        internal static void Forget() { if (visiting) return; PlayerPrefs.DeleteKey(SaveKey); PlayerPrefs.Save(); }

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

