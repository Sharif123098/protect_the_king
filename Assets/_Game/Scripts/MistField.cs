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

    void OnEnable() { nextSearch = 0; }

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
        matrix.m11 = opacity * Thick;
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
        int found = 0;
        for (int i = 0; i < banks.Length; i++)
        {
            wanted[i] = false;
            float dx = banks[i].x - eye.x, dy = banks[i].y - eye.y, dz = banks[i].z - eye.z, d = dx * dx + dy * dy + dz * dz;
            if (d > range * range || found == Shown && d >= distances[Shown - 1]) continue;
            int at = found < Shown ? found++ : Shown - 1;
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
