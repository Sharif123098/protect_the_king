using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// Which places there are on this journey, and where. Chosen anew for every journey for all roads at once, always the same way from the same Seed:
    /// so a saved journey, another try and the way home meet the same places, and it does not matter which errand is taken.
    public sealed partial class Realms
    {
        /// The number of this journey, kept in the saved game.
        public static int Seed { get; internal set; }
        internal static void Renew() => Seed = (System.Environment.TickCount * 7919 & 0x3fffffff) + 1;
        /// This one has to be there, where it is at home on the forest road: for a visit out of the menu, and for tests.
        internal static RealmKind? Wish;

        /// Metres of jungle between two places on a road: at least, and what may be asked for by chance. Beside them: metres between places of different roads.
        const float Least = 430, Most = 1100, Aside = 200;
        /// Points of a place, 2 m each.
        const int Longest = 71, Shortest = 50;
        /// So much of that room a place really takes, in its middle; the rest is jungle again. The room itself stays as large, so a saved journey finds its places where they were.
        const float Takes = 0.52f;
        /// What is left of a visited place where it is at home, and points of the one at the gate.
        const float Visited = 0.6f;
        const int MostVisited = 42, AtGate = 34;

        // Where there is room for a place: enough trees, no water, no village, not too steep. First points of such stretches among all points of the roads, from and to, every tenth.
        // Written by the editor's command "realmsites", which has to be asked again when the roads change.
        const int PointsThen = 10102;
        static readonly int[] rooms =
        {
            100,530, 640,1060, 1150,1240, 1260,1260, 1310,1320, 1430,1450, 1510,1730, 1760,1940, 2060,2220, 2470,2550, 2680,2750, 2830,2910, 2970,3040, 3080,3140, 3270,3930, 4090,4090, 4110,4250, 4290,4300,
            4330,4640, 4930,4990, 5010,5360, 5480,5590, 5730,5900, 6350,6370, 6460,6580, 6650,6910, 7050,7420, 7470,7810, 7830,7840, 7950,8290, 8380,8400, 8720,8730, 8880,8910, 8990,9230, 9490,9490, 9610,9640, 9720,9720
        };
        /// Of these: level and free enough for a roof of rock.
        static readonly int[] vaults =
        {
            250,290, 700,740, 1170,1180, 1550,1560, 1590,1600, 1660,1660, 1820,1830, 1860,1860, 1920,1940, 2090,2100, 2860,2860, 2970,2980, 3370,3410, 3660,3680, 3900,3900, 4520,4540, 5070,5090, 5210,5270,
            6770,6780, 7140,7160, 7330,7390, 7510,7520, 7700,7700, 8040,8040, 8070,8110, 8180,8180
        };

        /// A stretch of road: its points among all, and its numbers on each road, counted from the castle; low is -1 where that road does not lead.
        sealed class Spot
        {
            public int from, to; public int[] low, high; public Realm realm;
            /// Metres of road between two of them on the road where they are nearest; 1e9 if no road leads to both.
            public float Between(Spot other)
            {
                float best = 1e9f;
                for (int r = 0; r < low.Length; r++) if (low[r] >= 0 && other.low[r] >= 0) best = Mathf.Min(best, 2 * Mathf.Max(other.low[r] - high[r], low[r] - other.high[r]));
                return best;
            }
        }

        static List<Spot> Choose(RoyalPath path)
        {
            var all = path.Everything;
            var dice = new System.Random(Seed);
            var numbers = path.Numbers();
            Spot New(int from, int to)
            {
                var spot = new Spot { from = from, to = to, low = new int[numbers.Length], high = new int[numbers.Length] };
                for (int r = 0; r < numbers.Length; r++)
                {
                    spot.low[r] = int.MaxValue; spot.high[r] = -1;
                    for (int i = from; i <= to; i++) { int n = numbers[r][i]; if (n >= 0) { spot.low[r] = Mathf.Min(spot.low[r], n); spot.high[r] = Mathf.Max(spot.high[r], n); } }
                    if (spot.high[r] < 0) spot.low[r] = -1;
                }
                return spot;
            }
            Spot Home(Realm realm)
            {
                int a = Closest(all, 0, all.Length, realm.From), begin = a, end = a + 1;
                // Both ends lie on the same piece of road: between two pieces the points jump.
                while (begin > 0 && Flat(all[begin] - all[begin - 1]) < 36) begin--;
                while (end < all.Length && Flat(all[end] - all[end - 1]) < 36) end++;
                int b = Closest(all, begin, end, realm.Until);
                var spot = New(Mathf.Min(a, b), Mathf.Max(a, b)); spot.realm = realm.Twin();
                return spot;
            }
            var chosen = new List<Spot> { Home(gate) };
            if (Wish != null) chosen.Add(Home(KindOf(Wish.Value)));
            if (all.Length != PointsThen) { Debug.LogWarning("The roads have changed: ask realmsites for new rooms"); return Shorten(); }

            bool Fits(Spot spot, float need)
            {
                foreach (var other in chosen) if (spot.Between(other) < need) return false;
                foreach (var other in chosen)
                    for (int i = spot.from; i <= spot.to; i += 8) for (int k = other.from; k <= other.to; k += 8) if (Flat(all[i] - all[k]) < Aside * Aside) return false;
                return true;
            }
            // From the castle outwards along one road after the other: some hundred metres, sometimes many, and the next one.
            var order = Mixed(numbers.Length, dice);
            var starts = new List<int>();
            foreach (int r in order)
            {
                starts.Clear();
                var own = numbers[r];
                for (int k = 0; k < rooms.Length; k += 2) for (int i = rooms[k]; i <= rooms[k + 1]; i += 10) if (own[i] >= 0 && own[i + Longest] >= 0) starts.Add(i);
                starts.Sort((a, b) => Mathf.Min(own[a], own[a + Longest]).CompareTo(Mathf.Min(own[b], own[b + Longest])));
                float last = chosen[0].low[r] >= 0 ? chosen[0].high[r] * 2 : (float)dice.NextDouble() * 300 - Least;
                for (int k = 0; k < starts.Count;)
                {
                    float begins = last + Mathf.Lerp(Least, Most, Mathf.Pow((float)dice.NextDouble(), 1.4f));
                    int many = dice.Next(Shortest, Longest + 1);
                    Spot found = null;
                    for (; k < starts.Count && found == null; k++)
                    {
                        int i = starts[k];
                        if (Mathf.Min(own[i], own[i + Longest]) * 2 < begins) continue;
                        var spot = New(i, i + many);
                        if (Fits(spot, Least)) found = spot;
                    }
                    if (found == null) break;
                    chosen.Add(found);
                    last = found.high[r] * 2;
                }
            }
            // Which is which: all are different as long as there are enough, and the same one never comes back soon.
            var bag = new List<Realm>();
            foreach (int i in Mixed(kinds.Length, dice)) if (kinds[i].Kind != Wish) bag.Add(kinds[i]);
            foreach (int n in Mixed(chosen.Count, dice))
            {
                var spot = chosen[n];
                if (spot.realm != null) continue;
                Realm take = Pick(bag, spot);
                if (take != null) bag.Remove(take); else take = Pick(kinds, spot);
                if (take == null) continue;
                bool again = false;
                foreach (var other in chosen) again |= other.realm != null && other.realm.Kind == take.Kind;
                spot.realm = take.Twin();
                if (again && take.Again != null) spot.realm.Greeting = take.Again;
            }
            chosen.RemoveAll(s => s.realm == null);
            return Shorten();

            // Those at home keep the end that lies nearer to the castle: there a visit begins, and there is the gate.
            List<Spot> Shorten()
            {
                for (int n = 0; n < chosen.Count; n++)
                {
                    var old = chosen[n]; int had = old.to - old.from + 1, from;
                    bool visit = n > 0 && Wish != null && old.realm.Kind == Wish, home = n == 0 || visit;
                    int keep = Mathf.Min(had, n == 0 ? AtGate : visit ? Mathf.Min(MostVisited, Mathf.RoundToInt(had * Visited)) : Mathf.RoundToInt(had * Takes));
                    if (!home) from = old.from + (had - keep) / 2;
                    else from = numbers[0][old.from] <= numbers[0][old.to] ? old.from : old.to - keep + 1;
                    var spot = New(from, from + keep - 1); spot.realm = old.realm; chosen[n] = spot;
                }
                return chosen;
            }

            Realm Pick(IReadOnlyList<Realm> from, Spot spot)
            {
                Realm best = null; float most = 1300;
                foreach (var realm in from)
                {
                    if (realm.Roofed && !Vaulted(spot.from)) continue;
                    float next = 1e9f;
                    foreach (var other in chosen) if (other.realm != null && other.realm.Kind == realm.Kind) next = Mathf.Min(next, Mathf.Min(spot.Between(other), 2.5f * Mathf.Sqrt(Flat(all[spot.from] - all[other.from]))));
                    if (next > most) { best = realm; most = next; }
                    if (next >= 1e9f) break; // it is nowhere yet
                }
                return best;
            }
        }

        static bool Vaulted(int from) { for (int k = 0; k < vaults.Length; k += 2) if (from >= vaults[k] && from <= vaults[k + 1]) return true; return false; }

        static int[] Mixed(int many, System.Random dice)
        {
            var some = new int[many];
            for (int i = 0; i < many; i++) { int k = dice.Next(i + 1); some[i] = some[k]; some[k] = i; }
            return some;
        }

#if UNITY_EDITOR
        /// For tests: what a journey with this number is like, road by road: the place, its points, and the metres of jungle before it.
        public static string Plan(RoyalPath path, int seed, List<float> gaps)
        {
            int had = Seed; Seed = seed;
            var chosen = Choose(path);
            Seed = had;
            var words = new System.Text.StringBuilder("number " + seed + ": " + chosen.Count + " places\n");
            for (int r = 0; r < chosen[0].low.Length; r++)
            {
                var on = chosen.FindAll(s => s.low[r] >= 0); on.Sort((a, b) => a.low[r].CompareTo(b.low[r]));
                words.Append("  ").Append((Road)r).Append(": ");
                for (int i = 0; i < on.Count; i++)
                {
                    if (i > 0) { float gap = 2 * (on[i].low[r] - on[i - 1].high[r]); gaps.Add(gap); words.Append(" -").Append(gap).Append("- "); }
                    words.Append(on[i].realm.Kind).Append(' ').Append(on[i].low[r]);
                }
                words.Append('\n');
            }
            return words.ToString();
        }

        /// For tests: how many metres of road each kind is felt, more than a tenth and more than half, over some journeys; with visits: on a visit from the menu.
        public static string Felt(RoyalPath path, bool visits)
        {
            int had = Seed; var wish = Wish;
            var sums = new SortedDictionary<string, (float own, float tenth, float half, int many)>(); var all = new Vector3[System.Enum.GetValues(typeof(Road)).Length][];
            for (int r = 0; r < all.Length; r++) all[r] = path.PointsAlong((Road)r);
            for (int turn = 0; turn < (visits ? kinds.Length : 40); turn++)
            {
                Seed = turn * 7919 + 1; Wish = visits ? kinds[turn].Kind : (RealmKind?)null;
                foreach (var realm in Lay(Choose(path), path))
                {
                    if (visits && realm.Kind != Wish) continue;
                    float tenth = 0, half = 0;
                    foreach (var road in all)
                    {
                        float a = 0, b = 0; // a road that only leads past does not count
                        foreach (var p in road) { if (!realm.Around.Contains(new Vector3(p.x, realm.Around.center.y, p.z))) continue; float g = realm.Grip(realm.Away(p)); if (g > 0.1f) a += 2; if (g > 0.5f) b += 2; }
                        if (b > half) (tenth, half) = (a, b);
                    }
                    string key = realm.AtGate ? "at the gate" : realm.Kind.ToString(); sums.TryGetValue(key, out var s);
                    sums[key] = (s.own + realm.Line.Length * 2, s.tenth + tenth, s.half + half, s.many + 1);
                }
            }
            Seed = had; Wish = wish;
            var words = new System.Text.StringBuilder(visits ? "visits: metres of the place, felt above 0.1, above 0.5" : "40 journeys: metres of the place, felt above 0.1, above 0.5");
            foreach (var (key, s) in sums) words.Append("\n  ").Append(key).Append(' ').Append((s.own / s.many).ToString("0")).Append(' ').Append((s.tenth / s.many).ToString("0")).Append(' ').Append((s.half / s.many).ToString("0")).Append("  x").Append(s.many);
            return words.ToString();
        }

        /// The places of the menu that a visit would not find: none.
        public static string Lost(RoyalPath path)
        {
            var (had, words) = (Wish, "");
            foreach (var place in Game.Places)
            {
                if (place.kind == null) continue;
                Wish = place.kind;
                if (!Choose(path).Exists(s => s.realm.Kind == place.kind && s.low[0] >= 0 && place.at >= s.low[0] - 40 && place.at <= s.high[0])) words += " " + place.name;
            }
            Wish = had;
            return words == "" ? " none" : words;
        }
#endif
    }
}
