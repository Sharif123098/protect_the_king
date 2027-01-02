using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// Heads for others than the king's people: the same modelled face, lent to a robber, with what his life has left on it.
    sealed partial class FigureBody
    {
        /// What a hard life leaves on a face. hair: how low it falls in the neck, or 9 for none; beard as in Beard, 2 for none.
        internal struct Life { public float hair, full; public int beard; public bool scar, patch; public Ink mask; }

        readonly bool lent; // only the head is drawn, onto another body

        FigureBody(Shape on) { s = on; lent = true; }

        /// at: where its chin is. bones: what moves it, the jaw too.
        internal static void Mug(Shape s, Looks face, Ink hair, in Life life, Vector3 at, Func<Vector3, (int, int, float)> bones)
        {
            var b = new FigureBody(s);
            s.Bones = bones;
            s.At(at);
            b.Visage(face);
            if (life.mask != Ink.White) b.Veil(life.mask); else b.Beard(hair, life.beard);
            if (life.hair < 9) b.Mop(hair, life.hair, 0.2f, life.full, 0.18f + 0.006f * face.Hook, face.Nose > 1 ? 24 : -28);
            if (life.scar) b.Scar(face);
            if (life.patch) b.Patch(face);
            s.AtFeet();
        }

        /// An old cut from the brow over the cheek to the jaw: raised, and redder than the skin.
        void Scar(Looks f)
        {
            s.Made = Stuff.Skin;
            s.Tinge = new Color(0.86f, 0.5f, 0.46f);
            const int parts = 6;
            Vector3 P(int i) { float t = i / (float)parts; return Clay(f, Mathf.Lerp(33, 24, t) + 3 * Mathf.Sin(t * 7), Mathf.Lerp(0.15f, 0.036f, t)).Item1; }
            for (int i = 0; i < parts; i++) if (i != 1) s.Rod(P(i), P(i + 1), 0.0022f, 0.0022f, f.Skin, 5, -0.04f); // the eye itself was spared
            if (s.Fine) for (int i = 2; i < parts; i++) { Vector3 on = Vector3.Lerp(P(i), P(i + 1), 0.5f); s.Rod(on - V(0.006f, 0.001f, 0), on + V(0.006f, 0.002f, 0), 0.0012f, 0.0012f, f.Skin, 4, -0.08f); }
            s.Tinge = Color.white;
            s.Made = null;
        }

        /// A piece of leather over the left eye, on a cord around the head.
        void Patch(Looks f)
        {
            s.Ball(V(-0.0315f, 0.119f, 0.085f), V(0.0205f, 0.019f, 0.009f), Ink.Boot, -90, 9, 5, -0.1f, Quaternion.Euler(0, -14, 0));
            const int parts = 14;
            Vector3 P(int i) { float a = i * 360f / parts - 20; var (p, _, _) = Clay(f, a > 180 ? a - 360 : a, 0.133f + 0.022f * Mathf.Sin(a * Mathf.Deg2Rad)); return p + V(p.x, 0, p.z).normalized * 0.011f; }
            for (int i = 0; i < parts; i++) s.Rod(P(i), P(i + 1), 0.0032f, 0.0032f, Ink.Boot, 4, -0.1f);
        }

        /// A cloth over nose and mouth. It lies on the bridge of the nose, hangs free below the chin and is knotted behind.
        void Veil(Ink cloth)
        {
            float[] around = s.Fine ? Steps(-180, 180, 30) : Steps(-180, 180, 12), ups = s.Fine ? new[] { -0.062f, -0.045f, -0.025f, -0.008f, 0.012f, 0.032f, 0.052f, 0.07f, 0.084f, 0.096f, 0.101f } : new[] { -0.062f, -0.02f, 0.03f, 0.08f, 0.101f };
            var way = V(0, 0.05f, -0.01f);
            s.Skin(cloth, around, ups, (a, y) =>
            {
                float side = Mathf.Abs(a) / 180, high = y + 0.012f * side * Mathf.InverseLerp(0, 0.1f, y), down = Mathf.Max(0, 0.012f - y);
                var (p, _, _) = Clay(looks, a, Mathf.Clamp(high, 0.012f, 0.2f));
                Vector3 off = V(p.x, 0, p.z).normalized;
                // The cloth does not follow every dent: between nose and cheek it is stretched.
                float fold = Mathf.Sin(a * 0.11f + y * 60) * 0.5f + Mathf.Sin(a * 0.23f - y * 90) * 0.5f, lies = 0.0058f + 0.005f * Bump(Mathf.Abs(a) - 17, y - 0.07f, 9, 0.03f);
                p += off * (lies + 0.0022f * fold * Part(0.09f, 0.02f, y) + 0.12f * down) + V(0, high - Mathf.Clamp(high, 0.012f, 0.2f), 0);
                if (down > 0) { p.x *= 1 - 2.2f * down * (1 - side); p.y -= 0.35f * down * Mathf.Max(0, 1 - side * 3); }
                return (p, 0.07f * fold - (y > 0.099f ? 0.16f : 0), Color.white);
            }, p => p - way);
            s.Ball(V(0, 0.062f, -0.108f), V(0.02f, 0.016f, 0.015f), cloth, -90, 7, 4);
            for (int side = -1; side <= 1; side += 2) s.Rod(V(side * 0.006f, 0.058f, -0.114f), V(side * 0.03f, -0.03f, -0.135f), 0.013f, 0.004f, cloth, 4, -0.06f);
        }
    }
}
