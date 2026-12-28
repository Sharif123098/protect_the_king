using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What there is to find, to meet and to survive beside the attacks. Drawn up anew for every journey: about every two minutes something worth remembering, first quiet, then curious, then tense, two to four big moments, and relief at the resting places.
    /// Things are really there before they can be seen, and are noticed by their light or their sound. Nothing has to be done.
    [DefaultExecutionOrder(40)]
    public sealed class Adventures : MonoBehaviour
    {
        const float Beat = 0.2f;
        const int MostLights = 2, Late = 45; // points of the path for which a big moment waits for calm

        /// find: beside the road, may hold a piece of the seal. meeting: somebody. big: a moment for everybody.
        enum Sort { Find, Meeting, Big }
        readonly struct Kind
        {
            public readonly string name;
            public readonly Sort sort;
            public readonly bool holds;
            public readonly float from, likely; // part of the way from which it may happen
            public readonly Func<Adventure> make;
            public Kind(string name, Sort sort, bool holds, float from, float likely, Func<Adventure> make) { this.name = name; this.sort = sort; this.holds = holds; this.from = from; this.likely = likely; this.make = make; }
        }

        static readonly Kind[] kinds =
        {
            new Kind("Chest", Sort.Find, true, 0, 1.5f, () => new OldChest()),
            new Kind("Shrine", Sort.Find, false, 0, 1.1f, () => new Shrine()),
            new Kind("Grave", Sort.Find, true, 0.04f, 1.3f, () => new OldGrave()),
            new Kind("Camp", Sort.Find, true, 0, 1.1f, () => new LostCamp()),
            new Kind("Beacon", Sort.Find, false, 0.08f, 0.9f, () => new Beacon()),
            new Kind("Totem", Sort.Find, false, 0.12f, 1, () => new Totem()),
            new Kind("Lost", Sort.Meeting, true, 0, 1.3f, () => new LostSoul()),
            new Kind("Knight", Sort.Meeting, true, 0.05f, 1.1f, () => new WoundedKnight()),
            new Kind("Trader", Sort.Meeting, true, 0.08f, 1, () => new Trader()),
            new Kind("Ghost", Sort.Meeting, true, 0.1f, 1.1f, () => new GhostGuide()),
            new Kind("Company", Sort.Meeting, false, 0, 1.9f, () => new Company()),
            new Kind("Crone", Sort.Meeting, false, 0.04f, 1, () => new Crone()),
            new Kind("Hunt", Sort.Big, false, 0.07f, 1.2f, () => new Hunt()),
            new Kind("Champion", Sort.Big, false, 0.2f, 1.1f, () => new Champion()),
            new Kind("Storm", Sort.Big, false, 0.05f, 1, () => new Storm()),
            new Kind("Tree", Sort.Big, false, 0.06f, 1, () => new FallenTree()),
            new Kind("Procession", Sort.Big, false, 0.05f, 1, () => new Procession()),
            new Kind("BloodMoon", Sort.Big, false, 0.15f, 0.9f, () => new BloodMoon()),
            new Kind("Chase", Sort.Big, false, 0.1f, 1, () => new Chase())
        };

        sealed class Slot { public int at, tries; public Kind kind; public bool holds, roomy; }

        public static Adventures Instance { get; private set; }

        [SerializeField] Mesh[] made = new Mesh[0];
        [SerializeField] Mesh disc;
        [SerializeField] Material body, shine;

        readonly List<Slot> plan = new List<Slot>();
        readonly List<Adventure> running = new List<Adventure>();
        readonly Stack<GameObject> spare = new Stack<GameObject>();
        readonly Light[] lamps = new Light[MostLights];
        struct Gleam { public Vector3 at; public Color colour; public float size, strength, away; public bool lights; }
        readonly List<Gleam> gleams = new List<Gleam>(16);
        MaterialPropertyBlock tint;
        static readonly int colourId = Shader.PropertyToID("_Color"), boltId = Shader.PropertyToID("_PtkBolt");

        bool endRoomy;
        float nextBeat, boonAt, calmSince, breathAt, giveAt, helloAt;
        bool breathed, ended;
        Life mine, his;
        PlayerMovement legs;

        /// The commander: where his feet are.
        internal static Transform Player { get; private set; }
        internal static Vector3 Feet => Player != null ? Player.position + Vector3.down : Vector3.zero;
        /// Nobody attacks, and nobody has seen anything.
        public static bool Calm => !Journey.Over && !Guard.Alarmed && (Ambushes.Instance == null || !Ambushes.Instance.Fighting) && (King.Instance == null || King.Instance.State != KingState.Afraid);
        /// He stands on his own feet and has a hand free.
        internal static bool Free => !Choice.Open && !Journey.Over && (Cart.Instance == null || !Cart.Instance.Seated) && (Instance == null || Instance.mine == null || Instance.mine.Standing);
        /// How bright the lightning is right now, 0 to 1.
        internal static float Flash => Shader.GetGlobalVector(boltId).w;
        /// A big moment happens right now.
        internal static bool Busy { get { if (Instance != null) foreach (var a in Instance.running) if (a.Big && !a.Done) return true; return false; } }

        /// Makes the meshes; the builder saves them with those of the figures.
        public void Build(Material[] palette, Mesh glow)
        {
            body = palette[0];
            shine = palette[1];
            disc = glow;
            made = new Mesh[AdventureProps.Count];
            for (int i = 0; i < made.Length; i++)
            {
                made[i] = AdventureProps.Make((Prop)i);
                made[i].name = "Find " + (Prop)i;
                Figure.Meshes[made[i].name] = made[i];
            }
        }

        // ---- The plan

        void Awake()
        {
            Instance = this;
            Player = null;
            tint = new MaterialPropertyBlock();
            Boons.Clear();
            Saga.Open(Journey.Began > 0 || Game.Homeward);
            for (int i = 0; i < MostLights; i++)
            {
                var lamp = lamps[i] = new GameObject("Adventure Light").AddComponent<Light>();
                lamp.transform.SetParent(transform, false);
                lamp.type = LightType.Point;
                lamp.shadows = LightShadows.None;
                lamp.enabled = false;
            }
            new GameObject("Adventure Screen").AddComponent<AdventureScreen>();
        }

        void OnEnable() { Journey.Rested += OnRested; Journey.Ended += OnEnded; Journey.Revived += OnRevived; }
        void OnDisable() { Journey.Rested -= OnRested; Journey.Ended -= OnEnded; Journey.Revived -= OnRevived; }
        void OnRevived() => ended = false;
        void OnDestroy() { RoyalPath.Changed -= Replan; if (Instance == this) Instance = null; Choice.Close(); }

        void Start()
        {
            RoyalPath.Changed += Replan;
            Replan();
            calmSince = Time.time;
            helloAt = Time.time + (Journey.Began > 0 ? 3 : 7);
            boonAt = Time.time + 6;
        }

        /// Another road lies before the king, or the first one.
        void Replan()
        {
            if (RoyalPath.Instance == null) return;
            foreach (var one in running) one.Clear();
            running.Clear();
            DrawUp(RoyalPath.Instance.Count, Journey.Began);
        }

        /// The big moments first, then the rest between them at irregular distances.
        void DrawUp(int count, int from)
        {
            plan.Clear();
            int some = Mathf.Min(count, 2400), first = Mathf.Max(from + 24, Game.Homeward ? 34 : Mathf.RoundToInt(some * 0.064f)), last = count - Mathf.RoundToInt(some * 0.05f); // on a very long road the ends are no longer than on a long one
            var used = new int[kinds.Length];
            var lastly = new int[kinds.Length];
            for (int i = 0; i < lastly.Length; i++) lastly[i] = -9999;
            var fancy = new float[kinds.Length];
            for (int i = 0; i < fancy.Length; i++) fancy[i] = Random.Range(0.45f, 1.55f);
            // One about every eight to twelve minutes (the column makes some thirty points in one). The first comes early, before anybody thinks that he has seen it all.
            // A short road has fewer, but never less than two.
            var big = new List<int>();
            if (count < 1500) { int many = Mathf.Max(2, Mathf.RoundToInt(count / 300f)); for (int i = 0; i < many; i++) big.Add(Mathf.RoundToInt(Mathf.Lerp(0.1f, 0.86f, (i + Random.Range(0.12f, 0.8f)) / many) * count)); }
            else for (int at = Random.Range(145, 240); at < count - some * 0.16f; at += Random.Range(230, 370)) big.Add(at);
            foreach (int place in big) if (place > first + 20) Add(Sort.Big, place);

            int mark = first + Random.Range(0, 30), stage = Journey.StageOf(count);
            bool meeting = Random.value < 0.5f;
            float room = Mathf.Lerp(2.1f, 1, Mathf.InverseLerp(700, 1600, count)); // a short road is not crammed: five to seven to the mine
            while (mark < last)
            {
                int near = int.MaxValue;
                foreach (int place in big) if (Mathf.Abs(place - mark) < Mathf.Abs(near - mark)) near = place;
                if (near != int.MaxValue && Mathf.Abs(near - mark) < 36) { mark = near + Random.Range(37, 52); continue; } // relief after the storm
                int rest = Mathf.RoundToInt(mark / (float)stage) * stage;
                if (Mathf.Abs(mark - rest) < 9) mark = rest + 10;
                Add(meeting ? Sort.Meeting : Sort.Find, mark);
                meeting = Random.value < (meeting ? 0.22f : 0.62f);
                mark += Mathf.RoundToInt(Mathf.Lerp(32, 92, Random.value * Random.value * 0.6f + Random.value * 0.4f) * room);
            }
            // Where people live, somebody always sits at a fire.
            if (!Game.Homeward && count > 200) plan.Add(new Slot { at = count - 30, kind = System.Array.Find(kinds, k => k.name == "Company") });
            plan.Sort((a, b) => a.at.CompareTo(b.at));
            // The pieces of the seal that are still missing lie in different parts of what is left of the way.
            int missing = Mathf.Max(0, (Game.Homeward ? Saga.AllPieces : Saga.AllPieces - 1) - Saga.Pieces); // the last piece waits on the way home
            for (int i = 0; i < missing; i++)
            {
                float low = Mathf.Lerp(first, last, i / (float)missing), high = Mathf.Lerp(first, last, (i + 1f) / missing);
                Slot best = null;
                int n = 0;
                foreach (var slot in plan) if (slot.kind.holds && !slot.holds && slot.at >= low && slot.at < high && Random.Range(0, ++n) == 0) best = slot;
                if (best != null) best.holds = true; else PassOn(0);
            }
#if UNITY_EDITOR
            Debug.Log("Adventures on " + count + " points: " + plan.FindAll(s => s.kind.sort == Sort.Big).Count + " big, " + plan.FindAll(s => s.kind.sort != Sort.Big).Count + " small, " + Report());
#endif

            void Add(Sort sort, int place)
            {
                int pick = -1;
                float most = 0;
                for (int i = 0; i < kinds.Length; i++)
                {
                    if (kinds[i].sort != sort || place < kinds[i].from * some) continue;
                    // The longer ago the same thing happened, the better. A great moment comes back only when all the others have had their turn.
                    float ago = place - lastly[i], fresh = sort == Sort.Big ? Mathf.InverseLerp(500, 2200, ago) : Mathf.InverseLerp(40, 330, ago);
                    float worth = kinds[i].likely * fancy[i] / (1 + 0.5f * used[i]) * Mathf.Lerp(0.01f, 1, fresh * fresh) * Random.Range(0.25f, 1);
                    if (worth > most) { most = worth; pick = i; }
                }
                if (pick < 0) return;
                used[pick]++;
                lastly[pick] = place;
                plan.Add(new Slot { at = place, kind = kinds[pick] });
            }
        }

        /// A piece of the seal was left behind: it turns up in another place further on, if there is one.
        internal void PassOn(int after)
        {
            Slot best = null;
            int n = 0;
            foreach (var slot in plan) if (slot.kind.holds && !slot.holds && slot.at > after && Random.Range(0, ++n) == 0) best = slot;
            if (best != null) best.holds = true;
        }

        /// What waits further on, in words that are true. For letters and for those who know.
        internal string Rumour()
        {
            var king = King.Instance;
            if (king == null) return "Turn back.";
            foreach (var slot in plan)
                if (slot.at > king.PathIndex + 25)
                {
                    int far = (slot.at - king.PathIndex) * 2 / 50 * 50;
                    return "\"Some " + far + " paces on" + Hint(slot.kind.name) + (slot.holds ? " Somebody hid half a golden thing there." : "") + "\"";
                }
            return Game.Homeward ? "\"The castle is near. Do not trust the last trees.\"" : "\"It is not far any more. They are waiting for him there.\"";
        }

        static string Hint(string name)
        {
            switch (name)
            {
                case "Chest": return " an old chest stands beside the road. Look at it twice before you open it.";
                case "Shrine": return " there is a shrine. Kneel there. It helped me, for a while.";
                case "Grave": return " lies a grave that does not keep still.";
                case "Camp": return " others camped. I heard them scream.";
                case "Beacon": return " stands a beacon. They hate its light. If only I had lit it!";
                case "Totem": return " they put up a pole of skulls. Break it, or they grow strong.";
                case "Lost": return " somebody cries in the wood. It is no trick.";
                case "Knight": return " a knight in blue sat down to rest. I fear that he still sits there.";
                case "Trader": return " a man without a face sells good arrows.";
                case "Ghost": return " a light wants to be followed. If it hums, go. If it whispers, do not.";
                case "Crone": return " an old woman knows two ways. Listen to her.";
                case "Company": return " good people sit at a fire. Eat with them, if they are still there.";
                case "Hunt": return " something walks round you before it comes. Count its steps.";
                case "Champion": return " one waits that has a name. Strike where it glows.";
                case "Storm": return " I saw them in the lightning. Only in the lightning.";
                case "Tree": return " the trees do not fall by themselves.";
                case "Procession": return " the dead cross the road. Stand still, and lower your blade.";
                case "BloodMoon": return " the moon turns red. Everything counts double then.";
                default: return " you have to run. Do not look back.";
            }
        }

        // ---- By name, for tests

        /// Lets it begin near the king at once.
        public bool Begin(string name)
        {
            if (King.Instance == null || RoyalPath.Instance == null) return false;
            if (name == "Boon") { Saga.Owed = true; boonAt = Time.time; calmSince = Time.time - 10; return true; }
            if (name == "Rest") { OnRested(); return true; }
            if (name.StartsWith("Choose")) { int card = name.Length > 6 ? name[6] - '0' : 0; if (!Choice.Open) return false; if (card == 0) Choice.Leave(); else Choice.Choose(card - 1); return true; }
            if (name == "Piece") { FoundPiece(Feet); return true; }
            if (name == "Finale") { Finale(true); return true; }
#if UNITY_EDITOR
            if (name == "Report") { System.IO.File.AppendAllText("Temp/ptk_adventures.txt", Time.time.ToString("0") + "  " + Report() + "\n"); return true; }
            if (name == "Flash") { foreach (var one in running) if (one is Storm storm) storm.Hurry(); return true; }
            if (name == "Face") { foreach (var one in running) if (one.Big) Player.rotation = Quaternion.LookRotation(Walker.Flat(one.Spot - Player.position)); return true; }
            if (name.StartsWith("Visit")) return running.Count > 0 && Visit((running.FindLast(a => a.Big) ?? running[running.Count - 1]).Spot, name.Length > 6 ? float.Parse(name.Substring(6), System.Globalization.CultureInfo.InvariantCulture) : 3.2f);
#endif
            string which = null;
            int cut = name.IndexOf(':');
            if (cut > 0) { which = name.Substring(cut + 1); name = name.Substring(0, cut); }
            foreach (var kind in kinds)
                if (kind.name == name)
                {
                    var one = kind.make();
                    one.Which = which;
                    for (int i = 0; i < 8; i++) if (Set(one, King.Instance.PathIndex + (one.Big ? 0 : 7 + i), true)) return true;
                }
            return false;
        }

        /// What is planned and what is there, for tests.
        public string Report()
        {
            var words = new System.Text.StringBuilder("traitor " + Saga.Name + ", pieces " + Saga.Pieces + ", rests " + Saga.Rests + ", boon waits " + Saga.Owed + ", time x" + Time.timeScale + ", arm " + Boons.Arm + " skin " + Boons.Skin + " wrath " + Boons.Wrath + " fog " + Boons.Lifted + ", boons");
            for (int i = 0; i < 12; i++) if (Saga.Has((Boon)i) > 0) words.Append(' ').Append((Boon)i);
            words.Append(", plan:");
            foreach (var slot in plan) words.Append(' ').Append(slot.kind.name).Append(slot.holds ? "* " : " ").Append(slot.at).Append(',');
            foreach (var one in running) words.Append(" | ").Append(one.GetType().Name).Append(" at ").Append(one.At).Append(one.Done ? " done" : "");
            return words.ToString();
        }

#if UNITY_EDITOR
        /// Puts the commander so many metres before a place, on the side of the road.
        bool Visit(Vector3 place, float away)
        {
            var path = RoyalPath.Instance;
            int beside = path.Nearest(place, King.Instance.PathIndex, 40);
            Vector3 off = Walker.Flat(path[beside] - place);
            off = (off.magnitude > 2 ? off.normalized : -path.Direction(beside)) * away;
            Creature.OnGround(place + off, 2, out var there);
            var body = Player.GetComponent<CharacterController>();
            body.enabled = false;
            Player.SetPositionAndRotation(there + Vector3.up * 1.1f, Quaternion.LookRotation(Walker.Flat(place - there)));
            body.enabled = true;
            return true;
        }
#endif

        bool Set(Adventure one, int at, bool forced)
        {
            one.Host = this;
            one.At = at;
            one.Forced = forced;
            if (!one.Prepare()) { one.Clear(); return false; }
            running.Add(one);
            return true;
        }

        /// Another adventure that grows out of one.
        internal bool Follow(Adventure one, int at) => Set(one, at, true);

        // ---- On the way

        void Update()
        {
            gleams.Clear();
            fires.Clear();
            var king = King.Instance;
            var path = RoyalPath.Instance;
            if (king == null || path == null) return;
            if (Player == null)
            {
                var found = GameObject.FindWithTag("Player");
                if (found == null) return;
                Player = found.transform;
                found.TryGetComponent(out mine);
                found.TryGetComponent(out legs);
                king.TryGetComponent(out his);
            }
            float now = Time.time, dt = Time.deltaTime;
            if (now >= nextBeat) { Think(king, path, now, now - nextBeat + Beat); nextBeat = now + Beat; }
            if (Journey.Over) return;
            for (int i = running.Count - 1; i >= 0; i--) running[i].Frame(dt, now);
        }

        void LateUpdate() => Shine();
        /// For a picture that is taken outside of the frame.
        public void Draw() => Shine();

        void Think(King king, RoyalPath path, float now, float dt)
        {
            Boons.Reckon(Mathf.Min(dt, 1));
            if (Journey.Over) return;
            if (mine != null) mine.Skin = Boons.Skin;
            if (his != null) his.Skin = Boons.Mail;
            bool calm = Calm;
            if (!calm) calmSince = now;
            Gifts(now);
            if (!Campaign.Travels) { helloAt = now + 7; return; }

            if (Story.Plays) { if (helloAt > 0) helloAt = now + 3; return; }
            if (helloAt > 0 && now > helloAt && calm) { helloAt = 0; Hello(); }
            if (Saga.Owed && calm && now > boonAt && now > calmSince + 1.5f && !Controls.Held(Act.Use) && !Busy) OfferBoon();
            if (Game.Homeward && !Saga.Finale && ToEnd(path, king) < 0.13f && ToEnd(path, king) > 0.05f && calm && !Busy) Finale(false);

            for (int i = running.Count - 1; i >= 0; i--)
            {
                var one = running[i];
                one.Beat(now);
                bool gone = one.Done && !one.Lingers || king.PathIndex > one.At + 30 && !one.Stays;
                if (!gone || Player != null && one.Seen()) continue;
                if (one.Holds) PassOn(king.PathIndex + 30);
                one.Clear();
                running.RemoveAt(i);
            }

            // Great moments keep the ordinary enemies off that part of the way, well before anybody comes there.
            if (Ambushes.Instance != null)
            {
                foreach (var slot in plan) if (!slot.roomy && slot.kind.sort == Sort.Big && slot.at < king.PathIndex + 80) { slot.roomy = true; Ambushes.Instance.MakeRoom(slot.at - 10, slot.at + 34); }
                if (Game.Homeward && !endRoomy && ToEnd(path, king) < 0.17f) { endRoomy = true; int count = path.Count, some = Mathf.Min(count, 2400); Ambushes.Instance.MakeRoom((int)(count - some * 0.138f), (int)(count - some * 0.1f)); }
            }

            if (plan.Count == 0) return;
            var next = plan[0];
            int ahead = next.at - king.PathIndex;
            bool big = next.kind.sort == Sort.Big;
            if (ahead > (big ? 0 : 46)) return;
            if (big)
            {
                if (Busy) { next.at = king.PathIndex + 25; plan.Sort((a, b) => a.at.CompareTo(b.at)); return; }
                if (king.State != KingState.Walking || now < calmSince + 5 || Choice.Open || Cart.Instance != null && Cart.Instance.Stuck) { if (ahead < -Late) plan.RemoveAt(0); return; }
            }
            plan.RemoveAt(0);
            var it = next.kind.make();
            it.Holds = next.holds;
            if (Set(it, big ? king.PathIndex : next.at, false)) return;
            // No room there: a little further on.
            if (++next.tries < 6) { next.at += 5; plan.Add(next); plan.Sort((a, b) => a.at.CompareTo(b.at)); }
            else if (!big && next.kind.name != kinds[0].name) { plan.Add(new Slot { at = next.at + 5, kind = kinds[0], holds = next.holds }); plan.Sort((a, b) => a.at.CompareTo(b.at)); } // a chest needs little room
            else if (next.holds) PassOn(king.PathIndex + 30);
        }

        /// How much of the way is left, as a part of a road that is not longer than 2400 points.
        static float ToEnd(RoyalPath path, King king) => (path.Count - king.PathIndex) / (float)Mathf.Min(path.Count, 2400);

        /// The boons that give something all the time.
        void Gifts(float now)
        {
            if (mine == null || !mine.Standing) return;
            if (Saga.Has(Boon.LastBreath) > 0 && !breathed && mine.Share < 0.22f)
            {
                breathed = true;
                mine.Heal(mine.Full * 0.5f);
                Sounds.Play(Noise.Chime, 0.9f);
                AdventureScreen.Tell("Your last breath was not the last one.", 3);
            }
            if (now < giveAt) return;
            giveAt = now + 2;
            if (Saga.Has(Boon.Healer) > 0 && mine.Share < 1) mine.Heal(mine.Full * 0.011f * Saga.Has(Boon.Healer));
            if (Saga.Has(Boon.OldComrades) > 0) foreach (var life in Life.All) if (life.Who == Who.Guard && life.Standing && life.Share < 1) life.Heal(life.Full * 0.012f * Saga.Has(Boon.OldComrades));
            if (Saga.Has(Boon.FullQuiver) > 0 && Arsenal.Instance != null && now > breathAt) { breathAt = now + 14f / Saga.Has(Boon.FullQuiver); Arsenal.Instance.Give(1, Random.value < 0.3f ? 1 : 0); }
        }

        // ---- The thread

        void Hello()
        {
            if (Journey.Began > 0) { AdventureScreen.Aim(Task()); return; }
            AdventureScreen.Tell(Game.Homeward ? "Now bring the king home. Somebody wants him dead tonight." : Campaign.Now.Task + ".", 5.5f);
            if (Saga.Best > 0) AdventureScreen.Tell("Journeys won: " + Saga.Won + "    Best renown: " + Saga.Best + "    Old relics: " + Saga.Relics + " of " + Saga.AllRelics, 5);
            AdventureScreen.Aim("Look beside the road: lights and sounds are worth a few steps");
        }

        static string Task() => Saga.Pieces >= Saga.AllPieces ? Game.Homeward ? "The seal is whole. Bring it to the castle." : "The seal is whole. First the errand, then the traitor." : "Pieces of the broken seal: " + Saga.Pieces + " of " + Saga.AllPieces;

        void OnRested()
        {
            Saga.Rests++;
            breathed = false;
            foreach (var one in running) one.Rested();
            Sounds.Play(Noise.Chime, 0.8f);
            AdventureScreen.Tell("A resting place. All wounds are closed.", 3);
            foreach (string line in Saga.Tale()) AdventureScreen.Tell(line);
            AdventureScreen.Aim(Task());
            // Seven or eight boons on each way: on a very long road not every resting place teaches something.
            int every = RoyalPath.Instance != null && Game.LongNight ? Mathf.Max(1, Mathf.RoundToInt(RoyalPath.Instance.Count / 2200f)) : 1;
            if (Saga.Rests % every == 0 && Saga.Learned < 25) { Saga.Owed = true; boonAt = Time.time + 9; }
            Saga.Keep();
        }

        void OfferBoon()
        {
            var three = Saga.Offer();
            bool shown = Choice.Ask("What the road has taught you", "It stays with you until this journey ends.", false, card =>
            {
                if (!Saga.Owed) return;
                Saga.Owed = false;
                Saga.Take(three[card]);
                Saga.Keep();
                AdventureScreen.Tell(Saga.NameOf(three[card]) + ".", 2.5f, true);
            }, Saga.NameOf(three[0]), Saga.WordsOf(three[0]), Saga.NameOf(three[1]), Saga.WordsOf(three[1]), Saga.NameOf(three[2]), Saga.WordsOf(three[2]));
            if (!shown) boonAt = Time.time + 1;
        }

        internal void FoundPiece(Vector3 place)
        {
            if (Saga.Pieces >= Saga.AllPieces) return;
            Saga.Pieces++;
            Sounds.Play(Noise.Chime, 1);
            Renown.Earn(30, "A piece of the seal");
            AdventureScreen.Tell(Saga.Pieces == 1 ? "A piece of the king's broken seal! Someone filed a mark into it: " + Saga.Mark + "." : Saga.Pieces == 2 ? "The second piece of the seal. It fits." : "The last piece. The seal is whole, and it names the traitor.", 5);
            AdventureScreen.Aim(Task());
            if (Saga.Pieces == Saga.AllPieces) { Boons.Cast(Power.Arm, 1.1f, 99999); AdventureScreen.Tell("King: \"" + Saga.Name + ". I knew it. They will hear of it at the castle.\"", 5); }
        }

        /// Shortly before the castle it shows what the pieces were good for.
        void Finale(bool forced)
        {
            Saga.Finale = true;
            if (Saga.Pieces >= Saga.AllPieces)
            {
                // The garrison knows the seal.
                Sounds.Play(Noise.Horn, 1);
                Boons.Cast(Power.Wrath, 0.62f, 99999);
                Boons.Cast(Power.Lifted, 0.6f, 600);
                HealAll(1);
                if (Arsenal.Instance != null) Arsenal.Instance.Give(99, 99);
                Renown.Earn(80, "The traitor is named");
                AdventureScreen.Tell("The horns of the castle! They have seen the seal and light every fire for you.", 5);
                return;
            }
            AdventureScreen.Tell(Saga.Pieces == 0 ? "A horn, behind you. Somebody knows exactly where you are." : "The traitor still has friends out here. One of them has a name.", 4.5f);
            var hunter = new Champion { Sent = true };
            if (!Follow(hunter, King.Instance.PathIndex) && Ambushes.Instance != null) Ambushes.Instance.Launch(Ambushes.Sort.StalkerPack, 0.8f);
        }

        void OnEnded(Outcome how)
        {
            if (ended) return;
            ended = true;
            Choice.Close();
            AdventureScreen.Hush();
            bool won = how == Outcome.Won, best = Saga.Close(won);
            foreach (var one in running) one.Clear();
            running.Clear();
            foreach (var lamp in lamps) lamp.enabled = false;
            if (!won) return;
            AdventureScreen.Tell(Saga.Ending(), 14);
            if (best) AdventureScreen.Tell("Never before did anybody earn so much renown: " + Renown.Points + ".", 8);
        }

        // ---- What they find

        /// Something out of a chest or a hand. worth: 1 is an ordinary find.
        internal void Loot(Vector3 place, float worth, string why, ref bool holds)
        {
            Renown.Earn(Mathf.RoundToInt(12 * worth * Boons.Luck), why);
            if (holds) { holds = false; FoundPiece(place); return; }
            Sounds.Play(Noise.Chime, 0.7f);
            if (Random.value < 0.13f * worth * Boons.Luck)
            {
                string relic = Saga.FindRelic();
                if (relic != null) { AdventureScreen.Tell("An old relic: " + relic + ". It stays with you, also on later journeys.", 5); return; }
            }
            var arms = Arsenal.Instance;
            float dice = Random.value;
            if (dice < 0.4f || mine == null || mine.Share > 0.8f && dice < 0.7f) { if (arms != null) arms.Give(Mathf.RoundToInt(7 * worth), Mathf.RoundToInt(3 * worth)); CommandScreen.Say(dice < 0.2f ? "Arrows and dry powder" : "A quiver, hardly used"); }
            else if (dice < 0.7f) { mine.Heal(mine.Full * 0.45f * worth); CommandScreen.Say("Bandages and strong wine"); }
            else if (dice < 0.85f) { Boons.Cast(Power.Arm, 1.2f, 150, "The oil on your blade is used up"); CommandScreen.Say("Oil for the blade: it bites deeper for a while"); }
            else { foreach (var life in Life.All) if (life.Who == Who.Guard && life.Standing) life.Heal(life.Full * 0.35f); CommandScreen.Say("Bread and salve. Your men thank you."); }
        }

        /// The commander is hurt. share: by that part of what he has left, which nothing softens and which never kills.
        internal void Hurt(float much, Vector3 from, bool share = false)
        {
            if (mine == null || !mine.Standing) return;
            if (!share) { mine.TakeHit(Mathf.Min(much, mine.Health - 1), from); return; } // nobody dies of a find alone
            var soft = mine.Softens;
            mine.Softens = null;
            mine.Skin = 1; // back again with the next beat
            mine.TakeHit(mine.Health * much, from);
            mine.Softens = soft;
        }

        /// Closes that part of all wounds, and lifts up the fallen.
        internal void HealAll(float share, bool raise = true)
        {
            if (raise) for (int i = Guard.Fallen.Count - 1; i >= 0; i--) Guard.Fallen[i].Life.Heal(Guard.Fallen[i].Life.Full * 0.7f);
            foreach (var life in Life.All) if (life.Standing) life.Heal(life.Full * share);
        }

        /// The commander runs.
        internal bool Runs => legs != null && legs.Running;

        /// Two eyes in the dark that look at him. gap: half the distance between them.
        internal void Eyes(Vector3 at, Color colour, float size, float gap, float strength)
        {
            var eye = Ambushes.Eye;
            if (eye == null) return;
            Vector3 aside = Vector3.Cross(Vector3.up, Walker.Flat(at - eye.position).normalized) * gap;
            Glow(at + aside, colour, size, strength, false);
            Glow(at - aside, colour, size, strength, false);
        }

        /// It has waited long enough: goes back to its place, or into the dark.
        internal void Away(Creature it) { if (it != null && it.Lives) it.Flee(); }

        NightMoods moods;
        NightMoods Moods => moods != null ? moods : moods = FindAnyObjectByType<NightMoods>();
        internal void Turn(NightMood mood) { if (Moods != null) Moods.Turn(mood); }
        internal void Lightning() { if (Moods != null) Moods.Strike(); }

        /// The guard nearest to a place who is awake.
        internal static Guard NearestMan(Vector3 place)
        {
            Guard best = null;
            float least = 40 * 40;
            foreach (var guard in Guard.All)
            {
                if (guard.Life == null || !guard.Life.Standing) continue;
                float away = (guard.Position - place).sqrMagnitude;
                if (away < least) { least = away; best = guard; }
            }
            return best;
        }

        // ---- Things

        internal GameObject Take(Prop what, Vector3 at, Quaternion turn, bool solid)
        {
            GameObject one = null;
            while (one == null && spare.Count > 0) one = spare.Pop();
            if (one == null)
            {
                one = new GameObject("Find");
                one.transform.SetParent(transform, false);
                one.AddComponent<MeshFilter>();
                var skin = one.AddComponent<MeshRenderer>();
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.receiveShadows = false;
                skin.lightProbeUsage = LightProbeUsage.Off;
                skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
                one.AddComponent<BoxCollider>();
            }
            int i = (int)what;
            if (made.Length < AdventureProps.Count) System.Array.Resize(ref made, AdventureProps.Count);
            var mesh = made[i] != null ? made[i] : made[i] = AdventureProps.Make(what);
            one.GetComponent<MeshFilter>().sharedMesh = mesh;
            var stuff = what == Prop.Bolt ? shine : Ambushes.Stuff;
            var look = one.GetComponent<MeshRenderer>();
            look.sharedMaterial = stuff != null ? stuff : body;
            look.enabled = true;
            var box = one.GetComponent<BoxCollider>();
            box.enabled = solid;
            if (solid) { box.center = mesh.bounds.center; box.size = Vector3.Scale(mesh.bounds.size, new Vector3(0.8f, 1, 0.8f)); }
            one.transform.SetParent(transform, false);
            one.transform.localScale = Vector3.one;
            one.transform.SetPositionAndRotation(at, turn);
            one.SetActive(true);
            return one;
        }

        /// Another find or a lair lies too near.
        internal bool Near(Vector3 place, Adventure self)
        {
            foreach (var one in running) if (one != self && one.At > 0 && one.Stands(place, 13)) return true;
            if (Ambushes.Instance != null) foreach (var lair in Ambushes.Instance.Lairs) if (!lair.Cleared && !lair.Moving && Walker.Flat(lair.Place - place).sqrMagnitude < 121) return true;
            return false;
        }

        internal void Give(GameObject one) { if (one == null) return; one.SetActive(false); spare.Push(one); }

        /// Shines for this frame only: a glow in the fog, and real light if it is one of the nearest. strength: 1 is a candle or lantern, 3 a big fire.
        internal void Glow(Vector3 at, Color colour, float size, float strength, bool lights = true)
        {
            var eye = Ambushes.Eye;
            if (eye == null || strength <= 0.01f) return;
            gleams.Add(new Gleam { at = at, colour = colour, size = size, strength = strength * NightLights.Left(at), away = (at - eye.position).magnitude, lights = lights });
        }

        /// Size, strength and whiteness of the discs one over the other that make a soft glow.
        static readonly Vector3[] rings = { new Vector3(1.2f, 0.055f, 0), new Vector3(0.68f, 0.09f, 0), new Vector3(0.33f, 0.17f, 0.12f), new Vector3(0.085f, 0.6f, 0.45f) };

        /// Tongues of fire for this frame: soft discs that rise, grow narrow and go out. size: about the height in metres.
        internal void Fire(Vector3 at, float size)
        {
            if (size > 0.02f) fires.Add(new Vector4(at.x, at.y, at.z, size));
        }

        readonly List<Vector4> fires = new List<Vector4>(4);

        void Burn(Transform eye)
        {
            const int tongues = 11;
            foreach (var fire in fires)
            {
                Vector3 at = fire, to = at - eye.position;
                float size = fire.w, away = to.magnitude, left = Mathf.Clamp01(1.3f - away / Mathf.Clamp(FogWeather.VisibleDistance * 1.8f, 30, 80));
                if (left <= 0) continue;
                var turn = Quaternion.LookRotation(Walker.Flat(to).sqrMagnitude > 0.01f ? Walker.Flat(to) : Vector3.forward);
                for (int i = 0; i < tongues; i++)
                {
                    float age = (Time.time * (1.15f + i % 3 * 0.22f) + i * 0.618f) % 1, wave = Mathf.Sin(Time.time * 3.1f + i * 2.4f + age * 3);
                    float wide = size * (0.3f - 0.21f * age) * (1 + 0.15f * wave);
                    var colour = Color.Lerp(new Color(1, 0.72f, 0.26f), new Color(0.95f, 0.2f, 0.05f), age * 1.2f);
                    colour.a = left * 0.36f * Mathf.Min(1, age * 7) * (1 - age);
                    tint.SetColor(colourId, colour);
                    var place = at + turn * new Vector3(size * (0.26f * Mathf.Sin(i * 2.4f) * (1 - age) + 0.05f * wave), size * (0.1f + 0.85f * age), 0);
                    Graphics.RenderMesh(new RenderParams(shine) { matProps = tint, shadowCastingMode = ShadowCastingMode.Off }, disc, 0, Matrix4x4.TRS(place, turn, new Vector3(wide, wide * (1.7f + age), 1)));
                }
            }
        }

        void Shine()
        {
            var eye = Ambushes.Eye;
            int lit = 0;
            if (eye != null)
            {
                Burn(eye);
                gleams.Sort(Nearer);
                float far = FogWeather.VisibleDistance;
                foreach (var g in gleams)
                {
                    // A light is seen through the fog when what it shines on is not yet.
                    float left = Mathf.Clamp01(1.15f - g.away / Mathf.Clamp(far * 2.1f, 34, 95));
                    if (left <= 0) continue;
                    var turn = Quaternion.LookRotation(g.at - eye.position);
                    float flicker = 0.86f + 0.2f * Mathf.PerlinNoise(Time.time * 5, g.at.x);
                    float grows = g.size * (1 + g.away * 0.025f), strong = left * flicker * Mathf.Min(1, g.strength);
                    for (int i = 0; i < rings.Length; i++)
                    {
                        var colour = Color.Lerp(g.colour, Color.white, rings[i].z);
                        colour.a = strong * rings[i].y;
                        tint.SetColor(colourId, colour);
                        float size = rings[i].x * grows;
                        Graphics.RenderMesh(new RenderParams(shine) { matProps = tint, shadowCastingMode = ShadowCastingMode.Off }, disc, 0, Matrix4x4.TRS(g.at, turn, Vector3.one * size));
                    }
                    if (g.lights && lit < MostLights && g.away < 42)
                    {
                        var lamp = lamps[lit++];
                        lamp.enabled = true;
                        lamp.transform.position = g.at + Vector3.up * 0.15f;
                        lamp.color = g.colour;
                        lamp.range = 5 + 3.2f * g.strength;
                        lamp.intensity = 1.5f * g.strength * flicker * Mathf.Clamp01((42 - g.away) / 8);
                    }
                }
            }
            for (; lit < MostLights; lit++) if (lamps[lit].enabled) lamps[lit].enabled = false;
        }

        static readonly Comparison<Gleam> Nearer = (a, b) => a.away.CompareTo(b.away);
    }

    /// Something the commander can do at a place: one press, or holding for some seconds.
    sealed class Deed
    {
        readonly string what;
        readonly float seconds;
        string words;
        bool touch;
        public float Done { get; private set; }

        public Deed(string what, float seconds = 0) { this.what = what; this.seconds = seconds; }

        /// Call it in every frame. True in the frame in which it is done.
        public bool Do(Vector3 place, float reach, bool calm = false)
        {
            float dt = Time.deltaTime;
            Vector3 to = Walker.Flat(place - Adventures.Feet);
            var eye = Ambushes.Eye;
            bool can = Adventures.Free && eye != null && to.sqrMagnitude < reach * reach && Mathf.Abs(place.y - Adventures.Feet.y) < 2.2f && (to.sqrMagnitude < 0.6f || Vector3.Dot(Walker.Flat(eye.forward).normalized, to.normalized) > 0.35f) && (!calm || Adventures.Calm);
            if (words == null || touch != Controls.Touch) { touch = Controls.Touch; words = seconds > 0 ? Controls.TellHold(Act.Use, what) : Controls.Tell(Act.Use, what); }
            if (!can || !Prompts.Offer(words, seconds > 0 ? Done : -1, 1)) { Done = Mathf.Max(0, Done - dt * 0.5f); return false; }
            if (seconds <= 0) return Controls.Down(Act.Use);
            if (!Controls.Held(Act.Use)) { Done = Mathf.Max(0, Done - dt * 0.5f); return false; }
            WorkHands.ForDeed(what, place, Done);
            Done += dt / seconds;
            if (Done < 1) return false;
            Done = 0;
            return true;
        }
    }

    /// One adventure: finds its ground, puts its things there, runs, and takes them away again.
    abstract class Adventure
    {
        public Adventures Host;
        /// The point of the path beside it.
        public int At;
        /// A test wants it here and now: it need not be out of sight.
        public bool Forced;
        /// One of its forms, for tests; null: by chance.
        public string Which;
        /// It holds a piece of the seal.
        public bool Holds;
        public bool Done { get; protected set; }
        /// It is over, but what is left of it stays until nobody sees it.
        public virtual bool Lingers => false;
        /// It goes along with the king.
        public virtual bool Stays => false;
        public virtual bool Big => false;

        protected Vector3 Place;
        protected readonly List<GameObject> things = new List<GameObject>();
        float voiceAt;

        /// Finds its place and is there. False: there is no room.
        public abstract bool Prepare();
        /// Every frame.
        public abstract void Frame(float dt, float now);
        /// Five times a second.
        public virtual void Beat(float now) { }
        /// The king has reached a resting place.
        public virtual void Rested() { }
        public virtual void Clear() { foreach (var one in things) Host.Give(one); things.Clear(); }

        // ---- Tools

        protected static King King => King.Instance;
        protected static float Reach(Vector3 place) => Walker.Flat(place - Adventures.Feet).magnitude;
        protected static bool Dice(float chance) => Random.value < chance;

        public Vector3 Spot => Place;
        public bool Stands(Vector3 near, float within) => things.Count > 0 && Walker.Flat(Place - near).sqrMagnitude < within * within;

        /// Somebody near enough could still see it.
        public virtual bool Seen() => things.Count > 0 && Reach(Place) < Mathf.Min(FogWeather.VisibleDistance + 6, 60);

        protected Transform Put(Prop what, Vector3 at, float yaw = 0, bool solid = false)
        {
            var one = Host.Take(what, at, Quaternion.Euler(0, yaw, 0), solid);
            things.Add(one);
            return one.transform;
        }

        protected static float Yaw(Vector3 way) => Quaternion.LookRotation(Walker.Flat(way).sqrMagnitude > 0.0001f ? Walker.Flat(way) : Vector3.forward).eulerAngles.y;
        /// Turned towards the road.
        protected float ToRoad => Yaw(RoyalPath.Instance[RoyalPath.Instance.Nearest(Place, At, 20)] - Place);

        /// Is heard now and then while the commander is in reach.
        protected void Hear(Noise noise, Vector3 at, float volume, float from, float to, float now)
        {
            if (now < voiceAt) return;
            voiceAt = now + Random.Range(from, to);
            if (Reach(at) < 75) Sounds.Play(noise, at, volume);
        }

        static NavMeshPath way;

        /// Level, walkable ground beside the road, reachable, away from trees, rocks, water, lairs and other finds, and out of sight.
        protected bool Find(int at, float nearest, float farthest, float room, out Vector3 place)
        {
            var path = RoyalPath.Instance;
            way ??= new NavMeshPath();
            for (int i = 0; i < 34; i++)
            {
                int index = Mathf.Clamp(at + Random.Range(-4, 5), 2, path.Count - 3);
                Vector3 along = path.Direction(index), right = new Vector3(along.z, 0, -along.x) * (Random.value < 0.5f ? 1 : -1);
                if (!Creature.OnGround(path[index] + right * Random.Range(nearest, farthest), 2.5f, out place)) continue;
                float off = Walker.Flat(place - path[path.Nearest(place, index, 24)]).magnitude;
                if (off < nearest - 0.4f || off > farthest + 3) continue;
                if (NavMesh.FindClosestEdge(place, out var edge, NavMesh.AllAreas) && edge.distance < room) continue;
                if (!Physics.Raycast(place + Vector3.up * 1.5f, Vector3.down, out var ground, 3, ~(1 << 2), QueryTriggerInteraction.Ignore) || ground.normal.y < 0.93f || Mathf.Abs(ground.point.y - place.y) > 0.5f) continue;
                if (Physics.Raycast(ground.point + Vector3.up * 14, Vector3.down, out var roof, 20, ~(1 << 2), QueryTriggerInteraction.Ignore) && roof.point.y > ground.point.y + 0.6f) continue; // not in a barn
                if (Physics.CheckSphere(ground.point + Vector3.up * (room + 0.45f), room, ~(1 << 2), QueryTriggerInteraction.Ignore)) continue;
                if (NightLights.Beside(ground.point, 1 + room) || Host.Near(ground.point, this) || !Forced && Ambushes.InView(ground.point, 1)) continue;
                if (!NavMesh.CalculatePath(place, path[index], NavMesh.AllAreas, way) || way.status != NavMeshPathStatus.PathComplete) continue;
                place = ground.point;
                At = path.Nearest(place, index, 24);
                return true;
            }
            place = default;
            return false;
        }

        /// Down to the ground.
        protected static Vector3 Ground(Vector3 place) => Physics.Raycast(place + Vector3.up * 2, Vector3.down, out var hit, 6, ~(1 << 2), QueryTriggerInteraction.Ignore) ? hit.point : place;

        /// The nearest guard looks there and says something.
        protected static void Remark(Vector3 place, params string[] lines)
        {
            var man = Adventures.NearestMan(place);
            if (man == null) return;
            man.Startled(place, Random.Range(1.5f, 3.5f));
            Speech.Say(man, lines[Random.Range(0, lines.Length)], 0.5f);
        }

        /// Everybody near looks there.
        protected static void Startle(Vector3 place, float reach = 32)
        {
            foreach (var guard in Guard.All) if ((guard.Position - place).sqrMagnitude < reach * reach && Random.value < 0.75f) guard.Startled(place, Random.Range(1.2f, 3));
        }

        protected static void Attack(Ambushes.Sort sort, float power) { if (Ambushes.Instance != null) Ambushes.Instance.Launch(sort, power); }

        protected static float Danger => King != null ? King.Progress : 0.3f;
    }
}
