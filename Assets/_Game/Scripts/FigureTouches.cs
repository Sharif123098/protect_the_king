using UnityEngine;

namespace ProtectTheKing
{
    /// What makes one soldier different from the next who wears the same coat: his build, how old his cloth is, and what he has hung about himself on many roads.
    sealed partial class FigureBody
    {
        static readonly float[] builds = { 1, 1.1f, 0.95f, 1.15f, 0.98f, 1.06f, 0.93f, 1.12f, 1.02f, 0.96f, 1.08f };
        // New blue, washed out, mended with greener cloth, almost black from the rain, sun-bleached.
        static readonly Color[] wears = { Color.white, new Color(0.92f, 0.94f, 0.9f), new Color(0.74f, 0.9f, 0.78f), new Color(0.58f, 0.6f, 0.66f), new Color(1, 0.93f, 0.8f), new Color(0.8f, 0.76f, 0.78f) };

        /// How broad he is. Who is in plate has to fit into it.
        float Build => guard && !castle && !gowned && duty != Duty.Shield && duty != Duty.Rider && duty != Duty.Axeman ? builds[man] : 1;
        /// In this one's helmet one sees his hair and his neck, no mail hood.
        bool Bareneck => duty == Duty.Outer && man % 3 == 1;

        void Scarf(Ink ink)
        {
            s.Group = 15;
            s.Bones = Trunk;
            Vector4 Fold(Vector3 p) { float f = Mathf.Sin(Mathf.Atan2(p.x, p.z) * 7 + p.y * 90 + man); return new Vector4(0, 0.005f * f, 0, 0.09f * f); }
            s.Loft(16, ink, new[] { new Ring(1.445f, 0.15f, 0.122f, 0.13f, 0, -0.15f), new Ring(1.465f, 0.152f, 0.132f, 0.136f, 0, 0.02f), new Ring(1.495f, 0.13f, 0.13f, 0.126f, 0.002f, -0.05f), new Ring(1.515f, 0.126f, 0.132f, 0.124f, 0.002f, 0.04f), new Ring(1.54f, 0.108f, 0.116f, 0.108f, 0.002f, 0), new Ring(1.545f, 0.09f, 0.1f, 0.095f, 0, -0.3f) }, false, 0, 2, Fold);
            s.On(Bone.Chest);
            float side = man % 2 * 2 - 1;
            s.Ball(V(side * 0.07f, 1.455f, 0.13f), V(0.026f, 0.024f, 0.02f), ink, -90, 7, 4);
            s.Box(V(side * 0.085f, 1.365f, 0.155f), V(0.05f, 0.17f, 0.012f), ink, Quaternion.Euler(-4, side * 18, side * 7), -0.04f, 0.85f);
        }

        /// A belt with little things in it across the chest. Above the coat and under the cloak.
        void Bandolier(float stout, bool vials)
        {
            s.Group = 17;
            s.Bones = Trunk;
            int parts = s.Fine ? 18 : 9;
            float side = man % 2 * 2 - 1;
            Vector3 P(float a) { float r = a * Mathf.Deg2Rad, across = Mathf.Cos(r), up = Mathf.Sin(r), y = 1.25f + 0.2f * up; return V(side * up * 0.13f * stout, y, across > 0 ? across * 0.158f : across * 0.15f); }
            for (int i = 0; i < parts; i++) s.Rod(P(i * 360f / parts), P((i + 1) * 360f / parts), 0.0155f, 0.0155f, Ink.Hide, 5, i % 2 * 0.03f);
            if (!s.Fine) return;
            for (int i = -2; i <= 2; i++)
            {
                Vector3 at = P(i * 19 + 4) + V(0, 0, 0.018f);
                if (vials) { s.Rod(at + V(0, -0.03f, 0), at + V(0, 0.022f, 0), 0.0125f, 0.0125f, i % 2 == 0 ? Ink.Moss : Ink.Sapphire, 7); s.Rod(at + V(0, 0.022f, 0), at + V(0, 0.036f, 0), 0.0075f, 0.0075f, Ink.Sack, 5); }
                else s.Box(at, V(0.04f, 0.05f, 0.026f), Ink.Leather, Quaternion.Euler(0, i * 14, side * -32), i % 2 * 0.05f);
            }
        }

        /// What he sleeps in, rolled up over the cloak.
        void Bedroll(Ink ink)
        {
            s.Group = 18;
            s.On(Bone.Chest);
            Vector3 middle = V(0, 1.33f, -0.235f);
            s.Rod(middle - V(0.24f, 0.012f, 0), middle + V(0.24f, 0.012f, 0), 0.07f, 0.07f, ink, 11);
            foreach (float x in new[] { -0.24f, 0.24f }) { float y = x * 0.05f; s.Rod(middle + V(x, y, 0), middle + V(x * 1.02f, y, 0), 0.046f, 0.046f, Ink.DarkRag, 9); s.Rod(middle + V(x * 1.02f, y, 0), middle + V(x * 1.035f, y, 0), 0.022f, 0.022f, ink, 7); }
            foreach (float x in new[] { -0.13f, 0.13f })
            {
                s.Rod(middle + V(x - 0.011f, x * 0.05f, 0), middle + V(x + 0.011f, x * 0.05f, 0), 0.0765f, 0.0765f, Ink.Leather, 11);
                s.Tube(Ink.Leather, 5, new[] { middle + V(x, 0.07f, 0.03f), V(x * 0.95f, 1.475f, -0.1f), V(x * 0.9f, 1.5f, 0.02f), V(x * 0.95f, 1.42f, 0.14f) }, new[] { 0.011f, 0.011f, 0.011f, 0.011f });
            }
        }

        void Flask(float stout)
        {
            s.Group = 19;
            s.On(Bone.Hips);
            Vector3 at = V(0.185f * stout, 0.965f, -0.075f);
            s.Ball(at, V(0.036f, 0.062f, 0.055f), Ink.Umber, -90, 9, 6, 0, Quaternion.Euler(0, 24, 0));
            s.Rod(at + V(0, 0.055f, 0), at + V(0, 0.082f, 0), 0.014f, 0.012f, Ink.Bone, 6); s.Rod(at + V(0, 0.07f, 0), V(0.16f * stout, 1.06f, -0.07f), 0.006f, 0.006f, Ink.Leather, 4);
        }

        /// Linen around the upper arm, with a stain where the last arrow was.
        void Bandage(int side)
        {
            s.Group = 6 + side;
            s.On(side < 0 ? Bone.ArmL : Bone.ArmR);
            s.At(V(side * Bone.ShoulderX, 0, 0));
            for (int i = 0; i < (s.Fine ? 3 : 1); i++)
                s.Loft(10, Ink.Fur, new[] { new Ring(1.225f + i * 0.024f, 0.06f, 0.06f, 0.058f, 0, -0.12f), new Ring(1.238f + i * 0.024f, 0.07f, 0.07f, 0.068f), new Ring(1.256f + i * 0.024f, 0.061f, 0.061f, 0.059f, 0, -0.12f) }, false, 0, 2, p => new Vector4(0, p.x * (i % 2 == 0 ? 0.25f : -0.25f), 0, 0));
            s.Ball(V(side * 0.062f, 1.262f, 0.012f), V(0.013f, 0.02f, 0.021f), Ink.Gore, -90, 7, 4);
            s.AtFeet();
        }

        void FurCollar()
        {
            s.Group = 15;
            s.Bones = Trunk;
            s.Loft(18, Ink.MattedFur, new[] { new Ring(1.4f, 0.235f, 0.15f, 0.17f, -0.01f, -0.1f, 0.05f, 16), new Ring(1.45f, 0.205f, 0.15f, 0.165f, -0.01f, 0.03f, 0.05f, 18), new Ring(1.5f, 0.14f, 0.125f, 0.14f, -0.006f, 0.04f, 0.04f, 24), new Ring(1.525f, 0.108f, 0.108f, 0.115f, 0, -0.1f, 0, 30) }, true, 9, 2, p => new Vector4(0, 0, 0, 0.3f * (Mathf.PerlinNoise(p.x * 50 + 9, p.y * 40 + p.z * 30 + 9) - 0.5f)), Ink.Hide);
        }

        /// Called when he is dressed.
        void Touches(Ink tunic, float stout)
        {
            Color old = wears[(man * 5 + (int)duty) % wears.Length];
            s.Dye(tunic, old); s.Dye(Ink.DeepBlue, Color.Lerp(old, Color.white, 0.3f));
            if (duty == Duty.Rider || gowned) return;
            bool plate = duty == Duty.Shield || duty == Duty.Axeman, cloak = duty == Duty.Outer || duty == Duty.Scout || duty == Duty.Archer, load = duty == Duty.Torch || duty == Duty.Archer || duty == Duty.Hound || duty == Duty.Alchemist || duty == Duty.Drummer;
            int own = (man + (int)duty * 3) % 11;
            if (!plate && duty != Duty.Scout && duty != Duty.Archer && duty != Duty.Torch && (own == 1 || own == 4 || own == 8 || Bareneck)) Scarf(own == 1 ? Ink.DeepRed : own == 4 ? Ink.Rust : Ink.DeepMoss);
            else if (duty == Duty.Outer && own % 4 == 2) FurCollar();
            if (!plate && !load && (own == 2 || own == 5 || own == 9)) Bandolier(stout, own == 5);
            if (!plate && !load && cloak && (own == 0 || own == 3 || own == 7)) Bedroll(own == 3 ? Ink.Sack : Ink.Umber);
            if (own % 3 == 0) Flask(plate ? 1.15f : stout);
            if (own == 2 || own == 6 || own == 10) Bandage(own == 6 ? 1 : -1);
            s.AtFeet();
        }
    }
}
