using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// What great blows and throws need besides claws: a glimmer on the ground where one should not stand, stones that fly, and earth that bursts. Everything is made once and used again.
    sealed class Menace : MonoBehaviour
    {
        const int Stones = 4;
        struct Stone { public Transform it, hand; public Creature by; public Vector3 speed; public float damage, until; public bool flies; }

        static Menace instance;
        readonly Stone[] stones = new Stone[Stones];
        Transform ring;
        Material glow;
        Creature warner;
        float warnFrom, warnTo, wide;

        static Menace It
        {
            get
            {
                if (instance != null) return instance;
                instance = new GameObject("Menace").AddComponent<Menace>();
                instance.Make();
                return instance;
            }
        }

        static MeshRenderer Part(string name, Transform on, Mesh mesh, Material material)
        {
            var part = new GameObject(name);
            part.transform.SetParent(on, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = part.AddComponent<MeshRenderer>();
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            part.SetActive(false);
            return skin;
        }

        void Make()
        {
            glow = OrderMarker.GlowMaterial(Color.clear);
            ring = Part("Warning", transform, OrderMarker.GlowMesh(1, 0.12f, 0), glow).transform;
            var s = new Shape(true);
            s.Ball(Vector3.zero, new Vector3(0.13f, 0.1f, 0.12f), Ink.Grey, -90, 7, 5);
            s.Ball(new Vector3(0.05f, 0.03f, 0.02f), new Vector3(0.09f, 0.09f, 0.1f), Ink.Umber, -90, 6, 4);
            var mesh = s.Finish("Thrown Stone", null);
            for (int i = 0; i < Stones; i++) stones[i].it = Part("Stone", transform, mesh, Ambushes.Stuff).transform;
        }

        void OnDestroy() { if (glow != null) Destroy(glow); if (instance == this) instance = null; }

        /// Here something will come down in so many seconds.
        public static void Warn(Creature by, float radius, float seconds)
        {
            var it = It;
            it.warnFrom = Time.time; it.warnTo = Time.time + seconds; it.wide = radius; it.warner = by;
            it.ring.position = by.Position + Vector3.up * 0.06f;
            it.ring.gameObject.SetActive(true);
        }

        /// It has a stone in its hand.
        public static void Lift(Creature by, Transform hand, float seconds)
        {
            var it = It;
            int free = 0;
            for (int i = 0; i < Stones; i++) if (!it.stones[i].it.gameObject.activeSelf) { free = i; break; }
            ref var one = ref it.stones[free];
            one.by = by; one.hand = hand; one.flies = false; one.until = Time.time + seconds + 0.5f;
            one.it.localScale = Vector3.one * (by.Kind == Kind.Rootfiend ? 2.1f : 1);
            one.it.position = hand.position;
            one.it.gameObject.SetActive(true);
        }

        /// In a low arc to where he stands now: who goes on walking is missed.
        public static void Throw(Creature by, Life at, float damage)
        {
            var it = It;
            for (int i = 0; i < Stones; i++)
            {
                ref var one = ref it.stones[i];
                if (one.by != by || one.flies || !one.it.gameObject.activeSelf) continue;
                if (at == null) { one.it.gameObject.SetActive(false); return; }
                Vector3 to = at.Position + Vector3.up * 0.9f - one.it.position;
                float time = Mathf.Clamp(to.magnitude / 11, 0.35f, 1.4f);
                one.speed = to / time + Vector3.up * (4.9f * time);
                one.damage = damage; one.flies = true; one.until = Time.time + time + 1.2f;
                Sounds.Play(Noise.Swing, one.it.position, 0.8f);
            }
        }

        /// The ground bursts and dust stands in the air.
        public static void Quake(Vector3 place, float strong)
        {
            if (Physics.Raycast(place + Vector3.up, Vector3.down, out var hit, 3, 1, QueryTriggerInteraction.Ignore)) place = hit.point;
            Bursts.At(place + Vector3.up * 0.1f, Vector3.up, Bursts.Matter.Bark, 1 + strong * 0.5f);
            Sounds.Play(Noise.ManFalls, place, Mathf.Min(1, 0.6f + 0.3f * strong));
            var volley = Volley.Instance;
            if (volley == null) return;
            for (int i = 0; i < 4; i++)
            {
                Vector3 way = Quaternion.Euler(0, i * 90 + Random.Range(-30f, 30f), 0) * Vector3.forward;
                volley.Smoke(place + way * (0.4f * strong), way * (1.6f * strong) + Vector3.up * 0.3f, Random.Range(0.6f, 1.1f), 0.35f * strong, new Color(0.24f, 0.2f, 0.16f, 0.3f));
            }
        }

        void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            if (ring.gameObject.activeSelf)
            {
                float t = Mathf.InverseLerp(warnFrom, warnTo, now);
                if (now > warnTo + 0.2f || warner == null || now < warnTo && !warner.Threatening) ring.gameObject.SetActive(false);
                else
                {
                    ring.localScale = new Vector3(wide * (0.55f + 0.45f * t), 1, wide * (0.55f + 0.45f * t));
                    glow.color = new Color(1, 0.3f - 0.15f * t, 0.08f, (now > warnTo ? 0.5f - (now - warnTo) * 2.5f : 0.08f + 0.24f * t) * (0.85f + 0.15f * Mathf.Sin(now * 23)));
                }
            }
            for (int i = 0; i < Stones; i++)
            {
                ref var one = ref stones[i];
                if (one.it == null || !one.it.gameObject.activeSelf) continue;
                if (now > one.until) { one.it.gameObject.SetActive(false); continue; }
                if (!one.flies)
                {
                    if (one.by == null || !one.by.Lives || one.hand == null) { one.it.gameObject.SetActive(false); continue; }
                    one.it.SetPositionAndRotation(one.hand.position + Vector3.down * 0.08f, one.hand.rotation);
                    continue;
                }
                Vector3 from = one.it.position, step = one.speed * dt;
                one.speed += Vector3.down * (9.8f * dt);
                one.it.Rotate(520 * dt, 160 * dt, 0);
                one.it.position = from + step;
                Life met = null;
                foreach (var life in Life.All)
                {
                    if (!life.Standing) continue;
                    Vector3 to = life.Position - one.it.position;
                    if (to.y < 0.6f && to.y > -2 && to.x * to.x + to.z * to.z < 0.22f) { met = life; break; }
                }
                if (met != null) met.TakeHit(one.damage, from - step.normalized);
                else if (!Physics.Raycast(from, step, step.magnitude + 0.05f, 1, QueryTriggerInteraction.Ignore)) continue;
                Bursts.At(one.it.position, -step.normalized, Bursts.Matter.Bark, 0.8f);
                Sounds.Play(met != null ? Noise.FleshHit : Noise.ManFalls, one.it.position, 0.6f);
                one.it.gameObject.SetActive(false);
            }
        }
    }
}
