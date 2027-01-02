using UnityEngine;

namespace ProtectTheKing
{
    /// Where it hurts, and what the whole body does about it while it is still on its feet.
    public enum Hurt { None, KneeL, KneeR, Gut, Face, ArmL, ArmR, Chest }

    /// The pain in the pose of one that walks upright: down on the knee that was struck, doubled over a blow in the belly, a hand before the face, the good hand around the bad arm.
    abstract partial class BeastRig
    {
        Hurt hurt;
        float hurtFor, hurtTime;

        internal void Suffer(Hurt what, float seconds) { hurt = what; hurtFor = seconds; hurtTime = 0; }
        internal void Unhurt() => hurt = Hurt.None;
        internal bool Suffering => hurt != Hurt.None;

        void Pain(ref Pose p, float dt)
        {
            hurtTime += dt;
            if (hurtTime >= hurtFor) { hurt = Hurt.None; return; }
            float k = Ease(0, hurt == Hurt.KneeL || hurt == Hurt.KneeR ? 0.2f : 0.13f, hurtTime) * (1 - Ease(hurtFor - 0.42f, hurtFor, hurtTime)), shiver = Mathf.Sin(hurtTime * 23) * Mathf.Exp(-hurtTime * 1.5f), breath = Mathf.Sin(hurtTime * 7.5f);
            switch (hurt)
            {
                case Hurt.KneeL:
                case Hurt.KneeR:
                {
                    float x = hurt == Hurt.KneeL ? -1 : 1;
                    p.hips = Vector3.Lerp(p.hips, new Vector3(-0.05f * x, 0.49f + 0.012f * breath, -0.03f), k);
                    p.hipTurn = Vector3.Lerp(p.hipTurn, new Vector3(6, 0, 0), k);
                    p.chestTurn = Vector3.Lerp(p.chestTurn, new Vector3(27 + 3 * shiver, 10 * x, -9 * x), k);
                    p.head.x -= 12 * k;
                    // The knee is on the ground and its shin lies behind it; the other foot stands before him.
                    var down = new Limb(0.1f * x, -0.4f, -0.4f, 0.1f * x, -0.5f, 1, 62, 0);
                    var stands = new Limb(-0.13f * x, -0.34f, 0.33f, -0.25f * x, 0.4f, 1, 4, 0);
                    if (x < 0) { p.legL.To(down, k); p.legR.To(stands, k); } else { p.legR.To(down, k); p.legL.To(stands, k); }
                    // The hand without a weapon goes to the wound.
                    p.armL.To(new Limb(x < 0 ? -0.14f : 0.07f, -0.44f, 0.2f, -1, -0.1f, -0.3f, 10, 46), k);
                    break;
                }
                case Hurt.Gut:
                    p.hips = Vector3.Lerp(p.hips, new Vector3(p.hips.x, 0.8f, -0.17f), k);
                    p.hipTurn = Vector3.Lerp(p.hipTurn, new Vector3(24, 0, 0), k);
                    p.chestTurn = Vector3.Lerp(p.chestTurn, new Vector3(58 + 4 * shiver + 2 * breath, 0, 0), k);
                    p.head.x += 4 * k; p.gaze *= 1 - 0.8f * k;
                    p.armL.To(new Limb(-0.03f, -0.25f, 0.06f, -1, -0.3f, 0.2f, 20, 50), k);
                    p.armR.To(new Limb(0.07f, -0.2f, 0.09f, 1, -0.3f, 0.2f, 20, 50), k);
                    break;
                case Hurt.Face:
                    p.hips.z -= 0.07f * k; p.hips.y -= 0.05f * k;
                    p.chestTurn += new Vector3(11, 7 * shiver, 6) * k;
                    p.head += new Vector3(20 + 5 * shiver, -14, 11) * k; p.gaze *= 1 - 0.85f * k;
                    p.armL.To(new Limb(-0.02f, 0.26f, 0.2f, -1, -0.6f, 0.3f, -14, 44), k);
                    break;
                case Hurt.ArmL:
                case Hurt.ArmR:
                {
                    float x = hurt == Hurt.ArmL ? -1 : 1;
                    p.hips.y -= 0.04f * k;
                    p.chestTurn += new Vector3(17 + 3 * shiver, 16 * x, 0) * k;
                    p.head.x += 7 * k; p.head.y += 24 * x * k; p.gaze *= 1 - 0.7f * k; // looks at it
                    var holds = new Limb(0.13f * x, 0.02f, 0.17f, -x, -0.5f, 0.3f, 12, 52);
                    var hangs = new Limb(0.2f * x, -0.5f, 0.07f, x, 0.1f, -0.8f, 8, 14);
                    if (x < 0) { p.armL.To(hangs, k); p.armR.To(holds, k); } else { p.armR.To(hangs, k); p.armL.To(holds, k); }
                    break;
                }
                case Hurt.Chest:
                    p.hips.z -= 0.05f * k; p.hips.y -= 0.03f * k;
                    p.chestTurn += new Vector3(24 + 4 * breath, 0, 0) * k;
                    p.head.x += 6 * k;
                    p.armL.To(new Limb(0.03f, -0.02f, 0.17f, -1, -0.5f, 0.1f, 0, 30), k);
                    break;
            }
        }
    }
}
