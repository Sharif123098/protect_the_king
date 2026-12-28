using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The feast in the castle. Every evening it is held somewhere else, and somewhere else again sit those who want it quiet: an old man with his stories, two in love, two with their dice.
    /// One component moves them all; whoever is too far away sleeps. When danger comes the music breaks off and they run.
    [DefaultExecutionOrder(66)] // before Figure draws them
    public sealed class Revels : MonoBehaviour
    {
        /// What somebody does here.
        public enum Part { Ring, Lead, Lady, Jig, Fiddle, Drum, Flute, Lute, Clap, Laugh, Drink, Run, Tell, Listen, LoverL, LoverR, Dice }

        const float On = 48, Off = 58, Wide = 1.38f;
        const int Dancers = 6;

        [SerializeField] Figure[] people = new Figure[0];
        [SerializeField] Part[] parts = new Part[0];
        [SerializeField] int[] numbers = new int[0]; // the how manieth of his kind
        [SerializeField] Transform[] sites = new Transform[0]; // their z points to the stage
        [SerializeField] NavMeshObstacle[] rings = new NavMeshObstacle[0]; // keep others from walking through the dance
        [SerializeField] Mesh mug;

        public static Revels Instance { get; private set; }
        /// There is dancing just now.
        public static bool Merry => Instance != null && Instance.music > 0.4f;
        /// Where, if anybody wants to look.
        public static Vector3 Place => Instance != null ? Instance.Site(false).position : Vector3.zero;

        enum Way { Stays, Flees, Hides, Returns }

        sealed class Person
        {
            public Figure figure; public Transform body; public Part part; public int number; public bool quiet, spare;
            public Way way; public Vector3 at, before; public float yaw, wait; public Vector3[] path = new Vector3[24]; public int corners, corner; public bool sits;
        }

        Person[] all;
        readonly Vector3[] ring = new Vector3[Dancers + 1];
        readonly float[] offsets = new float[Dancers];
        Transform player;
        CharacterController legs;
        PlayerMovement movement;
        AudioSource band;
        NavMeshPath path;
        int feast = -1, quiet = -1, tunes, runs, order;
        float beat, music, dances, phase, spin, runAt, lineAt, talkAt, noiseAt, sipAt = -1, inwards;
        bool rests, calm = true, few, near, nearQuiet, waving;
        // The commander among them.
        bool joined, danced, clapped, drank;
        int slot;
        float joinedBeat, clapTo = -1, mine;
        string joins, leaves, claps, drinks;
        int tale, sentence;

        public void Assign(Figure[] who, Part[] what, int[] which, Transform[] where, NavMeshObstacle[] rounds, Mesh cup) { people = who; parts = what; numbers = which; sites = where; rings = rounds; mug = cup; }

        Transform Site(bool calmOnes) => sites[Mathf.Max(0, calmOnes ? quiet : feast)];

        void Awake()
        {
            Instance = this;
            path = new NavMeshPath();
            all = new Person[people.Length];
            for (int i = 0; i < all.Length; i++) { all[i] = new Person { figure = people[i], body = people[i].transform, part = parts[i], number = numbers[i], quiet = parts[i] >= Part.Tell }; people[i].gameObject.SetActive(false); }
            for (int i = 0; i < Dancers; i++) offsets[i] = i * 360f / Dancers;
        }

        void Start()
        {
            var found = GameObject.FindWithTag("Player");
            if (found == null || sites.Length < 2) { enabled = false; return; }
            player = found.transform;
            legs = found.GetComponent<CharacterController>();
            movement = found.GetComponent<PlayerMovement>();
            few = Controls.Touch;
            foreach (var one in all) one.spare = few && (one.part == Part.Jig || one.part == Part.Lead && one.number == 1 || one.part == Part.Lady && one.number == 1 || (one.part == Part.Clap || one.part == Part.Run) && one.number == 1);
            joins = Controls.Tell(Act.Use, "join the dance"); leaves = Controls.Tell(Act.Use, "let go"); claps = Controls.Tell(Act.Use, "clap along"); drinks = Controls.Tell(Act.Use, "take a mug of cider");
            band = new GameObject("Band").AddComponent<AudioSource>();
            band.transform.SetParent(transform, false);
            band.playOnAwake = false; band.loop = true; band.spatialBlend = 1; band.dopplerLevel = 0; band.spread = 40; band.rolloffMode = AudioRolloffMode.Linear; band.minDistance = 5; band.maxDistance = 58; band.priority = 60; band.volume = 0;
            Evening();
        }

        void OnEnable() => Campaign.Turned += Turned;
        void OnDisable() { Campaign.Turned -= Turned; if (joined) Leave(); }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Turned(Phase to) { if (to == Phase.Castle && player != null) Evening(); else if (to == Phase.Preparing) waving = true; }

        /// Somewhere else than last time.
        void Evening()
        {
            int was = feast;
            for (int i = 0; i < 12 && (feast < 0 || feast == was); i++) feast = Random.Range(0, sites.Length);
            quiet = (feast + Random.Range(1, sites.Length)) % sites.Length;
            danced = clapped = drank = waving = false;
            tale = Random.Range(0, tales.Length); sentence = 0;
            tunes = Random.Range(2, 5);
            rests = false;
            if (joined) Leave();
            Settle();
        }

        /// Everybody at his place at once; nobody is looking.
        void Settle()
        {
            for (int i = 0; i < rings.Length; i++) if (rings[i] != null) rings[i].enabled = i == feast;
            band.transform.position = Site(false).TransformPoint(0, 1.5f, 6.4f);
            foreach (var one in all)
            {
                one.way = Way.Stays;
                Spot(one, 0, out one.at, out one.yaw);
                one.at = Ground(one, one.at);
                one.body.SetPositionAndRotation(one.at, Quaternion.Euler(0, one.yaw, 0));
                one.figure.gameObject.SetActive(false);
            }
        }

        /// In a test: the feast is here and now. calm: the quiet ones.
        internal string Hold(int where, int calmOnes) { feast = where % sites.Length; quiet = calmOnes % sites.Length; if (quiet == feast) quiet = (feast + 1) % sites.Length; rests = false; beat = 0; tunes = 9; Settle(); return "feast at site " + feast + " " + Site(false).position.ToString("0.0") + ", quiet at " + quiet + " " + Site(true).position.ToString("0.0"); }
        internal Vector3 From(float x, float y, float z, bool calmOnes) => Site(calmOnes).TransformPoint(x, y, z);
        internal float Turn(bool calmOnes) => Site(calmOnes).eulerAngles.y;
        internal string Tell() => "beat " + beat.ToString("0.0") + (rests ? " rest" : " dance") + ", music " + music.ToString("0.00") + ", clip " + (band.clip != null ? band.clip.name : "none") + ", awake " + System.Array.FindAll(all, p => p.figure.gameObject.activeSelf).Length + ", calm " + calm + ", hiding " + System.Array.FindAll(all, p => p.way == Way.Hides).Length + ", fleeing " + System.Array.FindAll(all, p => p.way == Way.Flees).Length + ", joined " + joined;

        // ---------------------------------------------------------------- Every frame

        void Update()
        {
            float now = Time.time, dt = Mathf.Min(Time.deltaTime, 0.1f);
            if (dt <= 0) { if (band.isPlaying) band.Pause(); return; }
            Vector3 me = player.position;
            near = Awake(near, me, Site(false)); nearQuiet = Awake(nearQuiet, me, Site(true));
            Wake();
            if (!near && !nearQuiet) { if (band.isPlaying) band.Stop(); music = 0; if (joined) Leave(); return; }

            bool danger = CastleLife.Raided || CastleLife.Home && (Guard.Alarmed || Gatehouse.Danger);
            if (danger == calm) Alarm(!danger);
            Music(now, dt);
            if (near) { Ring(dt); Commander(now, dt); }
            else if (joined) Leave();
            for (int i = 0; i < all.Length; i++) if (all[i].figure.gameObject.activeSelf) Move(all[i], now, dt);
            Hands();
            if (!joined) KeepOff(dt);
            if (calm && !Story.Plays && !Choice.Open && !CastleDrama.Plays) Words(now);
        }

        static bool Awake(bool was, Vector3 me, Transform site) { float reach = was ? Off : On; return (site.position - me).sqrMagnitude < reach * reach; }

        /// Two of them in a frame, so that nothing stutters.
        void Wake()
        {
            for (int k = 0, changed = 0; k < all.Length && changed < 2; k++)
            {
                order = (order + 1) % all.Length;
                var one = all[order];
                bool wants = (one.quiet ? nearQuiet : near) && !one.spare;
                if (one.figure.gameObject.activeSelf == wants) continue;
                changed++;
                if (wants) { one.sits = false; one.figure.gameObject.SetActive(true); Dress(one); }
                else { one.figure.gameObject.SetActive(false); if (one.way != Way.Stays) { one.way = Way.Stays; Spot(one, 0, out one.at, out one.yaw); one.at = Ground(one, one.at); } }
            }
        }

        void Dress(Person one)
        {
            one.figure.Rest();
            if (one.way == Way.Hides) one.figure.Work(Gesture.Cower);
        }

        /// The danger is here, or it is over.
        void Alarm(bool quietNow)
        {
            calm = quietNow;
            if (!calm) { if (joined) Leave(); clapTo = -1; noiseAt = Time.time + 1; Sounds.Play(Noise.ManShout, Site(false).position + Vector3.up, 0.8f); }
            foreach (var one in all)
            {
                if (one.spare || !one.figure.gameObject.activeSelf) continue;
                one.wait = Time.time + (calm ? Random.Range(2f, 7f) : Random.Range(0.1f, 1.1f));
                one.way = calm ? Way.Returns : Way.Flees;
                one.corners = 0;
            }
            for (int i = 0; i < rings.Length; i++) if (rings[i] != null) rings[i].enabled = calm && i == feast;
            rests = true; beat = 0; tunes = 1;
        }

        // ---------------------------------------------------------------- Music

        void Music(float now, float dt)
        {
            float one = rests ? SoundForge.AirBeat : SoundForge.ReelBeat;
            int beats = rests ? SoundForge.AirBeats : SoundForge.ReelBeats;
            bool plays = calm && near;
            var wanted = SoundPlayer.Instance != null ? SoundPlayer.Instance.Get(rests ? Bed.Air : Bed.Reel) : null;
            if (plays && wanted != null && (band.clip != wanted || !band.isPlaying)) { band.clip = wanted; band.timeSamples = 0; band.Play(); band.time = Mathf.Repeat(beat, beats) * one; }
            music = Mathf.MoveTowards(music, plays ? 1 : 0, dt * (plays ? 0.7f : 3));
            band.volume = music * (rests ? 0.4f : 0.62f);
            if (!plays && music <= 0 && band.isPlaying) band.Stop();
            if (!plays) return;
            float before = beat;
            beat += dt / one;
            if (band.isPlaying) // the ear decides; small steps, so that nobody jerks
            {
                float heard = band.time / one, off = heard - Mathf.Repeat(beat, beats);
                if (off > beats * 0.5f) off -= beats; else if (off < -beats * 0.5f) off += beats;
                beat += Mathf.Abs(off) > 2 ? off : off * Mathf.Min(1, dt * 3);
            }
            if (Mathf.FloorToInt(before / beats) == Mathf.FloorToInt(beat / beats) || beat < before) return;
            // A tune is over.
            if (--tunes > 0) return;
            rests = !rests;
            beat = 0;
            tunes = rests ? 1 : Random.Range(2, 5);
            band.Stop();
            if (!rests) return;
            Sounds.Play(Noise.Claps, Site(false).position + Vector3.up, 0.9f);
            foreach (var p in all) if (!p.quiet && p.way == Way.Stays && p.figure.gameObject.activeSelf && Random.value < 0.6f) p.figure.Play(Random.value < 0.5f ? Gesture.Cheer : Gesture.Clap);
            if (joined) Leave();
        }

        // ---------------------------------------------------------------- Where everybody is

        /// The ring goes one way, draws together with high hands, goes the other way, draws together.
        void Ring(float dt)
        {
            float b = Mathf.Repeat(beat, 32), wants = 0;
            bool goes = calm && !rests && music > 0.2f;
            if (goes) { wants = b < 11.7f ? 1 : b >= 16 && b < 27.7f ? -1 : 0; inwards = b >= 12 && b < 16 ? Mathf.Sin((b - 12) / 4 * Mathf.PI) : b >= 28 ? Mathf.Sin((b - 28) / 4 * Mathf.PI) : 0; }
            else inwards = Mathf.MoveTowards(inwards, 0, dt);
            if (!joined) for (int i = 0; i < Dancers; i++) if (Walker.Flat(ring[i] - player.position).sqrMagnitude < 1) wants = 0; // he stands in their way
            spin = Mathf.MoveTowards(spin, wants, dt * 2.2f);
            float r = Radius;
            phase = Mathf.Repeat(phase + spin * 0.66f / r * Mathf.Rad2Deg * dt, 360);
            int slots = joined ? Dancers + 1 : Dancers;
            for (int i = 0; i < Dancers; i++)
            {
                float to = (joined && i >= slot ? i + 1 : i) * 360f / slots;
                offsets[i] = Mathf.MoveTowardsAngle(offsets[i], to, dt * 30);
                ring[i] = OnRing(offsets[i]);
            }
            if (joined) { mine = Mathf.MoveTowardsAngle(mine, slot * 360f / slots, dt * 30); ring[Dancers] = OnRing(mine); }
        }

        float Radius => (joined ? Wide + 0.2f : Wide) - 0.38f * inwards;
        Vector3 OnRing(float offset) { float a = (phase + offset) * Mathf.Deg2Rad; return Site(false).position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Radius; }

        /// Place and direction somebody should have now.
        void Spot(Person one, float dt, out Vector3 at, out float yaw)
        {
            var site = Site(one.quiet);
            float side = one.number == 0 ? -1 : 1, b = Mathf.Repeat(beat, 32), turn = site.eulerAngles.y;
            Vector3 To(float x, float z) => site.TransformPoint(x, 0, z);
            switch (one.part)
            {
                case Part.Ring:
                {
                    at = OnRing(offsets[one.number]);
                    Vector3 in_ = Walker.Flat(site.position - at).normalized, along = new Vector3(-in_.z, 0, in_.x); // the way of growing angles
                    yaw = Yaw(in_ + along * spin * 0.95f);
                    return;
                }
                case Part.Lead: case Part.Lady:
                {
                    // Round each other for 16 beats, she turns under his arm for 8, then they clap for 8.
                    Vector3 middle = To(side * 4.75f, one.number == 0 ? -1.9f : -1.2f);
                    bool lady = one.part == Part.Lady, goes = !rests && music > 0.2f;
                    float round = goes ? Mathf.Min(b, 16) / 8 * 360 : 0, a = (round + one.number * 70 + (lady ? 180 : 0)) * Mathf.Deg2Rad;
                    Vector3 out_ = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    at = middle + out_ * (goes && b < 16 ? 0.5f : goes && b < 23.6f ? 0.37f : 0.55f);
                    yaw = goes && b < 16 ? Yaw(new Vector3(out_.z, 0, -out_.x)) : Yaw(-out_);
                    if (goes && lady && b >= 17 && b < 23) yaw += (b - 17) / 6 * 360;
                    return;
                }
                case Part.Jig: at = To(3.4f, -4.6f); yaw = turn + 20 * Mathf.Sin(beat * 0.2f); return;
                case Part.Fiddle: at = To(-1.65f, 6.35f); yaw = turn + 170; return;
                case Part.Drum: at = To(-0.5f, 6.75f); yaw = turn + 180; return;
                case Part.Flute: at = To(0.65f, 6.4f); yaw = turn + 184; return;
                case Part.Lute: at = To(1.8f, 6.6f); yaw = turn + 193; return;
                case Part.Clap: at = one.number == 0 ? To(-4.7f, 2.4f) : To(4.9f, 3.1f); yaw = Yaw(site.position - at); return;
                case Part.Laugh: at = To(-6.3f, -0.6f); yaw = turn + 195; return;
                case Part.Drink: at = one.number == 0 ? To(-6.55f, -1.75f) : To(5.6f, 0.9f); yaw = one.number == 0 ? turn + 12 : turn - 80; return;
                case Part.Run:
                {
                    float a = (runs + one.number * 42 + site.eulerAngles.y) * Mathf.Deg2Rad + runAt * 0.72f;
                    at = site.position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (3.05f + 0.12f * Mathf.Sin(runAt * 1.7f + one.number * 2));
                    yaw = Yaw(new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)));
                    return;
                }
                case Part.Tell: at = To(0, 5.2f); yaw = turn + 180; return;
                case Part.Listen: at = To(one.number * 0.95f - 0.95f, 3.72f + (one.number == 1 ? -0.12f : 0)); yaw = Yaw(To(0, 5.4f) - at); return;
                case Part.LoverL: at = To(-6.13f, -4.35f); yaw = turn + 50; return;
                case Part.LoverR: at = To(-6.44f, -3.98f); yaw = turn + 50; return;
                default: at = To(one.number == 0 ? 4.85f : 6.55f, -3.6f); yaw = turn + (one.number == 0 ? 90 : -90); return;
            }
        }

        static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        static bool Seated(Part part) => part >= Part.Tell;
        static bool Stage(Part part) => part >= Part.Fiddle && part <= Part.Lute;

        Vector3 Ground(Person one, Vector3 at)
        {
            var land = Terrain.activeTerrain;
            if (land != null) at.y = land.SampleHeight(at) + land.transform.position.y;
            if (one.way == Way.Stays && Stage(one.part)) at.y = Site(false).position.y + StageHigh;
            return at;
        }

        /// How high the stage is above the middle of the place.
        public const float StageHigh = 0.42f;

        // ---------------------------------------------------------------- Moving them

        void Move(Person one, float now, float dt)
        {
            Vector3 before = one.at;
            if (one.way == Way.Stays) Dance(one, now, dt);
            else Walk(one, now, dt);
            if (one.way != Way.Stays && one.sits) { one.sits = false; one.figure.GetUp(); }
            if ((one.at - before).sqrMagnitude > 0.0000001f) one.at = Ground(one, one.at);
            one.body.SetPositionAndRotation(one.at, Quaternion.Euler(0, one.yaw, 0));
        }

        void Dance(Person one, float now, float dt)
        {
            if (one.part == Part.Run && one.number == 0) Chase(dt);
            Spot(one, dt, out var at, out float yaw);
            float speed = one.part == Part.Run ? 3 : one.part == Part.Ring || one.part == Part.Lead || one.part == Part.Lady ? 1.7f : 1.2f;
            Vector3 flat = Walker.Flat(at - one.at);
            // The commander stands where he wants to go: he waits.
            Vector3 him = Walker.Flat(player.position - one.at);
            bool blocked = !joined && flat.sqrMagnitude > 0.0001f && him.sqrMagnitude < 0.72f && Vector3.Dot(him, flat) > 0 && Mathf.Abs(player.position.y - one.at.y) < 2.5f;
            if (!blocked) one.at += Vector3.ClampMagnitude(flat, speed * dt);
            if (flat.sqrMagnitude > 0.5f && one.part != Part.Ring) yaw = Yaw(flat);
            one.yaw = Mathf.MoveTowardsAngle(one.yaw, yaw, dt * 330);

            bool far = flat.sqrMagnitude > 0.35f, plays = music > 0.3f;
            var figure = one.figure;
            if (Seated(one.part) && !far && !one.sits) { one.sits = true; figure.Sit(one.part == Part.Listen ? new Vector3(0, 0.3f, -0.3f) : new Vector3(0, 0.46f, -0.42f), false); }
            if (far) { figure.Revel(Revel.None, beat); return; }
            float b = Mathf.Repeat(beat, 32);
            switch (one.part)
            {
                case Part.Ring: figure.Revel(rests || !plays ? one.number % 3 == 0 ? Revel.Laugh : Revel.None : Revel.Ring, beat, 0.6f); break;
                case Part.Lead: figure.Revel(rests ? Revel.None : b < 16 ? Revel.Swing : b < 24 ? Revel.Lead : Revel.Clap, beat); break;
                case Part.Lady: figure.Revel(rests ? one.number == 0 ? Revel.Laugh : Revel.None : b < 16 ? Revel.Swing : b < 24 ? Revel.Twirl : Revel.Clap, beat, rests ? 0.7f : 1); break;
                case Part.Jig: figure.Revel(rests ? Revel.None : Revel.Jig, beat); break;
                case Part.Fiddle: figure.Revel(rests ? Revel.None : Revel.Fiddle, beat); break;
                case Part.Drum: figure.Revel(rests ? Revel.None : Revel.Drum, beat); break;
                case Part.Flute: figure.Revel(Revel.Flute, beat); break;
                case Part.Lute: figure.Revel(Revel.Lute, beat); break;
                case Part.Clap: figure.Revel(rests ? Revel.None : Revel.Clap, beat); break;
                case Part.Laugh: figure.Revel(Revel.Laugh, beat); break;
                case Part.Drink: figure.Revel(Revel.Drink, beat, drank && now < sipAt + 3.5f || rests && b < 6 ? 2 : 1); break;
                case Part.Listen: figure.Revel(Revel.Listen, now); break;
                case Part.LoverL: figure.Revel(Revel.Cuddle, now, -1); break;
                case Part.LoverR: figure.Revel(Revel.Cuddle, now, 1); break;
                case Part.Dice: figure.Revel(Revel.Dice, now * 1.6f, (Mathf.FloorToInt(now * 0.2f) & 1) == one.number ? 1 : 0); break;
                case Part.Tell: if (now > one.wait) { one.wait = now + Random.Range(3f, 6f); figure.Play(telling[Random.Range(0, telling.Length)]); } break;
            }
            if (waving && Campaign.Preparing && !one.quiet && now > one.wait) { one.wait = now + Random.Range(5f, 12f); if (one.part > Part.Lute || rests) figure.Play(Random.value < 0.5f ? Gesture.Wave : Gesture.Cheer); }
        }

        static readonly Gesture[] telling = { Gesture.Talk, Gesture.Point, Gesture.Talk, Gesture.Hush, Gesture.Beckon, Gesture.LookAround };

        /// The children run round the dancers, and stop for whoever stands there.
        void Chase(float dt)
        {
            foreach (var one in all) if (one.part == Part.Run && one.figure.gameObject.activeSelf && Walker.Flat(player.position - one.at).sqrMagnitude < 1.7f) return;
            if (Mathf.Repeat(Time.time, 23) < 17) runAt += dt; // now and then they need breath
        }

        // ---------------------------------------------------------------- Running from danger, and back

        void Walk(Person one, float now, float dt)
        {
            one.figure.Revel(Revel.None, beat);
            if (one.way == Way.Hides || now < one.wait) return;
            if (one.corners == 0 && !Search(one)) { if (one.way == Way.Flees) Hide(one); else one.way = Way.Stays; return; }
            float speed = one.way == Way.Flees ? one.part == Part.Tell ? 2.2f : 3.3f + (one.number + (int)one.part) % 4 * 0.15f : 1.45f, step = speed * dt;
            Vector3 to = Walker.Flat(one.path[one.corner] - one.at);
            if (to.magnitude <= Mathf.Max(step, 0.12f)) { if (++one.corner >= one.corners) { one.corners = 0; if (one.way == Way.Flees) Hide(one); else { one.way = Way.Stays; one.figure.Rest(); } } return; }
            one.yaw = Mathf.MoveTowardsAngle(one.yaw, Yaw(to), dt * 400);
            one.at += to.normalized * step;
        }

        void Hide(Person one) { one.way = Way.Hides; one.figure.Work(Gesture.Cower); }

        bool Search(Person one)
        {
            if (!NavMesh.SamplePosition(one.at, out var from, 6, NavMesh.AllAreas)) return false;
            if (one.way == Way.Returns)
            {
                one.figure.Rest();
                Spot(one, 0, out var home, out _);
                if (!NavMesh.SamplePosition(home, out var there, 6, NavMesh.AllAreas) || !NavMesh.CalculatePath(from.position, there.position, NavMesh.AllAreas, path)) return false;
            }
            else
            {
                // Away from where it comes, close to a wall if there is one.
                Vector3 centre = Site(one.quiet).position, away = Walker.Flat(centre - (CastleLife.Raided ? CastleLife.From : CastleGate.Instance != null ? CastleGate.Instance.transform.position : centre - Vector3.forward)).normalized;
                bool found = false;
                for (int i = 0; i < 6 && !found; i++)
                {
                    Vector3 wish = centre + Quaternion.Euler(0, Random.Range(-28f, 28f) * (1 + i * 0.5f), 0) * away * Random.Range(12f, 21f);
                    found = NavMesh.SamplePosition(wish, out var there, 5, NavMesh.AllAreas) && NavMesh.CalculatePath(from.position, there.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete && Free(one, there.position);
                }
                if (!found) return false;
            }
            one.corners = path.GetCornersNonAlloc(one.path);
            one.corner = one.corners > 1 ? 1 : 0;
            return one.corners > 0;
        }

        /// Nobody else wants to hide just there.
        bool Free(Person me, Vector3 place) { foreach (var one in all) if (one != me && (one.way == Way.Hides ? (one.at - place).sqrMagnitude < 0.8f : one.way == Way.Flees && one.corners > 0 && (one.path[one.corners - 1] - place).sqrMagnitude < 0.8f)) return false; return true; }

        // ---------------------------------------------------------------- Hand in hand

        void Hands()
        {
            if (!near || !calm || rests || music < 0.3f) return;
            float high = 1.17f + 0.45f * inwards;
            int slots = joined ? Dancers + 1 : Dancers;
            for (int i = 0; i < slots; i++)
            {
                int a = Who(i, slots), b = Who((i + 1) % slots, slots); // b goes on the left of a
                Vector3 pa = a == Dancers ? ring[a] : RingAt(a), pb = b == Dancers ? ring[b] : RingAt(b);
                if (pa == Vector3.zero || pb == Vector3.zero || Walker.Flat(pa - pb).sqrMagnitude > 4) continue;
                Vector3 hold = (pa + pb) / 2 + Walker.Flat(Site(false).position - (pa + pb) / 2).normalized * 0.1f;
                hold.y = Mathf.Max(pa.y, pb.y) + high;
                if (a < Dancers) Of(Part.Ring, a).figure.Join(false, hold); else handL = hold;
                if (b < Dancers) Of(Part.Ring, b).figure.Join(true, hold); else handR = hold;
            }
            float beats = Mathf.Repeat(beat, 32);
            for (int k = 0; k < 2; k++)
            {
                Person lead = Of(Part.Lead, k), lady = Of(Part.Lady, k);
                if (lead == null || lady == null || lead.spare || lead.way != Way.Stays || lady.way != Way.Stays || Walker.Flat(lead.at - lady.at).sqrMagnitude > 2.2f) continue;
                Vector3 middle = (lead.at + lady.at) / 2;
                if (beats < 15.6f) { middle.y += 1.14f; lead.figure.Join(true, middle); lady.figure.Join(true, middle); }
                else if (beats > 16.3f && beats < 23.6f) { middle = Vector3.Lerp(lead.at, lady.at, 0.62f) + Vector3.up * 1.87f; lead.figure.Join(true, middle); lady.figure.Join(true, middle); }
            }
        }

        Vector3 handL, handR;

        int Who(int place, int slots) => slots == Dancers ? place : place == slot ? Dancers : place > slot ? place - 1 : place;
        Vector3 RingAt(int number) { var one = Of(Part.Ring, number); return one == null || one.way != Way.Stays || !one.figure.gameObject.activeSelf ? Vector3.zero : one.at; }
        Person Of(Part part, int number) { foreach (var one in all) if (one.part == part && one.number == number) return one; return null; }

        /// Nobody walks through them, and they through nobody.
        void KeepOff(float dt)
        {
            if (legs == null || !legs.enabled) return;
            Vector3 me = player.position, push = Vector3.zero;
            foreach (var one in all)
            {
                if (!one.figure.gameObject.activeSelf) continue;
                Vector3 off = Walker.Flat(me - one.at);
                float far = off.sqrMagnitude;
                if (far > 0.36f || far < 0.0001f || Mathf.Abs(me.y - 1 - one.at.y) > 1.6f) continue;
                far = Mathf.Sqrt(far);
                push += off / far * (0.6f - far);
            }
            if (push != Vector3.zero) legs.Move(Vector3.ClampMagnitude(push * 6, 2.5f) * dt);
        }

        /// For the others in the castle, who walk around them.
        internal static void Room(Vector3 at, System.Action<Object, Vector3, float> take)
        {
            if (Instance == null || Instance.all == null) return;
            foreach (var one in Instance.all) if (one.figure.gameObject.activeSelf && (one.at - at).sqrMagnitude < 900) take(one.figure, one.at, 0.38f);
        }

        // ---------------------------------------------------------------- The commander

        void Commander(float now, float dt)
        {
            if (sipAt > 0 && now < sipAt + 2.6f) WorkHands.Sip(mug, Mathf.Clamp01((now - sipAt) / 2.2f));
            if (joined) { Dancing(now, dt); return; }
            if (clapTo > beat && calm)
            {
                var eye = Ambushes.Eye;
                float s = 0.03f + 0.12f * Mathf.Pow(Mathf.Abs(Mathf.Sin(beat * Mathf.PI)), 0.8f);
                Vector3 at = eye.position + eye.forward * 0.45f - eye.up * 0.17f;
                WorkHands.Show(Labour.Push, at - eye.right * s, at + eye.right * s, 0);
                if (Mathf.FloorToInt(beat) != Mathf.FloorToInt(beat - dt / SoundForge.ReelBeat)) Sounds.Play(Noise.Claps, 0.3f);
                return;
            }
            clapTo = -1;
            if (!calm || Story.Plays || Choice.Open || Campaign.Asking || Tower.Busy || movement.seated || Burden.Now != null) return;
            var site = Site(false);
            Vector3 me = site.InverseTransformPoint(player.position), look = site.InverseTransformDirection(player.forward);
            me.y = look.y = 0;
            // The barrel stands beside the stage.
            Vector3 barrel = new Vector3(5.5f, 0, 5.6f) - me;
            if (!drank && barrel.sqrMagnitude < 4 && Vector3.Dot(barrel.normalized, look) > 0.6f)
            {
                if (Prompts.Offer(drinks, -1, 0.8f) && Controls.Down(Act.Use)) { drank = true; sipAt = now; Sounds.Play(Noise.Drink, 0.8f); Score.Win(5, "a mug with the people"); Speech.Say("Tapster", site.TransformPoint(5.5f, 1.6f, 5.6f), "To your health, Captain! And to the king's!", 0.7f); }
                return;
            }
            if (rests || music < 0.5f) return;
            float far = me.magnitude, ahead = Vector3.Dot(-me.normalized, look);
            if (far < 3.4f && far > 1.2f && ahead > 0.5f)
            {
                if (Prompts.Offer(joins, -1, 0.7f) && Controls.Down(Act.Use)) JoinIn();
            }
            else if (far < 8.5f && (ahead > 0.6f || Vector3.Dot((new Vector3(0, 0, 6.4f) - me).normalized, look) > 0.8f) && Prompts.Offer(claps, -1, -0.4f) && Controls.Down(Act.Use))
            {
                clapTo = Mathf.Floor(beat) + 17;
                if (!clapped) { clapped = true; Score.Win(5, "kept the beat"); Speech.Say("Fiddler", site.TransformPoint(-1.65f, 2, 6.35f), "Hear that? Even the Captain keeps the beat!", 0.6f); }
            }
        }

        void JoinIn()
        {
            Vector3 off = Walker.Flat(player.position - Site(false).position);
            float a = Mathf.Repeat(Yaw(off) - phase, 360);
            // Between which two he stands.
            slot = 0;
            float least = 999;
            for (int i = 0; i < Dancers; i++) { float ahead = Mathf.Repeat(offsets[i] - a, 360); if (ahead < least) { least = ahead; slot = i; } }
            mine = a;
            joined = true;
            joinedBeat = beat;
            movement.seated = true;
            legs.enabled = false;
            Sounds.Play(Noise.Laugh, player.position, 0.7f);
            Speech.Say("Dancer", RingAt(slot) + Vector3.up * 1.7f, joinedWords[Random.Range(0, joinedWords.Length)], 0.7f);
        }

        void Dancing(float now, float dt)
        {
            Vector3 to = ring[Dancers], was = player.position;
            var land = Terrain.activeTerrain;
            to.y = (land != null ? land.SampleHeight(to) + land.transform.position.y : was.y - 1) + 1.08f;
            Vector3 next = Vector3.MoveTowards(was, to, dt * 2.4f);
            player.position = next;
            movement.OnDeck(Walker.Flat(next - was).magnitude / Mathf.Max(dt, 0.001f), dt);
            if (Walker.Flat(to - next).sqrMagnitude < 0.09f && handL != Vector3.zero) WorkHands.Show(Labour.Push, handL, handR, 0);
            if (!danced && beat > joinedBeat + 12) { danced = true; Score.Win(10, "danced with the people"); }
            bool asks = Prompts.Offer(leaves, -1, 0.9f);
            if (beat > joinedBeat + 1 && (asks && Controls.Down(Act.Use) || Controls.Down(Act.Jump)) || Story.Plays || Choice.Open || Campaign.Asking) Leave();
        }

        void Leave()
        {
            joined = false;
            handL = handR = Vector3.zero;
            if (player == null) return;
            // One step back out of the ring.
            Vector3 centre = Site(false).position, out_ = Walker.Flat(player.position - centre).normalized;
            Vector3 at = centre + out_ * 2.45f;
            at.y = player.position.y;
            if (Walker.Flat(player.position - centre).sqrMagnitude < 9) player.position = at;
            movement.seated = false;
            legs.enabled = true;
        }

        // ---------------------------------------------------------------- What is to be heard

        void Words(float now)
        {
            Vector3 me = player.position;
            if (now > noiseAt)
            {
                noiseAt = now + Random.Range(2.5f, 7f);
                if (near) { var one = all[Random.Range(0, all.Length)]; if (!one.quiet && one.figure.gameObject.activeSelf && (one.at - me).sqrMagnitude < 900) Sounds.Play(Random.value < 0.75f ? Noise.Laugh : Noise.Claps, one.at + Vector3.up * 1.5f, 0.55f); }
            }
            if (nearQuiet && now > lineAt)
            {
                var old = Of(Part.Tell, 0);
                if ((old.at - me).sqrMagnitude < 90 && old.way == Way.Stays && old.sits)
                {
                    string[] now_ = tales[tale];
                    Speech.Say("Old Berthold", old.at + Vector3.up * 1.5f, now_[sentence], 0.35f);
                    lineAt = now + 3.4f + now_[sentence].Length * 0.045f;
                    if (++sentence >= now_.Length) { sentence = 0; tale = (tale + 1) % tales.Length; lineAt = now + 22; }
                    return;
                }
                lineAt = now + 1;
            }
            if (now < talkAt) return;
            Person best = null;
            float least = 16;
            foreach (var one in all)
            {
                if (one.way != Way.Stays || !one.figure.gameObject.activeSelf || one.part == Part.Tell || one.part == Part.Flute) continue;
                float far = (one.at - me).sqrMagnitude;
                if (far < least) { least = far; best = one; }
            }
            if (best == null) { talkAt = now + 0.5f; return; }
            talkAt = now + Random.Range(11f, 24f);
            string[] words; string who;
            switch (best.part)
            {
                case Part.LoverL: case Part.LoverR: words = lovers; who = best.part == Part.LoverL ? "Young man" : "Girl"; break;
                case Part.Dice: words = dice; who = "Dice player"; break;
                case Part.Listen: words = children; who = "Child"; break;
                case Part.Run: words = running; who = "Child"; break;
                case Part.Laugh: case Part.Drink: words = merry; who = "Merry fellow"; break;
                default: words = rests ? merry : dancing; who = Stage(best.part) ? "Musician" : "Dancer"; break;
            }
            int k = Random.Range(0, words.Length);
            if (words[k] == last) k = (k + 1) % words.Length;
            last = words[k];
            best.figure.LookAt(me + Vector3.up * 0.6f);
            Speech.Say(who, best.at + Vector3.up * 1.7f, last, 0.3f);
        }

        string last;
        static readonly string[] joinedWords = { "The Captain dances! Hold tight!", "Take my hand! Left first, then all together!", "Make room, make room! One more in the ring!" };
        static readonly string[] dancing = { "Come in, Captain, the ring is not full!", "Faster, fiddler!", "My shoes are older than this tune!", "Round, and round, and in!", "Tomorrow my feet will hate me.", "Dance now, the road is long enough later!" };
        static readonly string[] merry = { "So he says: that is no bear, that is my wife's brother! Ha!", "And the goose flew off with his hat!", "One more, then home. That is what I said two mugs ago.", "Laugh, Captain! It costs nothing tonight.", "The cider is from last autumn. You taste the sun in it.", "Did you see the cook dance? The ground shook!" };
        static readonly string[] running = { "You can't catch me!", "I am the wolf! Run!", "He cheated! I had him!" };
        static readonly string[] children = { "Psst! He is just at the good part.", "Is it a true story, Captain?", "I am not afraid. Only a little." };
        static readonly string[] lovers = { "Oh! We only look at the lights, Captain.", "Listen, they play our tune.", "In spring we will have a house of our own.", "Must you stand just there, Captain?" };
        static readonly string[] dice = { "Two sixes! Who said that I have no luck?", "That is the third time. Show me those dice.", "I stake my Sunday off.", "One more throw, then I win it all back.", "Don't lean over us, Captain, you bring me ones." };
        static readonly string[][] tales =
        {
            new[] { "There was a miller who had no shadow.", "He had sold it to the fog, for a bag of flour that never grew empty.", "So he baked and baked, and everybody ate, and nobody asked.", "But every evening the fog came to his door, a little closer.", "For whoever sells his shadow, my dears, sells the place where he stands.", "In the end there was only the mill. It turns to this day, when there is no wind." },
            new[] { "Do you know why the owls ask who?", "Once they were watchmen, on this very wall.", "One night somebody knocked, and they were too proud to ask.", "He said that he was a friend, and they opened.", "Since then they ask everybody. Every night, all their lives.", "And now you know why the men at the gate do it, too." },
            new[] { "My grandfather met a giant in the wood, as tall as the tower.", "The giant wept, because his hut was too small for him.", "So my grandfather said: then sleep outside, and call the sky your roof.", "The giant laughed so loud that three hills fell over.", "And he lay down, and slept, and the grass grew over him.", "Our castle stands upon his knee. Sometimes, at night, it itches him." }
        };
    }
}
