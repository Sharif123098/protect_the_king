using UnityEngine;
using UnityEngine.Rendering;

/// Fog that is never the same twice: thicker or clearer from place to place, with thick banks rolling through at random times.
/// It also pulls in the camera's far plane, so nothing hidden by fog is drawn.
/// The Scene view gets the same fog near the ground, and a clear view from high up, so the world can still be edited.
[ExecuteAlways]
public class FogWeather : MonoBehaviour
{
    const float DefaultDistance = 400, Clearest = 0.6f, Thickest = 2.1f;
    /// Waterfalls and lamp glows shine through a little further than everything else.
    const float GlowMargin = 25;

    [Tooltip("x, z, radius, density multiplier (below 1 = clearer, above 1 = thicker)")]
    [SerializeField] Vector4[] zones = new Vector4[0];
    [SerializeField] float density = 0.0085f;
    [SerializeField] Color colour = new Color(0.02f, 0.03f, 0.052f);
    [Tooltip("Seconds between banks of thick fog, shortest and longest")]
    [SerializeField] Vector2 calm = new Vector2(35, 150);
    [Tooltip("Seconds a bank lasts, shortest and longest")]
    [SerializeField] Vector2 bank = new Vector2(20, 60);

    /// How far anything can be seen through the fog right now, in metres.
    public static float VisibleDistance { get; private set; } = DefaultDistance;

    /// Exp2 fog hides 98.5% where distance * density = 2.05.
    public static float DistanceAt(float fogDensity) => Mathf.Clamp(2.05f / Mathf.Max(fogDensity, 0.0001f), 15, 420);

    System.Random random;
    Camera view;
    float seed, current, change, bankStart, bankLength, bankStrength, farBefore;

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
        current = 0;
        PlanBank();
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= BeforeSceneView;
        RenderPipelineManager.endCameraRendering -= AfterSceneView;
        if (!Application.isPlaying) return;
        VisibleDistance = DefaultDistance;
        RenderSettings.fogDensity = density;
        RenderSettings.fogColor = colour;
        if (view != null) view.farClipPlane = farBefore;
        view = null;
    }

    float Between(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());

    void PlanBank()
    {
        bankStart = Time.time + Between(calm.x, calm.y);
        bankLength = Between(bank.x, bank.y);
        bankStrength = Between(0.3f, 0.9f);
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
        float target = PlaceMultiplier(view.transform.position) * Mathf.Lerp(0.85f, 1.25f, Mathf.PerlinNoise(seed, now * 0.021f));
        if (now > bankStart + bankLength) PlanBank();
        else if (now > bankStart)
        {
            // Rolls in within the first third, hangs, and thins out again.
            float t = (now - bankStart) / bankLength;
            target += bankStrength * Mathf.SmoothStep(0, 1, t * 3) * Mathf.SmoothStep(0, 1, (1 - t) * 3);
        }
        target = Mathf.Clamp(target, Clearest, Thickest);
        current = current == 0 ? target : Mathf.Clamp(Mathf.SmoothDamp(current, target, ref change, 3.5f), Clearest, Thickest);

        float fog = density * current;
        RenderSettings.fogDensity = fog;
        RenderSettings.fogColor = colour * Mathf.Lerp(0.92f, 1.25f, Mathf.InverseLerp(Clearest, Thickest, current)); // Thick fog catches more moonlight.
        VisibleDistance = DistanceAt(fog);
        view.farClipPlane = VisibleDistance + GlowMargin;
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
