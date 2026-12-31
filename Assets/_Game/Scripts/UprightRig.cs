using UnityEngine;

namespace ProtectTheKing
{
    /// What the walking dead and the men of the forest share: the measures of a man, and how such a body falls and gets up again.
    abstract class UprightRig : BeastRig
    {
        protected float fell = 1, thrown; // the side it lies on; how far a blow has lifted it
        protected bool onBack, kneels, trips;

        protected UprightRig(int hairOn, Vector3 hair) : base(new Measures
        {
            hips = 1.07f, low = 0.13f, high = 0.2f, upper = 0.29f, fore = 0.27f, palm = 0.085f, thigh = 0.42f, shin = 0.41f, sole = 0.15f,
            shoulder = new Vector3(0.158f, 0.18f, 0), leg = new Vector3(0.085f, -0.02f, 0),
            neck = new Vector3(0, 0.235f, 0), nape = new Vector3(0, 0.045f, 0.012f), head = new Vector3(0, 0.045f, 0.012f), jaw = new Vector3(0, 0.022f, 0.008f),
            hair = hair, hairOn = hairOn
        }) { }

        public override Bounds Reach => new Bounds(new Vector3(0, 0.9f, 0.1f), new Vector3(2.8f, 2.8f, 3.2f));
        protected override float Span => 0.56f;

        protected static void Arm(ref Pose p, int which, in Limb limb, float k) { if (which < 0) p.armL.To(limb, k); else p.armR.To(limb, k); }

        /// Away from the blow; one whose legs give way, or who is only spent, sinks onto its knees.
        protected void Topples(CreatureMove move)
        {
            fell = side;
            onBack = Next() < Mathf.Clamp(0.5f - reel.way.z * 0.75f, 0.06f, 0.94f);
            kneels = reel.force < 1.3f && Next() < (reel.part >= BodyPart.LegL ? 0.55f : move == CreatureMove.Down ? 0.15f : 0.28f);
            trips = move == CreatureMove.Die && reel.part >= BodyPart.LegL && Next() < 0.7f;
            thrown = onBack && !kneels ? Mathf.Clamp01(reel.force - 0.9f) : 0;
        }

        /// Where its hands go, as seen from the chest.
        protected Vector3 Mark(float across, float far, float highest)
        {
            Vector3 d = target - chest;
            d.y = Mathf.Clamp(d.y, -0.5f, highest);
            d.x = Mathf.Clamp(d.x, -0.4f, 0.4f);
            d.z = Mathf.Max(d.z, 0.35f);
            d = d.normalized * far;
            d.x += across;
            return d;
        }

        /// Falls, from standing (0) to lying (1): on its knees and its face, or straight onto its back. Backwards it is how it gets up again.
        protected void Fall(ref Pose p, float f)
        {
            float x = fell;
            float reel = Bump(0, 0.14f, 0.2f, 0.38f, f), knees = Ease(0.14f, 0.42f, f), lies = Ease(0.42f, 0.74f, f), jolt = Bump(0.7f, 0.75f, 0.75f, 0.86f, f), gone = Ease(0.36f, 0.68f, f);
            p.gaze *= 1 - knees;
            p.jaw = Mathf.Lerp(p.jaw, 30, Ease(0, 0.2f, f));
            if (kneels)
            {
                float sag = Ease(0.4f, 0.9f, f), rock = Bump(0.36f, 0.46f, 0.5f, 0.7f, f);
                p.hips = Vector3.Lerp(p.hips + V(-0.05f * x, 0, -0.05f) * reel, V(-0.03f * x, 0.42f - 0.08f * sag, -0.14f - 0.05f * sag), knees);
                p.hipTurn = Vector3.Lerp(p.hipTurn, V(9, 0, -4 * x), knees);
                p.chestTurn = Vector3.Lerp(p.chestTurn + V(-20, 22 * x, 8 * x) * reel, V(24 + 40 * sag - 9 * rock, 6 * x, 13 * x), knees);
                p.head = Vector3.Lerp(p.head + V(-20, 0, 18 * x) * reel, V(38 + 6 * sag, 0, 22 * x), knees); p.loose = 0.6f * knees;
                p.legL.To(new Limb(-0.14f, -0.36f, -0.3f, -0.3f, -0.4f, 1, 50, 0), knees); p.legR.To(new Limb(0.14f, -0.36f, -0.3f, 0.3f, -0.4f, 1, 50, 0), knees);
                for (int i = 0; i < 2; i++) Arm(ref p, i == 0 ? -1 : 1, new Limb(Side(i) * 0.2f, -0.46f, 0.16f + 0.1f * sag, Side(i), 0, -0.7f, 0, 26), Ease(0.05f, 0.3f, f));
                return;
            }
            if (onBack)
            {
                p.hips.y += 0.24f * thrown * Bump(0.02f, 0.14f, 0.2f, 0.42f, f);
                p.hips = Vector3.Lerp(p.hips + V(0, 0, -0.08f) * reel, V(0.03f * x, 0.62f, -0.44f), knees);
                p.hips = Vector3.Lerp(p.hips, V(0.04f * x, 0.115f + 0.02f * jolt, -0.38f), lies);
                p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(-46, 8 * x, 5 * x), knees), V(-86, 4 * x, 0), lies);
                p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn + V(-20, 20 * x, 0) * reel, V(-38, 16 * x, 9 * x), knees), V(-87 + 7 * jolt, -8 * x, 0), lies);
                p.head = Vector3.Lerp(p.head, V(8 - 14 * jolt, 38 * x, 10 * x), lies); p.loose = lies;
                p.legL.To(new Limb(-0.16f, -0.02f, x > 0 ? 0.42f : 0.76f, -0.5f, 1, 0.2f, 46, 0), gone);
                p.legR.To(new Limb(0.2f, -0.02f, x > 0 ? 0.76f : 0.5f, 0.6f, 1, 0.2f, 46, 0), gone);
                for (int i = 0; i < 2; i++)
                {
                    float s = Side(i);
                    var arm = new Limb(s * 0.42f, 0.12f, 0.3f, s, -0.2f, -0.4f, -10, 0);
                    arm.To(s == fell ? new Limb(s * 0.46f, -0.07f, -0.36f, s, 0.3f, 0.3f, 0, 20) : new Limb(s * 0.08f, 0.13f, 0.1f, s, 0.2f, 0.3f, 34, 40), lies);
                    Arm(ref p, i == 0 ? -1 : 1, arm, Ease(0, 0.25f, f));
                }
                return;
            }
            p.hips = Vector3.Lerp(p.hips + V(-0.05f * x, 0, -0.07f) * reel, V(-0.02f * x, 0.47f, -0.1f), knees);
            p.hips = Vector3.Lerp(p.hips, V(-0.04f * x, 0.12f + 0.015f * jolt, -0.22f), lies);
            p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(14, 0, -5 * x), knees), V(87, 5 * x, 0), lies);
            p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn + V(-26, 22 * x, 8 * x) * reel, V(40, 0, 9 * x), knees), V(90 - 6 * jolt, -10 * x, 0), lies);
            p.head = Vector3.Lerp(p.head + V(-22, 0, 18 * x) * reel, V(34, 0, 20 * x), knees);
            p.head = Vector3.Lerp(p.head, V(2, -58 * x, 0), lies); p.loose = lies;
            p.legL.To(new Limb(-0.15f, -0.04f, x > 0 ? -0.78f : -0.5f, -0.8f, 0.1f, 0.3f, 40, 0), gone);
            p.legR.To(new Limb(0.17f, -0.04f, x > 0 ? -0.46f : -0.78f, 0.8f, 0.1f, 0.3f, 40, 0), gone);
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                var arm = new Limb(s * 0.25f, -0.28f, 0.1f, s, 0, -0.7f, 10, 30);
                arm.To(s == fell ? new Limb(s * 0.24f, -0.05f, 0.52f, s, 0.4f, -0.2f, 0, 12) : new Limb(s * 0.36f, -0.05f, -0.22f, s, 0.5f, 0.5f, 10, 26), lies);
                Arm(ref p, i == 0 ? -1 : 1, arm, Ease(0, 0.2f, f));
            }
        }
    }
}
