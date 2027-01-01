using UnityEngine;

namespace ProtectTheKing
{
    /// The pictures on the signs of the castle and on its plan.
    enum WayPicture { None, Crown, Gate, Horseshoe, Hammer, Pot, Bed, Cross, Tower, Swords, Scales, Barrel, Leaf, Mug, Wheel, Grave }

    /// Letters and pictures as somebody with a broad brush paints them on a board. Drawn once by numbers into one picture of 1024 x 512 dots, because a phone does not have the fonts of a computer.
    static class WayLetters
    {
        const int Wide = 1024, High = 512, Letter = 64, Picture = 128, Lowest = 384; // the letters lie in two rows above the pictures
        const float Base = 0.17f, Tall = 0.66f; // where a letter stands in its square, and how high it is there

        static Texture2D all;
        static readonly Sprite[] sprites = new Sprite[16];

        internal static Texture2D Map { get { if (all == null) Draw(); return all; } }

        /// For the plan on the screen.
        internal static Sprite Of(WayPicture what)
        {
            int i = (int)what;
            if (sprites[i] == null) { sprites[i] = Sprite.Create(Map, new Rect((i % 8) * Picture, i / 8 * Picture, Picture, Picture), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect); sprites[i].hideFlags = HideFlags.HideAndDontSave; }
            return sprites[i];
        }

        internal static Rect Place(WayPicture what) => new Rect((int)what % 8 * Picture / (float)Wide, (int)what / 8 * Picture / (float)High, Picture / (float)Wide, Picture / (float)High);
        /// A spot without any paint.
        internal static Vector2 Empty => new Vector2(0.5f * Picture / Wide, 0.5f * Picture / High);

        /// Where a letter lies in the picture, cut to its own width, and how wide it is when it is one unit high. The cut reaches over the letter above and below.
        internal static Rect Place(char c, out float wide, out float low, out float high)
        {
            int i = char.ToUpperInvariant(c) - 'A';
            low = -Base / Tall; high = (1 - Base) / Tall;
            if (i < 0 || i > 25) { wide = 0.42f; return new Rect(Empty, Vector2.zero); }
            wide = Width(i) + Gap;
            float share = wide * Tall;
            return new Rect((i % 16 * Letter + (0.5f - share * 0.5f) * Letter) / Wide, (float)(Lowest + i / 16 * Letter) / High, share * Letter / Wide, (float)Letter / High);
        }
        const float Gap = 0.17f;

        /// How long a word is when its letters are one unit high.
        internal static float Length(string word) { float sum = 0; foreach (char c in word) { Place(c, out float wide, out _, out _); sum += wide; } return sum; }

        // Strokes from corner to corner; | begins a new one. x is measured from the left edge of the letter, its height is 1.
        static readonly string[] letters =
        {
            "0,0,.36,1,.72,0|.13,.34,.6,.34", "0,0,0,1,.3,1,.48,.9,.5,.74,.44,.6,.28,.54,0,.54|.28,.54,.5,.46,.58,.28,.5,.1,.32,0,0,0", ".66,.82,.52,.96,.34,1,.14,.88,.02,.66,0,.45,.06,.2,.2,.04,.38,0,.54,.05,.68,.18", "0,0,0,1,.3,1,.52,.88,.66,.64,.66,.38,.54,.14,.32,0,0,0",
            ".54,1,0,1,0,0,.56,0|0,.53,.42,.53", ".54,1,0,1,0,0|0,.53,.42,.53", ".66,.82,.52,.96,.34,1,.14,.88,.02,.66,0,.45,.06,.2,.2,.04,.38,0,.56,.05,.68,.16,.68,.44,.42,.44", "0,0,0,1|.62,0,.62,1|0,.53,.62,.53",
            "0,0,0,1", ".36,1,.36,.2,.26,.03,.1,0,0,.06", "0,0,0,1|.58,1,0,.44|.2,.62,.62,0", "0,1,0,0,.52,0", "0,0,.08,1,.42,.28,.76,1,.84,0", "0,0,0,1,.62,0,.62,1",
            ".36,1,.14,.88,.02,.66,0,.45,.07,.18,.2,.04,.36,0,.54,.06,.67,.22,.72,.5,.68,.72,.56,.92,.36,1", "0,0,0,1,.32,1,.52,.9,.56,.72,.5,.54,.32,.45,0,.45", ".36,1,.14,.88,.02,.66,0,.45,.07,.18,.2,.04,.36,0,.54,.06,.67,.22,.72,.5,.68,.72,.56,.92,.36,1|.42,.24,.76,-.08", "0,0,0,1,.32,1,.5,.9,.55,.74,.5,.58,.32,.5,0,.5|.28,.5,.62,0",
            ".54,.84,.42,.97,.26,1,.1,.94,.02,.78,.08,.62,.28,.52,.48,.42,.56,.26,.48,.07,.28,0,.1,.04,0,.18", "0,1,.66,1|.33,1,.33,0", "0,1,0,.3,.1,.07,.32,0,.52,.07,.62,.3,.62,1", "0,1,.34,0,.68,1", "0,1,.24,0,.48,.84,.72,0,.96,1", "0,1,.66,0|.64,1,.02,0",
            "0,1,.33,.5,.66,1|.33,.5,.33,0", ".02,1,.62,1,0,0,.64,0"
        };

        // From -1 to 1 both ways. A stroke that begins with * is a shape that is filled.
        static readonly string[] pictures =
        {
            "", "*-.72,-.5,.72,-.5,.86,.5,.4,.02,0,.72,-.4,.02,-.86,.5|-.7,-.72,.7,-.72", // crown
            "-.7,-.8,-.7,.2,-.5,.58,0,.78,.5,.58,.7,.2,.7,-.8|-.35,-.8,-.35,.6|0,-.8,0,.7|.35,-.8,.35,.6|-.7,-.3,.7,-.3|-.7,.2,.7,.2", // gate
            "-.34,-.8,-.66,-.2,-.66,.3,-.4,.7,0,.84,.4,.7,.66,.3,.66,-.2,.34,-.8|-.5,-.8,-.18,-.8|.5,-.8,.18,-.8", // horseshoe
            "*-.66,.34,.3,.34,.66,.5,.3,.8,-.66,.8|-.12,.34,-.12,-.16|*-.8,-.24,.84,-.24,.3,-.5,.22,-.66,.44,-.86,-.44,-.86,-.22,-.66,-.3,-.44", // hammer over an anvil
            "*-.66,.22,.66,.22,.72,-.2,.5,-.62,-.5,-.62,-.72,-.2|-.84,.28,.84,.28|-.4,-.6,-.52,-.88|.4,-.6,.52,-.88|-.24,.5,-.14,.66,-.24,.86|.16,.5,.26,.66,.16,.86", // pot
            "-.86,.56,-.86,-.66|.86,0,.86,-.66|*-.86,-.02,.86,-.02,.86,-.36,-.86,-.36|*-.7,.08,-.24,.08,-.2,.34,-.66,.34", // bed
            "0,.86,0,-.86|-.5,.34,.5,.34", // cross
            "*-.36,-.86,.36,-.86,.36,.3,-.36,.3|*-.56,.3,.56,.3,.56,.82,.3,.82,.3,.6,.14,.6,.14,.82,-.14,.82,-.14,.6,-.3,.6,-.3,.82,-.56,.82", // tower
            "-.74,.8,.56,-.56|.74,.8,-.56,-.56|.24,-.64,.64,-.24|-.24,-.64,-.64,-.24|.56,-.56,.78,-.78|-.56,-.56,-.78,-.78", // swords
            "0,.8,0,-.74|-.7,.52,.7,.52|-.36,-.78,.36,-.78|-.7,.5,-.94,-.06|-.7,.5,-.44,-.06|.7,.5,.94,-.06|.7,.5,.44,-.06|*-.96,-.06,-.42,-.06,-.54,-.28,-.84,-.28|*.96,-.06,.42,-.06,.54,-.28,.84,-.28", // scales
            "-.42,-.82,-.62,-.3,-.62,.3,-.42,.82,.42,.82,.62,.3,.62,-.3,.42,-.82,-.42,-.82|-.6,.36,.6,.36|-.6,-.36,.6,-.36|0,.82,0,-.82", // barrel
            "*-.62,-.5,-.66,.1,-.4,.5,.1,.74,.74,.8,.72,.2,.48,-.22,.08,-.5,-.34,-.6|-.84,-.86,-.5,-.48", // leaf
            "*-.6,.44,.3,.44,.24,-.78,-.54,-.78|.3,.28,.66,.24,.74,-.1,.62,-.44,.28,-.5|-.58,.6,-.3,.74,0,.62,.28,.72", // mug
            "0,.84,.42,.73,.73,.42,.84,0,.73,-.42,.42,-.73,0,-.84,-.42,-.73,-.73,-.42,-.84,0,-.73,.42,-.42,.73,0,.84|0,-.8,0,.8|-.8,0,.8,0|-.56,-.56,.56,.56|-.56,.56,.56,-.56", // wheel
            "*-.5,-.7,-.5,.36,-.34,.68,0,.82,.34,.68,.5,.36,.5,-.7|-.82,-.76,.82,-.76" // grave
        };

        static float Width(int letter)
        {
            if (widths[letter] > 0) return widths[letter];
            float most = 0.04f;
            foreach (var line in letters[letter].Split('|')) { var n = Read(line); for (int i = 0; i < n.Length; i += 2) most = Mathf.Max(most, n[i]); }
            return widths[letter] = most;
        }
        static readonly float[] widths = new float[26];

        static float[] Read(string line) { var parts = line.TrimStart('*').Split(','); var n = new float[parts.Length]; for (int i = 0; i < n.Length; i++) n[i] = float.Parse(parts[i], System.Globalization.CultureInfo.InvariantCulture); return n; }

        static void Draw()
        {
            all = new Texture2D(Wide, High, TextureFormat.Alpha8, true) { name = "Sign Letters", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4, hideFlags = HideFlags.HideAndDontSave };
            var dots = new byte[Wide * High];
            for (int i = 0; i < letters.Length; i++)
            {
                float wide = Width(i), shift = 0.5f - wide * Tall * 0.5f;
                foreach (var line in letters[i].Split('|'))
                {
                    var n = Read(line);
                    for (int k = 0; k < n.Length; k += 2) { n[k] = (shift + n[k] * Tall) * Letter; n[k + 1] = (Base + n[k + 1] * Tall) * Letter; }
                    Stroke(dots, i % 16 * Letter, Lowest + i / 16 * Letter, Letter, n, 4.6f, 0.52f);
                }
            }
            for (int i = 1; i < pictures.Length; i++)
                foreach (var line in pictures[i].Split('|'))
                {
                    var n = Read(line);
                    for (int k = 0; k < n.Length; k++) n[k] = (n[k] * 0.84f * 0.5f + 0.5f) * Picture;
                    if (line[0] == '*') Fill(dots, i % 8 * Picture, i / 8 * Picture, n);
                    else Stroke(dots, i % 8 * Picture, i / 8 * Picture, Picture, n, 5, 0.8f);
                }
            var mips = all.GetPixelData<byte>(0);
            mips.CopyFrom(dots);
            all.Apply(true, true);
        }

        /// The brush is broad and held aslant: strokes falling to the right are thick, rising ones thin.
        static void Stroke(byte[] dots, int left, int low, int size, float[] n, float half, float thin)
        {
            const float Cos = 0.819f, Sin = 0.574f;
            for (int k = 0; k + 3 < n.Length; k += 2)
            {
                float ax = n[k], ay = n[k + 1], bx = n[k + 2], by = n[k + 3];
                int x0 = Mathf.Max(0, (int)(Mathf.Min(ax, bx) - half - 1)), x1 = Mathf.Min(size - 1, (int)(Mathf.Max(ax, bx) + half + 1)), y0 = Mathf.Max(0, (int)(Mathf.Min(ay, by) - half - 1)), y1 = Mathf.Min(size - 1, (int)(Mathf.Max(ay, by) + half + 1));
                // Along the brush a dot lies as it is, across it counts as farther away.
                float u0 = ax * Cos + ay * Sin, v0 = (ay * Cos - ax * Sin) / thin, du = bx * Cos + by * Sin - u0, dv = (by * Cos - bx * Sin) / thin - v0, all2 = Mathf.Max(1e-4f, du * du + dv * dv);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float px = x + 0.5f, py = y + 0.5f, u = px * Cos + py * Sin - u0, v = (py * Cos - px * Sin) / thin - v0, t = Mathf.Clamp01((u * du + v * dv) / all2);
                        float off = Mathf.Sqrt((u - t * du) * (u - t * du) + (v - t * dv) * (v - t * dv));
                        Put(dots, left + x, low + y, half - off + 0.5f);
                    }
            }
        }

        static void Fill(byte[] dots, int left, int low, float[] n)
        {
            for (int y = 0; y < Picture; y++)
                for (int x = 0; x < Picture; x++)
                {
                    int hits = 0;
                    for (int s = 0; s < 4; s++) // four looks at each dot make a soft edge
                    {
                        float px = x + 0.25f + 0.5f * (s & 1), py = y + 0.25f + 0.5f * (s >> 1);
                        bool inside = false;
                        for (int i = 0, j = n.Length - 2; i < n.Length; j = i, i += 2) if (n[i + 1] > py != n[j + 1] > py && px < (n[j] - n[i]) * (py - n[i + 1]) / (n[j + 1] - n[i + 1]) + n[i]) inside = !inside;
                        if (inside) hits++;
                    }
                    if (hits > 0) Put(dots, left + x, low + y, hits * 0.25f);
                }
        }

        static void Put(byte[] dots, int x, int y, float much) { int i = y * Wide + x; byte now = (byte)(Mathf.Clamp01(much) * 255); if (now > dots[i]) dots[i] = now; }
    }
}
