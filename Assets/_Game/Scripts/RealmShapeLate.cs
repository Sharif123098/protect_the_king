using UnityEngine;

namespace ProtectTheKing
{
    /// The shapes of three more realms: the wood in silk, the old battlefield, and the feast of lanterns.
    sealed partial class RealmShape
    {
        static readonly Color Silk = C(0.23f, 0.24f, 0.265f, 0.03f), SilkDark = C(0.095f, 0.10f, 0.118f, 0.015f), Thread = C(0.40f, 0.42f, 0.46f, 0.07f), Dew = C(0.30f, 0.50f, 0.85f, 0.5f), Deadwood = C(0.075f, 0.068f, 0.066f),
            Beam = C(0.085f, 0.060f, 0.042f), BeamDark = C(0.036f, 0.026f, 0.020f), Rust = C(0.110f, 0.052f, 0.030f), Iron = C(0.085f, 0.082f, 0.085f), ClothRed = C(0.155f, 0.022f, 0.020f), ClothBlue = C(0.026f, 0.040f, 0.105f), Ember = C(0.62f, 0.085f, 0.010f, 0.8f),
            Lacquer = C(0.105f, 0.020f, 0.016f), PaperGold = C(0.62f, 0.23f, 0.045f, 0.36f), PaperRed = C(0.55f, 0.060f, 0.025f, 0.42f), PaperPale = C(0.50f, 0.21f, 0.06f, 0.30f), Cord = C(0.050f, 0.040f, 0.036f), Dish = C(0.24f, 0.215f, 0.18f);

        /// A man, or something as long as a man, rolled up in silk.
        void Cocoon(Vector3 foot, Vector3 head, float wide, int sides, bool torn)
        {
            var way = new Vector3[5]; float[] thick = { 0.03f, wide * 0.8f, wide, wide * 0.72f, 0.05f };
            for (int i = 0; i < 5; i++) way[i] = Vector3.Lerp(foot, head, i / 4f);
            Tube(way, thick, sides, t => Shaded(Color.Lerp(SilkDark, Silk, 0.3f + 0.7f * Mathf.PingPong(t * 5, 1)), 1));
            if (torn) Lump(Vector3.Lerp(foot, head, 0.55f) + V(0, 0, wide * 0.72f), V(wide * 0.42f, wide * 0.85f, wide * 0.35f), 6, 4, 0.1f, Coal, Coal); // whoever was in there has got out
        }

        /// Threads between two points, as thin as a phone can still show.
        void Line(Vector3 a, Vector3 b, float thick, Color ink) { var side = Vector3.Cross(b - a, V(0.3f, 0.2f, 1)).normalized * thick; Sheet(a - side, a + side, b, ink, ink); }

        /// A paper lantern on its cord.
        void Lantern(Vector3 top, float cord, float big, Color paper, int sides, bool far)
        {
            var at = top - V(0, cord, 0);
            if (!far) Line(top, at, 0.010f, Cord);
            float h = big * 1.25f;
            Turned(new[] { (at.y - h * 2, big * 0.42f, Shaded(paper, 0.55f)), (at.y - h * 1.45f, big * 0.95f, paper), (at.y - h * 0.6f, big, Shaded(paper, 1.1f)), (at.y, big * 0.40f, Shaded(paper, 0.5f)) }, sides, _ => V(at.x, 0, at.z));
            if (far) return;
            Prism(at - V(0, 0.02f, 0), at + V(0, 0.05f, 0), big * 0.46f, big * 0.42f, sides, 0, Lacquer, Lacquer, 0); Prism(at - V(0, h * 2 + 0.04f, 0), at - V(0, h * 2 - 0.02f, 0), big * 0.42f, big * 0.46f, sides, 0, Lacquer, Lacquer, 0);
            var low = at - V(0, h * 2, 0); Sheet(low - V(0.03f, 0, 0), low + V(0.03f, 0, 0), low - V(0, big * 1.2f, 0), Shaded(paper, 0.3f), Lacquer);
        }

        void Late(Growth what, bool far)
        {
            var still = Quaternion.identity;
            switch (what)
            {
                // The wood in silk
                case Growth.SilkTree: // sheets of it from arm to arm, and what hangs in them
                {
                    Bare(6.6f, 0.40f, far ? 5 : 8, far ? 5 : 7, Deadwood, Shaded(Deadwood, 1.4f));
                    for (int i = 0; i < (far ? 6 : 11); i++)
                    {
                        float a = i * 2.4f, y = 2.6f + 0.33f * (i % 9), l = R(1, 1.9f); Vector3 one = V(0.2f, y + R(0.5f, 1.4f), 0), two = Round(a, l, y + R(0.4f, 1.5f)), low = Round(a + R(-0.4f, 0.4f), l * R(0.7f, 1.15f), y - R(0.8f, 2.3f));
                        Sheet(one, two, low, SilkDark, Silk); if (!far) Sheet(two, low, Round(a + 0.6f, l * 0.8f, y - 0.2f), Silk, SilkDark);
                    }
                    Cocoon(V(1.15f, 2.35f, 0.4f), V(1.05f, 4.2f, 0.4f), 0.31f, far ? 5 : 8, false); if (!far) { Cocoon(V(-0.95f, 2.9f, -0.7f), V(-0.9f, 4.3f, -0.6f), 0.24f, 7, false); Line(V(1.05f, 4.2f, 0.4f), V(0.8f, 5.6f, 0.3f), 0.02f, Thread); Line(V(-0.9f, 4.3f, -0.6f), V(-0.6f, 5.4f, -0.4f), 0.02f, Thread); }
                    break;
                }
                case Growth.WebPole: // a dead trunk, and beside it a wheel of threads with dew on it
                {
                    Bow(V(0, -0.4f, 0), V(0.25f, 3, 0.1f), V(-0.15f, 6.2f, 0), 0.27f, 0.10f, far ? 3 : 5, far ? 5 : 7, Deadwood, Shaded(Deadwood, 1.4f)); Bow(V(0.1f, 4.3f, 0), V(1.0f, 5.0f, 0), V(1.9f, 4.7f, 0), 0.10f, 0.03f, far ? 2 : 4, 4, Deadwood, Shaded(Deadwood, 1.4f));
                    Turned(new[] { (0.7f, 0.31f, SilkDark), (1.4f, 0.36f, Silk), (2.3f, 0.29f, SilkDark), (3.0f, 0.24f, Silk) }, far ? 5 : 8, y => V(0.07f * y * 0.5f, 0, 0), 0.08f);
                    Vector3 hub = V(1.02f, 3.5f, 0); int spokes = far ? 7 : 11, rings = far ? 3 : 6; float Reach(int i) => 0.92f + 0.12f * (i * 5 % 4);
                    for (int i = 0; i < spokes; i++)
                    {
                        float a = i * 6.2832f / spokes, b = (i + 1) * 6.2832f / spokes; Vector3 P(float angle, float r) => hub + V(Mathf.Sin(angle) * r, Mathf.Cos(angle) * r * 1.12f, 0.03f * Mathf.Sin(angle * 3));
                        Line(P(a, Reach(i)), hub, far ? 0.022f : 0.012f, Thread);
                        for (int k = 1; k <= rings; k++) Line(P(a, Reach(i) * k / rings), P(b, Reach((i + 1) % spokes) * k / rings), far ? 0.018f : 0.009f, Thread);
                        if (!far && i % 2 == 0) Lump(P(a, Reach(i) * 0.67f), Vector3.one * 0.022f, 4, 2, 0, Dew, Dew);
                    }
                    break;
                }
                case Growth.SilkMound:
                    Lump(V(0, 0.05f, 0), V(0.95f, 0.42f, 0.8f), far ? 6 : 9, 4, 0.14f, SilkDark, Silk);
                    for (int i = 0; i < (far ? 4 : 9); i++) { float a = i * 2.4f; Line(Round(a, 0.55f, 0.32f), Round(a + 0.1f, R(1.1f, 1.7f), 0.03f), 0.03f, Silk); }
                    break;
                case Growth.Cocoons: // three of them, and one is empty
                    Cocoon(V(-0.55f, 0.02f, -0.3f), V(-0.35f, 1.75f, -0.45f), 0.29f, far ? 5 : 8, false); Cocoon(V(0.35f, 0, 0.1f), V(0.5f, 1.55f, 0.0f), 0.27f, far ? 5 : 8, !far);
                    Tube(new[] { V(-0.8f, 0.16f, 0.75f), V(-0.2f, 0.24f, 0.8f), V(0.6f, 0.2f, 0.95f), V(1, 0.12f, 1) }, new[] { 0.04f, 0.25f, 0.26f, 0.05f }, far ? 5 : 7, t => Color.Lerp(SilkDark, Silk, t));
                    for (int i = 0; i < (far ? 2 : 5); i++) Lump(Round(i * 2.4f, 0.3f + 0.12f * i, 0.32f + 0.17f * i), Vector3.one * 0.03f, 4, 2, 0, Dew, Dew);
                    break;

                // The old battlefield
                case Growth.WarEngine: // a thrower of stones that has thrown its last one; its foot still smoulders
                    foreach (float to in new[] { -1f, 1f })
                    {
                        Box(V(to * 0.95f, 0.22f, 0), V(0.26f, 0.34f, 4), Quaternion.Euler(to * 1.5f, 3, to * 3), BeamDark, Beam); Box(V(to * 0.82f, 1.75f, 0.62f), V(0.2f, 3.4f, 0.2f), Quaternion.Euler(-19, 0, to * 5), BeamDark, Beam); Box(V(to * 0.82f, 1.75f, -0.62f), V(0.2f, 3.4f, 0.2f), Quaternion.Euler(19, 0, to * 5), BeamDark, Beam);
                        if (!far) Prism(V(to * 1.12f, 0.5f, 1.45f), V(to * 1.27f, 0.52f, 1.45f), 0.55f, 0.55f, 9, 0, BeamDark, Rust, 0);
                    }
                    Box(V(0, 3.3f, 0), V(2.1f, 0.2f, 0.2f), Quaternion.Euler(0, 0, -5), Iron, Rust); Bow(V(0.1f, 1.2f, 2.2f), V(0, 3.4f, 0.1f), V(-0.3f, 6.7f, -2.6f), 0.19f, 0.09f, far ? 3 : 5, far ? 4 : 6, Beam, BeamDark);
                    Box(V(0.12f, 0.85f, 2.35f), V(1, 0.9f, 0.8f), Quaternion.Euler(14, 12, 6), BeamDark, Rust, 1.1f);
                    for (int i = 0; i < (far ? 3 : 7); i++) { var at = Round(i * 2.4f, 0.13f * i, 0.09f); Lump(at, V(0.17f, 0.10f, 0.14f), 5, 3, 0.2f, i % 2 == 0 ? Ember : Coal, Coal); }
                    if (!far) for (int i = 0; i < 3; i++) Line(V(-0.3f, 6.7f, -2.6f), V(-0.5f + 0.2f * i, R(3.6f, 4.8f), -2.7f - 0.1f * i), 0.02f, Cord);
                    break;
                case Growth.BannerPole: // what is left of a flag
                {
                    Quaternion lean = Quaternion.Euler(4, 0, -5); Vector3 At(float x, float y, float z = 0) => lean * V(x, y, z); var ink = ClothRed; var dark = ClothBlue;
                    Prism(At(0, -0.5f), At(0, 6.3f), 0.075f, 0.05f, 5, 0, BeamDark, Beam, 0); Prism(At(0, 6.3f), At(0, 6.45f), 0.05f, 0.09f, 5, 0.42f, Iron, Iron, 0); Prism(At(-0.95f, 5.75f), At(0.95f, 5.75f), 0.045f, 0.045f, 4, 0, Beam, Beam, 0);
                    int strips = far ? 4 : 7;
                    for (int i = 0; i < strips; i++)
                    {
                        float x0 = -0.85f + 1.7f * i / strips, x1 = -0.85f + 1.7f * (i + 0.97f) / strips, l = R(1.1f, 3.2f), z = 0.10f * Mathf.Sin(i * 1.7f); var c = Shaded(i * 2 < strips ? ink : dark, R(0.7f, 1.25f));
                        Pane(At(x0, 5.72f), At(x1, 5.72f), At(x1, 5.72f - l * 0.55f, z), At(x0, 5.72f - l * 0.55f, z), c); Sheet(At(x0, 5.72f - l * 0.55f, z), At(x1, 5.72f - l * 0.55f, z), At((x0 + x1) / 2 + R(-0.12f, 0.12f), 5.72f - l, z * 2.4f), c, Shaded(c, 0.4f));
                    }
                    for (int i = 0; i < (far ? 3 : 6); i++) { float b = R(0.13f, 0.3f); Lump(Round(i * 2.4f, 0.26f, 0), V(b, b * 0.7f, b), 5, 3, 0.2f, Mud, SlabDark); }
                    break;
                }
                case Growth.SpearField: // they stand as they were thrown
                    for (int i = 0; i < (far ? 4 : 8); i++)
                    {
                        float a = i * 2.4f, l = R(1.5f, 2.3f); Vector3 at = Round(a, 0.14f * i, -0.15f), tip = at + Round(a * 1.7f, l * R(0.1f, 0.55f), l); bool broken = i % 3 == 2; if (broken) tip = Vector3.Lerp(at, tip, 0.5f);
                        Prism(at, tip, 0.022f, 0.02f, 3, 0, BeamDark, Beam, 0); if (broken) continue;
                        var up = (tip - at).normalized; var side = Vector3.Cross(up, V(0.2f, 0, 1)).normalized * 0.05f; Sheet(tip - side, tip + side, tip + up * 0.27f, Iron, Shaded(Iron, 1.8f)); if (!far && i % 2 == 0) Sheet(tip - up * 0.08f, tip - up * 0.32f, tip - up * 0.3f + Round(a, 0.3f, -0.2f), ClothRed, Shaded(ClothRed, 0.5f));
                    }
                    break;
                case Growth.FallenArms: // shields, a helmet, half a wheel
                    for (int i = 0; i < (far ? 1 : 2); i++) { var at = V(-0.45f + i * 1.05f, 0.14f + 0.09f * i, 0.2f - 0.5f * i); var up = Quaternion.Euler(-28 + 45 * i, 20, 14) * Vector3.up; Prism(at, at + up * 0.05f, 0.44f, 0.41f, far ? 7 : 10, 0.10f, Rust, i == 0 ? ClothRed : ClothBlue, 0.2f); Lump(at + up * 0.12f, Vector3.one * 0.09f, 5, 3, 0, Iron, Iron); }
                    Turned(new[] { (0, 0.17f, Rust), (0.13f, 0.18f, Iron), (0.25f, 0.12f, Iron), (0.34f, 0.01f, Shaded(Iron, 1.4f)) }, far ? 5 : 8, _ => V(0.2f, 0, 0.75f));
                    for (int i = 0; i < (far ? 4 : 7); i++) { float a = -0.4f + i * 0.45f, b = a + 0.46f; Vector3 P(float angle, float r) => V(-0.6f + Mathf.Cos(angle) * r, 0.05f + Mathf.Sin(angle) * r * 0.95f, -0.75f + 0.12f * Mathf.Sin(angle)); Prism(P(a, 0.72f), P(b, 0.72f), 0.055f, 0.055f, 4, 0, Beam, Beam, 0.78f); if (!far && i % 2 == 0) Prism(P(a, 0.08f), P(a, 0.7f), 0.03f, 0.03f, 4, 0, BeamDark, Beam, 0); }
                    break;

                // The feast of lanterns
                case Growth.LanternTree:
                {
                    Bow(V(0, -0.4f, 0), V(0.4f, 2.5f, -0.2f), V(-0.1f, 5.3f, 0.1f), 0.40f, 0.16f, far ? 3 : 6, far ? 5 : 8, Bark, Shaded(Bark, 1.5f)); int arms = far ? 5 : 7;
                    for (int i = 0; i < arms; i++)
                    {
                        float a = i * 6.2832f / arms + 0.3f, l = R(1.7f, 2.6f), y = 5.1f + 0.35f * (i % 3); Vector3 from = V(0.05f, 3.5f + 0.24f * i, 0), mid = Round(a, l * 0.5f, y + 0.35f), tip = Round(a, l, y);
                        Bow(from, mid, tip, 0.12f, 0.035f, far ? 2 : 4, far ? 3 : 4, Bark, Shaded(Bark, 1.5f));
                        Lump(tip + V(0, 0.55f, 0), V(0.95f, 0.4f, 0.9f), far ? 5 : 6, 3, 0.25f, C(0.022f, 0.034f, 0.018f), C(0.045f, 0.062f, 0.030f));
                        if (i % 2 == 0) Lantern(tip, R(0.25f, 0.9f), R(0.17f, 0.25f), i % 3 == 0 ? PaperRed : i % 3 == 1 ? PaperGold : PaperPale, far ? 5 : 8, far); else if (!far && i % 4 == 1) Lantern(mid - V(0, 0.1f, 0), R(0.8f, 1.6f), R(0.13f, 0.19f), PaperGold, 7, false);
                    }
                    break;
                }
                case Growth.LanternPole: // red posts with cords from arm to arm
                    Prism(V(0, -0.4f, 0), V(0, 0.3f, 0), 0.21f, 0.19f, 6, 0, SlabDark, Slab, 0); Prism(V(0, 0.3f, 0), V(0, 5.3f, 0), 0.09f, 0.075f, 6, 0, Lacquer, Shaded(Lacquer, 1.3f), 0); Box(V(0, 4.9f, 0), V(2.3f, 0.10f, 0.12f), still, Lacquer, Lacquer); Box(V(0, 5.34f, 0), V(1.5f, 0.09f, 0.34f), still, BeamDark, BeamDark, 0.6f);
                    foreach (float to in new[] { -1f, 1f }) { Lantern(V(to * 1.05f, 4.88f, 0), 0.22f, 0.23f, to < 0 ? PaperRed : PaperGold, far ? 5 : 8, far); if (!far) { Line(V(to * 1.1f, 4.95f, 0), V(0, 5.3f, 0), 0.02f, Cord); } }
                    break;
                case Growth.FloatLantern: // set down on the ground
                    Lantern(V(0, 0.40f, 0), 0, 0.17f, PaperPale, far ? 5 : 7, far);
                    break;
                case Growth.FeastTable: // laid for eight
                    Box(V(0, 0.42f, 0), V(1.9f, 0.07f, 0.8f), Quaternion.Euler(1, 0, 1.5f), Lacquer, Shaded(Lacquer, 1.5f)); foreach (float x in new[] { -0.8f, 0.8f }) Box(V(x, 0.18f, 0), V(0.10f, 0.48f, 0.62f), still, BeamDark, Lacquer);
                    Turned(new[] { (0.46f, 0.055f, Shaded(PaperGold, 0.7f)), (0.55f, 0.075f, PaperGold), (0.66f, 0.04f, Shaded(PaperGold, 0.8f)) }, 6, _ => V(0.05f, 0, 0));
                    if (!far) for (int i = 0; i < 8; i++) { float x = -0.72f + 0.48f * (i / 2), z = i % 2 == 0 ? 0.25f : -0.25f; Prism(V(x, 0.455f, z), V(x, 0.52f, z), 0.045f, 0.09f, 6, 0, Dish, Dish, 0); Prism(V(x, -0.05f, z * 3), V(x, 0.12f, z * 3), 0.2f, 0.18f, 6, 0.03f, ClothRed, Shaded(ClothRed, 1.3f), 0); }
                    break;

                default: Forest(what, far); break;
            }
        }
    }
}
