using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Decides where and when the jungle strikes. Different in every game: the whole journey is drawn up at its beginning, and changed on the way by what the commander does.
    public sealed class Ambushes : MonoBehaviour
    {
        /// A walkable place behind a trunk or in the undergrowth. off: metres from the path, to the right of it if positive.
        [Serializable]
        public struct Hideout { public Vector3 place; public int at; public float off; }

        public static Ambushes Instance { get; private set; }
        /// An attack has begun, at a place.
        public static event Action<Vector3> Sprung;
        /// All of its creatures are dead or gone.
        public static event Action Over;

        /// Creatures are attacking right now.
        public bool Fighting { get; private set; }
        /// 0: calm, 1: something is about to happen or is happening. For music and heartbeat.
        public float Dread { get; private set; }
        /// How hard creatures strike, and how much they bear: gentle at the beginning of the way, hard at its end.
        public static float Fury { get; private set; } = 1;
        public static float Toughness { get; private set; } = 1;

        const float Beat = 0.2f, Spacing = 150; // seconds; points of the path (2 m each) for one event
        const int Quiet = 60, MostAwake = 7; // points at the beginning without anything; creatures at once

        /// A sign beforehand. Astray: from the wrong side.
        enum Omen { None, Twig, Astray, Flutter, Eyes, Whisper }

        /// Something that will happen when the king reaches a point of the path.
        sealed class Happening
        {
            public int at, late; // late: springs so many points after him (before, if negative)
            public int crawlers, stalkers, fiends, wraiths, waves; // waves: how often more crawlers come when most are dead
            public bool behind;
            public Omen omen;
            public bool Real => crawlers + stalkers + fiends + wraiths > 0;
        }

        enum Phase { Calm, Set, Fight }

        [SerializeField] Hideout[] hideouts = new Hideout[0];
        [SerializeField] Creature[] pool = new Creature[0];
        [Tooltip("The part of the way that lies in the forest: behind the village, before the castle walls")]
        [SerializeField] Vector2 wild = new Vector2(0, 1);
        public void Assign(Hideout[] places, Creature[] creatures, Vector2 forest) { hideouts = places; pool = creatures; wild = forest; }

        readonly List<Happening> plan = new List<Happening>();
        readonly List<Creature> party = new List<Creature>(); // those of the present event
        Happening present;
        Band band;
        Phase phase;
        int next, first, kingWas;
        float nextThink, phaseAt, omenAt, waveAt, movedAt, overAt, restless, wantsDread, dreadSpeed;
        bool returned;

        static Transform eye;
        static float sight;

        // ---- What the commander can see

        /// His eye, or null.
        public static Transform Eye
        {
            get
            {
                if (eye == null && Camera.main != null) eye = Camera.main.transform;
                return eye;
            }
        }

        /// How far from him something is only a pair of eyes in the fog.
        public static float Ring => Mathf.Clamp(sight * 0.38f, 12, 18);

        /// He could see a body of some height there: before him, near enough in the fog, and nothing in between.
        public static bool InView(Vector3 place, float height)
        {
            if (Eye == null) return false;
            Vector3 from = eye.position, to = place + Vector3.up * height - from;
            float away = to.magnitude;
            if (away > sight * 0.75f || Vector3.Dot(eye.forward, to) < 0.6f * away) return false;
            return !Physics.Linecast(from, place + Vector3.up * height, ~0, QueryTriggerInteraction.Ignore);
        }

        /// He looks straight at it.
        public static bool Looks(Vector3 spot)
        {
            if (Eye == null) return false;
            Vector3 to = spot - eye.position;
            return Vector3.Dot(eye.forward, to) > 0.97f * to.magnitude && InView(spot, 0);
        }

        // ---- The plan

        void Awake() => Instance = this;

        void Start()
        {
            sight = 40;
            Fury = Toughness = 1;
            if (RoyalPath.Instance != null) DrawUp(RoyalPath.Instance.Count, Journey.Began);
            movedAt = overAt = Time.time;
            restless = Random.Range(55f, 110f);
        }

        /// Irregular distances, all kinds mixed, gentle at first and worse with every step; the worst shortly before the castle.
        void DrawUp(int count, int from)
        {
            plan.Clear();
            next = 0;
            first = Mathf.Max(from > 0 ? from + 30 : 0, Quiet, Mathf.RoundToInt(count * Mathf.Max(wild.x, 0.08f)));
            int last = Mathf.RoundToInt(count * (wild.y - Random.Range(0.012f, 0.035f)));
            if (last <= first) return;
            float length = last - first;
            int many = Mathf.Max(Mathf.Min(4, Mathf.CeilToInt(length / 40)), Mathf.RoundToInt(length / Spacing + Random.Range(-1.4f, 1.6f)));

            var gaps = new float[many];
            float all = 0;
            for (int i = 0; i < many; i++) { float dice = Random.value; all += gaps[i] = 0.4f + dice * dice * 1.7f; }
            int alarms = many / 4 + Random.Range(0, 2);
            var used = new int[7];
            int before = -1;
            float reached = -gaps[0] * Random.value * 0.7f; // the first one may come soon or late
            all += reached;
            for (int i = 0; i < many; i++)
            {
                reached += gaps[i];
                var it = new Happening { at = first + Mathf.RoundToInt(length * reached / all), late = Late(), omen = AnyOmen() };
                float power = Mathf.Clamp01((float)it.at / count + Random.Range(-0.13f, 0.13f));
                plan.Add(it);
                if (i == many - 1) { Worst(it); break; }
                bool quiet = i > 0 && !plan[i - 1].Real;
                if (Random.value < alarms / (float)(many - 1 - i) * (quiet ? 0.2f : 1)) // as many as are left, over those that are left, seldom two in a row
                {
                    alarms--;
                    it.omen = (Omen)Random.Range(1, 6);
                    continue;
                }
                before = Compose(it, power, used, before);
            }
        }

        static int Late() => Random.value < 0.25f ? Random.Range(-6, -2) : Random.value < 0.4f ? Random.Range(4, 8) : Random.Range(-1, 3);
        static Omen AnyOmen() => Random.value < 0.35f ? Omen.None : (Omen)Random.Range(1, 6);

        /// Chooses what comes. Rarely the same twice in a row, and each kind sooner or later.
        static int Compose(Happening it, float power, int[] used, int before)
        {
            int best = 0;
            float most = -1;
            for (int kind = 0; kind < used.Length; kind++)
            {
                float weight = Likely(kind, power) / (1 + 1.6f * used[kind]) * (kind == before ? 0.2f : 1);
                float worth = weight * Random.value;
                if (worth > most) { most = worth; best = kind; }
            }
            used[best]++;
            if (power > 0.55f && Random.value < power - 0.3f) it.waves = 1;
            int pack = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1.6f, 5.4f, power) + Random.Range(-0.8f, 0.8f)), 2, 6);
            switch (best)
            {
                case 0: it.crawlers = pack; break;
                case 1: it.crawlers = pack; it.behind = true; break;
                case 2: it.stalkers = power > 0.8f && Random.value < 0.5f ? 2 : 1; break;
                case 3: it.fiends = power > 0.45f && Random.value < 0.6f ? 2 : 1; break;
                case 4: it.wraiths = 1; if (power > 0.6f && Random.value < 0.5f) it.crawlers = 2; break;
                case 5: it.stalkers = 1; it.crawlers = Mathf.Min(pack, 4) - 1; break;
                default: it.fiends = 1; it.crawlers = Mathf.Min(pack, 4); break;
            }
            return best;
        }

        /// 0 pack, 1 pack from behind, 2 stalker, 3 waking trees, 4 wraith, 5 stalker with helpers, 6 tree with helpers.
        static float Likely(int kind, float power)
        {
            switch (kind)
            {
                case 0: return 2.2f;
                case 1: return power > 0.12f ? 1.8f : 0.3f;
                case 2: return power > 0.18f ? 2 : 0;
                case 3: return power > 0.2f ? 1.8f : 0;
                case 4: return power > 0.28f ? 2 : 0;
                default: return Mathf.Max(0, power - 0.4f) * 4;
            }
        }

        static void Worst(Happening it)
        {
            it.crawlers = Random.Range(3, 5);
            it.stalkers = 1;
            it.waves = 2;
            if (Random.value < 0.5f) it.fiends = 2; else it.wraiths = 1;
        }

        /// Starts an attack near the king right now. False while another one is under way.
        public bool Launch(Kind kind, int many = 1, bool behind = false)
        {
            if (phase != Phase.Calm || King.Instance == null || RoyalPath.Instance == null) return false;
            var it = new Happening { at = King.Instance.PathIndex, late = -99, behind = behind };
            switch (kind)
            {
                case Kind.Crawler: it.crawlers = many; break;
                case Kind.Stalker: it.stalkers = many; break;
                case Kind.Rootfiend: it.fiends = many; break;
                default: it.wraiths = 1; break;
            }
            Set(King.Instance, it, Time.time);
            band.patience = 6;
            return party.Count > 0;
        }

        // ---- On the way

        void Update()
        {
            float now = Time.time;
            Dread = Mathf.SmoothDamp(Dread, wantsDread, ref dreadSpeed, wantsDread > Dread ? 1.2f : 4);
            if (now < nextThink) return;
            nextThink = now + Beat;
            sight = Mathf.Min(FogWeather.DistanceAt(RenderSettings.fogDensity), 60);
            var king = King.Instance;
            var path = RoyalPath.Instance;
            if (king == null || path == null || path.Count < 2) return;
            Fury = Mathf.Lerp(0.7f, 1.35f, king.Progress);
            Toughness = Mathf.Lerp(0.8f, 1.4f, king.Progress);
            if (king.PathIndex != kingWas) { kingWas = king.PathIndex; movedAt = now; }

            if (Journey.Over)
            {
                foreach (var c in party) c.Flee();
                if (Fighting) Finish(now);
                wantsDread = 0;
                return;
            }
            switch (phase)
            {
                case Phase.Calm: Wait(king, now); break;
                case Phase.Set: Hold(king, now); break;
                default: Fight(king, now); break;
            }
        }

        void Wait(King king, float now)
        {
            wantsDread = 0;
            if (next >= plan.Count) return;
            var it = plan[next];
            Hurry(king, now, ref it);
            // The trees must stand there before anybody comes near, and those who lurk must have lain down.
            int lead = it.fiends > 0 ? 22 : it.crawlers > 0 && !it.behind ? 18 : 0;
            if (king.PathIndex < it.at - lead || now < overAt + 12) return;
            next++;
            Set(king, it, now);
        }

        /// Whoever dawdles, leaves the king alone or lets his men scatter is not left in peace.
        void Hurry(King king, float now, ref Happening it)
        {
            if (king.PathIndex < first || now < overAt + 25 || it.at - king.PathIndex < 24 || Wellbeing() < 0.5f) return;
            bool dawdles = now > Mathf.Max(movedAt, overAt) + restless, open = it.at - king.PathIndex < 90 && Open(king) && Random.value < 0.02f;
            if (!dawdles && !open) return;
            restless = Random.Range(60f, 130f);
            movedAt = now;
            if (next < plan.Count - 1) { it.at = king.PathIndex; it.behind |= Random.value < 0.5f; return; }
            it = new Happening { at = king.PathIndex, crawlers = 2 + Mathf.RoundToInt(king.Progress * 1.5f), behind = true }; // the worst is not brought forward
            plan.Insert(next, it);
        }

        static bool Open(King king)
        {
            int near = 0;
            foreach (var life in Life.All)
                if (life.Standing && life.Who != Who.King && (life.Position - king.Position).sqrMagnitude < 14 * 14) near++;
            return near < 4;
        }

        /// How well they all are, from 0 to 1.
        static float Wellbeing()
        {
            float guards = 0, others = 0;
            int men = 0;
            foreach (var life in Life.All)
                if (life.Who == Who.Guard) { guards += life.Share; men++; }
                else others += life.Share * (life.Who == Who.King ? 0.35f : 0.25f);
            return others + 0.4f * (men > 0 ? guards / men : 1);
        }

        void Set(King king, Happening it, float now)
        {
            present = it;
            phase = Phase.Set;
            phaseAt = now;
            omenAt = now + Random.Range(0.5f, 6f);
            party.Clear();
            band = new Band { patience = Random.Range(22f, 60f) };
            if (!it.Real) { omenAt = now + Random.Range(0f, 3f); return; }

            // Mercy for those who are badly hurt, except at the end.
            float well = Wellbeing();
            bool mercy = next < plan.Count;
            if (mercy && well < 0.3f) { it.crawlers = it.stalkers = it.fiends = it.wraiths = 0; if (it.omen == Omen.None) it.omen = Omen.Twig; return; }
            if (mercy && well < 0.6f) { it.crawlers = Mathf.Min(it.crawlers, 3); if (it.crawlers > 0) it.fiends = it.stalkers = it.wraiths = 0; it.fiends = Mathf.Min(it.fiends, 1); it.stalkers = Mathf.Min(it.stalkers, 1); }

            int around = king.PathIndex > it.at - 10 ? king.PathIndex + 10 : it.at; // brought forward: a little before him
            for (int i = 0; i < it.fiends; i++)
                if (TreePlace(around + Random.Range(-2, 5), out var place)) Join(Take(Kind.Rootfiend), place, king);
                else it.crawlers += 2;
            int hand = Random.value < 0.5f ? -1 : 1;
            for (int i = 0; i < it.crawlers; i++)
            {
                if (it.crawlers > 2 || Random.value < 0.6f) hand = -hand;
                bool found = it.behind ? Place(king.PathIndex - Random.Range(7, 11), 4, 1, 14, 0, out var place) : Place(around + Random.Range(-3, 4), 5, 6, 17, hand, out place);
                if (found) Join(Take(Kind.Crawler), place, king);
            }
            for (int i = 0; i < it.stalkers; i++)
                if (Place(king.PathIndex, 14, 12, 26, 0, out var place) || Place(king.PathIndex, 18, 4, 40, 0, out place)) Join(Take(Kind.Stalker), place, king);
            if (it.wraiths > 0) Join(Take(Kind.Wraith), king.Position, king);
            if (it.behind) it.late = -99; // they come at once
        }

        void Join(Creature creature, Vector3 place, King king)
        {
            if (creature == null) return;
            creature.Lurk(place, king.Position - place, band);
            if (!party.Contains(creature)) party.Add(creature);
        }

        /// A sleeping one. Bodies that nobody looks at are used again.
        Creature Take(Kind kind)
        {
            int awake = 0;
            Creature found = null;
            foreach (var c in pool)
            {
                if (c.gameObject.activeSelf && c.Lives) awake++;
                else if (c.Kind == kind && c.Spare && (found == null || !c.gameObject.activeSelf)) found = c;
            }
            return awake < MostAwake ? found : null;
        }

        /// Everything is in its place and nobody knows. Until they come: signs, true and false ones.
        void Hold(King king, float now)
        {
            float waited = now - phaseAt;
            if (omenAt > 0 && now >= omenAt) { omenAt = 0; Show(present.omen, king); }
            if (!present.Real || party.Count == 0)
            {
                wantsDread = present.omen == Omen.None ? 0 : 0.5f;
                if (waited > 9) Finish(now);
                return;
            }
            wantsDread = present.omen == Omen.None ? 0.08f : present.stalkers > 0 ? 0.25f + 0.35f * Mathf.Clamp01(waited / band.patience) : 0.4f;
            if (!band.sprung && present.crawlers > 0 && (present.stalkers == 0 || Random.value < 0.004f) && (king.PathIndex >= present.at + present.late || waited > 45)) band.sprung = true;

            bool met = false, any = false;
            foreach (var c in party) { met |= c.Met; any |= c.Lives; }
            if (met)
            {
                phase = Phase.Fight;
                phaseAt = now;
                Fighting = true;
                waveAt = now + Random.Range(8f, 16f);
                Vector3 where = king.Position;
                foreach (var c in party) if (c.Met) { where = c.Position; break; }
                Sprung?.Invoke(where);
            }
            else if (!any) Finish(now);
            else if (waited > 100 && king.PathIndex > present.at + 12) foreach (var c in party) c.Flee(); // passed by without waking anything
        }

        void Fight(King king, float now)
        {
            int left = 0;
            foreach (var c in party) if (c.Lives && c.State != CreatureState.Fleeing) left++;
            wantsDread = Mathf.Min(1, 0.7f + left * 0.08f);
            if (now > phaseAt + 110) foreach (var c in party) c.Flee();
            else if (left > 2 || present.waves == 0) waveAt = now + Random.Range(1.5f, 6f);
            else if (now > waveAt)
            {
                // Just when they think that it is over, unless they have had enough.
                present.waves--;
                int more = Wellbeing() > 0.5f ? Random.Range(2, 5) : 0, hand = Random.value < 0.5f ? -1 : 1;
                for (int i = 0; i < more; i++)
                    if (Place(king.PathIndex + Random.Range(-5, 6), 4, 8, 19, i % 3 == 2 ? -hand : hand, out var place)) Join(Take(Kind.Crawler), place, king);
                return;
            }
            else return;
            if (left > 0) return;
            Finish(now);
            // Those who got away may come back.
            int fled = 0;
            foreach (var c in party) if (c.State != CreatureState.Dead && c.Kind == Kind.Crawler) fled++;
            bool again = fled > 0 && !returned && Random.value < 0.6f;
            returned = again;
            int at = king.PathIndex + Random.Range(26, 60);
            if (!again || next >= plan.Count || plan[next].at < at + 20) return;
            plan.Insert(next, new Happening { at = at, crawlers = Mathf.Min(fled + 1, 3), behind = Random.value < 0.6f, late = Late() });
        }

        void Finish(float now)
        {
            bool fought = Fighting;
            phase = Phase.Calm;
            Fighting = false;
            overAt = now;
            if (next < plan.Count && King.Instance != null) plan[next].at = Mathf.Max(plan[next].at, King.Instance.PathIndex + (fought ? Random.Range(16, 30) : 8));
            if (fought) Over?.Invoke();
        }

        // ---- Signs

        void Show(Omen omen, King king)
        {
            Vector3 friend = Eye != null ? eye.position + Vector3.down * 1.7f : king.Position, from = friend;
            foreach (var c in party) if (c.Lives) { from = c.Position; break; }
            if (party.Count == 0 || omen == Omen.Astray) from = friend + (party.Count > 0 ? (friend - from).normalized : Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward) * Random.Range(9f, 15f);
            else if ((from - friend).sqrMagnitude > 400) from = friend + (from - friend).normalized * 16;
            switch (omen)
            {
                case Omen.Twig:
                case Omen.Astray:
                    Sounds.Play(Random.value < 0.5f ? Noise.TwigSnap : Noise.Rustle, from);
                    break;
                case Omen.Flutter:
                    NightLights.Snuff(friend, 18, Random.Range(1.6f, 2.6f));
                    Sounds.Play(Noise.LightsDie, friend, 0.5f);
                    break;
                case Omen.Whisper:
                    Sounds.Play(Noise.Whisper, from);
                    break;
                case Omen.Eyes:
                    var one = Take(Random.value < 0.6f ? Kind.Crawler : Kind.Stalker);
                    if (one != null && EyePlace(friend, out var place)) one.Peek(place, friend, Random.Range(1.8f, 4.5f));
                    else Sounds.Play(Noise.Rustle, from);
                    break;
            }
        }

        /// Where he will see two eyes open, but not a body.
        static bool EyePlace(Vector3 friend, out Vector3 place)
        {
            place = friend;
            if (Eye == null) return false;
            Vector3 way = Walker.Flat(eye.forward).normalized;
            for (int i = 0; i < 16; i++)
                if (Creature.OnGround(friend + Quaternion.Euler(0, Random.Range(15f, 45f) * (Random.value < 0.5f ? -1 : 1), 0) * way * Random.Range(Ring * 0.8f, Ring * 1.1f), 3, out place)
                    && Life.Nearest(place, 5.5f) == null && InView(place, 0.8f)) return true;
            return false;
        }

        // ---- Places

        /// One of the hideouts near a point of the path that nobody sees or stands near to. hand: 1 right, -1 left, 0 any.
        bool Place(int at, int spread, float nearest, float farthest, int hand, out Vector3 place)
        {
            int low = Lower(at - spread), high = Lower(at + spread + 1), many = high - low;
            if (many > 0)
                for (int i = 0, start = Random.Range(0, many); i < many; i++)
                {
                    ref var h = ref hideouts[low + (start + i) % many];
                    float off = Mathf.Abs(h.off);
                    if (off < nearest || off > farthest || h.off * hand < 0 || !Free(h.place, 2.5f)) continue;
                    place = h.place;
                    return true;
                }
            var path = RoyalPath.Instance;
            for (int i = 0; i < 12; i++)
            {
                int index = at + Random.Range(-spread, spread + 1);
                Vector3 way = path.Direction(index), right = new Vector3(way.z, 0, -way.x) * (hand != 0 ? hand : Random.value < 0.5f ? -1 : 1);
                if (Creature.OnGround(path[index] + right * Random.Range(nearest, farthest), 2, out place) && Free(place, 2.5f)) return true;
            }
            place = default;
            return false;
        }

        int Lower(int at)
        {
            int low = 0, high = hideouts.Length;
            while (low < high) { int middle = (low + high) / 2; if (hideouts[middle].at < at) low = middle + 1; else high = middle; }
            return low;
        }

        static bool Free(Vector3 place, float room)
        {
            foreach (var c in Creature.All) if ((c.Position - place).sqrMagnitude < room * room) return false;
            return Life.Nearest(place, 8) == null && !InView(place, 0.7f);
        }

        /// Room for a dead tree beside the path, where none stood when he last looked.
        static bool TreePlace(int at, out Vector3 place)
        {
            var path = RoyalPath.Instance;
            for (int i = 0; i < 30; i++)
            {
                int index = at + Random.Range(-4, 5);
                Vector3 way = path.Direction(index), right = new Vector3(way.z, 0, -way.x) * (Random.value < 0.5f ? -1 : 1);
                if (!Creature.OnGround(path[index] + right * Random.Range(3.2f, 6f), 0.8f, out place)) continue;
                if (Walker.Flat(place - path[path.Nearest(place, index)]).sqrMagnitude < 7.5f || Mathf.Abs(place.y - path[index].y) > 0.24f * Walker.Flat(place - path[index]).magnitude) continue; // level: it stands upright
                if (NavMesh.FindClosestEdge(place, out var edge, NavMesh.AllAreas) && edge.distance < 0.7f) continue;
                if (Free(place, 6) && !InView(place, 2.5f)) return true;
            }
            place = default;
            return false;
        }
    }
}
