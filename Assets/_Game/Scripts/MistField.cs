using UnityEngine;
using UnityEngine.Rendering;

/// Patches of ground fog that drift around the player. Only the nearest few are drawn, all in one batch.
public class MistField : MonoBehaviour
{
    const int Shown = 28, Capacity = 64;

    [Tooltip("Fixed places: x, y, z of the centre, and width in metres")]
    [SerializeField] Vector4[] banks = new Vector4[0];
    [SerializeField] Material material;
    [SerializeField] Mesh quad;
    [SerializeField] float range = 70, wander = 4, secondsToFade = 3;

    readonly Matrix4x4[] matrices = new Matrix4x4[Capacity];
    readonly int[] nearest = new int[Shown];
    readonly float[] distances = new float[Shown];
    float[] fades;
    bool[] wanted;
    Camera view;
    float nextSearch;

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
        if (material == null || quad == null || banks.Length == 0) return;
        if (view == null) view = Camera.main;
        if (view == null) return;
        if (fades == null || fades.Length != banks.Length)
        {
            fades = new float[banks.Length];
            wanted = new bool[banks.Length];
            nextSearch = 0;
        }

        var eye = view.transform.position;
        if (Time.time >= nextSearch)
        {
            FindNearest(eye);
            nextSearch = Time.time + 0.25f;
        }

        int count = 0;
        float step = Time.deltaTime / secondsToFade, clock = Time.time * 0.045f;
        for (int i = 0; i < banks.Length; i++)
        {
            if (!wanted[i] && fades[i] <= 0) continue;
            fades[i] = Mathf.MoveTowards(fades[i], wanted[i] ? 1 : 0, step);
            var place = banks[i];
            float seed = i * 0.6180339f % 1;
            float x = place.x + (Mathf.PerlinNoise(clock, seed * 91) - 0.5f) * 2 * wander;
            float z = place.z + (Mathf.PerlinNoise(seed * 57, clock) - 0.5f) * 2 * wander;
            float dx = x - eye.x, dz = z - eye.z, distance = Mathf.Sqrt(dx * dx + dz * dz);
            float opacity = fades[i] * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(range * 0.6f, range, distance)));
            opacity *= 0.65f + 0.35f * Mathf.PerlinNoise(clock * 2.3f, seed * 33); // Thickens and thins slowly.
            if (opacity < 0.01f || count == Capacity) continue;

            // See Mist.shader: scale x = width, y = opacity, z = 1 + seed.
            var matrix = Matrix4x4.zero;
            matrix.m00 = place.w;
            matrix.m11 = opacity;
            matrix.m22 = 1 + seed;
            matrix.m03 = x;
            matrix.m13 = place.y;
            matrix.m23 = z;
            matrix.m33 = 1;
            matrices[count++] = matrix;
        }
        if (count == 0) return;

        var settings = new RenderParams(material)
        {
            layer = gameObject.layer,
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
