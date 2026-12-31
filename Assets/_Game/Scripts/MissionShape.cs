using UnityEngine;

namespace ProtectTheKing
{
    /// The things that errands bring along: herbs and tracks beside the road, a lamp to be lit, and what stands at a place for one night.
    static class MissionShape
    {
        internal static void Draw(Shape s, Prop what, System.Random dice)
        {
            float R(float from, float to) => from + (to - from) * (float)dice.NextDouble();
            Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
            switch (what)
            {
                case Prop.Herb: // pale flowers on thin stalks
                    for (int i = 0; i < 9; i++)
                    {
                        float a = i * 0.7f + R(-0.2f, 0.2f), far = R(0.05f, 0.24f), high = R(0.16f, 0.34f);
                        Vector3 foot = V(Mathf.Sin(a) * far * 0.5f, 0, Mathf.Cos(a) * far * 0.5f), top = V(Mathf.Sin(a) * far, high, Mathf.Cos(a) * far);
                        s.Rod(foot, top, 0.009f, 0.006f, Ink.Moss, 4);
                        s.Ball(Vector3.Lerp(foot, top, 0.4f), V(0.05f, 0.008f, 0.022f), Ink.DeepMoss, -90, 6, 3, 0, Quaternion.Euler(-24, a * 57, 0));
                        if (i % 3 != 0) s.Ball(top, V(0.034f, 0.026f, 0.034f), Ink.GhostGlow, -90, 6, 4); else s.Ball(top, V(0.018f, 0.03f, 0.018f), Ink.Lichen, -90, 5, 3);
                    }
                    break;
                case Prop.Track: // a claw has gone deep into the mud, and something was carried off
                    s.Ball(V(0, 0.005f, -0.08f), V(0.21f, 0.02f, 0.27f), Ink.Night, -90, 9, 4);
                    for (int i = -1; i < 3; i++) { s.Ball(V(i * 0.13f - 0.06f, 0.006f, 0.27f - Mathf.Abs(i) * 0.03f), V(0.05f, 0.018f, 0.12f), Ink.Night, -90, 6, 4, 0, Quaternion.Euler(0, i * 12, 0)); s.Ball(V(i * 0.15f - 0.06f, 0.02f, 0.42f), V(0.045f, 0.03f, 0.03f), Ink.DeadBark, -90, 5, 3); }
                    s.Box(V(0.34f, 0.03f, 0.05f), V(0.2f, 0.015f, 0.34f), Ink.Crimson, Quaternion.Euler(4, 31, 9)); // a torn cloth
                    for (int i = 0; i < 5; i++) s.Ball(V(R(-0.4f, 0.4f), 0.005f, R(-0.4f, 0.5f)), V(R(0.02f, 0.07f), 0.008f, R(0.02f, 0.05f)), Ink.Gore, -90, 6, 3);
                    break;
                case Prop.WayLamp: // a lantern in a little house on a post
                    s.Rod(V(0, -0.2f, 0), V(0.02f, 1.16f, 0), 0.055f, 0.045f, Ink.DeadBark, 7);
                    s.Box(V(0.02f, 1.18f, 0), V(0.34f, 0.04f, 0.34f), Ink.Wood);
                    for (int i = 0; i < 4; i++) s.Rod(V(i < 2 ? -0.11f : 0.15f, 1.2f, i % 2 == 0 ? -0.13f : 0.13f), V(i < 2 ? -0.11f : 0.15f, 1.5f, i % 2 == 0 ? -0.13f : 0.13f), 0.014f, 0.014f, Ink.Wood, 4);
                    for (int side = -1; side < 2; side += 2) s.Box(V(0.02f + side * 0.1f, 1.57f, 0), V(0.27f, 0.025f, 0.4f), Ink.Umber, Quaternion.Euler(0, 0, -side * 34));
                    s.Rod(V(0.02f, 1.2f, 0), V(0.02f, 1.27f, 0), 0.045f, 0.04f, Ink.Fur, 7);
                    for (int i = 0; i < 5; i++) s.Ball(V(R(-0.2f, 0.2f), 0.02f, R(-0.2f, 0.2f)), V(0.09f, 0.07f, 0.08f), Ink.Grey, -30, 6, 4, R(-0.1f, 0.05f));
                    break;
                case Prop.Crate:
                    s.Box(V(0, 0.2f, 0), V(0.52f, 0.38f, 0.42f), Ink.Wood, null, -0.08f);
                    for (int side = -1; side < 2; side += 2) { s.Box(V(side * 0.24f, 0.2f, 0), V(0.05f, 0.41f, 0.45f), Ink.Umber); s.Box(V(0, 0.2f, side * 0.215f), V(0.5f, 0.05f, 0.02f), Ink.Umber, Quaternion.Euler(0, 0, 32)); }
                    for (int i = 0; i < 6; i++) s.Rod(V(R(-0.2f, 0.2f), 0.38f, R(-0.16f, 0.16f)), V(R(-0.26f, 0.26f), R(0.42f, 0.46f), R(-0.2f, 0.2f)), 0.006f, 0.004f, Ink.Straw, 4);
                    break;
                case Prop.Cage:
                    s.Box(V(0, 0.09f, 0), V(1.24f, 0.12f, 1.04f), Ink.Umber);
                    s.Box(V(0, 1.62f, 0), V(1.24f, 0.09f, 1.04f), Ink.Umber);
                    for (int i = 0; i < 7; i++) for (int side = -1; side < 2; side += 2) s.Rod(V(-0.54f + i * 0.18f, 0.14f, side * 0.46f), V(-0.54f + i * 0.18f, 1.6f, side * 0.46f), 0.017f, 0.017f, Ink.Rust, 5);
                    for (int i = 0; i < 4; i++) for (int side = -1; side < 2; side += 2) s.Rod(V(side * 0.56f, 0.14f, -0.3f + i * 0.2f), V(side * 0.56f, 1.6f, -0.3f + i * 0.2f), 0.017f, 0.017f, Ink.Rust, 5);
                    for (int i = 0; i < 12; i++) s.Rod(V(R(-0.5f, 0.5f), 0.16f, R(-0.4f, 0.4f)), V(R(-0.5f, 0.5f), 0.19f, R(-0.4f, 0.4f)), 0.008f, 0.005f, Ink.Straw, 4);
                    s.Box(V(0.2f, 0.85f, 0.49f), V(0.1f, 0.13f, 0.05f), Ink.Iron);
                    break;
                case Prop.Arch: // two poles, a garland between them, and a lamp in the middle
                    for (int side = -1; side < 2; side += 2) s.Rod(V(side * 0.95f, -0.2f, 0), V(side * 0.9f, 2.25f, 0), 0.045f, 0.035f, Ink.Wood, 6);
                    for (int i = 0; i < 17; i++)
                    {
                        float t = i / 16f * 2 - 1, y = 2.22f - 0.24f * (1 - t * t);
                        s.Ball(V(t * 0.92f, y, R(-0.04f, 0.04f)), V(0.085f, 0.07f, 0.08f), i % 2 == 0 ? Ink.Moss : Ink.DeepMoss, -90, 6, 4);
                        if (i % 3 == 1) s.Ball(V(t * 0.92f, y - 0.05f, 0.07f), V(0.045f, 0.045f, 0.03f), i % 2 == 0 ? Ink.White : Ink.Crimson, -90, 6, 4);
                    }
                    s.Rod(V(0, 1.96f, 0), V(0, 1.98f, 0), 0.075f, 0.075f, Ink.Iron, 8);
                    s.Ball(V(0, 1.9f, 0), V(0.035f, 0.055f, 0.035f), Ink.EmberGlow, -90, 6, 4);
                    s.Rod(V(0, 1.8f, 0), V(0, 1.83f, 0), 0.07f, 0.07f, Ink.Iron, 8);
                    break;
                case Prop.Barrier: // sharpened stakes, crossed and tied
                    s.Rod(V(-1.15f, 0.5f, 0), V(1.15f, 0.52f, 0), 0.055f, 0.05f, Ink.Wood, 6);
                    for (int i = 0; i < 6; i++) { float x = -0.95f + i * 0.38f, lean = i % 2 == 0 ? 0.42f : -0.42f, high = R(0.95f, 1.15f); s.Rod(V(x, 0, -lean), V(x + 0.03f, high * 0.86f, lean * 0.9f), 0.045f, 0.04f, Ink.DeadBark, 6); s.Rod(V(x + 0.03f, high * 0.86f, lean * 0.9f), V(x + 0.04f, high, lean * 1.12f), 0.04f, 0.004f, Ink.Straw, 6); s.Ball(V(x, 0.51f, 0), V(0.05f, 0.075f, 0.075f), Ink.Rope, -90, 6, 4); }
                    break;
                case Prop.Bier: // straw and blankets on two poles, for somebody who cannot walk
                    for (int side = -1; side < 2; side += 2) s.Rod(V(side * 0.31f, 0.2f, -1.15f), V(side * 0.31f, 0.2f, 1.15f), 0.028f, 0.028f, Ink.Wood, 6);
                    s.Box(V(0, 0.21f, 0), V(0.6f, 0.05f, 1.75f), Ink.Sack);
                    s.Box(V(0, 0.27f, -0.12f), V(0.66f, 0.08f, 1.2f), Ink.DeepBlue, Quaternion.Euler(0, 3, 0), -0.06f, 0.92f);
                    s.Ball(V(0, 0.27f, 0.68f), V(0.21f, 0.07f, 0.13f), Ink.White, -90, 8, 4, -0.1f);
                    for (int i = 0; i < 4; i++) s.Ball(V(i < 2 ? -0.31f : 0.31f, 0.09f, i % 2 == 0 ? -0.8f : 0.8f), V(0.1f, 0.1f, 0.1f), Ink.Grey, -60, 7, 4, R(-0.1f, 0));
                    break;
            }
        }
    }
}
