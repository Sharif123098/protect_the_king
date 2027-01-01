using UnityEngine;

namespace ProtectTheKing
{
    /// What closes the jungle beside the road: thickets, dry brush, young trees, and boughs that reach out over the travellers. See Undergrowth.
    /// There are many of them, so they have few corners, and very few where the fog has half swallowed them.
    sealed partial class RealmShape
    {
        static readonly Color ThickDark = C(0.021f, 0.048f, 0.018f), ThickPale = C(0.060f, 0.124f, 0.036f), GoldDark = C(0.060f, 0.052f, 0.018f), GoldPale = C(0.165f, 0.125f, 0.036f);

        void Thick(Growth what, bool far)
        {
            switch (what)
            {
                case Growth.Thicket: Leafy(far, ThickDark, ThickPale, 1); break;
                case Growth.GoldBush: Leafy(far, GoldDark, GoldPale, 0.8f); break;
                case Growth.Brush: // dry branches, fallen and grown into each other
                    for (int i = 0; i < (far ? 7 : 10); i++)
                    {
                        float a = i * 2.4f, l = R(0.8f, 1.5f), high = R(0.5f, 1.35f); Vector3 from = Round(a + 2.6f, R(0.1f, 0.6f), -0.1f), tip = Round(a, l, high), mid = Vector3.Lerp(from, tip, 0.5f) + V(R(-0.2f, 0.2f), R(0.1f, 0.35f), R(-0.2f, 0.2f));
                        var ink = Color.Lerp(DryDark, Dry, R(0, 0.8f));
                        if (far) { var side = Round(a + 1.57f, 0.05f); Sheet(from - side, from + side, tip, ink, ink); continue; }
                        Bow(from, mid, tip, 0.045f, 0.010f, 2, 3, DryDark, ink);
                        for (int k = 0; k < 2; k++) { var at = Vector3.Lerp(mid, tip, 0.2f + 0.45f * k); var side = Round(a + 1.57f, 0.018f); Sheet(at - side, at + side, at + Round(a + (k == 0 ? 0.9f : -0.9f), 0.4f, R(0.05f, 0.35f)), ink, ink); }
                    }
                    Flakes(V(0, 0.42f, 0), V(1, 0.4f, 1), far ? 7 : 20, far ? 0.34f : 0.2f, Shaded(Dry, 0.6f), Shaded(Dry, 1.1f)); // dead leaves hang in it
                    break;
                case Growth.YoungFir:
                {
                    int storeys = far ? 3 : 5, n = far ? 4 : 6;
                    Prism(V(0, -0.2f, 0), V(0, 2.6f, 0), 0.06f, 0.02f, 3, 0.4f, Bark, Bark, 0);
                    for (int k = 0; k < storeys; k++)
                    {
                        float t = k / (float)storeys, y = 0.3f + t * 2.6f, r = 1.05f * (1 - t * 0.82f);
                        for (int i = 0; i < n; i++)
                        {
                            float a = (i + k * 0.43f) * 6.2832f / n + R(-0.2f, 0.2f), half = 3.1416f / n, l = r * R(0.75f, 1.2f); Vector3 top = V(0, y + 0.75f, 0), tip = Round(a, l, y - 0.2f * l), one = Round(a - half, l * 0.55f, y + 0.08f), two = Round(a + half, l * 0.55f, y + 0.08f);
                            var ink = Color.Lerp(FirDark, FirPale, R(0.1f, 0.9f));
                            Face(top, one, tip, Round(a - 0.2f, 1, 0.8f), FirDark, ink, FirPale); Face(top, tip, two, Round(a + 0.2f, 1, 0.8f), FirDark, FirPale, ink);
                        }
                    }
                    break;
                }
                case Growth.Hazel: // many thin stems out of one foot, higher than a rider
                    for (int i = 0; i < (far ? 5 : 6); i++)
                    {
                        float a = i * 2.4f, l = R(0.7f, 1.7f), high = R(3.3f, 5.2f); Vector3 from = Round(a, 0.12f, -0.15f), mid = Round(a, l * 0.3f, high * 0.55f), tip = Round(a + 0.3f, l, high);
                        if (far) { var side = Round(a + 1.57f, 0.07f); Sheet(from - side, from + side, tip, Bark, Shaded(Bark, 1.4f)); } else Bow(from, mid, tip, 0.055f, 0.015f, 2, 3, Bark, Shaded(Bark, 1.5f));
                        for (int k = 0; k < (far ? 2 : 5); k++) { float t = far ? 0.55f + 0.4f * k : 0.35f + 0.16f * k; Flakes(Vector3.Lerp(Vector3.Lerp(from, mid, t), Vector3.Lerp(mid, tip, t), t), V(0.34f, 0.26f, 0.34f), far ? 2 : 2, far ? 0.55f : 0.33f, ThickDark, ThickPale); }
                    }
                    break;
                case Growth.Drape: // a bough of the tree it stands in: it reaches forwards, and its leaves and moss hang down
                {
                    Vector3 from = V(0, 5.1f, 0), mid = V(0.25f, 6.7f, 1.9f), tip = V(-0.2f, 6.2f, 4.3f);
                    Bow(from, mid, tip, 0.15f, 0.03f, far ? 2 : 4, far ? 3 : 4, Shaded(OldMoss, 0.7f), Bark);
                    Vector3 On(float t) => Vector3.Lerp(Vector3.Lerp(from, mid, t), Vector3.Lerp(mid, tip, t), t);
                    for (int k = -1; k <= 1 && !far; k += 2) Bow(On(0.5f), On(0.62f) + V(k * 0.8f, 0.3f, 0.3f), On(0.75f) + V(k * 1.5f, 0, 0.3f), 0.06f, 0.015f, 2, 3, Bark, Bark);
                    for (int i = 0; i < (far ? 7 : 16); i++)
                    {
                        float t = 0.2f + 0.8f * i / (far ? 6f : 15f), b = R(0, 6); var at = On(t) + V(far ? 0 : R(-1.2f, 1.2f) * t, 0, R(-0.2f, 0.2f)); var side = Round(b, far ? 0.16f : R(0.05f, 0.11f));
                        Sheet(at - side, at + side, at - V(R(-0.1f, 0.1f), R(0.5f, 1.45f), R(-0.1f, 0.1f)), OldMoss, OldMossDark);
                    }
                    Flakes(On(0.65f), V(1.3f, 0.3f, 1.5f), far ? 6 : 18, far ? 0.5f : 0.3f, ThickDark, ThickPale);
                    break;
                }
            }
        }

        /// A bush to the breast, ragged at its edge.
        void Leafy(bool far, Color dark, Color pale, float full)
        {
            for (int i = 0; i < (far ? 2 : 4); i++)
            {
                float a = i * 2.4f + 0.5f, big = i == 0 ? 0.85f : R(0.5f, 0.75f); Vector3 at = Round(a, i == 0 ? 0.1f : far ? 0.7f : 0.75f, big * 0.85f), size = V(big * 1.05f, big * R(0.85f, 1.1f), big);
                Lump(at, size * ((far ? 0.72f : 0.62f) * full), far ? 4 : 5, 3, 0.28f, Shaded(dark, 0.5f), Shaded(dark, 0.8f));
                Flakes(at + V(0, 0.1f, 0), size, far ? 6 : 20, far ? 0.42f : 0.19f, dark, pale);
            }
            for (int i = 0; i < (far ? 2 : 5); i++) { float a = i * 2.4f; Vector3 foot = Round(a, 0.3f), side = Round(a + 1.57f, 0.03f), tip = Round(a + 0.2f, R(0.6f, 1.2f), R(1.6f, 2.15f)); Sheet(foot - side, foot + side, tip, Bark, pale); }
        }
    }
}
