using UnityEngine;
using UnityEngine.Rendering;

/// Fog that is never the same twice. Some places are always thicker or clearer than others, banks of fog travel through the forest with the wind,
/// and now and then a surge swallows everything, or the air clears for a moment.
/// It also pulls in the camera's far plane, so nothing hidden by fog is drawn.
/// The Scene view gets the same fog near the ground, and a clear view from high up, so the world can still be edited.
[ExecuteAlways]
public class FogWeather : MonoBehaviour
{
    /// Times the normal density: one sees about 65 m at the clearest and 9 m at the thickest.
    const float DefaultDistance = 400, Clearest = 0.57f, Thickest = 4.1f;
    /// Waterfalls and lamp glows shine through a little further than everything else.
    const float GlowMargin = 25;
    /// Size of the travelling banks in metres, and of the wisps at their edges.
    const float BankSize = 82, WispSize = 31, GustSpeed = 5.5f;

    [Tooltip("x, z, radius, density multiplier (below 1 = clearer, above 1 = thicker)")]
    [SerializeField] Vector4[] zones = new Vector4[0];
    [SerializeField] float density = 0.0085f;
    [SerializeField] Color colour = new Color(0.02f, 0.03f, 0.052f);
    [Tooltip("Seconds between surges of thick fog or clear air, shortest and longest")]
    [SerializeField] Vector2 calm = new Vector2(70, 210);
    [Tooltip("Seconds a surge lasts, shortest and longest")]
    [SerializeField] Vector2 bank = new Vector2(22, 55);

    /// How far anything can be seen through the fog right now, in metres.
    public static float VisibleDistance { get; private set; } = DefaultDistance;
    /// The wind in metres per second (x, z), and how far it has carried the fog since the start.
    public static Vector2 Wind { get; private set; } = new Vector2(1, 0.6f);
    public static Vector2 Drift { get; private set; }
    /// 0 = a quiet night, 1 = the strongest gust. Set by NightMoods, together with the steady breeze.
    public static float Gust { get; set; }
    public static float Breeze { get; set; } = 1.3f;
    /// 0 on the ground; 1 on the watchtower, above the thickest of it, where one sees out over the land; more with a spyglass or a beacon. Set by Tower.
    public static float Lookout { get => Mathf.Max(lookout, ProtectTheKing.CastleGlow.High * 0.8f); set => lookout = value; }
    static float lookout;
    /// The mood of the night: the colour of the fog (black = the usual one), and how thick it is.
    public static Color MoodColour { get; set; }
    public static float MoodThickness { get; set; } = 1;

    /// Exp2 fog hides 98.5% where distance * density = 2.05.
    public static float DistanceAt(float fogDensity) => Mathf.Clamp(2.05f / Mathf.Max(fogDensity, 0.0001f), 8, 420);

    /// How much of a travelling fog bank is over a place, from 0 to 1. The mist patches use the same one, so banks can be seen coming.
    public static float Bank(float x, float z)
    {
        x += 5000 - Drift.x;
        z += 5000 - Drift.y;
        float n = Mathf.PerlinNoise(x / BankSize, z / BankSize) * 0.7f + Mathf.PerlinNoise(x / WispSize + 40, z / WispSize) * 0.3f;
        return Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.36f, 0.66f, n));
    }

    // ---- The fog above

    /// How high the fog reaches, in metres, for the sky shader (see Ceiling.hlsl).
    const float High = 145, HighInClear = 46, LampShare = 0.0085f;
    static readonly int Haze = Shader.PropertyToID("_PtkHaze"), DriftId = Shader.PropertyToID("_PtkDrift"), Glow = Shader.PropertyToID("_PtkGlow"), GlowX = Shader.PropertyToID("_PtkGlowX"), GlowZ = Shader.PropertyToID("_PtkGlowZ");
    static Texture2D haze;

    readonly Color[] around = new Color[4]; // the light of the lamps to the right, left, ahead and behind, in the axes of the world
    readonly Color[] lit = new Color[4];
    float nextLamps;

    /// Soft clouds that repeat without a seam, painted once.
    static Texture2D PaintHaze()
    {
        const int size = 128;
        var values = new float[size * size];
        float low = float.MaxValue, high = float.MinValue;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float sum = 0, strong = 0.5f;
                for (int cells = 4, i = 0; i < 5; i++, cells *= 2, strong *= 0.52f)
                {
                    float n = Wrapped(x * cells / (float)size, y * cells / (float)size, cells, i * 131);
                    sum += strong * (i == 1 || i == 2 ? 1 - Mathf.Abs(n * 2 - 1) : n); // the middle sizes are torn, like veils
                }
                values[y * size + x] = sum;
                low = Mathf.Min(low, sum);
                high = Mathf.Max(high, sum);
            }
        var pixels = new Color32[values.Length];
        for (int i = 0; i < pixels.Length; i++) { byte v = (byte)(255 * Mathf.InverseLerp(low, high, values[i])); pixels[i] = new Color32(v, v, v, v); }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "Haze", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.HideAndDontSave };
        texture.SetPixels32(pixels);
        texture.Apply(true, true);
        return texture;
    }

    static float Wrapped(float x, float y, int cells, int seed)
    {
        int i = (int)x, k = (int)y;
        float u = x - i, v = y - k;
        u = u * u * u * (u * (u * 6 - 15) + 10); v = v * v * v * (v * (v * 6 - 15) + 10);
        float At(int a, int b)
        {
            uint h = (uint)(a % cells * 374761393 + b % cells * 668265263 + seed * 974711);
            h = (h ^ h >> 13) * 1274126177;
            return ((h ^ h >> 16) & 0xFFFF) / 65535f;
        }
        return Mathf.Lerp(Mathf.Lerp(At(i, k), At(i + 1, k), u), Mathf.Lerp(At(i, k + 1), At(i + 1, k + 1), u), v);
    }

    void Overhead(Vector3 eye, float now, float dt)
    {
        // Now and then the ceiling grows thin for a while.
        float thin = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 0.78f, Mathf.PerlinNoise(now * 0.031f, seed + 55)));
        // Where the air is clear the fog reaches less high as well, so that moon and stars show through torn veils.
        float high = Mathf.Lerp(HighInClear, High, Mathf.InverseLerp(Clearest, 1.15f, current));
        Shader.SetGlobalVector(DriftId, new Vector4(Drift.x, Drift.y, high * (1 - 0.4f * thin), 0));
        if (now >= nextLamps && NightLights.Instance != null)
        {
            nextLamps = now + 0.17f;
            for (int i = 0; i < 4; i++)
            {
                lit[i] = Color.black;
                NightLights.Instance.Warm(eye + new Vector3(i == 0 ? 7 : i == 1 ? -7 : 0, 4.5f, i == 2 ? 7 : i == 3 ? -7 : 0), 8, ref lit[i]);
            }
        }
        for (int i = 0; i < 4; i++) around[i] = Color.Lerp(around[i], lit[i], 1 - Mathf.Exp(-3 * dt));
        Shader.SetGlobalVector(Glow, (around[0] + around[1] + around[2] + around[3]) * (LampShare / 4));
        Shader.SetGlobalVector(GlowX, (around[0] - around[1]) * (LampShare / 2));
        Shader.SetGlobalVector(GlowZ, (around[2] - around[3]) * (LampShare / 2));
    }

    System.Random random;
    Camera view;
    float seed, current, change, surgeStart, surgeLength, surge, farBefore;

    public void Assign(Vector4[] zones, float baseDensity, Color colour)
    {
        this.zones = zones;
        density = baseDensity;
        this.colour = colour;
    }

    void OnEnable()
    {
        if (haze == null) haze = PaintHaze();
        Shader.SetGlobalTexture(Haze, haze);
        Shader.SetGlobalVector(DriftId, new Vector4(0, 0, High, 0));
        RenderPipelineManager.beginCameraRendering += BeforeSceneView;
        RenderPipelineManager.endCameraRendering += AfterSceneView;
        if (!Application.isPlaying) return;
        random = new System.Random(System.Environment.TickCount);
        seed = Between(0, 1000);
        Drift = new Vector2(Between(0, 3000), Between(0, 3000)); // other banks in every game
        Gust = 0;
        Breeze = 1.3f;
        MoodColour = default;
        MoodThickness = 1;
        Lookout = 0;
        current = 0;
        PlanSurge();
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeforeSceneView;
        RenderPipelineManager.endCameraRendering -= AfterSceneView;
        if (!Application.isPlaying) return;
        VisibleDistance = DefaultDistance;
        Drift = Vector2.zero;
        RenderSettings.fogDensity = density;
        RenderSettings.fogColor = colour;
        if (view != null) view.farClipPlane = farBefore;
        view = null;
    }

    float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

    void PlanSurge()
    {
        surgeStart = Time.time + Between(calm.x, calm.y);
        surgeLength = Between(bank.x, bank.y);
        surge = random.NextDouble() < 0.35 ? -Between(0.3f, 0.5f) : Between(0.5f, 1.25f); // below 0: the air clears
    }

    void Update()
    {
        if (!Application.isPlaying || Time.deltaTime <= 0) return; // Editing or paused.
        if (view == null)
        {
            view = Camera.main;
            if (view == null) return;
            farBefore = view.farClipPlane;
        }

        float now = Time.time;
        float angle = (Mathf.PerlinNoise(seed, now * 0.006f) * 2 + seed) * Mathf.PI * 2; // veers slowly
        Wind = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (Breeze * (0.7f + 0.6f * Mathf.PerlinNoise(seed + 9, now * 0.05f)) + Gust * GustSpeed);
        Drift += Wind * Time.deltaTime;

        float target = Multiplier(view.transform.position);
        if (now > surgeStart + surgeLength) PlanSurge();
        else if (now > surgeStart)
        {
            // Rolls in within the first third, hangs, and thins out again.
            float t = (now - surgeStart) / surgeLength;
            target *= 1 + surge * Mathf.SmoothStep(0, 1, t * 3) * Mathf.SmoothStep(0, 1, (1 - t) * 3);
        }
        target = ProtectTheKing.Brews.Through(InRealm(Mathf.Clamp(target, Clearest, Thickest), view.transform.position));
        current = current == 0 || ProtectTheKing.Realms.Jumped ? target : Mathf.Max(Clearest, Mathf.SmoothDamp(current, target, ref change, 3));

        float fog = density * current;
        if (Lookout > 0) fog = Mathf.Lerp(fog, density * Mathf.Lerp(0.36f, 0.25f, Lookout - 1) * (0.75f + 0.25f * Mathf.Min(current, 2)), Lookout);
        RenderSettings.fogDensity = fog;
        RenderSettings.fogColor = Shade(current);
        VisibleDistance = DistanceAt(fog);
        view.farClipPlane = VisibleDistance + GlowMargin;
        Overhead(view.transform.position, now, Time.deltaTime);
    }

    /// A realm has its own thickness of fog, which breathes only a little. Nowhere else does it get as thick as in the blind fog.
    static float InRealm(float usual, Vector3 eye)
    {
        var near = ProtectTheKing.Realms.Near;
        if (near.Count == 0) return usual;
        // By its logarithm: what one feels is how far one sees, and that would else shrink nearly at once.
        float own = Mathf.Log(Mathf.Lerp(0.93f, 1.12f, Bank(eye.x, eye.z)) * ProtectTheKing.Boons.Lifted * ProtectTheKing.Realms.Squall), old = Mathf.Log(usual), sum = old;
        foreach (var realm in near) sum += (Mathf.Log(realm.Thick) + own - old) * realm.Now * ProtectTheKing.Realms.Evened;
        return Mathf.Exp(sum);
    }

    /// Thick fog catches a little more moonlight.
    Color Shade(float multiplier) => (MoodColour.maxColorComponent > 0 ? MoodColour : colour) * Mathf.Lerp(0.92f, 1.12f, Mathf.InverseLerp(Clearest, 2, multiplier));

    float Multiplier(Vector3 eye) => PlaceMultiplier(eye) * Mathf.Lerp(0.7f, 1.75f, Bank(eye.x, eye.z)) * MoodThickness * ProtectTheKing.Woods.Thick * ProtectTheKing.Boons.Lifted * (1 - 0.5f * ProtectTheKing.CastleGlow.Now);

    /// For the editor's test pictures: the density at a place, as in the game.
    public float DensityFor(Vector3 eye, out Color shade)
    {
        float multiplier = Mathf.Clamp(Multiplier(eye), Clearest, Thickest);
        shade = Shade(multiplier);
        return density * multiplier;
    }

    float keptDensity;
    bool changed;

    void BeforeSceneView(ScriptableRenderContext context, Camera camera)
    {
        if (camera.cameraType != CameraType.SceneView) return;
        var eye = camera.transform.position;
        var terrain = Terrain.activeTerrain;
        float height = terrain != null ? eye.y - terrain.SampleHeight(eye) - terrain.transform.position.y : eye.y;
        keptDensity = RenderSettings.fogDensity;
        changed = true;
        RenderSettings.fogDensity = Mathf.Lerp(keptDensity, density * 0.02f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(8, 45, height)));
    }

    void AfterSceneView(ScriptableRenderContext context, Camera camera)
    {
        if (!changed || camera.cameraType != CameraType.SceneView) return;
        RenderSettings.fogDensity = keptDensity;
        changed = false;
    }

    float PlaceMultiplier(Vector3 eye)
    {
        float total = 0, offset = 0;
        foreach (var zone in zones)
        {
            float dx = eye.x - zone.x, dz = eye.z - zone.y;
            float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(zone.z * 0.55f, zone.z * 1.25f, Mathf.Sqrt(dx * dx + dz * dz)));
            total += weight;
            offset += weight * (zone.w - 1);
        }
        return 1 + offset / Mathf.Max(1, total);
    }
}
