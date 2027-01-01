using UnityEngine;

namespace ProtectTheKing
{
    /// The sorts of ordinary jungle. Mixed: as the forest was planted.
    public enum Wood { Mixed, Firs, Birches, Ferns, Dead, Mossy, Thorns, Willows }

    /// The jungle between the places of Realms is not the same everywhere: it changes over a hundred metres and more from one wood into the next, each with its own trees, undergrowth,
    /// ground, fog and moonlight, and lies elsewhere on every journey. Quieter than the places, so that those stay something special.
    /// The trunks stand where they were planted, so everybody walks round them as before; ForestRenderer asks here what to draw on them.
    public static class Woods
    {
        /// What stands on a trunk, or where a bush was: a model of the terrain, or a shape made in code; its share; how wide and high beside the old one; its paint (170 is unchanged).
        struct Stand
        {
            public int model; public Growth shape; public float share, wide, high; public Color32 paint;
        }
        sealed class Kind
        {
            /// What the light of the night is multiplied with here.
            public Color fog, sky, moon; public float light = 1, thick = 1;
            /// What the colour of the ground is multiplied with, how wet it is, and what lies on it: leaves, needles, stones, moss.
            public Color soil = new Color(1, 1, 1, 0.1f); public Vector4 litter;
            /// How little grass there is: 0 as everywhere, 1 none.
            public float bare;
            public Stand[] trunks, low;
        }

        // Numbers of the terrain's models, see ForestBuilder.
        const int Oak = 0, Tall = 1, Lush = 2, Twisted = 3, BigLeaf = 5, Bush = 7, Clump = 9, Stubs = 11, Shrub = 12, Ivy = 16, Branch = 17, Snag = 27, SnagB = 28;
        const int Own = -1, Nothing = -2;

        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);
        static Stand Is(int model, float share, byte r = 170, byte g = 170, byte b = 170, float wide = 1, float high = 1) => new Stand { model = model, share = share, paint = new Color32(r, g, b, 255), wide = wide, high = high };
        static Stand Is(Growth shape, float share, float wide = 1, float high = 1) => new Stand { model = Own, shape = shape, share = share, wide = wide, high = high };

        static readonly Kind[] kinds =
        {
            new Kind { fog = C(1, 1, 1), sky = C(1, 1, 1), moon = C(1, 1, 1) },
            // Tall dark firs: hardly anything grows below them, and the needles swallow every step.
            new Kind
            {
                fog = C(0.80f, 0.98f, 1.12f), sky = C(0.78f, 0.95f, 1.06f), moon = C(0.85f, 0.96f, 1), light = 0.65f, thick = 1.04f, soil = C(0.86f, 0.76f, 0.70f, 0.06f), litter = new Vector4(0.05f, 1, 0.05f, 0.1f), bare = 0.6f,
                trunks = new[] { Is(Growth.Fir, 0.8f), Is(Tall, 0.12f, 92, 125, 128, 0.8f, 1.1f), Is(Snag, 0.08f) },
                low = new[] { Is(Nothing, 0.62f), Is(Stubs, 0.2f, 130, 135, 120), Is(Growth.MossRock, 0.1f, 0.8f, 0.7f), Is(Growth.Fern, 0.08f, 0.7f, 0.7f) }
            },
            // Pale birches: light, open, and golden leaves on the ground.
            new Kind
            {
                fog = C(1.10f, 1.10f, 1.04f), sky = C(1.12f, 1.12f, 1.08f), moon = C(1, 1, 0.98f), light = 1.5f, thick = 0.95f, soil = C(1.14f, 1.02f, 0.78f, 0.08f), litter = new Vector4(1, 0, 0.1f, 0.1f), bare = 0,
                trunks = new[] { Is(Growth.Birch, 0.88f), Is(Oak, 0.12f, 225, 170, 80, 0.8f, 0.9f) },
                low = new[] { Is(Nothing, 0.34f), Is(Shrub, 0.5f, 215, 180, 90), Is(Growth.Fern, 0.08f, 0.6f, 0.6f), Is(Stubs, 0.08f, 190, 170, 110) }
            },
            // Fern to the belt under broad crowns.
            new Kind
            {
                fog = C(0.90f, 1.10f, 0.94f), sky = C(0.92f, 1.08f, 0.96f), moon = C(0.92f, 1, 0.9f), light = 0.95f, thick = 1.1f, soil = C(0.78f, 0.98f, 0.66f, 0.25f), litter = new Vector4(0.35f, 0, 0, 0.9f), bare = 0.35f,
                trunks = new[] { Is(Oak, 0.6f, 120, 185, 100), Is(Tall, 0.34f, 120, 180, 105), Is(SnagB, 0.06f) },
                low = new[] { Is(Growth.Fern, 0.84f), Is(BigLeaf, 0.04f, 120, 180, 95), Is(Nothing, 0.12f) }
            },
            // Dead and dry: nothing but wood that creaks.
            new Kind
            {
                fog = C(1.14f, 1.00f, 0.86f), sky = C(1.08f, 1.00f, 0.92f), moon = C(1, 0.94f, 0.82f), light = 1.15f, thick = 0.98f, soil = C(1.16f, 1.02f, 0.88f, 0), litter = new Vector4(0.2f, 0.1f, 0.75f, 0), bare = 0.8f,
                trunks = new[] { Is(Growth.BareTree, 0.62f), Is(Snag, 0.2f), Is(SnagB, 0.18f) },
                low = new[] { Is(Nothing, 0.56f), Is(Stubs, 0.26f, 215, 180, 135), Is(Branch, 0.18f, 195, 165, 130) }
            },
            // Very old, moss on everything, and vines that hang down.
            new Kind
            {
                fog = C(0.80f, 1.06f, 0.84f), sky = C(0.78f, 1.00f, 0.82f), moon = C(0.8f, 1, 0.8f), light = 0.55f, thick = 1.26f, soil = C(0.62f, 0.86f, 0.52f, 0.45f), litter = new Vector4(0.1f, 0, 0.1f, 1), bare = 0.45f,
                trunks = new[] { Is(Growth.MossOak, 0.68f), Is(Oak, 0.26f, 84, 128, 66), Is(SnagB, 0.06f, 110, 150, 90) },
                low = new[] { Is(Growth.MossRock, 0.34f), Is(Growth.Fern, 0.22f, 0.8f, 0.8f), Is(Bush, 0.1f, 95, 140, 75), Is(Nothing, 0.34f) }
            },
            // Thorns as high as a man, and crooked trees among them.
            new Kind
            {
                fog = C(1.10f, 0.92f, 1.00f), sky = C(1.04f, 0.92f, 1.04f), moon = C(1, 0.86f, 0.9f), light = 0.85f, thick = 1.12f, soil = C(0.82f, 0.70f, 0.70f, 0.1f), litter = new Vector4(0.5f, 0, 0.3f, 0.1f), bare = 0.65f,
                trunks = new[] { Is(Growth.BareTree, 0.52f, 1.1f, 0.8f), Is(Oak, 0.36f, 128, 84, 92, 0.9f, 0.85f), Is(Twisted, 0.12f, 120, 92, 98) },
                low = new[] { Is(Growth.Thorns, 0.8f), Is(Nothing, 0.2f) }
            },
            // Willows over wet ground, reeds, and pale damp air.
            new Kind
            {
                fog = C(0.94f, 1.05f, 1.06f), sky = C(0.96f, 1.04f, 1.06f), moon = C(0.9f, 1, 1), light = 1, thick = 1.2f, soil = C(0.72f, 0.80f, 0.62f, 0.85f), litter = new Vector4(0.15f, 0, 0, 0.4f), bare = 0.4f,
                trunks = new[] { Is(Growth.Willow, 0.74f), Is(Oak, 0.18f, 135, 160, 105), Is(SnagB, 0.08f) },
                low = new[] { Is(Growth.Sedge, 0.72f), Is(Clump, 0.06f, 130, 160, 100), Is(Nothing, 0.22f) }
            }
        };

        // ---- Where they lie

        const int Many = 8, Cells = 128, Squares = 7;
        const float Land = 2000, Cell = Land / Cells, Square = Land / Squares;
        /// Metres over which two of them mix.
        const float Mixing = 62;
        static readonly float[] shares = new float[Cells * Cells * Many];
        static bool grown;

        /// Lays the woods over the land. Around the castle and the village the forest stays as it was planted.
        internal static void Grow(int seed)
        {
            var dice = new System.Random(seed * 31 + 5);
            const int wide = Squares + 2;
            var middle = new Vector2[wide * wide]; var kind = new int[wide * wide];
            for (int z = 0; z < wide; z++)
                for (int x = 0; x < wide; x++)
                {
                    int i = z * wide + x;
                    middle[i] = new Vector2((x - 1 + 0.12f + 0.76f * (float)dice.NextDouble()) * Square, (z - 1 + 0.12f + 0.76f * (float)dice.NextDouble()) * Square);
                    // Never beside one of its own sort.
                    bool Beside(int k) => x > 0 && kind[i - 1] == k || z > 0 && (kind[i - wide] == k || x > 0 && kind[i - wide - 1] == k || x + 1 < wide && kind[i - wide + 1] == k);
                    do kind[i] = dice.Next(Many); while (Beside(kind[i]));
                }
            float drift = (float)dice.NextDouble() * 500;
            for (int z = 0; z < Cells; z++)
                for (int x = 0; x < Cells; x++)
                {
                    var at = new Vector2((x + 0.5f) * Cell, (z + 0.5f) * Cell);
                    // No border is a straight line.
                    var bent = at + new Vector2(Mathf.PerlinNoise(at.x / 130 + drift, at.y / 130) - 0.5f, Mathf.PerlinNoise(at.x / 130, at.y / 130 + drift + 70) - 0.5f) * 190;
                    int cx = Mathf.Clamp((int)(at.x / Square) + 1, 1, Squares), cz = Mathf.Clamp((int)(at.y / Square) + 1, 1, Squares), own = (z * Cells + x) * Many;
                    float least = float.MaxValue;
                    for (int k = 0; k < 9; k++) least = Mathf.Min(least, (middle[(cz - 1 + k / 3) * wide + cx - 1 + k % 3] - bent).magnitude);
                    for (int k = 0; k < Many; k++) shares[own + k] = 0;
                    float sum = 0;
                    for (int k = 0; k < 9; k++)
                    {
                        int i = (cz - 1 + k / 3) * wide + cx - 1 + k % 3;
                        float w = Mathf.Exp((least - (middle[i] - bent).magnitude) / Mixing); w *= w * w > 0.0001f ? 1 : 0;
                        shares[own + kind[i]] += w; sum += w;
                    }
                    float home = Mathf.Max(1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(185, 300, Vector2.Distance(at, new Vector2(1570, 1700)))), 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(185, 300, Vector2.Distance(at, new Vector2(430, 330)))));
                    for (int k = 0; k < Many; k++) shares[own + k] = shares[own + k] / sum * (1 - home) + (k == 0 ? home : 0);
                }
            grown = true;
        }

        /// How much of a wood there is at a place, 0 to 1.
        public static float ShareOf(Wood wood, Vector3 at) => Share((int)wood, at.x, at.z);
        static float Share(int kind, float px, float pz)
        {
            if (!grown) return kind == 0 ? 1 : 0;
            float x = Mathf.Clamp(px / Cell - 0.5f, 0, Cells - 1.001f), z = Mathf.Clamp(pz / Cell - 0.5f, 0, Cells - 1.001f);
            int i = ((int)z * Cells + (int)x) * Many + kind; x -= (int)x; z -= (int)z;
            return Mathf.Lerp(Mathf.Lerp(shares[i], shares[i + Many], x), Mathf.Lerp(shares[i + Cells * Many], shares[i + Cells * Many + Many], x), z);
        }

        /// So much of the grass, which costs more corners than all the trees, the undergrowth replaces everywhere.
        const float Hides = 0.4f;
        /// How little grass there is at a place.
        internal static float Bare(Vector3 at) { float sum = 0; for (int k = 0; k < Many; k++) sum += Share(k, at.x, at.z) * Mathf.Max(Hides, kinds[k].bare); return sum; }

        // ---- What stands in them

        /// The wood a single plant belongs to: in groves and gaps, not evenly mixed.
        internal static Wood Of(Vector3 at)
        {
            if (!grown) return Wood.Mixed;
            float px = at.x + (Mathf.PerlinNoise(at.x * 0.06f + 90, at.z * 0.06f) - 0.5f) * 70, pz = at.z + (Mathf.PerlinNoise(at.x * 0.06f, at.z * 0.06f + 90) - 0.5f) * 70, dice = RealmPainter.Chance(at, 21);
            for (int k = 0; k < Many; k++) { dice -= Share(k, px, pz); if (dice <= 0) return (Wood)k; }
            return Wood.Mixed;
        }

        /// The soft undergrowth, which is another one in each wood. Stones, humps, great roots and the reeds along the water stay what they are.
        static bool Soft(int model) => model >= BigLeaf && model <= Bush || model == Clump || model == Stubs || model == Shrub || model == Branch;

        /// What is drawn for a tree or bush of the terrain. shape is null for one of the terrain's models. False: nothing.
        internal static bool Turn(Vector3 at, bool trunk, ref int model, ref Color32 paint, ref float wide, ref float high, out Growth? shape)
        {
            shape = null;
            if (!grown || !trunk && !Soft(model) && model != Ivy) return true;
            int kind = (int)Of(at);
            if (kind == 0) return true;
            if (model == Ivy) return kind == (int)Wood.Ferns;
            float pick = RealmPainter.Chance(at, 22);
            var stands = trunk ? kinds[kind].trunks : kinds[kind].low;
            var one = stands[stands.Length - 1];
            foreach (var s in stands) { pick -= s.share; if (pick <= 0) { one = s; break; } }
            if (one.model == Nothing) return false;
            // The great trees of the forest may stand high above the others, but a shape made for this wood keeps within its measure.
            if (one.model == Own)
            {
                shape = one.shape; float free = trunk ? RealmGround.Road(at) : 9;
                if (!trunk) { float size = Mathf.Lerp(0.7f, 1.35f, RealmPainter.Chance(at, 23)); wide = high = size; }
                else { wide = Mathf.Clamp(wide, 0.35f, 1.4f) * Mathf.Lerp(0.72f, 1, Mathf.InverseLerp(3.5f, 7, free)); high = Mathf.Clamp(high, 0.35f, 1.5f); }
            }
            else { model = one.model; paint = one.paint; }
            wide *= one.wide; high *= one.high;
            return true;
        }

        // ---- Their light

        static readonly float[] now = new float[Many], to = new float[Many];
        static float looksAt;
        /// What the light and the fog of the night are multiplied with where the eye is.
        internal static Color Fog { get; private set; } = Color.white;
        internal static Color Sky { get; private set; } = Color.white;
        internal static Color Moon { get; private set; } = Color.white;
        internal static float Light { get; private set; } = 1;
        internal static float Thick { get; private set; } = 1;
        internal static bool Changed { get; private set; }

        internal static void Look(Vector3 from, bool jumped)
        {
            Changed = false;
            if (!grown) return;
            if (Time.time >= looksAt || jumped) { looksAt = Time.time + 0.3f; for (int k = 0; k < Many; k++) to[k] = Share(k, from.x, from.z); }
            float most = 0, step = jumped ? 1 : 1 - Mathf.Exp(-0.5f * Time.deltaTime);
            for (int k = 0; k < Many; k++) { float d = to[k] - now[k]; most = Mathf.Max(most, Mathf.Abs(d)); now[k] += d * step; }
            if (most < 0.004f && !jumped) return;
            Changed = true;
            Color fog = default, sky = default, moon = default; float light = 0, thick = 0, sum = 0;
            for (int k = 0; k < Many; k++) { var w = kinds[k]; float s = now[k]; sum += s; fog += w.fog * s; sky += w.sky * s; moon += w.moon * s; light += w.light * s; thick += Mathf.Log(w.thick) * s; }
            if (sum <= 0) return;
            Fog = fog / sum; Sky = sky / sum; Moon = moon / sum; Light = light / sum; Thick = Mathf.Exp(thick / sum);
        }

        internal static void Forget()
        {
            System.Array.Clear(now, 0, Many); System.Array.Clear(to, 0, Many);
            Fog = Sky = Moon = Color.white; Light = Thick = 1; Changed = grown = false; looksAt = 0;
        }

        /// The wood with the greatest share where the eye is, for tests.
        public static string Tell() { int best = 0; for (int k = 1; k < Many; k++) if (now[k] > now[best]) best = k; return (Wood)best + " " + now[best].ToString("0.00"); }

        // ---- Their ground

        static readonly int Tint = Shader.PropertyToID("_GroundTint"), Lies = Shader.PropertyToID("_GroundKinds");

        /// The terrain reads its colour, its wetness and what lies about from two pictures of the whole land. For this journey it gets copies in which the woods are painted:
        /// that costs nothing while playing. Returns what has to be destroyed at the end.
        internal static Object[] Paint(Terrain land)
        {
            var usual = land != null ? land.materialTemplate : null;
            if (!grown || usual == null || !usual.HasProperty(Tint) || usual.GetTexture(Tint) == null || usual.GetTexture(Lies) == null) return new Object[0];
            var tint = Copy(usual.GetTexture(Tint)); var lies = Copy(usual.GetTexture(Lies));
            Repaint(tint, (Color32 c, Kind w) => new Vector4(c.r * w.soil.r, c.g * w.soil.g, c.b * w.soil.b, Mathf.Lerp(c.a, w.soil.a * 255, 0.6f)));
            Repaint(lies, (Color32 c, Kind w) => Vector4.Lerp(new Vector4(c.r, c.g, c.b, c.a), w.litter * 255, 0.8f));
            var own = new Material(usual) { name = "Ground of this journey", hideFlags = HideFlags.HideAndDontSave };
            own.SetTexture(Tint, tint); own.SetTexture(Lies, lies);
            land.materialTemplate = own;
            return new Object[] { own, tint, lies };
        }

        static Texture2D Copy(Texture from)
        {
            var place = RenderTexture.GetTemporary(from.width, from.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            var before = RenderTexture.active;
            Graphics.Blit(from, place);
            RenderTexture.active = place;
            var copy = new Texture2D(from.width, from.height, TextureFormat.RGBA32, false, true) { name = from.name + " of this journey", wrapMode = from.wrapMode, filterMode = from.filterMode, hideFlags = HideFlags.HideAndDontSave };
            copy.ReadPixels(new Rect(0, 0, from.width, from.height), 0, 0, false);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(place);
            return copy;
        }

        static void Repaint(Texture2D picture, System.Func<Color32, Kind, Vector4> how)
        {
            var dots = picture.GetPixelData<Color32>(0);
            int wide = picture.width, high = picture.height; float dot = Land / wide;
            for (int z = 0; z < high; z++)
                for (int x = 0; x < wide; x++)
                {
                    int i = z * wide + x; float px = (x + 0.5f) * dot, pz = (z + 0.5f) * dot, had = Share(0, px, pz);
                    if (had > 0.98f) continue;
                    var c = dots[i]; Vector4 sum = new Vector4(c.r, c.g, c.b, c.a) * had;
                    for (int k = 1; k < Many; k++) { float s = Share(k, px, pz); if (s > 0.004f) sum += how(c, kinds[k]) * s; }
                    dots[i] = new Color32((byte)Mathf.Clamp(sum.x, 0, 255), (byte)Mathf.Clamp(sum.y, 0, 255), (byte)Mathf.Clamp(sum.z, 0, 255), (byte)Mathf.Clamp(sum.w, 0, 255));
                }
            picture.Apply(false, true);
        }
    }
}
