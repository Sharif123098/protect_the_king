using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// The outer gate of the castle: two leaves of oak and iron. Shut while the king is at home, open when he travels. What comes at night beats on it until it breaks, and by the next evening it is mended.
    public sealed class CastleGate : MonoBehaviour
    {
        public const float Strength = 380;

        [SerializeField] Transform[] leaves = new Transform[2];
        [SerializeField] BoxCollider block;
        [SerializeField] NavMeshObstacle obstacle;
        [SerializeField] Vector3 inward = Vector3.forward;

        float open = 1, wants = 1, health = Strength, shake, speed;
        readonly Vector3[] still = new Vector3[2];
        bool torn;

        public static CastleGate Instance { get; private set; }
        public static bool Shut => Instance != null && Instance.wants <= 0 && !Instance.torn;
        public static bool Broken => Instance != null && Instance.torn;
        /// How much of it is left, 0 to 1.
        public static float Whole => Instance != null ? Instance.health / Strength : 1;
        public static Vector3 Place => Instance != null ? Instance.transform.position : Vector3.zero;
        /// From outside to inside.
        public static Vector3 Inward => Instance != null ? Instance.inward : Vector3.forward;

        /// For the builder.
        public void Assign(Transform left, Transform right, BoxCollider block, NavMeshObstacle obstacle, Vector3 inward)
        {
            leaves = new[] { left, right };
            this.block = block;
            this.obstacle = obstacle;
            this.inward = inward;
        }

        void Awake() { Instance = this; for (int i = 0; i < 2; i++) still[i] = leaves[i].localPosition; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        /// Opens or shuts it, at once or slowly. Either way it is whole again.
        public static void Set(bool open, bool atOnce)
        {
            var it = Instance;
            if (it == null) return;
            it.torn = false;
            it.health = Strength;
            it.wants = open ? 1 : 0;
            if (atOnce) { it.open = it.wants; it.Lay(); }
            else if (!Mathf.Approximately(it.open, it.wants)) Sounds.Play(Noise.Scrape, it.transform.position + Vector3.up * 2, 1);
            it.Bar();
            it.enabled = true;
        }

        /// Something beats on it.
        public static void Strike(float damage, Vector3 from)
        {
            var it = Instance;
            if (it == null || it.torn || it.wants > 0) return;
            it.health -= damage;
            it.shake = 1;
            it.enabled = true;
            Sounds.Play(Noise.WoodHit, from + Vector3.up * 1.3f, 1);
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

        void Bar()
        {
            bool shut = wants <= 0 && !torn;
            block.enabled = shut;
            obstacle.enabled = shut;
        }

        void Update()
        {
            float dt = Time.deltaTime, to = torn ? 0.72f : wants;
            speed = Mathf.MoveTowards(speed, Mathf.Approximately(open, to) ? 0 : torn ? 1.6f : 0.24f, dt * (torn ? 5 : 0.2f));
            open = Mathf.MoveTowards(open, to, speed * dt);
            shake = Mathf.MoveTowards(shake, 0, dt * 2.5f);
            Lay();
            if (shake <= 0 && Mathf.Approximately(open, to)) { speed = 0; enabled = false; }
        }

        /// Broken, one leaf hangs crooked.
        void Lay()
        {
            float jolt = shake * shake * Mathf.Sin(Time.time * 55);
            for (int i = 0; i < 2; i++)
            {
                int side = i * 2 - 1;
                float turn = Mathf.SmoothStep(0, 1, open) * 97 + jolt * 1.6f;
                if (torn && i == 1) turn *= 0.8f;
                leaves[i].localRotation = Quaternion.Euler(torn ? 3 : 0, side * turn, torn ? (i == 1 ? -5 : 2.5f) * Mathf.Clamp01(open * 1.5f) : 0);
                leaves[i].localPosition = still[i] + Vector3.forward * (jolt * 0.03f);
            }
        }
    }
}
