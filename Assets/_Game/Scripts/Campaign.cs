using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Where the king may be needed.
    public enum Goal { Village, Abbey, Mine, Fort, Harbour }

    /// The roads that leave the castle. Two of them lead to the village.
    public enum Road { Forest, OldKing, Abbey, Mine, Fort, Harbour }

    /// Castle: nobody travels, the king is at home. Preparing: an errand was accepted, men and carriage get ready. Road: the king is on his way, out or home.
    public enum Phase { Castle, Preparing, Road }

    /// Life between the journeys and what the king is asked to do. The errand is chosen before anybody hears of it, so that the road lies ready.
    public static partial class Campaign
    {
        public static Phase Phase { get; private set; } = Phase.Castle;
        /// The phase has changed. Subscribers leave in OnDisable.
        public static event Action<Phase> Turned;

        public static bool AtCastle => Phase == Phase.Castle;
        public static bool Preparing => Phase == Phase.Preparing;
        /// The king is on his way. Only then do the creatures of the road, finds and adventures live.
        public static bool Travels => Phase == Phase.Road;
        /// The informer is on his way to the commander or speaks to him: nothing else should happen now.
        public static bool Asking { get; internal set; }

        /// The road of the errand, and where it ends.
        public static Road Road { get; private set; }
        public static Goal Goal => GoalOf(Road);
        public static Goal GoalOf(Road road) => road <= Road.OldKing ? Goal.Village : (Goal)((int)road - 1);

        /// How many errands the king has brought to an end in this reign, 0 at the beginning. Everything may grow harder with it.
        public static int Done { get; internal set; }

        /// What the king is asked to do now, or is doing.
        public static Errand Now => Errands[at];
        static int at;
        static readonly List<int> told = new List<int>(); // what has been brought to an end since all were new, in this order

        internal static void Turn(Phase to)
        {
            if (Phase == to) return;
            Phase = to;
            Turned?.Invoke(to);
        }

        /// Another road lies before the king. In the castle everybody counts anew.
        static void Take(Road road)
        {
            Road = road;
            if (RoyalPath.Instance != null && Phase != Phase.Road) RoyalPath.Instance.Use(road);
        }

        /// The first errand of a new reign: the shortest story on the shortest road, there and back.
        const string First = "mine";
        /// The very first errand, and nobody has brought one to an end yet.
        internal static bool Opening => Done == 0 && Now.Key == First;
        internal static void Begin() { Done = 0; told.Clear(); at = System.Array.FindIndex(Errands, e => e.Key == First); Missions.Fresh(); Asking = false; Take(Now.Out); Turn(Phase.Castle); }

        /// It was refused, or it is done: another one by chance. None comes again before most were told, and never twice in a row the same place or the same kind of task.
        internal static void Next()
        {
            int before = at;
            while (true)
            {
                int pick = -1, many = 0;
                for (int i = 0; i < Errands.Length; i++)
                    if (i != before && !told.Contains(i) && GoalOf(Errands[i].Out) != GoalOf(Errands[before].Out) && Errands[i].Rule != Errands[before].Rule && Random.Range(0, ++many) == 0) pick = i;
                if (pick >= 0) { at = pick; break; }
                if (told.Count == 0) { at = (before + 1) % Errands.Length; break; }
                told.RemoveAt(0); // the oldest one is new again
            }
            Take(Now.Out);
        }

        /// Where he is when the next world wakes up. Nobody in this one hears of it.
        internal static void Settle(Phase where) => Phase = where;

        /// The king is home again.
        internal static void Finish() { Done++; told.Remove(at); told.Add(at); Next(); }

        /// The same errand, but now the king goes home.
        internal static void Homeward() { Road = Now.Back; }

        /// He has been there before, and brought it to an end.
        public static bool Knows(string key) { foreach (int i in told) if (Errands[i].Key == key) return true; return false; }

        /// The errand that was brought to an end last, or null.
        internal static string Last => told.Count > 0 ? Errands[told[told.Count - 1]].Key : null;

        // ---- For the saved game and for tests

        /// home: the journey is over, the next world begins in the castle.
        internal static string Write(bool home) => Now.Key + ";" + (int)(home ? Phase.Castle : Phase) + ";" + Done + ";" + string.Join(",", told) + ";" + Missions.Write();

        /// home: he was on the way back.
        internal static void Read(string words, bool home)
        {
            Begin();
            var parts = (words ?? "").Split(';');
            if (parts.Length < 4) { Phase = Phase.Road; if (home) Homeward(); return; } // saved before there were errands
            Pick(parts[0]);
            Phase = parts[1] == "2" ? Phase.Road : Phase.Castle;
            int.TryParse(parts[2], out int done);
            Done = done;
            foreach (string one in parts[3].Split(',')) if (int.TryParse(one, out int i) && i >= 0 && i < Errands.Length) told.Add(i);
            if (parts.Length > 4) Missions.Read(parts[4]); // saved before there were counts: nothing is counted yet
            if (home) Homeward();
        }

        internal static bool Pick(string key)
        {
            for (int i = 0; i < Errands.Length; i++) if (Errands[i].Key == key) { at = i; Take(Now.Out); return true; }
            return false;
        }

        /// How the roads are called, and what one says of them.
        public static string NameOf(Road road) => new[] { "the forest road", "the avenue of the old kings", "the pilgrims' road", "the miners' gorge", "the old war road", "the reed road" }[(int)road];
        public static string WordsOf(Road road) => new[] { "very long, winding, and full of everything that lives in the forest", "very long, overgrown, and forgotten by everybody but the dead", "round by the southern hills, then uphill, quiet, past shrines and graves", "the shortest of all, and at its end narrow and stony", "long and dark, through half the kingdom, past ruined watchposts", "long, down to the swamps, over planks, along the water" }[(int)road];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Fresh() { Phase = Phase.Castle; Turned = null; Road = Road.Forest; Done = at = 0; told.Clear(); Asking = false; }
    }
}
