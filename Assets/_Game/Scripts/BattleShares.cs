using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Who does what in a fight, thought out three times a second for all of them at once: some stay with the king whatever happens, each enemy gets as many men as it is worth, one or two wait there for their chance, and the others cover every side. How each man then goes about his part is his own affair: GuardNerve.cs.
    public sealed partial class Guard
    {
        enum Task { None, Strike, Circle, Close, Cover, Second, Watch, Light }

        /// One enemy that everybody knows of.
        struct Case
        {
            public Threat foe;
            public Vector3 at;
            public float far, bearing; // from the king
            public int need, second, on; // men who fight it, men who wait there for an opening; how many it has of those who are not shared out here
            public bool pressing, hurts; // at king or carriage; has a man at its feet or has just struck one
        }

        const int MostCases = 24;
        const float ShareBeat = 0.35f;

        static readonly Case[] cases = new Case[MostCases];
        static int caseCount;
        static float shareAt, closeFrom;
        static bool closeKnown;
        /// The sides of the king, from the danger on: before him, behind him, right, left, and between.
        static readonly float[] sidesOfKing = { 0, 180, 90, -90, 45, -135, 135, -45 };

        Task task, did;
        Threat quarry, had; // whom he goes for, waits at or lights
        Guard ward; // the comrade on the ground whom he covers
        Vector3 here; // where he was at the last sharing out: asked once, not for every enemy again
        float bearing, taskFrom; // from the king: the side that is his
        bool open; // may be given something to do

        static void ForgetShares() { caseCount = 0; shareAt = 0; closeKnown = false; for (int i = 0; i < MostCases; i++) cases[i] = default; }

        /// On foot, with a blade or a pole, and nothing else on his hands.
        bool Ruled => Order == Order.ProtectKing && !rides && !Marksman && !Serves && duty != Duty.Shield && duty != Duty.Banner && duty != Duty.Torch && !ForCommander && patient == null && spied == null;

        /// The enemies near the king, or near anybody at home, where they come from all sides.
        static void CountCases(King king, float reach, bool all)
        {
            float now = Time.time;
            Vector3 middle = king.Position;
            caseCount = 0;
            foreach (var t in Threat.All)
            {
                if (caseCount == MostCases) break;
                if (!Standing(t) || !t.ScaresKing) continue;
                Vector3 at = t.Position, off = Walker.Flat(at - middle);
                float far = off.magnitude;
                if (far > reach) continue;
                ref var it = ref cases[caseCount++];
                it.foe = t;
                it.at = at;
                it.far = far;
                it.bearing = Bearing(off);
                it.pressing = Pressing(t) || t == kingsFoe && now < kingsFoeUntil;
                it.hurts = false;
                it.on = 0;
                it.need = Enough(t);
                it.second = t == playersFoe && !inTrouble || t.Full < 150 ? 1 : t.Full < 900 ? 2 : 3;
                foreach (var g in Fallen) if ((g.Position - at).sqrMagnitude < 9) { it.hurts = true; break; }
            }
            foreach (var g in All)
            {
                if (now < g.hurtByAt + 4) { int k = CaseOf(g.hurtBy); if (k >= 0) cases[k].hurts = true; }
                if (g.opponent != null || g.minds != null) { int k = CaseOf(g.opponent != null ? g.opponent : g.minds); if (k >= 0 && (all || !g.Ruled)) cases[k].on++; }
            }
        }

        static int CaseOf(Threat t)
        {
            if (!ReferenceEquals(t, null)) for (int i = 0; i < caseCount; i++) if (ReferenceEquals(cases[i].foe, t)) return i;
            return -1;
        }

        static void Share(King king)
        {
            float now = Time.time;
            if (now < shareAt && shareAt < now + 2) return;
            shareAt = now + ShareBeat;
            foreach (var g in All) g.here = g.Position;
            CountCases(king, FarOff, false);
            int men = 0, shields = 0;
            foreach (var g in All)
            {
                g.did = g.task;
                g.had = g.quarry;
                g.open = g.Ruled && !g.Floor && now >= g.upAt && (g.here - king.Position).sqrMagnitude < 120 * 120;
                g.task = Task.None;
                g.quarry = null;
                if (g.open) men++; else if (g.duty == Duty.Shield && g.Order == Order.ProtectKing && !g.Floor) shields++;
            }
            if (caseCount == 0 || men == 0) return;

            int left = men - PickClose(king, men, shields), spare = men < 7 ? 0 : men / 6; // those who keep an eye on the other sides in any case
            left -= PickCovers();
            left = PickStrikers(king, left, spare);
            PickLights();
            PickRest(king);
            foreach (var g in All)
                if (g.open && (g.task != g.did || g.quarry != g.had)) g.taskFrom = now + g.Slow * Random.Range(g.did == Task.None ? 0.1f : 0.05f, g.did == Task.None ? 1 : 0.5f); // nobody turns to something else in the same moment as his neighbour
        }

        /// Around king and carriage, on every side one. The more men live and the more enemies there are, the more stay.
        static int PickClose(King king, int men, int shields)
        {
            int all = Mathf.Clamp(2 + All.Count / 6 + (caseCount > 3 ? 1 : 0), 2, 7), some = Mathf.Min(Mathf.Max(1, all - Mathf.Min(shields, 3)), Mathf.Max(1, Mathf.CeilToInt(men * 0.45f))), picked = 0;
            float danger = Bearing(ToDanger(king));
            if (!closeKnown || Mathf.Abs(Mathf.DeltaAngle(danger, closeFrom)) > 48) { closeFrom = danger; closeKnown = true; } // they do not circle round the carriage with every step of the enemy
            for (int i = Mathf.Min(shields, 3); picked < some && i < sidesOfKing.Length; i++)
            {
                float side = Mathf.Repeat(closeFrom + sidesOfKing[i], 360);
                Vector3 slot = AtHull(king, Way(side), 1.4f);
                Guard best = null;
                float least = float.MaxValue;
                foreach (var g in All)
                {
                    if (!g.open || g.task != Task.None) continue;
                    float worth = Walker.Flat(g.here - slot).magnitude + g.Leaves - (g.did == Task.Close ? Mathf.Abs(Mathf.DeltaAngle(g.bearing, side)) < 40 ? 6 : 3 : 0) + (g.Outpost ? 7 : 0) - (1 - g.Life.Share) * 7;
                    if (g.opponent != null && (g.opponent.Position - g.here).sqrMagnitude < 30) worth += Pressing(g.opponent) ? 2 : 11; // he has his hands full
                    if (worth < least) { least = worth; best = g; }
                }
                if (best == null) break;
                best.task = Task.Close;
                best.bearing = side;
                picked++;
            }
            return picked;
        }

        /// One stands over a comrade who is on the ground while an enemy is near him.
        static int PickCovers()
        {
            int picked = 0;
            for (int pass = 0; pass < 2; pass++)
                foreach (var one in pass == 0 ? All : Fallen)
                {
                    if (picked == 2) return picked;
                    if (pass == 0 && !one.Floor) continue;
                    Vector3 lies = one.Middle;
                    int k = NearestCase(lies, 9);
                    if (k < 0) continue;
                    Guard best = null;
                    float least = 15;
                    foreach (var g in All)
                    {
                        if (!g.open || g.task != Task.None || g.Outpost || g.opponent != null) continue;
                        float worth = Walker.Flat(g.here - lies).magnitude - (g.ward == one && g.did == Task.Cover ? 6 : 0) - (g.nerve == Nerve.Protective ? 4 : 0) + (g.nerve == Nerve.Nervous || g.Life.Share < 0.4f ? 6 : 0);
                        if (worth < least) { least = worth; best = g; }
                    }
                    if (best == null) continue;
                    best.task = Task.Cover;
                    best.ward = one;
                    best.quarry = cases[k].foe;
                    picked++;
                }
            return picked;
        }

        static int NearestCase(Vector3 at, float reach)
        {
            int best = -1;
            float least = reach * reach;
            for (int i = 0; i < caseCount; i++) { float d = (cases[i].at - at).sqrMagnitude; if (d < least) { least = d; best = i; } }
            return best;
        }

        /// First as many for each enemy as it takes, the most dangerous one first; then those who wait at it for their chance.
        static int PickStrikers(King king, int left, int spare)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                int done = 0; // one bit for each enemy
                for (int turn = 0; turn < caseCount; turn++)
                {
                    int k = -1;
                    float first = float.MaxValue;
                    for (int i = 0; i < caseCount; i++)
                    {
                        if ((done & 1 << i) != 0) continue;
                        float rank = cases[i].far - (cases[i].pressing ? 30 : 0) - (cases[i].hurts ? 8 : 0);
                        if (rank < first) { first = rank; k = i; }
                    }
                    done |= 1 << k;
                    int many = pass == 0 ? cases[k].need - cases[k].on : cases[k].second;
                    for (; many > 0 && left > (cases[k].pressing && pass == 0 ? 0 : spare); many--, left--)
                    {
                        var best = BestFor(king, k, pass == 1);
                        if (best == null) break;
                        best.task = pass == 0 ? Task.Strike : Task.Circle;
                        best.quarry = cases[k].foe;
                    }
                }
            }
            return left;
        }

        static Guard BestFor(King king, int k, bool waits)
        {
            ref var it = ref cases[k];
            Guard best = null;
            float least = float.MaxValue, now = Time.time;
            foreach (var g in All)
            {
                if (!g.open || g.task != Task.None) continue;
                Vector3 off = Walker.Flat(it.at - g.here);
                float far = off.magnitude;
                bool on = g.opponent == it.foe, post = g.Outpost;
                if (!on && (far > (it.pressing ? post ? PostFar : FarOff : post ? PostNear : NearBy) || it.far > 27 && far > 10)) continue; // nobody runs out into the dark after it
                float worth = far + (waits ? g.WaitsBadly : g.Shy(it.foe)) + (1 - g.Life.Share) * 8 - (it.hurts && g.nerve == Nerve.Protective ? 4 : 0);
                if (on) worth -= waits ? 3 : 8;
                else if (g.had == it.foe && (g.did == Task.Strike || g.did == Task.Circle)) worth -= (g.did == Task.Circle) == waits ? 7 : 3;
                if (now < g.breathUntil && !waits) worth += 14;
                if (g.shunned == it.foe && now < g.shunUntil) worth += 20;
                if (!g.Aware) worth += 5;
                if (g.opponent != null && !on && (g.opponent.Position - g.here).sqrMagnitude < 16) worth += 12; // has another one before him
                if (worth >= least || !on && far > 9 && Vector3.Dot(Walker.Flat(g.here - king.Position), Walker.Flat(it.at - king.Position)) < 0 && (worth += 10) >= least) continue; // not across the whole column
                if (!on && CartBetween(g.here, it.at) && (worth += 7) >= least) continue;
                least = worth;
                best = g;
            }
            return least < 60 ? best : null;
        }

        /// One torch for each fight, but one always stays with the king.
        static void PickLights()
        {
            int torches = 0;
            foreach (var g in All) if (g.duty == Duty.Torch && g.Order == Order.ProtectKing && !g.ForCommander && !g.Outpost && !g.Floor) torches++;
            for (int k = 0; k < caseCount && torches > 1; k++, torches--)
            {
                Guard best = null;
                float least = 24;
                foreach (var g in All)
                {
                    if (g.duty != Duty.Torch || g.task != Task.None || g.Order != Order.ProtectKing || g.ForCommander || g.Outpost || g.Floor) continue;
                    float worth = Walker.Flat(g.here - cases[k].at).magnitude - (g.had == cases[k].foe ? 6 : 0);
                    if (worth < least) { least = worth; best = g; }
                }
                if (best == null) continue;
                best.task = Task.Light;
                best.quarry = cases[k].foe;
            }
        }

        /// Whoever is left: a few make ready between the king and the danger, all others take a side of their own.
        static void PickRest(King king)
        {
            Vector3 way = ToDanger(king);
            for (int i = 0, many = Mathf.Min(caseCount + 1, 3); i < many; i++)
            {
                Vector3 slot = AtHull(king, Quaternion.Euler(0, Between(i), 0) * way, 3.4f);
                Guard best = null;
                float least = 14;
                foreach (var g in All)
                {
                    if (!g.open || g.task != Task.None || g.Outpost) continue;
                    float worth = Walker.Flat(g.here - slot).magnitude - (g.did == Task.Second ? 5 : 0) + (g.nerve == Nerve.Nervous ? 5 : g.nerve == Nerve.Wary ? 2 : 0) - (g.duty == Duty.Halberd ? 6 : 0);
                    if (worth < least) { least = worth; best = g; }
                }
                if (best == null) break;
                best.task = Task.Second;
                best.bearing = Between(i);
            }
            foreach (var g in All)
            {
                if (!g.open || g.task != Task.None) continue;
                g.task = Task.Watch;
                if (g.did == Task.Watch) continue;
                float mine = Bearing(Walker.Flat(g.here - king.Position));
                foreach (var other in All)
                {
                    if (other == g || other.task != Task.Watch || other.did != Task.Watch && other.number > g.number) continue;
                    float gap = Mathf.DeltaAngle(other.bearing, mine);
                    if (Mathf.Abs(gap) < 34) mine += gap < 0 ? -34 - gap : 34 - gap;
                }
                g.bearing = mine;
            }
        }

        static float Between(int i) => i == 0 ? -22 : i == 1 ? 24 : 2;
        static Vector3 Way(float bearing) { float a = bearing * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); }
    }
}
