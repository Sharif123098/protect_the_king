using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// The outer gate of the castle: two leaves of oak and iron, and before them a portcullis on a chain. Shut while the king is at home, open when he travels.
    /// A winch lifts it: first the iron, then the wings. Each wing can also be opened and shut by itself; the iron hangs up as long as one of them stands open.
    /// What comes at night beats on it until it breaks, and by the next evening it is mended.
    public sealed class CastleGate : MonoBehaviour
    {
        public const float Strength = 380;
        const float Pace = 0.17f, Swing = 0.175f, ByHand = 0.36f, Turns = 5.5f, LinkApart = 0.17f; // of the way of the iron in a second, by one man; of a wing with the winch, and pushed by hand; turns of the winch; metres between two links of the chain
        const float Clear = 0.6f, Ajar = 0.37f; // so high is the iron when the wings may move; so far are the wings shut when it may come down

        [SerializeField] Transform[] leaves = new Transform[2];
        [SerializeField] BoxCollider block;
        [SerializeField] NavMeshObstacle obstacle;
        [SerializeField] Vector3 inward = Vector3.forward;
        [SerializeField] Transform portcullis, winch, chain;
        [SerializeField] float lifted = 4.2f; // how high the iron hangs when all is open

        float iron = 1, ironSpeed, health = Strength, shake, help, helpUntil, clackAt;
        readonly float[] wing = { 1, 1 }, wish = { 1, 1 }, wingSpeed = new float[2];
        readonly bool[] byHand = new bool[2];
        readonly Vector3[] still = new Vector3[2];
        Vector3 ironHome, chainHome;
        Transform player;
        BoxCollider halfBlock; // before one wing, while the other stands open
        NavMeshObstacle halfObstacle;
        bool torn, winds, waits;

        public static CastleGate Instance { get; private set; }
        public static bool Shut => Instance != null && !Instance.AnyWish && !Instance.torn;
        /// One wing is to stand open and the other shut.
        public static bool Half => Instance != null && !Instance.torn && Instance.wish[0] != Instance.wish[1];
        /// The wing on this side (0 left, 1 right, seen from outside) is to stand open.
        public static bool LeafOpen(int side) => Instance == null || Instance.torn || Instance.wish[side] > 0;
        public static bool LeafMoves(int side) => Instance != null && !Instance.torn && Instance.wing[side] != Instance.wish[side];
        bool AnyWish => wish[0] > 0 || wish[1] > 0;
        public static bool Broken => Instance != null && Instance.torn;
        /// How much of it is left, 0 to 1.
        public static float Whole => Instance != null ? Instance.health / Strength : 1;
        /// Before its iron.
        public static Vector3 Place => Instance == null ? Vector3.zero : Instance.portcullis == null ? Instance.transform.position : Instance.transform.position - Instance.inward * 0.8f;
        /// From outside to inside.
        public static Vector3 Inward => Instance != null ? Instance.inward : Vector3.forward;
        /// How far it is open, 0 to 1.
        public static float Wide => Instance != null ? Instance.Way : 1;
        float Way { get { float w = Mathf.Max(wing[0], wing[1]); return w > 0 ? Mathf.Max(iron * 0.62f, 0.4f + 0.6f * w) : iron * 0.62f; } }
        public static bool Moving => Instance != null && !Instance.torn && (Winds || LeafMoves(0) || LeafMoves(1));
        /// Somebody has to turn the winch.
        public static bool Winds => Instance != null && !Instance.torn && Instance.iron != (Instance.AnyWish ? 1 : 0);
        /// The commander stands under the iron, so it does not come down.
        public static bool Waits => Instance != null && Instance.waits;
        /// The winch: z runs through its axle.
        public static Transform Winch => Instance != null ? Instance.winch : null;

        /// For the builder.
        public void Assign(Transform left, Transform right, BoxCollider block, NavMeshObstacle obstacle, Vector3 inward)
        {
            leaves = new[] { left, right };
            this.block = block;
            this.obstacle = obstacle;
            this.inward = inward;
        }

        public void AssignIron(Transform iron, Transform winch, Transform chain, float lifted) { portcullis = iron; this.winch = winch; this.chain = chain; this.lifted = lifted; }

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < 2; i++) still[i] = leaves[i].localPosition;
            if (portcullis != null) ironHome = portcullis.localPosition;
            if (chain != null) chainHome = chain.localPosition;
            var half = new GameObject("Half Shut") { layer = gameObject.layer };
            half.transform.SetParent(transform, false);
            halfBlock = half.AddComponent<BoxCollider>();
            halfBlock.size = new Vector3(block.size.x / 2, block.size.y, block.size.z);
            halfBlock.enabled = false;
            halfObstacle = half.AddComponent<NavMeshObstacle>();
            halfObstacle.shape = NavMeshObstacleShape.Box;
            halfObstacle.size = new Vector3(block.size.x / 2, obstacle.size.y, obstacle.size.z);
            halfObstacle.center = halfBlock.center = Vector3.up * block.center.y;
            halfObstacle.carving = true;
            halfObstacle.enabled = false;
        }

        void Start() { var found = GameObject.FindWithTag("Player"); if (found != null) player = found.transform; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// Opens or shuts all of it, at once or slowly. Either way it is whole again.
        public static void Set(bool open, bool atOnce)
        {
            var it = Instance;
            if (it == null) return;
            it.Heal();
            it.wish[0] = it.wish[1] = open ? 1 : 0;
            it.byHand[0] = it.byHand[1] = false;
            if (atOnce) { it.iron = it.wing[0] = it.wing[1] = it.wish[0]; it.ironSpeed = it.wingSpeed[0] = it.wingSpeed[1] = 0; it.winds = false; it.Lay(); }
            it.Bar();
            it.enabled = true;
        }

        /// Only one wing: 0 left, 1 right, seen from outside. Pushed by hand it goes faster.
        public static void SetLeaf(int side, bool open, bool hand = true)
        {
            var it = Instance;
            if (it == null || it.torn) return;
            it.wish[side] = open ? 1 : 0;
            it.byHand[side] = hand;
            it.Bar();
            it.enabled = true;
        }

        void Heal() { torn = waits = false; health = Strength; }

        /// The middle of a wing as it hangs now, as high as a hand.
        internal static Vector3 LeafPlace(int side)
        {
            var it = Instance;
            Vector3 p = it.leaves[side].TransformPoint(new Vector3((side == 0 ? 1 : -1) * it.block.size.x * 0.27f, 0, 0));
            p.y = it.transform.position.y + 1.25f;
            return p;
        }

        /// The commander turns the winch too, in this frame: it goes nearly twice as fast.
        internal static void Crank() { if (Instance == null) return; Instance.helpUntil = Time.time + 0.15f; Instance.enabled = true; }

        /// Something beats on it.
        public static void Strike(float damage, Vector3 from)
        {
            var it = Instance;
            if (it == null || it.torn || it.AnyWish) return;
            it.health -= damage;
            it.shake = 1;
            it.enabled = true;
            Sounds.Play(it.portcullis != null && it.health > Strength * 0.5f ? Noise.SteelHit : Noise.WoodHit, from + Vector3.up * 1.3f, 1);
            if (it.health > 0) return;
            it.torn = true;
            Sounds.Play(Noise.TreeFall, it.transform.position + Vector3.up * 1.5f, 1);
            Sounds.Play(Noise.Scrape, it.transform.position + Vector3.up * 2, 1);
            it.Bar();
        }

        /// The commander leans against it.
        internal static void Brace(float dt) { if (Instance != null && !Instance.torn) Instance.health = Mathf.Min(Strength, Instance.health + dt * 9); }

        /// After a raid the men prop it up again.
        public static void Mend() { if (Broken) Set(false, false); else if (Instance != null) Instance.health = Strength; }

        /// It is a wall only when one can see that it is one: all of it, or the side of the wing that is shut.
        void Bar()
        {
            bool left = Bars(0), right = Bars(1), all = left && right, half = left != right;
            bool wall = all || !torn && portcullis != null && AnyWish && iron < 0.5f; // nobody walks through the iron while it goes up, though the others already see their way
            if (block.enabled != wall) block.enabled = wall;
            if (obstacle.enabled != all) obstacle.enabled = all;
            if (half)
            {
                float x = block.size.x * (left ? -0.25f : 0.25f);
                if (halfBlock.transform.localPosition.x != x) halfBlock.transform.localPosition = new Vector3(x, 0, 0);
            }
            if (halfBlock.enabled != half) halfBlock.enabled = half;
            if (halfObstacle.enabled != half) halfObstacle.enabled = half;
        }

        bool Bars(int side) => wish[side] <= 0 && !torn && (portcullis != null && !AnyWish ? iron < 0.73f && wing[side] < 0.09f : wing[side] < 0.3f);

        /// Under the iron, or where a wing swings. side: 0 or 1 for one wing, -1 for all.
        bool Under(int side)
        {
            if (player == null) return false;
            Vector3 at = transform.InverseTransformPoint(player.position);
            return Mathf.Abs(at.x) < 2.2f && at.z > -1.7f && at.z < 1.9f && at.y < 5 && (side < 0 || (side == 0 ? at.x < 0.35f : at.x > -0.35f));
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time, wayBefore = Mathf.Max(wing[0], wing[1]), before = iron;
            help = Mathf.MoveTowards(help, now < helpUntil ? 1 : 0, dt * 3);
            waits = false;
            // The iron: up before a wing opens, down after both are nearly shut.
            float to = torn || AnyWish ? 1 : 0;
            bool rests = iron == to || to < iron && (wayBefore > Ajar || Under(-1));
            if (iron != to && rests && wayBefore <= Ajar) waits = true;
            ironSpeed = Mathf.MoveTowards(ironSpeed, rests ? 0 : torn ? 2.4f : Pace * (1 + 0.8f * help), dt * (torn ? 8 : waits ? 1.6f : 0.2f));
            iron = Mathf.MoveTowards(iron, to, ironSpeed * dt);
            bool still_ = iron == to;
            for (int i = 0; i < 2; i++)
            {
                float goal = torn ? 0.53f : wish[i], was = wing[i];
                bool stands = was == goal || goal > was && !torn && portcullis != null && iron < Clear || !torn && goal < was && was < 0.75f && Under(i);
                if (was != goal && goal < was && stands) waits = true;
                wingSpeed[i] = Mathf.MoveTowards(wingSpeed[i], stands ? 0 : torn ? 1.6f : byHand[i] ? ByHand : Swing * (1 + 0.8f * help), dt * (torn ? 5 : stands ? 1.6f : 0.45f));
                wing[i] = Mathf.MoveTowards(was, goal, wingSpeed[i] * dt);
                if (was != wing[i] && !torn)
                {
                    if (was < 0.04f != wing[i] < 0.04f) Sounds.Play(Noise.ChestOpen, LeafPlace(i) + Vector3.up, 1);
                    if (wing[i] <= 0) { shake = Mathf.Max(shake, 0.4f); Sounds.Play(Noise.WoodHit, LeafPlace(i), 0.9f); }
                    else if (wing[i] >= 1) Sounds.Play(Noise.WoodHit, LeafPlace(i), 0.6f);
                    else if (was < 0.5f != wing[i] < 0.5f) Sounds.Play(Noise.Scrape, LeafPlace(i), 0.6f); // the hinges
                }
                still_ &= wing[i] == goal;
            }
            shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
            if (before != iron && !torn) Sound(now);
            Bar();
            Lay();
            if (shake <= 0 && still_) { ironSpeed = wingSpeed[0] = wingSpeed[1] = 0; enabled = false; }
        }

        /// The pawl clacks, and at the end the iron comes to rest.
        void Sound(float now)
        {
            Vector3 at = transform.position + Vector3.up * 2;
            if (!winds) { winds = true; Sounds.Play(Noise.Scrape, at, 1); }
            if (iron > 0 && iron < 1 && now > clackAt)
            {
                clackAt = now + 0.08f / Mathf.Max(0.065f, ironSpeed);
                if (winch != null) Sounds.Play(Noise.Release, winch.position, 0.45f);
                if (Random.value < 0.35f) Sounds.Play(Noise.Scrape, at, 0.5f);
            }
            if (iron <= 0) { winds = false; shake = 0.5f; Sounds.Play(Noise.HugeStep, transform.position, 0.8f); Sounds.Play(Noise.SteelHit, transform.position + Vector3.up * 0.3f, 0.8f); }
            else if (iron >= 1) { winds = false; Sounds.Play(Noise.WoodHit, at, 0.7f); }
        }

        /// Broken, one leaf hangs crooked, and the iron is stuck askew.
        void Lay()
        {
            float jolt = shake * shake * Mathf.Sin(Time.time * 55);
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                float turn = Mathf.SmoothStep(0, 1, wing[i]) * 88 + jolt * 1.6f;
                if (torn && i == 1) turn *= 0.8f;
                leaves[i].localRotation = Quaternion.Euler(torn ? 3 : 0, side * turn, torn ? (i == 1 ? -5 : 2.5f) * Mathf.Clamp01(wing[i] * 2) : 0);
                leaves[i].localPosition = still[i] + Vector3.forward * (jolt * 0.03f);
            }
            if (portcullis == null) return;
            float high = Mathf.Lerp(iron, Mathf.SmoothStep(0, 1, iron), 0.4f);
            portcullis.localPosition = ironHome + new Vector3(0, lifted * (torn ? Mathf.Max(high, 0.8f) : high), jolt * 0.035f);
            portcullis.localRotation = Quaternion.Euler(0, 0, torn ? 4 : 0);
            if (winch != null) winch.localRotation = Quaternion.Euler(0, 0, high * Turns * 360);
            if (chain != null) chain.localPosition = chainHome + Vector3.down * Mathf.Repeat(high * lifted, LinkApart);
        }
    }
}
