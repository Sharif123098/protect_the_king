using UnityEngine;

namespace ProtectTheKing
{
    /// What changes in a man's walk on the way: long and short steps, how much his arms swing, how he carries his weapon, trudging uphill, careful steps downhill and on bad ground.
    sealed partial class FigureMotion
    {
        float strideNow = 1, strideTo = 1, armsNow = 1, armsTo = 1, gaitAt; // drift all the time
        float trudge, careful, rough, roughAt; // 0 to 1
        int road = -1; // the point of the path he is at
        int hold, holdBefore; // how he carries his weapon now, and did before. 0: as usual
        float holdAt = -1, shifted = 1; // shifted: how far he has changed over

        bool Armed => torch || scout || outer || banner || archer || gunner || axeman || shielded;
        /// Of the length of his steps. The feet stay where they stand; only the next step is longer or shorter.
        float StrideShare => strideNow * (1 - 0.13f * careful - 0.07f * trudge);

        void Gait(float dt)
        {
            if (clock > gaitAt)
            {
                gaitAt = clock + Next(5, 17);
                strideTo = Next(0.92f, 1.08f);
                armsTo = Next(0.5f, 1.35f);
            }
            strideNow = Mathf.MoveTowards(strideNow, strideTo, dt * 0.05f);
            armsNow = Mathf.MoveTowards(armsNow, armsTo, dt * 0.2f);
            if (sits) { trudge = careful = 0; return; }
            if (clock > roughAt && Armed)
            {
                roughAt = clock + Next(1.2f, 2);
                var path = RoyalPath.Instance;
                if (path != null && path.Count > 2)
                {
                    if (road >= path.Count || road >= 0 && (path[road] - last).sqrMagnitude > 1600) road = -1;
                    road = path.Nearest(last, road);
                    rough = Mathf.InverseLerp(0.95f, 0.76f, path.Going(road)) * 0.8f + Mathf.InverseLerp(5, 11, Level(path[road] - last).magnitude) * 0.4f; // off the road one watches his feet as well
                }
            }
            trudge = Mathf.Lerp(trudge, moving * Ease(0.06f, 0.28f, grade), Follow(2, dt));
            careful = Mathf.Lerp(careful, Mathf.Clamp01(moving * (1 - jog) * Mathf.Max(Ease(0.06f, 0.28f, -grade), rough)), Follow(2, dt));
            if (holdAt < 0) holdAt = clock + Next(2, 40);
            if (clock > holdAt && shifted >= 1 && act == None && Armed)
            {
                holdAt = clock + Next(22, 85);
                holdBefore = hold;
                hold = Next() < 0.45f ? 0 : Next() < 0.5f ? 1 : 2;
                shifted = hold == holdBefore ? 1 : 0;
            }
            shifted = Mathf.Min(1, shifted + dt / 1.1f);
        }

        /// Lays his own way of carrying over the usual one, while he walks and nothing threatens. W: how wary he is.
        void Carry(ref Pose p, ref Arm right, ref Arm left, float W)
        {
            // Bent uphill he sways with every step; careful he sinks into his knees and holds his arms away from himself.
            p.spine.x += 5 * trudge - 2 * careful;
            p.spine.z += 2.4f * trudge * Mathf.Sin(phase * Mathf.PI * 2);
            p.drop += 0.022f * careful;
            float on = moving * (1 - W) * (1 - jog) * (1 - crouch);
            if (!outer && !gunner && !axeman) right.hand.x += 0.035f * careful * on;
            if (!torch && !banner && !gunner && !axeman) left.hand.x -= 0.035f * careful * on;
            if (on < 0.01f || !Armed) return;
            float over = Ease(0, 1, shifted);
            if (over < 1) Hold(holdBefore, on * (1 - over), ref p, ref right, ref left);
            Hold(hold, on * over, ref p, ref right, ref left);
        }

        void Hold(int how, float k, ref Pose p, ref Arm right, ref Arm left)
        {
            if (how == 0 || k <= 0) return;
            bool first = how == 1;
            float wave = Mathf.Cos(phase * Mathf.PI * 2 - 0.38f) * moving;
            if (outer) right.To(first ? new Arm(0.2f, -0.05f + 0.012f * wave, 0.24f, 0.9f, -0.8f, -0.2f, 0.12f, 0.62f, -0.76f) : new Arm(0.28f, -0.36f, 0.09f + wave * 0.1f, 0.5f, 0, -1, 0, 0.16f, 1), k); // over the shoulder; low at his side
            else if (gunner)
            {
                right.To(first ? new Arm(0.17f, -0.19f + 0.01f * wave, 0.25f, 0.9f, -0.6f, -0.3f, 0.12f, 0.82f, -0.55f) : new Arm(0.28f, -0.37f, 0.08f + wave * 0.09f, 0.4f, 0, -1, 0, 0.18f, 1), k); // on the shoulder; in one hand
                p.loose = Mathf.Lerp(p.loose, 1, k);
            }
            else if (axeman)
            {
                if (first) p.loose = Mathf.Lerp(p.loose, 1, k); // one hand is enough
                else right.To(new Arm(0.16f, -0.2f + 0.01f * wave, 0.28f, 0.9f, -0.6f, -0.3f, 0.55f, 0.75f, 0.2f), k); // both hands before him
            }
            else if (archer) left.To(first ? new Arm(-0.18f, -0.14f, 0.31f, -0.9f, -0.6f, -0.2f, 0.5f, 0.8f, 0.12f) : new Arm(-0.3f, -0.36f, 0.06f - wave * 0.12f, -0.6f, 0, -1, -0.05f, 0.15f, 1), k);
            else if (torch) left.To(first ? new Arm(-0.24f, 0.33f + 0.012f * wave, 0.24f, -0.8f, -1, -0.1f, -0.06f, 1, 0.12f) : new Arm(-0.36f, 0.14f + 0.012f * wave, 0.27f - wave * 0.03f, -0.9f, -0.9f, -0.2f, -0.22f, 0.95f, 0.3f), k); // high over his head; out to the side
            else if (scout) left.To(first ? new Arm(-0.26f, 0.13f, 0.33f, -0.8f, -1, 0, -0.1f, 0.75f, 0.7f) : new Arm(-0.29f, -0.14f, 0.24f - wave * 0.06f, -0.8f, -0.9f, -0.4f, -0.12f, 0.6f, 0.85f), k);
            else if (banner) left.To(first ? new Arm(-0.21f, -0.12f, 0.24f, -0.8f, -0.8f, -0.3f, 0.05f, 1, -0.16f) : new Arm(-0.24f, -0.02f, 0.3f, -0.8f, -0.8f, -0.2f, 0.02f, 1, 0.14f), k);
            else if (shielded && first) { left.To(new Arm(-0.2f, -0.16f - 0.01f * wave, 0.24f, -0.9f, -0.5f, -0.4f), k); p.shield = Mathf.Lerp(p.shield, 0.55f, k); } // the shield half before him
        }
    }
}
