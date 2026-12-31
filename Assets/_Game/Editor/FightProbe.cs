using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures how much the men care for a fight: how long until the first acts, and what those do who are near an enemy. Words: fight begin, fight tell.
    static class FightProbe
    {
        static readonly Dictionary<string, float> does = new Dictionary<string, float>();
        static float began = -1, seenAt, actedAt, all, acts, ready, looksAway, strolls, pressed, pressedMen, reacted, reactions, next;
        static int hurts, dead, downs;
        static float harm, least;

        static FightProbe() { Life.Hurt += OnHurt; Life.Fell += who => { if (began >= 0 && who.Who == Who.Guard) downs++; }; }
        static void OnHurt(Life who, float much, Vector3 from) { if (began < 0 || who.Who != Who.Guard) return; hurts++; harm += much; least = Mathf.Min(least, who.Share); }
        static readonly List<Threat> foes = new List<Threat>();
        static readonly Dictionary<Threat, float> seen = new Dictionary<Threat, float>();

        public static string Do(string what)
        {
            if (what == "begin") { does.Clear(); seen.Clear(); foes.Clear(); began = Time.time; seenAt = actedAt = 0; all = acts = ready = looksAway = strolls = pressed = pressedMen = reacted = reactions = 0; hurts = dead = downs = 0; harm = 0; least = 1; return "watching the fight"; }
            string N(float v, string f = "0.0") => v.ToString(f, CultureInfo.InvariantCulture);
            float of = Mathf.Max(0.01f, all) / 100;
            return new StringBuilder("FIGHTCARE ").Append(N(all, "0")).Append(" man-seconds within 22 m of an enemy: fights or shoots ").Append(N(acts / of, "0")).Append("%, ready and facing it ").Append(N(ready / of, "0")).Append("%, looks away ").Append(N(looksAway / of, "0")).Append("%, strolls ").Append(N(strolls / of, "0"))
                .Append("%; from being seen to the first man on it ").Append(N(reacted / Mathf.Max(1, reactions))).Append(" s (").Append(reactions).Append("); while one is at the king ").Append(N(pressedMen / Mathf.Max(0.01f, pressed))).Append(" men on it over ").Append(N(pressed)).Append(" s\n   the men were struck ").Append(hurts).Append(" times for ").Append(N(harm, "0")).Append(", worst ").Append(N(least * 100, "0")).Append("%, struck down ").Append(downs).Append(", they killed ").Append(dead).Append("\n   ")
                .Append(string.Join(", ", does.OrderByDescending(p => p.Value).Take(16).Select(p => p.Key + " " + N(p.Value / of, "0") + "%"))).ToString();
        }

        public static void Frame()
        {
            if (began < 0 || Time.time < next) return;
            const float beat = 0.1f;
            next = Time.time + beat;
            var king = King.Instance;
            for (int i = foes.Count - 1; i >= 0; i--) if (foes[i] == null || !foes[i].Alive) { foes.RemoveAt(i); dead++; }
            foreach (var t in Threat.All)
            {
                if (t.ScaresKing && !t.Hidden && !foes.Contains(t)) foes.Add(t);
                if (!t.ScaresKing || t.Hidden) continue;
                int on = Guard.All.Count(g => g.TestFoe == t);
                if (!seen.TryGetValue(t, out float at)) seen[t] = at = Time.time;
                if (at > 0 && on > 0) { reacted += Time.time - at; reactions++; seen[t] = -1; }
                if (king != null && (king.Rides ? Cart.Gap(t.Position) : (t.Position - king.Position).magnitude) < 2.5f) { pressed += beat; pressedMen += on * beat; }
            }
            foreach (var g in Guard.All)
            {
                var near = Threat.Nearest(g.Position, 22, true);
                if (near == null) continue;
                all += beat;
                does[g.Doing] = (does.TryGetValue(g.Doing, out float d) ? d : 0) + beat;
                if (g.TestFoe != null) { acts += beat; continue; }
                bool faces = Threat.All.Any(t => t.ScaresKing && !t.Hidden && (t.Position - g.Position).sqrMagnitude < 484 && Vector3.Angle(Walker.Flat(t.Position - g.Position), g.transform.forward) < 45);
                if (faces) ready += beat; else if (g.GetComponent<Walker>().Velocity.magnitude > 0.5f) strolls += beat; else looksAway += beat;
            }
        }
    }
}
