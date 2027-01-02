using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the player owns: coins, potions of every kind, and the goods of the shop, with one of each shelf in use. It is remembered from game to game, whatever becomes of the king.
    /// Coins come from errands that are done (Journey.Win) and from ads that he chooses to watch.
    public static class Purse
    {
        public const int PerFilm = 75, PotionPrice = 25, PotionsPerFilm = 2, MostPay = 25, LeastPay = 10, PerMan = 3; // coins. PerMan: what is taken off for every man who was left behind
        const int MostPotions = 99;
        /// What everybody finds in his belt, the first time that there are potions of all kinds: two to heal, and one of each kind that shows best what potions are good for.
        static readonly int[] first = { 2, 1, 1, 0, 0, 0, 0, 0 };
        const string Key = "ptk.purse";

        /// Coins, potions, or what is worn: something is another now.
        public static event Action Changed;

        static bool read;
        static int coins;
        static readonly int[] stock = new int[Brews.Kinds];
        static readonly HashSet<string> owned = new HashSet<string>();
        static readonly Dictionary<Shelf, Goods> worn = new Dictionary<Shelf, Goods>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { read = false; Changed = null; LostMen = lostThen = 0; }

        public static int Coins { get { Read(); return coins; } }
        /// Healing potions.
        public static int Potions => Stock(Brew.Healing);
        internal static int Stock(Brew brew) { Read(); return stock[(int)brew]; }

        static void Read()
        {
            if (read) return;
            read = true;
            owned.Clear();
            worn.Clear();
            var parts = PlayerPrefs.GetString(Key, "").Split('|'); // coins | healing potions | bought | in use | the other potions, by their names. The last part is missing in older saves
            coins = parts.Length > 1 && int.TryParse(parts[0], out int c) ? Mathf.Max(0, c) : 0;
            System.Array.Copy(first, stock, stock.Length);
            if (parts.Length > 1 && int.TryParse(parts[1], out int p)) stock[0] = Mathf.Clamp(p, 0, MostPotions);
            if (parts.Length > 4)
            {
                for (int i = 1; i < stock.Length; i++) stock[i] = 0;
                foreach (var one in parts[4].Split(','))
                {
                    var pair = one.Split(':');
                    if (pair.Length == 2 && Enum.TryParse(pair[0], out Brew brew) && (int)brew > 0 && (int)brew < stock.Length && int.TryParse(pair[1], out int many)) stock[(int)brew] = Mathf.Clamp(many, 0, MostPotions);
                }
            }
            if (parts.Length < 4) return;
            foreach (var id in parts[2].Split(',')) if (Goods.Find(id) != null) owned.Add(id);
            foreach (var id in parts[3].Split(',')) { var ware = Goods.Find(id); if (ware != null && Owns(ware)) worn[ware.Shelf] = ware; }
        }

        static void Keep()
        {
            var using_ = new List<string>();
            foreach (var ware in worn.Values) using_.Add(ware.Id);
            var brews = new List<string>();
            for (int i = 1; i < stock.Length; i++) brews.Add((Brew)i + ":" + stock[i]);
            PlayerPrefs.SetString(Key, coins + "|" + stock[0] + "|" + string.Join(",", owned) + "|" + string.Join(",", using_) + "|" + string.Join(",", brews));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// Reads anew what is saved, for tests.
        internal static void Again() { read = false; Changed?.Invoke(); }

        // ---- Coins and potions

        internal static void Earn(int many) { Read(); coins += Mathf.Max(0, many); Keep(); }

        static bool Pay(int many)
        {
            Read();
            if (coins < many) return false;
            coins -= many;
            return true;
        }

        internal static bool Full(Brew brew) => Stock(brew) >= MostPotions;

        internal static bool Buy(Brew brew)
        {
            if (Full(brew) || !Pay(PotionPrice)) return false;
            stock[(int)brew]++;
            Keep();
            return true;
        }

        /// From the healer's chest, or for a film.
        internal static void Give(Brew brew, int many) { Read(); stock[(int)brew] = Mathf.Min(MostPotions, stock[(int)brew] + many); Keep(); }

        internal static bool Use(Brew brew)
        {
            if (Stock(brew) <= 0) return false;
            stock[(int)brew]--;
            Keep();
            return true;
        }

        // ---- Goods

        /// The first thing on every shelf is his from the beginning.
        internal static bool Owns(Goods ware) { Read(); return ware.Price == 0 || owned.Contains(ware.Id); }
        internal static Goods Worn(Shelf shelf) { Read(); return worn.TryGetValue(shelf, out var ware) ? ware : Goods.First(shelf); }

        /// Whoever buys something wants to use it at once.
        internal static bool Buy(Goods ware)
        {
            if (Owns(ware) || !Pay(ware.Price)) return false;
            owned.Add(ware.Id);
            worn[ware.Shelf] = ware;
            Keep();
            return true;
        }

        /// Only to look at, for pictures: nothing is bought or saved.
        internal static void Try(Goods ware) { Read(); worn[ware.Shelf] = ware; }

        internal static void Wear(Goods ware)
        {
            if (!Owns(ware) || Worn(ware.Shelf) == ware) return;
            worn[ware.Shelf] = ware;
            Keep();
        }

        // ---- The pay for an errand

        /// So many men were left lying on this errand.
        public static int LostMen { get; private set; }
        static int lostThen; // at the last resting place
        internal static void Lose() => LostMen++;
        internal static void SetLost(int many) => LostMen = lostThen = Mathf.Max(0, many);
        /// A resting place is reached: from here on it counts. And after a defeat it is as it was there.
        internal static void MarkLost() => lostThen = LostMen;
        internal static void ForgetLost() => LostMen = lostThen;
        public static int PayFor(int lost) => Mathf.Max(LeastPay, MostPay - PerMan * lost) + Tribute;
        /// The people like to see a fine carriage and well dressed men.
        public static int Tribute => Worn(Shelf.Paint).Tribute + Worn(Shelf.Coats).Tribute;
    }
}
