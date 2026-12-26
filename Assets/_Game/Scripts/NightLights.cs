using UnityEngine;
using UnityEngine.Rendering;

/// Keeps lamps cheap: only the ones near the camera are on, and those flicker gently.
/// Also draws the glow each lamp throws into the fog, which can be seen a little further than the lamp's own light.
[ExecuteAlways]
public class NightLights : MonoBehaviour
{
    const int MostGlows = 48;

    [SerializeField] Light[] lights = new Light[0];
    [SerializeField] float range = 55;
    [SerializeField] Material glow;
    [SerializeField] Mesh card;
    [SerializeField] float glowRange = 85, glowSize = 0.55f, glowStrength = 0.17f;
    [Tooltip("Makes all lamps stronger, in the game only")]
    [SerializeField] float boost = 1;

    struct Gust { public Vector3 place; public float reach, start, end; }
    static readonly System.Collections.Generic.List<Gust> gusts = new System.Collections.Generic.List<Gust>();

    /// Something passes that light cannot bear: lamps, torches and lanterns around a place die down for some seconds, then come back.
    public static void Snuff(Vector3 place, float reach, float seconds)
    {
        if (gusts.Count > 6) gusts.RemoveAt(0);
        gusts.Add(new Gust { place = place, reach = reach, start = Time.time, end = Time.time + seconds });
    }

    /// How much of a light at a place is left, from 0.04 to 1.
    public static float Left(Vector3 place)
    {
        float left = 1, now = Time.time;
        foreach (var g in gusts)
        {
            if (now > g.end || now < g.start) continue;
            float near = 1 - Mathf.InverseLerp(g.reach * 0.6f, g.reach, Vector3.Distance(place, g.place));
            float dark = Mathf.Min(Mathf.Clamp01((now - g.start) / 0.7f), Mathf.Clamp01((g.end - now) / 1.6f));
            float flutter = dark < 1 ? 0.35f * Mathf.PerlinNoise(now * 14, place.x) : 0;
            left = Mathf.Min(left, 1 - near * Mathf.Clamp01(dark - flutter) * 0.96f);
        }
        return left;
    }

    readonly Matrix4x4[] matrices = new Matrix4x4[MostGlows];
    float[] strength, reach;
    Vector3[] places;
    Transform view;
    int next;

    public void Assign(Light[] all, Material glowMaterial, Mesh glowCard)
    {
        lights = all;
        glow = glowMaterial;
        card = glowCard;
        Remember();
    }

    void Remember()
    {
        strength = new float[lights.Length];
        reach = new float[lights.Length];
        places = new Vector3[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            if (lights[i] == null) continue;
            strength[i] = lights[i].intensity * (Application.isPlaying ? boost : 1);
            reach[i] = lights[i].range;
            places[i] = lights[i].transform.position;
        }
    }

    void OnEnable()
    {
        Remember();
        RenderPipelineManager.beginCameraRendering += DrawGlows;
    }

    /// How strongly a carried light glows in the fog, and how wide.
    public static float GlowOf(Light light) => Mathf.Sqrt(light.intensity);

    void OnDisable() { RenderPipelineManager.beginCameraRendering -= DrawGlows; }

    void Start()
    {
        if (!Application.isPlaying) return;
        gusts.Clear();
        for (int i = 0; i < lights.Length; i++) Check(i);
    }

    void Update()
    {
        if (!Application.isPlaying) return;
        for (int i = 0; i < 12 && lights.Length > 0; i++) Check(next = (next + 1) % lights.Length);
        for (int i = 0; i < lights.Length; i++)
            if (lights[i] != null && lights[i].enabled) lights[i].intensity = strength[i] * Flicker(i) * Left(places[i]);
    }

    static float Flicker(int i) => 0.8f + 0.3f * Mathf.PerlinNoise(Time.time * 3, i * 7.3f);

    void Check(int i)
    {
        if (lights[i] == null) return;
        if (view == null)
        {
            if (Camera.main == null) return;
            view = Camera.main.transform;
        }
        lights[i].enabled = (places[i] - view.position).sqrMagnitude < range * range;
    }

    void DrawGlows(ScriptableRenderContext context, Camera camera)
    {
        if (glow == null || card == null || places == null || camera.cameraType == CameraType.Preview || camera.cameraType == CameraType.Reflection) return;
        var eye = camera.transform.position;
        int count = 0;
        for (int i = 0; i < places.Length && count < MostGlows; i++)
        {
            float away = (places[i] - eye).sqrMagnitude;
            if (away > glowRange * glowRange || strength[i] <= 0) continue;
            float edge = 1 - Mathf.InverseLerp(glowRange * 0.8f, glowRange, Mathf.Sqrt(away)); // No popping in.
            var m = Matrix4x4.identity;
            m.m00 = reach[i] * glowSize;
            m.m11 = Mathf.Max(0.0001f, Mathf.Sqrt(strength[i]) * glowStrength * edge * (Application.isPlaying ? Flicker(i) * Left(places[i]) : 1));
            m.m03 = places[i].x;
            m.m13 = places[i].y;
            m.m23 = places[i].z;
            matrices[count++] = m;
        }
        foreach (var carried in ProtectTheKing.CarriedLight.All)
        {
            if (count == MostGlows) break;
            var place = carried.Place;
            var m = Matrix4x4.identity;
            m.m00 = carried.Light.range * glowSize * 0.75f;
            m.m11 = Mathf.Max(0.0001f, GlowOf(carried.Light) * glowStrength * 0.75f * carried.Edge(eye, glowRange));
            m.m03 = place.x;
            m.m13 = place.y;
            m.m23 = place.z;
            matrices[count++] = m;
        }
        if (count == 0) return;
        var settings = new RenderParams(glow)
        {
            layer = gameObject.layer,
            camera = camera,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            worldBounds = new Bounds(eye, Vector3.one * glowRange * 2.5f)
        };
        Graphics.RenderMeshInstanced(settings, card, 0, matrices, count);
    }
}
