using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The fire of the alchemist and the light of the monk: flasks in the air, burning ground, rings of light. Made when it is needed first.
    public sealed class Wonders : MonoBehaviour
    {
        const int MostFlasks = 4, MostFires = 4, MostPulses = 8, MostLights = 3;
        const float Wide = 2.3f, Burning = 8.5f, Fall = 9.8f, Tick = 0.6f;

        struct Flask { public Vector3 at, speed, to; public float until, damage, spin; }
        struct Fire { public Vector3 at; public float born, until, tickAt, damage, seed; }
        struct Glint { public Vector3 at; public Color colour; public float born, lasts, radius, bright; }

        static Wonders one;
        static Wonders One
        {
            get
            {
                if (one == null && Volley.Instance != null) one = new GameObject("Wonders").AddComponent<Wonders>();
                return one;
            }
        }

        readonly Flask[] flasks = new Flask[MostFlasks];
        readonly Fire[] fires = new Fire[MostFires];
        readonly Glint[] pulses = new Glint[MostPulses];
        readonly Light[] lights = new Light[MostLights];
        int nextFlask, nextFire, nextPulse;
        bool rests;
        static Mesh ring, bottle;
        MaterialPropertyBlock tint;
        Transform eye;
        static readonly int colourId = Shader.PropertyToID("_Color");

        void Awake()
        {
            tint = new MaterialPropertyBlock();
            if (ring == null) ring = OrderMarker.GlowMesh(1, 0.16f, 0);
            if (bottle == null)
            {
                var s = new Shape(true) { Group = 1 };
                s.At(Vector3.up);
                FigureBody.Flask(s, Vector3.zero, 1.5f, Ink.EmberGlow);
                bottle = s.Finish("Thrown Flask", null);
                var spots = bottle.vertices;
                for (int i = 0; i < spots.Length; i++) spots[i].y -= 1;
                bottle.vertices = spots;
                bottle.RecalculateBounds();
            }
            for (int i = 0; i < MostLights; i++)
            {
                var lamp = lights[i] = new GameObject("Light").AddComponent<Light>();
                lamp.transform.SetParent(transform, false);
                lamp.type = LightType.Point;
                lamp.shadows = LightShadows.None;
                lamp.enabled = false;
            }
        }

        // ---- What the men do

        /// A flask on its way to a place, where it bursts into flames. damage: what the fire does in a second.
        internal static void Throw(Vector3 from, Vector3 to, float damage)
        {
            var w = One;
            if (w == null) return;
            Vector3 way = to - from;
            float time = Mathf.Clamp(way.magnitude / 13, 0.45f, 1.3f);
            w.flasks[w.nextFlask] = new Flask { at = from, to = to, speed = way / time + Vector3.up * (0.5f * Fall * time), until = Time.time + time, damage = damage, spin = Random.value * 360 };
            w.nextFlask = (w.nextFlask + 1) % MostFlasks;
            w.rests = false;
        }

        /// A ring of light that runs outwards over the ground. bright: how strongly it lights up everything, 0: not at all.
        internal static void Pulse(Vector3 at, float radius, Color colour, float lasts, float bright)
        {
            var w = One;
            if (w == null) return;
            w.pulses[w.nextPulse] = new Glint { at = at, radius = radius, colour = colour, born = Time.time, lasts = lasts, bright = bright };
            w.nextPulse = (w.nextPulse + 1) % MostPulses;
            w.rests = false;
        }

        internal static bool FireNear(Vector3 place, float reach, out Vector3 fire)
        {
            fire = default;
            if (one == null || one.rests) return false;
            foreach (var f in one.fires) if (f.until > Time.time && (f.at - place).sqrMagnitude < reach * reach) { fire = f.at; return true; }
            return false;
        }

        internal static bool Burns(Vector3 place) => FireNear(place, Wide * 1.7f, out _);

        /// What goes on just now, for tests.
        internal static string Told
        {
            get
            {
                if (one == null) return "no wonders";
                string all = one.rests ? "rests" : "burning:";
                foreach (var f in one.fires) if (f.until > Time.time) all += " " + (f.until - Time.time).ToString("0.0") + " s at " + f.at.ToString("0");
                foreach (var f in one.flasks) if (f.until > 0) all += " flying";
                return all;
            }
        }

        /// For a picture between two frames.
        internal static void DrawAgain() { if (one != null) one.LateUpdate(); }

        // ---- Every frame

        void LateUpdate()
        {
            if (rests) return;
            float now = Time.time, dt = Time.deltaTime;
            if (eye == null) { if (Camera.main == null) return; eye = Camera.main.transform; }
            bool any = false;
            int lit = 0;
            for (int i = 0; i < MostFlasks; i++)
            {
                ref var f = ref flasks[i];
                if (f.until <= 0) continue;
                any = true;
                if (now >= f.until) { Burst(f, now); f.until = 0; continue; }
                f.at += f.speed * dt;
                f.speed.y -= Fall * dt;
                Draw(bottle, Volley.Instance.Solid, Matrix4x4.TRS(f.at, Quaternion.Euler(now * 540 + f.spin, f.spin, 0), Vector3.one), null);
                Spot(f.at, 0.2f, 0.2f, new Color(1, 0.6f, 0.2f, 0.6f));
            }
            for (int i = 0; i < MostFires; i++)
            {
                ref var f = ref fires[i];
                if (f.until <= now) continue;
                any = true;
                if (now >= f.tickAt) { f.tickAt = now + Tick; Scorch(f); }
                Blaze(f, now, ref lit);
            }
            for (int i = 0; i < MostPulses; i++)
            {
                var p = pulses[i];
                float t = p.lasts > 0 ? (now - p.born) / p.lasts : 1;
                if (t >= 1) continue;
                any = true;
                float left = (1 - t) * (1 - t);
                var colour = p.colour;
                colour.a *= left;
                tint.SetColor(colourId, colour);
                float r = p.radius * (0.15f + 0.85f * Mathf.Sqrt(t));
                Draw(ring, Volley.Instance.Shine, Matrix4x4.TRS(p.at + Vector3.up * 0.06f, Quaternion.identity, new Vector3(r, 1 + 3 * left, r)), tint);
                if (p.bright <= 0) continue;
                Spot(p.at + Vector3.up * (1.2f + t), 2.2f * (1 + t), 2.2f * (1 + t), new Color(colour.r, colour.g, colour.b, 0.4f * left));
                Shed(ref lit, p.at + Vector3.up * 2.2f, colour, p.bright * Mathf.Min(1, t * 8) * left, p.radius * 3);
            }
            for (; lit < MostLights; lit++) if (lights[lit].enabled) lights[lit].enabled = false;
            rests = !any;
        }

        void Shed(ref int lit, Vector3 at, Color colour, float strength, float range)
        {
            if (lit >= MostLights || strength < 0.05f || (at - eye.position).sqrMagnitude > 3600) return;
            var lamp = lights[lit++];
            lamp.transform.position = at;
            lamp.color = new Color(colour.r, colour.g, colour.b);
            lamp.intensity = strength;
            lamp.range = range;
            if (!lamp.enabled) lamp.enabled = true;
        }

        void Burst(in Flask f, float now)
        {
            Vector3 at = f.to;
            if (Physics.Raycast(at + Vector3.up * 1.2f, Vector3.down, out var hit, 3, ~(1 << 2), QueryTriggerInteraction.Ignore)) at = hit.point;
            fires[nextFire] = new Fire { at = at, born = now, until = now + Burning, tickAt = now, damage = f.damage * 0.55f, seed = Random.value * 50 };
            nextFire = (nextFire + 1) % MostFires;
            Pulse(at, Wide * 1.5f, new Color(1, 0.55f, 0.15f, 0.9f), 0.5f, 0);
            Sounds.Play(Noise.FireUp, at + Vector3.up * 0.4f, 1.5f);
            Sounds.Play(Noise.Parry, at, 0.35f);
        }

        /// Everything of theirs that stands in it burns. Wood burns best.
        void Scorch(in Fire f)
        {
            for (int i = Threat.All.Count - 1; i >= 0; i--)
            {
                var t = Threat.All[i];
                float reach = Wide + t.Girth * 0.6f;
                if (!t.Alive || t.Hidden || Walker.Flat(t.Position - f.at).sqrMagnitude > reach * reach) continue;
                float much = t.TryGetComponent<Creature>(out var who) ? who.Kind == Kind.Rootfiend ? 2.4f : who.Kind == Kind.Zombie ? 1.4f : who.Kind == Kind.Wraith ? 0.5f : 1 : 0.5f;
                t.TakeHit(f.damage * much, f.at);
            }
        }

        void Blaze(in Fire f, float now, ref int lit)
        {
            float age = now - f.born, left = Mathf.Clamp01((f.until - now) / 2.5f) * Mathf.Clamp01(age * 5), flares = 1 + Mathf.Max(0, 0.35f - age) * 3;
            float away = (f.at - eye.position).sqrMagnitude;
            if (away > 4900) return;
            tint.SetColor(colourId, new Color(1, 0.4f, 0.08f, 0.5f * left));
            Draw(Volley.Instance.Disc, Volley.Instance.Shine, Matrix4x4.TRS(f.at + Vector3.up * 0.07f, Quaternion.Euler(90, 0, 0), new Vector3(Wide * 1.15f, Wide * 1.15f, 1)), tint);
            int tongues = Application.isMobilePlatform ? 11 : 18;
            for (int i = 0; i < tongues; i++)
            {
                float a = i * 2.39996f + f.seed, r = Wide * 0.9f * Mathf.Sqrt((i + 0.4f) / tongues), beat = now * (1.5f + i % 3 * 0.35f) + i * 0.37f + f.seed, rise = beat - Mathf.Floor(beat);
                float high = (1.35f - r * 0.3f) * flares * Mathf.Lerp(0.7f, 1.25f, Mathf.PerlinNoise(now * 1.7f, i * 3.1f + f.seed));
                Vector3 at = f.at + new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r);
                float body = Mathf.Sin(Mathf.Min(1, rise * 1.15f) * Mathf.PI), size = 0.4f * (1.2f - rise * 0.8f);
                Spot(at + Vector3.up * (0.2f + rise * high * left), size, size * 1.7f, new Color(1, Mathf.Lerp(0.72f, 0.2f, rise), Mathf.Lerp(0.26f, 0.03f, rise), 0.8f * body * left));
                if (i % 3 == 0) Spot(at + Vector3.up * 0.24f, 0.5f, 0.42f, new Color(1, 0.8f, 0.36f, 0.6f * left)); // the hot foot of the flames
            }
            Shed(ref lit, f.at + Vector3.up * 1.3f, new Color(1, 0.5f, 0.17f), 15 * left * flares * Mathf.Lerp(0.75f, 1.15f, Mathf.PerlinNoise(now * 7, f.seed)), 13);
        }

        void Spot(Vector3 at, float wide, float high, Color colour)
        {
            tint.SetColor(colourId, colour);
            Vector3 way = Walker.Flat(at - eye.position);
            Draw(Volley.Instance.Disc, Volley.Instance.Shine, Matrix4x4.TRS(at, way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : eye.rotation, new Vector3(wide, high, 1)), tint);
        }

        static void Draw(Mesh mesh, Material material, Matrix4x4 place, MaterialPropertyBlock tint) =>
            Graphics.RenderMesh(new RenderParams(material) { matProps = tint, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, mesh, 0, place);
    }
}
