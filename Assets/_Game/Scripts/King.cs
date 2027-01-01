using UnityEngine;

namespace ProtectTheKing
{
    public enum KingState { Walking, Waiting, Afraid, Arrived }

    /// Walks the royal path by himself. Stops on the commander's word, when he is left alone, or when danger is near; then he keeps behind his shields.
    [RequireComponent(typeof(Walker))]
    public sealed partial class King : MonoBehaviour
    {
        const float Fear = 18, Calm = 3, Greeting = 12; // metres, seconds, metres
        const float Close = 6.5f, Lurking = 11, Courage = 15; // metres, metres, seconds
        const int Ahead = 3; // points of the path, about 6 m

        Walker walker;
        Figure figure;
        Life life;
        Transform player;
        Vector3 heading = Vector3.forward;
        float nextThink, nextLook, calmAt, lookUntil, nextGlance = 5, manner = 1;
        float fleeAt, nearAt, boldUntil, winceAt;
        Cart cart;
        float boltUntil, nextBolt;
        bool onPath, started, lonely, toEnd, looking, atPlayer, fleeing;
        Stance stance;

        public static King Instance { get; private set; }
        public KingState State { get; private set; } = KingState.Waiting;
        /// The commander told him to wait.
        public bool Halted { get; private set; }
        /// Index on the RoyalPath he has reached, and how much of the way is done (0 to 1).
        public int PathIndex { get; private set; }
        public float Progress => HasPath ? PathIndex / (RoyalPath.Instance.Count - 1f) : 0;
        public Vector3 Position => transform.position;
        /// Level direction in which he travels, also while he stands.
        public Vector3 Heading => heading;
        public Vector3 Velocity => walker != null ? walker.Velocity : Vector3.zero;
        /// One short line for the screen, such as "Waiting for his guards".
        public string Doing { get; private set; } = "";

        /// He sits in his cart.
        public bool Rides => cart != null && cart.Carries;

        static bool HasPath => RoyalPath.Instance != null && RoyalPath.Instance.Count > 1;

        public void Halt(bool halted) { Halted = halted; nextThink = 0; }

        // ---- Driven by the commander

        /// The commander holds the reins: he decides how fast the carriage goes and on which side of the road, also when enemies are near.
        public bool Driven { get; private set; }
        int gear;
        float steers, aside;

        public void Drive(bool on) { Driven = on; steers = 0; nextThink = 0; }
        /// gear: 0 stand, 1 walk, 2 trot. steer: -1 left to 1 right.
        public void Rein(int gear, float steer) { if (this.gear != gear) nextThink = 0; this.gear = gear; steers = steer; }

        /// How far beside the middle of the road he is driven, at a point of the path.
        public Vector3 Aside(int index)
        {
            if (Mathf.Abs(aside) < 0.02f) return Vector3.zero;
            Vector3 way = RoyalPath.Instance.Direction(index);
            return new Vector3(way.z, 0, -way.x) * aside;
        }

        /// The story moves him now: he neither walks the road nor thinks for himself.
        public bool Acting { get; private set; }

        /// The story takes him over, or lets him go.
        public void Act(bool on)
        {
            Acting = on;
            nextThink = 0;
            if (!on) return;
            State = KingState.Waiting;
            Doing = "";
            walker.Stop();
            Pose(Stance.Easy);
        }

        public void GoTo(Vector3 place, float pace = 1.5f) { walker.Face(Vector3.zero); walker.GoTo(place, pace, 0.25f); }
        public bool ThereNow => walker.Arrived;
        public void Face(Vector3 way) => walker.Face(way);
        public Figure Figure => figure;

        /// Stands at a place at once.
        public void Put(Vector3 place, Vector3 way)
        {
            walker.Stop();
            if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.enabled) agent.Warp(place); else transform.position = place;
            if (way.sqrMagnitude > 0.01f) { transform.rotation = Quaternion.LookRotation(Walker.Flat(way)); walker.Face(way); }
        }

        /// He gets into the waiting carriage, and the journey begins.
        public void Board()
        {
            Put(cart.transform.position, cart.transform.forward);
            GetIn();
            Act(false);
            started = true;
        }

        /// He gets out beside it.
        public void Alight() { if (Rides) GetOut(); }

        string hindered;
        /// Something keeps the cart from going on: what the screen says about it, or null.
        public void Hinder(string by) { hindered = by; nextThink = 0; }

        /// A place on the ground beside him, in metres to his right and ahead of him.
        public Vector3 Beside(float right, float ahead)
        {
            Vector3 place = Position + heading * ahead + new Vector3(heading.z, 0, -heading.x) * right;
            if (onPath && HasPath) place.y = RoyalPath.Instance[PathIndex + Mathf.RoundToInt(ahead / 2)].y;
            return place;
        }

        void Awake()
        {
            Instance = this;
            walker = GetComponent<Walker>();
            figure = GetComponent<Figure>();
            life = GetComponent<Life>();
            if (life != null) life.Softens = (hurt, from) =>
            {
                var cart = Cart.Instance;
                Guard.KingStruck(from);
                if (Ambushes.KingTaken) return hurt * 0.2f; // they want him alive
                if (Rides) return cart.Absorb(hurt, from) ? 0 : hurt * 0.5f; // the walls take it as long as they hold, and what is left of them still covers him a little
                return Guard.Shields(Position, from) ? hurt * 0.25f : hurt;
            };
            Vector3 forward = Walker.Flat(transform.forward);
            if (forward.sqrMagnitude > 0.01f) heading = forward.normalized;
        }

        void OnEnable() { Instance = this; Life.Hurt += OnHurt; Life.Fell += OnFell; Life.Rose += OnRose; }
        void OnDisable()
        {
            Life.Hurt -= OnHurt;
            Life.Fell -= OnFell;
            Life.Rose -= OnRose;
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            walker.SetPriority(10);
            cart = Cart.Instance;
            if (cart != null && HasPath && !Story.KingWaits && Mathf.Max(PathIndex, RoyalPath.Instance.Nearest(Position)) < cart.LastStop) GetIn();
        }

        void GetIn()
        {
            cart.Carry(true);
            walker.Setup(1.2f, 2.4f, 1.6f, 1.9f);
            walker.Yield(false);
            nextBolt = Time.time + 10;
        }

        /// At the gate of the castle he leaves the cart and walks to his throne on his own feet.
        void GetOut()
        {
            Vector3 beside = Guard.WalkOut(Position, -transform.right, 2.4f, false);
            Driven = false;
            aside = 0;
            cart.Carry(false);
            walker.Setup(0.45f, 1.8f, 12, 6);
            walker.Yield(true);
            if (TryGetComponent<UnityEngine.AI.NavMeshAgent>(out var agent) && agent.enabled) agent.Warp(beside); else transform.position = beside;
        }

        /// Stands at a point of the path, ready to go on from there.
        public void Begin(int index)
        {
            var path = RoyalPath.Instance;
            PathIndex = index;
            heading = path.Direction(index + 1);
            onPath = started = true;
            if (cart != null && !Rides && !Story.KingWaits && index < cart.LastStop) GetIn();
            transform.SetPositionAndRotation(path[index], Quaternion.LookRotation(heading));
        }

        void Update()
        {
            if (life != null && !life.Standing) return;
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + 0.2f;
                Think();
            }
            aside = Mathf.Clamp(aside + (Driven && gear > 0 ? steers * 0.9f * Time.deltaTime : 0), -1.5f, 1.5f);
            if (!Driven) aside = Mathf.MoveTowards(aside, 0, Time.deltaTime * 0.3f);
            if (onPath && HasPath) heading = Walker.Turn(heading, RoyalPath.Instance.Direction(PathIndex + 1), 1 - Mathf.Exp(-2 * Time.deltaTime));
        }

        void Think()
        {
            if (Acting) return;
            if (!HasPath) { Stand(KingState.Waiting, "Waiting"); return; }
            if (CastleLife.Home && !Rides) { ThinkAtHome(); return; }
            var path = RoyalPath.Instance;
            if (!onPath)
            {
                onPath = true;
                PathIndex = path.Nearest(Position);
                heading = path.Direction(PathIndex + 1);
            }
            PathIndex = Mathf.Max(PathIndex, path.Nearest(Position, PathIndex, 6));

            if (State == KingState.Arrived) return;
            if (Rides && PathIndex >= cart.LastStop)
            {
                if (!Game.Homeward) { Driven = false; Stand(KingState.Waiting, "Arrived at " + Campaign.Now.Place); return; } // the story goes on from here
                GetOut();
            }
            if (!Rides && !Game.Homeward) { ThinkAtPlace(); return; }
            float company = Company();
            bool afraid = Afraid();
            Glance(afraid);
            if (Driven && Rides) { GoDriven(path, afraid); return; }
            if (afraid) { if (Rides) CowerInCart(path); else Cower(path); return; }
            fleeing = false;
            Pose(Stance.Easy);
            if (hindered != null) { Stand(KingState.Waiting, hindered); return; }
            if (Halted) { Stand(KingState.Waiting, "Waiting on your word"); return; }
            if (!started) { Stand(KingState.Waiting, "Waiting for you"); return; }
            if (lonely) { Stand(KingState.Waiting, "Waiting for his guards"); return; }

            int aim = Mathf.Min(PathIndex + Ahead, path.Count - 1);
            if (aim == path.Count - 1)
            {
                float left = Walker.Flat(path[aim] - Position).magnitude;
                if (left < 1 || (toEnd && walker.Arrived && left < 8)) { Stand(KingState.Arrived, "Safe at the castle"); return; }
                toEnd = true;
            }
            State = KingState.Walking;
            Vector3 danger = Guard.DangerPlace - Position;
            bool careful = Guard.Alarmed && danger.sqrMagnitude < 3600 && Vector3.Dot(danger, heading) > 0;
            Doing = Rides ? careful ? "Driving carefully" : Game.Homeward ? "Driving home" : drives ??= "Driving to " + Campaign.Now.Place : careful ? "Walking carefully" : "Walking to his throne";
            // Never the same pace for long: now they stroll, now they step out, and they slow down where the scouts have seen something.
            float mood = careful ? 0.55f : (0.85f + 0.3f * Mathf.PerlinNoise(Time.time * 0.045f, 3.7f) + 0.16f * Mathf.PerlinNoise(Time.time * 0.21f, 8.1f)) * Guard.MarchPace;
            manner = Mathf.MoveTowards(manner, mood, 0.025f);
            walker.Face(Vector3.zero);
            walker.GoTo(path[aim] + Aside(aim), Pace.Walk * Ground * manner * Mathf.Lerp(0.55f, 1, company) * Strung() * Boons.Tread);
        }

        string drives;

        /// What the ground leaves of his speed. Good wheels and springs help.
        float Ground { get { float share = Pace.At(Position, heading); return Rides ? cart.Rolls(share) : share; } }

        /// The carriage goes as the commander drives it, whatever the king thinks of it.
        void GoDriven(RoyalPath path, bool afraid)
        {
            fleeing = false;
            Pose(afraid ? Threat.Nearest(Position, Close, true) != null || Time.time < life.HurtAt + 3 ? Stance.Crouched : Stance.Wary : Stance.Easy);
            if (hindered != null) { Stand(KingState.Waiting, hindered); return; }
            if (gear == 0) { Stand(afraid ? KingState.Afraid : KingState.Waiting, cart.Steams ? "You hold the engine" : "You hold the horses"); return; }
            started = true;
            Halted = false;
            State = afraid ? KingState.Afraid : KingState.Walking;
            Doing = !cart.Driving ? cart.Steams ? "Full steam!" : "The horses run!" : gear == 2 ? "You drive at a trot" : "You drive";
            int aim = Mathf.Min(PathIndex + Ahead, path.Count - 1);
            walker.Face(Vector3.zero);
            walker.GoTo(path[aim] + Aside(aim), (gear == 2 ? 4.4f : 2.1f) * Mathf.Lerp(1, Ground, 0.7f));
        }

        /// Ducks behind the boards. When something comes too near, the horse may bolt a stretch along the road; an engine does not.
        void CowerInCart(RoyalPath path)
        {
            float now = Time.time;
            fleeing = false;
            var near = Threat.Nearest(Position, Close, true);
            bool attacked = near != null || now < life.HurtAt + 3;
            Pose(attacked ? Stance.Crouched : Stance.Wary);
            if (now < boltUntil)
            {
                State = KingState.Afraid;
                Doing = "The horse bolts!";
                walker.Face(Vector3.zero);
                walker.GoTo(path[PathIndex + 5], 5);
                return;
            }
            if (attacked) cart.Scare();
            // Only where the road ahead is free, and not away from everybody.
            if (attacked && !cart.Steams && now >= nextBolt && !Halted && hindered == null && PathIndex < cart.LastStop - 12)
            {
                nextBolt = now + Random.Range(9f, 20f);
                bool free = true;
                foreach (var t in Threat.All) free &= !t.ScaresKing || t.Hidden || (t.Position - Position).sqrMagnitude > 400 || Vector3.Dot(Walker.Flat(t.Position - Position).normalized, heading) < 0.45f;
                if (free && Random.value < 0.6f) { boltUntil = now + Random.Range(1.6f, 3); Sounds.Play(Noise.HorseCall, Position + Vector3.up * 2 + heading * 3, 1.4f); nextThink = 0; }
            }
            Stand(KingState.Afraid, attacked ? "Ducking in his cart" : "Afraid of an enemy");
        }

        /// Makes himself small behind his shields. When something gets too close he runs a few metres away from it.
        void Cower(RoyalPath path)
        {
            float now = Time.time;
            var near = Threat.Nearest(Position, Close, true);
            if ((near != null || now < life.HurtAt + 1) && now >= fleeAt)
            {
                Vector3 away = Vector3.zero;
                foreach (var t in Threat.All)
                {
                    if (!t.ScaresKing || t.Hidden) continue;
                    Vector3 from = Walker.Flat(Position - t.Position);
                    if (from.sqrMagnitude < 144) away += from / Mathf.Max(1, from.sqrMagnitude);
                }
                Vector3 back = Walker.Flat(path[PathIndex] - Position); // but not off into the forest
                away = away.normalized + back * 0.12f;
                if (away.sqrMagnitude > 0.05f)
                {
                    fleeing = true;
                    fleeAt = now + Random.Range(1.4f, 2.2f);
                    walker.GoTo(Guard.WalkOut(Position, away.normalized, Random.Range(3.5f, 5.5f)), 4.4f);
                }
            }
            if (fleeing && !walker.Arrived)
            {
                State = KingState.Afraid;
                Doing = "Running from an enemy";
                toEnd = false;
                Pose(Stance.Wary);
                return;
            }
            fleeing = false;
            bool attacked = near != null || now < life.HurtAt + 4;
            Stand(KingState.Afraid, attacked ? "Hiding behind his shields" : "Afraid of an enemy");
            Pose(attacked ? Stance.Crouched : Stance.Wary);
        }

        void Pose(Stance how)
        {
            if (stance == how) return;
            stance = how;
            if (figure != null) figure.SetStance(how);
        }

        void OnHurt(Life who, float hurt, Vector3 from)
        {
            if (who != life || !who.Standing) return;
            if (figure != null) figure.Jolt(Walker.Flat(Position - from), Mathf.Clamp(hurt / 16, 0.4f, 1.4f));
            if (Time.time < winceAt) return;
            winceAt = Time.time + 0.9f;
            nextThink = 0;
            if (figure != null) figure.Play(Gesture.Hit);
            Sounds.Play(Noise.ManHurt, Position + Vector3.up * 1.5f);
        }

        void OnFell(Life who)
        {
            if (who != life) return;
            State = KingState.Afraid;
            Doing = "Dead";
            rode = Rides;
            if (Rides) cart.Carry(false);
            walker.Lie(true);
            if (figure != null) figure.Play(Gesture.Die);
            Sounds.Play(Noise.ManFalls, Position);
        }

        void Stand(KingState state, string doing)
        {
            State = state;
            Doing = doing;
            toEnd = false;
            walker.Stop();
            walker.Face(Rides ? Vector3.zero : state == KingState.Afraid && Guard.Alarmed ? Guard.DangerPlace - Position : heading);
        }

        /// Looks at the player when he is near, otherwise now and then at something beside the path.
        void Glance(bool afraid)
        {
            if (figure == null) return;
            float now = Time.time;
            if (afraid && Guard.Alarmed) { figure.LookAt(Guard.DangerPlace + Vector3.up * 1.4f); looking = true; lookUntil = now + 0.5f; return; }
            bool near = player != null && (player.position - Position).sqrMagnitude < 25;
            if (looking)
            {
                if (now < lookUntil) { if (atPlayer && near) figure.LookAt(player.position + Vector3.up * 0.7f); return; }
                looking = atPlayer = false;
                figure.LookAhead();
                nextGlance = now + Random.Range(3f, 9f);
                return;
            }
            if (now < nextGlance) return;
            looking = true;
            atPlayer = near && Random.value < 0.6f;
            lookUntil = now + Random.Range(1.2f, 2.8f);
            Vector3 side = Quaternion.Euler(0, Random.Range(30f, 95f) * (Random.value < 0.5f ? -1 : 1), 0) * heading;
            figure.LookAt(atPlayer ? player.position + Vector3.up * 0.7f : Position + side * 9 + Vector3.up * Random.Range(0.5f, 3f));
        }

        bool Afraid()
        {
            float now = Time.time;
            if (now < nextLook) return now < calmAt;
            nextLook = now + 0.33f;
            bool was = now < calmAt;
            float reach = now < boldUntil ? Lurking - 1 : was ? Fear + 2 : Fear;
            var seen = Threat.Nearest(Position, reach, true);
            if (seen != null) calmAt = now + Calm;
            // Something that only lurks out there does not hold him for ever.
            if (!was || (seen != null && (seen.Position - Position).sqrMagnitude < Lurking * Lurking)) nearAt = now;
            if (was && now > nearAt + Courage) { boldUntil = now + 25; calmAt = 0; }
            return now < calmAt;
        }

        float strung = 1, lateSince;

        /// Where the men have fallen back, at a gate or on a bad stretch, the coachman holds the horses until the foremost are in front again.
        float Strung()
        {
            float behind = 0, now = Time.time, horses = CartBody.HorseAhead + 1.6f;
            bool close = false, late = false;
            if (Rides)
                foreach (var g in Guard.All)
                {
                    Vector3 off = Walker.Flat(g.Position - Position);
                    if (off.sqrMagnitude > 400 || g.Outpost || g.Rides || ArmyPlan.Home(g.Number).y < horses) continue;
                    float ahead = Vector3.Dot(off, Heading), aside = Vector3.Dot(off, new Vector3(Heading.z, 0, -Heading.x));
                    if (ahead < horses - 1) late = true; else if (ahead < horses + 1.3f && Mathf.Abs(aside) < 1.4f) close = true; // the horses would push him off the road
                }
            if (!late) lateSince = now; else if (now > lateSince + 50 || lateSince > now) lateSince = now;
            bool waits = close || late && now < lateSince + 14 && !Guard.Narrow; // whoever belongs before the horses gets time to come past them
            int men = 0;
            foreach (var g in Guard.All)
            {
                Vector3 off = Walker.Flat(g.Position - Position);
                if (off.sqrMagnitude > 2500 || g.Outpost) continue; // sent away, or on a post of his own
                behind += Mathf.Clamp(ArmyPlan.Home(g.Number).y - Vector3.Dot(off, Heading), -4, 14);
                men++;
            }
            float goal = men < 4 ? 1 : Mathf.Lerp(1, 0.5f, Mathf.InverseLerp(3, 8, behind / men));
            if (waits) goal = Mathf.Min(goal, 0.6f);
            return strung = Mathf.MoveTowards(strung, goal, waits ? 0.07f : 0.03f);
        }

        /// How well he is accompanied, from 0 (almost alone) to 1. Also notices the player for the first time.
        float Company()
        {
            float guard = float.MaxValue, friend = float.MaxValue;
            foreach (var g in Guard.All) guard = Mathf.Min(guard, (g.Position - Position).sqrMagnitude);
            guard = Mathf.Sqrt(guard);
            if (player == null)
            {
                var found = GameObject.FindWithTag("Player");
                if (found != null) player = found.transform;
            }
            if (player != null) friend = (player.position - Position).magnitude;

            if (friend < Greeting) started = true;
            if (guard < 12 || friend < 22) lonely = false;
            else if (guard > 15 && friend > 26) lonely = true;
            return Mathf.Max(Mathf.InverseLerp(14, 8, guard), Mathf.InverseLerp(25, 15, friend));
        }
    }
}
