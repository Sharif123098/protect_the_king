using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What two people are to each other.
    public enum Bond { None, Friend, Rival, Sweetheart, Family, Master }

    /// Who the people of the castle are: names, and what they are to each other. The lines are in TownTalk.cs, the day itself in TownDay.cs.
    public static class Folk
    {
        static readonly Dictionary<string, string> names = new Dictionary<string, string>
        {
            { "Steward", "Aldous" }, { "Smith", "Osric" }, { "Smith's boy", "Tam" }, { "Groom", "Hob" }, { "Stable hand", "Wat" }, { "Stablemaster", "Godwin" }, { "Stable boy", "Pip" },
            { "Porter", "Bram" }, { "Mason", "Conrad" }, { "Wall mason", "Ruprecht" }, { "Mason's wife", "Hilda" }, { "Gatekeeper", "Egbert" }, { "Carter", "Till" }, { "Dyer", "Marthe" },
            { "Lady-in-waiting", "Isolde" }, { "Falconer", "Rafe" }, { "Maid", "Anni" }, { "Old servant", "Barnaby" }, { "Washerwoman", "Greta" }, { "Rope maker", "Seth" }, { "Cook", "Agnes" },
            { "Woodcutter", "Jorick" }, { "Chancellor", "Severin" }, { "Countess", "Adela" }, { "Hen wife", "Trude" }, { "Priest", "Father Anselm" }, { "Baker", "Oswin" }, { "Kitchen maid", "Lina" },
            { "Scullion", "Finn" }, { "Laundress", "Berta" }, { "Lamplighter", "Corvin" }
        };

        // Who, with whom, and what the first is to the second. Master: the first teaches the second.
        static readonly (string one, string other, Bond bond)[] ties =
        {
            ("Smith", "Smith's boy", Bond.Master), ("Stablemaster", "Stable boy", Bond.Master), ("Cook", "Scullion", Bond.Master), ("Countess", "Lady-in-waiting", Bond.Master),
            ("Groom", "Stable hand", Bond.Friend), ("Gatekeeper", "Carter", Bond.Friend), ("Porter", "Rope maker", Bond.Friend), ("Maid", "Kitchen maid", Bond.Friend),
            ("Washerwoman", "Mason's wife", Bond.Friend), ("Woodcutter", "Baker", Bond.Friend), ("Priest", "Old servant", Bond.Friend), ("Groom", "Smith", Bond.Friend), ("Steward", "Chancellor", Bond.Friend),
            ("Baker", "Cook", Bond.Rival), ("Mason", "Wall mason", Bond.Rival), ("Dyer", "Laundress", Bond.Rival), ("Hen wife", "Falconer", Bond.Rival), ("Old servant", "Steward", Bond.Rival),
            ("Carter", "Stablemaster", Bond.Rival), ("Chancellor", "Countess", Bond.Rival),
            ("Woodcutter", "Kitchen maid", Bond.Sweetheart), ("Falconer", "Lady-in-waiting", Bond.Sweetheart), ("Porter", "Maid", Bond.Sweetheart), ("Lamplighter", "Laundress", Bond.Sweetheart),
            ("Mason", "Mason's wife", Bond.Family), ("Mason's wife", "Jost", Bond.Family), ("Washerwoman", "Lisbeth", Bond.Family), ("Hen wife", "Wendel", Bond.Family), ("Baker", "Scullion", Bond.Family)
        };
        static readonly int[] met = new int[ties.Length];

        /// His own name, or null.
        public static string Name(string title) => names.TryGetValue(title, out string name) ? name : null;

        /// What they are to each other, whoever is asked first.
        public static Bond Tie(string one, string other)
        {
            foreach (var tie in ties) if (tie.one == one && tie.other == other || tie.one == other && tie.other == one) return tie.bond;
            return Bond.None;
        }

        internal static int Count => ties.Length;
        /// Somebody who means something to him, or null. from: with which tie the search begins, so that it is not always the same one.
        internal static string With(string title, int from, out Bond bond, out int tie)
        {
            for (int i = 0; i < ties.Length; i++)
            {
                tie = (from + i) % ties.Length;
                bond = ties[tie].bond;
                if (ties[tie].one == title) return ties[tie].other;
                if (ties[tie].other == title && bond != Bond.Master) return ties[tie].one;
            }
            bond = Bond.None;
            tie = -1;
            return null;
        }
        internal static bool First(int tie, string title) => ties[tie].one == title;
        /// How often these two have met so far: their story goes on from there.
        internal static int Meets(int tie) => met[tie]++;
        internal static string Pair(int tie) => ties[tie].one + "|" + ties[tie].other;
    }
}
