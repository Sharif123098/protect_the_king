using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// The outer gate of the castle: two leaves of oak and iron, and before them a portcullis on a chain. Shut while the king is at home, open when he travels.
    /// A winch lifts it: first the iron, then the wings. What comes at night beats on it until it breaks, and by the next evening it is mended.
    public sealed class CastleGate : MonoBehaviour
    {
        public const float Strength = 380;
        const float Pace = 0.105f, Turns = 5.5f, LinkApart = 0.17f; // of the way in a second, by one man; turns of the winch; metres between two links of the chain

        [SerializeField] Transform[] leaves = new Transform[2];
        [SerializeField] BoxCollider block;
        [SerializeField] NavMeshObstacle obstacle;
        [SerializeField] Vector3 inward = Vector3.forward;
        [SerializeField] Transform portcullis, winch, chain;
        [SerializeField] float lifted = 4.2f; // how high the iron hangs when all is open

        float open = 1, wants = 1, health = Strength, shake, speed, help, helpUntil, clackAt;
        readonly Vector3[] still = new Vector3[2];
        Vector3 ironHome, chainHome;
        Transform player;
        bool torn, moving, waits;

        public static CastleGate Instance { get; private set; }
        public static bool Shut => Instance != null && Instance.wants <= 0 && !Instance.torn;
        public static bool Broken => Instance != null && Instance.torn;
        /// How much of it is left, 0 to 1.
        public static float Whole => Instance != null ? Instance.health / Strength : 1;
        /// Before its iron.
        public static Vector3 Place => Instance == null ? Vector3.zero : Instance.portcullis == null ? Instance.transform.position : Instance.transform.position - Instance.inward * 0.8f;
        /// From outside to inside.
        public static Vector3 Inward => Instance != null ? Instance.inward : Vector3.forward;
        /// How far it is open, 0 to 1.
        public static float Wide => Instance != null ? Instance.open : 1;
        public static bool Moving => Instance != null && !Instance.torn && !Mathf.Approximately(Instance.open, Instance.wants);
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
        }

        void Start() { var found = GameObject.FindWithTag("Player"); if (found != null) player = found.transform; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// Opens or shuts it, at once or slowly. Either way it is whole again.
        public static void Set(bool open, bool atOnce)
        {
            var it = Instance;
            if (it == null) return;
            it.torn = it.waits = false;
            it.health = Strength;
            it.wants = open ? 1 : 0;
            if (atOnce) { it.open = it.wants; it.speed = 0; it.moving = false; it.Lay(); }
            it.Bar();
            it.enabled = true;
        }

        /// The commander turns the winch too, in this frame: it goes nearly twice as fast.
        internal static void Crank() { if (Instance == null) return; Instance.helpUntil = Time.time + 0.15f; Instance.enabled = true; }

        /// Something beats on it.
        public static void Strike(float damage, Vector3 from)
        {
            var it = Instance;
            if (it == null || it.torn || it.wants > 0) return;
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

        /// It is a wall only when one can see that it is one.
        void Bar()
        {
            bool shut = wants <= 0 && !torn && open < 0.45f;
            if (block.enabled != shut) block.enabled = shut;
            if (obstacle.enabled != shut) obstacle.enabled = shut;
        }

        bool Under()
        {
            if (player == null) return false;
            Vector3 at = transform.InverseTransformPoint(player.position);
            return Mathf.Abs(at.x) < 2.2f && at.z > -1.7f && at.z < 1.9f && at.y < 5;
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time, to = torn ? 0.72f : wants;
            bool arrived = Mathf.Approximately(open, to);
            waits = !torn && !arrived && to < open && open < 0.75f && Under();
            help = Mathf.MoveTowards(help, now < helpUntil ? 1 : 0, dt * 3);
            speed = Mathf.MoveTowards(speed, arrived || waits ? 0 : torn ? 1.6f : Pace * (1 + 0.8f * help), dt * (torn ? 5 : waits ? 1 : 0.12f));
            float before = open;
            open = Mathf.MoveTowards(open, to, speed * dt);
            shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
            if (before != open && !torn) Sound(now, before);
            Bar();
            Lay();
            if (shake <= 0 && Mathf.Approximately(open, to)) { speed = 0; enabled = false; }
        }

        /// The pawl clacks, the hinges groan, and at the end it comes to rest.
        void Sound(float now, float before)
        {
            Vector3 at = transform.position + Vector3.up * 2;
            if (!moving) { moving = true; Sounds.Play(Noise.Scrape, at, 1); }
            if (Iron(open) > 0 && Iron(open) < 1 && now > clackAt)
            {
                clackAt = now + 0.05f / Mathf.Max(0.04f, speed);
                if (winch != null) Sounds.Play(Noise.Release, winch.position, 0.45f);
                if (Random.value < 0.35f) Sounds.Play(Noise.Scrape, at, 0.5f);
            }
            if (before < 0.42f != open < 0.42f) Sounds.Play(Noise.ChestOpen, at, 1); // the wings
            if (open <= 0) { moving = false; shake = 0.5f; Sounds.Play(Noise.HugeStep, transform.position, 0.8f); Sounds.Play(Noise.SteelHit, transform.position + Vector3.up * 0.3f, 0.8f); }
            else if (open >= 1) { moving = false; Sounds.Play(Noise.WoodHit, at, 0.7f); }
        }

        /// The iron goes up in the first part of the way.
        static float Iron(float open) => Mathf.InverseLerp(0, 0.62f, open);

        /// Broken, one leaf hangs crooked, and the iron is stuck askew.
        void Lay()
        {
            float jolt = shake * shake * Mathf.Sin(Time.time * 55), wings = portcullis == null ? open : Mathf.InverseLerp(0.4f, 1, open);
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                float turn = Mathf.SmoothStep(0, 1, wings) * 97 + jolt * 1.6f;
                if (torn && i == 1) turn *= 0.8f;
                leaves[i].localRotation = Quaternion.Euler(torn ? 3 : 0, side * turn, torn ? (i == 1 ? -5 : 2.5f) * Mathf.Clamp01(open * 1.5f) : 0);
                leaves[i].localPosition = still[i] + Vector3.forward * (jolt * 0.03f);
            }
            if (portcullis == null) return;
            float iron = Iron(open);
            iron = Mathf.Lerp(iron, Mathf.SmoothStep(0, 1, iron), 0.4f);
            portcullis.localPosition = ironHome + new Vector3(0, lifted * (torn ? Mathf.Max(iron, 0.8f) : iron), jolt * 0.035f);
            portcullis.localRotation = Quaternion.Euler(0, 0, torn ? 4 : 0);
            if (winch != null) winch.localRotation = Quaternion.Euler(0, 0, iron * Turns * 360);
            if (chain != null) chain.localPosition = chainHome + Vector3.down * Mathf.Repeat(iron * lifted, LinkApart);
        }
    }
}
