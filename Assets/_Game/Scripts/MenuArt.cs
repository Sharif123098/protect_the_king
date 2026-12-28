using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// The small signs on buttons.
    enum Crest { None, Crown, Banner, Shield, Moon, Wheel, Horn, Mute, Door, Tower, Again, Aim, Picture, Tick, Coin, Flask }

    /// What all buttons and boards are made of: a plate with cut corners, a forged golden frame, a glow and the signs. Everything is drawn once by numbers into one picture, so that a whole menu is a single draw.
    static class MenuArt
    {
        const int Wide = 512, High = 256, Plate = 96, Out = 12, Halo = 128, Icon = 64;
        const float Notch = 15;

        /// Units that the frame and the glow reach over the edge of a plate.
        internal const float Rim = Out / 2f, Reach = 22;

        static Texture2D all;
        static Sprite fill, frame, glow, sheen;
        static readonly Sprite[] crests = new Sprite[16];

        /// Grey, for any colour.
        internal static Sprite Fill { get { Ready(); return fill; } }
        /// Golden, with its shadow.
        internal static Sprite Frame { get { Ready(); return frame; } }
        internal static Sprite Glow { get { Ready(); return glow; } }
        /// A slanting band of light.
        internal static Sprite Sheen { get { Ready(); return sheen; } }
        internal static Sprite Of(Crest sign) { Ready(); return sign == Crest.None ? null : crests[(int)sign]; }

        static void Ready()
        {
            if (all != null) return;
            all = new Texture2D(Wide, High, TextureFormat.RGBA32, false) { name = "Menu Art", wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var dots = new Color32[Wide * High];
            int framed = Plate + Out * 2;
            fill = Tile(dots, 0, 0, Plate, 40, Filled);
            frame = Tile(dots, 100, 0, framed, 40 + Out, (x, y) => Forged(x - Out, y - Out));
            glow = Tile(dots, 224, 0, Halo, 60, Glowing);
            sheen = Tile(dots, 356, 0, 64, 0, (x, y) => { float k = Mathf.Clamp01(1 - Mathf.Abs((x - 32 - (y - 32) * 0.35f) / 20)); return new Color(1, 1, 1, k * k * (3 - 2 * k)); });
            for (int i = 1; i < crests.Length; i++)
            {
                var sign = (Crest)i;
                crests[i] = Tile(dots, (i - 1) % 8 * Icon, 128 + (i - 1) / 8 * Icon, Icon, 0, (x, y) => new Color(1, 1, 1, Drawn(sign, x / 29 - 32f / 29, y / 29 - 32f / 29)));
            }
            all.SetPixels32(dots);
            all.Apply(false, true);
        }

        static Sprite Tile(Color32[] dots, int left, int low, int size, float border, Func<float, float, Color> colour)
        {
            for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) dots[(low + y) * Wide + left + x] = colour(x + 0.5f, y + 0.5f);
            var sprite = Sprite.Create(all, new Rect(left, low, size, size), Vector2.one * 0.5f, 200, 0, SpriteMeshType.FullRect, Vector4.one * border); // two dots are one unit
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        // ---- Plate and frame

        /// How deep a point lies inside the plate. The corners are cut out round.
        static float Deep(float x, float y)
        {
            x = Mathf.Min(x, Plate - x);
            y = Mathf.Min(y, Plate - y);
            float side = x < 0 || y < 0 ? -new Vector2(Mathf.Min(x, 0), Mathf.Min(y, 0)).magnitude : Mathf.Min(x, y);
            return Mathf.Min(side, new Vector2(x, y).magnitude - Notch);
        }

        static float Step(float d) => Mathf.Clamp01(d + 0.5f);
        static float Line(float d, float from, float to) => Step(d - from) * Step(to - d);

        /// Lighter above, and dark along the edge, as if light fell on enamel.
        static Color Filled(float x, float y)
        {
            float d = Deep(x, y), up = y / Plate, grey = Mathf.Lerp(0.62f, 0.93f, up * up) + 0.1f * Mathf.SmoothStep(0, 1, (up - 0.48f) * 12);
            grey *= Mathf.Lerp(0.62f, 1, Mathf.Clamp01((d - 8) / 11));
            return new Color(grey, grey, grey, Step(d - 2));
        }

        static Color Forged(float x, float y)
        {
            float d = Deep(x, y);
            if (d < 0.5f) { float under = Mathf.Max(0, -Deep(x, y + 3)); var shade = new Color(0, 0, 0, 0.6f * Mathf.Exp(-under / 4.5f)); if (d < -0.5f) return shade; }
            // A round bar: its outer half looks away from the plate, its inner half towards it.
            var slope = new Vector2(Deep(x + 0.5f, y) - Deep(x - 0.5f, y), Deep(x, y + 0.5f) - Deep(x, y - 0.5f));
            float across = Mathf.Clamp((d - 5.2f) / 3.2f, -1, 1), light = Vector2.Dot(slope, new Vector2(0.35f, -0.94f)) * -across;
            float bright = Mathf.Clamp01(0.5f + 0.42f * light + 0.2f * (1 - across * across));
            var gold = bright < 0.5f ? Color.Lerp(new Color(0.25f, 0.13f, 0.04f), new Color(0.76f, 0.52f, 0.2f), bright * 2) : Color.Lerp(new Color(0.76f, 0.52f, 0.2f), new Color(1, 0.93f, 0.68f), bright * 2 - 1);
            float bar = Line(d, 2, 8.4f), fine = Line(d, 12.6f, 13.8f) * 0.42f, dark = Line(d, 0, 10) * 0.88f;
            // A stud in every corner.
            var corner = new Vector2(Mathf.Min(x, Plate - x) - 22, Mathf.Min(y, Plate - y) - 22);
            float stud = Step(3.6f - corner.magnitude), rim = Step(5 - corner.magnitude) * 0.7f;
            var on = Color.Lerp(new Color(0.42f, 0.25f, 0.08f), new Color(1, 0.9f, 0.62f), Mathf.Clamp01(0.55f + ((y > Plate / 2 ? 22 - Mathf.Min(y, Plate - y) : Mathf.Min(y, Plate - y) - 22) - corner.x * 0.4f) * 0.16f));
            var colour = Over(new Color(0.03f, 0.02f, 0.012f, Mathf.Max(dark, rim)), new Color(0.95f, 0.75f, 0.4f, fine));
            colour = Over(colour, new Color(gold.r, gold.g, gold.b, bar));
            return Over(colour, new Color(on.r, on.g, on.b, stud));
        }

        static Color Over(Color low, Color top)
        {
            float a = top.a + low.a * (1 - top.a);
            if (a <= 0) return Color.clear;
            var both = (top * top.a + low * (low.a * (1 - top.a))) / a;
            both.a = a;
            return both;
        }

        /// Around a plate, nothing on it.
        static Color Glowing(float x, float y)
        {
            const float reach = Reach * 2;
            x = Mathf.Min(x, Halo - x) - reach; y = Mathf.Min(y, Halo - y) - reach;
            // The light fills the cut corners, too.
            float far = -(x < 0 || y < 0 ? -new Vector2(Mathf.Min(x, 0), Mathf.Min(y, 0)).magnitude : Mathf.Min(Mathf.Min(x, y), new Vector2(x, y).magnitude - Notch)), k = Mathf.Clamp01(1 - far / reach);
            return new Color(1, 1, 1, k * k * k * Mathf.Clamp01(far / 3 + 0.4f));
        }

        // ---- The signs. x and y run from -1 to 1; the numbers say how far inside a point is.

        static float Soft(float inside) => Mathf.Clamp01(inside * 26 + 0.5f);
        static float Dot(float x, float y, float cx, float cy, float r) => r - new Vector2(x - cx, y - cy).magnitude;
        static float Stroke(float x, float y, float ax, float ay, float bx, float by, float thick)
        {
            Vector2 a = new Vector2(ax, ay), way = new Vector2(bx, by) - a, p = new Vector2(x, y) - a;
            return thick - (p - way * Mathf.Clamp01(Vector2.Dot(p, way) / way.sqrMagnitude)).magnitude;
        }
        static float Block(float x, float y, float left, float low, float right, float top) => Mathf.Min(Mathf.Min(x - left, right - x), Mathf.Min(y - low, top - y));

        static float Drawn(Crest sign, float x, float y)
        {
            float side = Mathf.Abs(x);
            switch (sign)
            {
                case Crest.Crown:
                {
                    float top = side < 0.36f ? 0.5f - side * 1.5f : -0.04f + (side - 0.36f) * 1.2f;
                    float body = Mathf.Min(Mathf.Min((top - y) * 0.6f, y + 0.4f), 0.58f + (y + 0.4f) * 0.2f - side);
                    float balls = Mathf.Max(Dot(x, y, 0, 0.6f, 0.12f), Dot(side, y, 0.75f, 0.45f, 0.11f));
                    return Mathf.Max(Soft(Mathf.Max(body, balls)), Soft(Block(x, y, -0.58f, -0.72f, 0.58f, -0.5f)));
                }
                case Crest.Banner:
                {
                    float wave = 0.36f + 0.06f * Mathf.Sin(x * 5), high = Mathf.Abs(y - wave);
                    return Mathf.Max(Soft(Stroke(x, y, -0.62f, -0.88f, -0.62f, 0.86f, 0.07f)), Soft(Mathf.Min(Mathf.Min(x + 0.47f, 0.5f + high * 0.9f - x), 0.38f - high)));
                }
                case Crest.Shield:
                {
                    float wide = y > 0 ? 0.68f : 0.68f * Mathf.Sqrt(Mathf.Max(0, 1 - y * y / 0.81f)), inside = Mathf.Min(Mathf.Min(wide - side, 0.76f - y), y + 0.88f);
                    return Mathf.Max(Soft(inside) * (1 - Soft(inside - 0.12f)), Soft(Mathf.Min(inside, Mathf.Max(0.08f - side, 0.08f - Mathf.Abs(y - 0.2f)))));
                }
                case Crest.Moon: return Soft(Mathf.Min(Dot(x, y, -0.08f, 0, 0.8f), -Dot(x, y, 0.3f, 0.2f, 0.66f)));
                case Crest.Wheel:
                {
                    float far = new Vector2(x, y).magnitude, teeth = 0.64f + 0.16f * Mathf.Clamp(Mathf.Cos(Mathf.Atan2(y, x) * 8) * 2.4f, -0.4f, 1);
                    return Soft(Mathf.Min(teeth - far, far - 0.27f));
                }
                case Crest.Horn: return Soft(Blown(x, y));
                case Crest.Mute: { float cut = Stroke(x, y, -0.72f, 0.72f, 0.72f, -0.72f, 0.07f); return Mathf.Max(Soft(Blown(x, y)) * (1 - Soft(cut + 0.1f)), Soft(cut)); }
                case Crest.Door:
                {
                    float room = Block(x, y, -0.74f, -0.82f, 0.2f, 0.82f), frame = Mathf.Min(room, -Block(x, y, -0.6f, -0.68f, 0.4f, 0.68f));
                    return Mathf.Max(Soft(frame), Soft(Mathf.Max(Stroke(x, y, -0.2f, 0, 0.72f, 0, 0.075f), Mathf.Max(Stroke(x, y, 0.72f, 0, 0.44f, 0.28f, 0.075f), Stroke(x, y, 0.72f, 0, 0.44f, -0.28f, 0.075f)))));
                }
                case Crest.Tower:
                {
                    float walls = Mathf.Max(Block(x, y, -0.42f, -0.85f, 0.42f, 0.3f), Block(x, y, -0.6f, 0.2f, 0.6f, 0.52f));
                    walls = Mathf.Max(walls, Mathf.Max(Block(x, y, -0.13f, 0.4f, 0.13f, 0.82f), Block(side, y, 0.34f, 0.4f, 0.6f, 0.82f)));
                    return Soft(walls) * (1 - Soft(Mathf.Max(Block(x, y, -0.15f, -1, 0.15f, -0.5f), Dot(x, y, 0, -0.5f, 0.15f))));
                }
                case Crest.Again:
                {
                    float round = Mathf.Repeat(Mathf.Atan2(y, x) * Mathf.Rad2Deg, 360), ring = 0.09f - Mathf.Abs(new Vector2(x, y).magnitude - 0.6f);
                    float tip = Mathf.Min(Mathf.Min(x - 0.24f, y - 0.24f), 1.12f - x - y + 0.1f);
                    return Mathf.Max(Soft(ring) * (round > 62 || round < 4 ? 1 : 0), Soft(tip * 0.8f));
                }
                case Crest.Aim:
                {
                    float ring = 0.075f - Mathf.Abs(new Vector2(x, y).magnitude - 0.56f), high = Mathf.Abs(y);
                    return Soft(Mathf.Max(Mathf.Max(ring, Dot(x, y, 0, 0, 0.12f)), Mathf.Max(Stroke(side, high, 0.4f, 0, 0.88f, 0, 0.07f), Stroke(side, high, 0, 0.4f, 0, 0.88f, 0.07f))));
                }
                case Crest.Picture:
                {
                    float whole = Block(x, y, -0.85f, -0.66f, 0.85f, 0.66f), hills = Mathf.Max(-0.05f - Mathf.Abs(x + 0.28f) * 0.9f - y, -0.22f - Mathf.Abs(x - 0.36f) * 0.8f - y);
                    return Mathf.Max(Soft(whole) * (1 - Soft(whole - 0.12f)), Mathf.Max(Soft(Mathf.Min(hills, whole - 0.1f)), Soft(Dot(x, y, 0.36f, 0.24f, 0.14f))));
                }
                case Crest.Coin:
                {
                    float far = new Vector2(x, y).magnitude, crown = Mathf.Min(Mathf.Min((side < 0.2f ? 0.26f - side * 1.2f : 0.02f + (side - 0.2f)) - y, y + 0.28f), 0.36f - side);
                    return Mathf.Max(Soft(0.1f - Mathf.Abs(far - 0.74f)), Mathf.Max(Soft(crown), Soft(0.05f - Mathf.Abs(far - 0.54f)) * 0.35f));
                }
                case Crest.Flask:
                {
                    float belly = Dot(x, y, 0, -0.26f, 0.58f), neck = Block(x, y, -0.19f, -0.1f, 0.19f, 0.62f), cork = Block(x, y, -0.27f, 0.58f, 0.27f, 0.84f), whole = Mathf.Max(belly, neck);
                    return Mathf.Max(Mathf.Max(Soft(whole) * (1 - Soft(whole - 0.1f)), Soft(cork)), Soft(Mathf.Min(belly - 0.17f, -0.2f - y + 0.05f * Mathf.Sin(x * 9))));
                }
                default: return Soft(Mathf.Max(Stroke(x, y, -0.62f, 0.02f, -0.18f, -0.46f, 0.12f), Stroke(x, y, -0.18f, -0.46f, 0.66f, 0.5f, 0.12f)));
            }
        }

        /// A horn: thin on the left, wide open on the right.
        static float Blown(float x, float y)
        {
            float px = x + 0.12f, py = y - 0.46f, far = new Vector2(px, py).magnitude, t = (Mathf.Repeat(Mathf.Atan2(py, px) * Mathf.Rad2Deg, 360) - 186) / 158;
            float body = t < 0 || t > 1 ? -1 : 0.055f + 0.2f * t * t - Mathf.Abs(far - 0.76f);
            return Mathf.Max(body, Mathf.Max(Stroke(x, y, 0.34f, 0.3f, 0.9f, 0.18f, 0.07f), Stroke(x, y, -0.88f, 0.34f, -0.84f, 0.5f, 0.07f)));
        }
    }
}
