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
        target = Mathf.Clamp(target, Clearest, Thickest);
        current = current == 0 ? target : Mathf.Clamp(Mathf.SmoothDamp(current, target, ref change, 3), Clearest, Thickest);

        float fog = density * current;
        RenderSettings.fogDensity = fog;
        RenderSettings.fogColor = Shade(current);
        VisibleDistance = DistanceAt(fog);
        view.farClipPlane = VisibleDistance + GlowMargin;
    }

    /// Thick fog catches more moonlight.
    Color Shade(float multiplier) => (MoodColour.maxColorComponent > 0 ? MoodColour : colour) * Mathf.Lerp(0.92f, 1.25f, Mathf.InverseLerp(Clearest, 2, multiplier));

    float Multiplier(Vector3 eye) => PlaceMultiplier(eye) * Mathf.Lerp(0.7f, 1.75f, Bank(eye.x, eye.z)) * MoodThickness;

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
