using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Measures how the escort marches: who is where and how fast, how many are before, beside and behind the carriage, and how far from their homes.
    /// The first call begins to measure; every further one tells what was found since the last.
    public static class MarchProbe
    {
        const float Every = 0.5f;

        sealed class Track { public Vector3 was; public float speed, right, ahead, slowest = 99, fastest; public int count, near; public readonly HashSet<int> speeds = new HashSet<int>(); }

        static readonly Dictionary<Guard, Track> tracks = new Dictionary<Guard, Track>();
        static float next, sampledAt, speedSpread, wide, loose, off;
        static int samples, moving;
        static readonly int[] places = new int[3], homes = new int[3], with = new int[3];
        static bool runs;

        public static string Do()
        {
            if (!EditorApplication.isPlaying || King.Instance == null) return "MARCH no play";
            string words = Tell();
            if (!runs) { EditorApplication.update += Frame; runs = true; }
            Forget();
            return words;
        }

        static void Forget()
        {
            foreach (var one in tracks.Values) { one.right = one.ahead = one.fastest = 0; one.slowest = 99; one.count = one.near = 0; one.speeds.Clear(); }
            samples = moving = 0;
            speedSpread = wide = loose = off = 0;
            System.Array.Clear(places, 0, 3); System.Array.Clear(homes, 0, 3); System.Array.Clear(with, 0, 3);
        }

        static void Frame()
        {
            if (!EditorApplication.isPlaying) { EditorApplication.update -= Frame; runs = false; tracks.Clear(); Forget(); sampledAt = next = 0; return; }
            if (King.Instance == null || Time.time < next && next < Time.time + 5) return;
            next = Time.time + Every;
            Sample();
        }

        static Vector2 Place(Vector3 at, Vector3 from, Vector3 way) => new Vector2(Vector3.Dot(at - from, new Vector3(way.z, 0, -way.x)), Vector3.Dot(at - from, way));
        /// 0 before the horses, 1 beside, 2 behind the carriage.
        static int End(float ahead) => ahead > ArmyPlan.CartNose - 0.5f ? 0 : ahead < ArmyPlan.CartTail + 0.6f ? 2 : 1;

        static void Sample()
        {
            var king = King.Instance;
            float passed = Time.time - sampledAt;
            sampledAt = Time.time;
            bool fits = passed > 0.05f && passed < 3;
            var speeds = new List<float>();
            samples++;
            loose += Guard.Looseness;
            var player = GameObject.FindWithTag("Player");
            foreach (var g in Guard.All)
            {
                if (!tracks.TryGetValue(g, out var track)) tracks[g] = track = new Track { was = g.Position };
                track.speed = fits ? Walker.Flat(g.Position - track.was).magnitude / passed : 0;
                track.was = g.Position;
                Vector2 at = Place(g.Position, king.Position, king.Heading), home = ArmyPlan.Home(g.Number);
                track.right += at.x; track.ahead += at.y; track.count++;
                if ((at - home).sqrMagnitude < 16) track.near++;
                off += (at - home).magnitude;
                wide += at.magnitude;
                places[End(at.y)]++;
                homes[End(home.y)]++;
                if (fits && king.State == KingState.Walking)
                {
                    speeds.Add(track.speed);
                    track.speeds.Add(Mathf.RoundToInt(track.speed / 0.2f));
                    track.slowest = Mathf.Min(track.slowest, track.speed);
                    track.fastest = Mathf.Max(track.fastest, track.speed);
                }
                if (player != null && Goes(g)) { float ahead = Place(g.Position, player.transform.position, Walker.Flat(player.transform.forward).normalized).y; with[ahead > 1 ? 0 : ahead < -1 ? 2 : 1]++; }
            }
            if (speeds.Count < 2) return;
            float mean = speeds.Average();
            speedSpread += Mathf.Sqrt(speeds.Sum(s => (s - mean) * (s - mean)) / speeds.Count);
            moving++;
        }

        static bool Goes(Guard g) => g.Doing == "With you" || g.Doing == "Guarding you" || g.Doing == "Lighting your way" || g.Doing == "Going before you" || g.Doing == "Following";

        static string N(float value, string form = "0.0") => value.ToString(form, CultureInfo.InvariantCulture);
        static string Each(int[] of) { float all = Mathf.Max(1, of.Sum()); return N(100 * of[0] / all, "0") + "/" + N(100 * of[1] / all, "0") + "/" + N(100 * of[2] / all, "0") + "%"; }

        static string Tell()
        {
            var king = King.Instance;
            var words = new StringBuilder("MARCH " + Guard.Marching + ", looseness " + N(Guard.Looseness, "0.00") + ", pace x" + N(Guard.MarchPace, "0.00") + ", king " + N(king.Velocity.magnitude) + " m/s, " + king.State + ", fog " + N(FogWeather.VisibleDistance, "0") + " m\n");
            var now = new int[3];
            var speeds = new HashSet<int>();
            float spread = 0;
            foreach (var g in Guard.All)
            {
                tracks.TryGetValue(g, out var track);
                Vector2 at = Place(g.Position, king.Position, king.Heading), home = ArmyPlan.Home(g.Number);
                now[End(at.y)]++;
                spread += at.magnitude;
                float speed = track != null ? track.speed : 0;
                speeds.Add(Mathf.RoundToInt(speed / 0.2f));
                words.Append("  ").Append(g.Number).Append(' ').Append(g.Title).Append(' ').Append(g.Duty).Append(": home ").Append(N(home.x)).Append(' ').Append(N(home.y)).Append(", now ").Append(N(at.x)).Append(' ').Append(N(at.y)).Append(", ")
                    .Append(N(at.magnitude)).Append(" m off the king, ").Append(N(speed)).Append(" m/s, ").Append(g.Doing);
                if (track != null && track.count > 3) words.Append(" | mean ").Append(N(track.right / track.count)).Append(' ').Append(N(track.ahead / track.count)).Append(", at home ").Append(100 * track.near / track.count).Append("%, ").Append(track.speeds.Count).Append(" speeds ").Append(N(Mathf.Min(track.slowest, track.fastest))).Append('-').Append(N(track.fastest));
                words.Append('\n');
            }
            int men = Mathf.Max(1, Guard.All.Count), all = Mathf.Max(1, samples * men);
            words.Append("  NOW before/beside/behind ").Append(now[0]).Append('/').Append(now[1]).Append('/').Append(now[2]).Append(", spread ").Append(N(spread / men)).Append(" m, ").Append(speeds.Count).Append(" different speeds");
            if (samples > 0) words.Append("\n  SINCE ").Append(N(samples * Every, "0")).Append(" s: before/beside/behind ").Append(Each(places)).Append(" (homes ").Append(Each(homes)).Append("), spread ").Append(N(wide / all)).Append(" m, off home ").Append(N(off / all)).Append(" m, speeds differ by ")
                .Append(N(speedSpread / Mathf.Max(1, moving), "0.00")).Append(" m/s, looseness ").Append(N(loose / samples, "0.00")).Append("; with the commander before/beside/behind him ").Append(Each(with)).Append(" of ").Append(with.Sum());
            return words.ToString();
        }
    }
}
