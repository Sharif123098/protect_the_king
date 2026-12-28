using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// Everything that flies: arrows and bullets, with the flash and the smoke of the guns. Guards and the commander both shoot through it.
    public sealed class Volley : MonoBehaviour
    {
        const int MostArrows = 40, MostPuffs = 24, MostStreaks = 14;
        const float Fall = 9.8f, Sticks = 14, FlashTime = 0.09f, StreakTime = 0.07f, Farthest = 70;

        struct Arrow { public Vector3 at, speed; public float damage, until; public bool flies, mine, heavy; public Threat first; public Transform host; public Quaternion way; }
        struct Puff { public Vector3 at, drift; public float born, lasts, size; public Color colour; }
        struct Streak { public Vector3 from, to; public float born; }

        public static Volley Instance { get; private set; }

        [SerializeField] Material body, glow;
        [SerializeField] Mesh arrow, disc, line;
        /// A soft round spot, white in the middle.
        public Mesh Disc => disc;
        /// Painted things that need no light of their own: arrows, splinters.
        public Material Solid => body;
        public Material Shine => glow;

        readonly Arrow[] arrows = new Arrow[MostArrows];
        readonly Puff[] puffs = new Puff[MostPuffs];
        readonly Streak[] streaks = new Streak[MostStreaks];
        int nextArrow, nextPuff, nextStreak;
        MaterialPropertyBlock tint;
        Light flash;
        Transform eye;
        float flashed = -1;
        static readonly int colourId = Shader.PropertyToID("_Color");

        /// Makes the meshes; the builder saves them with those of the figures.
        public void Build(Material[] palette)
        {
            body = palette[0];
            glow = palette[1];
            var s = new Shape(true) { Group = 1 };
            s.At(new Vector3(0, 1, 0));
            DrawArrow(s);
            arrow = s.Finish("Arrow", null);
            var spots = arrow.vertices;
            for (int i = 0; i < spots.Length; i++) spots[i].y -= 1;
            arrow.vertices = spots;
            arrow.RecalculateBounds();
            disc = Soft("Soft Disc", 14);
            line = Soft("Soft Line", 4);
            foreach (var mesh in new[] { arrow, disc, line }) Figure.Meshes[mesh.name] = mesh;
        }

        /// Along z, its point 0.4 m before the middle.
        internal static void DrawArrow(Shape s)
        {
            s.Rod(new Vector3(0, 0, -0.4f), new Vector3(0, 0, 0.36f), 0.0055f, 0.0055f, Ink.Wood, 4);
            s.Rod(new Vector3(0, 0, 0.34f), new Vector3(0, 0, 0.44f), 0.015f, 0.001f, Ink.Iron, 4);
            for (int i = 0; i < 3; i++) s.Box(Quaternion.Euler(0, 0, i * 120) * new Vector3(0, 0.017f, 0) + new Vector3(0, 0, -0.33f), new Vector3(0.003f, 0.032f, 0.13f), i == 0 ? Ink.Crimson : Ink.Pale, Quaternion.Euler(0, 0, i * 120));
        }

        /// White in the middle, clear at the edge. Four sides: a strip along y that fades to its rims.
        static Mesh Soft(string name, int sides)
        {
            var mesh = new Mesh { name = name };
            if (sides == 4)
            {
                mesh.vertices = new[] { new Vector3(-0.5f, 0, 0), new Vector3(0, 0, 0), new Vector3(0.5f, 0, 0), new Vector3(-0.5f, 1, 0), new Vector3(0, 1, 0), new Vector3(0.5f, 1, 0) };
                Color no = new Color(1, 1, 1, 0), dim = new Color(1, 1, 1, 0.15f);
                mesh.colors = new[] { no, dim, no, no, Color.white, no };
                mesh.triangles = new[] { 0, 3, 1, 1, 3, 4, 1, 4, 2, 2, 4, 5 };
            }
            else
            {
                var spots = new Vector3[sides * 2 + 1];
                var colours = new Color[spots.Length];
                var tris = new int[sides * 9];
                colours[0] = Color.white;
                for (int i = 0; i < sides; i++)
                {
                    float a = i * Mathf.PI * 2 / sides;
                    var way = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                    spots[1 + i] = way * 0.5f; colours[1 + i] = new Color(1, 1, 1, 0.45f);
                    spots[1 + sides + i] = way; colours[1 + sides + i] = new Color(1, 1, 1, 0);
                    int j = (i + 1) % sides, t = i * 9;
                    tris[t] = 0; tris[t + 1] = 1 + i; tris[t + 2] = 1 + j;
                    tris[t + 3] = 1 + i; tris[t + 4] = 1 + sides + i; tris[t + 5] = 1 + j;
                    tris[t + 6] = 1 + j; tris[t + 7] = 1 + sides + i; tris[t + 8] = 1 + sides + j;
                }
                mesh.vertices = spots;
                mesh.colors = colours;
                mesh.triangles = tris;
            }
            mesh.RecalculateBounds();
            return mesh;
        }

        void Awake()
        {
            Instance = this;
            tint = new MaterialPropertyBlock();
            flash = new GameObject("Muzzle Flash").AddComponent<Light>();
            flash.transform.SetParent(transform, false);
            flash.type = LightType.Point;
            flash.shadows = LightShadows.None;
            flash.color = new Color(1, 0.72f, 0.38f);
            flash.range = 16;
            flash.enabled = false;
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        // ---- Shooting

        /// An arrow on its way. mine: the commander's own, so its hit is heard clearly.
        public void Shoot(Vector3 from, Vector3 speed, float damage, bool mine = false, bool heavy = false)
        {
            arrows[nextArrow] = new Arrow { at = from, speed = speed, damage = damage, until = Time.time + 4, flies = true, mine = mine, heavy = heavy, way = Quaternion.LookRotation(speed) };
            nextArrow = (nextArrow + 1) % MostArrows;
            Sounds.Play(Noise.BowShot, from, mine ? 1 : 0.7f);
        }

        /// The heavy bolt of a crossbow: whoever it strikes reels, and it goes on through the first one.
        public void Bolt(Vector3 from, Vector3 speed, float damage)
        {
            Shoot(from, speed, damage, false, true);
        }

        /// The speed an arrow needs to come down on a place.
        public static Vector3 Aim(Vector3 from, Vector3 to, float pace)
        {
            Vector3 way = to - from;
            float time = way.magnitude / pace;
            return way / Mathf.Max(0.01f, time) + Vector3.up * (0.5f * Fall * time);
        }

        /// Whom the last ball struck, or null.
        internal Threat Met { get; private set; }

        /// A gun goes off: the ball is there at once. Returns true when it struck an enemy.
        /// more: another ball of the same shot, without flash and noise of its own.
        public bool Fire(Vector3 muzzle, Vector3 way, float damage, bool mine = false, bool more = false)
        {
            way.Normalize();
            float far = Farthest;
            Vector3 normal = -way;
            bool wall = Physics.Raycast(muzzle, way, out var hit, Farthest, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (wall) { far = hit.distance; normal = hit.normal; }
            var struck = Struck(muzzle, way * far, out float part, mine ? 0.09f : 0.12f, mine);
            Met = struck;
            Vector3 end = muzzle + way * (far * part);
            streaks[nextStreak] = new Streak { from = muzzle + way * 0.6f, to = end, born = Time.time };
            nextStreak = (nextStreak + 1) % MostStreaks;
            if (more) { if (struck != null) struck.TakeHit(damage, end, way, Weapon.Gun, mine); return struck != null; }
            flash.transform.position = muzzle + way * 0.35f + Vector3.up * 0.1f;
            flashed = Time.time;
            Blow(muzzle + way * 0.15f, Vector3.zero, FlashTime, 0.34f, new Color(1, 0.8f, 0.45f, 0.95f));
            // The commander's own smoke drifts aside, so that he sees what his shot has done.
            Vector3 aside = mine ? Vector3.Cross(Vector3.up, way).normalized * 0.9f + Vector3.up * 0.5f : Vector3.zero;
            for (int i = 0; i < 4; i++) Blow(muzzle + way * (0.2f + i * 0.22f) + aside * (0.12f + 0.08f * i), way * (1.7f - i * 0.3f) + aside + Random.insideUnitSphere * 0.4f + Vector3.up * 0.25f, Random.Range(1.3f, 2.4f) * (mine ? 0.6f : 1), (0.26f + i * 0.06f) * (mine ? 0.55f : 1), new Color(0.42f, 0.42f, 0.46f, mine ? 0.15f : 0.2f));
            Sounds.Play(Noise.GunShot, muzzle, mine ? 1.5f : 2.4f);
            if (struck == null)
            {
                if (wall) { Blow(end + normal * 0.05f, normal * 0.8f, 0.6f, 0.16f, new Color(0.4f, 0.33f, 0.26f, 0.35f)); Sounds.Play(Noise.WoodHit, end, 0.4f); }
                return false;
            }
            if (struck.Body == null) Sounds.Play(Noise.WoodHit, end, 1); // a man of straw
            struck.TakeHit(damage, end, way, Weapon.Gun, mine);
            return true;
        }

        /// A soft puff that grows and thins out.
        public void Smoke(Vector3 at, Vector3 drift, float lasts, float size, Color colour) => Blow(at, drift, lasts, size, colour);

        void Blow(Vector3 at, Vector3 drift, float lasts, float size, Color colour)
        {
            puffs[nextPuff] = new Puff { at = at, drift = drift, born = Time.time, lasts = lasts, size = size, colour = colour };
            nextPuff = (nextPuff + 1) % MostPuffs;
        }

        /// The first enemy on a stretch. No physics: they are upright forms of a known girth.
        static Threat Struck(Vector3 from, Vector3 step, out float part, float wide, bool mine, Threat except = null)
        {
            Threat first = null;
            part = 1;
            float flat = step.x * step.x + step.z * step.z;
            foreach (var t in Threat.All)
            {
                if (!t.Strikeable(mine) || t == except) continue;
                Vector3 to = t.Position - from;
                float k = flat > 1e-6f ? Mathf.Clamp01((to.x * step.x + to.z * step.z) / flat) : 0;
                if (k >= part) continue;
                Vector3 off = from + step * k - t.Position;
                bool finely = mine && t.Body != null; // his own shots go by the body as it stands or lies there
                float reach = t.Girth + wide + (finely ? 1.3f : 0);
                if (off.x * off.x + off.z * off.z > reach * reach || off.y < -0.3f || off.y > (finely ? 3.6f : t.Height > 0 ? t.Height : 1.5f + t.Girth * 1.8f)) continue;
                if (finely && (!t.Body.Meets(from, step, wide, out k) || k >= part)) continue;
                part = k;
                first = t;
            }
            return first;
        }

        /// Takes the arrows out of a body that is used again.
        public void Drop(Transform body)
        {
            for (int i = 0; i < MostArrows; i++) if (arrows[i].host != null && arrows[i].host.IsChildOf(body)) arrows[i] = default;
        }

        /// Is a friend in the way of a shot?
        public static bool Clear(Vector3 from, Vector3 to, Guard self)
        {
            Vector3 way = Walker.Flat(to - from);
            float far = way.magnitude;
            if (far < 0.5f) return true;
            way /= far;
            foreach (var g in Guard.All) if (g != self && Crosses(g.Position)) return false;
            return !(King.Instance != null && Crosses(King.Instance.Position)) && !(Commander.Instance != null && Crosses(Commander.Instance.transform.position));

            bool Crosses(Vector3 friend)
            {
                Vector3 off = Walker.Flat(friend - from);
                float along = Vector3.Dot(off, way);
                return along > 0.4f && along < far - 0.3f && (off - way * along).sqrMagnitude < 0.3f;
            }
        }

        // ---- Every frame

        void LateUpdate()
        {
            float now = Time.time, dt = Time.deltaTime;
            for (int i = 0; i < MostArrows; i++)
            {
                ref var a = ref arrows[i];
                if (a.until <= now) continue;
                if (a.flies && dt > 0) Fly(ref a, dt, now);
                Vector3 at = a.at;
                var way = a.way;
                if (a.host != null) { if (!a.host.gameObject.activeInHierarchy) { a.until = 0; continue; } at = a.host.TransformPoint(a.at); way = a.host.rotation * a.way; }
                Draw(arrow, body, Matrix4x4.TRS(at, way, a.heavy ? new Vector3(1.9f, 1.9f, 0.75f) : Vector3.one), null);
            }

            float lit = now - flashed;
            bool on = flashed > 0 && lit < FlashTime;
            if (flash.enabled != on) flash.enabled = on;
            if (on) flash.intensity = 26 * (1 - lit / FlashTime);

            if (eye == null) { if (Camera.main == null) return; eye = Camera.main.transform; }
            foreach (var p in puffs)
            {
                float t = (now - p.born) / Mathf.Max(0.01f, p.lasts);
                if (p.lasts <= 0 || t >= 1) continue;
                var colour = p.colour;
                colour.a *= (1 - t) * (1 - t);
                tint.SetColor(colourId, colour);
                Draw(disc, glow, Matrix4x4.TRS(p.at + p.drift * (p.lasts * (1 - Mathf.Exp(-2 * t)) * 0.5f), eye.rotation, Vector3.one * (p.size * (1 + 2.4f * Mathf.Sqrt(t)))), tint);
            }
            foreach (var s in streaks)
            {
                float t = (now - s.born) / StreakTime;
                if (s.born <= 0 || t >= 1) continue;
                Vector3 way = s.to - s.from, side = Vector3.Cross(way, eye.position - s.from).normalized;
                if (side.sqrMagnitude < 0.5f) continue;
                var place = Matrix4x4.TRS(s.from, Quaternion.LookRotation(Vector3.Cross(side, way), way), new Vector3(0.035f, way.magnitude, 1));
                tint.SetColor(colourId, new Color(1, 0.85f, 0.6f, 0.55f * (1 - t)));
                Draw(line, glow, place, tint);
            }
        }

        void Fly(ref Arrow a, float dt, float now)
        {
            Vector3 step = a.speed * dt;
            a.speed.y -= Fall * dt;
            float length = step.magnitude;
            bool wall = Physics.Raycast(a.at, step / length, out var hit, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            var struck = Struck(a.at, wall ? hit.point - a.at : step, out float part, a.mine ? 0.15f : 0.14f, a.mine, a.first);
            a.way = Quaternion.LookRotation(step);
            if (struck != null)
            {
                Vector3 place = a.at + step * part;
                if (a.heavy) Guard.Reels(struck, a.at - step, 0.85f);
                if (a.heavy && a.first == null)
                {
                    a.first = struck;
                    a.at += step;
                    a.speed *= 0.85f;
                    Sounds.Play(Noise.Slash, place, 0.7f);
                    struck.TakeHit(a.damage, place + step.normalized * 0.26f, step.normalized, Weapon.Bow, a.mine);
                    a.damage *= 0.7f;
                    return;
                }
                a.flies = false;
                a.until = now + 25;
                a.host = struck.transform;
                Vector3 goes = step.normalized;
                if (struck.Body != null)
                {
                    // It sits in the limb that it struck and moves with it.
                    struck.Body.PartAt(ref place, goes, true, out a.host);
                    place -= goes * Random.Range(0.2f, 0.32f);
                }
                a.at = a.host.InverseTransformPoint(place);
                a.way = Quaternion.Inverse(a.host.rotation) * a.way;
                Sounds.Play(Noise.ArrowHit, place, a.mine ? 1 : 0.7f);
                struck.TakeHit(a.damage, place + goes * 0.26f, goes, Weapon.Bow, a.mine);
            }
            else if (wall)
            {
                a.flies = false;
                a.until = now + Sticks;
                a.at = hit.point - step.normalized * 0.3f;
                Sounds.Play(Noise.ArrowHit, a.at, 0.6f);
            }
            else a.at += step;
        }

        static void Draw(Mesh mesh, Material material, Matrix4x4 place, MaterialPropertyBlock tint) =>
            Graphics.RenderMesh(new RenderParams(material) { matProps = tint, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, mesh, 0, place);
    }
}
