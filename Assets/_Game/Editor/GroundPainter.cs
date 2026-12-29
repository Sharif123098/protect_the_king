using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using static ProtectTheKing.EditorTools.WorldLayout;

namespace ProtectTheKing.EditorTools
{
    /// What lies on the ground, for the shader Ground: tiles of leaves, needles, stones, moss, tracks and cobbles, and two maps of the whole land
    /// that tell which of them lies where and how far the middle of the road is. The world itself is not touched.
    static class GroundPainter
    {
        const int Tile = 256, Slices = 10, WayRes = 1024, KindRes = 512;
        const string Folder = "/Materials/";

        /// Only the tiles, without the maps of the land: much quicker.
        [BridgeCommand("litter")]
        public static string Tiles() => Paint(false);

        [BridgeCommand("ground")]
        public static string Paint() => Paint(true);

        static string Paint(bool maps)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Kit.Generated + "/Materials/Ground.mat");
            var land = Terrain.activeTerrain;
            if (material == null && land != null) material = land.materialTemplate;
            if (material == null) return "no ground material";
            var litter = Save(Litter(), "GroundLitter");
            if (maps)
            {
                Save(Ways(), "GroundWays", material, "_GroundWays");
                Save(Kinds(), "GroundKinds", material, "_GroundKinds");
            }
            material.SetTexture("_GroundLitter", litter);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return LandLooks.Dress(litter) + "ground painted on " + AssetDatabase.GetAssetPath(material);
        }

        static T Save<T>(T made, string name, Material to = null, string slot = null) where T : Texture
        {
            made.name = name;
            string at = Kit.Generated + Folder + name + ".asset";
            var old = AssetDatabase.LoadAssetAtPath<T>(at);
            if (old != null) { EditorUtility.CopySerialized(made, old); UnityEngine.Object.DestroyImmediate(made); AssetDatabase.SaveAssetIfDirty(old); Resources.UnloadAsset(old); made = AssetDatabase.LoadAssetAtPath<T>(at); } // read anew, or the graphics card keeps the old number of tiles
            else AssetDatabase.CreateAsset(made, at);
            if (to != null) to.SetTexture(slot, made);
            return made;
        }

        // ---------------------------------------------------------------- Maps of the land

        /// r: metres to the middle of the road, left of it negative. g: what the road is made of, 0 earth, 0.5 gravel, 1 old cobbles.
        static Texture2D Ways()
        {
            var values = new ushort[WayRes * WayRes * 2];
            for (int iz = 0, k = 0; iz < WayRes; iz++)
                for (int ix = 0; ix < WayRes; ix++, k += 2)
                {
                    float x = (ix + 0.5f) * Size.x / WayRes, z = (iz + 0.5f) * Size.z / WayRes, d = PathDistance(x, z, out int i);
                    if (d < 24)
                    {
                        Vector2 way = PathDirection(i), off = new Vector2(x, z) - Route[i];
                        if (way.x * off.y - way.y * off.x > 0) d = -d;
                    }
                    else d = 24;
                    // Every stretch has its own surface; near the walls it was paved once.
                    float made = Noise(x, z, 0.0085f, 1700) * 1.5f - 0.35f + (Noise(x, z, 0.03f, 1710) - 0.5f) * 0.5f, near = Mathf.Min(VillageDistance(x, z), CastleDistance(x, z));
                    if (BiomeAt(x, z) == Biome.Ruined) made += 0.35f; else if (BiomeAt(x, z) == Biome.Swamp) made -= 0.3f;
                    made += 0.6f * (1 - Smooth(10, 60, near));
                    values[k] = Mathf.FloatToHalf(d); values[k + 1] = Mathf.FloatToHalf(Mathf.Clamp01(made));
                }
            var map = new Texture2D(WayRes, WayRes, TextureFormat.RGHalf, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            map.SetPixelData(values, 0);
            map.Apply(false, true);
            return map;
        }

        /// How much of each lies about: r leaves, g needles and twigs, b stones, a moss and herbs.
        static Color Lies(Biome biome)
        {
            switch (biome)
            {
                case Biome.Broadleaf: return new Color(1, 0.15f, 0.2f, 0.35f);
                case Biome.Pine: return new Color(0.1f, 1, 0.2f, 0.45f);
                case Biome.Dead: return new Color(0.4f, 0.6f, 0.45f, 0.05f);
                case Biome.Swamp: return new Color(0.4f, 0.15f, 0.05f, 0.95f);
                case Biome.Meadow: return new Color(0.15f, 0.05f, 0.15f, 0.75f);
                case Biome.Rocky: return new Color(0.1f, 0.2f, 1, 0.35f);
                case Biome.Thicket: return new Color(0.7f, 0.6f, 0.1f, 0.6f);
                case Biome.Burnt: return new Color(0.05f, 0.75f, 0.5f, 0);
                case Biome.Graves: return new Color(0.7f, 0.1f, 0.35f, 0.7f);
                default: return new Color(0.4f, 0.1f, 0.85f, 0.6f);
            }
        }

        static Texture2D Kinds()
        {
            var values = new Color32[KindRes * KindRes];
            for (int iz = 0, k = 0; iz < KindRes; iz++)
                for (int ix = 0; ix < KindRes; ix++, k++)
                {
                    float x = (ix + 0.5f) * Size.x / KindRes, z = (iz + 0.5f) * Size.z / KindRes;
                    // Soft borders, and in every wood places where something else gathers.
                    var c = Color.clear;
                    for (int i = 0; i < 5; i++) { float a = i * 1.2566f; c += Lies(BiomeAt(x + (i == 0 ? 0 : Mathf.Cos(a) * 9), z + (i == 0 ? 0 : Mathf.Sin(a) * 9))) * 0.2f; }
                    c.r *= 0.45f + 1.1f * Noise(x, z, 0.031f, 1720); c.g *= 0.45f + 1.1f * Noise(x, z, 0.027f, 1730); c.b = c.b * (0.4f + 1.2f * Noise(x, z, 0.04f, 1740)) + 0.35f * Smooth(0.62f, 0.8f, Noise(x, z, 0.018f, 1745)); c.a *= 0.45f + 1.1f * Noise(x, z, 0.024f, 1750);
                    float water = WaterDistance(x, z);
                    c.b = Mathf.Max(c.b, 0.8f * (1 - Smooth(1, 9, water))); c.a = Mathf.Max(c.a, 0.7f * (1 - Smooth(3, 16, water)));
                    float inside = 1 - Smooth(-5, 8, Mathf.Min(VillageDistance(x, z), CastleDistance(x, z)));
                    c = Color.Lerp(c, new Color(0.12f, 0.12f, 0.4f, 0.22f), inside);
                    values[k] = c;
                }
            var map = new Texture2D(KindRes, KindRes, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            map.SetPixels32(values);
            map.Apply(false, true);
            return map;
        }

        // ---------------------------------------------------------------- Tiles: rg lean, b tone, a how much it covers

        static System.Random dice;
        static float R(float a, float b) => a + (float)dice.NextDouble() * (b - a);
        static float[] high, tone, cover;

        static int At(int x, int y) => ((y % Tile + Tile) % Tile) * Tile + (x % Tile + Tile) % Tile;

        /// Lays one thing down. form: height above the ground at a place in its own space (-1..1 along, across), or below 0 where it is not.
        static void Lay(float x, float y, float turn, float along, float across, float t, float over, Func<float, float, float> form, Func<float, float, float> shade = null)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn); int r = Mathf.CeilToInt(Mathf.Max(along, across)) + 1;
            float under = 0; int n = 0;
            for (int j = -r; j <= r; j += 2) for (int i = -r; i <= r; i += 2) { under += high[At((int)x + i, (int)y + j)]; n++; }
            under = under / n * 0.6f;
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                {
                    float u = (i * c + j * s) / along, v = (-i * s + j * c) / across, h = form(u, v);
                    if (h < 0) continue;
                    int k = At((int)x + i, (int)y + j);
                    high[k] = Mathf.Max(high[k], under + h + over); tone[k] = Mathf.Clamp01(t + (shade != null ? shade(u, v) : 0)); cover[k] = 1;
                }
        }

        /// Noise that closes at the edges of the tile.
        static float Wave(float x, float y, int cells, int seed)
        {
            float u = x / Tile * cells, v = y / Tile * cells; int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v); float a = u - i, b = v - j;
            a = a * a * (3 - 2 * a); b = b * b * (3 - 2 * b);
            float P(int p, int q) { p = (p % cells + cells) % cells; q = (q % cells + cells) % cells; uint h = (uint)(p * 374761393 + q * 668265263 + seed * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; }
            return Mathf.Lerp(Mathf.Lerp(P(i, j), P(i + 1, j), a), Mathf.Lerp(P(i, j + 1), P(i + 1, j + 1), a), b);
        }
        static float Rough(float x, float y, int cells, int seed) => (Wave(x, y, cells, seed) * 4 + Wave(x, y, cells * 2, seed + 1) * 2 + Wave(x, y, cells * 4, seed + 2)) / 7;

        static void Draw(int slice)
        {
            dice = new System.Random(71 + slice * 13);
            Array.Clear(high, 0, high.Length); Array.Clear(tone, 0, tone.Length); Array.Clear(cover, 0, cover.Length);
            float Any() => R(0, Tile);
            switch (slice)
            {
                case 0: // leaves: oak, beech and birch, curled at the edge
                    for (int i = 0; i < 150; i++)
                    {
                        int sort = dice.Next(3); float l = sort == 2 ? R(6, 9) : R(9, 16), curl = R(0.2f, 1.6f), seam = R(0, 6);
                        Lay(Any(), Any(), R(0, 6.28f), l, l * (sort == 0 ? 0.62f : 0.5f), R(0.05f, 0.95f), i * 0.006f, (u, v) =>
                        {
                            if (Mathf.Abs(v) < 0.07f && u > 0.7f && u < 1) return 0.5f; // the stalk
                            float edge = (1 - u * u * 1.35f) * (sort == 0 ? 0.78f + 0.24f * Mathf.Cos(u * 11 + seam) : 1);
                            return u > 0.86f || Mathf.Abs(v) > edge ? -1 : 0.7f + curl * (v * v + 0.4f * u * u) + (Mathf.Abs(v) < 0.08f ? 0.35f : 0);
                        }, (u, v) => (Mathf.Abs(v) < 0.09f ? 0.16f : 0) - 0.1f * Mathf.Abs(Mathf.Sin((u + Mathf.Abs(v)) * 9)));
                    }
                    break;
                case 1: // needles in all directions, a few twigs and cones
                    for (int i = 0; i < 950; i++) Lay(Any(), Any(), R(0, 6.28f), R(4, 8), 0.75f, R(0.1f, 0.9f), 0, (u, v) => u * u > 1 || v * v > 1 ? -1 : 0.55f);
                    for (int i = 0; i < 11; i++) { float bend = R(-2, 2); Lay(Any(), Any(), R(0, 6.28f), R(16, 38), R(2, 2.8f), R(0, 0.3f), 0.3f, (u, v) => { v += bend * u * u - bend * 0.4f; return u * u > 1 || v * v > 1 ? -1 : 2.2f * Mathf.Sqrt(1 - v * v); }); }
                    for (int i = 0; i < 4; i++) Lay(Any(), Any(), R(0, 6.28f), R(9, 12), 5.5f, 0.25f, 0.5f, (u, v) => u * u + v * v > 1 ? -1 : 4 * Mathf.Sqrt(1 - u * u - v * v) + 0.8f * Mathf.Sin(u * 15 + Mathf.Abs(v) * 6), (u, v) => 0.25f * Mathf.Sin(u * 15 + Mathf.Abs(v) * 6));
                    break;
                case 2: // stones of all sizes
                    for (int i = 0; i < 230; i++)
                    {
                        float l = 1.6f + 11 * Mathf.Pow(R(0, 1), 3.2f), a = R(0, 6), flat = R(0.45f, 0.8f), b = R(0.04f, 0.16f);
                        Lay(Any(), Any(), R(0, 6.28f), l, l * R(0.62f, 0.95f), R(0.1f, 0.9f), 0, (u, v) => { float r = u * u + v * v, w = Mathf.Atan2(v, u); r *= 1 + b * Mathf.Sin(w * 3 + a) + b * Mathf.Sin(w * 5 - a); return r > 1 ? -1 : l * flat * Mathf.Pow(1 - r, 0.42f); }, (u, v) => 0.16f * Mathf.Sin(u * 5 + a) * Mathf.Sin(v * 4));
                    }
                    break;
                case 3: // moss in cushions, clover and small blades
                    for (int k = 0; k < high.Length; k++) { float x = k % Tile, y = k / Tile, m = Rough(x, y, 7, 31), f = Wave(x, y, 86, 33); float on = Mathf.Clamp01((m - 0.46f) * 9); high[k] = on * (2.4f * m + f * 0.9f); tone[k] = 0.2f + 0.35f * f + 0.25f * m; cover[k] = on * 0.92f; }
                    for (int i = 0; i < 70; i++) { float x = Any(), y = Any(), a = R(0, 6), t = R(0.55f, 0.95f); for (int p = 0; p < 3; p++) Lay(x + Mathf.Cos(a + p * 2.09f) * 3.4f, y + Mathf.Sin(a + p * 2.09f) * 3.4f, a + p * 2.09f, 3.6f, 3.2f, t, 1.4f, (u, v) => u * u + v * v > 1 ? -1 : 0.6f + 0.5f * v * v, (u, v) => u > 0.2f && u < 0.5f ? 0.2f : 0); }
                    for (int i = 0; i < 130; i++) Lay(Any(), Any(), R(0, 6.28f), R(6, 12), 1, R(0.4f, 0.9f), 0.8f, (u, v) => u * u > 1 || Mathf.Abs(v) > 1 - 0.8f * u ? -1 : 1);
                    break;
                case 4: // tracks: hooves, boots and paws pressed into mud, and cracks where it dried
                    for (int i = 0; i < 15; i++) Lay(Any(), Any(), R(-0.35f, 0.35f) + (i % 4 == 0 ? 3.14f : 0) + 1.57f, 12, 10.5f, 0.8f, 0, (u, v) => { float r = Mathf.Sqrt(u * u + v * v); return r > 1 ? -1 : r > 0.62f && u > -0.62f ? 0.2f : 2.4f; }, (u, v) => { float r = Mathf.Sqrt(u * u + v * v); return r > 0.62f && u > -0.62f ? -0.55f : 0; });
                    for (int i = 0; i < 12; i++) Lay(Any(), Any(), R(-0.3f, 0.3f) + (i % 3 == 0 ? 3.14f : 0) + 1.57f, 22, 8.5f, 0.3f, 0, (u, v) => { float w = u > -0.25f ? 1 - 0.55f * Mathf.Pow(Mathf.Abs(u - 0.35f) / 0.65f, 3) : u < -0.42f ? 0.82f - Mathf.Max(0, -u - 0.75f) * 1.6f : 0.55f; return u * u > 1 || Mathf.Abs(v) > w ? -1 : 0.25f; });
                    for (int k = 0; k < high.Length; k++) { float x = k % Tile, y = k / Tile; if (cover[k] > 0) { high[k] = high[k] > 2 ? 0.4f : -3.4f; cover[k] = high[k] < 0 ? 0.85f : 0.15f; } else { high[k] = 1.6f * Rough(x, y, 16, 43); tone[k] = 0.55f + 0.4f * (Wave(x, y, 30, 41) - 0.5f); cover[k] = 0.35f * Wave(x, y, 9, 42); } }
                    break;
                case 7: // the leaves of a crown, layer over layer, dark between them
                    for (int i = 0; i < 520; i++)
                    {
                        float l = R(8, 15), lift = i * 0.012f, curl = R(0.3f, 1.8f);
                        Lay(Any(), Any(), -1.57f + R(-1.1f, 1.1f), l, l * R(0.42f, 0.58f), Mathf.Clamp01(0.12f + i / 700f + R(-0.12f, 0.12f)), lift, (u, v) => u > 0.9f || Mathf.Abs(v) > (1 - u * u * 1.2f) * (0.9f + 0.1f * Mathf.Sin(u * 24)) ? -1 : 0.6f + curl * v * v + (Mathf.Abs(v) < 0.09f ? 0.5f : 0) - 0.5f * u, (u, v) => (Mathf.Abs(v) < 0.1f ? 0.12f : 0) - 0.1f * Mathf.Abs(v));
                        if (i == 260) for (int k = 0; k < cover.Length; k++) { cover[k] *= 0.45f; high[k] *= 0.6f; } // the lower half lies in the shade of the upper
                    }
                    break;
                case 8: // bark: long ridges that split and join
                    for (int k = 0; k < high.Length; k++)
                    {
                        float x = k % Tile, y = k / Tile, bent = x + 16 * (Rough(x, y, 4, 81) - 0.5f) + 5 * (Wave(x, y, 16, 82) - 0.5f), ridge = Mathf.Abs(Mathf.Sin(bent / Tile * Mathf.PI * 11)), split = Mathf.Clamp01((Wave(x, y, 9, 83) - 0.62f) * 6) * Mathf.Clamp01(1 - Mathf.Abs(Mathf.Sin(y / Tile * Mathf.PI * 7 + 5 * Wave(x, y, 5, 84))) * 5);
                        float up = Mathf.Pow(ridge, 0.55f) * (1 - split);
                        high[k] = up * 6 + Wave(x, y * 0.25f, 64, 85) * 1.2f + Rough(x, y, 20, 86); tone[k] = Mathf.Clamp01(0.22f + 0.4f * up + 0.35f * (Rough(x, y, 14, 87) - 0.4f)); cover[k] = Mathf.Clamp01(0.15f + up);
                    }
                    break;
                case 9: // rock: layers, cracks and lichen
                    for (int k = 0; k < high.Length; k++)
                    {
                        float x = k % Tile, y = k / Tile, m = Rough(x, y, 5, 91), layer = Mathf.Abs(Mathf.Sin((y / Tile * 5 + 1.6f * Rough(x, y, 3, 92)) * Mathf.PI)), c1 = Mathf.Abs(Rough(x, y, 4, 93) - 0.5f), c2 = Mathf.Abs(Rough(x, y, 7, 95) - 0.5f), crack = Mathf.Min(Mathf.Clamp01(c1 * 34), Mathf.Clamp01(0.25f + c2 * 40));
                        float lichen = Mathf.Clamp01((Rough(x, y, 11, 97) - 0.6f) * 9);
                        high[k] = 7 * m + 1.6f * layer + 3.2f * crack + 1.5f * Rough(x, y, 32, 98) + lichen * 0.8f; tone[k] = Mathf.Clamp01(0.2f + 0.4f * m + 0.1f * layer + 0.25f * (Rough(x, y, 28, 99) - 0.3f) + 0.3f * lichen); cover[k] = Mathf.Clamp01(0.2f + 0.8f * crack);
                    }
                    break;
                case 5: // cobbles, worn round, with gaps
                {
                    const int n = 9; const float cell = Tile / (float)n;
                    for (int k = 0; k < high.Length; k++)
                    {
                        float x = k % Tile, y = k / Tile, best = 99, next = 99; int who = 0;
                        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                        {
                            int cx = Mathf.FloorToInt(x / cell) + i, cy = Mathf.FloorToInt(y / cell) + j, w = ((cy % n + n) % n) * n + (cx % n + n) % n;
                            float dx = (cx + 0.5f + (Wave(w * 7, 3, 251, 51) - 0.5f) * 0.55f + (cy % 2 == 0 ? 0.2f : -0.2f)) * cell - x, dy = (cy + 0.5f + (Wave(w * 7, 9, 251, 52) - 0.5f) * 0.5f) * cell - y, d = Mathf.Sqrt(dx * dx + dy * dy);
                            if (d < best) { next = best; best = d; who = w; } else next = Mathf.Min(next, d);
                        }
                        float gap = (next - best) / cell, up = Mathf.Clamp01((gap - 0.07f) * 3.2f), gone = Wave(who * 7, 21, 251, 53) > 0.84f ? 0 : 1;
                        high[k] = gone * 7 * Mathf.Pow(up, 0.5f) + 0.7f * Wave(x, y, 60, 54); tone[k] = 0.2f + 0.6f * Wave(who * 7, 33, 251, 55) + 0.2f * (Wave(x, y, 40, 56) - 0.5f); cover[k] = gone * Mathf.Clamp01(up * 2.2f);
                    }
                    break;
                }
            }
        }

        static Texture2DArray Litter()
        {
            high = new float[Tile * Tile]; tone = new float[Tile * Tile]; cover = new float[Tile * Tile];
            var all = new Texture2DArray(Tile, Tile, Slices, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            var sheet = new Texture2D(Tile * Slices, Tile, TextureFormat.RGB24, false, true);
            var c = new Color[Tile * Tile];
            for (int slice = 0; slice < Slices; slice++)
            {
                if (slice != 6) Draw(slice);
                for (int k = 0; k < c.Length; k++)
                {
                    int x = k % Tile, y = k / Tile;
                    // The seventh holds clouds of four kinds: they decide what lies where, and keep one place from looking like the next.
                    if (slice == 6) { c[k] = new Color(Sharp(Rough(x, y, 5, 61)), Sharp(Rough(x, y, 6, 64)), Sharp(Rough(x, y, 7, 67)), Sharp(Rough(x, y, 4, 70))); continue; }
                    float dx = high[At(x + 1, y)] - high[At(x - 1, y)], dy = high[At(x, y + 1)] - high[At(x, y - 1)];
                    c[k] = new Color(0.5f - Mathf.Clamp(dx * 0.17f, -0.5f, 0.5f), 0.5f - Mathf.Clamp(dy * 0.17f, -0.5f, 0.5f), tone[k], cover[k]);
                }
                all.SetPixels(c, slice, 0);
                for (int k = 0; k < c.Length; k++) { float l = slice == 6 ? c[k].r : (0.3f + 0.6f * c[k].b) * (0.35f + 0.65f * c[k].a) * (1 + (c[k].r + c[k].g - 1) * 1.2f); c[k] = new Color(l, l, l); }
                sheet.SetPixels(slice * Tile, 0, Tile, Tile, c);
            }
            all.Apply(true, true);
            sheet.Apply();
            File.WriteAllBytes("Temp/ptk_litter.png", sheet.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(sheet);
            return all;
        }
        static float Sharp(float v) => Mathf.Clamp01((v - 0.5f) * 2.1f + 0.5f);
    }
}
