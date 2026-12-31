using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the player owns: coins, healing potions, and the goods of the shop, with one of each shelf in use. It is remembered from game to game, whatever becomes of the king.
    /// Coins come from errands that are done (Journey.Win) and from ads that he chooses to watch.
    public static class Purse
    {
        public const int PerFilm = 50, PotionPrice = 25, MostPay = 25, LeastPay = 10, PerMan = 3; // coins. PerMan: what is taken off for every man who was left behind
        const int FirstPotions = 2, MostPotions = 99;
        const string Key = "ptk.purse";

        /// Coins, potions, or what is worn: something is another now.
        public static event Action Changed;

        static bool read;
        static int coins, potions;
        static readonly HashSet<string> owned = new HashSet<string>();
        static readonly Dictionary<Shelf, Goods> worn = new Dictionary<Shelf, Goods>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { read = false; Changed = null; LostMen = lostThen = 0; }

        public static int Coins { get { Read(); return coins; } }
        public static int Potions { get { Read(); return potions; } }

        static void Read()
        {
            if (read) return;
            read = true;
            owned.Clear();
            worn.Clear();
            var parts = PlayerPrefs.GetString(Key, "").Split('|'); // coins | potions | bought | in use
            coins = parts.Length > 1 && int.TryParse(parts[0], out int c) ? Mathf.Max(0, c) : 0;
            potions = parts.Length > 1 && int.TryParse(parts[1], out int p) ? Mathf.Clamp(p, 0, MostPotions) : FirstPotions;
            if (parts.Length < 4) return;
            foreach (var id in parts[2].Split(',')) if (Goods.Find(id) != null) owned.Add(id);
            foreach (var id in parts[3].Split(',')) { var ware = Goods.Find(id); if (ware != null && Owns(ware)) worn[ware.Shelf] = ware; }
        }

        static void Keep()
        {
            var using_ = new List<string>();
            foreach (var ware in worn.Values) using_.Add(ware.Id);
            PlayerPrefs.SetString(Key, coins + "|" + potions + "|" + string.Join(",", owned) + "|" + string.Join(",", using_));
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

        internal static bool BuyPotion()
        {
            if (Potions >= MostPotions || !Pay(PotionPrice)) return false;
            potions++;
            Keep();
            return true;
        }

        /// From the healer's chest.
        internal static void GivePotion() { Read(); potions = Mathf.Min(MostPotions, potions + 1); Keep(); }

        internal static bool DrinkPotion()
        {
            if (Potions <= 0) return false;
            potions--;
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
