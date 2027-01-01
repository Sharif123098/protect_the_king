using UnityEngine;
using UnityEngine.Rendering;

/// Patches of ground fog that flow with the wind. Some rise again and again over water and in hollows, the others roam through the forest
/// and thicken where a fog bank travels, so that it can be seen rolling in. Only the nearest are drawn, all in one batch.
public class MistField : MonoBehaviour
{
    const int Shown = 26, Roamers = 58, Capacity = 96;
    const float Tile = 88; // m; the roaming patches live in a square of this size around the camera
    /// How dense a patch is, how much paler than the fog, and how much of the lamps' light it catches.
    const float Thick = 1.9f, Pale = 4, LampShare = 0.034f;
    const float Lift = 0.13f; // height of the centre, times the width

    [Tooltip("Fixed places: x, y, z of the centre, and width in metres")]
    [SerializeField] Vector4[] banks = new Vector4[0];
    [SerializeField] Material material;
    [SerializeField] Mesh quad;
    [SerializeField] float range = 70, secondsToFade = 3;

    /// How many of the patches are drawn, 0 to 1. A phone has trouble with many layers of fog, so it gets fewer, each a little thicker.
    public static float Share { get; set; } = 1;

    readonly Matrix4x4[] matrices = new Matrix4x4[Capacity];
    readonly int[] nearest = new int[Shown];
    readonly float[] distances = new float[Shown];
    readonly float[] hollows = new float[Roamers]; // how low the ground under each roaming patch lies
    float[] fades;
    Vector2[] shifts; // how far the wind has carried each fixed patch from its place
    bool[] wanted, wet;
    Camera view;
    Terrain ground;
    float nextSearch;
    int count, checking;

    public void Assign(Vector4[] banks, Material material, Mesh quad)
    {
        this.banks = banks;
        this.material = material;
        this.quad = quad;
        fades = null;
    }

    // ---- The fog among the treetops

    Material veil;
    static Mesh dome;

    /// A low dome over the camera: everything from a little above eye height up to straight overhead.
    static Mesh Dome()
    {
        const int sides = 12;
        var points = new Vector3[sides + 1];
        var tris = new int[sides * 3];
        points[0] = new Vector3(0, 2, 0);
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2 / sides;
            points[i + 1] = new Vector3(Mathf.Cos(a) * 3, 0.12f, Mathf.Sin(a) * 3);
            tris[i * 3] = 0; tris[i * 3 + 1] = i + 1; tris[i * 3 + 2] = (i + 1) % sides + 1;
        }
        return new Mesh { name = "Veil", vertices = points, triangles = tris, hideFlags = HideFlags.HideAndDontSave };
    }

    void Overhead(Vector3 eye, Camera only)
    {
        if (ProtectTheKing.Realms.Roof > 0.99f) return; // under a roof of rock there are no treetops
        if (veil == null)
        {
            var shader = Resources.Load<Shader>("Veil"); // there, so that a finished game has it too
            if (shader == null) return;
            veil = new Material(shader) { name = "Veil", hideFlags = HideFlags.HideAndDontSave };
        }
        if (dome == null) dome = Dome();
        var settings = new RenderParams(veil) { layer = gameObject.layer, camera = only, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(eye, Vector3.one * 8) };
        Graphics.RenderMesh(settings, dome, 0, Matrix4x4.identity);
    }

    // ---- Breath in the cold

    struct Breath { public Vector3 at, way; public float age, life, size, seed, pale, thick, rise; public Color light, falls; } // light: what shows of the lamps now, falls: what falls on it
    static readonly Breath[] breaths = new Breath[44];
    static int newest;
    static float lastBreath = -9;
    readonly Matrix4x4[] clouds = new Matrix4x4[44];
    Material breathing;

    /// A small cloud of breath. Call it only for people and animals near the camera.
    public static void Puff(Vector3 at, Vector3 way, float size) => Smoke(at, way, size, Random.Range(0.9f, 1.5f), 6.4f, 1.5f);

    /// The same from a valve: greater. pale: how much lighter than the fog, 6 is steam. thick: how little one sees through it.
    public static void Smoke(Vector3 at, Vector3 way, float size, float lasts, float pale, float thick) => Add(at, way, size, lasts, pale, thick, 0.05f, 0.077f);

    /// Smoke of wood from a chimney: dark as the night, it goes on rising, and only lamps that it passes brighten it.
    public static void Plume(Vector3 at, Vector3 way, float size, float lasts, float thick) => Add(at, way, size, lasts, 1.5f, thick, PlumeLit, 0.45f);

    const float PlumeLit = 0.016f; // how much of the lamps' light it catches

    static void Add(Vector3 at, Vector3 way, float size, float lasts, float pale, float thick, float catches, float rise)
    {
        newest = (newest + 1) % breaths.Length;
        var light = Color.black;
        if (NightLights.Instance != null) NightLights.Instance.Warm(at, 1, ref light);
        breaths[newest] = new Breath { at = at, way = way, life = lasts, pale = pale, thick = thick, size = size * Random.Range(0.8f, 1.25f), seed = Random.value, rise = rise, light = light * catches, falls = light * catches };
        lastBreath = Time.time;
    }

    /// Patches of ground fog are flat; breath and smoke are round. See Mist.shader: every corner lies in the middle, the first numbers are width and height.
    static Mesh lump;
    static Mesh Lump()
    {
        var mesh = new Mesh { name = "Breath", vertices = new Vector3[4], uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right }, triangles = new[] { 0, 1, 2, 0, 2, 3 }, hideFlags = HideFlags.HideAndDontSave };
        var card = new Vector4(1, 0.9f, 0, 1);
        mesh.SetUVs(1, new[] { card, card, card, card });
        return mesh;
    }

    void Breathe(Vector3 eye, float dt)
    {
        if (Time.time > lastBreath + 2) return;
        if (breathing == null)
        {
            breathing = new Material(material) { name = "Breath" };
            breathing.SetFloat("_Near", 0.35f);
            breathing.SetFloat("_Soft", 9);
            breathing.SetFloat("_Brighten", 0.4f); // smoke is darker than mist; what is pale says so itself
            if (lump == null) lump = Lump();
        }
        int n = 0;
        var wind = new Vector3(FogWeather.Wind.x, 0, FogWeather.Wind.y) * 0.22f;
        var lamps = NightLights.Instance;
        int turn = Time.frameCount % 12;
        for (int i = 0; i < breaths.Length; i++)
        {
            ref var b = ref breaths[i];
            if (b.life <= 0 || (b.age += dt) > b.life) { b.life = 0; continue; }
            float t = b.age / b.life;
            if (b.rise > 0.1f) // smoke drifts from lamp to lamp; a look at them every twelfth frame is enough
            {
                if (i % 12 == turn && lamps != null) { b.falls = Color.black; lamps.Warm(b.at, 1, ref b.falls); b.falls *= PlumeLit; }
                b.light = Color.Lerp(b.light, b.falls, 6 * dt);
            }
            wind.y = b.rise;
            b.way = Vector3.Lerp(b.way, wind, 1 - Mathf.Exp(-3.2f * dt));
            b.at += b.way * dt;
            var m = Matrix4x4.zero;
            m.m00 = b.size * (0.35f + 1.1f * Mathf.Sqrt(t));
            m.m10 = b.seed;
            m.m11 = b.thick * Mathf.Min(1, t * 7) * (1 - t) * (1 - t);
            var light = RenderSettings.fogColor.linear * b.pale + b.light;
            m.m02 = light.r; m.m12 = light.g; m.m22 = 1 + light.b;
            m.m03 = b.at.x; m.m13 = b.at.y; m.m23 = b.at.z; m.m33 = 1;
            clouds[n++] = m;
        }
        if (n == 0) return;
        Graphics.RenderMeshInstanced(new RenderParams(breathing) { layer = gameObject.layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(eye, Vector3.one * 60) }, lump, 0, clouds, n);
    }

    void OnEnable() { nextSearch = 0; }
    void OnDestroy() { if (breathing != null) Destroy(breathing); if (veil != null) Destroy(veil); }

    void LateUpdate()
    {
        if (view == null) view = Camera.main;
        if (view == null || !Ready()) return;
        var eye = view.transform.position;
        if (Time.time >= nextSearch)
        {
            FindNearest(eye);
            nextSearch = Time.time + 0.25f;
        }
        Collect(eye, Time.deltaTime, Time.time);
        Show(eye, null);
        Overhead(eye, view);
        Breathe(eye, Time.deltaTime);
    }

    /// For the editor's test pictures: the mist as it would hang around a camera.
    public void DrawFor(Camera camera, float time)
    {
        if (!Ready()) return;
        var eye = camera.transform.position;
        FindNearest(eye);
        for (int i = 0; i < Roamers; i++) hollows[i] = Hollow(Roam(i, eye, out _));
        Collect(eye, secondsToFade, time);
        Show(eye, camera);
        Overhead(eye, camera);
        Breathe(eye, 0);
    }

    bool Ready()
    {
        if (ground == null) ground = Terrain.activeTerrain;
        if (material == null || quad == null || ground == null) return false;
        if (fades != null && fades.Length == banks.Length) return true;
        fades = new float[banks.Length];
        shifts = new Vector2[banks.Length];
        wanted = new bool[banks.Length];
        wet = new bool[banks.Length];
        for (int i = 0; i < banks.Length; i++)
        {
            wet[i] = banks[i].y - banks[i].w * 0.18f > Ground(banks[i].x, banks[i].z) + 0.3f;
            // They start spread out over their way.
            float turn = i * 2.39996f;
            shifts[i] = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)) * (Travel(i) * (Own(i, 3) * 1.6f - 0.8f));
        }
        nextSearch = 0;
        return true;
    }

    float Ground(float x, float z) => ground.SampleHeight(new Vector3(x, 0, z)) + ground.transform.position.y;
    /// A number from 0 to 1 that belongs to a patch.
    static float Own(int i, int which) => (i * 0.6180339f + which * 0.7548777f + i * which * 0.1381f) % 1;
    static float Travel(int i) => 9 + 12 * Own(i, 1);

    void Collect(Vector3 eye, float step, float now)
    {
        count = 0;
        var wind = FogWeather.Wind;
        float clock = now * 0.045f, far = Mathf.Min(range, FogWeather.VisibleDistance * 1.05f);
        for (int i = 0; i < banks.Length; i++)
        {
            if (!wanted[i] && fades[i] <= 0) continue;
            fades[i] = Mathf.MoveTowards(fades[i], wanted[i] ? 1 : 0, step / secondsToFade);
            // Rises where the wind comes from, flows over its place, and dissolves on the other side.
            float travel = Travel(i), own = Own(i, 2);
            var shift = shifts[i] + wind * (step * (0.45f + 0.5f * own));
            float gone = shift.magnitude / travel;
            if (gone >= 1) { shift = -shift * (0.98f / gone); gone = 0.98f; }
            shifts[i] = shift;
            var place = banks[i];
            float x = place.x + shift.x, z = place.z + shift.y, y = Ground(x, z) + place.w * Lift;
            if (wet[i]) y = Mathf.Max(y, place.y);
            float opacity = fades[i] * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 0.98f, gone)));
            Add(eye, x, y, z, place.w * (0.8f + 0.5f * gone), own, opacity * (0.6f + 0.4f * Mathf.PerlinNoise(clock * 2.3f, own * 33)), far);
        }

        checking = (checking + 1) % Roamers;
        for (int i = 0; i < Roamers; i++)
        {
            if (i >= Roamers * Share) break;
            var at = Roam(i, eye, out float edge);
            if (i == checking) hollows[i] = Mathf.Lerp(hollows[i], Hollow(at), 0.5f);
            float thick = FogWeather.Bank(at.x, at.y) * 0.78f + 0.22f, width = 8 + 19 * Own(i, 2) * Own(i, 2) + 5 * thick;
            Add(eye, at.x, Ground(at.x, at.y) + width * Lift, at.y, width, Own(i, 4), edge * thick * (0.35f + 0.65f * hollows[i]) * (0.55f + 0.5f * Own(i, 5)), far);
        }
    }

    /// Where a roaming patch is. It flows with the wind and starts again on the other side of the square, where it cannot be seen.
    static Vector2 Roam(int i, Vector3 eye, out float edge)
    {
        var drift = FogWeather.Drift * (0.75f + 0.5f * Own(i, 6));
        float x = Mathf.Repeat(Own(i, 1) * Tile + drift.x - eye.x, Tile) - Tile / 2, z = Mathf.Repeat(Own(i, 3) * Tile + drift.y - eye.z, Tile) - Tile / 2;
        edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Tile * 0.36f, Tile * 0.49f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z))));
        return new Vector2(x + eye.x, z + eye.z);
    }

    /// 1 in a hollow, 0 on a hump.
    float Hollow(Vector2 at)
    {
        float here = Ground(at.x, at.y), around = (Ground(at.x + 13, at.y) + Ground(at.x - 13, at.y) + Ground(at.x, at.y + 13) + Ground(at.x, at.y - 13)) / 4;
        return Mathf.Clamp01(0.55f + (around - here) * 0.28f);
    }

    /// See Mist.shader: the matrix carries width, opacity, seed and the light that falls on the patch.
    void Add(Vector3 eye, float x, float y, float z, float width, float seed, float opacity, float far)
    {
        float dx = x - eye.x, dz = z - eye.z, distance = Mathf.Sqrt(dx * dx + dz * dz);
        opacity *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(far * 0.6f, far, distance));
        if (opacity < 0.015f || count == Capacity) return;
        var light = RenderSettings.fogColor.linear * Pale;
        if (NightLights.Instance != null)
        {
            var lamps = Color.black;
            NightLights.Instance.Warm(new Vector3(x, y, z), width * 0.4f, ref lamps);
            light += lamps * LampShare;
        }
        var matrix = Matrix4x4.zero;
        matrix.m00 = width;
        matrix.m10 = seed;
        matrix.m11 = opacity * Thick * (1.35f - 0.35f * Share);
        matrix.m02 = light.r;
        matrix.m12 = light.g;
        matrix.m22 = 1 + light.b;
        matrix.m03 = x;
        matrix.m13 = y;
        matrix.m23 = z;
        matrix.m33 = 1;
        matrices[count++] = matrix;
    }

    void Show(Vector3 eye, Camera only)
    {
        if (count == 0) return;
        var settings = new RenderParams(material)
        {
            layer = gameObject.layer,
            camera = only,
            shadowCastingMode = ShadowCastingMode.Off,
            receiveShadows = false,
            worldBounds = new Bounds(eye, Vector3.one * (range * 2 + 40))
        };
        Graphics.RenderMeshInstanced(settings, quad, 0, matrices, count);
    }

    /// Marks the nearest banks within range. A short sorted list is enough, no garbage.
    void FindNearest(Vector3 eye)
    {
        int found = 0, shown = Mathf.Max(6, Mathf.RoundToInt(Shown * Share));
        for (int i = 0; i < banks.Length; i++)
        {
            wanted[i] = false;
            float dx = banks[i].x - eye.x, dy = banks[i].y - eye.y, dz = banks[i].z - eye.z, d = dx * dx + dy * dy + dz * dz;
            if (d > range * range || found == shown && d >= distances[shown - 1]) continue;
            int at = found < shown ? found++ : shown - 1;
            for (; at > 0 && distances[at - 1] > d; at--)
            {
                distances[at] = distances[at - 1];
                nearest[at] = nearest[at - 1];
            }
            distances[at] = d;
            nearest[at] = i;
        }
        for (int i = 0; i < found; i++) wanted[nearest[i]] = true;
    }
}
