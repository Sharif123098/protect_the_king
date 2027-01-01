using UnityEngine;

namespace ProtectTheKing
{
    /// The trees and the undergrowth of the woods between the realms, see Woods. Most of them have fewer corners than the trees of the old forest, and nothing on them shines.
    sealed partial class RealmShape
    {
        static readonly Color FirDark = C(0.016f, 0.036f, 0.026f), FirPale = C(0.040f, 0.078f, 0.050f), BirchBark = C(0.33f, 0.32f, 0.285f), BirchLeaf = C(0.21f, 0.165f, 0.045f), BirchLeafDark = C(0.10f, 0.095f, 0.030f),
            Fresh = C(0.040f, 0.115f, 0.026f), FreshDark = C(0.018f, 0.050f, 0.014f), Dry = C(0.150f, 0.125f, 0.098f), DryDark = C(0.060f, 0.049f, 0.040f), OldMoss = C(0.050f, 0.088f, 0.022f), OldMossDark = C(0.020f, 0.036f, 0.012f),
            Thorn = C(0.070f, 0.036f, 0.036f), ThornTip = C(0.165f, 0.100f, 0.085f), WillowLeaf = C(0.088f, 0.115f, 0.042f), WillowDark = C(0.036f, 0.050f, 0.020f), Straw = C(0.150f, 0.135f, 0.062f);

        /// Those that stand where bushes were.
        internal static bool Low(Growth what) => what == Growth.Fern || what == Growth.MossRock || what == Growth.Thorns || what == Growth.Sedge;
        /// How much room they take, before they are made.
        internal static Bounds Measure(Growth what) => Low(what) ? new Bounds(V(0, 0.6f, 0), V(2.6f, 1.6f, 2.6f)) : new Bounds(V(0, 4.8f, 0), V(5.5f, 10.5f, 5.5f));

        /// A trunk through some points, thinner towards its top.
        void Trunk(float high, float thick, float bow, int parts, int sides, Color low, Color top)
        {
            var way = new Vector3[parts + 1]; var width = new float[parts + 1]; float a = R(0, 6);
            for (int i = 0; i <= parts; i++) { float t = i / (float)parts; way[i] = V(0, -0.4f + (high + 0.4f) * t, 0) + Round(a + t * 1.7f, bow * Mathf.Sin(t * 3.1f)); width[i] = thick * (i == 0 ? 1.45f : Mathf.Lerp(1, 0.16f, t)); }
            Tube(way, width, sides, t => Color.Lerp(low, top, t));
        }

        /// A long leaf that hangs or stands, seen from both sides, folded once.
        void Blade(Vector3 foot, Vector3 mid, Vector3 tip, Vector3 side, Color low, Color high)
        {
            Sheet(foot - side * 0.35f, foot + side * 0.35f, mid + side, low, low); Sheet(foot - side * 0.35f, mid + side, mid - side, low, high); Sheet(mid - side, mid + side, tip, high, high);
        }

        void Forest(Growth what, bool far)
        {
            switch (what)
            {
                case Growth.Fir: // its branches hang, one storey above the other
                {
                    Trunk(9.8f, 0.30f, 0.05f, far ? 2 : 4, far ? 4 : 6, Bark, Bark);
                    int storeys = far ? 5 : 8, n = far ? 5 : 8;
                    for (int k = 0; k < storeys; k++)
                    {
                        float t = k / (float)storeys, y = 2.3f + t * 7.2f, r = 2.1f * Mathf.Pow(1 - t * 0.86f, 0.85f), rise = 1.5f * (1 - t * 0.45f) * (far ? 1.35f : 1);
                        for (int i = 0; i < n; i++)
                        {
                            float a = (i + k * 0.41f) * Mathf.PI * 2 / n + R(-0.15f, 0.15f), half = Mathf.PI / n * R(0.85f, 1.15f), l = r * R(0.72f, 1.16f);
                            Vector3 top = V(0, y + rise, 0), tip = Round(a, l, y - 0.34f * l), one = Round(a - half, l * 0.6f, y + 0.12f), two = Round(a + half, l * 0.6f, y + 0.12f);
                            var ink = Color.Lerp(FirDark, FirPale, R(0, 0.75f));
                            Face(top, one, tip, Round(a - 0.2f, 1, 0.8f), FirDark, ink, Shaded(FirPale, R(0.8f, 1.2f))); Face(top, tip, two, Round(a + 0.2f, 1, 0.8f), FirDark, Shaded(FirPale, 0.9f), ink);
                            if (!far) Face(V(0, y + 0.45f, 0), one, two, Vector3.down, FirDark, FirDark, FirDark);
                        }
                    }
                    break;
                }
                case Growth.Birch: // white, slim, and thin of leaf
                {
                    Trunk(8.8f, 0.165f, 0.22f, far ? 3 : 6, far ? 4 : 7, BirchBark, Shaded(BirchBark, 0.62f));
                    Turned(new[] { (-0.35f, 0.30f, Bark), (0.25f, 0.205f, Shaded(Bark, 1.5f)), (0.75f, 0.17f, Shaded(BirchBark, 0.55f)) }, far ? 4 : 7, _ => Vector3.zero, 0.08f); // black and cracked at its foot
                    if (!far) for (int i = 0; i < 9; i++) { float y = 1 + i * 0.52f, a = i * 2.4f, r = 0.168f - y * 0.010f; Vector3 at = Round(a, r, y), side = Round(a + 1.57f, R(0.05f, 0.11f)); Face(at - side, at + side, at + Round(a, 0.012f, R(0.035f, 0.09f)), Round(a, 1), Coal, Coal, Coal); }
                    for (int i = 0; i < (far ? 4 : 6); i++)
                    {
                        float a = i * 2.4f + 0.6f, y = 3.9f + i * (far ? 1.05f : 0.72f), l = 1.75f - i * 0.17f; Vector3 from = V(0, y, 0), tip = Round(a, l, y + 1.0f);
                        Bow(from, Round(a, l * 0.6f, y + 0.75f), tip, 0.045f, 0.012f, far ? 1 : 3, 3, Shaded(BirchBark, 0.6f), Bark);
                        // Thin twigs hang from them with small leaves.
                        for (int k = 0; k < (far ? 4 : 9); k++) { var at = Vector3.Lerp(from, tip, R(0.35f, 1.1f)) + V(R(-0.35f, 0.35f), R(-0.7f, 0.45f), R(-0.35f, 0.35f)); float b = R(0, 6), big = far ? 0.46f : R(0.18f, 0.32f); Vector3 side = Round(b, big * 0.6f); var ink = Color.Lerp(BirchLeafDark, BirchLeaf, R(0, 1)); Sheet(at - side, at + side, at - V(R(-0.12f, 0.12f), big * 1.7f, 0), Shaded(ink, 0.75f), ink); }
                    }
                    break;
                }
                case Growth.Fern:
                    for (int i = 0; i < (far ? 5 : 8); i++)
                    {
                        float a = i * 6.2832f / (far ? 5 : 8) + R(-0.25f, 0.25f), l = R(0.75f, 1.15f), y = R(0.55f, 0.95f);
                        Vector3 foot = Round(a, 0.06f, -0.04f), top = Round(a, l * 0.52f, y), tip = Round(a, l, y * R(0.45f, 0.8f)), side = Round(a + 1.57f, 0.17f * l);
                        if (far) { Blade(foot, top, tip, side * 1.05f, FreshDark, Fresh); continue; }
                        // The leaflets left and right of the rib, shorter towards its tip.
                        for (int k = 0; k < 5; k++)
                        {
                            float t = 0.22f + k * 0.165f; Vector3 At(float s) => Vector3.Lerp(Vector3.Lerp(foot, top, s), Vector3.Lerp(top, tip, s), s);
                            Vector3 at = At(t), next = At(t + 0.17f); float w = 1.5f * Mathf.Sin(Mathf.Lerp(0.75f, 2.95f, k / 4f)) + 0.25f; var ink = Color.Lerp(FreshDark, Fresh, 0.25f + 0.17f * k);
                            Sheet(at, next, Vector3.Lerp(at, next, 0.9f) + side * w - V(0, 0.05f, 0), ink, Shaded(ink, 1.35f)); Sheet(at, next, Vector3.Lerp(at, next, 0.9f) - side * w - V(0, 0.05f, 0), ink, Shaded(ink, 1.1f));
                        }
                    }
                    break;
                case Growth.BareTree: Bare(7.6f, 0.34f, far ? 4 : 8, far ? 4 : 6, DryDark, Dry); break;
                case Growth.MossOak: // thick, crooked, and moss hangs from its arms
                {
                    int sides = far ? 5 : 8;
                    Bow(V(0, -0.4f, 0), V(0.55f, 3, -0.35f), V(-0.35f, 6.4f, 0.3f), 0.56f, 0.26f, far ? 3 : 6, sides, OldMossDark, Shaded(OldMoss, 0.7f));
                    if (!far) for (int i = 0; i < 5; i++) { float a = i * 1.26f + 0.3f; Bow(V(0, 0.75f, 0), Round(a, 0.75f, 0.35f), Round(a + 0.25f, 1.45f, -0.2f), 0.27f, 0.07f, 3, 5, Shaded(OldMoss, 0.8f), OldMossDark); }
                    for (int i = 0; i < (far ? 4 : 5); i++)
                    {
                        float a = i * 2.4f + 0.8f, y = 4.1f + i * 0.55f, l = 2.35f - i * 0.17f; Vector3 from = V(0.15f, y, 0), mid = Round(a, l * 0.55f, y + 0.9f), tip = Round(a, l, y + 1.15f);
                        Bow(from, mid, tip, 0.20f, 0.06f, far ? 1 : 4, far ? 3 : 5, Shaded(OldMoss, 0.8f), OldMossDark);
                        var size = V(1.15f, 0.55f, 1.05f); Lump(tip + V(0, 0.25f, 0), size, far ? 5 : 6, 3, 0.25f, OldMossDark, Shaded(OldMoss, 0.85f)); if (!far) Flakes(tip + V(0, 0.25f, 0), size, 12, 0.27f, OldMossDark, OldMoss);
                        for (int k = 0; k < (far ? 2 : 5); k++) { var at = Vector3.Lerp(from, tip, 0.3f + 0.17f * k) + V(0, 0.45f * Mathf.Sin(k * 0.8f), 0); float b = R(0, 6), hang = R(0.9f, 2.3f); Vector3 side = Round(b, far ? 0.17f : R(0.06f, 0.13f)); Sheet(at - side, at + side, at - V(R(-0.12f, 0.12f), hang, R(-0.12f, 0.12f)), Shaded(OldMoss, 1.1f), Shaded(OldMossDark, 1.3f)); }
                    }
                    break;
                }
                case Growth.MossRock:
                    for (int i = 0; i < (far ? 1 : 3); i++) { var at = Round(i * 2.2f, i == 0 ? 0 : 0.62f, i == 0 ? 0.05f : -0.02f); float b = i == 0 ? 0.62f : R(0.22f, 0.36f); Lump(at, V(b * 1.2f, b * 0.72f, b), far ? 5 : 7, i == 0 ? 4 : 3, 0.15f, SlabDark, OldMoss); }
                    break;
                case Growth.Thorns: // arches that take hold of everybody
                    for (int i = 0; i < (far ? 4 : 6); i++)
                    {
                        float a = i * 2.4f, l = R(0.9f, 1.5f), high = R(0.9f, 2.1f); Vector3 from = Round(a, 0.15f, -0.1f), mid = Round(a + 0.4f, l * 0.5f, high * 1.5f), to = Round(a + 0.8f, l, R(-0.1f, 0.4f)); int parts = far ? 2 : 4;
                        Bow(from, mid, to, 0.05f, 0.016f, parts, 3, Thorn, Shaded(Thorn, 1.5f));
                        for (int k = 1; k < (far ? 3 : 7); k++) { float t = k / (far ? 3f : 7f); Vector3 at = Vector3.Lerp(Vector3.Lerp(from, mid, t), Vector3.Lerp(mid, to, t), t), along = Vector3.Lerp(mid - from, to - mid, t).normalized * 0.035f, out3 = Round(a + k * 2.1f, far ? 0.19f : 0.13f, 0.08f); Sheet(at - along, at + along, at + out3, ThornTip, Shaded(ThornTip, 1.5f)); }
                    }
                    if (!far) for (int i = 0; i < 9; i++) { float a = i * 2.4f; var at = Round(a, 0.09f * i, 0.18f + 0.09f * (i % 4)); Sheet(at, at + Round(a + 1, 0.17f, 0.05f), at + Round(a, 0.2f, -0.05f), Shaded(Thorn, 0.7f), Thorn); }
                    break;
                case Growth.Willow: // its curtains hang to the ground
                {
                    Bow(V(0, -0.4f, 0), V(-0.45f, 2.4f, 0.3f), V(0.3f, 5.2f, 0), 0.44f, 0.24f, far ? 3 : 5, far ? 5 : 7, WillowDark, Bark);
                    int arms = far ? 6 : 8;
                    for (int i = 0; i < arms; i++)
                    {
                        float a = i * 6.2832f / arms + R(-0.2f, 0.2f), l = R(1.7f, 2.7f), y = R(5.7f, 6.9f); Vector3 from = V(0.25f, 4.6f + 0.1f * i, 0), mid = Round(a, l * 0.45f, y + 0.8f), tip = Round(a, l, y - 0.3f);
                        Bow(from, mid, tip, 0.13f, 0.03f, far ? 2 : 4, 3, Bark, WillowDark);
                        for (int k = 0; k < (far ? 4 : 7); k++)
                        {
                            float t = 0.3f + 0.78f * k / (far ? 4 : 7); Vector3 at = Vector3.Lerp(Vector3.Lerp(from, mid, t), Vector3.Lerp(mid, tip, t), t) + V(R(-0.25f, 0.25f), 0.05f, R(-0.25f, 0.25f)); float hang = R(1.6f, 3.6f), b = R(0, 6);
                            var side = Round(b, far ? 0.23f : R(0.08f, 0.16f)); var ink = Color.Lerp(WillowDark, WillowLeaf, R(0.2f, 1));
                            if (far) Sheet(at - side, at + side, at - V(0, hang, 0), Shaded(ink, 0.8f), ink); else Blade(at, at + Round(a, 0.12f, -hang * 0.5f), at + Round(a, 0.05f, -hang), side, Shaded(ink, 0.7f), ink);
                        }
                    }
                    break;
                }
                case Growth.Sedge: // reeds and long wet grass
                    for (int i = 0; i < (far ? 7 : 14); i++) { float a = i * 2.4f, l = R(0.6f, 1.55f); Vector3 at = Round(a, 0.05f * i, -0.05f), tip = at + Round(a + R(-0.5f, 0.5f), R(0.1f, 0.42f), l), side = Round(a + 1.57f, far ? 0.045f : 0.024f); var ink = Color.Lerp(WillowDark, Straw, R(0, 1)); Sheet(at - side, at + side, tip, ink, Shaded(ink, 1.5f)); if (i % 4 == 0 && !far) Prism(Vector3.Lerp(at, tip, 0.82f), tip, 0.032f, 0.030f, 5, 0.06f, Shaded(Bark, 1.5f), Shaded(Bark, 2), 0); }
                    break;
                default: Thick(what, far); break;
            }
        }
    }
}
