using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What somebody does in a room of the castle or at a small place in its yard.
    public enum HouseDeed : byte { Stand, Eat, Bread, Feast, Drink, Merry, Chat, Cards, Read, Write, Knit, Knead, Listen, Dice, Fiddle, Drum, Flute, Lute, Jig, Clap, Hammer, Sweep, Stir, Chop, Tend, Pray, Warm, Stroll, Chase, Argue, Wrestle, Watch, Paint, Juggle, Cuddle, Rock, Shine, Grumble, Fork, Tell, Cheer }

    /// What a place is. The people talk about it.
    public enum HouseHaunt : byte { Mess, Kitchen, Bakery, Barracks, Armoury, Chapel, Dance, Alchemist, Nursery, Maps, Treasury, Workshop, Cellar, Laundry, Library, Tavern, Weavers, Infirmary, Guards, Bedroom, Council, Painter, Barn, Stairs, Roof, Market, Garden, Play, Show, Yard }

    /// The people who live in the walls and at the small places of the yard. There are only a few dozen of them for hundreds of seats:
    /// whoever is needed near the commander is dressed and set down there before he can see it, all others sleep. Rooms far from him are not drawn, their windows shine instead.
    [DefaultExecutionOrder(66)] // before Figure draws them
    public sealed partial class HouseLife : MonoBehaviour
    {
        [Serializable] public struct Seat { public Vector3 at, other; public float yaw, high; public Role role; public HouseDeed deed; public Held held; public short place, number; }
        [Serializable] public struct Place { public Vector3 middle; public float wakes; public bool inside; public HouseHaunt haunt; public short first, count; public GameObject inner, panes; public Vector3 food; }

        [SerializeField] Seat[] seats = new Seat[0];
        [SerializeField] Place[] places = new Place[0];
        [SerializeField] Figure[] people = new Figure[0];
        [SerializeField] Role[] roles = new Role[0];
        [SerializeField] MeshRenderer[] things = new MeshRenderer[0]; // three for each: right hand, left hand, chest
        [SerializeField] Mesh[] props = new Mesh[0]; // in the order of Prop
        [SerializeField] Transform[] balls = new Transform[0];
        [SerializeField] Vector3[] doors = new Vector3[0]; // where they run to
        [SerializeField] Vector3[] lampsAt = new Vector3[0]; // one for each room, so that the lamps of the castle light those who live there
        [SerializeField] Color[] lampsLook = new Color[0];

        public enum Prop { None, Spoon, Mug, Fan, Card, Book, Quill, Wool, Brush, Palette, Rag, Helmet, Fiddle, Bow, Drum, Flute, Lute }

        public static HouseLife Instance { get; private set; }

        enum Way { Stays, Flees, Gone, Returns }

        sealed class Body
        {
            public Figure figure; public Transform self; public Role role; public int seat = -1, index; public Way way;
            public Vector3 at; public float yaw, wait, looksUntil; public bool sits, back; public int strokes;
            public Vector3[] path; public int corners, corner;
        }

        Body[] all;
        int[] whose; // which body has a seat, -1: nobody
        bool[] awake, fed;
        float[] away; // how far each place is, stairs counted
        float[] talksAt; int[] speaker; float[] laughs;
        Transform player; CharacterController legs; PlayerMovement movement;
        NavMeshPath path;
        AudioSource band;
        int most, active, turn, asks, closest = -1;
        float looksAt, noiseAt, greetAt, wordsAt, biteAt = -1, runAt;
        bool scared;
        string eats, drinks, last;

        public void Assign(Seat[] seats, Place[] places, Figure[] people, Role[] roles, MeshRenderer[] things, Mesh[] props, Transform[] balls, Vector3[] doors)
        { this.seats = seats; this.places = places; this.people = people; this.roles = roles; this.things = things; this.props = props; this.balls = balls; this.doors = doors; }

        public void Lamps(Vector3[] at, Color[] look) { lampsAt = at; lampsLook = look; }

        void Awake()
        {
            Instance = this;
            var lanterns = FindAnyObjectByType<CastleLanterns>(FindObjectsInactive.Include);
            if (lanterns != null) lanterns.More(lampsAt, lampsLook, 1.1f);
            path = new NavMeshPath();
            all = new Body[people.Length];
            for (int i = 0; i < all.Length; i++) { all[i] = new Body { figure = people[i], self = people[i].transform, role = roles[i], index = i, path = new Vector3[20] }; people[i].gameObject.SetActive(false); }
            whose = new int[seats.Length]; for (int i = 0; i < whose.Length; i++) whose[i] = -1;
            awake = new bool[places.Length]; away = new float[places.Length]; fed = new bool[places.Length]; talksAt = new float[places.Length]; speaker = new int[places.Length]; laughs = new float[places.Length];
            foreach (var one in balls) one.gameObject.SetActive(false);
        }

        void Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found == null) { enabled = false; return; }
            player = found.transform; legs = found.GetComponent<CharacterController>(); movement = found.GetComponent<PlayerMovement>();
            most = Mathf.Min(all.Length, Controls.Touch ? 16 : 32);
            eats = Controls.Tell(Act.Use, "take a bite"); drinks = Controls.Tell(Act.Use, "take a mug");
            band = new GameObject("House Music").AddComponent<AudioSource>();
            band.transform.SetParent(transform, false);
            band.playOnAwake = false; band.loop = true; band.spatialBlend = 1; band.dopplerLevel = 0; band.rolloffMode = AudioRolloffMode.Linear; band.minDistance = 3; band.maxDistance = 26; band.priority = 70; band.volume = 0;
        }

        void OnEnable() => Campaign.Turned += Turned;
        void OnDisable() => Campaign.Turned -= Turned;
        void OnDestroy() { if (Instance == this) Instance = null; }
        void Turned(Phase to) { if (to == Phase.Castle && fed != null) Array.Clear(fed, 0, fed.Length); }

        // ---------------------------------------------------------------- Every frame

        void Update()
        {
            float now = Time.time, dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0) { if (band.isPlaying) band.Pause(); return; }
            Vector3 me = player.position + Vector3.down; // his feet
            if (now >= looksAt) { looksAt = now + 0.25f; Look(me); }
            Fill();
            Music(now, dt);
            if (active == 0) return;
            bool danger = CastleLife.Raided || CastleLife.Home && (Guard.Alarmed || Gatehouse.Danger);
            if (danger != scared) Alarm(danger, now);
            runAt += dt;
            Vector3 push = Vector3.zero;
            Body near = null; float least = 3.2f * 3.2f;
            for (int i = 0; i < all.Length; i++)
            {
                var one = all[i];
                if (one.seat < 0) continue;
                Move(one, now, dt);
                Vector3 off = Walker.Flat(me - one.at);
                float far = off.sqrMagnitude;
                if (Mathf.Abs(me.y - one.at.y) > 1.6f) continue;
                if (far < least && one.way == Way.Stays) { least = far; near = one; }
                if (far < 0.34f && far > 0.0001f) { far = Mathf.Sqrt(far); push += off / far * (0.58f - far); }
            }
            if (push != Vector3.zero && legs != null && legs.enabled) legs.Move(Vector3.ClampMagnitude(push * 6, 2.5f) * dt);
            if (scared || Story.Plays || Choice.Open || CastleDrama.Plays) return;
            if (near != null) Greet(near, now);
            Food(now, me);
            Noises(now);
        }

        /// Which places are near enough to live, and which rooms are drawn.
        void Look(Vector3 me)
        {
            closest = -1; float least = 999;
            int toggles = 0;
            for (int i = 0; i < places.Length; i++)
            {
                ref var place = ref places[i];
                float up = Mathf.Abs(me.y - place.middle.y), far = Walker.Flat(me - place.middle).magnitude, away = this.away[i] = far + (place.inside ? Mathf.Max(0, up - 1.5f) * 2.2f : up * 0.6f);
                if (far + up < least) { least = far + up; closest = i; }
                bool was = awake[i];
                awake[i] = away < place.wakes + (was ? 5 : 0);
                if (place.inner == null) continue;
                bool shown = place.inner.activeSelf, wants = away < (shown ? 34 : 29);
                if (shown == wants || toggles > 2) continue;
                toggles++;
                place.inner.SetActive(wants);
                if (place.panes != null) place.panes.SetActive(!wants);
            }
            asks = (asks + 1) % 8;
            if (asks == 0) for (int k = 0; k < whose.Length; k++) if (whose[k] == -2) whose[k] = -1;
            for (int i = 0; i < all.Length; i++) { var one = all[i]; if (one.seat >= 0 && !awake[seats[one.seat].place]) Dismiss(one); }
        }

        /// One more in every frame, the nearest place first. If nobody is left, somebody far away has to come.
        void Fill()
        {
            int best = -1; float least = float.MaxValue;
            for (int i = 0; i < places.Length; i++)
            {
                if (!awake[i] || scared && !places[i].inside || away[i] >= least) continue;
                int first = places[i].first, end = first + places[i].count;
                for (int k = first; k < end; k++) if (whose[k] == -1) { least = away[i]; best = k; break; }
            }
            if (best < 0) return;
            int found = -1, from = best * 7 % all.Length;
            if (active < most)
                for (int hard = 0; hard < 2 && found < 0; hard++)
                    for (int k = 0; k < all.Length; k++) { var one = all[(from + k) % all.Length]; if (one.seat < 0 && Fits(one.role, seats[best].role, hard == 1)) { found = one.index; break; } }
            if (found < 0)
            {
                float farthest = least + 7;
                foreach (var one in all) { if (one.seat < 0 || !Fits(one.role, seats[best].role, active < most)) continue; float far = away[seats[one.seat].place]; if (far > farthest) { farthest = far; found = one.index; } }
                if (found >= 0) Dismiss(all[found]);
            }
            if (found < 0) { whose[best] = -2; return; } // nobody left of this kind; asked again a little later
            SitDown(all[found], best);
        }
        static bool Fits(Role has, Role wants, bool loosely) => has == wants || loosely && Grown(has) && Grown(wants);
        static bool Grown(Role role) => role == Role.Villager || role == Role.Peasant || role == Role.Worker;

        void SitDown(Body one, int seat)
        {
            whose[seat] = one.index; one.seat = seat; one.way = Way.Stays; one.back = false; active++;
            Home(one, out one.at, out one.yaw);
            one.self.SetPositionAndRotation(one.at, Quaternion.Euler(0, one.yaw, 0));
            one.sits = false; one.wait = Time.time + Random.Range(0f, 4f); one.looksUntil = 0;
            one.figure.gameObject.SetActive(true);
            Dress(one);
        }

        void Dismiss(Body one)
        {
            one.figure.Revel(Revel.None, 0); one.figure.Rest(); one.figure.LookAhead(); one.figure.Hold(Held.None);
            if (one.sits) { one.figure.GetUp(); one.sits = false; }
            Things(one, Prop.None, Prop.None, Prop.None);
            if (seats[one.seat].deed == HouseDeed.Juggle) foreach (var ball in balls) ball.gameObject.SetActive(false);
            one.figure.gameObject.SetActive(false);
            whose[one.seat] = -1; one.seat = -1; active--;
        }

        void Home(Body one, out Vector3 at, out float yaw)
        {
            ref var seat = ref seats[one.seat];
            at = seat.at; yaw = seat.yaw;
            if (seat.high > 0) at += Quaternion.Euler(0, yaw, 0) * Vector3.forward * 0.42f;
            if (seat.deed == HouseDeed.Chase) Circle(seat, out at, out yaw);
            if (!places[seat.place].inside) at.y = Land(at);
        }

        static float Land(Vector3 at) { var land = Terrain.activeTerrain; return land != null ? land.SampleHeight(at) + land.transform.position.y : at.y; }

        void Things(Body one, Prop right, Prop left, Prop chest)
        {
            void Set(int slot, Prop what)
            {
                var skin = things[one.index * 3 + slot];
                if (skin.enabled != (what != Prop.None)) skin.enabled = what != Prop.None;
                if (what != Prop.None) skin.GetComponent<MeshFilter>().sharedMesh = props[(int)what];
            }
            Set(0, right); Set(1, left); Set(2, chest);
            if (chest == Prop.None) return;
            var part = things[one.index * 3 + 2].transform;
            if (chest == Prop.Fiddle) part.SetLocalPositionAndRotation(FigureMotion.FiddleAt, Quaternion.LookRotation(FigureMotion.FiddleWay, Vector3.up));
            else if (chest == Prop.Drum) part.SetLocalPositionAndRotation(FigureMotion.DrumAt, Quaternion.identity);
            else part.SetLocalPositionAndRotation(FigureMotion.LuteAt, Quaternion.LookRotation(FigureMotion.LuteWay, Vector3.forward));
        }

        /// Gives him what he needs and begins his work.
        void Dress(Body one)
        {
            ref var seat = ref seats[one.seat];
            var figure = one.figure;
            figure.Rest();
            figure.Hold(seat.held);
            Prop right = Prop.None, left = Prop.None, chest = Prop.None;
            switch (seat.deed)
            {
                case HouseDeed.Eat: right = Prop.Spoon; break;
                case HouseDeed.Feast: case HouseDeed.Drink: right = Prop.Mug; break;
                case HouseDeed.Cards: left = Prop.Fan; right = Prop.Card; break;
                case HouseDeed.Read: left = Prop.Book; break;
                case HouseDeed.Write: right = Prop.Quill; break;
                case HouseDeed.Knit: left = Prop.Wool; break;
                case HouseDeed.Paint: right = Prop.Brush; left = Prop.Palette; break;
                case HouseDeed.Shine: right = Prop.Rag; left = Prop.Helmet; break;
                case HouseDeed.Fiddle: chest = Prop.Fiddle; right = Prop.Bow; break;
                case HouseDeed.Drum: chest = Prop.Drum; break;
                case HouseDeed.Flute: right = Prop.Flute; break;
                case HouseDeed.Lute: chest = Prop.Lute; break;
            }
            Things(one, right, left, chest);
            switch (seat.deed)
            {
                case HouseDeed.Hammer: figure.Work(Gesture.Hammer); break;
                case HouseDeed.Sweep: figure.Work(Gesture.Sweep); break;
                case HouseDeed.Stir: figure.Work(Gesture.Stir); break;
                case HouseDeed.Chop: figure.Work(Gesture.Chop); break;
                case HouseDeed.Tend: figure.Work(Gesture.Tend); break;
                case HouseDeed.Pray: figure.Work(Gesture.Pray); break;
                case HouseDeed.Warm: figure.Work(Gesture.WarmHands); break;
                case HouseDeed.Fork: figure.Work(Gesture.Fork); break;
                case HouseDeed.Watch: if (seat.role != Role.Guard && seat.role != Role.Child) figure.Work(Gesture.CrossArms); break;
            }
            one.strokes = figure.Strokes;
        }

        // ---------------------------------------------------------------- What they do

        void Move(Body one, float now, float dt)
        {
            if (one.way == Way.Gone) return;
            ref var seat = ref seats[one.seat];
            if (one.way != Way.Stays) { Run(one, now, dt); one.self.SetPositionAndRotation(one.at, Quaternion.Euler(0, one.yaw, 0)); return; }
            if (seat.high > 0 && !one.sits && !scared) { one.sits = true; one.figure.Sit(new Vector3(0, seat.high, -0.42f), false); }
            if (scared) return;
            if (seat.deed == HouseDeed.Stroll) { Stroll(one, now, dt); one.self.SetPositionAndRotation(one.at, Quaternion.Euler(0, one.yaw, 0)); return; }
            if (seat.deed == HouseDeed.Chase)
            {
                Circle(seat, out var at, out float yaw);
                if (Walker.Flat(player.position - at).sqrMagnitude < 0.9f && Mathf.Abs(player.position.y - 1 - at.y) < 1.6f) runAt -= dt; // he stands in the way: they wait for him
                else { if (!places[seat.place].inside) at.y = Land(at); one.at = at; one.yaw = yaw; }
                one.self.SetPositionAndRotation(one.at, Quaternion.Euler(0, one.yaw, 0));
                return;
            }
            Behave(one, ref seat, now);
        }

        void Circle(in Seat seat, out Vector3 at, out float yaw)
        {
            Vector3 off = seat.at - seat.other;
            float r = Walker.Flat(off).magnitude, a = Mathf.Atan2(off.x, off.z) + (Mathf.Repeat(runAt, 26) > 21 ? 0 : 0) + runAt * 2.5f / Mathf.Max(0.5f, r);
            float wide = r + 0.18f * Mathf.Sin(runAt * 0.9f + seat.number * 2);
            at = seat.other + new Vector3(Mathf.Sin(a) * wide, off.y, Mathf.Cos(a) * wide);
            yaw = a * Mathf.Rad2Deg + 90;
        }

        /// To and fro between two places, with a look around at each of them.
        void Stroll(Body one, float now, float dt)
        {
            ref var seat = ref seats[one.seat];
            if (now < one.wait) return;
            Vector3 to = one.back ? seat.at : seat.other, way = to - one.at;
            Vector3 flat = Walker.Flat(way);
            float speed = seat.role == Role.Child ? 1.5f : seat.role == Role.Elder ? 0.85f : 1.15f, step = speed * dt;
            Vector3 him = Walker.Flat(player.position - one.at);
            if (him.sqrMagnitude < 0.9f && Vector3.Dot(him, flat) > 0 && Mathf.Abs(player.position.y - 1 - one.at.y) < 1.6f) return; // waits politely
            if (flat.magnitude < 0.08f)
            {
                one.back = !one.back; one.wait = now + Random.Range(2.5f, 7f);
                one.figure.Play(seat.role == Role.Guard ? Gesture.LookAround : Random.value < 0.5f ? Gesture.LookAround : Gesture.Nod);
                return;
            }
            one.yaw = Mathf.MoveTowardsAngle(one.yaw, Yaw(flat), dt * 210);
            if (Mathf.Abs(Mathf.DeltaAngle(one.yaw, Yaw(flat))) > 50) return; // turns first
            one.at += flat.normalized * Mathf.Min(step, flat.magnitude);
            one.at.y = places[seat.place].inside ? Mathf.MoveTowards(one.at.y, to.y, dt * 0.6f) : Land(one.at);
        }

        void Behave(Body one, ref Seat seat, float now)
        {
            var figure = one.figure;
            int p = seat.place;
            float beat = now / SoundForge.ReelBeat;
            bool laughing = now < laughs[p];
            switch (seat.deed)
            {
                case HouseDeed.Eat: figure.Revel(Revel.Meal, now); break;
                case HouseDeed.Bread: figure.Revel(Revel.Bread, now); break;
                case HouseDeed.Feast: figure.Revel(Revel.Feast, now); break;
                case HouseDeed.Drink: figure.Revel(Revel.Drink, now * 0.5f, laughing ? 2 : 1); break;
                case HouseDeed.Merry: figure.Revel(Revel.Laugh, now); break;
                case HouseDeed.Cards: figure.Revel(Revel.Cards, now); break;
                case HouseDeed.Read: figure.Revel(Revel.Read, now); break;
                case HouseDeed.Write: figure.Revel(Revel.Write, now); break;
                case HouseDeed.Knit: figure.Revel(Revel.Knit, now); break;
                case HouseDeed.Knead: figure.Revel(Revel.Knead, now); break;
                case HouseDeed.Listen: figure.Revel(Revel.Listen, now); break;
                case HouseDeed.Dice: figure.Revel(Revel.Dice, now * 1.6f, (Mathf.FloorToInt(now * 0.2f) & 1) == (seat.number & 1) ? 1 : 0); break;
                case HouseDeed.Fiddle: figure.Revel(Revel.Fiddle, beat); break;
                case HouseDeed.Drum: figure.Revel(Revel.Drum, beat); break;
                case HouseDeed.Flute: figure.Revel(Revel.Flute, beat); break;
                case HouseDeed.Lute: figure.Revel(Revel.Lute, beat); break;
                case HouseDeed.Jig: figure.Revel(Revel.Jig, beat); break;
                case HouseDeed.Clap: figure.Revel(Revel.Clap, beat); break;
                case HouseDeed.Argue: figure.Revel(Revel.Argue, now, 1 + (seat.number & 1)); break;
                case HouseDeed.Wrestle: figure.Revel(Revel.Wrestle, now, (seat.number & 1) == 0 ? 1 : -1); figure.Join(true, seat.other + new Vector3(0.09f * Mathf.Sin(now * 0.9f), 0, 0.05f * Mathf.Sin(now * 1.7f))); break;
                case HouseDeed.Paint: figure.Revel(Revel.Paint, now); break;
                case HouseDeed.Juggle: Juggle(one, now); break;
                case HouseDeed.Cuddle: figure.Revel(Revel.Cuddle, now, (seat.number & 1) == 0 ? -1 : 1); break;
                case HouseDeed.Rock: figure.Revel(Revel.Rock, now); break;
                case HouseDeed.Shine: figure.Revel(Revel.Shine, now); break;
                case HouseDeed.Grumble: figure.Revel(Revel.Grumble, now); break;
                case HouseDeed.Chat: figure.Revel(laughing && speaker[p] != one.seat ? Revel.Laugh : Revel.None, now, 0.8f); Chat(one, p, now); break;
                case HouseDeed.Cheer: if (now > one.wait) { one.wait = now + Random.Range(3f, 8f); figure.Play(Random.value < 0.4f ? Gesture.Cheer : Random.value < 0.6f ? Gesture.Clap : Gesture.Point); } break;
                case HouseDeed.Tell: if (now > one.wait) { one.wait = now + Random.Range(3f, 6f); figure.Play(telling[Random.Range(0, telling.Length)]); } break;
                case HouseDeed.Watch: case HouseDeed.Stand: if (now > one.wait) { one.wait = now + Random.Range(6f, 15f); figure.Play(Random.value < 0.6f ? Gesture.LookAround : Gesture.Nod); } break;
                case HouseDeed.Hammer: case HouseDeed.Chop: if (figure.Strokes != one.strokes) { one.strokes = figure.Strokes; Sounds.Play(seat.deed == HouseDeed.Chop || places[p].haunt == HouseHaunt.Workshop ? Noise.WoodHit : Noise.SteelHit, one.at + Vector3.up, 0.35f); } break;
            }
            if (one.looksUntil > 0 && now > one.looksUntil) { one.looksUntil = 0; figure.LookAhead(); }
        }

        static readonly Gesture[] telling = { Gesture.Talk, Gesture.Point, Gesture.Talk, Gesture.Hush, Gesture.Beckon, Gesture.LookAround };

        /// Somebody speaks, the others look at him, and sometimes they all laugh.
        void Chat(Body one, int p, float now)
        {
            if (now > talksAt[p])
            {
                speaker[p] = one.seat; talksAt[p] = now + Random.Range(3.4f, 6.5f);
                one.figure.LookAhead(); one.looksUntil = 0;
                one.figure.Play(Random.value < 0.75f ? Gesture.Talk : Random.value < 0.5f ? Gesture.Point : Gesture.Nod);
                if (Random.value < 0.3f) { laughs[p] = now + 5.5f; talksAt[p] = now + 6; }
                return;
            }
            if (speaker[p] == one.seat || one.looksUntil > now) return;
            int who = whose[speaker[p]];
            if (who >= 0 && speaker[p] >= places[p].first && speaker[p] < places[p].first + places[p].count) { one.figure.LookAt(all[who].at + Vector3.up * (all[who].sits ? 1.15f : 1.5f)); one.looksUntil = now + Random.Range(1.5f, 4f); }
        }

        void Juggle(Body one, float now)
        {
            const float Turn = 0.92f; // seconds until a hand throws again
            float t = now / Turn;
            one.figure.Revel(Revel.Juggle, t);
            if (one.looksUntil > now) one.figure.LookAhead();
            Vector3 right = one.figure.Hand(true), left = one.figure.Hand(false);
            for (int i = 0; i < balls.Length; i++)
            {
                if (!balls[i].gameObject.activeSelf) balls[i].gameObject.SetActive(true);
                // Each ball flies one and a half turns from hand to hand: three balls, two hands.
                float k = Mathf.Repeat(t / 1.5f + i / 3f, 2), f = Mathf.Repeat(k, 1);
                Vector3 from = k < 1 ? right : left, to = k < 1 ? left : right;
                float fly = Mathf.Clamp01(f / 0.72f); // the rest of the time it lies in the hand
                balls[i].position = Vector3.Lerp(from, to, fly) + Vector3.up * (0.05f + 0.72f * 4 * fly * (1 - fly));
            }
        }

        // ---------------------------------------------------------------- When it becomes dangerous

        void Alarm(bool danger, float now)
        {
            scared = danger;
            foreach (var one in all)
            {
                if (one.seat < 0) continue;
                bool inside = places[seats[one.seat].place].inside, guard = one.role == Role.Guard;
                one.figure.Revel(Revel.None, now); one.figure.LookAhead(); one.looksUntil = 0;
                if (danger)
                {
                    one.figure.Rest(); one.figure.Hold(guard ? seats[one.seat].held : Held.None); Things(one, Prop.None, Prop.None, Prop.None);
                    if (one.sits) { one.sits = false; one.figure.GetUp(); }
                    if (guard) { one.figure.SetAlert(true); continue; }
                    if (inside) { one.figure.Work(Gesture.Cower); continue; }
                    one.way = Way.Flees; one.corners = 0; one.wait = now + Random.Range(0.1f, 1.1f);
                }
                else
                {
                    if (guard) one.figure.SetAlert(false);
                    if (inside) { Dress(one); continue; }
                    one.figure.gameObject.SetActive(true);
                    one.way = Way.Returns; one.corners = 0; one.wait = now + Random.Range(2f, 8f);
                }
            }
            foreach (var ball in balls) ball.gameObject.SetActive(false);
            if (danger && closest >= 0 && !places[closest].inside) Sounds.Play(Noise.ManShout, places[closest].middle + Vector3.up, 0.6f);
        }

        /// Into the nearest door, and out of it again when it is over.
        void Run(Body one, float now, float dt)
        {
            if (now < one.wait) return;
            if (one.corners == 0)
            {
                Vector3 to;
                if (one.way == Way.Returns) Home(one, out to, out _);
                else { to = one.at; float least = float.MaxValue; foreach (var door in doors) { float far = (door - one.at).sqrMagnitude; if (far < least) { least = far; to = door; } } }
                if (!NavMesh.SamplePosition(one.at, out var from, 7, NavMesh.AllAreas) || !NavMesh.SamplePosition(to, out var there, 4, NavMesh.AllAreas) || !NavMesh.CalculatePath(from.position, there.position, NavMesh.AllAreas, path)) { Arrive(one); return; }
                one.corners = path.GetCornersNonAlloc(one.path); one.corner = one.corners > 1 ? 1 : 0;
                if (one.corners == 0) { Arrive(one); return; }
            }
            float step = (one.way == Way.Flees ? one.role == Role.Elder ? 2.1f : 3.3f + one.index % 4 * 0.15f : 1.4f) * dt;
            Vector3 way = Walker.Flat(one.path[one.corner] - one.at);
            if (way.magnitude <= Mathf.Max(step, 0.1f)) { if (++one.corner >= one.corners) Arrive(one); return; }
            one.yaw = Mathf.MoveTowardsAngle(one.yaw, Yaw(way), dt * 420);
            one.at += way.normalized * step;
            one.at.y = Land(one.at);
        }

        void Arrive(Body one)
        {
            one.corners = 0;
            if (one.way == Way.Flees) { one.way = Way.Gone; one.figure.gameObject.SetActive(false); return; }
            one.way = Way.Stays;
            Home(one, out one.at, out one.yaw);
            one.self.SetPositionAndRotation(one.at, Quaternion.Euler(0, one.yaw, 0));
            Dress(one);
        }

        static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        // ---------------------------------------------------------------- Music, noises, words

        void Music(float now, float dt)
        {
            int from = -1; float least = 26 * 26; bool dance = false;
            if (!scared && !Revels.Merry)
                for (int i = 0; i < places.Length; i++)
                {
                    if (!awake[i] || places[i].haunt != HouseHaunt.Dance && places[i].haunt != HouseHaunt.Tavern && places[i].haunt != HouseHaunt.Show) continue;
                    float far = (places[i].middle - player.position).sqrMagnitude;
                    if (far < least) { least = far; from = i; dance = places[i].haunt == HouseHaunt.Dance; }
                }
            var wanted = from >= 0 && SoundPlayer.Instance != null ? SoundPlayer.Instance.Get(dance ? Bed.Reel : Bed.Air) : null;
            if (wanted != null && (band.clip != wanted || !band.isPlaying))
            {
                band.clip = wanted; band.transform.position = places[from].middle + Vector3.up * 1.4f; band.Play();
                band.time = Mathf.Repeat(now, wanted.length - 0.05f);
            }
            band.volume = Mathf.MoveTowards(band.volume, wanted != null ? 0.5f : 0, dt * 0.8f);
            if (wanted == null && band.volume <= 0 && band.isPlaying) band.Stop();
        }

        void Noises(float now)
        {
            if (now < noiseAt) return;
            noiseAt = now + Random.Range(2.2f, 6f);
            turn = (turn + Random.Range(1, all.Length)) % all.Length;
            for (int k = 0; k < all.Length; k++)
            {
                var one = all[(turn + k) % all.Length];
                if (one.seat < 0 || one.way != Way.Stays || (one.at - player.position).sqrMagnitude > 300) continue;
                var deed = seats[one.seat].deed;
                var noise = deed == HouseDeed.Merry || deed == HouseDeed.Feast || deed == HouseDeed.Chase || deed == HouseDeed.Cheer ? Noise.Laugh : deed == HouseDeed.Clap ? Noise.Claps : deed == HouseDeed.Chat || deed == HouseDeed.Argue || deed == HouseDeed.Drink ? Noise.ManTalk : Noise.Step;
                if (noise == Noise.Step) continue;
                Sounds.Play(noise, one.at + Vector3.up * 1.4f, 0.4f);
                return;
            }
        }

        /// He sees the commander come: a look, a nod, a word.
        void Greet(Body one, float now)
        {
            var deed = seats[one.seat].deed;
            bool free = deed != HouseDeed.Juggle && deed != HouseDeed.Stroll;
            if (free && one.looksUntil < now + 0.2f && deed != HouseDeed.Read && deed != HouseDeed.Write) { one.figure.LookAt(player.position + Vector3.up * 0.6f); one.looksUntil = now + 0.8f; }
            if (now > greetAt)
            {
                greetAt = now + Random.Range(5f, 11f);
                if (deed == HouseDeed.Stand || deed == HouseDeed.Watch || deed == HouseDeed.Chat || deed == HouseDeed.Listen || deed == HouseDeed.Tell || deed == HouseDeed.Stroll) one.figure.Play(one.role == Role.Guard ? Gesture.Salute : one.role == Role.Child ? Gesture.Wave : Random.value < 0.6f ? Gesture.Nod : Gesture.Wave);
            }
            if (now < wordsAt) return;
            wordsAt = now + Random.Range(9f, 19f);
            string[] words = one.role == Role.Child ? childish : LinesOf(places[seats[one.seat].place].haunt);
            int k = Random.Range(0, words.Length);
            if (words[k] == last) k = (k + 1) % words.Length;
            last = words[k];
            Speech.Say(NameOf(one.role), one.at + Vector3.up * (one.sits ? 1.35f : 1.75f), last, 0.3f);
        }

        void Food(float now, Vector3 me)
        {
            if (biteAt > 0 && now < biteAt + 2.4f) { WorkHands.Sip(props[(int)Prop.Mug], Mathf.Clamp01((now - biteAt) / 2.2f)); return; }
            if (closest < 0 || places[closest].food == Vector3.zero || fed[closest] || movement.seated || Tower.Busy || Burden.Now != null || Campaign.Asking) return;
            Vector3 way = places[closest].food - me;
            if (Mathf.Abs(way.y) > 1.8f || Walker.Flat(way).sqrMagnitude > 4.4f || Vector3.Dot(Walker.Flat(way).normalized, player.forward) < 0.5f) return;
            var haunt = places[closest].haunt;
            bool mug = haunt == HouseHaunt.Tavern || haunt == HouseHaunt.Cellar || haunt == HouseHaunt.Mess || haunt == HouseHaunt.Guards;
            if (!Prompts.Offer(mug ? drinks : eats, -1, 0.6f) || !Controls.Down(Act.Use)) return;
            fed[closest] = true;
            if (mug) { biteAt = now; Sounds.Play(Noise.Drink, 0.8f); } else Sounds.Play(Noise.Crunch, 0.4f);
            var life = player.GetComponent<Life>(); if (life != null) life.Heal(8);
            Score.Win(3, mug ? "a mug in good company" : "a bite with the people");
        }

        /// For whoever walks around them.
        internal static void Room(Vector3 at, Action<Object, Vector3, float> take)
        {
            if (Instance == null || Instance.all == null) return;
            foreach (var one in Instance.all) if (one.seat >= 0 && one.way != Way.Gone && (one.at - at).sqrMagnitude < 600 && !Instance.places[Instance.seats[one.seat].place].inside) take(one.figure, one.at, 0.38f);
        }

        // ---------------------------------------------------------------- Tests

        /// gate house: what is awake. gate house,3: stands in that place. gate house,Mess: in the first of that kind; gate house,Mess,1: in the second.
        internal string Test(string[] part, Action<Vector3, float, float> put)
        {
            float F(int i, float other) => part.Length > i ? float.Parse(part[i], System.Globalization.CultureInfo.InvariantCulture) : other;
            if (part.Length > 1 && part[1] == "hands") // gate house,hands: how far the right hand of each eater is from his chin
            {
                string far = "";
                foreach (var one in all) if (one.seat >= 0 && one.sits && (seats[one.seat].deed == HouseDeed.Eat || seats[one.seat].deed == HouseDeed.Feast || seats[one.seat].deed == HouseDeed.Bread)) { var chest = things[one.index * 3 + 2].transform; far += seats[one.seat].deed + " " + one.index + " " + (things[one.index * 3].transform.position - (chest.position + chest.up * 0.33f + chest.forward * 0.12f)).magnitude.ToString("0.00") + "; "; }
                return far;
            }
            if (part.Length > 1)
            {
                int which = -1;
                if (!int.TryParse(part[1], out which)) { int n = (int)F(2, 0); which = -1; for (int i = 0; i < places.Length; i++) if (places[i].haunt.ToString() == part[1] && n-- == 0) { which = i; break; } }
                if (which < 0 || which >= places.Length) return "no such place; there are " + places.Length;
                var place = places[which];
                // Offsets and direction as seen from the room: z towards the yard.
                var turn = place.inner != null ? place.inner.transform.rotation : Quaternion.identity;
                if (!place.inside) foreach (var one in FindObjectsByType<NavMeshObstacle>(FindObjectsSortMode.None)) if ((one.transform.position - place.middle).sqrMagnitude < 0.1f) turn = one.transform.rotation;
                put(place.middle + turn * new Vector3(F(3, 0), 0, F(4, 0)) + Vector3.up * 1.1f, turn.eulerAngles.y + F(5, 0), F(6, 4));
                return "in place " + which + " " + place.haunt + " at " + place.middle.ToString("0.0") + ", seats " + place.count;
            }
            int on = 0, drawn = 0, gone = 0;
            for (int i = 0; i < places.Length; i++) { if (awake[i]) on++; if (places[i].inner != null && places[i].inner.activeSelf) drawn++; }
            string words = "";
            foreach (var one in all) if (one.seat >= 0) { if (one.way == Way.Gone) gone++; words += seats[one.seat].deed + " "; }
            return "places " + places.Length + " awake " + on + ", rooms drawn " + drawn + ", people " + active + " of " + most + ", in doors " + gone + ", scared " + scared + ", music " + band.volume.ToString("0.0") + ", here " + (closest >= 0 ? closest + " " + places[closest].haunt : "-") + ": " + words;
        }
    }
}
