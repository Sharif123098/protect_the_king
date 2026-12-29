using System;
using System.Threading.Tasks;
using UnityEngine;

namespace ProtectTheKing
{
    /// What a thing is made of. The palette gives its colour, this gives the threads, pores and scratches that one sees from close by. Seven stands in the middle on purpose: a mesh that knows nothing of it is plain.
    enum Stuff { Skin, Cloth, Wool, Leather, Mail, Metal, Hair, Plain, Fur, Wood, Rope, Bark, Stone, Silk, Flesh }

    /// The surfaces of all stuffs, computed once in the editor: a stack of small tiles. r, g: how the surface leans; b: how light it is (a half = as painted); a: how much it shines (a half = usual).
    static class Grain
    {
        public const int Size = 128, Wrinkles = 15, Dents = 16, Creases = 17, Cracks = 18, Count = 19;
        static Texture2DArray map;

        public static Texture2DArray Map => map != null ? map : map = Resources.Load<Texture2DArray>("Grain");

        /// What is usually made of a colour. Whoever draws something else in it says so, see Shape.Made.
        public static Stuff Of(Ink ink)
        {
            switch (ink)
            {
                case Ink.Skin: case Ink.Tan: case Ink.Brown: case Dye.Fair: case Dye.Wan: return Stuff.Skin;
                case Ink.Hair: case Ink.Black: case Ink.Red: case Ink.Blond: case Ink.Grey: case Dye.Chestnut: return Stuff.Hair;
                case Ink.Steel: case Ink.Iron: case Ink.Gold: return Stuff.Metal;
                case Ink.Mail: return Stuff.Mail;
                case Ink.Leather: case Ink.Boot: case Ink.Hide: case Ink.DarkHide: return Stuff.Leather;
                case Ink.Fur: case Ink.MattedFur: return Stuff.Fur;
                case Ink.Wood: case Ink.Heartwood: case Ink.Antler: return Stuff.Wood;
                case Ink.Straw: case Ink.Rope: return Stuff.Rope;
                case Ink.Bark: case Ink.DeadBark: case Ink.Lichen: case Ink.Fungus: return Stuff.Bark;
                case Ink.Bone: case Ink.OldBone: case Ink.Claw: return Stuff.Stone;
                case Ink.PaleFlesh: case Ink.BruisedFlesh: case Ink.Gore: case Ink.Maw: return Stuff.Flesh;
                case Ink.Violet: case Dye.Silk: case Dye.Emerald: case Dye.Rose: return Stuff.Silk;
                case Ink.Night: case Ink.Ruby: case Ink.Sapphire: case Ink.EmberGlow: case Ink.SapGlow: case Ink.GhostGlow: case Ink.BloodGlow: return Stuff.Plain;
                case Ink.Rag: case Ink.DarkRag: case Ink.Sack: case Ink.Umber: case Ink.DeepMoss: case Ink.Shroud: case Ink.DeepShroud: return Stuff.Wool;
                default: return Stuff.Cloth;
            }
        }

        // ---------------------------------------------------------------- Painting

        static uint Mix(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return h ^ (h >> 16); }
        static float Rnd(int x, int y, int s) => (Mix(x, y, s) & 0xFFFFFF) / 16777215f;
        static int Turn(int a, int n) => (a % n + n) % n;
        static float Soft(float a, float b, float t) { t = Mathf.Clamp01((t - a) / (b - a)); return t * t * (3 - 2 * t); }

        /// Soft noise that repeats after nx and ny cells. x and y run from 0 to 1 across the tile.
        static float Noise(float x, float y, int nx, int ny, int s)
        {
            x *= nx; y *= ny;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float R(int a, int b) => Rnd(Turn(ix + a, nx), Turn(iy + b, ny), s);
            return Mathf.Lerp(Mathf.Lerp(R(0, 0), R(1, 0), fx), Mathf.Lerp(R(0, 1), R(1, 1), fx), fy);
        }

        static float Clouds(float x, float y, int nx, int ny, int s, int octaves = 4)
        {
            float sum = 0, part = 0.5f, all = 0;
            for (int i = 0; i < octaves; i++) { sum += part * Noise(x, y, nx << i, ny << i, s + i * 7); all += part; part *= 0.5f; }
            return sum / all;
        }

        /// Distance to the nearest and the second nearest of scattered points, in cells, and which one it is.
        static (float first, float second, float who) Cells(float x, float y, int nx, int ny, int s)
        {
            x *= nx; y *= ny;
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float a = 9, b = 9, who = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int cx = Turn(ix + i, nx), cy = Turn(iy + j, ny);
                    float dx = ix + i + 0.15f + 0.7f * Rnd(cx, cy, s) - x, dy = iy + j + 0.15f + 0.7f * Rnd(cx, cy, s + 1) - y, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d < a) { b = a; a = d; who = Rnd(cx, cy, s + 2); } else if (d < b) b = d;
                }
            return (a, b, who);
        }

        /// Fine straight scratches: how close the nearest one is, 1 on it.
        static float Scratches(float x, float y, int many, int s, float wide)
        {
            float on = 0;
            for (int i = 0; i < many; i++)
            {
                float px = Rnd(i, 1, s), py = Rnd(i, 2, s), turn = Rnd(i, 3, s) * Mathf.PI, longer = 0.08f + 0.3f * Rnd(i, 4, s);
                float dx = x - px - Mathf.Round(x - px), dy = y - py - Mathf.Round(y - py), along = dx * Mathf.Cos(turn) + dy * Mathf.Sin(turn), off = -dx * Mathf.Sin(turn) + dy * Mathf.Cos(turn);
                if (Mathf.Abs(along) < longer) on = Mathf.Max(on, Soft(wide, 0, Mathf.Abs(off)) * Soft(longer, longer * 0.5f, Mathf.Abs(along)));
            }
            return on;
        }

        /// Height (metres do not matter, only the steepness given below), lightness and shine of one point of a tile.
        static (float high, float light, float shine) At(int slice, float x, float y)
        {
            const float Tau = Mathf.PI * 2;
            switch (slice)
            {
                case (int)Stuff.Skin:
                {
                    var c = Cells(x, y, 22, 22, 11);
                    float mottled = Clouds(x, y, 4, 4, 12, 3);
                    float freckle = Soft(0.2f, 0.08f, Cells(x, y, 7, 7, 13).first) * Soft(0.6f, 0.8f, Cells(x, y, 7, 7, 13).who);
                    return (0.5f * Soft(0, 0.5f, c.second - c.first), 0.5f + 0.13f * (mottled - 0.5f) - 0.05f * freckle, 0.5f + 0.4f * (mottled - 0.5f));
                }
                case (int)Stuff.Cloth:
                {
                    // Threads that go over and under each other, some thicker than others.
                    const int n = 16;
                    float u = x * n, v = y * n;
                    int iu = Turn(Mathf.FloorToInt(u), n), iv = Turn(Mathf.FloorToInt(v), n);
                    float fu = u - Mathf.Floor(u) - 0.5f, fv = v - Mathf.Floor(v) - 0.5f;
                    bool over = (iu + iv) % 2 == 0;
                    float warp = Mathf.Sqrt(Mathf.Max(0, 0.25f - fu * fu)) * 2, weft = Mathf.Sqrt(Mathf.Max(0, 0.25f - fv * fv)) * 2;
                    float high = over ? warp * (0.65f + 0.35f * Mathf.Cos(fv * Mathf.PI)) : weft * (0.65f + 0.35f * Mathf.Cos(fu * Mathf.PI));
                    float thread = over ? Rnd(iu, 5, 21) : Rnd(iv, 6, 21);
                    return (high, 0.36f + 0.17f * high + 0.09f * (thread - 0.5f) + 0.06f * (Noise(x, y, 40, 40, 22) - 0.5f), 0.5f);
                }
                case (int)Stuff.Wool:
                {
                    // A slanting weave under a layer of fluff.
                    float slant = Mathf.Repeat(x * 12 + y * 12, 1), step = Mathf.Abs(slant - 0.5f) * 2, across = Mathf.Repeat(y * 24, 1);
                    float fluff = Clouds(x, y, 18, 18, 31, 3);
                    float high = 0.5f * Soft(1, 0.1f, step) * (0.75f + 0.25f * Mathf.Sin(across * Tau)) + 0.8f * (fluff - 0.5f);
                    return (high, 0.42f + 0.13f * high + 0.16f * (Clouds(x, y, 5, 5, 32, 3) - 0.5f), 0.4f);
                }
                case (int)Stuff.Leather:
                {
                    var big = Cells(x, y, 15, 15, 41);
                    var small = Cells(x, y, 34, 34, 42);
                    float groove = Soft(0, 0.28f, big.second - big.first), fine = Soft(0, 0.35f, small.second - small.first), worn = Clouds(x, y, 3, 3, 43);
                    return (0.7f * groove + 0.25f * fine, 0.34f + 0.12f * groove + 0.05f * fine + 0.18f * (worn - 0.5f), 0.32f + 0.2f * groove + 0.5f * (worn - 0.5f) * 0.8f);
                }
                case (int)Stuff.Mail:
                {
                    // Rings in rows, every second row shifted, each lying over the one below.
                    const int n = 8;
                    float best = 0, lit = 0;
                    for (int j = -1; j <= 2; j++)
                        for (int i = -1; i <= 1; i++)
                        {
                            float row = Mathf.Floor(y * n * 1.5f) + j - 0.5f, shift = Turn((int)Mathf.Floor(y * n * 1.5f) + j, 2) * 0.5f, cx = Mathf.Floor(x * n - shift) + i + 0.5f + shift;
                            float dx = x * n - cx, dy = (y * n * 1.5f - row) / 1.5f, d = Mathf.Sqrt(dx * dx + dy * dy), wire = Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow((d - 0.4f) / 0.13f, 2)));
                            float high = wire * (0.7f + 0.3f * Mathf.Clamp(dy * 2, -1, 1) * (i == 0 ? 1 : 0.8f));
                            if (high > best) { best = high; lit = wire; }
                        }
                    return (best, 0.17f + 0.5f * lit, 0.12f + 0.75f * lit);
                }
                case (int)Stuff.Metal:
                {
                    float brushed = Noise(x, y, 6, 90, 51) * 0.6f + Noise(x, y, 12, 128, 52) * 0.4f, spots = Clouds(x, y, 5, 5, 53), scratch = Scratches(x, y, 26, 54, 0.006f);
                    return (0.25f * brushed + 0.25f * spots - 0.4f * scratch, 0.47f + 0.1f * (brushed - 0.5f) + 0.22f * (spots - 0.5f) + 0.1f * scratch, 0.5f + 0.7f * (spots - 0.5f) + 0.3f * (brushed - 0.5f) + 0.2f * scratch);
                }
                case (int)Stuff.Hair:
                {
                    // Strands that run up and down, gathered into locks.
                    float bend = 0.035f * Mathf.Sin(y * Tau + 6 * Noise(x, y, 4, 2, 61)) + 0.02f * Mathf.Sin(y * Tau * 2 + 2);
                    float u = x + bend, strand = Noise(u, y, 52, 3, 62), fine = Noise(u, y, 110, 5, 63), lock_ = Noise(u, y, 11, 2, 64);
                    float high = 0.45f * lock_ + 0.4f * strand + 0.15f * fine;
                    return (high, 0.5f + 0.75f * (high - 0.5f), 0.5f + 0.6f * (strand - 0.5f));
                }
                case (int)Stuff.Plain: return (0, 0.5f, 0.5f);
                case (int)Stuff.Fur:
                {
                    float bend = 0.05f * Mathf.Sin(y * Tau * 2 + 5 * Noise(x, y, 5, 5, 71)), u = x + bend, tuft = Noise(u, y, 14, 7, 72), strand = Noise(u, y, 60, 9, 73);
                    float high = 0.6f * tuft + 0.4f * strand;
                    return (high, 0.5f + 0.7f * (high - 0.5f), 0.4f);
                }
                case (int)Stuff.Wood:
                {
                    // Long fibres along the board, rings that part around a knot.
                    float dx = x - 0.36f, dy = (y - 0.55f) * 0.45f, knot = Mathf.Exp(-(dx * dx + dy * dy) * 260), u = x + 0.05f * Mathf.Exp(-(dx * dx + dy * dy) * 60) * Mathf.Sign(dx) + 0.02f * Mathf.Sin(y * Tau) + 0.05f * (Noise(x, y, 3, 1, 81) - 0.5f);
                    float ring = Mathf.Abs(Mathf.Repeat(u * 9 + 0.8f * Noise(u, y, 4, 1, 82), 1) - 0.5f) * 2, fibre = Noise(u, y, 70, 3, 83), crack = Soft(0.86f, 0.97f, Noise(u, y, 26, 2, 84));
                    return (0.4f * ring + 0.35f * fibre - 0.8f * crack - 0.4f * knot, 0.5f + 0.14f * (ring - 0.5f) + 0.12f * (fibre - 0.5f) - 0.2f * crack - 0.18f * knot, 0.5f + 0.2f * (ring - 0.5f));
                }
                case (int)Stuff.Rope:
                {
                    float twist = Mathf.Repeat(x * 6 + y * 6, 1), round = Mathf.Sin(twist * Mathf.PI), straw = Noise(x + y * 0.4f, y, 40, 8, 91);
                    return (0.8f * round + 0.3f * straw, 0.33f + 0.17f * round + 0.12f * (straw - 0.5f), 0.4f);
                }
                case (int)Stuff.Bark:
                {
                    // Plates between deep furrows that run up and down.
                    var c = Cells(x + 0.04f * Mathf.Sin(y * Tau * 2), y, 9, 3, 101);
                    float furrow = Soft(0, 0.3f, c.second - c.first), rough = Clouds(x, y, 14, 6, 102, 3), moss = Soft(0.55f, 0.75f, Clouds(x, y, 3, 2, 103));
                    return (furrow + 0.45f * rough, 0.29f + 0.19f * furrow + 0.18f * (rough - 0.5f) + 0.05f * c.who + 0.03f * moss, 0.35f);
                }
                case (int)Stuff.Stone:
                {
                    float rough = Clouds(x, y, 6, 6, 111, 5), pit = Soft(0.24f, 0.08f, Cells(x, y, 16, 16, 112).first) * Soft(0.55f, 0.7f, Cells(x, y, 16, 16, 112).who), vein = Soft(0.05f, 0, Mathf.Abs(Clouds(x, y, 3, 3, 113) - 0.5f));
                    return (rough - 0.4f * pit - 0.25f * vein, 0.5f + 0.42f * (rough - 0.5f) - 0.12f * pit - 0.09f * vein, 0.4f);
                }
                case (int)Stuff.Silk:
                {
                    // Smooth, with a woven pattern that only shows in its shine.
                    float u = Mathf.Repeat(x * 4, 1) - 0.5f, v = Mathf.Repeat(y * 4, 1) - 0.5f;
                    if ((Mathf.FloorToInt(x * 4) + Mathf.FloorToInt(y * 4)) % 2 != 0) u = -u;
                    float r = Mathf.Sqrt(u * u + v * v), a = Mathf.Atan2(v, u), flower = Soft(0.03f, -0.03f, r - 0.27f - 0.09f * Mathf.Cos(a * 4)) - Soft(0.02f, -0.02f, r - 0.12f), thread = Noise(x, y, 96, 24, 121);
                    return (0.1f * thread + 0.12f * flower, 0.48f + 0.07f * flower + 0.05f * (thread - 0.5f), 0.42f + 0.4f * flower);
                }
                case (int)Stuff.Flesh:
                {
                    var c = Cells(x, y, 6, 6, 131);
                    float vein = Soft(0.09f, 0, Mathf.Abs(c.second - c.first - 0.06f * Noise(x, y, 20, 20, 132))), rot = Clouds(x, y, 4, 4, 133), pore = Cells(x, y, 24, 24, 134).first;
                    return (0.35f * vein + 0.6f * rot + 0.2f * pore, 0.5f - 0.13f * vein + 0.4f * (rot - 0.5f), 0.5f + 0.9f * (rot - 0.5f));
                }
                case Wrinkles:
                {
                    // Soft folds of cloth that is worn: long lines that lean this way and that, and stains.
                    float wx = x + 0.12f * (Clouds(x, y, 2, 2, 141, 2) - 0.5f), wy = y + 0.12f * (Clouds(x, y, 2, 2, 142, 2) - 0.5f);
                    float fold = 1 - Mathf.Abs(Noise(wx, wy, 3, 6, 143) - 0.5f) * 2, second = 1 - Mathf.Abs(Noise(wx, wy, 6, 4, 144) - 0.5f) * 2, stain = Clouds(x, y, 3, 3, 145);
                    float high = 0.65f * fold * fold + 0.35f * second * second;
                    return (high, 0.4f + 0.12f * high + 0.24f * (stain - 0.5f), 0.5f);
                }
                case Dents:
                {
                    var c = Cells(x, y, 5, 5, 151);
                    float dent = Soft(0.42f, 0, c.first) * Soft(0.4f, 1, c.who), rust = Soft(0.52f, 0.72f, Clouds(x, y, 4, 4, 152)), scratch = Scratches(x, y, 14, 153, 0.008f);
                    return (-0.9f * dent - 0.25f * scratch, 0.52f - 0.05f * dent - 0.16f * rust + 0.1f * scratch, 0.55f - 0.4f * rust + 0.2f * scratch);
                }
                case Creases:
                {
                    float wx = x + 0.1f * (Clouds(x, y, 3, 3, 161, 2) - 0.5f), wy = y + 0.1f * (Clouds(x, y, 3, 3, 162, 2) - 0.5f);
                    float crease = Soft(0.07f, 0, Mathf.Abs(Noise(wx, wy, 4, 7, 163) - 0.5f)), patch = Clouds(x, y, 3, 3, 164);
                    return (-0.6f * crease + 0.4f * patch, 0.5f - 0.08f * crease + 0.24f * (patch - 0.5f), 0.5f + 0.6f * (patch - 0.5f));
                }
                default:
                {
                    var c = Cells(x + 0.06f * (Clouds(x, y, 5, 5, 171, 3) - 0.5f), y + 0.06f * (Clouds(x, y, 5, 5, 172, 3) - 0.5f), 4, 4, 173);
                    float crack = Soft(0.055f, 0, c.second - c.first) * Soft(0.35f, 0.6f, Clouds(x, y, 3, 3, 174, 2)), patch = Clouds(x, y, 3, 3, 175);
                    return (-0.8f * crack + 0.5f * patch, 0.5f - 0.2f * crack + 0.3f * (patch - 0.5f) + 0.05f * (c.who - 0.5f), 0.5f + 0.4f * (patch - 0.5f));
                }
            }
        }

        /// How steep each tile is drawn.
        static readonly float[] Steep = { 1.1f, 2.2f, 2.4f, 2.4f, 3.6f, 1.6f, 3.4f, 0, 3.6f, 2.6f, 3, 4.6f, 4, 0.9f, 3.4f, 6, 4.5f, 4.5f, 5 };

        public static Texture2DArray Make()
        {
            var made = new Texture2DArray(Size, Size, Count, TextureFormat.RGBA32, true, true) { name = "Grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            for (int slice = 0; slice < Count; slice++)
            {
                var high = new float[Size * Size]; var light = new float[Size * Size]; var shine = new float[Size * Size];
                int which = slice;
                Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) (high[y * Size + x], light[y * Size + x], shine[y * Size + x]) = At(which, (x + 0.5f) / Size, (y + 0.5f) / Size); });
                float mean = 0;
                foreach (float l in light) mean += l / light.Length;
                var pixels = new Color32[Size * Size];
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        float H(int a, int b) => high[Turn(y + b, Size) * Size + Turn(x + a, Size)];
                        var n = new Vector3((H(-1, 0) - H(1, 0)) * Steep[slice], (H(0, -1) - H(0, 1)) * Steep[slice], 1).normalized;
                        int i = y * Size + x;
                        pixels[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, Mathf.Clamp01(light[i] - mean + 0.5f), Mathf.Clamp01(shine[i]));
                    }
                made.SetPixels32(pixels, slice);
            }
            made.Apply(true, false);
            return map = made;
        }
    }
}
