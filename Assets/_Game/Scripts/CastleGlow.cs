using UnityEngine;

namespace ProtectTheKing
{
    /// Within the walls it is never black: many fires and windows throw their light back from stone and fog. Costs one look at the outline a few times a second, and no lamp.
    /// NightMoods and FogWeather ask for it; on the road it is 0.
    public sealed class CastleGlow : MonoBehaviour
    {
        [SerializeField] Vector2[] outline = new Vector2[0]; // of the castle, seen from above

        /// The line of the outer wall, for the plan of the castle.
        internal static Vector2[] Outline { get; private set; } = new Vector2[0];
        void Awake() => Outline = outline;

        /// 0 outside, 1 well within.
        public static float Now { get; private set; }
        /// How much he stands on the roofs of the wall, under the open sky: the moon lies on the land, and he sees far.
        public static float High { get; private set; }
        static float paintedHigh;
        static readonly Color moonlit = new Color(0.6f, 0.72f, 1.02f);
        /// Up there the mist on the land shimmers.
        internal static Color Haze => new Color(0.07f, 0.1f, 0.165f, 0) * High;

        static readonly Color above = new Color(0.62f, 0.61f, 0.7f), beside = new Color(0.36f, 0.33f, 0.31f), below = new Color(0.2f, 0.185f, 0.165f);

        /// The light has to be painted anew.
        internal static bool Changed => Mathf.Abs(High - paintedHigh) > 0.03f || Mathf.Abs(Now - painted) > 0.012f || Now != painted && (Now == 0 || Now == 1);
        static float painted;

        Transform eye;
        float looksAt, to, high;

        public void Assign(Vector2[] points) => outline = points;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => Now = painted = High = paintedHigh = 0;
        void OnDestroy() => Now = High = 0;

        void Update()
        {
            if (Time.time >= looksAt)
            {
                looksAt = Time.time + 0.25f;
                if (eye == null && Camera.main != null) eye = Camera.main.transform;
                if (eye != null) to = Mathf.InverseLerp(17, -5, Off(new Vector2(eye.position.x, eye.position.z))) * (CastleLife.Raided ? 0.55f : 1);
                var land = Terrain.activeTerrain;
                high = eye != null && to > 0 && land != null && eye.position.y - land.SampleHeight(eye.position) - land.transform.position.y > 9.5f && !Physics.Raycast(eye.position, Vector3.up, 7, ~4, QueryTriggerInteraction.Ignore) ? 1 : 0;
            }
            High = Mathf.MoveTowards(High, high, Time.deltaTime * 0.4f);
            Now = Mathf.MoveTowards(Now, to, Time.deltaTime * (to > Now ? 0.5f : 0.15f)); // out of the gate the eye gets used to the dark slowly
        }

        /// Metres to the walls, below 0 inside.
        float Off(Vector2 p)
        {
            float least = 9999;
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j], way = b - a, to_ = p - a;
                least = Mathf.Min(least, (to_ - way * Mathf.Clamp01(Vector2.Dot(to_, way) / way.sqrMagnitude)).sqrMagnitude);
                if (a.y > p.y != b.y > p.y && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return Mathf.Sqrt(least) * (inside ? -1 : 1);
        }

        /// The light from everywhere, in here.
        internal static void Warm(float dim)
        {
            painted = Now; paintedHigh = High;
            if (Now <= 0) return;
            RenderSettings.ambientSkyColor = RenderSettings.ambientSkyColor * (1 + 0.5f * Now) + above * (Now * dim) + moonlit * High;
            RenderSettings.ambientEquatorColor = RenderSettings.ambientEquatorColor * (1 + 0.5f * Now) + beside * (Now * dim) + moonlit * (0.8f * High);
            RenderSettings.ambientGroundColor = RenderSettings.ambientGroundColor * (1 + 0.5f * Now) + below * (Now * dim) + moonlit * (0.4f * High);
        }
    }
}
