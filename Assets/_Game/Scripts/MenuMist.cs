using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// Some patches of fog that drift past the escort in the menu and catch the light of the torches. All in one batch, made for Mist.shader like those of MistField.
    public sealed class MenuMist : MonoBehaviour
    {
        const int Patches = 16;
        const float Field = 52, Thick = 1.5f; // metres

        [SerializeField] Material material;
        [SerializeField] Mesh quad;

        readonly Matrix4x4[] all = new Matrix4x4[Patches];

        /// 0: no fog patches, 1: all.
        public float Strength { get; set; } = 1;

        public void Assign(Material material, Mesh quad) { this.material = material; this.quad = quad; }

        static float Own(int i, int which) => (i * 0.6180339f + which * 0.7548777f + i * which * 0.1381f) % 1;

        void LateUpdate()
        {
            if (Strength <= 0.01f || material == null || quad == null) return;
            float now = Time.time;
            int count = Mathf.Max(6, Mathf.RoundToInt(Patches * MistField.Share));
            var pale = RenderSettings.fogColor.linear * 3.2f;
            for (int i = 0; i < count; i++)
            {
                float x = Mathf.Repeat(Own(i, 1) * Field + now * (0.35f + 0.3f * Own(i, 6)), Field) - Field / 2, z = Mathf.Repeat(Own(i, 3) * Field + now * 0.17f, Field) - Field / 2;
                float width = 8 + 11 * Own(i, 2), edge = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.7f, 1, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) / (Field / 2)));
                var at = new Vector3(x, width * 0.13f, z);
                var light = pale;
                if (NightLights.Instance != null)
                {
                    var lamps = Color.black;
                    NightLights.Instance.Warm(at, width * 0.4f, ref lamps);
                    light += lamps * 0.03f;
                }
                var m = Matrix4x4.zero; // width, opacity, seed and light, see Mist.shader
                m.m00 = width;
                m.m10 = Own(i, 4);
                m.m11 = Strength * edge * Thick * (0.35f + 0.5f * Mathf.PerlinNoise(now * 0.1f, i * 7));
                m.m02 = light.r; m.m12 = light.g; m.m22 = 1 + light.b;
                m.m03 = at.x; m.m13 = at.y; m.m23 = at.z; m.m33 = 1;
                all[i] = m;
            }
            Graphics.RenderMeshInstanced(new RenderParams(material) { layer = gameObject.layer, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(Vector3.zero, Vector3.one * (Field * 2)) }, quad, 0, all, count);
        }
    }
}
