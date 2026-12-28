using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What the commander feels when he is hurt: a red edge where the blow came from, a jolt, and darkness closing in when he is nearly dead. Commander adds it.
    public sealed class Wounds : MonoBehaviour
    {
        const float FlashTime = 0.75f, Weak = 0.42f; // below this share of his health the edges darken

        Life life;
        Transform eye;
        Canvas canvas;
        WoundEdge edge;
        float flash, dark, cried;

        public float Flash => flash;
        public float Dark => dark;

        void Awake()
        {
            life = GetComponent<Life>();
            var camera = GetComponentInChildren<Camera>();
            eye = camera != null ? camera.transform : transform;
            canvas = new GameObject("Wounds").AddComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5; // below everything written on the screen
            edge = new GameObject("Edge").AddComponent<WoundEdge>();
            edge.transform.SetParent(canvas.transform, false);
            edge.raycastTarget = false;
            var area = edge.rectTransform;
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            area.offsetMin = area.offsetMax = Vector2.zero;
            canvas.enabled = false;
        }

        void OnEnable() => Life.Hurt += OnHurt;
        void OnDisable() => Life.Hurt -= OnHurt;

        void OnHurt(Life who, float damage, Vector3 from)
        {
            if (who != life || life == null) return;
            Vector3 way = eye.InverseTransformDirection(from - eye.position);
            way.y = 0;
            way = way.sqrMagnitude > 0.001f ? way.normalized : Vector3.forward;
            float hard = Mathf.Clamp01(damage / 40);
            flash = Mathf.Max(flash, 0.45f + 0.55f * hard);
            edge.Side = Mathf.Atan2(way.x, way.z); // ahead is the upper edge, behind the lower one
            if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(-way.z, -way.x * 0.8f, way.x) * (1.5f + 3.5f * hard));
            if (Sword.Instance != null) Sword.Instance.Jar(new Vector3(-way.z * 0.7f + 0.4f, -way.x, way.x * 0.6f) * (5 + 9 * hard));
            if (damage > 5 && way.z > -0.3f) edge.Claw(way.x, 0.5f + 0.5f * hard);
            if (Time.time - cried < 0.35f) return;
            cried = Time.time;
            Sounds.Play(Noise.CommanderHurt, 0.6f + 0.4f * hard);
        }

        void Update()
        {
            if (life == null) return;
            flash = Mathf.MoveTowards(flash, 0, Time.deltaTime / FlashTime);
            float wish = life.Standing ? Mathf.Sqrt(Mathf.InverseLerp(Weak, 0.05f, life.Share)) : 1;
            dark = Mathf.MoveTowards(dark, wish, Time.deltaTime * 0.8f);
            bool shows = flash > 0.005f || dark > 0.005f || edge.Clawed;
            if (canvas.enabled != shows) canvas.enabled = shows;
            if (shows) edge.Show(flash * flash * (3 - 2 * flash), dark * (0.88f + 0.12f * Mathf.Sin(Time.time * 6)));
        }
    }

    /// A frame of soft colour around the picture. Its middle is empty, so it costs little.
    [RequireComponent(typeof(CanvasRenderer))]
    sealed class WoundEdge : Graphic
    {
        const int Parts = 40;
        static readonly Color blood = new Color(0.36f, 0.012f, 0.008f), night = new Color(0.045f, 0.002f, 0.004f);

        public float Side;
        float flash, dark, clawAt = -9, clawTilt, clawHard;
        Vector2 clawMiddle;

        const float ClawTime = 0.75f;
        internal bool Clawed => Time.time < clawAt + ClawTime;

        /// Three torn strokes across the view, from the side the blow came from.
        public void Claw(float from, float hard)
        {
            if (Clawed && Time.time < clawAt + 0.25f) return;
            clawAt = Time.time;
            clawHard = hard;
            clawTilt = (from >= 0 ? 1 : -1) * Random.Range(24f, 52f);
            clawMiddle = new Vector2(Mathf.Clamp(from, -1, 1) * 0.42f + Random.Range(-0.12f, 0.12f), Random.Range(-0.1f, 0.32f));
        }

        /// Runs across within a tenth of a second, then fades.
        void Claws(VertexHelper mesh, Vector2 half, Vector2 middle)
        {
            const int Steps = 9;
            float age = Time.time - clawAt, run = Mathf.Clamp01(age / 0.09f), fade = 1 - Mathf.Clamp01((age - 0.12f) / (ClawTime - 0.12f)), tilt = clawTilt * Mathf.Deg2Rad;
            fade *= fade;
            Vector2 way = new Vector2(-Mathf.Sin(tilt), -Mathf.Cos(tilt)), across = new Vector2(-way.y, way.x), centre = middle + Vector2.Scale(clawMiddle, half);
            for (int c = 0; c < 3; c++)
            {
                float wide = half.y * (c == 1 ? 0.022f : 0.015f) * (0.7f + 0.5f * clawHard), length = half.y * (c == 1 ? 0.95f : 0.72f) * (0.7f + 0.4f * clawHard);
                Vector2 at = centre + across * ((c - 1) * half.y * 0.15f) - way * (length * 0.5f + (c - 1) * half.y * 0.05f);
                for (int i = 0; i <= Steps; i++)
                {
                    float k = i / (float)Steps * run, body = Mathf.Sin(Mathf.Clamp01(k * 0.96f + 0.03f) * Mathf.PI) * (0.8f + 0.2f * Mathf.Sin(i * 2.6f + c * 2)), bend = Mathf.Sin(k * Mathf.PI) * half.y * 0.045f;
                    Vector2 spot = at + way * (length * k) + across * bend;
                    var tint = Color.Lerp(blood, new Color(0.62f, 0.05f, 0.03f), 0.35f);
                    tint.a = 0.82f * fade * Mathf.Clamp01(body * 2);
                    var clear = tint;
                    clear.a = 0;
                    mesh.AddVert(spot - across * (wide * body), clear, Vector2.zero);
                    mesh.AddVert(spot, tint, Vector2.zero);
                    mesh.AddVert(spot + across * (wide * body), clear, Vector2.zero);
                    if (i == 0) continue;
                    int v = mesh.currentVertCount - 6;
                    for (int band = 0; band < 2; band++, v++) { mesh.AddTriangle(v, v + 1, v + 3); mesh.AddTriangle(v + 3, v + 1, v + 4); }
                }
            }
        }

        public void Show(float flash, float dark)
        {
            if (!Clawed && Mathf.Abs(flash - this.flash) + Mathf.Abs(dark - this.dark) < 0.004f) return;
            this.flash = flash;
            this.dark = dark;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var area = GetPixelAdjustedRect();
            Vector2 half = area.size * 0.5f, middle = area.center;
            if (Clawed) Claws(mesh, half, middle);
            for (int i = 0; i <= Parts; i++)
            {
                float angle = i * Mathf.PI * 2 / Parts, sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
                float toward = Mathf.Max(0, Mathf.Cos(angle - Side));
                float red = flash * (0.18f + 0.82f * toward * toward), both = 1 - (1 - red * 0.85f) * (1 - dark * 0.92f);
                var tint = Color.Lerp(night, blood, both > 0.001f ? red / (red + dark * 0.8f + 0.0001f) : 0);
                float wide = 0.2f + Mathf.Max(0.22f * red, 0.4f * dark);
                // On the rim of the picture, then inwards on an oval.
                float rim = 1 / Mathf.Max(Mathf.Abs(sin), Mathf.Abs(cos));
                var way = new Vector2(sin * half.x, cos * half.y);
                Add(way * rim, both);
                Add(way * Mathf.Lerp(rim, 1, 0.6f) * (1 - wide * 0.55f), both * Mathf.Lerp(0.36f, 0.7f, dark));
                Add(way * Mathf.Lerp(rim, 1, 0.9f) * (1 - wide * 1.25f), 0);
                if (i == 0) continue;
                int v = mesh.currentVertCount - 6;
                for (int band = 0; band < 2; band++, v++)
                {
                    mesh.AddTriangle(v, v + 1, v + 3);
                    mesh.AddTriangle(v + 3, v + 1, v + 4);
                }
                void Add(Vector2 at, float alpha) { tint.a = alpha; mesh.AddVert(middle + at, tint, Vector2.zero); }
            }
        }
    }
}
