using UnityEngine;

namespace ProtectTheKing
{
    /// Where on the map the ground belongs to a realm. Painted once into two small pictures of the whole land, so one sees the first snow or ash ahead and walks into it,
    /// and nothing under the feet changes its colour. Also knows how far the next road is, so that nothing new grows into it.
    static class RealmGround
    {
        const int Size = 256, Cells = 500;
        const float Land = 2000, Texel = Land / Size, Cell = Land / Cells;

        static readonly int Soils = Shader.PropertyToID("_PtkRealmSoil"), Covers = Shader.PropertyToID("_PtkRealmCover");
        static Texture2D soils, covers;
        static float[] bare;
        static byte[] roads; // half metres to the next road, 255: far

        internal static void Paint(Realm[] book, Vector3[] road)
        {
            Clear();
            int all = Size * Size;
            var soil = new Vector3[all]; var cover = new Vector4[all]; var weight = new float[all]; var grip = new float[all];
            bare = new float[all];
            foreach (var realm in book)
            {
                int x0 = Mathf.Max(0, (int)(realm.Around.min.x / Texel)), x1 = Mathf.Min(Size - 1, (int)(realm.Around.max.x / Texel)), z0 = Mathf.Max(0, (int)(realm.Around.min.z / Texel)), z1 = Mathf.Min(Size - 1, (int)(realm.Around.max.z / Texel));
                Vector3 paint = Vector3.Lerp(Vector3.one, new Vector3(realm.Soil.r, realm.Soil.g, realm.Soil.b), realm.Soil.a);
                Vector4 lies = new Vector4(realm.Cover.r, realm.Cover.g, realm.Cover.b, 1) * realm.Cover.a;
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float away = realm.Away(new Vector3((x + 0.5f) * Texel, 0, (z + 0.5f) * Texel)), g = realm.Seeps(away), w = g + 0.0001f; // where it ends its colour goes on, else the edge would turn black
                        int i = z * Size + x;
                        soil[i] += paint * w; cover[i] += lies * w; weight[i] += w; grip[i] += g;
                        if (realm.Barren) bare[i] = Mathf.Max(bare[i], g);
                    }
            }
            var a = new Color32[all]; var b = new Color32[all];
            for (int i = 0; i < all; i++)
            {
                float w = weight[i] > 0 ? 1 / weight[i] : 0;
                Vector3 s = w > 0 ? soil[i] * w : Vector3.one; Vector4 c = cover[i] * w;
                a[i] = new Color(s.x, s.y, s.z, Mathf.Min(1, grip[i])); b[i] = new Color(c.x, c.y, c.z, c.w);
            }
            soils = Picture("Realm Soil", a); covers = Picture("Realm Cover", b);
            Shader.SetGlobalTexture(Soils, soils); Shader.SetGlobalTexture(Covers, covers);

            roads = new byte[Cells * Cells];
            for (int i = 0; i < roads.Length; i++) roads[i] = 255;
            foreach (var p in road)
            {
                int cx = (int)(p.x / Cell), cz = (int)(p.z / Cell);
                for (int z = Mathf.Max(0, cz - 2); z <= Mathf.Min(Cells - 1, cz + 2); z++)
                    for (int x = Mathf.Max(0, cx - 2); x <= Mathf.Min(Cells - 1, cx + 2); x++)
                    {
                        float dx = (x + 0.5f) * Cell - p.x, dz = (z + 0.5f) * Cell - p.z;
                        roads[z * Cells + x] = (byte)Mathf.Min(roads[z * Cells + x], Mathf.Sqrt(dx * dx + dz * dz) * 2);
                    }
            }
        }

        static Texture2D Picture(string name, Color32[] dots)
        {
            var one = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            one.SetPixels32(dots);
            one.Apply(false, true);
            return one;
        }

        internal static void Clear() { if (soils != null) Object.Destroy(soils); if (covers != null) Object.Destroy(covers); soils = covers = null; }

        /// How little green grows at a place, in a realm or in a poor wood: 0 as everywhere, 1 nothing.
        internal static float Bare(Vector3 at)
        {
            if (bare == null) return 0;
            float x = Mathf.Clamp(at.x / Texel - 0.5f, 0, Size - 1.001f), z = Mathf.Clamp(at.z / Texel - 0.5f, 0, Size - 1.001f);
            int i = (int)z * Size + (int)x; x -= (int)x; z -= (int)z;
            return Mathf.Max(Woods.Bare(at), Mathf.Lerp(Mathf.Lerp(bare[i], bare[i + 1], x), Mathf.Lerp(bare[i + Size], bare[i + Size + 1], x), z));
        }

        /// Metres to the middle of the next road, to about two metres; beyond ten it only says: far.
        internal static float Road(Vector3 at)
        {
            int x = (int)(at.x / Cell), z = (int)(at.z / Cell);
            return roads == null || x < 0 || z < 0 || x >= Cells || z >= Cells ? 127 : roads[z * Cells + x] * 0.5f;
        }
    }
}
