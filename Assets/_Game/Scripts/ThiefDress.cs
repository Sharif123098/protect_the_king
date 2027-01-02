using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the robbers are made of: bodies of different build, and clothes that were sewn, stolen or mended. No two of the gang wear the same.
    sealed partial class ThiefRig
    {
        /// Tunic: sewn up to the neck. Vest: open leather over bare skin. Coat: long, open below. Jerkin: quilted, with plates. Poncho: a blanket with a hole. Shirt: open at the chest, sleeves rolled up.
        enum Dress { Tunic, Vest, Coat, Jerkin, Poncho, Shirt }
        enum Shoe { Boots, Wraps, Bare }

        /// How one of the gang looks.
        sealed class Look
        {
            public Cover cover; public Tool tool; public Dress dress; public Shoe shoe;
            public Ink coat, under = Ink.Sack, legs, cloak, cloth, hair = Ink.Hair, skin = Ink.Skin; // cloth: hood, kerchief or hat
            public bool cape, mask, sack, rope, scar, patch, strap, pelt, plate, bandage;
            public int beard = 2, face; // as in FigureBody.Beard; 2: none
            public float wide = 1, tall = 1, belly, brawn = 1, bag = 1, age = 0.3f, mane = 0.05f; // mane: how low the hair hangs, 9 for none
        }

        static readonly Look[] looks =
        {
            new Look { cover = Cover.Hood, tool = Tool.Knife, dress = Dress.Jerkin, coat = Ink.Umber, under = Ink.DarkRag, legs = Ink.DarkRag, cloak = Ink.DeepRed, cloth = Ink.DeepRed, cape = true, mask = true, rope = true, face = 3, strap = true, plate = true }, // the one with the rope
            new Look { cover = Cover.Kerchief, tool = Tool.Club, dress = Dress.Shirt, coat = Ink.Sack, legs = Ink.Hide, cloak = Ink.Rag, cloth = Ink.Crimson, hair = Ink.Red, skin = Ink.Tan, beard = 0, wide = 1.1f, tall = 1.02f, brawn = 1.12f, belly = 0.03f, face = 8, mane = 0, bag = 1.2f },
            new Look { cover = Cover.Hood, tool = Tool.Staff, dress = Dress.Poncho, shoe = Shoe.Wraps, coat = Ink.DarkRag, under = Ink.Rag, legs = Ink.Rag, cloak = Ink.Sack, cloth = Ink.Sack, hair = Ink.Grey, beard = 5, wide = 0.92f, tall = 0.97f, brawn = 0.86f, age = 1, face = 14, bandage = true }, // the beggar
            new Look { cover = Cover.Hat, tool = Tool.Hatchet, dress = Dress.Coat, coat = Ink.Rust, under = Ink.Bone, legs = Ink.Umber, cloak = Ink.Leather, cloth = Ink.Leather, hair = Ink.Black, mask = true, rope = true, tall = 1.06f, wide = 0.98f, face = 21, mane = 0.01f, strap = true },
            new Look { cover = Cover.Bald, tool = Tool.Cudgel, dress = Dress.Vest, coat = Ink.Hide, legs = Ink.DeepRed, cloak = Ink.MattedFur, cloth = Ink.MattedFur, hair = Ink.Black, skin = Ink.Tan, pelt = true, beard = 3, scar = true, wide = 1.24f, tall = 1.08f, brawn = 1.35f, belly = 0.045f, mane = 9, age = 0.5f, face = 5, bag = 1.1f }, // the strong one
            new Look { cover = Cover.Hood, tool = Tool.Hatchet, dress = Dress.Tunic, coat = Ink.DeepMoss, legs = Ink.Umber, cloak = Ink.Rust, cloth = Ink.Rust, hair = Ink.Blond, cape = true, sack = true, beard = 4, wide = 0.96f, tall = 0.96f, face = 30, age = 0.1f }, // with the sack
            new Look { cover = Cover.Kerchief, tool = Tool.Knife, dress = Dress.Vest, shoe = Shoe.Bare, coat = Ink.Rag, legs = Ink.Sack, cloak = Ink.Rag, cloth = Ink.DarkRag, skin = Ink.Brown, hair = Ink.Black, mask = true, rope = true, wide = 0.94f, tall = 1.03f, brawn = 1, face = 33, mane = 0.03f, bandage = true, bag = 1.25f },
            new Look { cover = Cover.Hat, tool = Tool.Club, dress = Dress.Coat, coat = Ink.Hide, under = Ink.DeepRed, legs = Ink.Rag, cloak = Ink.DeepRed, cloth = Ink.Straw, hair = Ink.Grey, beard = 1, sack = true, patch = true, wide = 1.06f, belly = 0.06f, age = 0.9f, face = 41, mane = 0 },
            new Look { cover = Cover.Bare, tool = Tool.Hatchet, dress = Dress.Jerkin, coat = Ink.Boot, under = Ink.Rust, legs = Ink.Hide, cloak = Ink.MattedFur, cloth = Ink.DarkRag, hair = Ink.Blond, beard = 5, pelt = true, wide = 1.12f, tall = 1.05f, brawn = 1.15f, face = 47, mane = -0.03f, scar = true, strap = true }, // from the north
            new Look { cover = Cover.Bare, tool = Tool.Cudgel, dress = Dress.Tunic, shoe = Shoe.Wraps, coat = Ink.Shroud, legs = Ink.DarkRag, cloak = Ink.Moss, cloth = Ink.Moss, hair = Ink.Black, skin = Ink.Tan, beard = 4, cape = true, wide = 0.9f, tall = 0.94f, brawn = 0.9f, patch = true, age = 0.15f, face = 52, mane = 0.02f, strap = true },
            new Look { cover = Cover.Hood, tool = Tool.Staff, dress = Dress.Coat, coat = Ink.DeepMoss, under = Ink.Hide, legs = Ink.Moss, cloak = Ink.Umber, cloth = Ink.Umber, hair = Ink.Hair, beard = 1, tall = 1.08f, wide = 0.95f, face = 59, strap = true, bandage = true }, // the poacher
            new Look { cover = Cover.Kerchief, tool = Tool.Club, dress = Dress.Poncho, coat = Ink.Crimson, under = Ink.Umber, legs = Ink.Umber, cloak = Ink.Umber, cloth = Ink.Straw, hair = Ink.Black, skin = Ink.Brown, beard = 3, wide = 1.16f, belly = 0.07f, tall = 0.95f, brawn = 1.1f, face = 66, mane = 0.01f, scar = true }
        };

        public override void Draw(Shape s, int variant)
        {
            Look look = looks[variant % looks.Length];
            lots = new System.Random(31 + variant);
            s.Tone = -0.06f;
            Body(s, look);
            for (int limb = 0; limb < 4; limb++) if (limb < 2) ArmShape(s, limb, look); else LegShape(s, limb, look);
            Mug(s, look);
            Covers(s, look);
            Weapon(s, look.tool);
            if (look.cape) Cape(s, look);
            Bundle(s, look);
            float hem = 0.35f + 0.25f * R(0, 1), at = R(0, 90);
            s.Stain(p =>
            {
                // Mud from below, smoke and grease above.
                float mud = Mathf.Clamp01(1.3f - p.y / (hem * (0.5f + Mathf.PerlinNoise(p.x * 21 + at, p.z * 24 + p.y * 9)))) * (0.4f + 0.6f * Mathf.PerlinNoise(p.x * 48 + at, p.y * 26 + 90));
                float dirt = 0.3f * Mathf.PerlinNoise(p.x * 9 + at, p.y * 7 + p.z * 8 + 9) * (p.y < 1.6f ? 1 : 0.6f);
                return Color.Lerp(Color.white, new Color(0.56f, 0.46f, 0.36f), Mathf.Clamp01(mud * 0.9f + dirt));
            });
        }

        // ---------------------------------------------------------------- The trunk

        static readonly float[] highs = { 0.99f, 1.03f, 1.08f, 1.12f, 1.16f, 1.2f, 1.25f, 1.31f, 1.37f, 1.43f, 1.49f, 1.54f, 1.58f, 1.61f, 1.64f },
            halves = { 0.08f, 0.14f, 0.143f, 0.141f, 0.139f, 0.14f, 0.147f, 0.157f, 0.168f, 0.177f, 0.182f, 0.178f, 0.155f, 0.118f, 0.072f },
            fronts = { 0.06f, 0.1f, 0.104f, 0.102f, 0.101f, 0.103f, 0.109f, 0.119f, 0.127f, 0.127f, 0.118f, 0.101f, 0.083f, 0.07f, 0.056f },
            backs = { 0.06f, 0.11f, 0.112f, 0.102f, 0.094f, 0.092f, 0.095f, 0.102f, 0.11f, 0.114f, 0.113f, 0.107f, 0.097f, 0.084f, 0.066f };

        static float At(float[] of, float y) { int i = 1; while (i < highs.Length - 1 && highs[i] < y) i++; return Mathf.Lerp(of[i - 1], of[i], Mathf.InverseLerp(highs[i - 1], highs[i], y)); }
        static float Paunch(Look look, float y) => look.belly * Mathf.Exp(-Mathf.Pow((y - 1.17f) / 0.1f, 2));
        static float Half(Look look, float y) => At(halves, y) * (y < 1.6f ? look.wide : 1) + 0.5f * Paunch(look, y);
        static float Fore(Look look, float y) => At(fronts, y) * Mathf.Lerp(1, look.wide, 0.8f) + Paunch(look, y);

        /// A place on him: degrees from the front to his right, and how far off the skin.
        static Vector3 On(Look look, float y, float degrees, float off)
        {
            float a = degrees * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
            sin = Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 0.88f); cos = Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 0.88f);
            return V(sin * (Half(look, y) + off), y, cos * ((cos > 0 ? Fore(look, y) : At(backs, y)) + off));
        }

        /// Everything that lies around the trunk: from where to where, how thick, open in front by so many degrees.
        void Around(Shape s, Look look, Ink ink, float from, float to, float off, float open, Func<Vector3, Vector4> warp, Ink? lining = null, int rows = 11)
        {
            var rings = new Ring[rows + 1];
            for (int i = 0; i <= rows; i++) { float y = Mathf.Lerp(from, to, i / (float)rows); rings[i] = new Ring(y, Half(look, y) + off, Fore(look, y) + off, At(backs, y) + off, 0, i == 0 || i == rows ? -0.08f : 0, 0, open); }
            s.Loft(18, ink, rings, open > 0, 0, 2.27f, warp, lining);
        }

        /// How cloth lies: gathered over the belt, drawn towards the shoulders, and worn.
        Vector4 Creased(Vector3 p, float much)
        {
            float a = Mathf.Atan2(p.x, p.z), low = Mathf.Exp(-Mathf.Pow((p.y - 1.17f) / 0.055f, 2)), high = Mathf.Exp(-Mathf.Pow((p.y - 1.38f) / 0.12f, 2));
            float f = low * Mathf.Sin(a * 8 + p.y * 31 + seams) + 0.55f * high * Mathf.Sin(a * 5 - p.y * 24 + seams * 2) + 0.35f * Mathf.Sin(a * 3 + p.y * 17), o = (0.0075f * f + 0.012f * low) * much;
            return new Vector4(Mathf.Sin(a) * o, 0, Mathf.Cos(a) * o, Worn(p) + 0.08f * f * much);
        }

        /// Bare skin: breast, the line down the middle, ribs or belly.
        Vector4 Muscle(Vector3 p, float brawn)
        {
            if (p.z < 0) { float spine = Mathf.Exp(-Mathf.Pow(p.x / 0.018f, 2)); return new Vector4(0, 0, 0.007f * spine, -0.12f * spine + 0.3f * Worn(p)); }
            float x = Mathf.Abs(p.x), breast = Mathf.Exp(-Mathf.Pow((x - 0.075f) / 0.052f, 2) - Mathf.Pow((p.y - 1.445f) / 0.045f, 2)), line = Mathf.Exp(-Mathf.Pow(x / 0.01f, 2)) * Part(1.1f, 1.2f, p.y) * Part(1.52f, 1.48f, p.y);
            float under = Mathf.Exp(-Mathf.Pow((x - 0.075f) / 0.055f, 2) - Mathf.Pow((p.y - 1.387f) / 0.013f, 2)), rows = Part(0.07f, 0.05f, x) * Part(1.1f, 1.16f, p.y) * Part(1.38f, 1.34f, p.y) * Mathf.Sin(p.y * 105);
            return new Vector4(0, 0, (0.013f * breast - 0.005f * line + 0.0025f * rows) * brawn, (0.05f * breast - 0.15f * line - 0.16f * under + 0.04f * rows) * brawn + 0.3f * Worn(p));
        }

        float seams;

        void Body(Shape s, Look look)
        {
            float k = look.wide;
            seams = R(0, 6);
            bool open = look.dress == Dress.Vest || look.dress == Dress.Shirt || look.dress == Dress.Coat;
            bool bare = look.dress == Dress.Vest;
            s.Group = 1;
            s.Bones = Trunk;
            // What he has on his skin, or the skin itself.
            Ink first = bare || look.dress == Dress.Shirt ? look.skin : look.dress == Dress.Tunic ? look.coat : look.under;
            bool skin = first == look.skin;
            Around(s, look, first, 0.99f, 1.64f, 0, 0, skin ? p => Muscle(p, look.brawn) : p => Creased(p, 1), null, !s.Fine ? 6 : look.dress == Dress.Tunic || skin ? 15 : 8);
            // The neck: thicker on strong men, with its two cords and the apple.
            float thick = Mathf.Lerp(1, look.brawn, 0.6f);
            s.Loft(11, look.skin, new[] { new Ring(1.58f, 0.085f * thick, 0.05f, 0.062f, 0, -0.1f), new Ring(1.625f, 0.062f * thick, 0.052f, 0.058f, 0, -0.06f), new Ring(1.67f, 0.054f * thick, 0.05f, 0.055f, 0.004f, -0.06f), new Ring(1.715f, 0.052f * thick, 0.049f, 0.053f, 0.012f, -0.12f), new Ring(1.765f, 0.054f * thick, 0.05f, 0.058f, 0.018f, -0.16f) },
                false, 0, 2, p => { float x = Mathf.Abs(p.x), cord = p.z > 0 ? Mathf.Exp(-Mathf.Pow((x - 0.02f - (p.y - 1.62f) * 0.16f) / 0.009f, 2)) : 0, apple = p.z > 0 ? Mathf.Exp(-Mathf.Pow(x / 0.01f, 2) - Mathf.Pow((p.y - 1.69f) / 0.014f, 2)) : 0; return new Vector4(0, 0, 0.0045f * cord + 0.007f * apple, 0.05f * cord - 0.05f); });

            switch (look.dress)
            {
                case Dress.Tunic: Collar(s, look, look.coat); Laces(s, look, 1.44f, 1.56f, 0.014f, 3); Skirts(s, look, look.coat, 0.8f, false); break;
                case Dress.Vest:
                    s.Group = 9;
                    Around(s, look, look.coat, 1.06f, 1.6f, 0.014f, 24, p => new Vector4(0, 0, 0, Worn(p) + 0.05f * Mathf.Sin(p.y * 40 + p.x * 30)), Ink.DarkRag);
                    Seam(s, look, 1.08f, 1.55f, 27, 0.019f); Laces(s, look, 1.14f, 1.32f, 0.05f, 4);
                    Skirts(s, look, look.coat, 0.9f, true);
                    break;
                case Dress.Coat:
                    s.Group = 9;
                    Around(s, look, look.coat, 1.05f, 1.62f, 0.016f, 13, p => Creased(p, 0.8f), Ink.DarkRag);
                    Collar(s, look, look.coat, true);
                    if (s.Fine) for (int i = 0; i < 5; i++) foreach (int side in new[] { -1, 1 }) s.Ball(On(look, 1.17f + i * 0.085f, side * 19, 0.021f), V(0.0095f, 0.0095f, 0.006f), i == 3 && side > 0 ? Ink.Bone : Ink.Iron, -90, 6, 3); // one was sewn on later
                    Skirts(s, look, look.coat, 0.6f, true);
                    break;
                case Dress.Jerkin:
                    s.Group = 9;
                    // Stuffed rolls of leather, one under the other, with rivets between them.
                    Around(s, look, look.coat, 1.06f, 1.6f, 0.014f, 0, p => { float roll = Mathf.Abs(Mathf.Sin(p.y * 44)); Vector3 o = V(p.x, 0, p.z).normalized * (0.008f * roll); return new Vector4(o.x, 0, o.z, 0.5f * Worn(p) - 0.18f * (1 - roll)); }, null, s.Fine ? 22 : 8);
                    if (s.Fine) for (int i = 0; i < 4; i++) for (int j = -2; j <= 2; j++) s.Ball(On(look, 1.1424f + i * 0.0714f * (i > 2 ? 1.33f : 1) + (i > 2 ? 0.0714f : 0), j * 24, 0.016f), V(0.0065f, 0.0065f, 0.004f), Ink.Iron, -90, 5, 3);
                    Collar(s, look, look.under);
                    for (int i = 0; i < 11; i++)
                    {
                        // Its skirt is a row of thick straps.
                        float a = i * 360f / 11 + 16; bool left = a > 180;
                        s.Bones = p => (Hips, First(left ? LegL : LegR), 0.6f * Part(1.05f, 0.85f, p.y));
                        Vector3 up = On(look, 1.07f, a, 0.014f), low = On(look, 1.03f, a, 0.04f) + Vector3.down * R(0.17f, 0.2f);
                        s.Box((up + low) / 2, V(0.07f * k, (up - low).magnitude, 0.01f), look.coat, Quaternion.LookRotation(V(up.x, 0, up.z).normalized) * Quaternion.Euler(-7, 0, R(-2, 2)), R(-0.1f, 0.05f), 1.1f);
                        if (s.Fine) s.Ball(low + Vector3.up * 0.025f + V(up.x, 0, up.z).normalized * 0.007f, V(0.007f, 0.007f, 0.004f), Ink.Iron, -90, 5, 3);
                    }
                    break;
                case Dress.Poncho: Collar(s, look, look.under); Skirts(s, look, look.under, 0.78f, false); Blanket(s, look); break;
                case Dress.Shirt:
                    s.Group = 9;
                    Around(s, look, look.coat, 1.03f, 1.62f, 0.008f, 15, p => Creased(p, 1.3f), Ink.DarkRag);
                    Seam(s, look, 1.12f, 1.58f, 17, 0.014f);
                    for (int side = -1; side <= 1; side += 2) Band(s, look, Ink.Leather, 0.026f, 0.018f, side, true);
                    Skirts(s, look, look.coat, 0.88f, true);
                    break;
            }
            // A belt with a buckle, or a sash that is knotted at his side.
            s.Group = 9;
            s.On(Hips);
            float off = look.dress == Dress.Tunic || look.dress == Dress.Poncho ? 0.012f : 0.022f;
            if (look.dress == Dress.Shirt || look.dress == Dress.Poncho)
            {
                Around(s, look, look.cloth, 1.055f, 1.135f, off + 0.004f, 0, p => { float f = Mathf.Sin(p.y * 190 + Mathf.Atan2(p.x, p.z) * 2); return new Vector4(p.x * 0.03f * f, 0, p.z * 0.03f * f, 0.12f * f); }, null, s.Fine ? 9 : 4);
                Vector3 knot = On(look, 1.09f, -62, off + 0.018f);
                s.Ball(knot, V(0.026f, 0.024f, 0.026f), look.cloth, -90, 8, 5);
                for (int i = 0; i < 2; i++) { s.Bones = p => (Hips, Rag, 0.8f * Part(1.08f, 0.85f, p.y)); Vector3 away = V(knot.x, 0, knot.z).normalized, half = V(away.z, 0, -away.x) * 0.026f; Shred(s, knot - half, knot + half, knot + away * 0.05f + V(0.02f * i, -0.2f - 0.07f * i, 0.03f - 0.05f * i), look.cloth, -0.05f, away); }
            }
            else
            {
                Around(s, look, Ink.Leather, 1.072f, 1.124f, off, 0, p => new Vector4(0, 0, 0, 0.4f * Worn(p)), null, 3);
                Vector3 front = On(look, 1.098f, 3, off + 0.006f);
                s.Box(front, V(0.056f, 0.05f, 0.01f), Ink.Iron); s.Box(front + V(0, 0, 0.006f), V(0.034f, 0.028f, 0.006f), Ink.Boot, null, -0.2f); s.Box(front + V(0.004f, 0, 0.01f), V(0.036f, 0.007f, 0.006f), Ink.Steel);
                s.Box(On(look, 1.07f, 26, off + 0.012f) + Vector3.down * 0.03f, V(0.032f, 0.13f, 0.008f), Ink.Leather, Quaternion.Euler(-4, 26, 6), 0.02f); // its end hangs down
            }
            if (look.strap) { s.Bones = Trunk; Band(s, look, Ink.Leather, 0.046f, off + 0.012f, -1, false); }
            if (look.pelt) Pelts(s, look);
            // Trousers close the gap between the legs.
            s.Group = 1;
            s.On(Hips);
            s.Loft(11, look.legs, new[] { new Ring(0.94f, 0.05f, 0.06f, 0.06f, 0, -0.2f), new Ring(0.99f, 0.132f * Mathf.Lerp(1, k, 0.7f), 0.098f, 0.112f, 0, -0.08f), new Ring(1.06f, 0.137f * Mathf.Lerp(1, k, 0.8f), 0.1f, 0.11f) });
        }

        /// The edge of an open coat or vest, folded and sewn.
        void Seam(Shape s, Look look, float from, float to, float degrees, float off)
        {
            if (!s.Fine) return;
            const int parts = 5;
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < parts; i++) { float a = Mathf.Lerp(from, to, i / (float)parts), b = Mathf.Lerp(from, to, (i + 1f) / parts); s.Rod(On(look, a, side * degrees, off), On(look, b, side * degrees, off), 0.0075f, 0.0075f, look.coat, 5, -0.12f); }
        }

        void Laces(Shape s, Look look, float from, float to, float half, int rungs)
        {
            if (!s.Fine) return;
            float off = look.dress == Dress.Vest ? 0.024f : 0.008f, wide = half / 0.0023f;
            for (int i = 0; i < rungs; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)rungs), b = Mathf.Lerp(from, to, (i + 1f) / rungs);
                s.Rod(On(look, a, -wide, off), On(look, b, wide, off), 0.0036f, 0.0036f, Ink.Rope, 4); s.Rod(On(look, a, wide, off), On(look, b, -wide, off), 0.0036f, 0.0036f, Ink.Rope, 4);
            }
            for (int side = -1; side <= 1; side += 2) { Vector3 end = On(look, from, side * wide, off + 0.003f); s.Rod(end, end + V(side * 0.012f, -0.07f, 0.008f), 0.0036f, 0.003f, Ink.Rope, 4); }
        }

        /// A collar: a soft roll of cloth, or the turned-up one of a coat.
        void Collar(Shape s, Look look, Ink ink, bool up = false)
        {
            s.Group = 14;
            s.Bones = Trunk;
            Vector4 Fold(Vector3 p) { float f = Mathf.Sin(Mathf.Atan2(p.x, p.z) * 9 + p.y * 60 + seams); return new Vector4(0, 0.004f * f, 0, 0.08f * f); }
            if (up) s.Loft(16, ink, new[] { new Ring(1.585f, 0.15f, 0.098f, 0.108f, 0, -0.08f, 0, 24), new Ring(1.63f, 0.1f, 0.086f, 0.092f, 0, 0, 0, 26), new Ring(1.675f, 0.096f, 0.092f, 0.096f, 0.004f, 0.02f, 0, 32), new Ring(1.71f, 0.106f, 0.1f, 0.108f, 0.004f, 0.04f, 0, 40) }, true, 0, 2, Fold, Ink.DarkRag);
            else s.Loft(16, ink, new[] { new Ring(1.59f, 0.122f, 0.088f, 0.1f, 0, -0.12f), new Ring(1.612f, 0.112f, 0.092f, 0.098f), new Ring(1.64f, 0.084f, 0.08f, 0.082f, 0.002f, 0.04f), new Ring(1.655f, 0.066f, 0.063f, 0.066f, 0.004f, -0.1f), new Ring(1.64f, 0.058f, 0.055f, 0.058f, 0.004f, -0.3f) }, false, 0, 2, Fold);
        }

        /// What hangs below the belt. It goes along with the legs, and its edge is torn.
        void Skirts(Shape s, Look look, Ink ink, float hem, bool open)
        {
            s.Group = 9;
            float k = look.wide, wide = Mathf.Lerp(0.172f, 0.215f, Mathf.InverseLerp(0.95f, 0.6f, hem)) * Mathf.Lerp(1, k, 0.8f), gap = open ? hem < 0.7f ? 26 : 14 : 0;
            s.Bones = p => (Hips, First(p.x > 0 ? LegR : LegL), Part(1.06f, 0.74f, p.y) * Mathf.Lerp(0.3f, 0.74f, Part(0, 0.09f, Mathf.Abs(p.x))));
            s.Loft(16, ink, new[] { new Ring(hem, wide, wide * 0.9f, wide * 0.94f, 0, -0.16f, 0.07f, gap), new Ring(Mathf.Lerp(hem, 1.09f, 0.35f), wide * 0.95f, wide * 0.84f, wide * 0.88f, 0, -0.05f, 0.055f, gap * 0.9f), new Ring(Mathf.Lerp(hem, 1.09f, 0.7f), Mathf.Lerp(wide, 0.15f * k, 0.55f), Mathf.Lerp(wide * 0.85f, 0.116f, 0.55f) + look.belly * 0.5f, 0.135f, 0, 0, 0.03f, gap * 0.7f), new Ring(1.09f, Half(look, 1.09f) + 0.01f, Fore(look, 1.09f) + 0.01f, At(backs, 1.09f) + 0.01f, 0, 0, 0, gap * 0.5f) },
                true, 8, 2, p => new Vector4(0, 0.018f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 3 + seams) * Part(hem + 0.1f, hem, p.y), 0, Worn(p)), Ink.DarkRag);
            int strips = s.Fine ? 11 : 6;
            for (int i = 0; i < strips; i++)
            {
                if (look.dress == Dress.Coat && i % 3 != 0) continue;
                float a = (0.45f + i * (Mathf.PI * 2 - 0.9f) / (strips - 1f)) + R(-0.12f, 0.12f), sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                Vector3 root = V(sin * wide * 0.98f, hem + 0.02f, cos * wide * 0.9f), half = V(cos, 0, -sin) * 0.034f;
                Shred(s, root - half, root + half, root + V(sin * 0.02f, -R(0.04f, 0.12f), cos * 0.02f), ink, R(-0.25f, -0.08f), V(sin, 0, cos));
            }
            // A patch of other cloth with big stitches.
            float where = R(28, 52) * (R(0, 1) < 0.5f ? -1 : 1) * Mathf.Deg2Rad, high = Mathf.Lerp(hem, 1.09f, 0.45f);
            Vector3 on = V(Mathf.Sin(where) * wide * 0.98f, high, Mathf.Cos(where) * wide * 0.9f); var turn = Quaternion.Euler(-9, where * Mathf.Rad2Deg, R(-14, 14));
            s.Box(on, V(0.07f, 0.075f, 0.008f), look.legs == ink ? Ink.Sack : look.legs, turn, 0.05f);
            if (s.Fine) for (int i = 0; i < 4; i++) { int side = i; var out_ = Quaternion.Euler(0, 0, side * 90) * V(i < 4 ? -0.016f : 0.016f, 0.036f, 0.005f); s.Box(on + turn * out_, V(0.004f, 0.016f, 0.004f), Ink.Rope, turn * Quaternion.Euler(0, 0, side * 90)); }
        }

        /// A strap from one shoulder to the other hip, or straight down over the same one. With pouches, if it goes across.
        void Band(Shape s, Look look, Ink ink, float wide, float off, int side, bool straight)
        {
            if (!s.Fine && straight) return;
            int parts = s.Fine ? 24 : 10;
            Vector3 P(float a, float v)
            {
                float r = a * Mathf.Deg2Rad, up = Mathf.Sin(r), y = straight ? 0 : 1.37f + 0.235f * up;
                if (!straight) return On(look, Mathf.Clamp(y + v * wide * 0.5f * Mathf.Abs(Mathf.Cos(r)), 1.1f, 1.625f), a * side, off) + V(-side * v * wide * 0.5f * Mathf.Abs(up), 0, 0);
                // Up the chest, over the shoulder, down the back.
                float t = a / 360, x = side * (0.085f + 0.03f * Mathf.Sin(t * Mathf.PI)) * look.wide + v * wide * 0.5f; y = 1.1f + Mathf.Sin(t * Mathf.PI) * 0.51f;
                float half = Half(look, y), deep = Mathf.Sqrt(Mathf.Max(0.05f, 1 - x * x / (half * half)));
                return V(x, y + (t > 0.3f && t < 0.7f ? off * 0.8f : 0), t < 0.5f ? (Fore(look, y) + off) * deep * Mathf.Clamp01((0.5f - t) * 7) : -(At(backs, y) + off) * deep * Mathf.Clamp01((t - 0.5f) * 7));
            }
            var along = new float[parts + 1]; for (int i = 0; i <= parts; i++) along[i] = 360f * i / parts;
            s.Skin(ink, along, new[] { -1f, 0, 1 }, (a, v) => (P(a, v) + (v == 0 ? V(P(a, 0).x, 0, P(a, 0).z).normalized * 0.004f : Vector3.zero), v == 0 ? 0.04f : -0.1f, Color.white), p => V(p.x, straight && p.y > 1.58f ? 0.3f : 0, p.z));
            if (straight || !s.Fine) return;
            foreach (float a in new[] { -12f, 14, 40 })
            {
                // Pouches, and between them the handles of small knives.
                Vector3 at = P(a, 0), out_ = V(at.x, 0, at.z).normalized; var turn = Quaternion.LookRotation(out_) * Quaternion.Euler(0, 0, -side * 38);
                if (a > 20) { s.Box(at + out_ * 0.014f, V(0.022f, 0.1f, 0.014f), Ink.Boot, turn, -0.05f); s.Rod(at + out_ * 0.014f + turn * V(0, 0.05f, 0), at + out_ * 0.014f + turn * V(0, 0.11f, 0), 0.009f, 0.008f, Ink.Wood, 6); continue; }
                s.Box(at + out_ * 0.02f, V(0.054f, 0.06f, 0.034f), Ink.Hide, turn, -0.05f, 0.92f); s.Box(at + out_ * 0.026f + turn * V(0, 0.02f, 0), V(0.058f, 0.026f, 0.036f), Ink.Leather, turn, 0.04f); s.Ball(at + out_ * 0.046f + turn * V(0, 0.01f, 0), V(0.006f, 0.006f, 0.004f), Ink.Gold, -90, 5, 3);
            }
        }

        /// A blanket with stripes: its points hang before and behind, over the upper arms it lies loosely.
        void Blanket(Shape s, Look look)
        {
            s.Group = 11;
            float k = look.wide;
            s.Bones = p => (Chest, First(p.x > 0 ? ArmR : ArmL), 0.5f * Part(0.15f, 0.3f, Mathf.Abs(p.x)));
            Ring O(float y, float x, float front, float back, float shade, float fold) => new Ring(y, x * k, front + Paunch(look, y), back, 0, shade, fold);
            for (int band = 0; band < 4; band++)
            {
                // Each band is a cloth of its own colour, the next one begins where it ends.
                float[] edge = { 0, 0.16f, 0.3f, 0.42f, 1 };
                var rings = new Ring[4];
                for (int i = 0; i < 4; i++)
                {
                    float t = Mathf.Lerp(edge[band], edge[band + 1], i / 3f), y = Mathf.Lerp(1.13f, 1.635f, t), out_ = 1 - t;
                    rings[i] = O(y, Mathf.Lerp(0.095f, 0.305f, Mathf.Pow(out_, 0.27f)), Mathf.Lerp(0.08f, 0.195f, Mathf.Pow(out_, 0.45f)), Mathf.Lerp(0.09f, 0.195f, Mathf.Pow(out_, 0.45f)), -0.03f, 0.05f * out_);
                }
                s.Loft(16, band == 1 ? Ink.Straw : band == 2 ? look.cloth == Ink.Straw ? Ink.DeepMoss : Ink.Rust : look.coat, rings, true, 9, 2, p => { float front = Mathf.Abs(p.z) / 0.18f, low = Part(1.4f, 1.13f, p.y); return new Vector4(0, -0.13f * low * front * front + 0.05f * low * (1 - front), 0, Worn(p)); }, Ink.DarkRag);
            }
            int ends = s.Fine ? 24 : 0;
            for (int i = 0; i < ends; i++)
            {
                float a = i * Mathf.PI * 2 / ends, sin = Mathf.Sin(a), cos = Mathf.Cos(a), front = Mathf.Abs(cos);
                Vector3 root = V(sin * 0.302f * k, 1.135f - 0.13f * front * front + 0.05f * (1 - front), cos * 0.195f);
                s.Rod(root, root + V(sin * 0.006f, -0.05f, cos * 0.006f), 0.0045f, 0.002f, Ink.Straw, 3, -0.05f);
            }
        }

        /// The skin of a wolf or a bear over the shoulders, its locks hang in layers.
        void Pelts(Shape s, Look look)
        {
            s.Group = 11;
            float k = look.wide;
            s.Bones = p => (Chest, First(p.x > 0 ? ArmR : ArmL), 0.45f * Part(0.16f, 0.3f, Mathf.Abs(p.x)));
            s.Loft(16, look.cloak, new[] { new Ring(1.43f, 0.245f * k, 0.155f, 0.175f, -0.01f, -0.15f, 0.05f), new Ring(1.5f, 0.235f * k, 0.15f, 0.165f, -0.01f, 0, 0.05f), new Ring(1.57f, 0.195f * k, 0.125f, 0.145f, -0.005f, 0.03f, 0.05f), new Ring(1.62f, 0.135f * k, 0.1f, 0.12f, 0, 0.03f, 0.04f), new Ring(1.655f, 0.09f, 0.078f, 0.09f, 0, -0.1f) }, true, 9, 2, p => new Vector4(0, 0, 0, 0.25f * (Mathf.PerlinNoise(p.x * 50 + 9, p.y * 40 + p.z * 30 + 9) - 0.5f)), Ink.Hide);
            int layers = s.Fine ? 2 : 1, locks = s.Fine ? 20 : 10;
            for (int j = 0; j < layers; j++)
                for (int i = 0; i < locks; i++)
                {
                    float a = (i + j * 0.5f + R(-0.2f, 0.2f)) * Mathf.PI * 2 / locks, sin = Mathf.Sin(a), cos = Mathf.Cos(a), t = j / 3f;
                    Vector3 root = V(sin * Mathf.Lerp(0.243f, 0.16f, t) * k, 1.45f + j * 0.08f, cos * Mathf.Lerp(0.165f, 0.12f, t) - 0.01f), half = V(cos, 0, -sin) * (s.Fine ? 0.028f : 0.05f), out_ = V(sin, 0.25f * j, cos);
                    Shred(s, root - half, root + half, root + V(sin * 0.03f + R(-0.015f, 0.015f), -R(0.08f, 0.13f), cos * 0.03f), look.cloak, R(-0.18f, 0.06f), out_);
                }
            // Two claws on a cord hold it together.
            for (int side = -1; side <= 1; side += 2) Spike(s, V(side * 0.02f, 1.53f, 0.15f), V(side * 0.035f, 1.45f, 0.168f), 0.011f, Ink.OldBone, 0.05f, 5);
            s.Rod(V(-0.07f, 1.545f, 0.135f), V(0.07f, 1.545f, 0.135f), 0.005f, 0.005f, Ink.Rope, 4);
        }

        // ---------------------------------------------------------------- Limbs

        /// An arm as far as the hand: muscle under skin, or a sleeve that wrinkles at the elbow.
        void Sleeve(Shape s, int limb, Look look)
        {
            int first = First(limb), side = Side(limb);
            Vector3 top = Place(first);
            float t = top.y, j = Place(first + 1).y, w = Place(first + 2).y, k = look.brawn * Mathf.Lerp(1, look.wide, 0.35f);
            bool bare = look.dress == Dress.Vest, rolled = look.dress == Dress.Shirt;
            Ink sleeve = bare ? look.skin : look.dress == Dress.Jerkin || look.dress == Dress.Poncho ? look.under : look.coat;
            Ring O(float y, float x, float front, float back, float shade = 0) => new Ring(y, x * k, front * k, back * k, 0, shade);
            s.Bones = Along(limb);
            if (bare || rolled) // the arm itself
                s.Loft(12, look.skin, Upward(O(t + 0.045f, 0.02f, 0.02f, 0.02f), O(t + 0.03f, 0.05f, 0.05f, 0.05f), O(t - 0.01f, 0.066f, 0.063f, 0.061f, 0.04f), O(t - 0.06f, 0.063f, 0.06f, 0.058f), O(t - 0.1f, 0.054f, 0.057f, 0.054f, -0.06f), O(t - 0.15f, 0.051f, 0.064f, 0.056f, 0.03f), O(t - 0.2f, 0.047f, 0.058f, 0.053f), O(j + 0.045f, 0.042f, 0.044f, 0.044f, -0.07f), O(j, 0.044f, 0.041f, 0.046f), O(j - 0.05f, 0.05f, 0.046f, 0.043f, 0.03f), O(j - 0.11f, 0.046f, 0.042f, 0.038f), O(j - 0.18f, 0.036f, 0.033f, 0.031f), O(w + 0.02f, 0.03f, 0.025f, 0.025f), O(w, 0.026f, 0.022f, 0.022f)),
                    false, 0, 2, p => { float cord = Mathf.Max(0, Mathf.Sin(Mathf.Atan2(p.x, p.z) * 3 + 1)) * Mathf.Exp(-Mathf.Pow((p.y - j + 0.09f) / 0.07f, 2)); return new Vector4(0, 0, 0.002f * cord, 0.05f * cord + 0.3f * Worn(p + top)); });
            if (!bare)
            {
                float end = rolled ? j + 0.03f : w + 0.03f, loose = look.dress == Dress.Coat ? 1.1f : 1;
                Ring L(float y, float r, float shade = 0) => new Ring(y, r * k * loose, r * k * loose, r * k * loose, 0, shade);
                float deep = look.brawn > 1.05f ? 1.04f : 1;
                var rings = rolled ? Upward(L(t + 0.048f, 0.02f), L(t + 0.032f, 0.056f), L(t - 0.01f, 0.074f, 0.03f), L(t - 0.07f, 0.073f), L(t - 0.13f, 0.071f, -0.03f), L(t - 0.18f, 0.07f), L(j + 0.07f, 0.069f, -0.04f), L(j + 0.05f, 0.06f, -0.3f))
                    : Upward(L(t + 0.046f, 0.016f), L(t + 0.03f, 0.052f), L(t - 0.01f, 0.07f * deep, 0.03f), L(t - 0.07f, 0.067f * deep), L(t - 0.12f, 0.063f), L(t - 0.17f, 0.061f), L(t - 0.215f, 0.059f, -0.03f), L(j + 0.035f, 0.058f), L(j + 0.005f, 0.06f, 0.04f), L(j - 0.03f, 0.056f, -0.04f), L(j - 0.075f, 0.055f), L(j - 0.12f, 0.052f), L(j - 0.17f, 0.049f, -0.02f), L(end + 0.015f, 0.05f), L(end, 0.046f, -0.1f), L(end - 0.002f, 0.028f, -0.35f));
                s.Loft(11, sleeve, rings, false, 0, 2, p =>
                {
                    float a = Mathf.Atan2(p.x, p.z), near = Mathf.Exp(-Mathf.Pow((p.y - j) / 0.06f, 2)), f = Mathf.Sin(p.y * 92 + a * 1.5f + seams + side) * (0.35f + near) + 0.5f * Mathf.Sin(a * 3 + p.y * 30);
                    return new Vector4(Mathf.Sin(a) * 0.0045f * f, 0, Mathf.Cos(a) * 0.0045f * f, Worn(p + top) + 0.085f * f);
                });
                if (rolled) s.Loft(12, sleeve, Upward(L(j + 0.1f, 0.066f, -0.1f), L(j + 0.092f, 0.077f), L(j + 0.06f, 0.078f, 0.05f), L(j + 0.045f, 0.073f), L(j + 0.042f, 0.05f, -0.3f)), false, 0, 2, p => new Vector4(0, 0.006f * Mathf.Sin(Mathf.Atan2(p.x, p.z) * 2 + side), 0, 0));
                if (look.dress == Dress.Coat) s.Loft(11, look.under == Ink.Bone ? Ink.Umber : look.under, Upward(L(w + 0.095f, 0.046f, -0.1f), L(w + 0.09f, 0.056f), L(w + 0.035f, 0.06f, 0.04f), L(w + 0.028f, 0.05f, -0.2f))); // turned-back cuffs
            }
            s.Bones = _ => (Chest, first, 0.5f);
            s.Ball(V(side * -0.014f, t - 0.002f, 0), V(0.068f, 0.056f, 0.066f) * Mathf.Lerp(1, k, 0.9f), sleeve, -90, 9, 6, -0.02f);
            s.On(first + 1);
            if (look.bandage && side < 0 || bare)
                // Rags wound about the forearm, one a little askew over the other.
                for (int i = 0; i < (s.Fine ? 4 : 1); i++) s.Loft(9, i % 3 == 1 ? Ink.Sack : Ink.Bone, new[] { O(w + 0.012f + i * 0.028f, 0.033f + i * 0.0015f, 0.03f + i * 0.0015f, 0.03f, -0.15f), O(w + 0.025f + i * 0.028f, 0.041f + i * 0.0015f, 0.038f + i * 0.0015f, 0.037f, -0.08f), O(w + 0.044f + i * 0.028f, 0.034f + i * 0.0015f, 0.031f + i * 0.0015f, 0.031f, -0.15f) }, false, 0, 2, p => new Vector4(0, p.x * (i % 2 == 0 ? 0.25f : -0.2f), 0, 0.5f * Worn(p * 2)));
            else if (look.dress != Dress.Coat)
            {
                // A bracer of leather, laced inside.
                s.Loft(10, Ink.Boot, Upward(O(j - 0.085f, 0.056f, 0.055f, 0.055f, -0.1f), O(j - 0.095f, 0.063f, 0.06f, 0.06f, 0.04f), O(j - 0.15f, 0.057f, 0.055f, 0.054f), O(w + 0.03f, 0.05f, 0.048f, 0.048f), O(w + 0.02f, 0.043f, 0.042f, 0.042f, -0.2f)));
                for (int i = 0; i < (s.Fine ? 2 : 0); i++) s.Loft(9, Ink.Leather, new[] { O(w + 0.035f + i * 0.038f, 0.048f + i * 0.003f, 0.046f + i * 0.003f, 0.046f + i * 0.003f, -0.1f), O(w + 0.042f + i * 0.038f, 0.056f + i * 0.003f, 0.054f + i * 0.003f, 0.054f + i * 0.003f), O(w + 0.05f + i * 0.038f, 0.048f + i * 0.003f, 0.046f + i * 0.003f, 0.046f + i * 0.003f, -0.1f) });
            }
            if (look.plate && side < 0)
            {
                // One plate of a soldier's armour on the shoulder that he turns to his enemy.
                s.On(first);
                for (int i = 0; i < 3; i++) s.Ball(V(side * 0.012f, t + 0.004f - i * 0.042f, 0), V(0.088f - i * 0.004f, 0.062f, 0.086f - i * 0.004f) * k, i == 1 ? Ink.Rust : Ink.Iron, 2, 11, 4, -i * 0.05f, Quaternion.Euler(0, 0, side * -14));
            }
        }

        void LegShape(Shape s, int limb, Look look)
        {
            int first = First(limb), side = Side(limb);
            Vector3 top = Place(first);
            float t = top.y, j = Place(first + 1).y, w = Place(first + 2).y, b = Place(first + 3).y, k = Mathf.Lerp(1, look.wide, 0.7f) * Mathf.Lerp(1, look.brawn, 0.25f), loose = look.bag;
            s.Group = 2 + limb;
            s.At(V(top.x, 0, top.z));
            s.Bones = Along(limb);
            Ring O(float y, float x, float front, float back, float shade = 0) => new Ring(y, x * k, front * k, back * k, 0, shade);
            Ring L(float y, float r, float shade = 0, float front = 1, float back = 1) => new Ring(y, r * k * loose, r * k * front * loose, r * k * back * loose, 0, shade);
            bool tall = look.shoe == Shoe.Boots;
            // Trousers: full over the thigh, creased behind the knee; they go into the boots or end in rags.
            float end = tall ? j - 0.12f : j - 0.24f;
            s.Loft(12, look.legs, Upward(O(t + 0.05f, 0.02f, 0.02f, 0.02f, -0.1f), O(t + 0.03f, 0.08f, 0.082f, 0.09f, -0.05f), L(t - 0.04f, 0.09f, 0, 1.02f, 1.08f), L(t - 0.11f, 0.087f, 0, 1.06f, 1.04f), L(t - 0.18f, 0.08f, 0, 1.08f), L(t - 0.25f, 0.072f, -0.02f, 1.06f), L(j + 0.09f, 0.065f, -0.03f, 1.02f), L(j + 0.04f, 0.061f, 0, 1.06f, 0.96f), L(j, 0.061f, 0.05f, 1.12f, 0.94f), L(j - 0.04f, 0.06f, -0.03f, 1, 1.05f), L(j - 0.08f, 0.062f, 0, 0.95f, 1.16f), L(Mathf.Lerp(j - 0.08f, end, 0.6f), 0.06f, 0, 0.95f, 1.15f), L(end, 0.057f, -0.1f), L(end - 0.004f, 0.03f, -0.4f)),
                false, 0, 2, p =>
                {
                    float a = Mathf.Atan2(p.x, p.z), knee = Mathf.Exp(-Mathf.Pow((p.y - j) / 0.07f, 2)), groin = Mathf.Exp(-Mathf.Pow((p.y - t + 0.06f) / 0.07f, 2)), f = (Mathf.Sin(p.y * 80 + a + seams + side) * (0.25f + knee) + Mathf.Sin(a * 3 - p.y * 40) * (0.3f + 0.7f * groin)) * loose;
                    return new Vector4(Mathf.Sin(a) * 0.0045f * f, 0, Mathf.Cos(a) * 0.0045f * f, Worn(p + top) + 0.08f * f);
                });
            if (side > 0 ^ look.face % 2 == 0)
            {
                // A knee that was mended.
                s.Ball(V(0, j + 0.004f, 0.03f * k), V(0.05f, 0.056f, 0.05f) * k * loose, look.legs == Ink.Sack ? Ink.Hide : Ink.Sack, -90, 9, 5, -0.04f);
                if (s.Fine) for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f; Vector3 on = V(Mathf.Sin(a) * 0.036f * k, j + 0.004f + Mathf.Cos(a) * 0.042f, 0.03f * k + 0.036f * k * loose); s.Rod(on, on + V(Mathf.Sin(a) * 0.014f, Mathf.Cos(a) * 0.014f, -0.008f), 0.0024f, 0.0024f, Ink.Rope, 3); }
            }
            if (tall)
            {
                // Boots: a turned-down top, creases over the ankle, a strap with a buckle.
                s.Loft(11, Ink.Boot, Upward(O(j - 0.085f, 0.06f, 0.056f, 0.066f, -0.15f), O(j - 0.09f, 0.074f, 0.07f, 0.08f, 0.05f), O(j - 0.15f, 0.07f, 0.066f, 0.078f), O(j - 0.158f, 0.06f, 0.055f, 0.07f, -0.2f), O(j - 0.2f, 0.057f, 0.053f, 0.068f), O(j - 0.26f, 0.05f, 0.048f, 0.058f), O(j - 0.31f, 0.044f, 0.045f, 0.048f, -0.05f), O(w + 0.035f, 0.044f, 0.047f, 0.046f, 0.03f), O(w + 0.01f, 0.041f, 0.043f, 0.043f, -0.08f), O(w - 0.02f, 0.041f, 0.044f, 0.042f)), false, 0, 2,
                    p => { float f = Mathf.Sin(p.y * 150 + p.x * 20) * Mathf.Exp(-Mathf.Pow((p.y - w - 0.03f) / 0.05f, 2)); return new Vector4(0, 0, 0.004f * f, 0.09f * f + 0.5f * Worn(p + top)); });
                s.On(first + 1);
                float y = j - 0.235f;
                s.Loft(10, Ink.Leather, new[] { O(y - 0.014f, 0.053f, 0.051f, 0.06f, -0.1f), O(y - 0.01f, 0.06f, 0.057f, 0.067f), O(y + 0.01f, 0.062f, 0.059f, 0.07f, 0.04f), O(y + 0.014f, 0.056f, 0.053f, 0.064f, -0.1f) });
                s.Box(V(side * 0.056f * k, y, 0.02f), V(0.008f, 0.028f, 0.026f), Ink.Iron, Quaternion.Euler(0, side * -18, 0));
            }
            else
            {
                // The shin, and what is wound about it.
                s.Loft(10, look.skin, Upward(O(j - 0.15f, 0.05f, 0.044f, 0.062f), O(j - 0.22f, 0.045f, 0.041f, 0.056f), O(j - 0.3f, 0.036f, 0.036f, 0.04f), O(w + 0.03f, 0.033f, 0.034f, 0.035f), O(w - 0.01f, 0.036f, 0.038f, 0.036f)), false, 0, 2, p => new Vector4(0, 0, 0, 0.4f * Worn(p + top)));
                s.On(first + 1);
                for (int i = 0; i < 7; i++)
                {
                    // Torn ends of the trousers.
                    float a = i * Mathf.PI * 2 / 7 + side, sin = Mathf.Sin(a), cos = Mathf.Cos(a); Vector3 root = V(sin, 0, cos) * (0.056f * k * loose) + Vector3.up * (end + 0.01f), half = V(cos, 0, -sin) * 0.026f;
                    Shred(s, root - half, root + half, root + V(sin * 0.008f, -R(0.03f, 0.08f), cos * 0.008f), look.legs, R(-0.2f, -0.05f), V(sin, 0, cos));
                }
                if (look.shoe == Shoe.Wraps) for (int i = 0; i < (s.Fine ? 5 : 2); i++)
                {
                    float y = Mathf.Lerp(w + 0.01f, j - 0.2f, i / (s.Fine ? 4f : 1)), r = Mathf.Lerp(0.039f, 0.053f, i / 4f);
                    s.Loft(9, i % 3 == 2 ? Ink.Rag : Ink.Sack, new[] { O(y - 0.016f, r * 0.9f, r * 0.9f, r * 1.02f, -0.15f), O(y, r + 0.006f, r + 0.005f, r * 1.1f + 0.005f), O(y + 0.018f, r * 0.92f, r * 0.92f, r * 1.04f, -0.15f) }, false, 0, 2, p => new Vector4(0, p.x * (i % 2 == 0 ? 0.3f : -0.3f), 0, 0.5f * Worn(p * 2)));
                }
            }
            // The foot hangs straight down here: its heel points backwards, its sole too.
            Ink foot = look.shoe == Shoe.Boots ? Ink.Boot : look.shoe == Shoe.Wraps ? Ink.Hide : look.skin;
            s.On(first + 2);
            s.Loft(10, foot, new[] { new Ring(b - 0.01f, 0.03f, 0.016f, 0.018f, 0, -0.1f), new Ring(b + 0.01f, 0.048f, 0.026f, 0.024f), new Ring(b + 0.06f, 0.045f, 0.038f, 0.03f, 0, 0.03f), new Ring(b + 0.11f, 0.04f, 0.045f, 0.05f), new Ring(w, 0.041f, 0.043f, 0.08f), new Ring(w + 0.025f, 0.037f, 0.037f, 0.07f, 0, -0.1f), new Ring(w + 0.035f, 0.01f, 0.01f, 0.02f) }, false, 0, 2.4f);
            if (tall) { s.Box(V(0, (b + w) / 2 - 0.004f, -0.033f), V(0.082f, (w - b) * 1.05f, 0.012f), Ink.Umber, null, -0.15f); s.Box(V(0, w + 0.004f, -0.078f), V(0.064f, 0.05f, 0.022f), Ink.Umber, null, -0.15f); } // sole and heel
            s.On(first + 3);
            if (look.shoe == Shoe.Bare)
                for (int i = 0; i < 5; i++) { float x = (i - 1.8f) * 0.0185f * -side, big = i == 0 ? 0.0155f : 0.011f - i * 0.0006f; s.Ball(V(x, b - 0.018f + i * 0.005f, -0.004f), V(big, 0.03f - i * 0.0022f, big), look.skin, -90, 6, 4, -0.04f); }
            else
            {
                s.Ball(V(0, b - 0.012f, 0), V(0.047f, 0.058f, 0.028f), foot, -90, 9, 6);
                if (tall) s.Box(V(0, b - 0.014f, -0.022f), V(0.076f, 0.08f, 0.012f), Ink.Umber, null, -0.15f, 0.7f);
            }
            s.AtFeet();
        }

        // ---------------------------------------------------------------- The head

        void Mug(Shape s, Look look)
        {
            Vector3 chin = Place(Head) + V(0, -0.0385f, -0.002f);
            var face = ProtectTheKing.Looks.Of(look.face, look.skin, look.hair, 0, 0, look.age);
            // Further apart than the king's men are: a life outdoors has broken noses and hollowed cheeks.
            face.Nose = 1 + (face.Nose - 1) * 1.7f; face.Broad = 1 + (face.Broad - 1) * 1.9f; face.Hook *= 1.6f; face.Jaw = Mathf.Lerp(face.Jaw, look.wide, 0.5f); face.Cheek += 0.5f; face.BrowLow = -0.0022f; face.Stubble = look.beard == 2 || look.beard == 1 ? 0.75f : 0.45f;
            s.Group = 8;
            FigureBody.Mug(s, face, look.hair, new FigureBody.Life { hair = look.mane, full = look.cover == Cover.Bare ? 0.014f : look.cover == Cover.Hood ? 0.0045f : 0.007f, beard = look.beard, scar = look.scar, patch = look.patch, mask = look.mask ? look.cover == Cover.Kerchief ? Ink.Rust : look.cloth : Ink.White },
                chin, p => (Head, Jaw, p.z > chin.z - 0.03f ? Part(chin.y + 0.0475f, chin.y + 0.043f - 0.02f * Mathf.Abs(p.x) / 0.06f, p.y) * Part(chin.z - 0.03f, chin.z + 0.03f, p.z) * (look.mask ? 0.4f : 1) : 0));
        }
    }
}
