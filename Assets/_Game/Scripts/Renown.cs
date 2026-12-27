using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the commander's deeds are worth to his men. More renown means a higher rank, and every rank makes him a little better.
    public static class Renown
    {
        static readonly int[] Steps = { 0, 60, 150, 280, 450, 700, 1000 };
        static readonly string[] Titles = { "Captain", "Trusted Captain", "Night Warden", "Shield of the Crown", "Terror of the Dark", "Champion", "Legend of the Realm" };

        public static int Points { get; private set; }
        public static int Rank { get; private set; }
        /// Deeds in quick succession count more and more, up to three times.
        public static int Streak { get; private set; }
        public static string Title => Titles[Rank];
        /// 0 to 1: how far it is to the next rank.
        public static float ToNext => Rank >= Steps.Length - 1 ? 1 : Mathf.InverseLerp(Steps[Rank], Steps[Rank + 1], Points);
        /// Multiplies the commander's damage, and how fast arrows and shots come back.
        public static float Might => (1 + Rank * 0.06f) * Boons.Arm;
        /// What a deed counts just now: 2 under the blood moon.
        public static int Worth = 1;
        /// points, why
        public static event Action<int, string> Earned;
        public static event Action<int> Rose;

        static float streakUntil;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { Points = Rank = Streak = 0; Worth = 1; streakUntil = 0; Earned = null; Rose = null; }

        internal static void Clear() { Points = Rank = Streak = 0; Worth = 1; streakUntil = 0; }
        /// A saved game goes on.
        internal static void Set(int points)
        {
            Clear();
            Points = points;
            while (Rank < Steps.Length - 1 && Points >= Steps[Rank + 1]) Rank++;
        }

        /// Pays with it; the rank stays. False if there is not enough.
        public static bool Spend(int points) { if (Points < points) return false; Points -= points; return true; }

        /// why: a few words for the screen, such as "Clean shot".
        public static void Earn(int points, string why)
        {
            Streak = Time.time < streakUntil ? Mathf.Min(Streak + 1, 9) : 1;
            streakUntil = Time.time + 9;
            points = Mathf.RoundToInt(points * Worth * Mathf.Min(3, 1 + (Streak - 1) * 0.25f));
            Points += points;
            Score.Win(points, null); // what for already stands in the middle of the screen
            Earned?.Invoke(points, why);
            while (Rank < Steps.Length - 1 && Points >= Steps[Rank + 1]) { Rank++; Rose?.Invoke(Rank); }
        }
    }
}
