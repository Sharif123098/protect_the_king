using System;
using System.Reflection;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Does the king sleep through a part of the road? In a long night he must not, on no errand, neither there nor back.
    static class SleepProbe
    {
        const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static;
        static bool? was;

        internal static string Do(string what)
        {
            if (was == null) { was = Game.LongNight; UnityEditor.EditorApplication.playModeStateChanged += Restore; }
            if (what == "back") { Game.LongNight = was.Value; return "night as before, long: " + was; }
            if (what == "all") return All();
            // long or short: now he is as sleepy as he can be, behind the first resting place.
            Game.LongNight = what == "long";
            int stage = Journey.StageOf(RoyalPath.Instance.Count);
            typeof(Journey).GetField("skip", Hidden).SetValue(null, 1);
            typeof(Journey).GetField("restedAt", Hidden).SetValue(null, -99f);
            return what + " night, sleepy behind point " + stage + ", king at " + King.Instance.PathIndex;
        }

        /// The player's own choice comes back when the test ends.
        static void Restore(UnityEditor.PlayModeStateChange how)
        {
            if (how != UnityEditor.PlayModeStateChange.ExitingPlayMode) return;
            UnityEditor.EditorApplication.playModeStateChanged -= Restore;
            Game.LongNight = was.Value;
            was = null;
        }

        static string All()
        {
            var doze = typeof(Journey).GetMethod("Doze", Hidden, null, Type.EmptyTypes, null);
            string words = "";
            foreach (var errand in Campaign.Errands)
                foreach (bool home in new[] { false, true })
                {
                    Campaign.Pick(errand.Key);
                    Campaign.Settle(Phase.Road);
                    if (home) Campaign.Homeward();
                    RoyalPath.Instance.Use(Campaign.Road);
                    words += "\n" + errand.Key + (home ? " back" : " there") + " " + Campaign.Road + " " + RoyalPath.Instance.Count + " points";
                    foreach (bool all in new[] { true, false }) { Game.LongNight = all; words += (all ? ", long: " : ", short: ") + doze.Invoke(null, null); }
                }
            Game.LongNight = was.Value;
            return words;
        }
    }
}
