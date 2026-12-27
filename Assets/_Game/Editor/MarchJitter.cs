using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Finds what looks unnatural in how the men walk: darting from side to side, sliding, standing in each other, and straying from the place the player gave them.
    public static class MarchJitter
    {
        sealed class Track { public Vector3 was, flow, aimed; public float flippedAt, seconds, busy, off, most, slide, run, faced; public int flips, spins, side; public float before; public readonly Dictionary<string, float> does = new Dictionary<string, float>(); public readonly StringBuilder told = new StringBuilder(); }

        static readonly Dictionary<Guard, Track> tracks = new Dictionary<Guard, Track>();
        static float began, pairs, within, inCart, nextLine;
        static readonly Dictionary<string, int> why = new Dictionary<string, int>();
        static int frames;
        static readonly Dictionary<string, float> inside = new Dictionary<string, float>();

        static readonly ArmyPlan.Place[] oneOfEach =
        {
            new ArmyPlan.Place(Duty.Shield, -2, 1.1f), new ArmyPlan.Place(Duty.Outer, -6.5f, 5), new ArmyPlan.Place(Duty.Torch, -1.3f, 10.2f), new ArmyPlan.Place(Duty.Scout, 2, 22), new ArmyPlan.Place(Duty.Banner, 0.4f, 8.6f),
            new ArmyPlan.Place(Duty.Archer, -1.6f, -7), new ArmyPlan.Place(Duty.Gunner, 2.4f, -6), new ArmyPlan.Place(Duty.Axeman, -2.4f, -2.2f), new ArmyPlan.Place(Duty.Rider, -4, 15), new ArmyPlan.Place(Duty.Crossbow, 2.3f, 4),
            new ArmyPlan.Place(Duty.Halberd, 0.8f, -5), new ArmyPlan.Place(Duty.Hound, 5, 8), new ArmyPlan.Place(Duty.Monk, 2.2f, 0.6f), new ArmyPlan.Place(Duty.Drummer, -2.2f, 4.6f), new ArmyPlan.Place(Duty.Alchemist, 3, -9)
        };

        public static void Begin() { tracks.Clear(); began = Time.time; pairs = within = inCart = 0; frames = 0; why.Clear(); inside.Clear(); nextLine = 0; }

        /// Puts the men of tonight to other places, only in memory: far (up to 90 m), or near.
        public static string Place(string how)
        {
            var men = ArmyPlan.Now;
            if (how == "kinds") // one man of each kind; from the next "leg" on
            {
                for (int i = 0; i < men.Length && i < oneOfEach.Length; i++) men[i] = oneOfEach[i];
                return "one of each of " + Mathf.Min(men.Length, oneOfEach.Length);
            }
            if (how == "halt" || how == "go") { King.Instance.Halt(how == "halt"); return "the king: " + how; }

            if (how == "habits") return "HABITS " + Guard.Habits;
            if (how == "noise") { Guard.Suspect(King.Instance.Position + Quaternion.Euler(0, 60, 0) * King.Instance.Heading * 17); return "a noise ahead on the right"; }
            for (int i = 0; i < men.Length; i++)
            {
                float hand = i % 2 == 0 ? -1 : 1;
                if (how == "far") { men[i].ahead = i < 5 ? 50 + i * 9 : i < 9 ? -30 - (i - 5) * 14 : i % 3 == 0 ? 10 : -8; men[i].right = i < 3 ? 0 : i % 4 == 3 ? hand * 20 : hand * 3; }
                else if (how == "behind") { men[i].ahead = 9 + i * 1.5f; men[i].right = hand * 1.5f; }
            }
            return "placed " + how + ": " + string.Join(" ", men.Select(m => m.duty + " " + m.right + "," + m.ahead));
        }

        public static void Frame()
        {
            var king = King.Instance;
            float dt = Time.deltaTime;
            if (king == null || began <= 0 || dt < 0.0005f || dt > 0.2f) return;
            frames++;
            Vector3 way = king.Heading, right = new Vector3(way.z, 0, -way.x);
            bool line = Time.time >= nextLine;
            if (line) nextLine = Time.time + 0.8f;
            foreach (var g in Guard.All)
            {
                if (!tracks.TryGetValue(g, out var t)) { tracks[g] = new Track { was = g.Position, aimed = g.transform.forward }; continue; }
                Vector3 speed = Walker.Flat(g.Position - t.was) / dt;
                t.was = g.Position;
                if (line) { Vector3 o = g.Position - king.Position; t.told.Append(" | ").Append(N(Time.time - began)).Append(": ").Append(N(Vector3.Dot(o, right))).Append(',').Append(N(Vector3.Dot(o, way))).Append(' ').Append(g.TestWay).Append(' ').Append(g.Doing.Length > 6 ? g.Doing.Substring(0, 6) : g.Doing); }
                if (speed.sqrMagnitude > 200) continue;
                t.flow = Vector3.Lerp(t.flow, speed, 1 - Mathf.Exp(-9 * dt));
                t.seconds += dt;
                t.does[g.Doing] = (t.does.TryGetValue(g.Doing, out float did) ? did : 0) + dt;
                if (Vector3.Dot(g.Position - g.Post, way) > -0.7f) t.before += dt;
                float aside = Vector3.Dot(t.flow, right);
                int side = aside > 0.55f ? 1 : aside < -0.55f ? -1 : 0;
                if (side != 0) { if (t.side != 0 && side != t.side && Time.time < t.flippedAt + 1.6f) { t.flips++; string key = g.Doing + " / " + g.TestWay + " / " + (Mathf.Abs(Vector3.Dot(g.PushedNow, right)) > 0.4f ? "pushed" : "walks") + (king.Velocity.magnitude < 0.5f ? " / king stands" : ""); why[key] = why.TryGetValue(key, out int n) ? n + 1 : 1; } if (side != t.side) t.side = side; t.flippedAt = Time.time; }
                float turn = Vector3.Angle(t.aimed, g.transform.forward) / dt;
                t.aimed = g.transform.forward;
                if (turn > 260) t.spins++;
                if (t.flow.magnitude > 0.7f) { t.run += dt; if (Vector3.Angle(t.flow, g.transform.forward) > 60 && !Guard.Alarmed) t.slide += dt; }
                if (!g.SentAway) { float off = Walker.Flat(g.Post - g.Position).magnitude; t.off += off * dt; t.busy += dt; t.most = Mathf.Max(t.most, off); }
                if (Cart.Instance != null && king.Rides) { Vector3 at = Cart.Instance.transform.InverseTransformPoint(g.Position); if (Mathf.Abs(at.x) < CartBody.Side - 0.1f && at.z > CartBody.Tail + 0.1f && at.z < CartBody.Nose) inCart += dt; }
                foreach (var o in Guard.All) if (o.Number > g.Number) { float d = Walker.Flat(o.Position - g.Position).sqrMagnitude; if (d < 0.36f) { within += dt; string two = g.Title + "+" + o.Title + " " + g.Doing + "/" + o.Doing + " " + g.TestWay + "/" + o.TestWay; inside[two] = (inside.TryGetValue(two, out float was) ? was : 0) + dt; } }
            }
        }

        static string N(float v, string f = "0.0") => v.ToString(f, CultureInfo.InvariantCulture);

        public static string Tell()
        {
            if (tracks.Count == 0) return "JITTER nothing yet";
            var words = new StringBuilder("JITTER in " + N(Time.time - began, "0") + " s:\n");
            float flips = 0, seconds = 0, home = 0, off = 0, slide = 0, run = 0;
            foreach (var (g, t) in tracks.Where(p => p.Key != null).OrderBy(p => p.Key.Number).Select(p => (p.Key, p.Value)))
            {
                flips += t.flips; seconds += t.seconds; home += t.busy; off += t.off; slide += t.slide; run += t.run;
                Vector2 place = ArmyPlan.Home(g.Number);
                words.Append("  ").Append(g.Title).Append(' ').Append(g.Duty).Append(" home ").Append(N(place.x)).Append(',').Append(N(place.y)).Append(": ").Append(t.flips).Append(" darts, ").Append(t.spins).Append(" spins, slides ").Append(N(100 * t.slide / Mathf.Max(0.1f, t.run), "0")).Append("%, off post mean ").Append(N(t.off / Mathf.Max(0.1f, t.busy))).Append(" most ").Append(N(t.most)).Append(" m, not behind it ").Append(N(100 * t.before / Mathf.Max(0.1f, t.seconds), "0")).Append("%, ").Append(string.Join(", ", t.does.OrderByDescending(d => d.Value).Take(9).Select(d => d.Key + " " + N(d.Value, "0")))).Append('\n');
            }
            float minutes = Mathf.Max(0.01f, seconds / 60);
            return words.Append("  ALL: ").Append(N(flips / minutes)).Append(" darts a man and minute, slides ").Append(N(100 * slide / Mathf.Max(0.1f, run))).Append("%, off post ").Append(N(off / Mathf.Max(0.1f, home))).Append(" m, men within men ").Append(N(within)).Append(" s, in the carriage ").Append(N(inCart)).Append(" s\n  INSIDE ").Append(string.Join("; ", inside.OrderByDescending(p => p.Value).Take(8).Select(p => N(p.Value) + " s " + p.Key))).Append("\n  WHY ").Append(string.Join("; ", why.OrderByDescending(w => w.Value).Take(14).Select(w => w.Value + "x " + w.Key))).Append(string.Concat(tracks.Where(p => p.Key != null).OrderByDescending(p => p.Value.flips).Take(2).Select(p => "\n  WORST " + p.Key.Title + p.Value.told))).ToString();
        }
    }
}
