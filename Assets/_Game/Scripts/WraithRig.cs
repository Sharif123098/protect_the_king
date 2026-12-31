using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// A drowned bride of the mist. Hovers; hair and shroud float as if under water and lag behind everything she does.
    sealed class WraithRig : SpiritRig
    {
        const int Core = 0, Chest = 1, Head = 2, Jaw = 3, Eye = 4, ArmL = 5, ArmR = 8, SleeveL = 11, SleeveR = 12, HairB = 13, HairL = 15, HairR = 17, Front = 19, Left = 21, Right = 23, Back = 25;
        const float Upper = 0.4f, Fore = 0.43f;

        static readonly Vector3 shoulder = new Vector3(0.165f, 1.66f, -0.01f), armWay = new Vector3(0.3f, -0.95f, 0.08f).normalized;
        static readonly Vector3[] rests =
        {
            new Vector3(0, 1.22f, 0), new Vector3(0, 1.42f, -0.01f), new Vector3(0, 1.84f, 0.01f), new Vector3(0, 1.93f, 0.02f), new Vector3(0, 2.01f, 0.03f),
            Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero, Vector3.zero,
            new Vector3(0, 1.99f, -0.08f), new Vector3(0, 1.68f, -0.13f), new Vector3(-0.075f, 1.99f, -0.02f), new Vector3(-0.12f, 1.68f, -0.02f), new Vector3(0.075f, 1.99f, -0.02f), new Vector3(0.12f, 1.68f, -0.02f),
            new Vector3(0, 1.14f, 0.11f), new Vector3(0, 0.8f, 0.2f), new Vector3(-0.12f, 1.14f, 0), new Vector3(-0.2f, 0.8f, 0), new Vector3(0.12f, 1.14f, 0), new Vector3(0.2f, 0.8f, 0),
            new Vector3(0, 1.14f, -0.11f), new Vector3(0, 0.84f, -0.19f), new Vector3(0, 0.52f, -0.27f)
        };

        static Vector3 ArmWay(int side) => new Vector3(armWay.x * side, armWay.y, armWay.z);
        static Vector3 Shoulder(int side) => new Vector3(shoulder.x * side, shoulder.y, shoulder.z);

        // ---------------------------------------------------------------- Bones

        public override int Count => 28;
        public override Bounds Reach => new Bounds(new Vector3(0, 1.5f, 0), new Vector3(4.4f, 4, 4.4f));
        public override float Size(int variant) => variant % 3 == 0 ? 1.05f : variant % 3 == 1 ? 1.14f : 1.09f;
        public override bool Ghostly => true;

        public override void Rest(int bone, out int parent, out Vector3 place, out Quaternion turn)
        {
            turn = Quaternion.identity;
            if (bone >= ArmL && bone < HairB)
            {
                bool sleeve = bone >= SleeveL;
                int side = sleeve ? bone == SleeveL ? -1 : 1 : bone < ArmR ? -1 : 1, part = sleeve ? 1 : (bone - ArmL) % 3;
                Vector3 way = ArmWay(side);
                turn = Along(way, new Vector3(side * 0.6f, 0, -1));
                parent = sleeve ? side < 0 ? ArmL + 1 : ArmR + 1 : part == 0 ? Chest : bone - 1;
                place = Shoulder(side) + way * (sleeve ? Upper + 0.1f : part == 0 ? 0 : part == 1 ? Upper : Upper + Fore);
                return;
            }
            place = rests[bone];
            parent = bone == Core ? -1 : bone == Chest ? Core : bone == Head ? Chest : bone <= Eye || bone == HairB || bone == HairL || bone == HairR ? Head : bone == Front || bone == Left || bone == Right || bone == Back ? Core : bone - 1;
        }

        // ---------------------------------------------------------------- Shape

        /// Something that hangs from one bone on a chain of others, joined at certain heights.
        static Func<Vector3, (int, int, float)> Hang(int from, int first, float soft, params float[] joints) => p =>
        {
            int i = 0;
            while (i < joints.Length && p.y < joints[i] - soft) i++;
            int upper = i == 0 ? from : first + i - 1;
            return i == joints.Length || p.y > joints[i] + soft ? (upper, upper, 0) : (upper, first + i, Mathf.Clamp01((joints[i] + soft - p.y) / (2 * soft)));
        };

        /// A torn piece of the shroud around a part of the body: thinner and more ragged towards its end.
        static void Rag(Shape s, float yaw, float half, float top, float low, float wide, int folds, float own, float shade, Ink ink)
        {
            const int rows = 5;
            var rings = new Ring[rows];
            for (int i = 0; i < rows; i++)
            {
                float k = i / (rows - 1f), y = Mathf.Lerp(low, top, k), r = 0.108f + wide * Mathf.Pow(1 - k, 0.85f), flat = Mathf.Lerp(0.94f, 0.8f, k * k);
                rings[i] = new Ring(y, r, r * flat, r * flat, 0, shade - 0.62f * Mathf.Pow(1 - k, 2.4f), 0.035f + 0.05f * (1 - k), 180 - half * (0.6f + 0.4f * Mathf.Sin(Mathf.PI * Mathf.Min(1, 0.25f + k))));
            }
            s.At(Vector3.zero, Quaternion.Euler(0, 180 + yaw, 0));
            s.Loft(8, ink, rings, true, folds, 2, p =>
            {
                float a = Mathf.Atan2(p.x, p.z), torn = Fixed(Mathf.Round(a * 9), own), end = Mathf.InverseLerp(Mathf.Lerp(low, top, 0.35f), low, p.y);
                return new Vector4(0.03f * Mathf.Sin(p.y * 9 + own), end * (torn - 0.35f) * 0.34f, 0.03f * Mathf.Sin(p.y * 7 + own * 2), -0.2f * end * torn);
            }, Ink.DeepShroud);
            s.AtFeet();
        }

        static readonly float[] skirt = { 1.1f, 0.8f }, train = { 1.1f, 0.84f, 0.52f };

        public override void Draw(Shape s, int variant)
        {
            int kind = variant % 3;
            s.Tone = 0.12f;
            // The skirt: overlapping rags, each with its own bones.
            for (int layer = 0; layer < 2; layer++)
            {
                bool streamers = layer == 1;
                s.Group = 1 + layer;
                for (int i = 0; i < (streamers ? s.Fine ? 7 : 4 : 4); i++)
                {
                    float yaw = streamers ? i * (s.Fine ? 51 : 90) + 22 + 14 * Fixed(i, kind) : i * 90, turned = Mathf.DeltaAngle(0, yaw);
                    int chain = Mathf.Abs(turned) < 45 ? Front : Mathf.Abs(turned) > 135 ? Back : turned < 0 ? Left : Right;
                    s.Bones = chain == Back ? Hang(Core, Back, 0.12f, train) : Hang(Core, chain, 0.12f, skirt);
                    float low = (chain == Back ? 0.16f : 0.4f) - (streamers ? 0.12f + 0.2f * Fixed(i, 4 + kind) : 0) + 0.06f * Fixed(i, kind);
                    if (streamers) Rag(s, yaw, 15 + 9 * Fixed(i, 2), 1.02f + 0.16f * Fixed(i, 3), Mathf.Max(0.1f, low), 0.24f + 0.1f * Fixed(i, 5), 2, i + kind * 10, 0.05f, i % 2 == 0 ? Ink.Shroud : Ink.DeepShroud);
                    else Rag(s, yaw, 58, 1.27f, low, 0.2f + (chain == Back ? 0.05f : 0), 4, 20 + i + kind * 10, 0, Ink.Shroud);
                }
            }
            Body(s, kind);
            if (kind == 2) Faceless(s); else Face(s, kind);
            for (int side = -1; side <= 1; side += 2) Arm(s, side, kind);
            Hair(s, kind);
            if (kind != 1) Veil(s, kind);
        }

        static void Body(Shape s, int kind)
        {
            s.Group = 3;
            s.Bones = p => p.y < 1.24f ? (Core, Core, 0) : (Core, Chest, Mathf.InverseLerp(1.24f, 1.44f, p.y));
            // Wet cloth over ribs.
            Vector4 Ribs(Vector3 p) => new Vector4(0, 0, 0, p.z > 0 && p.y > 1.3f && p.y < 1.56f ? 0.2f * Mathf.Sin(p.y * 75 + Mathf.Abs(p.x) * 12) : 0);
            s.Loft(12, Ink.Shroud, new[] { new Ring(1.16f, 0.125f, 0.1f, 0.1f), new Ring(1.24f, 0.105f, 0.082f, 0.085f, 0, -0.1f), new Ring(1.33f, 0.112f, 0.086f, 0.09f), new Ring(1.41f, 0.124f, 0.09f, 0.095f), new Ring(1.49f, 0.134f, 0.088f, 0.1f), new Ring(1.56f, 0.142f, 0.082f, 0.1f), new Ring(1.63f, 0.17f, 0.078f, 0.092f), new Ring(1.685f, 0.13f, 0.06f, 0.075f, 0, 0.05f), new Ring(1.71f, 0.055f, 0.045f, 0.05f) }, false, 0, 2, Ribs);
            // A neck that is a little too long.
            s.Bones = p => (Chest, Head, Mathf.InverseLerp(1.72f, 1.86f, p.y));
            s.Loft(8, Ink.PaleFlesh, new[] { new Ring(1.67f, 0.075f, 0.06f, 0.06f, 0, -0.2f), new Ring(1.715f, 0.043f, 0.04f, 0.042f, 0, -0.26f), new Ring(1.78f, 0.034f, 0.034f, 0.037f, 0.003f, -0.32f), new Ring(1.88f, 0.037f, 0.036f, 0.044f, 0, -0.45f) });
            s.On(Chest);
            // A torn mantle over the shoulders.
            s.Loft(10, Ink.Shroud, new[] { new Ring(1.4f, 0.215f, 0.075f, 0.16f, -0.01f, -0.45f, 0.08f, 38), new Ring(1.5f, 0.21f, 0.085f, 0.145f, 0, -0.12f, 0.06f, 34), new Ring(1.62f, 0.2f, 0.085f, 0.122f, 0, 0.03f, 0.04f, 30), new Ring(1.695f, 0.12f, 0.075f, 0.09f, 0, 0.05f, 0.02f, 30) }, true, 6, 2,
                p => p.y < 1.42f ? new Vector4(0, 0.16f * (Fixed(Mathf.Round(Mathf.Atan2(p.x, p.z) * 6), kind) - 0.5f), 0, 0) : Vector4.zero, Ink.DeepShroud);
        }

        /// How deep a point lies in a hollow of the face, from 0 to 1. The hollow has a middle, half its width and height, and hangs askew.
        static float Hollow(Vector3 p, float x, float y, float wide, float high, float askew)
        {
            float a = (p.x - x - (p.y - y) * askew) / wide, b = (p.y - y) / high;
            return p.z < 0 ? 0 : Mathf.Clamp01(1.25f - a * a - b * b);
        }

        /// What can be seen of a face: one side of it and the brow stay in the shade of the hair.
        static void Face(Shape s, int kind)
        {
            float shaded = kind == 0 ? 1 : -1; // on this side
            s.Group = 4;
            s.Tone = 0;
            s.On(Head);
            Vector4 Skin(Vector3 p)
            {
                float open = Hollow(p, -shaded * 0.031f, 2.004f, 0.027f, 0.042f, 0.25f * shaded), other = Hollow(p, shaded * 0.029f, 2.012f, 0.024f, 0.03f, 0), cheek = Hollow(p, -shaded * 0.05f, 1.945f, 0.024f, 0.036f, 0) + Hollow(p, shaded * 0.05f, 1.945f, 0.024f, 0.036f, 0);
                float dark = 0.42f * Mathf.Clamp01((p.x * shaded + 0.012f) / 0.045f) + 0.3f * Mathf.Clamp01((p.y - 2.025f) / 0.05f);
                return new Vector4(-Mathf.Sign(p.x) * 0.01f * cheek, 0, -0.024f * open - 0.018f * other - 0.011f * cheek, -Mathf.Min(0.5f, dark + 0.45f * open + 0.3f * other + 0.24f * cheek));
            }
            s.Loft(16, Ink.PaleFlesh, new[] { new Ring(1.912f, 0.041f, 0.071f, 0.05f, 0.01f, -0.2f), new Ring(1.94f, 0.051f, 0.079f, 0.07f, 0.01f), new Ring(1.968f, 0.057f, 0.08f, 0.086f, 0.01f), new Ring(1.99f, 0.061f, 0.082f, 0.095f, 0.01f), new Ring(2.012f, 0.064f, 0.083f, 0.1f, 0.01f), new Ring(2.04f, 0.066f, 0.084f, 0.1f, 0.01f), new Ring(2.085f, 0.061f, 0.073f, 0.092f, 0.01f), new Ring(2.125f, 0.038f, 0.045f, 0.06f, 0.01f), new Ring(2.14f, 0.004f, 0.004f, 0.004f, 0.01f) }, false, 0, 2.15f, Skin);
            s.Group = 5;
            s.Ball(new Vector3(-shaded * 0.031f, 2, 0.0715f), new Vector3(0.0165f, 0.029f, 0.011f), Ink.Maw, -90, 8, 4, 0, Quaternion.Euler(0, -shaded * 14, shaded * 13));
            s.Ball(new Vector3(shaded * 0.029f, 2.01f, 0.075f), new Vector3(0.013f, 0.019f, 0.009f), Ink.Maw, -90, 7, 4, 0, Quaternion.Euler(0, shaded * 14, shaded * 9));
            // What has run out of them.
            if (s.Fine) Tube(s, new[] { new Vector3(-shaded * 0.029f, 1.98f, 0.083f), new Vector3(-shaded * 0.031f, 1.95f, 0.087f), new Vector3(-shaded * 0.027f, 1.915f, 0.084f) }, new[] { 0.009f, 0.004f, 0.001f }, Ink.Maw, 3);
            // A long jaw, and between it and the face a dark that stretches when she screams.
            s.Bones = p => (Jaw, Head, Mathf.InverseLerp(1.862f, 1.925f, p.y));
            s.Loft(9, Ink.Maw, new[] { new Ring(1.85f, 0.03f, 0.056f, 0.03f, 0.008f), new Ring(1.885f, 0.033f, 0.062f, 0.03f, 0.008f), new Ring(1.93f, 0.036f, 0.064f, 0.03f, 0.008f) });
            // The skin of the cheeks stretches with it.
            s.Loft(9, Ink.PaleFlesh, new[] { new Ring(1.858f, 0.04f, 0.066f, 0.05f, 0.008f, -0.25f, 0, 14), new Ring(1.888f, 0.039f, 0.066f, 0.05f, 0.008f, -0.36f, 0, 34), new Ring(1.92f, 0.043f, 0.07f, 0.05f, 0.008f, -0.3f, 0, 22) });
            s.Group = 6;
            s.On(Jaw);
            s.Loft(10, Ink.PaleFlesh, new[] { new Ring(1.772f, 0.008f, 0.01f, 0.01f, 0.056f, -0.3f), new Ring(1.787f, 0.02f, 0.028f, 0.028f, 0.047f, -0.2f), new Ring(1.825f, 0.033f, 0.056f, 0.033f, 0.021f, -0.12f), new Ring(1.86f, 0.041f, 0.069f, 0.045f, 0.012f, -0.18f), new Ring(1.886f, 0.043f, 0.0705f, 0.05f, 0.01f, -0.36f) });
            s.Tone = 0.12f;
        }

        /// Wet cloth has sunk into a face that is not there: hollows that do not match, and a jaw that hangs much too low.
        static void Faceless(Shape s)
        {
            s.Group = 5;
            s.Tone = 0;
            s.Bones = p => (Head, Jaw, Mathf.InverseLerp(1.93f, 1.83f, p.y));
            float Mouth(Vector3 p) => Hollow(p, 0.006f, 1.832f, 0.03f, 0.085f, -0.16f);
            Vector4 Sunken(Vector3 p)
            {
                float left = Hollow(p, -0.031f, 1.992f, 0.029f, 0.055f, 0.3f), right = Hollow(p, 0.028f, 2.022f, 0.024f, 0.03f, -0.35f), mouth = Mouth(p), cheek = Hollow(p, -0.052f, 1.9f, 0.026f, 0.07f, 0) + Hollow(p, 0.052f, 1.91f, 0.026f, 0.06f, 0);
                return new Vector4(-Mathf.Sign(p.x) * 0.012f * cheek + 0.05f * (2 - p.y) * 0.2f, 0, -0.03f * left - 0.02f * right - 0.024f * mouth - 0.01f * cheek, -Mathf.Min(0.52f, 0.55f * left + 0.42f * right + 0.5f * mouth + 0.2f * cheek + 0.25f * Mathf.Clamp01((p.y - 2.04f) / 0.05f) + 0.2f * Mathf.Clamp01(p.x / 0.05f)));
            }
            s.Loft(16, Ink.Shroud, new[] { new Ring(1.69f, 0.008f, 0.012f, 0.01f, 0.05f, -0.2f), new Ring(1.705f, 0.022f, 0.032f, 0.03f, 0.042f, -0.05f), new Ring(1.745f, 0.032f, 0.052f, 0.04f, 0.028f), new Ring(1.79f, 0.038f, 0.062f, 0.045f, 0.02f), new Ring(1.835f, 0.043f, 0.068f, 0.05f, 0.016f), new Ring(1.88f, 0.049f, 0.074f, 0.06f, 0.012f), new Ring(1.925f, 0.056f, 0.079f, 0.07f, 0.01f), new Ring(1.96f, 0.061f, 0.081f, 0.08f, 0.01f), new Ring(1.99f, 0.064f, 0.083f, 0.09f, 0.01f), new Ring(2.018f, 0.067f, 0.085f, 0.1f, 0.01f), new Ring(2.05f, 0.069f, 0.086f, 0.1f, 0.01f), new Ring(2.095f, 0.062f, 0.073f, 0.09f, 0.01f), new Ring(2.14f, 0.02f, 0.02f, 0.03f, 0.01f) }, false, 0, 2.1f, Sunken);
            // The dark at the bottom of the hollows has no clear edge or shape.
            s.Ball(new Vector3(-0.033f, 1.985f, 0.0665f), new Vector3(0.0125f, 0.036f, 0.008f), Ink.Maw, -90, 7, 4, 0, Quaternion.Euler(0, -14, -17));
            s.Ball(new Vector3(0.028f, 2.021f, 0.075f), new Vector3(0.0085f, 0.015f, 0.006f), Ink.Maw, -90, 6, 4, 0, Quaternion.Euler(0, 14, 24));
            s.Ball(new Vector3(0.008f, 1.826f, 0.0635f), new Vector3(0.0125f, 0.066f, 0.0075f), Ink.Maw, -90, 7, 5, 0, Quaternion.Euler(6, 0, 9));
            s.Tone = 0.12f;
        }

        public override void Eyes(int variant, out int bone, out Vector3[] places, out float size, out Color colour)
        {
            // Only one of them can be seen.
            bone = Eye;
            int kind = variant % 3;
            places = new[] { (kind == 2 ? new Vector3(-0.034f, 1.988f, 0.076f) : new Vector3(kind == 0 ? -0.031f : 0.031f, 2.004f, 0.082f)) - rests[Eye] };
            size = 0.0036f;
            colour = new Color(0.34f, 0.72f, 0.85f);
        }

        static void Arm(Shape s, int side, int kind)
        {
            int first = side < 0 ? ArmL : ArmR, sleeve = side < 0 ? SleeveL : SleeveR;
            Vector3 from = Shoulder(side), way = ArmWay(side);
            var turned = Along(way, new Vector3(side * 0.6f, 0, -1));
            const float wrist = Upper + Fore;
            s.Group = 7 + side;
            s.At(from, turned);
            s.Bones = Chain(first, from, way, 0.045f, Upper, wrist);
            Vector3 P(float along) => new Vector3(0, -along, 0);
            Tube(s, new[] { P(-0.02f), P(0.1f), P(0.24f), P(0.36f), P(Upper), P(0.45f), P(0.56f), P(0.7f), P(0.8f), P(wrist + 0.02f) }, new[] { 0.036f, 0.032f, 0.025f, 0.024f, 0.031f, 0.025f, 0.027f, 0.021f, 0.018f, 0.023f }, Ink.PaleFlesh, 6, 0.05f);
            s.On(first + 2);
            s.Ball(P(wrist + 0.055f), new Vector3(0.034f, 0.055f, 0.016f), Ink.PaleFlesh, -90, 6, 4, 0.05f);
            for (int i = 0; i < 5; i++)
            {
                // Fingers as long as her face, with too many bends.
                float fan = i == 4 ? -side * 58 : (i - 1.5f) * 9, longer = i == 4 ? 0.62f : 1 - 0.07f * Mathf.Abs(i - 1.4f);
                Vector3 spread = Quaternion.Euler(0, 0, fan) * Vector3.down, a = P(wrist + (i == 4 ? 0.035f : 0.09f)) + new Vector3(i == 4 ? -side * 0.022f : (i - 1.5f) * 0.017f, 0, 0), b = a + spread * (0.095f * longer) + Vector3.forward * 0.016f, c = b + (spread + Vector3.back * 0.3f) * (0.075f * longer), d = c + (spread + Vector3.back * 0.85f) * (0.07f * longer);
                if (s.Fine) Tube(s, new[] { a, b, c, d }, new[] { 0.0095f, 0.0085f, 0.006f, 0.001f }, Ink.PaleFlesh, 4, -0.05f, null);
                else Tube(s, new[] { a, b, d }, new[] { 0.011f, 0.009f, 0.001f }, Ink.PaleFlesh, 3);
            }
            // A wide torn sleeve. Its lower half hangs down when the arm is raised.
            s.Group = 9;
            s.Bones = p =>
            {
                float along = Vector3.Dot(p - from, way);
                return along < Upper + 0.06f ? (first, first + 1, Mathf.InverseLerp(Upper - 0.07f, Upper + 0.05f, along)) : (first + 1, sleeve, Mathf.InverseLerp(Upper + 0.06f, Upper + 0.2f, along));
            };
            Ring O(float along, float r, float shade, float fold) => new Ring(-along, r, r, r, 0, shade, fold);
            s.Loft(9, Ink.Shroud, new[] { O(0.86f, 0.15f, -0.6f, 0.12f), O(0.74f, 0.135f, -0.3f, 0.1f), O(0.6f, 0.1f, -0.1f, 0.07f), O(0.44f, 0.062f, 0, 0.05f), O(0.2f, 0.052f, 0.03f, 0.03f), O(-0.04f, 0.05f, 0, 0) }, true, 4, 2, p =>
            {
                float torn = Fixed(Mathf.Round(Mathf.Atan2(p.x, p.z) * 7), side + kind * 3), end = Mathf.InverseLerp(-0.6f, -0.86f, p.y);
                return new Vector4(0, end * (torn - 0.4f) * -0.3f, 0, -0.15f * end * torn);
            }, Ink.DeepShroud);
            s.AtFeet();
        }

        static readonly float[] hairJoints = { 1.97f, 1.68f }, wetJoints = { 1.8f, 1.55f };

        static void Hair(Shape s, int kind)
        {
            s.Group = 10;
            s.Tone = 0.1f;
            // A cap close to the skull, then strands.
            s.On(Head);
            s.Loft(9, Ink.DarkRag, new[] { new Ring(1.93f, 0.074f, 0.03f, 0.108f, -0.004f, -0.05f, 0, 72), new Ring(2.01f, 0.08f, 0.09f, 0.114f, 0, 0, 0, 56), new Ring(2.06f, 0.081f, 0.105f, 0.114f, 0.002f, 0.05f, 0, 20), new Ring(2.115f, 0.069f, 0.086f, 0.095f, 0.004f, 0.08f, 0, 3), new Ring(2.156f, 0.012f, 0.014f, 0.016f, 0.006f, 0.1f, 0, 1) }, true);
            int strands = s.Fine ? 27 : 12, wet = s.Fine ? 6 : 3;
            float longer = kind == 1 ? 1.3f : 1;
            for (int i = 0; i < strands + (kind == 2 ? 0 : wet); i++)
            {
                // The last few hang wet over her face.
                bool front = i >= strands;
                float a = front ? (i == strands ? -34 : (i - strands) * (s.Fine ? 11.5f : 24) - 7 + 6 * Fixed(i, kind)) * (kind == 0 ? 1 : -1) : 48 + 264 * (i + 0.5f) / strands + 5 * (Fixed(i, kind) - 0.5f), sin = Mathf.Sin(a * Rad), cos = Mathf.Cos(a * Rad), length = (0.55f + 0.42f * Fixed(i, 7 + kind)) * longer * (cos > 0.2f ? 0.85f : 1), wave = Fixed(i, 11) * 6;
                int chain = front ? a > 0 ? HairR : HairL : a > 135 && a < 225 ? HairB : a <= 135 ? HairR : HairL;
                s.Bones = Hang(Head, chain, 0.07f, front ? wetJoints : hairJoints);
                Vector3 start = front ? new Vector3(sin * 0.075f, 2.095f, cos * 0.088f) : new Vector3(sin * 0.066f, 2.07f + 0.03f * Fixed(i, 3), cos * 0.09f);
                Vector3 S(float k) => start + new Vector3(sin * (0.03f + 0.13f * k), -length * k + 0.02f * (1 - k), cos * (front ? 0.02f + 0.03f * k : 0.03f + 0.12f * k)) + new Vector3(Mathf.Sin(k * 8 + wave), 0, front ? 0 : Mathf.Cos(k * 7 + wave)) * ((front ? 0.05f : 0.034f) * k);
                Tube(s, new[] { S(0), S(0.22f), S(0.46f), S(0.72f), S(1) }, new[] { front ? 0.007f : 0.011f, front ? 0.012f : 0.015f, 0.0125f, 0.0085f, 0.001f }, i % 4 == 0 ? Ink.DeepShroud : Ink.DarkRag, 3, 0.06f - 0.14f * Fixed(i, 5));
            }
            if (kind != 0) return;
            // What is left of the bridal wreath.
            s.On(Head);
            for (int i = 0; i < (s.Fine ? 9 : 5); i++)
            {
                float a = i * 360f / (s.Fine ? 9 : 5) + 9 * Fixed(i, 1);
                var at = new Vector3(Mathf.Sin(a * Rad) * 0.082f, 2.1f + 0.012f * Mathf.Cos(a * Rad), Mathf.Cos(a * Rad) * 0.1f);
                s.Ball(at, new Vector3(0.019f, 0.013f, 0.019f) * (0.7f + 0.6f * Fixed(i, 2)), i % 3 == 1 ? Ink.OldBone : Ink.Fungus, -90, 5, 3, 0.1f, Quaternion.Euler(20 * Mathf.Cos(i * 2.4f), a, 30));
                Tube(s, new[] { at, at + new Vector3(Mathf.Sin((a + 40) * Rad) * 0.045f, 0.035f, Mathf.Cos((a + 40) * Rad) * 0.045f) }, new[] { 0.006f, 0.001f }, Ink.DeadBark, 3);
            }
        }

        /// The bride's veil falls behind her face; the other one's is a hood of wet cloth.
        static void Veil(Shape s, int kind)
        {
            bool hood = kind == 2;
            s.Group = 11;
            s.Tone = hood ? -0.12f : -0.06f;
            s.Bones = Hang(Head, HairB, 0.08f, hairJoints);
            float wider = hood ? 0.72f : 1; // its opening
            s.Loft(14, Ink.DeepShroud, new[] { new Ring(1.12f, 0.24f, 0.1f, 0.27f, -0.02f, -0.58f, 0.08f, 66 * wider), new Ring(1.42f, 0.21f, 0.1f, 0.22f, -0.01f, -0.2f, 0.07f, 62 * wider), new Ring(1.7f, 0.16f, 0.11f, 0.18f, 0, 0, 0.05f, 56 * wider), new Ring(1.9f, 0.108f, 0.112f, 0.142f, 0, 0.05f, 0.02f, 52 * wider), new Ring(2.05f, 0.094f, 0.115f, 0.13f, 0, 0.08f, 0, 38), new Ring(2.13f, 0.074f, 0.09f, 0.104f, 0, 0.1f, 0, 14), new Ring(2.175f, 0.012f, 0.015f, 0.018f, 0, 0.1f, 0, 1) }, true, 5, 2,
                p => p.y < 1.15f ? new Vector4(0, 0.2f * (Fixed(Mathf.Round(Mathf.Atan2(p.x, p.z) * 6), kind) - 0.5f), 0, 0) : Vector4.zero, Ink.DeepShroud);
            if (!hood) return;
            // A crown of thorns holds it.
            s.On(Head);
            for (int i = 0; i < (s.Fine ? 11 : 6); i++)
            {
                float a = i * 360f / (s.Fine ? 11 : 6), high = 0.07f + 0.11f * Fixed(i, 5);
                Vector3 at = new Vector3(Mathf.Sin(a * Rad) * 0.092f, 2.075f, Mathf.Cos(a * Rad) * 0.112f), way = new Vector3(at.x * 3.4f, 1, at.z * 3.4f).normalized;
                Tube(s, new[] { at - way * 0.02f, at + way * high * 0.5f + new Vector3(0.01f, 0, 0.01f), at + way * high }, new[] { 0.011f, 0.008f, 0.001f }, Ink.DeadBark, 4, 0.1f);
                float b = a + 360f / (s.Fine ? 11 : 6);
                s.Rod(at, new Vector3(Mathf.Sin(b * Rad) * 0.092f, 2.078f, Mathf.Cos(b * Rad) * 0.112f), 0.008f, 0.008f, Ink.DeadBark, 4, 0.05f);
            }
        }

        /// The shader is found by name while building only; in the game the material brings it along.
        public static Material GhostMaterial(Texture2D colours, Texture2D light)
        {
            var ghost = new Material(Shader.Find("ProtectTheKing/Ghost")) { name = "Creature Ghost" };
            ghost.SetTexture("_BaseMap", colours);
            return ghost;
        }

        // ---------------------------------------------------------------- Movement

        public override float Impact(CreatureMove move) => move == CreatureMove.Low ? 0.78f : move == CreatureMove.Scream ? 0.62f : move == CreatureMove.Great ? 1.2f : move == CreatureMove.Doom ? 1.6f : move == CreatureMove.Attack ? 0.55f : move == CreatureMove.Heavy ? 1.02f : move == CreatureMove.Emerge ? 1.2f : 0.45f;

        public override float Length(CreatureMove move)
        {
            switch (move)
            {
                case CreatureMove.Emerge: return 2;
                case CreatureMove.Attack: return 1.3f;
                case CreatureMove.Heavy: return 2.2f;
                case CreatureMove.Scream: return 2;
                case CreatureMove.Hit: return 0.55f;
                case CreatureMove.Down: return 1.5f;
                case CreatureMove.Daze: return 1.6f;
                case CreatureMove.Low: return 1.6f;
                case CreatureMove.Great: return 2.4f;
                case CreatureMove.Doom: return 3.1f;
                default: return 2.4f;
            }
        }

        public override float Thick => 0.21f;
        public override bool Target(int bone, out BodyPart part, out Vector3 middle)
        {
            middle = Vector3.zero;
            part = bone == Core ? BodyPart.Belly : bone == Chest ? BodyPart.Chest : bone == Head ? BodyPart.Head : bone >= ArmR ? BodyPart.ArmR : BodyPart.ArmL;
            if (bone >= ArmL) middle.y = -0.2f;
            return bone <= Head || bone >= ArmL && bone < SleeveL && (bone - ArmL) % 3 < 2;
        }

        /// Hands and elbows as seen from the chest. Aim: how much a hand goes through the target instead.
        struct Pose
        {
            public Vector3 handL, handR, elbowL, elbowR, core, chest, shift, head;
            public float clawL, clawR, aimL, aimR, jaw, gaze, swirl, spread;

            public void To(in Pose other, float k)
            {
                handL = Vector3.LerpUnclamped(handL, other.handL, k); handR = Vector3.LerpUnclamped(handR, other.handR, k);
                elbowL = Vector3.LerpUnclamped(elbowL, other.elbowL, k); elbowR = Vector3.LerpUnclamped(elbowR, other.elbowR, k);
                core = Vector3.LerpUnclamped(core, other.core, k); chest = Vector3.LerpUnclamped(chest, other.chest, k); shift = Vector3.LerpUnclamped(shift, other.shift, k); head = Vector3.LerpUnclamped(head, other.head, k);
                clawL = Mathf.LerpUnclamped(clawL, other.clawL, k); clawR = Mathf.LerpUnclamped(clawR, other.clawR, k); aimL = Mathf.LerpUnclamped(aimL, other.aimL, k); aimR = Mathf.LerpUnclamped(aimR, other.aimR, k);
                jaw = Mathf.LerpUnclamped(jaw, other.jaw, k); gaze = Mathf.LerpUnclamped(gaze, other.gaze, k); swirl = Mathf.LerpUnclamped(swirl, other.swirl, k); spread = Mathf.LerpUnclamped(spread, other.spread, k);
            }

            /// Left becomes right.
            public void Mirror()
            {
                (handL, handR) = (Flip(handR), Flip(handL)); (elbowL, elbowR) = (Flip(elbowR), Flip(elbowL)); (clawL, clawR) = (clawR, clawL); (aimL, aimR) = (aimR, aimL);
                core.y = -core.y; core.z = -core.z; chest.y = -chest.y; chest.z = -chest.z; head.y = -head.y; head.z = -head.z; shift.x = -shift.x;
            }
            static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);
        }

        readonly Vector3[] shreds = new Vector3[28];
        readonly Vector2[] wind = new Vector2[3]; // what the first, second and third part of all cloth feel, each later than the one before
        SkinnedMeshRenderer skin;
        Pose before, shown;
        Vector3 goal, velocity, sleeveL, sleeveR;
        Vector2 gaze;
        float mix, seed, hunting, flip = 1, whirl, tear, tilt, tiltTo, tiltAt, swirl, spread;
        bool acting;

        public override void Step(float dt, in CreatureNow now)
        {
            if (!ready)
            {
                Wake();
                seed = Next(0, 50);
                skin = bones[0].parent.GetComponent<SkinnedMeshRenderer>();
                sleeveL = sleeveR = Vector3.down;
            }
            clock += dt;
            size = bones[0].parent.localScale.y; // another one when it is a champion
            if (Begins(now))
            {
                if (acting) { before = shown; mix = 1; }
                flip = now.move == CreatureMove.Attack ? -flip : Next() < 0.5f ? -1 : 1;
                if (now.move == CreatureMove.Die) for (int i = 0; i < shreds.Length; i++) shreds[i] = new Vector3(Next(-0.42f, 0.42f), Next(0.1f, 0.6f), Next(-0.42f, 0.42f)) + reel.way * (reel.force * Next(0.4f, 1.5f)); // the blow takes her along
            }
            else if (acting && now.time < 0) { before = shown; mix = 1; } // broken off
            acting = now.time >= 0;
            hunting = Mathf.MoveTowards(hunting, now.mood == CreatureMood.Hunt ? 1 : 0, dt * 1.8f);
            velocity = Vector3.Lerp(velocity, now.velocity / size, Follow(7, dt));
            goal = now.looks ? now.target / size : new Vector3(0, 1.3f, 2);
            var felt = new Vector2(velocity.x, velocity.z);
            wind[0] = Vector2.Lerp(wind[0], felt, Follow(5, dt));
            wind[1] = Vector2.Lerp(wind[1], wind[0], Follow(3.6f, dt));
            wind[2] = Vector2.Lerp(wind[2], wind[1], Follow(2.6f, dt));
            whirl = Mathf.Lerp(whirl, Mathf.Clamp(now.turning * -0.16f, -46, 46), Follow(3, dt));

            var pose = Usual();
            if (acting) Perform(ref pose, now.move, now.time);
            if (mix > 0) { pose.To(before, Ease(0, 1, mix)); mix -= dt / 0.2f; }
            shown = pose;
            if (now.mannered > 0) Behave(ref pose, now.manner, now.mannered);
            if (now.hidden > 0) Curl(ref pose, now.hidden);
            reel.Step(dt);
            if (reel.Busy)
            {
                pose.core += reel.hips.at; pose.chest += reel.chest.at; pose.head += reel.head.at; pose.shift += reel.shift.at * 1.6f;
                pose.handL += reel.armL.at; pose.handR += reel.armR.at;
                pose.swirl = Mathf.Max(pose.swirl, Mathf.Min(0.8f, reel.chest.at.magnitude * 0.02f));
            }
            tear = now.dead > 0 ? Ease(0.2f, 1, now.dead) : 0;
            if (acting && now.move == CreatureMove.Down)
            {
                // The blow goes through her and takes half of her along; she gathers herself again.
                if (now.time < dt * 1.5f) for (int i = 0; i < shreds.Length; i++) shreds[i] = reel.way * (Mathf.Clamp(reel.force, 0.6f, 2) * Next(0.1f, 0.6f)) + new Vector3(Next(-0.2f, 0.2f), Next(-0.15f, 0.3f), Next(-0.2f, 0.2f));
                tear = 0.75f * Ease(0, 0.12f, now.time) * (1 - Ease(0.35f, 1.4f, now.time));
            }

            float gone = Mathf.Max(now.hidden, 0.09f + 0.09f * Drift(0.8f, seed + 4)); // she is never quite there
            if (reel.Busy) gone = Mathf.Max(gone, 0.5f * Mathf.Clamp01((reel.chest.at.magnitude + reel.head.at.magnitude * 0.6f + reel.hips.at.magnitude * 0.5f) / 34)); // as much of her flickers away as the blow has thrown her
            if (acting && now.move == CreatureMove.Down) gone = Mathf.Max(gone, 0.65f * Ease(0, 0.12f, now.time) * (1 - Ease(0.4f, 1.3f, now.time)));
            if (now.dead > 0) gone = Mathf.Max(gone, Ease(0.12f, 0.98f, now.dead));
            skin.SetShaderUserValue((uint)(Mathf.Clamp01(gone) * 65535));

            Move(dt, now, pose, gone);
        }

        /// Hanging in the air, or gliding with her hands ahead.
        Pose Usual()
        {
            float ahead = Mathf.Clamp(velocity.z, -2, 6.5f), fast = Mathf.Clamp01(ahead / 4), a = Drift(0.9f, seed), b = Drift(0.75f, seed + 5);
            var p = new Pose
            {
                handR = new Vector3(0.36f + 0.05f * a, -0.42f + 0.07f * b, 0.3f + 0.06f * a), handL = new Vector3(-0.27f + 0.05f * b, -0.27f - 0.08f * a, 0.46f + 0.06f * b),
                elbowR = new Vector3(0.25f, -0.7f, -1), elbowL = new Vector3(-0.35f, -0.8f, -0.8f),
                clawR = 0.45f + 0.25f * Drift(1.3f, seed + 2), clawL = 0.4f + 0.25f * Drift(1.1f, seed + 7),
                core = new Vector3(3.6f * ahead, 0, -2.4f * Mathf.Clamp(velocity.x, -5, 5)), chest = new Vector3(8 + 3 * a, 6 * b, 3 * a),
                head = new Vector3(0, 0, 0), jaw = 0.1f + 0.08f * b, gaze = 1, swirl = 0.1f
            };
            var hunt = p;
            hunt.handR = new Vector3(0.24f + 0.04f * a, 0.1f + 0.07f * b, 0.62f + 0.06f * a); hunt.handL = new Vector3(-0.22f + 0.04f * b, -0.04f - 0.07f * a, 0.68f + 0.05f * b);
            hunt.elbowR = new Vector3(1, -0.4f, -0.3f); hunt.elbowL = new Vector3(-1, -0.4f, -0.3f);
            hunt.clawR = 0.15f + 0.2f * Drift(2.9f, seed + 2); hunt.clawL = 0.1f + 0.2f * Drift(2.5f, seed + 7);
            hunt.jaw = 0.45f + 0.15f * a;
            p.To(hunt, Mathf.Max(Ease(0, 1, hunting), 0.75f * fast));
            return p;
        }

        void Perform(ref Pose p, CreatureMove move, float t)
        {
            Pose usual = p, to = p;
            if (move == CreatureMove.Great) { t = Drawn(t, Impact(move), 0.78f); move = CreatureMove.Low; }
            else if (move == CreatureMove.Doom) { t = Drawn(t, Impact(move), 1.02f); move = CreatureMove.Heavy; }
            switch (move)
            {
                case CreatureMove.Low:
                {
                    // Both claws cross before her throat, then tear apart whatever is between them.
                    to.handR = new Vector3(-0.34f, 0.26f, 0.3f); to.handL = new Vector3(0.34f, 0.2f, 0.34f); to.elbowR = new Vector3(1, 0.4f, 0.2f); to.elbowL = new Vector3(-1, 0.4f, 0.2f); to.clawL = to.clawR = -0.25f;
                    to.core = new Vector3(-14, 0, 0); to.chest = new Vector3(20, 0, 0); to.shift = new Vector3(0, -0.12f, -0.25f); to.head = new Vector3(-18, 0, 10 * flip); to.jaw = 0.35f; to.swirl = 0.6f;
                    p.To(to, Ease(0, 0.48f, t));
                    float rip = Rush(0.56f, 0.78f, t);
                    to.handR = new Vector3(0.75f, -0.05f, 0.45f); to.handL = new Vector3(-0.75f, -0.1f, 0.42f); to.clawL = to.clawR = 0.5f; to.core = new Vector3(24, 0, 0); to.chest = new Vector3(4, 0, 0); to.shift = new Vector3(0, 0.02f, 0.7f); to.jaw = 1.2f; to.head = new Vector3(-10, 0, -8 * flip);
                    p.To(to, rip);
                    p.handR.z += 0.45f * Mathf.Sin(rip * Mathf.PI); p.handL.z += 0.45f * Mathf.Sin(rip * Mathf.PI);
                    p.To(usual, Ease(1.05f, 1.6f, t));
                    break;
                }
                case CreatureMove.Daze:
                {
                    float k = Ease(0, 0.14f, t) * (1 - Ease(1, 1.58f, t)), reels = Mathf.Sin(t * 5) * k;
                    to.handR = new Vector3(0.7f, 0.3f, -0.1f); to.handL = new Vector3(-0.7f, 0.2f, -0.15f); to.clawL = to.clawR = -0.3f; to.core = new Vector3(-22, 0, 8 * reels); to.chest = new Vector3(-16, 20 * flip + 14 * reels, 0); to.head = new Vector3(26, 22 * reels, 20 * flip); to.gaze = 0; to.shift = new Vector3(0.08f * reels, -0.12f, -0.4f); to.jaw = 0.9f; to.swirl = 0.8f; to.spread = 0.5f;
                    p.To(to, k);
                    break;
                }
                case CreatureMove.Attack:
                {
                    // One claw goes back over the shoulder, then through somebody as if he were not there.
                    float hit = Impact(move), spent = 1 - Mathf.Clamp01((t - hit) / 0.3f);
                    if (flip < 0) { usual.Mirror(); p = to = usual; }
                    to.handR = new Vector3(0.42f, 0.5f, -0.28f); to.elbowR = new Vector3(1, 0.3f, -0.4f); to.clawR = -0.2f; to.handL = new Vector3(-0.25f, 0.05f, 0.6f);
                    to.core = new Vector3(-10, 10, 0); to.chest = new Vector3(-6, 34, -8); to.shift = new Vector3(0, 0.1f, -0.22f); to.jaw = 0.7f; to.swirl = 0.3f;
                    p.To(to, Ease(0, 0.33f, t));
                    to.handR = new Vector3(0.05f, 0.05f, 0.85f); to.aimR = 1; to.clawR = 0.1f; to.handL = new Vector3(-0.5f, -0.2f, -0.2f);
                    to.core = new Vector3(26, -8, 0); to.chest = new Vector3(16, -26, 6); to.shift = new Vector3(0, -0.06f, 0.72f); to.jaw = 1;
                    p.To(to, Rush(0.33f, hit, t));
                    to.handR = new Vector3(-0.45f, -0.5f, 0.45f); to.aimR = 0; to.clawR = 0.9f; to.elbowR = new Vector3(0.8f, 0.5f, 0);
                    to.core = new Vector3(20, -20, 0); to.chest = new Vector3(20, -38, 8); to.shift = new Vector3(-0.08f, -0.05f, 0.85f); to.jaw = 0.8f;
                    p.To(to, 1 - spent * spent);
                    p.To(usual, Ease(0.86f, Length(move), t));
                    if (flip < 0) p.Mirror();
                    break;
                }
                case CreatureMove.Heavy:
                {
                    // She rises with open arms, falls on somebody and holds him.
                    float hit = Impact(move), hold = Ease(hit, hit + 0.1f, t), shake = Mathf.Sin(t * 41) * hold;
                    to.handR = new Vector3(0.72f, 0.38f, 0.12f); to.handL = new Vector3(-0.72f, 0.34f, 0.12f); to.elbowR = new Vector3(0.4f, -1, -0.5f); to.elbowL = new Vector3(-0.4f, -1, -0.5f); to.clawL = to.clawR = -0.3f;
                    to.core = new Vector3(-12, 0, 0); to.chest = new Vector3(-16, 0, 0); to.shift = new Vector3(0, 0.36f, -0.12f); to.jaw = 0.85f; to.head = new Vector3(-6, 0, 12 * flip); to.swirl = 0.7f; to.spread = 0.5f;
                    p.To(to, Ease(0, 0.68f, t));
                    float fall = Rush(0.72f, hit, t);
                    to.handR = new Vector3(-0.08f, 0.12f, 0.62f); to.handL = new Vector3(0.1f, 0.02f, 0.58f); to.elbowR = new Vector3(1, -0.1f, 0.2f); to.elbowL = new Vector3(-1, -0.1f, 0.2f); to.clawL = to.clawR = 1; to.aimR = to.aimL = 0.55f;
                    to.core = new Vector3(20, 0, 0); to.chest = new Vector3(26 + shake, 1.5f * shake, 0); to.shift = new Vector3(0, -0.02f, 0.62f); to.jaw = 1.05f; to.head = new Vector3(-12 + 2 * shake, 0, 20 * flip); to.swirl = 0.35f; to.spread = -0.2f;
                    p.To(to, fall);
                    p.handR.x += 0.32f * Mathf.Sin(fall * Mathf.PI); p.handL.x -= 0.32f * Mathf.Sin(fall * Mathf.PI);
                    p.To(usual, Ease(1.55f, 2.2f, t));
                    break;
                }
                case CreatureMove.Scream:
                {
                    to.handR = new Vector3(0.12f, -0.12f, 0.24f); to.handL = new Vector3(-0.12f, -0.05f, 0.26f); to.clawL = to.clawR = 0.9f; to.core = new Vector3(8, 0, 0); to.chest = new Vector3(26, 0, 0); to.head = new Vector3(26, 0, 0); to.gaze = 0.2f; to.shift = new Vector3(0, -0.16f, 0); to.jaw = 0;
                    p.To(to, Ease(0, 0.36f, t));
                    float roar = Ease(0.36f, 0.56f, t), shake = Mathf.Sin(t * 57) * roar;
                    to.handR = new Vector3(0.56f, -0.42f + 0.015f * shake, -0.05f); to.handL = new Vector3(-0.56f, -0.36f - 0.015f * shake, -0.05f); to.elbowR = new Vector3(0.6f, 0.5f, -1); to.elbowL = new Vector3(-0.6f, 0.5f, -1); to.clawL = to.clawR = -0.35f + 0.1f * shake;
                    to.core = new Vector3(-10, 0, 0); to.chest = new Vector3(-22 + shake, 3 * Mathf.Sin(t * 9), 0); to.head = new Vector3(-34 + 1.6f * shake, 0, 7 * Mathf.Sin(t * 8)); to.shift = new Vector3(0, 0.2f, 0); to.jaw = 1.5f + 0.1f * shake; to.gaze = 0; to.swirl = 1; to.spread = 0.8f;
                    p.To(to, roar);
                    p.To(usual, Ease(1.5f, Length(move), t));
                    break;
                }
                case CreatureMove.Hit:
                {
                    to.core += new Vector3(-20, 0, 9 * flip); to.chest += new Vector3(-12, 34 * flip, 10 * flip); to.head = new Vector3(14, -26 * flip, 18 * flip); to.shift = new Vector3(0.06f * flip, 0.05f, -0.3f); to.jaw = 1; to.swirl = 0.5f; to.spread = 0.3f;
                    to.handR += new Vector3(0.25f, 0.2f, 0.1f); to.handL += new Vector3(-0.25f, 0.2f, 0.1f); to.clawL = to.clawR = -0.2f;
                    p.To(to, Ease(0, 0.08f, t) * (1 - Ease(0.15f, Length(move), t)));
                    break;
                }
                case CreatureMove.Emerge:
                {
                    // Unfolds, and only then lifts her face.
                    float bowed = 1 - Ease(1.15f, 1.75f, t);
                    p.head.x += 34 * bowed; p.gaze *= 1 - bowed; p.swirl += 0.4f * bowed;
                    break;
                }
                case CreatureMove.Die:
                {
                    // Bent backwards by something, then torn apart from below.
                    float shake = Mathf.Sin(t * 49);
                    to.core = new Vector3(-16, 12 * flip, 0); to.chest = new Vector3(-30 + 2 * shake, 14 * flip, 0); to.head = new Vector3(-40, 20 * flip + 3 * shake, 0); to.gaze = 0; to.jaw = 1.5f; to.shift = new Vector3(0, 0.26f, -0.15f); to.swirl = 1; to.spread = 1;
                    to.handR = new Vector3(0.62f, 0.42f, 0.02f); to.handL = new Vector3(-0.62f, 0.3f, -0.08f); to.elbowR = new Vector3(0, -1, -0.5f); to.elbowL = new Vector3(0, -1, -0.5f); to.clawL = to.clawR = -0.3f;
                    p.To(to, Ease(0, 0.4f, t));
                    break;
                }
            }
        }

        /// Alone she weeps, her face in her hands, or hangs in the mist and turns her head after something that is not there.
        void Behave(ref Pose p, Manner manner, float k)
        {
            var to = p;
            float sob = Mathf.Max(0, Mathf.Sin(clock * 2.6f)) * Mathf.Max(0, Mathf.Sin(clock * 0.7f + seed));
            if (manner == Manner.Weep || manner == Manner.Sit || manner == Manner.Sleep)
            {
                to.handR = new Vector3(0.07f, 0.17f, 0.24f); to.handL = new Vector3(-0.07f, 0.19f, 0.24f); to.elbowR = new Vector3(0.7f, -1, 0.1f); to.elbowL = new Vector3(-0.7f, -1, 0.1f); to.clawL = to.clawR = 0.25f;
                to.core = new Vector3(10, 0, 0); to.chest = new Vector3(24 + 7 * sob, 0, 4 * Drift(0.6f, seed)); to.head = new Vector3(24 + 5 * sob, 0, 6 * Drift(0.5f, seed)); to.gaze = 0; to.jaw = 0.15f; to.shift = new Vector3(0, -0.3f + 0.03f * sob, 0);
            }
            else { to.head += new Vector3(4, 0, 0); to.gaze = 0.6f; to.jaw = 0.1f; to.shift = new Vector3(0, 0.12f * Drift(0.5f, seed), 0); }
            p.To(to, k);
        }

        /// While she is only mist she is bent over herself, low above the ground.
        static void Curl(ref Pose p, float hidden)
        {
            var curled = p;
            curled.handR = new Vector3(-0.12f, -0.06f, 0.2f); curled.handL = new Vector3(0.12f, -0.12f, 0.18f); curled.clawL = curled.clawR = 0.8f;
            curled.core = new Vector3(16, 0, 0); curled.chest = new Vector3(38, 0, 0); curled.head = new Vector3(30, 0, 0); curled.shift = new Vector3(0, -0.45f, -0.1f); curled.gaze = 0; curled.jaw = 0; curled.swirl = 0.9f; curled.spread = 0.5f;
            p.To(curled, hidden);
        }

        /// Parts come loose from each other while she is torn apart.
        void Set(int bone, Vector3 at, Quaternion way) => Put(bone, at + shreds[bone] * tear, way);

        /// The push of the air: how far something hanging swings back, never beyond the horizontal.
        static float Pushed(float speed, float light) => speed * light / (1 + Mathf.Abs(speed) * light * 0.0105f);

        void Move(float dt, in CreatureNow now, in Pose p, float gone)
        {
            swirl = Mathf.Lerp(swirl, p.swirl, Follow(5, dt));
            spread = Mathf.Lerp(spread, p.spread, Follow(5, dt));
            var hover = new Vector3(0.05f * Drift(0.5f, seed + 8), 0.07f * Drift(0.85f, seed + 1), 0.04f * Drift(0.43f, seed + 3));
            var core = Quaternion.Euler(p.core);
            // She leans from the chest downwards: the head stays where it is, the rest trails.
            Set(Core, rests[Core] + p.shift + hover + new Vector3(0, -0.012f, -0.012f) * Mathf.Max(0, p.core.x), core);
            Vector3 chest = place[Core] + core * (rests[Chest] - rests[Core]);
            var chestTurn = core * Quaternion.Euler(p.chest);
            Set(Chest, chest, chestTurn);

            Vector3 neck = chest + chestTurn * (rests[Head] - rests[Chest]);
            Vector2 look;
            if (now.looks)
            {
                Vector3 to = goal - neck - Vector3.up * 0.15f;
                look = new Vector2(Mathf.Clamp(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, -78, 78), Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -35, 40));
            }
            else look = new Vector2(40 * Drift(0.37f, seed + 6), 10 + 6 * Drift(0.5f, seed));
            gaze = Vector2.Lerp(gaze, look, Follow(5, dt));
            // The head lies on one side, stays there, and is suddenly on the other.
            if (clock > tiltAt) { tiltAt = clock + Next(1.4f, 5); tiltTo = Next(-24, 24); }
            tilt = Mathf.Lerp(tilt, tiltTo, Follow(11, dt));
            var straight = Quaternion.Euler(gaze.y, gaze.x, tilt);
            var headTurn = Quaternion.Slerp(chestTurn, straight, p.gaze) * Quaternion.Euler(p.head);
            Set(Head, neck, headTurn);
            Set(Jaw, neck + headTurn * (rests[Jaw] - rests[Head] + new Vector3(0, -0.055f, 0.004f) * p.jaw), headTurn * Quaternion.Euler(15 * p.jaw, 0, 0));
            Put(Eye, neck + headTurn * (rests[Eye] - rests[Head]), headTurn);
            bones[Eye].localScale = Vector3.one * (0.001f + Mathf.Clamp01(1.25f - 1.6f * gone));

            Arm(ArmL, SleeveL, -1, p.handL, p.elbowL, p.aimL, p.clawL, chestTurn, ref sleeveL, dt);
            Arm(ArmR, SleeveR, 1, p.handR, p.elbowR, p.aimR, p.clawR, chestTurn, ref sleeveR, dt);

            // Hair: drifts up and outwards, and streams back in the wind.
            Strand(HairB, 2, headTurn, 9, 14, 58, 0.3f, 1, 1);
            Strand(HairL, 2, headTurn, 8, 13, 46, -1, 0.7f, 2.3f);
            Strand(HairR, 2, headTurn, 7, 13, 52, 0.8f, -0.45f, 4.1f);
            // The shroud hangs from the hips, but follows them only in part.
            var hips = Quaternion.Slerp(Quaternion.identity, core, 0.45f);
            Strand(Front, 2, hips, 6, 13, 34, 0, -1, 0.4f);
            Strand(Left, 2, hips, 6, 14, 34, -1, 0, 1.9f);
            Strand(Right, 2, hips, 6, 14, 34, 1, 0, 3.3f);
            Strand(Back, 3, hips, 6, 15, 34, 0, 1, 5.2f);
        }

        /// A chain of bones in slow water. Side and behind: where its end floats to; still, light and lifted: how much it moves by itself, in the wind, and when everything flies.
        void Strand(int first, int count, Quaternion from, float still, float light, float lifted, float side, float behind, float own)
        {
            bool hair = first < Front;
            float flying = hair ? swirl : spread, up = lifted * flying + (hair ? 9 : 4);
            still *= 1 + flying;
            Vector3 joint = first >= Front ? place[Core] - shreds[Core] * tear + turn[Core] * (rests[first] - rests[Core]) : place[Head] - shreds[Head] * tear + turn[Head] * (rests[first] - rests[Head]);
            var hang = hair ? Quaternion.Slerp(Quaternion.identity, from, 0.35f) : from;
            for (int i = 0; i < count; i++)
            {
                float later = i * 0.95f, a = Mathf.Sin(clock * 1.35f + seed + own - later) + 0.6f * Mathf.Sin(clock * 2.2f + own * 3 - later * 1.4f), b = Mathf.Sin(clock * 1.1f + own * 2 - later) + 0.6f * Mathf.Sin(clock * 1.9f + own - later * 1.3f);
                var push = wind[i];
                float further = 1 + 0.35f * i, back = Pushed(push.y, light) * (0.75f + 0.25f * i) + (behind * up + still * a) * further, aside = Pushed(push.x, light) * -(0.75f + 0.25f * i) + (side * up + still * b) * further;
                var way = Quaternion.Euler(0, whirl * further, 0) * Quaternion.Euler(Mathf.Clamp(back, -100, 100), 0, Mathf.Clamp(aside, -85, 85)) * hang;
                Set(first + i, joint, way);
                if (i + 1 < count) joint += way * (rests[first + i + 1] - rests[first + i]);
            }
        }

        void Arm(int bone, int sleeve, int side, Vector3 hand, Vector3 elbow, float aim, float claw, Quaternion chestTurn, ref Vector3 hangs, float dt)
        {
            Vector3 chest = place[Chest] - shreds[Chest] * tear, from = chest + chestTurn * (Shoulder(side) - rests[Chest]), to = from + chestTurn * (hand - new Vector3(shoulder.x * side, 0, 0));
            // Through the target, not up to it.
            if (aim > 0) to = Vector3.LerpUnclamped(to, new Vector3(goal.x, Mathf.Clamp(goal.y, 0.3f, 2.2f), goal.z + 0.2f), aim);
            Limb(from, to, Upper, Fore, chestTurn * elbow, out var upper, out var lower, out var middle, out var end);
            Set(bone, from, upper);
            Set(bone + 1, middle, lower);
            Set(bone + 2, end, lower * Quaternion.Euler(44 * claw - 8, 0, side * 5 * Drift(1.2f, seed + side)));
            // The sleeve's end sinks slowly, and stays behind when the arm moves.
            Vector3 along = (end - middle) / Fore, down = new Vector3(Pushed(-wind[1].x, 0.12f), -1, Pushed(-wind[1].y, 0.12f)).normalized;
            hangs = Vector3.Lerp(hangs, along * 0.62f + down * (0.75f + 0.12f * Drift(1.3f, seed + side * 3)), Follow(6, dt));
            Vector3 way = hangs.sqrMagnitude > 0.02f ? hangs.normalized : along;
            Set(sleeve, middle + along * 0.1f, Along(way, lower * Vector3.forward));
        }
    }
}
