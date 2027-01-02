using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Decides who lives in the jungle tonight, and where. Lairs lie scattered beside the whole way, others in every game; their dwellers are really there, sleep, feed and wander, and find the escort with their own eyes and ears. What the commander finds and clears before the king comes does not attack him.
    public sealed partial class Ambushes : MonoBehaviour
    {
        /// A walkable place behind a trunk or in the undergrowth. off: metres from the path, to the right of it if positive.
        [Serializable]
        public struct Hideout { public Vector3 place; public int at; public float off; }

        public static Ambushes Instance { get; private set; }
        /// Creatures have been seen that come for them, at a place.
        public static event Action<Vector3> Sprung;
        /// All who came are dead or gone.
        public static event Action Over;
        /// The commander or one of his men has found a lair whose dwellers suspect nothing.
        public static event Action<Lair> Discovered;
        /// Nobody lives there any more.
        public static event Action<Lair> Cleared;

        /// Creatures are attacking right now.
        public bool Fighting { get; private set; }
        /// 0: calm, 1: something is about to happen or is happening. For music and heartbeat.
        public float Dread { get; private set; }
        /// How hard creatures strike, and how much they bear: gentle at the beginning of the way, hard at its end.
        public static float Fury { get; private set; } = 1;
        public static float Toughness { get; private set; } = 1;
        /// The part of a guard's blow that hurts them: many guards must not leave nothing for the commander.
        public static float Thickness { get; private set; } = 1;

        /// They strike harder against many men; the commander alone among them must not pay for that.
        public static float Mercy { get; private set; } = 1;

        const float Beat = 0.2f, Unseen = 32; // seconds; metres that whoever comes along is away from everybody when he sets out
        const int MostAwake = 24, Ahead = 55; // creatures at once; how far before the king they take their places: further than anybody sees, so that whoever goes ahead finds them already sitting there

        /// A sign without anything behind it. Astray: from the wrong side.
        enum Omen { Twig, Astray, Flutter, Eyes, Whisper, Groan, Figure }
        const int Omens = 7;

        /// Who comes together. Pack: beasts. Behind: beasts, from behind. Graves, Bodies, Horde, Siege, Stragglers: the dead. Runner: one alone, very fast. Shield: the dead in front, a stalker behind their backs. Mourner: a wraith and the dead. Branch: one on a bough over the road. Gang: one that runs through the earth. Falselight: one that carries a torch like a soldier. Hanged: dead men on a bough. Thief: one that wants a torch.
        public enum Sort { Pack, Behind, Stalker, Trees, Wraith, StalkerPack, TreePack, Graves, Bodies, Horde, Siege, Stragglers, Runner, Shield, Mourner, Branch, Hanged, Gang, Falselight, Thief }
        const int Sorts = 20;

        /// Strike: sets out when the king comes near. Watch: lets him pass, if nobody disturbs it. Follow: comes after him when he has passed. Roam: wanders along the road.
        public enum Temper { Strike, Watch, Follow, Roam }
        /// What they do there: sit round a dying fire, feed, sleep, dig, stand in the mist.
        public enum Scene { Fire, Feast, Rest, Work, Mist }

        /// A place where some of them live.
        public sealed class Lair
        {
            public Vector3 Place { get; internal set; }
            /// The point of the path beside it, and the metres from there, to the right if positive.
            public int At { get; internal set; }
            public float Off { get; internal set; }
            public Sort Sort { get; internal set; }
            public Temper Temper { get; internal set; }
            public Scene Scene { get; internal set; }
            /// Commander or scouts know of it.
            public bool Found { get; internal set; }
            /// Nobody lives there any more.
            public bool Cleared { get; internal set; }
            /// The king is past it.
            public bool Passed { get; internal set; }
            /// They have set out, or fight.
            public bool Roused { get; internal set; }
            /// It wanders.
            public bool Moving => Temper == Temper.Roam && !Roused;
            /// How far they spread, in metres.
            public float Wide { get; internal set; }
            /// How many are left of them.
            public int Left { get { if (!peopled) return Cleared || Passed ? 0 : Size; int n = 0; foreach (var c in dwellers) if (c.Home == this && (c.Lives || c.Stirs)) n++; return n; } }
            public int Size => thieves + stalkers + fiends + wraiths + zombies;
            public int ByCommander { get; internal set; }

            internal int thieves, stalkers, fiends, wraiths, zombies, waves; // waves: how often more come when most are dead
            internal Hiding hiding = Hiding.Camp; // of its dead
            internal bool peopled, last;
            internal float reach, goes, peopledAt, rousedAt, waveAt; // reach: so near the king may come before they set out; goes: where a wandering one is on the path
            internal readonly List<Creature> dwellers = new List<Creature>();
            internal GameObject remains, bow; // bow: the bough on which one lurks
            internal Bough bough;
            internal Band Band = new Band();
            internal Lair kin; // where the second half of the band sits
        }

        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("hideouts")] Hideout[] everywhere = new Hideout[0]; // beside all roads: at is one of all points of the RoyalPath
        Hideout[] hideouts = new Hideout[0]; // those of tonight's road, counted along it
        [SerializeField] Creature[] pool = new Creature[0];
        [Tooltip("For each road the part of the way that lies in the forest: behind the place where it ends, before the castle walls")]
        [SerializeField] Vector2[] forests = new Vector2[0];
        Vector2 wild = new Vector2(0, 1);
        public void Assign(Hideout[] places, Creature[] creatures, params Vector2[] forest) { everywhere = places; pool = creatures; forests = forest; }

        readonly List<Lair> lairs = new List<Lair>();
        /// All of tonight, those that are cleared or passed too, in the order of the way.
        public IReadOnlyList<Lair> Lairs => lairs;

        int first, kingWas;
        float nextThink, movedAt, overAt, quietAt, restless, omenAt, wantsDread, dreadSpeed;
        readonly float[] fancy = new float[Sorts]; // what this night likes more or less

        static Transform eye;
        static float sight = 40;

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

        /// How far the fog lets one see here, in metres.
        public static float Sight => sight;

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

        /// Painted and glowing in the dark: what the bodies are made of.
        internal static Material Stuff { get { if (Instance != null) foreach (var c in Instance.pool) if (c != null && c.Kind != Kind.Wraith) return c.GetComponent<CreatureBody>().Skin; return Volley.Instance != null ? Volley.Instance.Solid : null; } }

        // ---- For the others to ask

        /// The nearest lair that nobody has found yet and where somebody still lives, or null.
        public static Lair Near(Vector3 place, float reach)
        {
            if (Instance == null) return null;
            Lair best = null;
            float least = reach * reach;
            foreach (var one in Instance.lairs)
            {
                if (one.Found || one.Cleared || one.Passed || one.Roused || one.Sort > Sort.Hanged && one.Sort != Sort.Gang) continue; // nobody reports what he takes for a friend, or a thief alone in a bush
                float away = Walker.Flat(one.Place - place).sqrMagnitude;
                if (away < least) { least = away; best = one; }
            }
            return best;
        }

        /// Somebody has seen it: from now on it counts as found.
        public static void Report(Lair lair)
        {
            if (lair == null || lair.Found) return;
            lair.Found = true;
            Discovered?.Invoke(lair);
        }

        // ---- The plan

        void Awake() { Instance = this; Discovered = null; Cleared = null; }

        void Start()
        {
            sight = 40;
            Kidnapper = null; KingTaken = false; // of another world
            StartCoroutine(Renew());
            Regalia.Prepare();
            Disguise.Prepare();
            TrickProps.Prepare();
            Fury = Toughness = Thickness = 1;
            RoyalPath.Changed += Replan;
            Journey.Revived += Restored;
            Replan();
            movedAt = overAt = Time.time;
            restless = Random.Range(70f, 130f);
            omenAt = Time.time + Random.Range(30f, 90f);
        }

        void OnDestroy() { RoyalPath.Changed -= Replan; Journey.Revived -= Restored; }

        /// Another road lies before the king, or the first one: whoever has taken his place at the old one goes, and everything is planned anew.
        void Replan()
        {
            var path = RoyalPath.Instance;
            if (path == null) return;
            foreach (var it in lairs) Empty(it);
            lairs.Clear();
            // Built beside all roads, as seen by one who comes from the far end: on the way out left is right.
            var here = new List<Hideout>();
            foreach (var one in everywhere)
            {
                int at = path.NumberOf(one.at);
                if (at >= 0) here.Add(new Hideout { place = one.place, at = at, off = Game.Homeward ? one.off : -one.off });
            }
            here.Sort((a, b) => a.at.CompareTo(b.at));
            hideouts = here.ToArray();
            wild = forests.Length == 0 ? new Vector2(0, 1) : forests[Mathf.Min((int)Campaign.Road, forests.Length - 1)];
            if (!Game.Homeward) wild = new Vector2(1 - wild.y, 1 - wild.x);
            DrawUp(path.Count, Journey.Began); // anew every time, also when a journey goes on from a resting place: nobody learns by heart where they sit
        }

        /// How dangerous it is at a part of the way: the way out begins gently, the way home is the harder half.
        static float Trouble(float share) => Game.Homeward ? Mathf.Lerp(0.3f, 1, share) : share * 0.8f;

        /// Irregular distances, all kinds mixed, few and gentle at first; the worst somewhere before the castle. Nothing here is a fixed place: when they begin, how dense they live, where nobody lives and where the last ones wait are drawn for every way.
        void DrawUp(int count, int from)
        {
            lairs.Clear();
            first = Mathf.Max(Random.Range(28, 75), Mathf.RoundToInt(Mathf.Max(count * wild.x, Mathf.Min(count * 0.035f, 90) * Random.Range(0.6f, 1.5f))));
            int last = Mathf.RoundToInt(count * wild.y - Mathf.Min(count, 2500) * Random.Range(0.01f, 0.065f)); // the empty ends do not grow with the road
            if (last <= first) return;
            var used = new int[Sorts];
            for (int i = 0; i < Sorts; i++) fancy[i] = Random.Range(0.4f, 1.6f);
            int before = -1;
            float mean = Random.Range(46f, 62f), dense = mean, at = first + Random.Range(0, 40), rest = Mathf.InverseLerp(1200, 5000, count); // points from one lair to the next; a long road has whole stretches where nothing lives
            int few = Random.Range(3, 6), same = 0;
            while (at < last - 18)
            {
                // Crowded parts of the forest, and lonely ones.
                if (--same <= 0) { same = Random.Range(2, 6); dense = mean * Random.Range(0.6f, 1.45f); }
                float power = Mathf.Clamp01(Trouble(at / count) + Random.Range(-0.18f, 0.18f));
                before = Compose(Random.value < 0.86f ? 1 : 2, Mathf.RoundToInt(at), power, used, before);
                at += dense * Mathf.Min(3.2f, 0.22f - 0.82f * Mathf.Log(Mathf.Max(0.01f, Random.value)));
                if (--few <= 0) { few = Random.Range(2, 7); at += rest * Random.Range(40f, 250f); }
            }
            lairs.Sort((a, b) => a.At.CompareTo(b.At));
            SetTraps(used, count);
            var end = new Lair { last = true, Temper = Temper.Strike, reach = Random.Range(24f, 40f) };
            Worst(end);
            if (Settle(end, last, 5, 27)) lairs.Add(end);
            for (int i = lairs.Count - 1; i >= 0; i--) if (lairs[i].waves > 0) Kin(lairs[i]);
            // The whole way is always drawn, so that its danger grows alike from every resting place. What lies behind him has passed.
            if (from > 0) { first = Mathf.Max(first, from + 22); lairs.RemoveAll(it => it.At < from + 22); }
            lairs.Sort((a, b) => a.At.CompareTo(b.At));
        }

        /// Those who come when the others are nearly beaten do not come from nowhere: they have a camp of their own, a little further from the road.
        void Kin(Lair it)
        {
            var kin = new Lair { Sort = Random.value < 0.6f ? Sort.Pack : Sort.Bodies, Temper = Temper.Watch, reach = 0 };
            if (kin.Sort == Sort.Pack) kin.thieves = Random.Range(2, 4); else { kin.zombies = Random.Range(2, 5); kin.hiding = Hiding.Corpse; }
            it.waves = 0;
            if (!Settle(kin, it.At + Random.Range(4, 13), 13, 30)) return;
            it.waves = 1;
            it.kin = kin;
            lairs.Add(kin);
        }

        /// One lair, now and then two not far from each other. Rarely the same sort twice in a row, each sooner or later, and every night has its favourites.
        int Compose(int many, int at, float power, int[] used, int before)
        {
            for (; many > 0; many--, at += Random.Range(5, 16))
            {
                int best = 0;
                float most = -1;
                for (int sort = 0; sort < Sorts; sort++)
                {
                    float worth = Likely((Sort)sort, power) * fancy[sort] / (1 + 1.6f * used[sort]) * (sort == before ? Tricky((Sort)sort) ? 0 : 0.05f : before >= 0 && Family(sort) == Family(before) ? 0.45f : 1) * Random.value;
                    if (worth > most) { most = worth; best = sort; }
                }
                used[best]++;
                before = best;
                var it = new Lair();
                float size = Random.value;
                Fill(it, (Sort)best, power);
                if (Tricky(it.Sort)) { if (SetTrap(it, at)) lairs.Add(it); else used[best]--; continue; }
                Trim(it, size < 0.35f ? Random.Range(1, 3) : size < 0.85f ? Random.Range(2, 5) : 10);
                float dice = Random.value;
                it.Temper = (Sort)best == Sort.Behind || (Sort)best == Sort.Stragglers ? Temper.Follow : dice < 0.5f ? Temper.Strike : dice < 0.7f ? Temper.Watch : dice < 0.8f || it.fiends > 0 ? Temper.Follow : Temper.Roam;
                if (it.fiends > 0) it.Temper = Temper.Strike; // a tree does not walk after anybody for long
                it.reach = Random.Range(15f, 42f); // some wait until he is upon them
                float far = Random.value;
                far = it.fiends > 0 ? Random.Range(3.5f, 9f) : far < 0.18f ? Random.Range(1.5f, 7f) : Mathf.Lerp(8, 45, Mathf.Pow(Random.value, 1.3f)); // some lie right at the road
                if (Settle(it, at, far * 0.8f, far * 1.2f)) lairs.Add(it);
            }
            return before;
        }

        /// No more than so many of them.
        static void Trim(Lair it, int most)
        {
            for (int over = it.Size - most; over > 0; over--)
                if (it.zombies > 0) it.zombies--; else if (it.thieves > 0) it.thieves--; else if (it.fiends > 1) it.fiends--; else break;
            if (it.Size == 1) it.waves = 0;
        }

        /// Finds the ground for it, from which one can walk to the road.
        bool Settle(Lair it, int at, float nearest, float farthest)
        {
            var path = RoyalPath.Instance;
            it.Scene = it.wraiths > 0 && it.Size == 1 ? Scene.Mist : it.Sort == Sort.Horde || it.Sort == Sort.Runner ? Random.value < 0.6f ? Scene.Mist : Scene.Rest : it.stalkers > 0 && Random.value < 0.4f ? Scene.Feast : (Scene)Random.Range(0, 5);
            it.Wide = Mathf.Clamp(1.6f + it.Size * 0.5f, 2.2f, 5.5f);
            var way = new NavMeshPath();
            for (int i = 0; i < 14; i++)
            {
                int index = Mathf.Clamp(at + Random.Range(-5, 6), 1, path.Count - 2);
                float off = Random.Range(nearest, farthest) * (Random.value < 0.5f ? -1 : 1) * (1 - 0.05f * i);
                Vector3 along = path.Direction(index), right = new Vector3(along.z, 0, -along.x);
                if (!Creature.OnGround(path[index] + right * off, 3, out var place)) continue;
                if (NavMesh.FindClosestEdge(place, out var edge, NavMesh.AllAreas) && edge.distance < 0.8f) continue;
                if (!NavMesh.CalculatePath(place, path[index], NavMesh.AllAreas, way) || way.status != NavMeshPathStatus.PathComplete) continue;
                it.Place = place;
                it.At = path.Nearest(place, index, 30);
                it.Off = Vector3.Dot(place - path[it.At], right);
                it.goes = it.At;
                return true;
            }
            return false;
        }

        /// What feels alike: beasts, stalkers, trees, wraiths, the dead.
        static int Family(int sort)
        {
            switch ((Sort)sort)
            {
                case Sort.Pack: case Sort.Behind: return 0;
                case Sort.Stalker: case Sort.StalkerPack: return 1;
                case Sort.Trees: case Sort.TreePack: return 2;
                case Sort.Wraith: case Sort.Mourner: return 3;
                case Sort.Branch: case Sort.Hanged: return 5;
                case Sort.Gang: case Sort.Falselight: case Sort.Thief: return 6;
                default: return 4;
            }
        }

        static float Likely(Sort sort, float power)
        {
            switch (sort)
            {
                case Sort.Pack: return 1.9f;
                case Sort.Behind: return power > 0.12f ? 1.5f : 0.3f;
                case Sort.Stalker: return power > 0.18f ? 1.9f : 0;
                case Sort.Trees: return power > 0.2f ? 1.7f : 0;
                case Sort.Wraith: return power > 0.28f ? 1.8f : 0;
                case Sort.Graves: return power > 0.06f ? 2 : 0.5f;
                case Sort.Bodies: return 1.6f;
                case Sort.Horde: return power > 0.22f ? 1.9f : 0;
                case Sort.Stragglers: return power > 0.1f ? 1.3f : 0;
                case Sort.Runner: return power > 0.05f ? 1.1f : 0;
                case Sort.Shield: return power > 0.35f ? 1.7f : 0;
                case Sort.Mourner: return power > 0.4f ? 1.6f : 0;
                case Sort.Siege: return Mathf.Max(0, power - 0.42f) * 4.5f;
                case Sort.Branch: return power > 0.04f ? 2.3f : 0.8f;
                case Sort.Hanged: return power > 0.08f ? 1.5f : 0;
                case Sort.Thief: return power > 0.05f ? 1.5f : 0;
                case Sort.Gang: return power > 0.03f ? 3 : 1;
                case Sort.Falselight: return power > 0.1f ? 1.7f : 0;
                default: return Mathf.Max(0, power - 0.4f) * 3.5f;
            }
        }

        /// Who belongs to it, and how many.
        static void Fill(Lair it, Sort sort, float power)
        {
            it.Sort = sort;
            int pack = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(1.8f, 5.5f, power) + Random.Range(-0.8f, 0.8f)), 2, 6);
            int dead = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(3, 9, power) + Random.Range(-1.4f, 1.4f)), 2, 10);
            switch (sort)
            {
                case Sort.Pack: case Sort.Behind: it.thieves = pack; break;
                case Sort.Stalker: it.stalkers = power > 0.7f && Random.value < 0.5f ? 2 : 1; break;
                case Sort.Trees: it.fiends = power > 0.4f && Random.value < 0.6f ? 2 : 1; break;
                case Sort.Wraith: it.wraiths = 1; if (power > 0.6f && Random.value < 0.5f) it.thieves = 2; break;
                case Sort.StalkerPack: it.stalkers = 1; it.thieves = Mathf.Min(pack, 5) - 1; break;
                case Sort.TreePack: it.fiends = 1; if (Random.value < 0.5f) it.thieves = Mathf.Min(pack, 4); else { it.zombies = Mathf.Min(dead, 5); it.hiding = Hiding.Grave; } break;
                case Sort.Graves: it.zombies = dead; it.hiding = Hiding.Grave; break;
                case Sort.Bodies: it.zombies = Mathf.Min(dead, 6); it.hiding = Hiding.Corpse; break;
                case Sort.Horde: it.zombies = Mathf.Min(10, dead + 1); break;
                case Sort.Siege: it.zombies = Mathf.Min(dead, 5); it.thieves = Random.Range(1, 4); it.waves = power > 0.75f ? 2 : 1; break;
                case Sort.Stragglers: it.zombies = Mathf.Clamp(dead / 2, 2, 4); break;
                case Sort.Runner: it.zombies = power > 0.6f ? 2 : 1; break;
                case Sort.Shield: it.zombies = Mathf.Clamp(dead - 2, 3, 6); it.stalkers = 1; break;
                case Sort.Branch: it.thieves = 1 + (power > 0.3f ? Random.Range(0, 3) : 0); break;
                case Sort.Hanged: it.zombies = 2; break;
                case Sort.Thief: it.thieves = 1 + (power > 0.25f ? Random.Range(1, 3) : 0); break;
                case Sort.Gang: it.thieves = Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(3, 6, power) + Random.Range(-0.9f, 0.9f)), 3, 6); break;
                case Sort.Falselight: it.zombies = Random.Range(2, power > 0.5f ? 5 : 4); it.hiding = Hiding.Grave; break;
                default: it.wraiths = 1; it.zombies = Mathf.Min(dead, 6); it.hiding = Random.value < 0.5f ? Hiding.Grave : Hiding.Camp; break;
            }
        }

        /// The end of the way has four faces.
        static void Worst(Lair it)
        {
            switch (Random.Range(0, 4))
            {
                case 0:
                    it.Sort = Sort.StalkerPack; it.thieves = Random.Range(3, 5); it.stalkers = 1;
                    if (Random.value < 0.5f) it.fiends = 2; else it.wraiths = 1;
                    break;
                case 1: Fill(it, Sort.Siege, 1); it.stalkers = 1; break;
                case 2: Fill(it, Sort.Horde, 0.8f); it.fiends = 2; break;
                default: Fill(it, Sort.Mourner, 0.9f); it.thieves = 3; break;
            }
            // The castle is in sight: a last fight, not a wall.
            Trim(it, Mathf.Max(3, Mathf.CeilToInt(it.Size * 0.72f)));
            it.waves = Random.Range(1, 3);
        }

        /// Some set out against the king right now, from out of his sight. False while others attack.
        public bool Launch(Kind kind, int many = 1, bool behind = false)
        {
            if (Fighting || King.Instance == null || RoyalPath.Instance == null) return false;
            var it = new Lair { Sort = behind ? Sort.Behind : Sort.Pack };
            switch (kind)
            {
                case Kind.Thief: it.thieves = many; break;
                case Kind.Stalker: it.stalkers = many; it.Sort = Sort.Stalker; break;
                case Kind.Rootfiend: it.fiends = many; it.Sort = Sort.Trees; break;
                case Kind.Zombie: it.zombies = many; it.Sort = behind ? Sort.Stragglers : Sort.Horde; break;
                default: it.wraiths = 1; it.Sort = Sort.Wraith; break;
            }
            return Come(King.Instance, it, behind);
        }

        /// One of the great ones, with a name. It stands there and rises when somebody comes near, is struck, or when Creature.Challenge is called. See Creature.Slain, ChampionFell and ChampionRose. Null when there is none of that kind.
        public Creature Champion(Kind kind, Vector3 place, string name)
        {
            var creature = Take(kind, true);
            if (creature == null) return null;
            foreach (var other in lairs) other.dwellers.Remove(creature);
            Creature.OnGround(place, 4, out place);
            Vector3 way = King.Instance != null ? King.Instance.Position - place : Vector3.forward;
            creature.Lurk(place, way, new Band(), kind == Kind.Rootfiend ? Hiding.Usual : Hiding.Fog);
            creature.Crown(name);
            return creature;
        }

        /// Friends of a champion, from out of sight.
        internal void Help(Creature who)
        {
            var king = King.Instance;
            if (king == null || RoyalPath.Instance == null) return;
            bool dead = who.Kind == Kind.Zombie || who.Kind == Kind.Wraith;
            int at = RoyalPath.Instance.Nearest(who.Position), many = Random.Range(2, 4);
            for (int i = 0; i < many; i++)
            {
                if (!Place(at + Random.Range(10, 16) * (Random.value < 0.5f ? -1 : 1), 5, 4, 26, 0, out var place, 20) || Take(dead ? Kind.Zombie : Kind.Thief) is not Creature one) continue;
                foreach (var other in lairs) other.dwellers.Remove(one);
                one.Lurk(place, who.Position - place, new Band { sprung = true, runners = 0.3f }, Hiding.Fog);
                one.SetOut();
            }
        }

        /// The same with one of the sorts, as strong as it would be at a part of the way (0 to 1).
        public bool Launch(Sort sort, float power = 0.6f)
        {
            if (Fighting || King.Instance == null || RoyalPath.Instance == null) return false;
            var it = new Lair();
            Fill(it, sort, power);
            if (Tricky(sort)) return Trap(King.Instance, it);
            return Come(King.Instance, it, sort == Sort.Behind || sort == Sort.Stragglers);
        }

        // ---- Taking their places

        /// They are out there somewhere, on their way to him.
        bool Come(King king, Lair it, bool behind)
        {
            int hand = Random.value < 0.5f ? -1 : 1;
            it.At = king.PathIndex;
            it.Place = king.Position;
            it.Temper = Temper.Strike;
            it.peopled = it.Roused = it.Passed = true;
            it.peopledAt = it.rousedAt = Time.time;
            it.Band = new Band { sprung = true, patience = 5, later = Random.Range(3f, 8f), runners = it.Sort == Sort.Runner ? 1 : Random.Range(0, 0.15f + 0.3f * king.Progress) };
            for (int i = 0; i < it.fiends; i++) if (TreePlace(king.PathIndex + Random.Range(20, 29), out var place)) Join(it, Kind.Rootfiend, place, king, Hiding.Usual); else it.thieves += 2;
            Few(Kind.Thief, it.thieves, Hiding.Fog);
            Few(Kind.Stalker, it.stalkers, Hiding.Usual);
            for (int i = 0; i < it.zombies; i++)
                Few(Kind.Zombie, 1, Hiding.Fog);
            if (it.wraiths > 0) Join(it, Kind.Wraith, king.Position, king, Hiding.Usual);
            if (it.dwellers.Count == 0) return false;
            lairs.Add(it);
            return true;

            void Few(Kind kind, int many, Hiding how)
            {
                for (int i = 0; i < many; i++)
                {
                    // From so far that nobody can have seen them appear: they come along the road, or through the trees beside it.
                    bool slow = kind == Kind.Zombie;
                    int side = i % 4 == 3 ? -hand : hand, at = king.PathIndex + (behind ? -Random.Range(slow ? 13 : 18, slow ? 17 : 23) : Random.Range(19, 27));
                    if (Place(at, 6, behind ? 1 : 5, 24, behind ? 0 : side, out var place, slow && behind ? 20 : Unseen) || Place(at, 12, 1, 34, 0, out place, 24)) Join(it, kind, place, king, how);
                }
            }
        }

        void Join(Lair it, Kind kind, Vector3 place, King king, Hiding how)
        {
            var creature = Take(kind);
            if (creature == null) return;
            foreach (var other in lairs) other.dwellers.Remove(creature);
            creature.Lurk(place, king.Position - place, it.Band, how, it);
            if (!it.dwellers.Contains(creature)) it.dwellers.Add(creature);
            if (it.Roused) creature.Swear();
            if (how == Hiding.Fog) creature.SetOut();
        }

        /// They take their places while nobody can see it. Those who are badly hurt find fewer of them, except at the end.
        void People(King king, Lair it)
        {
            float well = Wellbeing();
            if (!it.last && well < 0.6f) Trim(it, well < 0.3f ? 1 : 3);
            it.peopled = true;
            it.peopledAt = Time.time;
            it.Band = new Band { patience = Random.Range(14f, 40f), later = Random.Range(3f, 9f), runners = it.Sort == Sort.Runner ? 1 : Random.Range(0, 0.15f + 0.3f * king.Progress) };
            if (Tricky(it.Sort)) { Bait(king, it); return; }
            float around = Random.Range(0f, 360f);
            int n = 0;
            for (int i = 0; i < it.wraiths; i++) At(Kind.Wraith, Hiding.Camp);
            for (int i = 0; i < it.stalkers; i++) At(Kind.Stalker, Hiding.Camp);
            for (int i = 0; i < it.thieves; i++) At(Kind.Thief, Hiding.Camp);
            for (int i = 0; i < it.zombies; i++) At(Kind.Zombie, it.hiding == Hiding.Camp || Random.value < 0.35f ? Hiding.Camp : it.hiding);
            for (int i = 0; i < it.fiends; i++) if (TreePlace(it.At, out var place)) Join(it, Kind.Rootfiend, place, king, Hiding.Usual);
            it.remains = LairRemains.Put(it);

            void At(Kind kind, Hiding how)
            {
                for (int tries = 0; tries < 6; tries++)
                {
                    float far = it.Scene == Scene.Fire || it.Scene == Scene.Feast ? Random.Range(1.1f, 1.7f) + tries * 0.3f : Random.Range(1.2f, it.Wide);
                    float angle = around + n * (360f / Mathf.Max(2, it.Size)) + Random.Range(-28f, 28f);
                    if (!Creature.OnGround(it.Place + Quaternion.Euler(0, angle, 0) * Vector3.forward * far, 1.2f, out var place)) continue;
                    bool taken = false;
                    foreach (var c in Creature.All) taken |= (c.Position - place).sqrMagnitude < 0.8f;
                    if (taken) continue;
                    n++;
                    Join(it, kind, place, king, how);
                    return;
                }
            }
        }

        /// Everybody back to sleep; nobody is near.
        static void Empty(Lair it)
        {
            foreach (var c in it.dwellers) if (c.Home == it && c.Lives) c.Sleep();
            it.dwellers.Clear();
            it.peopled = false;
            LairRemains.Take(it);
            PutAway(it);
        }

        /// A sleeping one. Bodies that nobody looks at are used again.
        Creature Take(Kind kind, bool always = false)
        {
            int awake = 0, spare = 0;
            Creature found = null;
            foreach (var c in pool)
            {
                if (c.gameObject.activeSelf && (c.Lives || c.Stirs)) awake++;
                else if (c.Kind == kind && c.Spare)
                {
                    // One that sleeps rather than a body, and any of them: not always the same faces first.
                    bool asleep = !c.gameObject.activeSelf;
                    if (found == null || asleep && found.gameObject.activeSelf) { found = c; spare = 1; }
                    else if (asleep && Random.Range(0, ++spare) == 0) found = c;
                }
            }
            if (found == null && always) foreach (var c in pool) if (c.Kind == kind && !c.IsChampion && !c.Met && c.State == CreatureState.Hidden && Life.Nearest(c.Position, 30) == null) found = c; // one that sleeps in a lair far off
            return awake < MostAwake || always ? found : null;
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
            if (dark.Count > 0) Brighten(now);
            if (king == null || path == null || path.Count < 2) return;
            // Later on the way they are stronger. Against the remains of an escort they are a little milder, but never harder against more or better men than the first fifteen: whoever pays for an army shall feel it.
            float escort = Mathf.InverseLerp(5, 15, Guard.All.Count);
            float trouble = Campaign.Travels ? Trouble(king.Progress) : AtHome;
            Fury = Mathf.Lerp(0.8f, 1.1f, trouble) * Mathf.Lerp(1, 1.4f, escort) * Boons.Wrath;
            Mercy = 0.95f / Mathf.Lerp(1, 1.4f, escort);
            Toughness = Mathf.Lerp(0.85f, 1.2f, trouble) * Boons.Wrath;
            Thickness = 1 / Mathf.Lerp(1, 1.35f, escort);
            if (king.PathIndex != kingWas) { kingWas = king.PathIndex; movedAt = now; }

            if (Journey.Over)
            {
                for (int i = Creature.All.Count - 1; i >= 0; i--) if (Creature.All[i].State != CreatureState.Hidden) Creature.All[i].Flee(); // one out of sight is gone at once
                if (Fighting) Finish(now);
                wantsDread = 0;
                return;
            }
            Vector3 friend = Eye != null ? eye.position + Vector3.down * 1.7f : king.Position;
            float near = 99;
            if (!Campaign.Travels) { Judge(king, now, near); return; } // at home only what gets into the castle counts
            for (int i = lairs.Count - 1; i >= 0; i--)
            {
                var it = lairs[i];
                float away = Walker.Flat(it.Place - friend).magnitude;
                Watch(king, path, it, friend, away, now);
                if (it.remains != null && away < 60) LairRemains.Flicker(it);
                if (!it.Cleared && !it.Found && it.peopled) near = Mathf.Min(near, away);
            }
            Judge(king, now, near);
            Fetch(king, now);
            if (now > omenAt) { omenAt = now + Random.Range(45f, 150f); if (!Fighting) Show((Omen)Random.Range(0, Omens), friend); }
            Hurry(king, now);
        }

        /// One lair, five times a second.
        void Watch(King king, RoyalPath path, Lair it, Vector3 friend, float away, float now)
        {
            int ahead = it.At - king.PathIndex;
            if (!it.peopled)
            {
                if (it.Cleared || it.Passed) return;
                if (ahead < -12) { it.Passed = true; return; }
                if (ahead > Ahead && away > 105 || !Room(it, ahead)) return;
                if (!InView(it.Place, 0.8f)) People(king, it);
                return;
            }
            it.Passed |= ahead < -14;
            int left = 0, home = 0;
            foreach (var c in it.dwellers) if (c.Home == it && (c.Lives && c.State != CreatureState.Fleeing || c.Stirs)) { left++; if (c.State == CreatureState.Hidden) home++; }
            if (it.Roused && !it.Passed && home == left && home > 0 && !it.Band.sprung) it.Roused = false; // they have lost him, and live on
            if (left == 0 && it.waves == 0 && now > it.peopledAt + 1)
            {
                if (!it.Cleared) Clear(king, it, ahead);
                if (it.remains != null && away > 50 && ahead < -20) LairRemains.Take(it);
                if (it.bow != null && away > 50 && ahead < -20) PutAway(it);
                return;
            }

            float gap = Walker.Flat(it.Place - king.Position).magnitude;
            if (!it.Roused)
            {
                it.Roused = it.Band.sprung;
                if (it.Moving) Wander(path, it);
                if ((it.Sort == Sort.Branch || it.Sort == Sort.Hanged) && !it.Found) Glimpse(it);
                if (!it.Found && away < 24 && !Tricky(it.Sort))
                    foreach (var c in it.dwellers) if (c.Lives && Walker.Flat(c.Position - friend).sqrMagnitude < 484 && InView(c.Position, 0.7f)) { Spot(it, c); break; }
                bool sets = (!Tricky(it.Sort) || it.Sort == Sort.Gang) && it.Temper == Temper.Strike || it.Temper == Temper.Roam ? gap < it.reach * Brews.Hush || ahead < 2 && gap < Mathf.Abs(it.Off) + 8 : it.Temper == Temper.Follow && ahead < -9;
                if (sets && !Pressed(it)) { it.Band.sprung = it.Roused = true; foreach (var c in it.dwellers) c.Swear(); }
                if (it.Roused) { it.rousedAt = now; it.waveAt = now + Random.Range(12f, 22f); }
                else if (it.Passed && gap > 55 && away > 45) Empty(it);
                return;
            }
            if (it.waves > 0 && now > it.waveAt && left <= 2 && gap < 60)
            {
                // Just when they think that it is over, unless they have had enough.
                it.waves--;
                it.waveAt = now + Random.Range(8f, 16f);
                if (Wellbeing() > 0.5f) Reinforce(it);
            }
            else if (left == 0 && gap >= 60) it.waves = 0;
            if (now > it.rousedAt + 200) foreach (var c in it.dwellers) if (c.Home == it) c.Flee();
        }

        /// Enough of them sleep to fill it. Otherwise it waits until others are dead or left behind, and does not count as empty.
        bool Room(Lair it, int ahead)
        {
            if (ahead < 32) return true;
            int awake = 0, men = 0, dead = 0;
            foreach (var c in pool)
                if (!c.Spare) awake++;
                else if (c.Kind == Kind.Thief) men++;
                else if (c.Kind == Kind.Zombie) dead++;
            return awake + it.Size <= MostAwake && men >= it.thieves && dead >= it.zombies;
        }

        /// Others already fight the escort: this lair waits a little, unless it is the last one.
        bool Pressed(Lair it)
        {
            if (it.last) return false;
            int busy = 0;
            foreach (var c in Creature.All) if (c.State == CreatureState.Attacking && c.Home != it) busy += c.Kind == Kind.Stalker || c.Kind == Kind.Rootfiend ? 3 : 1;
            return busy > 5;
        }

        /// Along the road towards the king, a little faster than one strolls.
        static void Wander(RoyalPath path, Lair it)
        {
            it.goes = Mathf.Max(1, it.goes - 0.7f * Beat / 2);
            int at = Mathf.FloorToInt(it.goes);
            Vector3 spot = Vector3.Lerp(path[at], path[at + 1], it.goes - at), way = path.Direction(at);
            float side = Mathf.Sin(it.goes * 0.21f + it.reach) * 6;
            spot += new Vector3(way.z, 0, -way.x) * side;
            it.Place = Vector3.MoveTowards(it.Place, spot, 1.1f * Beat);
            it.At = at;
            it.Off = side;
        }

        static int lessons;

        /// The commander sees them, and they do not see him yet.
        static void Spot(Lair it, Creature who)
        {
            Report(it);
            if (who.Wary >= 0.35f) return;
            Renown.Earn(3, "Lair found");
            if (lessons++ < 3) CommandScreen.Say(who.Asleep ? "They sleep. Go low, come close, strike first." : "They have not noticed you. Go low, strike first.");
        }

        static void Clear(King king, Lair it, int ahead)
        {
            it.Cleared = true;
            if (it.ByCommander == 0 || it.Passed || Tricky(it.Sort)) return;
            Cleared?.Invoke(it);
            if (ahead < 4 || it.Band.lost == 0) return;
            Renown.Earn(8 + 4 * it.Size, "Lair cleared before the king came");
            if (Arsenal.Instance != null) Arsenal.Instance.Give(3 + it.Size, 1);
            CommandScreen.Say("The lair is empty. The king can pass here.");
        }

        /// What the music hears, and what the commander is told.
        void Judge(King king, float now, float near)
        {
            int many = 0;
            float closest = float.MaxValue;
            Vector3 where = Vector3.zero;
            foreach (var c in Creature.All)
            {
                if (!c.Met || c.Threat.Hidden || !c.Lives || c.State != CreatureState.Attacking) continue;
                float away = Walker.Flat(c.Position - king.Position).magnitude, mine = Eye != null ? Walker.Flat(c.Position - eye.position).magnitude : 99;
                if (Mathf.Min(away, mine) > (CastleLife.Raided ? 90 : 45)) continue;
                many++;
                if (away < closest) { closest = away; where = c.Position; }
            }
            if (many > 0) quietAt = now + 2.5f;
            if (many > 0 && !Fighting)
            {
                Fighting = true;
                if (closest < 45 && !CastleLife.Raided) Tell(where, closest);
                Sprung?.Invoke(where);
            }
            else if (many == 0 && Fighting && now > quietAt) Finish(now);
            wantsDread = Fighting ? Mathf.Min(1, 0.65f + many * 0.07f) : near < 34 ? Mathf.Lerp(0.5f, 0.12f, near / 34) : 0;
        }

        /// From where they come, as he looks just now.
        static void Tell(Vector3 where, float away)
        {
            if (Eye == null) return;
            float angle = Vector3.SignedAngle(Walker.Flat(eye.forward), Walker.Flat(where - eye.position), Vector3.up), wide = Mathf.Abs(angle);
            CommandScreen.Say((away < 14 ? "They are close! " : "Something comes for the king! ") + (wide < 35 ? "Straight ahead." : wide > 140 ? "Behind you!" : angle > 0 ? "From the right!" : "From the left!"));
        }

        void Finish(float now)
        {
            Fighting = false;
            overAt = now;
            Over?.Invoke();
        }

        /// Something great happens there: the ordinary ones stay away, as long as nobody has woken them yet.
        internal void MakeRoom(int from, int to)
        {
            foreach (var it in lairs) if (!it.last && !it.peopled && it.At >= from && it.At <= to) it.Passed = true;
        }

        /// Whoever dawdles, leaves the king alone or lets his men scatter is not left in peace.
        void Hurry(King king, float now)
        {
            if (Fighting || KingAway || Adventures.Busy || Story.Plays || Brews.On(Brew.Hush) || king.PathIndex < first || now < overAt + 30 || king.Progress > wild.y || Wellbeing() < 0.5f) return;
            bool dawdles = now > Mathf.Max(movedAt, overAt) + restless, open = Open(king) && Random.value < 0.012f;
            if (!dawdles && !open) return;
            restless = Random.Range(70f, 140f);
            movedAt = overAt = now;
            // Those who live nearest have heard them for long enough.
            Lair next = null;
            foreach (var it in lairs) if (it.peopled && !it.Roused && !it.Cleared && !it.Passed && !Tricky(it.Sort) && (next == null || Mathf.Abs(it.At - king.PathIndex) < Mathf.Abs(next.At - king.PathIndex))) next = it;
            if (next != null && next.Temper != Temper.Watch) next.reach = 100;
            else Launch(Random.value < 0.4f ? Sort.Behind : Random.value < 0.5f ? Sort.Runner : Sort.Horde, king.Progress * 0.6f);
        }

        /// The second half of a band gets up from its own camp near by. Whoever found and cleared that one before has spared the king the rest of the fight.
        static void Reinforce(Lair it)
        {
            var kin = it.kin;
            if (kin == null || !kin.peopled || kin.Cleared || kin.Roused || kin.Left == 0) return;
            kin.Band.sprung = true;
            foreach (var c in kin.dwellers) c.Swear();
        }

        // ---- For the creatures

        /// Another lair to run to, where they still live.
        internal bool Next(Lair from, Vector3 place, float reach, out Lair to)
        {
            to = null;
            foreach (var it in lairs)
                if (it != from && !it.Cleared && !it.Passed && !it.Roused && it.fiends == 0 && !Tricky(it.Sort) && Walker.Flat(it.Place - place).magnitude is var away && away < reach && away > 12) { reach = away; to = it; }
            if (to != null && !to.peopled && King.Instance != null) People(King.Instance, to);
            return to != null && to.peopled;
        }

        /// A cry that the next lair hears too.
        internal void Call(Lair from, Vector3 place)
        {
            from.Band.sprung = true;
            foreach (var it in lairs) if (it != from && it.peopled && !it.Cleared && !Tricky(it.Sort) && Walker.Flat(it.Place - place).sqrMagnitude < 40 * 40) { it.Band.sprung = true; break; }
        }

        internal void Move(Creature who, Lair from, Lair to)
        {
            from?.dwellers.Remove(who);
            if (!to.dwellers.Contains(who)) to.dwellers.Add(who);
        }

        // ---- False signs

        void Show(Omen omen, Vector3 friend)
        {
            Vector3 from = friend + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(9f, 17f);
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
                case Omen.Groan:
                    Sounds.Play(Noise.ZombieCall, friend + (from - friend).normalized * Random.Range(18f, 26f), 1.6f);
                    break;
                default: // somebody stands out there, and then he does not
                    var one = Take(omen == Omen.Figure ? Kind.Zombie : Kind.Stalker);
                    if (one != null && EyePlace(friend, out var place)) one.Peek(place, friend, Random.Range(1.8f, 4.5f) + (omen == Omen.Figure ? 2 : 0));
                    else Sounds.Play(Noise.Rustle, from);
                    break;
            }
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

        /// One of the hideouts near a point of the path that nobody sees or stands near to. hand: 1 right, -1 left, 0 any.
        bool Place(int at, int spread, float nearest, float farthest, int hand, out Vector3 place, float apart = 8)
        {
            int low = Lower(at - spread), high = Lower(at + spread + 1), many = high - low;
            if (many > 0)
                for (int i = 0, start = Random.Range(0, many); i < many; i++)
                {
                    ref var h = ref hideouts[low + (start + i) % many];
                    float off = Mathf.Abs(h.off);
                    if (off < nearest || off > farthest || h.off * hand < 0 || !Free(h.place, 2.5f, apart)) continue;
                    place = h.place;
                    return true;
                }
            var path = RoyalPath.Instance;
            for (int i = 0; i < 12; i++)
            {
                int index = at + Random.Range(-spread, spread + 1);
                Vector3 way = path.Direction(index), right = new Vector3(way.z, 0, -way.x) * (hand != 0 ? hand : Random.value < 0.5f ? -1 : 1);
                if (Creature.OnGround(path[index] + right * Random.Range(nearest, farthest), 2, out place) && Free(place, 2.5f, apart)) return true;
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

        static bool Free(Vector3 place, float room, float apart = 8)
        {
            foreach (var c in Creature.All) if ((c.Position - place).sqrMagnitude < room * room) return false;
            return Life.Nearest(place, apart) == null && !InView(place, 0.7f);
        }

        /// Earth enough for a grave near the path. It may lie before everybody's eyes: there is nothing to see yet.
        static bool GravePlace(int at, float nearest, float farthest, out Vector3 place)
        {
            var path = RoyalPath.Instance;
            for (int i = 0; i < 14; i++)
            {
                int index = at + Random.Range(-3, 4);
                Vector3 way = path.Direction(index), right = new Vector3(way.z, 0, -way.x) * (Random.value < 0.5f ? -1 : 1);
                if (!Creature.OnGround(path[index] + right * Random.Range(nearest, farthest), 1, out place)) continue;
                if (NavMesh.FindClosestEdge(place, out var edge, NavMesh.AllAreas) && edge.distance < 0.5f) continue;
                bool taken = Life.Nearest(place, 4) != null;
                foreach (var c in Creature.All) taken |= (c.Position - place).sqrMagnitude < 3.2f;
                if (!taken) return true;
            }
            place = default;
            return false;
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
