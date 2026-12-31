using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures how the men take a fight: how long until the first acts, who stays with the king, how many go for one enemy, and what those do who are near one. Words: fight begin, fight tell. For whole rows of fights see FightSeries.
    static class FightProbe
    {
        const float Beat = 0.1f, AtKing = 6; // metres from the wall of the carriage: so near he is with the king

        static readonly Dictionary<string, float> does = new Dictionary<string, float>();
        static readonly Dictionary<string, float> idleBy = new Dictionary<string, float>();
        static float began = -1, all, acts, ready, covers, idles, pressed, pressedMen, reacted, next;
        static float fought, home, crowd, moods, sides, ways, busy, blind, stray;
        /// What a man does with his hands or on the ground is work, wherever he looks.
        static readonly HashSet<string> handsFull = new HashSet<string> { "Thrown down", "Badly hurt", "Drinking", "Praying", "Drumming", "Mixing fire", "Loading", "Binding wounds" };
        static int reactions, hurts, dead, downs, leastHome, mostOn;
        static float harm, least;

        static FightProbe() { Life.Hurt += OnHurt; Life.Fell += who => { if (began >= 0 && who.Who == Who.Guard) downs++; }; }
        static void OnHurt(Life who, float much, Vector3 from) { if (began < 0 || who.Who != Who.Guard) return; hurts++; harm += much; least = Mathf.Min(least, who.Share); }
        static readonly List<Threat> foes = new List<Threat>();
        static readonly Dictionary<Threat, float> seen = new Dictionary<Threat, float>();
        static readonly HashSet<string> atOnce = new HashSet<string>();

        /// The numbers of the last fight, for the averages of a row. In the order of Names.
        internal static readonly string[] Names = { "first man on it s", "at the king least", "at the king mean", "sides held of 4", "on one enemy most", "on one enemy mean", "kinds of reaction", "at one moment", "fights %", "ready %", "covers %", "idle %", "of it: on his way %", "hands full %", "has not seen it %", "stands turned away %", "struck", "harm", "men down" };
        internal static float[] Numbers()
        {
            float of = Mathf.Max(0.01f, all) / 100, time = Mathf.Max(0.01f, fought);
            return new[] { reacted / Mathf.Max(1, reactions), leastHome, home / time, sides / time, mostOn, crowd / time, does.Count(p => p.Value > 0.5f), moods / time, acts / of, ready / of, covers / of, idles / of, ways / of, busy / of, blind / of, stray / of, hurts, harm, downs };
        }

        internal static float Fought => fought;

        static string N(float v, string f = "0.0") => v.ToString(f, CultureInfo.InvariantCulture);

        internal static void Begin()
        {
            does.Clear(); idleBy.Clear(); seen.Clear(); foes.Clear();
            began = Time.time;
            ways = busy = blind = stray = all = acts = ready = covers = idles = pressed = pressedMen = reacted = fought = home = crowd = moods = sides = harm = 0;
            reactions = hurts = dead = downs = mostOn = 0;
            leastHome = 99; least = 1;
        }

        public static string Do(string what)
        {
            if (what == "begin") { Begin(); return "watching the fight"; }
            if (what.StartsWith("series")) return FightSeries.Start(what);
            var numbers = Numbers();
            return "FIGHTCARE " + string.Join(", ", Names.Select((n, i) => n + " " + N(numbers[i]))) + "\n   " + N(fought) + " s of fighting, " + N(all, "0") + " man-seconds within 22 m; while one is at the king " + N(pressedMen / Mathf.Max(0.01f, pressed)) + " men on it over " + N(pressed) + " s; worst man " + N(least * 100, "0") + "%, they killed " + dead + "\n   " + Doings(18);
        }

        internal static string Doings(int most) => "idle while " + string.Join(", ", idleBy.OrderByDescending(p => p.Value).Take(9).Select(p => p.Key + " " + N(p.Value, "0.0") + " s")) + " | " + string.Join(", ", does.OrderByDescending(p => p.Value).Take(most).Select(p => p.Key + " " + N(p.Value / Mathf.Max(0.01f, all) * 100, "0") + "%"));

        /// Every frame of a test. A word for the log, or null.
        public static string Frame()
        {
            string told = FightSeries.Frame();
            if (began < 0 || Time.time < next) return told;
            next = Time.time + Beat;
            var king = King.Instance;
            for (int i = foes.Count - 1; i >= 0; i--) if (foes[i] == null || !foes[i].Alive) { foes.RemoveAt(i); dead++; }
            int busiest = 0, awake = 0;
            foreach (var t in Threat.All)
            {
                if (!t.ScaresKing || t.Hidden) continue;
                awake++;
                if (!foes.Contains(t)) foes.Add(t);
                int on = Guard.All.Count(g => g.TestFoe == t), about = Guard.All.Count(g => g.TestFoe == t || g.TestMinds == t);
                busiest = Mathf.Max(busiest, about);
                if (!seen.TryGetValue(t, out float at)) seen[t] = at = Time.time;
                if (at > 0 && on > 0) { reacted += Time.time - at; reactions++; seen[t] = -1; }
                if (king != null && (king.Rides ? Cart.Gap(t.Position) : (t.Position - king.Position).magnitude) < 2.5f) { pressed += Beat; pressedMen += on * Beat; }
            }
            if (awake == 0 || king == null) return told;
            fought += Beat;
            mostOn = Mathf.Max(mostOn, busiest);
            crowd += busiest * Beat;
            int with = 0, held = 0;
            atOnce.Clear();
            foreach (var g in Guard.All)
            {
                Vector3 off = Walker.Flat(g.Position - king.Position);
                float gap = king.Rides ? Cart.Gap(g.Position) : off.magnitude;
                if (gap < AtKing) with++;
                if (gap < AtKing + 3) held |= 1 << Mathf.RoundToInt(Mathf.Repeat(Vector3.SignedAngle(king.Heading, off, Vector3.up), 360) / 90) % 4;
                var near = Threat.Nearest(g.Position, 22, true);
                if (near == null) continue;
                all += Beat;
                does[g.Doing] = (does.TryGetValue(g.Doing, out float d) ? d : 0) + Beat;
                atOnce.Add(g.Doing);
                if (g.TestFoe != null) { acts += Beat; continue; }
                // Weapon up and eyes on it, or weapon up and his back to the king: both are at work. Whoever does neither is idle.
                bool faces = Threat.All.Any(t => t.ScaresKing && !t.Hidden && (t.Position - g.Position).sqrMagnitude < 484 && Vector3.Angle(Walker.Flat(t.Position - g.Position), g.transform.forward) < 45), outward = Vector3.Angle(off, g.transform.forward) < 75;
                if (g.TestTense && faces) ready += Beat; else if (g.TestTense && outward) covers += Beat; else
                {
                    idles += Beat;
                    // Only the last two are men who look as if it were nothing to them.
                    string why = handsFull.Contains(g.Doing) ? "busy" : !g.TestTense ? "blind" : g.GetComponent<Walker>().Velocity.sqrMagnitude > 1.44f ? "on his way" : "turned away";
                    if (why == "busy") busy += Beat; else if (why == "blind") blind += Beat; else if (why == "on his way") ways += Beat; else stray += Beat;
                    string who = why + ": " + g.Duty + " " + g.Doing + (gap < AtKing ? "" : gap < 15 ? " further out" : " far out");
                    idleBy[who] = (idleBy.TryGetValue(who, out float n) ? n : 0) + Beat;
                }
            }
            // In the first two seconds nobody can be where he wants to be.
            if (fought > 2) leastHome = Mathf.Min(leastHome, with);
            home += with * Beat;
            for (int i = 0; i < 4; i++) if ((held & 1 << i) != 0) sides += Beat;
            moods += atOnce.Count * Beat;
            return told;
        }
    }
}
