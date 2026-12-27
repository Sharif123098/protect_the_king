using UnityEngine;

namespace ProtectTheKing
{
    /// Clothes and weapons of the men who have to be won for the king: crossbowman, halberdier, hound keeper, monk, drummer and alchemist.
    /// Each has a shape of his own that is known from afar: a great shield on the back, a long pole axe, a coil of rope and a fur, a gown with a lantern on a crook, a drum, a chest full of flasks.
    sealed partial class FigureBody
    {
        bool More => guard && (int)duty >= ArmyPlan.FreeKinds;

        (Ink tunic, Ink trousers, Ink sleeve, float stout) MoreInks()
        {
            switch (duty)
            {
                case Duty.Crossbow: return (man % 2 == 0 ? Ink.Rust : Ink.DeepRed, Ink.Umber, Ink.Sack, 1.03f);
                case Duty.Halberd: return (Ink.Crimson, Ink.Straw, Ink.Crimson, 1.04f);
                case Duty.Hound: return (Ink.DeepMoss, Ink.Hide, Ink.Umber, 1);
                case Duty.Monk: return (Ink.Hide, Ink.Hide, Ink.Hide, man % 2 == 0 ? 1.08f : 0.98f);
                case Duty.Drummer: return (Ink.Gold, Ink.Crimson, Ink.Crimson, 0.95f);
                default: return (Dye.Emerald, Ink.Night, Dye.Emerald, 0.94f);
            }
        }

        void DressMore(Ink tunic, float stout)
        {
            s.Group = 10;
            switch (duty)
            {
                case Duty.Crossbow: DressCrossbow(tunic, stout); break;
                case Duty.Halberd: DressHalberd(tunic, stout); break;
                case Duty.Hound: DressHound(tunic, stout); break;
                case Duty.Monk: DressMonk(tunic, stout); break;
                case Duty.Drummer: DressDrummer(tunic, stout); break;
                default: DressAlchemist(tunic, stout); break;
            }
            s.AtFeet();
        }

        /// From here on everything belongs to the head, measured from the chin.
        void OnHead(Quaternion? tilt = null) { s.Group = 13; s.On(Bone.Head); s.At(V(0, 1.56f, 0.012f), tilt ?? Quaternion.identity); }

        /// A strap over one shoulder and across the chest. way: 1 from the left shoulder, -1 from the right.
        void Strap(Ink ink, int way, float half = 0.022f, float grow = 0)
        {
            s.Bones = Trunk;
            s.At(V(0, 1.23f, 0), Quaternion.Euler(0, 0, way * 40));
            s.Loft(14, ink, new[] { new Ring(-half, 0.203f + grow, 0.153f + grow, 0.146f + grow, 0, -0.05f), new Ring(half, 0.203f + grow, 0.155f + grow, 0.148f + grow, 0, 0.05f) }, true);
            s.AtFeet();
        }

        // ---- The crossbowman: a quilted coat, a steel cap, and a man-high shield on his back

        void DressCrossbow(Ink tunic, float stout)
        {
            Tunic(tunic, Ink.Straw, 0.58f, 0.22f, stout, 9, 0.08f);
            s.Bones = Trunk;
            // Quilts: one bulge above the other.
            var rings = new Ring[9];
            for (int i = 0; i < 9; i++) { float k = i / 8f, y = Mathf.Lerp(1.06f, 1.41f, k), swell = i % 2 * 0.007f; rings[i] = new Ring(y, Mathf.Lerp(0.152f, 0.178f, k) * stout + swell, Mathf.Lerp(0.122f, 0.13f, Mathf.Sin(k * 2.6f)) + swell, Mathf.Lerp(0.113f, 0.126f, k) + swell, 0, i % 2 * 0.1f - 0.05f); }
            s.Loft(14, Ink.Sack, rings, false, 0, 2.3f);
            Belt(stout);
            s.On(Bone.Hips);
            // A box of short heavy bolts at the hip.
            s.Box(V(0.2f, 0.93f, -0.02f), V(0.075f, 0.2f, 0.12f), Ink.Leather, Quaternion.Euler(0, 0, 6));
            for (int i = 0; i < (s.Fine ? 5 : 2); i++) { var foot = V(0.205f, 1.03f, -0.06f + i * 0.021f); s.Rod(foot, foot + V(0.006f, 0.075f, 0), 0.006f, 0.006f, Ink.Wood, 4); s.Box(foot + V(0.006f, 0.065f, 0), V(0.024f, 0.036f, 0.003f), Ink.Crimson); }
            Pauldrons(Ink.Iron, Ink.Leather, 0.086f, 1);
            // The great shield: he can turn his back to what comes flying.
            s.Group = 16;
            s.On(Bone.Chest);
            s.At(V(0, 1.12f, -0.2f), Quaternion.Euler(4, 180, 0));
            var outline = new[] { new Vector2(-0.12f, 0.47f), new Vector2(0, 0.5f), new Vector2(0.12f, 0.47f), new Vector2(0.22f, 0.4f), new Vector2(0.235f, 0.1f), new Vector2(0.235f, -0.42f), new Vector2(0.2f, -0.49f), new Vector2(-0.2f, -0.49f), new Vector2(-0.235f, -0.42f), new Vector2(-0.235f, 0.1f), new Vector2(-0.22f, 0.4f) };
            var bulge = new Vector2(1, 0.05f);
            s.Board(outline, bulge, Ink.Iron, man % 2 == 0 ? Ink.Straw : Ink.Pale, 0.93f);
            s.Stripe(new Vector2(0, -0.45f), new Vector2(0, 0.46f), 0.1f, bulge, man % 2 == 0 ? Ink.DeepRed : Ink.DeepBlue, 4);
            s.Stripe(new Vector2(-0.2f, 0.16f), new Vector2(0.2f, 0.16f), 0.08f, bulge, man % 2 == 0 ? Ink.DeepRed : Ink.DeepBlue, 6);
            s.Ball(V(0, 0.16f, 0.004f), V(0.05f, 0.05f, 0.034f), Ink.Iron, 0, 9, 3, 0, Quaternion.Euler(90, 0, 0));
            s.AtFeet();
            // A plain steel cap that runs down over ears and nape.
            s.Group = 13;
            MailHood();
            Bowl(Ink.Steel, 0.13f, 0.004f, false);
            s.Loft(14, Ink.Steel, new[] { new Ring(0.045f, 0.112f, 0.1f, 0.165f, -0.01f, -0.08f, 0, 48), new Ring(0.095f, 0.096f, 0.114f, 0.13f, 0, 0, 0, 44), new Ring(0.15f, 0.092f, 0.114f, 0.12f, 0, 0.04f, 0, 30) }, true);
            s.Rod(V(0, 0.262f, 0.07f), V(0, 0.225f, -0.09f), 0.008f, 0.008f, Ink.Iron, 5);
            s.AtFeet();
            OnWeapon();
            Crossbow(s);
        }

        /// A heavy crossbow around the grip point behind the nut, pointing along z, its upper side along y. The bolt lies in its groove.
        public static void Crossbow(Shape s)
        {
            s.Box(V(0, -0.045f, -0.27f), V(0.042f, 0.1f, 0.24f), Ink.Umber, Quaternion.Euler(-7, 0, 0));
            s.Rod(V(0, -0.03f, -0.17f), V(0, 0, 0.02f), 0.034f, 0.028f, Ink.Umber, 7);
            s.Box(V(0, 0.008f, 0.26f), V(0.05f, 0.056f, 0.52f), Ink.Umber, null, 0, 0.8f);
            s.Rod(V(0, 0.03f, 0.06f), V(0, 0.05f, 0.06f), 0.018f, 0.018f, Ink.Bone, 7); // the nut that holds the string
            s.Rod(V(0, -0.03f, 0), V(0, -0.075f, -0.13f), 0.006f, 0.008f, Ink.Iron, 4); // the long trigger
            // The steel bow, bent forward to its tips, and the drawn string.
            const float at = 0.47f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = V(0, 0.02f, at), b = V(side * 0.17f, 0.025f, at - 0.02f), c = V(side * 0.31f, 0.03f, at - 0.085f), d = V(side * 0.39f, 0.032f, at - 0.17f);
                s.Rod(a, b, 0.021f, 0.018f, Ink.Steel, 6); s.Rod(b, c, 0.018f, 0.014f, Ink.Steel, 6, 0.05f); s.Rod(c, d, 0.014f, 0.008f, Ink.Steel, 6, 0.1f);
                s.Rod(d, V(0, 0.045f, 0.065f), 0.0042f, 0.0042f, Ink.Fur, 3);
            }
            s.Rod(V(0, 0.02f, at - 0.05f), V(0, 0.02f, at + 0.045f), 0.036f, 0.034f, Ink.Rope, 7);
            for (int side = -1; side <= 1; side += 2) { s.Rod(V(side * 0.02f, 0.01f, at + 0.03f), V(side * 0.052f, 0.01f, at + 0.13f), 0.007f, 0.007f, Ink.Iron, 4); s.Rod(V(side * 0.052f, 0.01f, at + 0.13f), V(0, 0.01f, at + 0.165f), 0.007f, 0.007f, Ink.Iron, 4); } // the stirrup
            s.Rod(V(0, 0.052f, 0.07f), V(0, 0.052f, 0.5f), 0.008f, 0.008f, Ink.Wood, 5);
            s.Rod(V(0, 0.052f, 0.5f), V(0, 0.052f, 0.56f), 0.014f, 0.001f, Ink.Pale, 4);
        }

        // ---- The halberdier: striped sleeves, a breastplate, and a helmet with a high steel comb

        void DressHalberd(Ink tunic, float stout)
        {
            s.Bones = Trunk;
            s.Loft(14, Ink.Steel, new[] { new Ring(1.06f, 0.153f, 0.128f, 0.114f, 0, -0.08f), new Ring(1.12f, 0.155f, 0.142f, 0.113f), new Ring(1.22f, 0.172f, 0.168f, 0.128f, 0, 0.04f), new Ring(1.32f, 0.184f, 0.15f, 0.135f, 0, 0.06f), new Ring(1.39f, 0.176f, 0.122f, 0.13f), new Ring(1.43f, 0.12f, 0.096f, 0.11f, 0, -0.05f) }, false, 0, 2.2f, p => new Vector4(0, 0, p.z > 0 ? 0.012f * Part(0.03f, 0, Mathf.Abs(p.x)) : 0, -0.14f * Part(0.13f, 0.18f, Mathf.Abs(p.x))));
            Tunic(tunic, Ink.Gold, 0.66f, 0.225f, stout, 10, 0.12f);
            Belt(stout, Ink.Leather, Ink.Gold, false, 0.015f);
            // Wide slashed sleeves, red and yellow in turn, above the elbows.
            for (int side = -1; side <= 1; side += 2)
            {
                s.Group = 20 + side;
                s.On(side < 0 ? Bone.ArmL : Bone.ArmR);
                s.At(V(side * Bone.ShoulderX, 0, 0));
                s.Loft(12, Ink.Crimson, new[] { new Ring(1.175f, 0.056f, 0.056f, 0.058f, 0, -0.1f), new Ring(1.22f, 0.092f, 0.09f, 0.092f, 0, 0, 0.1f), new Ring(1.33f, 0.104f, 0.1f, 0.102f, 0, 0.04f, 0.1f), new Ring(1.42f, 0.088f, 0.09f, 0.09f, 0, 0.02f, 0.08f), new Ring(1.47f, 0.05f, 0.056f, 0.056f) }, false, 6);
                for (int i = 0; i < (s.Fine ? 6 : 4); i++)
                {
                    float a = (i + 0.5f) * Mathf.PI * 2 / (s.Fine ? 6 : 4);
                    Vector3 way = V(Mathf.Sin(a), 0, Mathf.Cos(a));
                    s.Rod(way * 0.082f + V(0, 1.2f, 0), way * 0.1f + V(0, 1.32f, 0), 0.008f, 0.016f, Ink.Gold, 4, 0.05f); s.Rod(way * 0.1f + V(0, 1.32f, 0), way * 0.072f + V(0, 1.45f, 0), 0.016f, 0.006f, Ink.Gold, 4, 0.05f);
                }
                s.AtFeet();
            }
            // The helmet: a brim that rises to a point before and behind, and a comb as high as a hand.
            s.Group = 13;
            MailHood();
            Bowl(Ink.Steel, 0.14f, 0.004f, false);
            int parts = s.Fine ? 16 : 8;
            Vector3 Brim(float a, float r) { float c = Mathf.Cos(a); return V(Mathf.Sin(a) * (0.09f + r * 0.075f), 0.14f + c * c * 0.055f * r - r * 0.012f, c * (0.115f + r * 0.095f)); }
            for (int i = 0; i < parts; i++)
            {
                float a = i * Mathf.PI * 2 / parts, b = (i + 1) * Mathf.PI * 2 / parts;
                s.Facet(Vector3.up, Ink.Steel, 0.06f, Brim(a, 0), Brim(b, 0), Brim(b, 1), Brim(a, 1));
                s.Facet(Vector3.down, Ink.Iron, -0.1f, Brim(a, 0) - V(0, 0.006f, 0), Brim(b, 0) - V(0, 0.006f, 0), Brim(b, 1) - V(0, 0.004f, 0), Brim(a, 1) - V(0, 0.004f, 0));
            }
            for (int i = 0; i < 7; i++)
            {
                float a = Mathf.Lerp(-62, 62, i / 7f) * Mathf.Deg2Rad, b = Mathf.Lerp(-62, 62, (i + 1) / 7f) * Mathf.Deg2Rad;
                Vector3 On(float angle, float r) => V(0, 0.14f + Mathf.Cos(angle) * r, Mathf.Sin(angle) * r);
                Vector3 p = On(a, 0.095f), q = On(b, 0.095f), u = On(a, 0.115f + 0.075f * Mathf.Cos(a * 1.4f)), w = On(b, 0.115f + 0.075f * Mathf.Cos(b * 1.4f)), wide = V(0.012f, 0, 0);
                s.Facet(Vector3.right, Ink.Steel, 0.02f, p + wide, q + wide, w, u); s.Facet(Vector3.left, Ink.Steel, -0.04f, p - wide, q - wide, w, u);
            }
            for (int i = 0; i < 2; i++) s.Rod(V(-0.07f, 0.16f + i * 0.09f, -0.12f - i * 0.02f), V(-0.09f, 0.25f + i * 0.045f, -0.14f - i * 0.1f), 0.014f + i * 0.008f, i == 0 ? 0.024f : 0.003f, i == 0 ? Ink.Pale : Ink.Crimson, 6);
            s.AtFeet();
            Scabbard(0.4f, 0.024f, Ink.Boot, Ink.Gold);
            // The halberd: point, axe and hook on a shaft longer than a man.
            OnWeapon();
            s.Rod(V(0, 0, -0.95f), V(0, 0, 1.06f), 0.017f, 0.0165f, Ink.Wood, 6);
            s.Rod(V(0, 0, -0.96f), V(0, 0, -0.86f), 0.011f, 0.02f, Ink.Iron, 6);
            for (int i = 0; i < 3; i++) s.Rod(V(0, 0, 0.3f + i * 0.2f), V(0, 0, 0.34f + i * 0.2f), 0.0205f, 0.0205f, Ink.Crimson, 6);
            s.Box(V(0, 0, 1.08f), V(0.04f, 0.052f, 0.24f), Ink.Iron);
            s.Blade(1.18f, 1.4f, 1.58f, 0.026f, 0.013f, Ink.Pale, 0.7f);
            var edge = new[] { V(0, -0.2f, 0.93f), V(0, -0.225f, 1.01f), V(0, -0.225f, 1.1f), V(0, -0.19f, 1.2f) };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a = V(side * 0.014f, -0.024f, 1 + i * 0.05f), b = V(side * 0.014f, -0.024f, 1.05f + i * 0.05f), c = Vector3.Lerp(a, edge[i], 0.74f), d = Vector3.Lerp(b, edge[i + 1], 0.74f);
                    c.x = d.x = side * 0.009f;
                    s.Facet(V(side, 0, 0), Ink.Steel, i % 2 * 0.05f, a, b, d, c); s.Facet(V(side, 0, 0), Ink.Pale, 0.08f, c, d, edge[i + 1], edge[i]);
                }
                s.Facet(V(side, 0, 0.2f), Ink.Steel, 0, V(side * 0.013f, 0.024f, 1.02f), V(side * 0.013f, 0.024f, 1.13f), V(0, 0.17f, 1.0f));
            }
            s.Facet(V(0, 0.2f, 1), Ink.Pale, 0.05f, V(-0.013f, 0.024f, 1.13f), V(0.013f, 0.024f, 1.13f), V(0, 0.17f, 1)); s.Facet(V(0, 0.2f, -1), Ink.Iron, -0.1f, V(-0.013f, 0.024f, 1.02f), V(0.013f, 0.024f, 1.02f), V(0, 0.17f, 1));
        }

        // ---- The hound keeper: a coat with a fur collar, a cap, leash and horn

        void DressHound(Ink tunic, float stout)
        {
            Tunic(tunic, Ink.Fur, 0.56f, 0.22f, stout, 8, 0.09f);
            s.Bones = Trunk;
            s.Loft(14, Ink.Hide, new[] { new Ring(1.05f, 0.153f * stout, 0.124f, 0.114f, 0, -0.06f), new Ring(1.2f, 0.162f * stout, 0.132f, 0.118f), new Ring(1.32f, 0.185f * stout, 0.142f, 0.132f, 0, 0.05f), new Ring(1.41f, 0.176f, 0.116f, 0.126f) }, false, 0, 2.3f, p => new Vector4(0, 0, 0, -0.16f * Part(0.13f, 0.18f, Mathf.Abs(p.x))));
            Belt(stout, Ink.Leather, Ink.Iron);
            Strap(Ink.Leather, 1, 0.016f);
            // The fur of a fox around his shoulders; its tail hangs over the back.
            s.Group = 14;
            s.Bones = Mantle;
            s.Loft(16, Ink.Rust, new[] { new Ring(1.34f, 0.298f, 0.17f, 0.18f, 0, -0.12f, 0.09f), new Ring(1.4f, 0.3f, 0.175f, 0.185f, 0, 0.02f, 0.07f), new Ring(1.46f, 0.25f, 0.155f, 0.165f, 0, 0.07f, 0.06f), new Ring(1.515f, 0.15f, 0.12f, 0.13f, 0, 0.03f, 0.05f), new Ring(1.53f, 0.095f, 0.09f, 0.1f, 0, -0.12f) }, true, 9);
            s.On(Bone.Chest);
            s.Rod(V(-0.1f, 1.4f, -0.2f), V(-0.13f, 1.2f, -0.25f), 0.03f, 0.055f, Ink.Rust, 7); s.Rod(V(-0.13f, 1.2f, -0.25f), V(-0.12f, 1.02f, -0.23f), 0.055f, 0.03f, Ink.Rust, 7, 0.04f); s.Rod(V(-0.12f, 1.02f, -0.23f), V(-0.11f, 0.95f, -0.22f), 0.03f, 0.003f, Ink.Fur, 7);
            // The leash, coiled from shoulder to hip.
            s.Group = 16;
            for (int coil = 0; coil < (s.Fine ? 3 : 1); coil++)
            {
                const int parts = 12;
                Vector3 Coil(int i) { float a = i * Mathf.PI * 2 / parts; var p = V(Mathf.Sin(a) * (0.215f + coil * 0.006f), Mathf.Cos(a) * 0.27f, 0); p = Quaternion.Euler(0, 0, -32) * p; return p + V(0.02f + coil * 0.02f, 1.2f, p.x * 0.12f + (Mathf.Abs(p.y) > 0.24f ? 0 : 0.155f + coil * 0.008f)); }
                for (int i = 0; i < parts; i++) { Vector3 a = Coil(i), b = Coil(i + 1); if (a.z > 0.1f || b.z > 0.1f) s.Rod(a, b, 0.0105f, 0.0105f, Ink.Rope, 5, coil * 0.04f); }
            }
            s.On(Bone.Hips);
            // The curved horn that calls the dog back.
            var horn = new[] { V(0.17f, 1.0f, 0.06f), V(0.215f, 0.93f, 0.08f), V(0.235f, 0.87f, 0.03f), V(0.22f, 0.84f, -0.05f) };
            for (int i = 0; i < 3; i++) s.Rod(horn[i], horn[i + 1], 0.012f + i * 0.012f, 0.024f + i * 0.012f, Ink.OldBone, 7, i * 0.03f);
            s.Rod(horn[3], horn[3] + V(-0.003f, -0.004f, -0.014f), 0.05f, 0.052f, Ink.Gold, 7);
            OnHead(Quaternion.Euler(0, 0, man % 2 == 0 ? 4 : -5));
            Hair(man % 2 == 0 ? Ink.Red : Ink.Hair, -0.01f);
            // A round cap with a broad edge of fur.
            s.Loft(12, Ink.DeepMoss, new[] { new Ring(0.19f, 0.09f, 0.106f, 0.112f), new Ring(0.25f, 0.08f, 0.094f, 0.1f), new Ring(0.285f, 0.05f, 0.06f, 0.066f), new Ring(0.298f, 0.004f, 0.004f, 0.004f) });
            s.Loft(14, Ink.Fur, new[] { new Ring(0.152f, 0.098f, 0.118f, 0.125f, 0, -0.1f, 0.04f), new Ring(0.175f, 0.112f, 0.132f, 0.138f, 0, 0.03f, 0.05f), new Ring(0.205f, 0.108f, 0.127f, 0.133f, 0, 0.05f, 0.05f), new Ring(0.222f, 0.088f, 0.104f, 0.11f, 0, -0.06f, 0.03f) }, false, 8);
            s.AtFeet();
            Scabbard(0.44f, 0.024f, Ink.Hide, Ink.OldBone);
            OnWeapon();
            Sword(0.46f, 0.025f, Ink.Pale, Ink.Iron);
        }

        // ---- The monk: a gown down to the feet, a cord, and a lantern on a crook

        void DressMonk(Ink tunic, float stout)
        {
            Tunic(tunic, Ink.Umber, 0.14f, 0.235f, stout, 9, 0.07f);
            s.Bones = Trunk;
            // A long apron before and behind, and the cord with its three knots.
            s.Bones = Skirt;
            foreach (int way in new[] { 1, -1 })
                for (int i = 0; i < 4; i++)
                {
                    float a = 0.22f + i * 0.21f, b = a + 0.21f;
                    Vector3 On(float x, float y) => V(x, y, way * (Mathf.Lerp(0.236f, 0.128f, Mathf.InverseLerp(0.14f, 1.05f, y)) - 0.06f * Mathf.Abs(x)));
                    s.Facet(V(0, 0.1f, way), Ink.Umber, i % 2 * 0.03f, On(-0.1f, a), On(0.1f, a), On(0.095f, b), On(-0.095f, b));
                }
            s.Bones = Trunk;
            foreach (int way in new[] { 1, -1 }) for (int i = 0; i < 2; i++) { float a = 1.06f + i * 0.19f, b = a + 0.19f; float Z(float y) => way * (0.122f + 0.026f * Mathf.Sin((y - 1.06f) * 8)); s.Facet(V(0, 0, way), Ink.Umber, 0.02f, V(-0.095f, a, Z(a)), V(0.095f, a, Z(a)), V(0.1f, b, Z(b)), V(-0.1f, b, Z(b))); }
            Belt(stout, Ink.Rope, Ink.Rope, false, 0.006f);
            s.Bones = Skirt;
            s.Rod(V(0.07f, 1.04f, 0.145f), V(0.085f, 0.66f, 0.2f), 0.009f, 0.009f, Ink.Rope, 5);
            for (int i = 0; i < 3; i++) s.Ball(V(0.075f + i * 0.004f, 0.88f - i * 0.1f, 0.17f + i * 0.013f), V(0.017f, 0.019f, 0.017f), Ink.Rope, -90, 6, 4);
            s.On(Bone.Hips);
            s.Box(V(-0.17f, 0.96f, 0.06f), V(0.11f, 0.14f, 0.05f), Ink.Sack, Quaternion.Euler(0, -62, 0)); // linen and herbs
            s.Box(V(-0.172f, 1.01f, 0.062f), V(0.115f, 0.05f, 0.056f), Ink.Leather, Quaternion.Euler(0, -62, 0));
            s.On(Bone.Chest);
            s.Box(V(0, 1.27f, 0.163f), V(0.022f, 0.12f, 0.014f), Ink.Gold); s.Box(V(0, 1.292f, 0.163f), V(0.075f, 0.022f, 0.014f), Ink.Gold);
            foreach (int side in new[] { -1, 1 }) s.Rod(V(0, 1.33f, 0.158f), V(side * 0.09f, 1.47f, 0.1f), 0.004f, 0.004f, Ink.Gold, 3);
            // Wide sleeves that hang from the forearms.
            for (int side = -1; side <= 1; side += 2)
            {
                s.Group = 20 + side;
                s.On(side < 0 ? Bone.ForeL : Bone.ForeR);
                s.At(V(side * Bone.ShoulderX, 0, 0));
                s.Loft(12, tunic, new[] { new Ring(0.9f, 0.078f, 0.06f, 0.115f, -0.02f, -0.05f), new Ring(1, 0.066f, 0.058f, 0.085f, -0.01f), new Ring(1.12f, 0.055f, 0.052f, 0.06f) }, true, 0, 2, null, Ink.Umber);
                s.AtFeet();
            }
            // The hood lies on his shoulders. A ring of hair around a bald crown.
            s.Group = 14;
            s.Bones = Mantle;
            s.Loft(16, tunic, new[] { new Ring(1.33f, 0.285f, 0.165f, 0.18f, 0, -0.08f, 0.04f), new Ring(1.42f, 0.285f, 0.158f, 0.18f, 0, 0.02f, 0.03f), new Ring(1.485f, 0.21f, 0.135f, 0.17f, -0.01f, 0.05f, 0.03f), new Ring(1.53f, 0.125f, 0.108f, 0.17f, -0.03f, 0.05f, 0.03f), new Ring(1.55f, 0.09f, 0.075f, 0.12f, -0.03f, -0.15f) }, true, 7);
            OnHead();
            s.Loft(14, man % 2 == 0 ? Ink.Grey : Ink.Hair, new[] { new Ring(0.05f, 0.078f, 0.05f, 0.102f, -0.01f, -0.06f, 0.05f, 72), new Ring(0.11f, 0.084f, 0.08f, 0.115f, 0, 0.02f, 0.05f, 52), new Ring(0.165f, 0.085f, 0.105f, 0.115f, 0, 0.03f, 0.04f, 20), new Ring(0.192f, 0.078f, 0.092f, 0.106f, 0, 0.04f, 0.03f), new Ring(0.2f, 0.064f, 0.076f, 0.088f, 0, -0.1f, 0) }, true, 8);
            s.AtFeet();
            // A crook of ash wood in his left hand; the lantern swings from its bow.
            s.Group = 33;
            s.On(Bone.HandL);
            s.At(Bone.GripL);
            const float top = MonkHead;
            s.Rod(V(0, 0, -1.08f), V(0, 0, top), 0.0175f, 0.016f, Ink.Wood, 7);
            s.Rod(V(0, 0, -1.09f), V(0, 0, -1), 0.012f, 0.021f, Ink.Iron, 6);
            Vector3 last = V(0, 0, top);
            for (int i = 1; i <= 7; i++) { float a = i / 7f * 205 * Mathf.Deg2Rad; var next = V(0, -0.1f + 0.1f * Mathf.Cos(a), top + 0.1f * Mathf.Sin(a)); s.Rod(last, next, 0.016f - i * 0.0008f, 0.0155f - i * 0.0008f, Ink.Wood, 6); last = next; }
            s.On(Bone.Extra);
            Rest(role, duty, Bone.Extra, out var hook, out _);
            s.At(hook);
            s.Rod(V(0, 0.02f, 0), V(0, -0.05f, 0), 0.004f, 0.004f, Ink.Gold, 4);
            s.Loft(6, Ink.Gold, new[] { new Ring(-0.115f, 0.075f, 0.075f, 0.075f, 0, -0.1f), new Ring(-0.1f, 0.066f), new Ring(-0.06f, 0.016f), new Ring(-0.045f, 0.004f) });
            s.Loft(6, Ink.EmberGlow, new[] { new Ring(-0.27f, 0.03f, 0.03f, 0.03f, 0, 0.2f), new Ring(-0.2f, 0.05f, 0.05f, 0.05f, 0, 0.35f), new Ring(-0.12f, 0.034f, 0.034f, 0.034f, 0, 0.35f) });
            s.Loft(6, Ink.Gold, new[] { new Ring(-0.305f, 0.05f), new Ring(-0.295f, 0.066f), new Ring(-0.27f, 0.064f), new Ring(-0.266f, 0.004f) });
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3; s.Rod(V(Mathf.Sin(a) * 0.06f, -0.275f, Mathf.Cos(a) * 0.06f), V(Mathf.Sin(a) * 0.06f, -0.108f, Mathf.Cos(a) * 0.06f), 0.0055f, 0.0055f, Ink.Gold, 4); }
            // A short club, for those who do not want to hear.
            s.Group = 31;
            OnWeapon();
            s.Rod(V(0, 0, -0.08f), V(0, 0, 0.34f), 0.014f, 0.019f, Ink.Wood, 6);
            s.Rod(V(0, 0, 0.34f), V(0, 0, 0.46f), 0.036f, 0.04f, Ink.Umber, 7); s.Rod(V(0, 0, 0.36f), V(0, 0, 0.385f), 0.043f, 0.043f, Ink.Iron, 7);
        }

        /// Where the crook of the monk begins to bend, above his fist.
        internal const float MonkHead = 1.1f;

        // ---- The drummer: half red, half yellow, a feathered hat, and the drum at his left side

        void DressDrummer(Ink tunic, float stout)
        {
            Tunic(tunic, Ink.Crimson, 0.6f, 0.22f, stout, 10, 0.1f);
            Belt(stout, Ink.Boot, Ink.Gold, false);
            // One half of him in the other colour, with a row of buttons between.
            s.Bones = Trunk;
            s.Loft(14, Ink.Crimson, new[] { new Ring(1.07f, 0.147f * stout, 0.116f, 0.106f, 0, -0.06f, 0, 0.1f), new Ring(1.2f, 0.16f * stout, 0.128f, 0.114f, 0, 0, 0, 0.1f), new Ring(1.32f, 0.186f * stout, 0.138f, 0.13f, 0, 0.04f, 0, 0.1f), new Ring(1.4f, 0.18f, 0.116f, 0.124f, 0, 0.02f, 0, 0.1f) }, true);
            foreach (int way in new[] { 1, -1 }) for (int i = 0; i < 4; i++) { float a = 1.08f + i * 0.08f, b = a + 0.08f; float Z(float y) => way * (0.126f + 0.014f * Mathf.Sin((y - 1.05f) * 8)); s.Facet(V(-0.2f, 0, way), Ink.Gold, 0.03f, V(0, a, Z(a)), V(-0.095f, a, Z(a) * 0.9f), V(-0.11f, b, Z(b) * 0.9f), V(0, b, Z(b))); }
            s.On(Bone.Chest);
            if (s.Fine) for (int i = 0; i < 5; i++) s.Ball(V(0, 1.11f + i * 0.062f, 0.142f + 0.01f * Mathf.Sin(i)), V(0.011f, 0.011f, 0.008f), Ink.Pale, -90, 5, 3);
            // Shoulders like wings.
            for (int side = -1; side <= 1; side += 2)
            {
                s.Group = 20 + side;
                int arm = side < 0 ? Bone.ArmL : Bone.ArmR;
                s.Bones = _ => (Bone.Chest, arm, 0.55f);
                s.At(V(side * (Bone.ShoulderX + 0.01f), 1.42f, 0));
                s.Loft(12, side < 0 ? Ink.Gold : Ink.Crimson, new[] { new Ring(-0.05f, 0.115f, 0.115f, 0.115f, 0, -0.08f, 0.12f), new Ring(0.01f, 0.095f, 0.1f, 0.1f, 0, 0.02f, 0.06f), new Ring(0.05f, 0.05f, 0.055f, 0.055f, 0, 0.06f), new Ring(0.06f, 0.004f, 0.004f, 0.004f) }, false, 6, 2, null, null);
                s.AtFeet();
            }
            Strap(Ink.Pale, -1, 0.026f, 0.004f);
            // The hat, with one long feather to the back.
            OnHead(Quaternion.Euler(-3, 0, -7));
            Hair(Ink.Blond, -0.03f);
            s.Loft(14, Ink.Crimson, new[] { new Ring(0.172f, 0.15f, 0.17f, 0.17f, 0, -0.08f, 0.04f), new Ring(0.182f, 0.152f, 0.173f, 0.173f, 0, 0.08f, 0.04f), new Ring(0.19f, 0.1f, 0.12f, 0.124f, 0, -0.08f), new Ring(0.23f, 0.112f, 0.13f, 0.135f, 0, 0.03f, 0.05f), new Ring(0.265f, 0.09f, 0.104f, 0.11f, 0, 0.05f, 0.04f), new Ring(0.28f, 0.004f, 0.004f, 0.004f) }, true, 7);
            var plume = new[] { V(0.09f, 0.2f, 0.03f), V(0.12f, 0.3f, -0.05f), V(0.125f, 0.345f, -0.17f), V(0.11f, 0.3f, -0.29f), V(0.1f, 0.21f, -0.36f) };
            for (int i = 0; i < 4; i++) s.Rod(plume[i], plume[i + 1], 0.012f + (i % 3) * 0.013f, i == 3 ? 0.003f : 0.026f, i % 2 == 0 ? Ink.Pale : Ink.White, 6, i * 0.03f);
            s.AtFeet();
            // The drum hangs before his left thigh, leaning, so that both sticks reach it.
            s.Group = 34;
            s.On(Bone.Hips);
            s.At(DrumPlace, DrumTurn);
            s.Loft(16, Ink.Blue, new[] { new Ring(-0.24f, 0.165f), new Ring(-0.04f, 0.168f) }, true);
            foreach (float y in new[] { -0.262f, -0.05f }) s.Loft(16, Ink.Gold, new[] { new Ring(y, 0.172f, 0.172f, 0.172f, 0, -0.05f), new Ring(y + 0.004f, 0.18f), new Ring(y + 0.036f, 0.18f, 0.18f, 0.18f, 0, 0.06f), new Ring(y + 0.04f, 0.166f) }, true);
            s.Loft(16, Ink.Fur, new[] { new Ring(-0.018f, 0.168f, 0.168f, 0.168f, 0, 0.02f), new Ring(-0.014f, 0.004f, 0.004f, 0.004f, 0, 0.08f) });
            s.Loft(16, Ink.Fur, new[] { new Ring(-0.25f, 0.004f), new Ring(-0.246f, 0.166f) });
            int cords = s.Fine ? 9 : 5;
            for (int i = 0; i < cords; i++) for (int k = 0; k < 2; k++) { float a = (i + k * 0.5f) * Mathf.PI * 2 / cords, b = (i + 0.5f + k * 0.5f) * Mathf.PI * 2 / cords; s.Rod(V(Mathf.Sin(a) * 0.173f, k == 0 ? -0.05f : -0.225f, Mathf.Cos(a) * 0.173f), V(Mathf.Sin(b) * 0.173f, k == 0 ? -0.225f : -0.05f, Mathf.Cos(b) * 0.173f), 0.005f, 0.005f, Ink.Fur, 3); }
            s.AtFeet();
            // A stick in each hand.
            s.Group = 33;
            s.On(Bone.HandL);
            s.At(Bone.GripL);
            Stick();
            OnWeapon();
            Stick();
        }

        void Stick() { s.Rod(V(0, 0, -0.07f), V(0, 0, 0.3f), 0.011f, 0.009f, Ink.Wood, 5); s.Ball(V(0, 0, 0.31f), V(0.02f, 0.02f, 0.028f), Ink.Fur, -90, 7, 4); }

        /// The middle of the skin of the drum, and how it leans.
        internal static readonly Vector3 DrumPlace = new Vector3(-0.1f, 0.98f, 0.31f);
        internal static readonly Quaternion DrumTurn = Quaternion.Euler(24, 0, 10);

        // ---- The alchemist: a long coat, goggles, and a chest full of glowing flasks on his back

        void DressAlchemist(Ink tunic, float stout)
        {
            Tunic(tunic, Ink.Night, 0.34f, 0.235f, stout, 9, 0.09f);
            s.Bones = Trunk;
            // A stiff leather apron, burnt in places.
            s.Loft(14, Ink.Leather, new[] { new Ring(1.05f, 0.15f * stout, 0.124f, 0.112f, 0, -0.06f, 0, 40), new Ring(1.2f, 0.16f * stout, 0.133f, 0.116f, 0, 0, 0, 40), new Ring(1.32f, 0.17f * stout, 0.142f, 0.13f, 0, 0.04f, 0, 52), new Ring(1.38f, 0.16f, 0.128f, 0.13f, 0, 0.04f, 0, 60) }, true);
            s.Bones = Skirt;
            for (int i = 0; i < 3; i++)
            {
                float a = 0.5f + i * 0.18f, b = a + 0.18f;
                Vector3 On(float x, float y) => V(x, y, Mathf.Lerp(0.262f, 0.146f, Mathf.InverseLerp(0.4f, 1.05f, y)) - 0.6f * x * x);
                foreach (int side in new[] { -1, 1 }) s.Facet(V(side * 0.3f, 0, 1), i == 0 ? Ink.Umber : Ink.Leather, i * 0.03f, On(0, a), On(side * 0.13f, a), On(side * 0.12f, b), On(0, b));
            }
            Belt(stout, Ink.Boot, Ink.Gold, true, 0.012f);
            Strap(Ink.Boot, 1, 0.026f);
            s.On(Bone.Chest);
            for (int i = 0; i < 4; i++) { float k = i / 3f; var at = V(Mathf.Lerp(0.115f, -0.1f, k), Mathf.Lerp(1.37f, 1.14f, k), 0.158f + 0.01f * Mathf.Sin(k * Mathf.PI)); Flask(at, 0.6f, i % 2 == 0 ? Ink.EmberGlow : Ink.SapGlow); }
            // The chest on his back: a frame of wood with three shelves.
            s.Group = 16;
            s.Box(V(0, 1.21f, -0.215f), V(0.33f, 0.44f, 0.05f), Ink.Umber);
            foreach (int side in new[] { -1, 1 }) { s.Box(V(side * 0.17f, 1.21f, -0.28f), V(0.022f, 0.47f, 0.17f), Ink.Wood); }
            for (int i = 0; i < 3; i++) s.Box(V(0, 0.99f + i * 0.215f, -0.285f), V(0.34f, 0.022f, 0.16f), Ink.Wood, null, i * 0.03f);
            for (int i = 0; i < 6; i++) { if (!s.Fine && i % 2 == 1) continue; var at = V(-0.1f + i % 3 * 0.1f, 1.065f + i / 3 * 0.215f, -0.3f); Flask(at, i % 3 == 1 ? 1.15f : 0.9f, new[] { Ink.EmberGlow, Ink.SapGlow, Ink.GhostGlow, Ink.SapGlow, Ink.EmberGlow, Ink.Ruby }[i]); }
            s.Rod(V(0.1f, 1.43f, -0.29f), V(0.12f, 1.6f, -0.3f), 0.03f, 0.022f, Ink.Gold, 7); s.Rod(V(0.12f, 1.6f, -0.3f), V(0.04f, 1.67f, -0.31f), 0.02f, 0.013f, Ink.Gold, 7); // the neck of a still
            // Bald, with a leather cap and goggles that shine a little.
            OnHead();
            s.Loft(12, Ink.Boot, new[] { new Ring(0.03f, 0.083f, 0.05f, 0.108f, -0.008f, -0.05f, 0, 70), new Ring(0.1f, 0.084f, 0.08f, 0.115f, 0, 0, 0, 55), new Ring(0.16f, 0.082f, 0.105f, 0.112f, 0, 0.03f), new Ring(0.21f, 0.074f, 0.09f, 0.1f, 0, 0.03f), new Ring(0.245f, 0.045f, 0.055f, 0.06f), new Ring(0.253f, 0.004f, 0.004f, 0.004f) }, true);
            s.Loft(12, Ink.Leather, new[] { new Ring(0.112f, 0.086f, 0.105f, 0.119f), new Ring(0.136f, 0.086f, 0.107f, 0.119f, 0, 0.05f) }, true);
            foreach (int side in new[] { -1, 1 }) { s.Rod(V(side * 0.033f, 0.122f, 0.088f), V(side * 0.036f, 0.123f, 0.122f), 0.03f, 0.027f, Ink.Gold, 9); s.Rod(V(side * 0.036f, 0.123f, 0.118f), V(side * 0.0363f, 0.123f, 0.124f), 0.021f, 0.02f, Ink.SapGlow, 9, -0.1f); }
            s.AtFeet();
            // One flask always lies ready in his left hand.
            s.Group = 33;
            s.On(Bone.HandL);
            s.At(Bone.GripL, Quaternion.Euler(90, 0, 0));
            Flask(V(0, 0.07f, 0), 1.25f, Ink.EmberGlow);
            s.AtFeet();
            Scabbard(0.3f, 0.018f, Ink.Night, Ink.Gold);
            OnWeapon();
            Sword(0.32f, 0.02f, Ink.Pale, Ink.Gold);
        }

        /// A round bottle with a cork; what is in it shines.
        void Flask(Vector3 at, float size, Ink ink) => Flask(s, at, size, ink);
        internal static void Flask(Shape s, Vector3 at, float size, Ink ink)
        {
            s.Ball(at, Vector3.one * (0.034f * size), ink, -90, 8, 5);
            s.Rod(at + V(0, 0.028f, 0) * size, at + V(0, 0.062f, 0) * size, 0.012f * size, 0.01f * size, Ink.Pale, 6);
            s.Rod(at + V(0, 0.058f, 0) * size, at + V(0, 0.078f, 0) * size, 0.012f * size, 0.013f * size, Ink.Wood, 6);
        }
    }
}
