using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// How one face differs from the next.
    struct Looks
    {
        public Ink Skin, Brow;
        public Color Iris, Lips;
        public float Soft, Young, Age;                       // 0 a man, 1 a woman or child; a child; how old
        public float Jaw, Long, Nose, Broad, Hook, Full, Cheek, BrowLow, Stubble, Freckles;
        public bool Closed;

        /// A face of its own for each number.
        public static Looks Of(int which, Ink skin, Ink brow, float soft, float young, float age)
        {
            float R(int k) { uint h = (uint)(which * 374761393 + k * 668265263 + 97); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 32767.5f - 1; }
            return new Looks
            {
                Skin = skin, Brow = brow, Soft = soft, Young = young, Age = age, Lips = soft > 0 ? new Color(0.86f, 0.42f, 0.42f) : new Color(0.78f, 0.5f, 0.47f), Iris = Irises[(which * 3 + which / 5) % Irises.Length],
                Jaw = 1 + R(1) * 0.07f, Long = 1 + R(2) * 0.012f, Nose = 1 + R(3) * 0.22f, Broad = 1 + R(4) * 0.2f, Hook = R(5), Full = 1 + R(6) * 0.3f, Cheek = 1 + R(7) * 0.6f, BrowLow = R(8) * 0.0025f, Stubble = soft > 0 ? 0 : 0.35f + 0.35f * R(9), Freckles = R(10)
            };
        }
        public static readonly Color[] Irises = { new Color(0.3f, 0.19f, 0.1f), new Color(0.33f, 0.45f, 0.58f), new Color(0.3f, 0.4f, 0.26f), new Color(0.42f, 0.28f, 0.13f), new Color(0.42f, 0.47f, 0.5f) };
    }

    /// The heads: a skull whose front is modelled like clay, eyes that lie in it under their lids, ears and brows.
    sealed partial class FigureBody
    {
        // Rows from chin to crown and columns from the nose to the nape, close together where the features are.
        static readonly float[] rows = { -0.012f, -0.004f, 0.005f, 0.014f, 0.023f, 0.031f, 0.0365f, 0.0405f, 0.0437f, 0.0457f, 0.0485f, 0.0525f, 0.058f, 0.066f, 0.0715f, 0.0755f, 0.081f, 0.088f, 0.096f, 0.104f, 0.112f, 0.12f, 0.128f, 0.135f, 0.142f, 0.152f, 0.168f, 0.19f, 0.21f, 0.226f, 0.236f };
        static readonly float[] columns = { 0, 2.7f, 5.4f, 8.4f, 11.5f, 15, 19.5f, 24.5f, 31, 39, 49, 62, 78, 98, 120, 148, 180 };
        static readonly float[] roughRows = { -0.012f, 0.012f, 0.045f, 0.078f, 0.12f, 0.16f, 0.205f, 0.236f }, roughColumns = { 0, 12, 34, 70, 115, 180 };
        // The outline of a skull seen from before, from the side before and behind; for men, and for women and children.
        static readonly Vector4[] manly = { new Vector4(-0.012f, 0.02f, 0.05f, 0.02f), new Vector4(0, 0.04f, 0.081f, 0.045f), new Vector4(0.022f, 0.054f, 0.09f, 0.06f), new Vector4(0.052f, 0.064f, 0.0925f, 0.078f), new Vector4(0.085f, 0.071f, 0.094f, 0.09f), new Vector4(0.121f, 0.0735f, 0.094f, 0.1f), new Vector4(0.15f, 0.075f, 0.097f, 0.104f), new Vector4(0.19f, 0.071f, 0.087f, 0.098f), new Vector4(0.222f, 0.049f, 0.055f, 0.066f), new Vector4(0.236f, 0.004f, 0.004f, 0.004f) };
        static readonly Vector4[] gentle = { new Vector4(-0.012f, 0.012f, 0.045f, 0.02f), new Vector4(0.004f, 0.032f, 0.0785f, 0.042f), new Vector4(0.024f, 0.0455f, 0.087f, 0.058f), new Vector4(0.054f, 0.0585f, 0.0905f, 0.075f), new Vector4(0.085f, 0.067f, 0.0915f, 0.088f), new Vector4(0.118f, 0.0715f, 0.0915f, 0.098f), new Vector4(0.152f, 0.0725f, 0.094f, 0.102f), new Vector4(0.19f, 0.069f, 0.084f, 0.096f), new Vector4(0.222f, 0.048f, 0.054f, 0.065f), new Vector4(0.236f, 0.004f, 0.004f, 0.004f) };

        static Vector3 Outline(Vector4[] of, float y)
        {
            int i = 1;
            while (i < of.Length - 1 && of[i].x < y) i++;
            Vector4 a = of[Mathf.Max(0, i - 2)], b = of[i - 1], c = of[i], d = of[Mathf.Min(of.Length - 1, i + 1)];
            float t = Mathf.Clamp01((y - b.x) / (c.x - b.x));
            // A smooth line through all of them, but it never swings out.
            Vector4 m = (c - a) / Mathf.Max(0.001f, c.x - a.x) * (c.x - b.x), n = (d - b) / Mathf.Max(0.001f, d.x - b.x) * (c.x - b.x), r = b * (1 + 2 * t) * (1 - t) * (1 - t) + m * t * (1 - t) * (1 - t) + c * t * t * (3 - 2 * t) - n * t * t * (1 - t);
            return new Vector3(Mathf.Max(0.002f, r.y), Mathf.Max(0.002f, r.z), Mathf.Max(0.002f, r.w));
        }

        static float Bump(float x, float y, float wide, float high) => Mathf.Exp(-(x * x) / (wide * wide) - y * y / (high * high));

        /// A point of the face, drawn from the chin. angle: degrees from the nose, negative to the left.
        static (Vector3, float, Color) Clay(in Looks f, float angle, float y)
        {
            var o = Vector3.Lerp(Outline(manly, y), Outline(gentle, y), f.Soft);
            float a = angle * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a), box = 2 / Mathf.Lerp(2.22f, 2.1f, f.Soft);
            float low = Part(0.1f, 0.02f, y), side = 1 + (f.Jaw - 1) * low + 0.08f * f.Young * Part(0.12f, 0.04f, y);
            var p = V(Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), box) * o.x * side, y * (y > 0.06f ? 1 : 1), Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), box) * (cos > 0 ? o.y : o.z));
            float shade = 0;
            var tint = Color.white;
            if (cos > 0.05f)
            {
                float x = Mathf.Abs(p.x), soft = f.Soft, man = 1 - soft, z = 0, tip = Mathf.Lerp(0.0785f, 0.083f, f.Young);
                // Hollows of the eyes and the bone above them.
                float socket = Bump(x - 0.0305f, y - 0.12f, 0.0165f, 0.0115f);
                z -= Mathf.Lerp(0.0125f, 0.0105f, soft) * socket;
                z += (0.0062f * man + 0.0016f * soft) * Bump(x - 0.024f, y - 0.139f - f.BrowLow, 0.022f, 0.0065f) + 0.003f * man * Bump(x, y - 0.139f, 0.012f, 0.009f);
                // The nose: a narrow back that grows to the tip, wings beside it, and it ends sharply below.
                float run = Mathf.InverseLerp(0.131f, tip, y), back = Mathf.Lerp(0.0035f, Mathf.Lerp(0.0265f, 0.0215f, soft) * f.Nose * (1 - 0.32f * f.Young), Mathf.Pow(run, 1.25f)) + 0.0035f * f.Hook * man * Bump(0, y - 0.105f, 1, 0.01f);
                back *= y < tip ? Mathf.Exp(-Mathf.Pow((tip - y) / 0.0062f, 2)) : y > 0.131f ? Mathf.Exp(-Mathf.Pow((y - 0.131f) / 0.008f, 2)) : 1;
                float thin = Mathf.Lerp(0.0058f, 0.0088f * f.Broad, run * run) * Mathf.Lerp(1, 0.86f, soft);
                z += back * Mathf.Exp(-Mathf.Pow(x / thin, 2.4f));
                z += 0.0095f * f.Nose * Mathf.Lerp(1, 0.78f, soft) * Bump(x - 0.0118f * f.Broad * Mathf.Lerp(1, 0.88f, soft), y - tip + 0.0015f, 0.0052f, 0.0062f);
                float nostril = Bump(x - 0.0062f * f.Broad, y - tip + 0.0072f, 0.0036f, 0.0032f);
                // Cheeks, the furrow beside the mouth, temples.
                z += 0.0042f * f.Cheek * Bump(x - 0.045f, y - 0.092f, 0.017f, 0.012f) + 0.004f * f.Young * Bump(x - 0.036f, y - 0.066f, 0.02f, 0.017f) - (0.0035f * man + 0.004f * f.Age) * Bump(x - 0.045f, y - 0.06f, 0.013f, 0.016f);
                float furrow = Bump(x - Mathf.Lerp(0.017f, 0.029f, Mathf.InverseLerp(0.078f, 0.045f, y)), 0, 0.0045f, 1) * Part(0.036f, 0.05f, y) * Part(0.084f, 0.074f, y);
                z -= 0.0022f * furrow * (0.4f + f.Age);
                // Mouth: a soft swelling, two lips and the line between them; the dent below, and the chin.
                float wide = Mathf.Lerp(Mathf.Lerp(0.0245f, 0.021f, soft), 0.017f, f.Young), within = Part(wide, wide * 0.55f, x), corner = Mathf.Clamp01(x / wide), line = 0.0457f + 0.0012f * corner * corner;
                float bow = 0.0508f - 0.0009f * Bump(x, 0, 0.0035f, 1) - 0.0035f * corner * corner, below = 0.0405f + 0.003f * corner * corner;
                z += 0.004f * Bump(x, y - 0.046f, 0.024f, 0.015f) + within * f.Full * (Mathf.Lerp(0.003f, 0.0042f, soft) * Bump(0, y - 0.0492f, 1, 0.0034f) + Mathf.Lerp(0.0042f, 0.0054f, soft) * Bump(0, y - below - 0.0004f, 1, 0.0036f)) - 0.0042f * Part(wide * 1.08f, wide * 0.8f, x) * Bump(0, y - line, 1, 0.0014f);
                z += -0.003f * Bump(x, y - 0.0315f, 0.016f, 0.0045f) + Mathf.Lerp(0.0062f, 0.0042f, soft) * Bump(x, y - 0.013f, 0.015f, 0.01f) - 0.0012f * Bump(x, y - 0.06f, 0.0032f, 0.006f);
                p.z += z * Part(0.05f, 0.45f, cos);
                p.x *= 1 - 0.035f * socket;

                // Colour: red where blood is near, dark in the hollows, lips, and the shadow of a beard.
                float lips = Part(wide * 1.02f, wide * 0.86f, x) * Part(below - 0.0062f, below - 0.0026f, y) * Part(bow + 0.0028f, bow - 0.0002f, y), red = 0.55f * Bump(x - 0.043f, y - 0.082f, 0.02f, 0.015f) + 0.6f * Bump(x, y - tip, 0.014f, 0.011f) + 0.25f * Bump(x, y - 0.013f, 0.014f, 0.01f);
                tint = Color.Lerp(tint, new Color(1, 0.8f, 0.76f), red * (0.75f + 0.25f * soft));
                float beard = f.Stubble * Part(0.066f, 0.052f, y + Mathf.Max(0, 0.03f - x) * 0.1f) * (1 - 0.8f * Bump(x, y - 0.045f, wide, 0.006f)) + f.Stubble * 0.8f * Bump(x, y - 0.0605f, 0.022f, 0.0055f);
                tint = Color.Lerp(tint, new Color(0.66f, 0.67f, 0.72f), Mathf.Clamp01(beard));
                tint = Color.Lerp(tint, f.Lips, lips * 0.85f);
                tint = Color.Lerp(tint, new Color(0.5f, 0.3f, 0.27f), Mathf.Max(nostril, 0.75f * Part(wide * 1.05f, wide * 0.9f, x) * Bump(0, y - line, 1, 0.0012f)));
                tint = Color.Lerp(tint, new Color(0.8f, 0.68f, 0.66f), socket * (0.4f + 0.4f * f.Age) * (soft > 0 ? 0.7f : 1));
                if (f.Freckles > 0.35f) tint = Color.Lerp(tint, new Color(0.84f, 0.68f, 0.56f), 0.4f * Bump(x - 0.024f, y - 0.09f, 0.025f, 0.012f) * (0.5f + 0.5f * Mathf.Sin(p.x * 900 + y * 1300)));
                float worry = f.Age * Part(0.05f, 0.02f, x) * (Bump(0, y - 0.152f, 1, 0.003f) + Bump(0, y - 0.168f, 1, 0.003f));
                shade += -0.14f * socket * (man + 0.5f * soft) - 0.1f * furrow * (0.3f + f.Age) - 0.12f * worry + 0.035f * Bump(x - 0.045f, y - 0.094f, 0.016f, 0.01f);
            }
            if (y < 0.012f) shade -= 0.12f * Part(0.012f, -0.012f, y);
            return (p, shade, tint);
        }

        /// How the jaw opens: everything below the line of the lips goes down and a little back, the corners of the mouth hardly.
        static Vector3 Opens(Vector3 p)
        {
            float low = Part(0.0482f, 0.0438f, p.y) * Part(0.01f, 0.055f, p.z), side = 1 - 0.55f * Part(0.012f, 0.045f, Mathf.Abs(p.x));
            return V(0, -0.0125f, -0.0035f) * (low * side) + V(0, 0.0016f, 0) * (Part(0.0455f, 0.0487f, p.y) * Part(0.058f, 0.05f, p.y) * Part(0.02f, 0.01f, Mathf.Abs(p.x)) * Part(0.06f, 0.08f, p.z));
        }

        void Visage(Looks f)
        {
            int begins = s.Points;
            looks = f;
            s.Made = Stuff.Skin;
            float[] ys = s.Fine ? rows : roughRows, half = s.Fine ? columns : roughColumns;
            var angles = new float[half.Length * 2 - 1];
            for (int i = 0; i < half.Length; i++) { angles[half.Length - 1 + i] = half[i]; angles[half.Length - 1 - i] = -half[i]; }
            var way = V(0, 0.1f, 0);
            s.Skin(f.Skin, angles, ys, (a, y) => Clay(f, a, y), p => p - way);

            float big = Mathf.Lerp(Mathf.Lerp(1, 1.06f, f.Soft), 1.2f, f.Young);
            var white = Ink.White;
            for (int side = -1; side <= 1; side += 2)
            {
                // The eyeball, seen along its axis: pupil, iris with a dark edge, white. It lies as deep as the lids need.
                Vector3 eye = V(side * 0.0305f, 0.1195f, 0.0752f + 0.0005f * f.Young);
                float r = 0.0128f * big;
                var out_ = Quaternion.Euler(1, side * 3, 0);
                if (!f.Closed)
                {
                    s.Made = Stuff.Plain;
                    float[] rings = s.Fine ? new[] { 0, 9.5f, 11, 23, 26, 29, 48, 72 } : new[] { 0f, 26, 27, 70 }, around = Steps(-180, 180, s.Fine ? 10 : 5);
                    s.Skin(white, around, rings, (a, t) =>
                    {
                        float m = a * Mathf.Deg2Rad, k = t * Mathf.Deg2Rad;
                        var c = t < 10 ? new Color(0.03f, 0.03f, 0.04f) : t < 24 ? f.Iris * 1.15f : t < 27 ? f.Iris * 0.45f : Color.Lerp(new Color(0.93f, 0.91f, 0.89f), new Color(0.8f, 0.66f, 0.62f), Mathf.InverseLerp(29, 72, t));
                        c.a = 1;
                        return (eye + out_ * V(Mathf.Sin(k) * Mathf.Cos(m), Mathf.Sin(k) * Mathf.Sin(m), Mathf.Cos(k)) * r, t < 27 ? 0.1f : 0.02f, c);
                    }, p => p - eye);
                    if (s.Fine) s.Box(eye + V(0.0028f, 0.0036f, r - 0.0003f), V(0.0022f, 0.0022f, 0.001f), Ink.White, null, 0.35f);
                }
                // Lids: the upper one comes down over the iris, the lower one just touches it; dark lashes at the edge.
                s.Made = Stuff.Skin;
                float open = f.Closed ? -12 : Mathf.Lerp(14, 24, f.Young) + 2.5f * f.Soft - 4 * f.Age, sag = f.Closed ? -14 : -21;
                foreach (bool upper in new[] { true, false })
                {
                    float rests = upper ? open : sag, rl = r + 0.0015f;
                    float[] across = s.Fine ? new[] { -76f, -60, -40, -20, 0, 20, 40, 60, 76 } : new[] { -75f, 0, 75 }, down = s.Fine ? new[] { 0f, 0.1f, 0.4f, 0.7f, 1 } : new[] { 0f, 1 };
                    int lid = s.Points;
                    (Vector3, float, Color) Lid(float a, float t, float edge)
                    {
                        // Towards both corners the edges meet; away from the edge the lid runs out into the face.
                        float bend = Mathf.Cos(a * Mathf.Deg2Rad), e = Mathf.Lerp(-4, edge, Mathf.Pow(bend, 0.7f)) + side * a * 0.035f, m = a * Mathf.Deg2Rad, up = (e + (upper ? 34 : -26) * t) * Mathf.Deg2Rad;
                        var on = eye + out_ * V(Mathf.Sin(m) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(m) * Mathf.Cos(up)) * (rl + 0.0005f * (t < 0.05f ? 1 : 0));
                        var (face, _, tone) = Clay(f, Mathf.Atan2(eye.x + Mathf.Sin(m) * 0.0165f, 0.083f) * Mathf.Rad2Deg, eye.y + (upper ? 0.0145f : -0.0128f) * (0.35f + 0.65f * bend) - (upper ? 0 : 0.002f));
                        var p = Vector3.Lerp(on, face - V(0, 0, 0.0004f), Mathf.SmoothStep(0, 1, t));
                        float lash = t < 0.05f ? 1 : 0;
                        var c = Color.Lerp(Color.Lerp(new Color(0.96f, 0.84f, 0.8f), tone, t), upper ? new Color(0.14f, 0.1f, 0.09f) : new Color(0.7f, 0.5f, 0.46f), lash * (upper ? 1 : 0.8f));
                        return (p, upper ? -0.05f * (1 - t) : 0.02f * (1 - t), c);
                    }
                    s.Skin(f.Skin, across, down, (a, t) => Lid(a, t, rests), p => V(0, 0, 1));
                    if (s.Fine && !lent && !f.Closed) s.Form("Lids", lid, (i, p) => Lid(across[i % across.Length], down[i / across.Length], upper ? -15 : -17).Item1 - p);
                }
                // The brow follows the bone.
                s.Made = Stuff.Hair;
                float thick = Mathf.Lerp(0.0048f, 0.0026f, f.Soft) * (1 - 0.3f * f.Young) * (1 + 0.35f * f.Age * (1 - f.Soft)), lift = Mathf.Lerp(0.1405f, 0.143f, f.Soft) + f.BrowLow;
                s.Skin(f.Brow, s.Fine ? new[] { 0f, 0.2f, 0.45f, 0.72f, 1 } : new[] { 0f, 1 }, new[] { -1f, 0, 1 }, (u, v) =>
                {
                    float angle = side * Mathf.Lerp(8, 42, u), high = lift + 0.0046f * Mathf.Sin(Mathf.Min(1, u * 1.2f) * Mathf.PI * 0.62f) - 0.0048f * u * u - 0.0026f * (1 - f.Soft) * (1 - u) + v * thick * (0.75f + 0.5f * Mathf.Sin(u * 2.6f)) * (1 - 0.75f * u * u);
                    var (p, _, _) = Clay(f, angle, high);
                    return (p + p.normalized * (v == 0 ? 0.0028f : 0.0002f), v * 0.03f, Color.white);
                }, p => p - way);
                // Ears: a shell with a rim, a lobe and a dark hollow.
                s.Made = Stuff.Skin;
                float ear = Mathf.Lerp(1, 0.86f, f.Soft), at = Mathf.Lerp(0.0745f, 0.0715f, f.Soft);
                var tilt = Quaternion.Euler(-10, side * 16, side * -7);
                s.Tinge = new Color(1, 0.86f, 0.82f);
                s.Ball(V(side * (at + 0.003f), 0.108f, -0.004f), V(0.0075f, 0.0295f, 0.0175f) * ear, f.Skin, -90, 9, 5, -0.03f, tilt);
                if (s.Fine)
                {
                    s.Ball(V(side * (at + 0.0015f), 0.085f, 0.003f), V(0.006f, 0.0085f, 0.0085f) * ear, f.Skin, -90, 6, 4, 0);
                    s.Tinge = new Color(0.72f, 0.5f, 0.46f);
                    s.Ball(V(side * (at + 0.0072f), 0.109f, -0.001f), V(0.0046f, 0.0185f, 0.0098f) * ear, f.Skin, -90, 7, 4, -0.18f, tilt);
                }
                s.Tinge = Color.white;
            }
            s.Made = null;
            if (!s.Fine || lent) return;
            s.Form("Mouth", begins, (_, p) => Opens(p));
            Gape(f);
        }

        /// What is seen between the lips when they part: dark, with the edge of the upper teeth. While the mouth is shut it lies flat just under the line of the lips.
        void Gape(Looks f)
        {
            float wide = Mathf.Lerp(Mathf.Lerp(0.0245f, 0.021f, f.Soft), 0.017f, f.Young) * 0.68f;
            float[] across = { -1, -0.8f, -0.45f, 0, 0.45f, 0.8f, 1 }, up = { -1, -0.3f, 0.42f, 0.5f, 1 }, lines = { 0.0437f, 0.0457f, 0.0485f };
            Vector3 On(float x, float y) => Clay(f, Mathf.Atan2(x, 0.09f) * Mathf.Rad2Deg, y).Item1;
            Vector3 Shut(float u, float v) => On(u * wide, 0.0457f) + V(0, v * 0.0002f, -0.0003f);
            Vector3 Open(float u, float v)
            {
                float y = 0.0402f + v * 0.0062f * Mathf.Sqrt(Mathf.Max(0, 1 - u * u));
                Vector3 low = On(u * wide, lines[0]), middle = On(u * wide, lines[1]), high = On(u * wide, lines[2]);
                low += Opens(low); middle += Opens(middle); high += Opens(high);
                float z = y < middle.y ? Mathf.Lerp(low.z, middle.z, Mathf.InverseLerp(low.y, middle.y, y)) : Mathf.Lerp(middle.z, high.z, Mathf.InverseLerp(middle.y, high.y, y));
                return V(u * wide, y, z + 0.0009f);
            }
            s.Made = Stuff.Plain;
            int begins = s.Points;
            s.Skin(Ink.White, across, up, (u, v) => (Shut(u, v), 0, v > 0.45f ? new Color(0.5f, 0.45f, 0.37f) : new Color(0.035f, 0.01f, 0.009f)), p => V(0, 0, 1), true);
            s.Form("Mouth", begins, (i, p) => Open(across[i % across.Length], up[i / across.Length]) - p);
            s.Made = null;
        }

        Looks looks; // of the head that was made last

        /// Hair that grows out of the head. It rises from the skin at its edge, so nothing ends in a cut.
        /// edge: how high it begins at an angle; reach: how far it lies off the skin, by angle and by the way up from the edge.
        void Pelt(Ink hair, float[] angles, float[] ups, Func<float, float> from, Func<float, float> to, Func<float, float, float> reach, Func<float, float, float> hang = null, float floor = -0.012f, float down = 1)
        {
            s.Made = Stuff.Hair;
            var way = V(0, 0.1f, 0);
            s.Skin(hair, angles, ups, (a, t) =>
            {
                float y = Mathf.Lerp(from(a), to(a), t);
                var (p, _, _) = Clay(looks, a, Mathf.Clamp(y, floor, 0.236f));
                float low = Mathf.Min(0, y - floor);
                p.x *= 1 - 0.62f * Mathf.Pow(Mathf.Clamp01(-low / down), 1.5f);
                var side = V(p.x, 0, p.z).normalized;
                var off = Vector3.Slerp(side, Vector3.up, Mathf.InverseLerp(0.17f, 0.24f, y));
                float far = reach(a, t), strand = s.Fine ? Mathf.Sin(a * 0.42f + t * 5) * 0.5f + Mathf.Sin(a * 0.93f - t * 3) * 0.5f : 0;
                p += off * (far * (1 + 0.16f * strand)) + Vector3.up * low;
                if (hang != null) p += V(0, 0, hang(a, t));
                return (p, 0.05f * strand - (far < 0.002f ? 0.05f : 0), Color.white);
            }, p => p - way + V(0, 0, 0.0001f));
            s.Made = null;
        }

        /// The hair of a head. low: how far it falls in the neck; side: how much of the temples it covers; full: how thick.
        void Mop(Ink hair, float low, float side, float full, float brow = 0.186f, float part = 0)
        {
            s.Group = 13;
            if (!lent) { s.On(Bone.Head); s.At(V(0, 1.56f, 0.012f)); }
            // The line from the forehead over the temple, around the ear and down to the nape.
            float From(float a)
            {
                float x = Mathf.Abs(a), front = brow + 0.007f * Mathf.Cos(x * 0.09f) * (looks.Soft > 0 ? 0.4f : 1), temple = Mathf.Lerp(0.155f, 0.12f, side);
                if (x < 48) return Mathf.Lerp(front, temple, Mathf.SmoothStep(0, 1, x / 48));
                if (x < 74) return Mathf.Lerp(temple, Mathf.Lerp(0.098f, low + 0.03f, side), Mathf.SmoothStep(0, 1, (x - 48) / 26));
                if (x < 104 && side < 0.5f) return Mathf.Lerp(0.098f, 0.128f, Mathf.Sin((x - 74) / 30 * Mathf.PI));
                return Mathf.Lerp(side < 0.5f ? 0.098f : low + 0.03f, low, Mathf.SmoothStep(0, 1, (x - (side < 0.5f ? 104 : 74)) / 30));
            }
            float[] around = s.Fine ? new[] { -180f, -163, -146, -130, -116, -104, -96, -88, -80, -73, -64, -54, -44, -33, -22, -11, 0, 11, 22, 33, 44, 54, 64, 73, 80, 88, 96, 104, 116, 130, 146, 163, 180 } : new[] { -180f, -140, -104, -74, -45, 0, 45, 74, 104, 140, 180 };
            float[] ups = s.Fine ? new[] { 0f, 0.05f, 0.16f, 0.34f, 0.54f, 0.72f, 0.86f, 0.95f, 1 } : new[] { 0f, 0.15f, 0.6f, 1 };
            Pelt(hair, around, ups, From, _ => 0.2355f, (a, t) =>
            {
                float back = Part(60, 140, Mathf.Abs(a)), over = side > 0.5f ? 0.006f * Part(60, 80, Mathf.Abs(a)) * Part(118, 98, Mathf.Abs(a)) * Part(0.9f, 0.5f, t) : 0;
                float line = part == 0 ? 0 : -0.5f * Bump(a - part, 0, 14, 1) * Part(1, 0.6f, t) * Part(0, 0.2f, t);
                return -0.0008f + (full * (1 + 0.35f * back) + over) * Mathf.SmoothStep(0, 1, Mathf.Min(1, t / 0.2f)) * (1 + line);
            });
        }

        /// Beards in their kinds: 0 full, 1 only a moustache, 3 a pointed one, 4 short, 5 long.
        void Beard(Ink hair, int kind)
        {
            if (kind == 2) return;
            int begins = s.Points;
            if (kind != 1)
            {
                float wide = kind == 3 ? 24 : 104, down = kind == 5 ? 0.125f : kind == 3 ? 0.055f : kind == 0 ? 0.045f : 0.006f, thick = kind == 4 ? 0.0032f : kind == 3 ? 0.009f : 0.0115f;
                var angles = Steps(-wide, wide, s.Fine ? kind == 3 ? 10 : 22 : 6);
                Pelt(hair, angles, s.Fine ? new[] { 0f, 0.05f, 0.14f, 0.3f, 0.46f, 0.62f, 0.8f, 0.92f, 1 } : new[] { 0f, 0.15f, 0.55f, 1 },
                    // Under the lip, over the cheek, up before the ear.
                    a => { float x = Mathf.Abs(a); return kind == 3 ? 0.0345f - 0.00002f * x * x : x < 17 ? 0.0345f : x < 34 ? Mathf.Lerp(0.0345f, 0.06f, Mathf.SmoothStep(0, 1, (x - 17) / 17)) : Mathf.Lerp(0.06f, 0.118f, Mathf.Pow((x - 34) / (wide - 34), 1.4f)); },
                    a => { float x = Mathf.Abs(a) / wide; return Mathf.Lerp(-0.012f - down, kind == 3 ? 0.01f : 0.085f, Mathf.Pow(x, kind == 5 ? 1.1f : 1.7f)); },
                    (a, t) => -0.0006f + thick * Mathf.SmoothStep(0, 1, Mathf.Min(1, t / 0.16f)) * (1 - 0.55f * Mathf.Abs(a) / wide) * (t > 0.99f ? kind == 4 ? 0 : 0.5f : 1),
                    (a, t) => { float hang = Mathf.Max(0, Mathf.Lerp(0, down, t) - 0.012f); return -Mathf.Abs(hang) * 0.16f + (kind >= 3 && kind != 4 ? 0.12f * hang : 0); }, 0.012f, down + 0.024f);
            }
            s.Made = Stuff.Hair;
            var way = V(0, 0.1f, 0);
            for (int side = -1; side <= 1; side += 2)
                s.Skin(hair, s.Fine ? new[] { 0f, 0.12f, 0.3f, 0.5f, 0.7f, 0.88f, 1 } : new[] { 0f, 0.6f, 1 }, s.Fine ? new[] { -1f, -0.6f, 0, 0.6f, 1 } : new[] { -1f, 0, 1 }, (u, v) =>
                {
                    // From the middle under the nose out and down past the corners of the mouth.
                    float droop = kind == 1 ? 0.024f : kind == 3 ? 0.006f : 0.014f, high = 0.0605f - droop * u * u - (kind == 3 ? 0 : 0.002f * u), wide = Mathf.Lerp(0.0052f, 0.0022f, u * u) * (kind == 4 ? 0.8f : 1.1f);
                    var (p, _, _) = Clay(looks, side * Mathf.Lerp(0.6f, kind == 3 ? 25 : 22, u), high + v * wide);
                    float swell = (1 - v * v) * (kind == 4 ? 0.0025f : 0.0062f) * (1 - 0.6f * u * u) * (0.6f + 0.4f * Mathf.Min(1, u * 6));
                    return (p + p.normalized * swell - V(0, 0, v * v * 0.0006f), v * 0.05f, Color.white);
                }, p => p - way);
            s.Made = null;
            if (s.Fine && !lent) s.Form("Mouth", begins, (_, p) => Opens(p));
        }

        static float[] Steps(float from, float to, int parts) { var all = new float[parts + 1]; for (int i = 0; i <= parts; i++) all[i] = Mathf.Lerp(from, to, i / (float)parts); return all; }

        /// One finger or thumb: joints that grow thinner, a rounded tip.
        void Finger(Ink ink, float thick, params Vector3[] joints)
        {
            for (int i = 1; i < joints.Length; i++) s.Rod(joints[i - 1], joints[i], thick * (1 - 0.1f * (i - 1)), thick * (1 - 0.1f * i), ink, 6, i * -0.015f);
            float end = thick * (1 - 0.1f * (joints.Length - 1));
            s.Ball(joints[joints.Length - 1], V(end, end, end), ink, -90, 6, 3);
            if (s.Fine && joints.Length > 2) s.Ball(joints[1], V(end, end, end) * 1.16f, ink, -90, 6, 3, 0.02f);
        }
    }
}
