using UnityEngine;

namespace ProtectTheKing
{
    /// How the men move who have to be won: the crossbowman bends his bow, the halberdier fights with both hands, the drummer drums, the monk blesses and the alchemist throws.
    sealed partial class FigureMotion
    {
        bool bolter, halberd, monk, drummer, alchemist, stickLeft;
        float beatAt = -10, drums; // drums: how far both sticks are over the drum, 0 to 1

        void Learn(Duty duty)
        {
            bolter = duty == Duty.Crossbow; halberd = duty == Duty.Halberd; monk = duty == Duty.Monk; drummer = duty == Duty.Drummer; alchemist = duty == Duty.Alchemist;
        }

        /// One blow on the drum, with one stick after the other. It is heard Figure.Upbeat seconds later.
        public void Beat() { stickLeft = !stickLeft; beatAt = clock; }

        /// Lays over the usual way what each of them does with his hands. W: how wary he is.
        void Keep(ref Pose p, ref Arm right, ref Arm left, float W, float dt)
        {
            if (drummer)
            {
                drums = Mathf.MoveTowards(drums, clock < beatAt + 2.2f ? 1 : 0, dt * 2.5f);
                if (drums <= 0) return;
                float k = Ease(0, 1, drums), t = clock - beatAt, up = t < 0.09f ? Ease(0, 0.09f, t) : 1 - Ease(0.09f, Figure.Upbeat, t), other = 0.25f * Mathf.Max(0, 1 - t * 2);
                float r = stickLeft ? other : up, l = stickLeft ? up : other;
                right.To(new Arm(0.13f, -0.1f + 0.1f * r, 0.23f - 0.03f * r, 0.9f, -0.5f, -0.5f, -0.62f, -0.34f + 0.95f * r, 0.5f), k);
                left.To(new Arm(-0.3f, -0.1f + 0.1f * l, 0.19f - 0.02f * l, -0.9f, -0.5f, -0.5f, 0.38f, -0.34f + 0.95f * l, 0.62f), k);
                p.neck += new Vector3(2.5f * up, 0, 3 * (stickLeft ? up : -up)) * k;
                p.shrug += 0.008f * up * k;
            }
            else if (alchemist)
            {
                left.To(new Arm(-0.19f, -0.13f, 0.28f, -0.8f, -0.7f, -0.7f, 0.2f, 0, 1), 1); // the flask must not tilt
                left.To(new Arm(-0.2f, 0.03f, 0.34f, -0.9f, -0.8f, -0.4f, 0.2f, 0, 1), W);
            }
        }

        /// The halberd strikes from above, sweeps, or thrusts. False for the thrust, which is the one of the spear.
        bool Hew(ref Arm from, ref Arm to, ref float turn, ref float arc)
        {
            if (!halberd || swing % 3 == 0) return false;
            if (swing % 3 == 1)
            {
                from = new Arm(0.2f, 0.36f, 0.06f, 1, 0.1f, 0, 0.12f, 0.85f, -0.45f);
                to = new Arm(0.1f, -0.12f, 0.34f, 0.9f, -0.7f, -0.3f, -0.05f, -0.12f, 1);
                turn = -24;
            }
            else
            {
                from = new Arm(0.38f, 0.04f, 0.02f, 1, -0.2f, -0.6f, 0.85f, 0.2f, 0.35f);
                to = new Arm(0.0f, -0.02f, 0.36f, 0.8f, -0.8f, 0, -0.75f, -0.08f, 0.7f);
                turn = -50;
            }
            arc *= 0.6f;
            return true;
        }

        /// How firmly the left hand holds the shaft too: whenever he fights.
        float Grips => halberd ? Mathf.Max(Ease(0.25f, 0.8f, wary), act == (int)Gesture.Attack || act == (int)Gesture.Block ? Ease(0, 0.14f, actTime) * (1 - Ease(actLength - 0.2f, actLength, actTime)) : 0) : 1;

        /// The bow points to the ground, a foot in its stirrup; he bends down, and his whole back draws the string.
        void Span(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.45f, t) * (1 - Ease(l - 0.55f, l, t)), pull = Ease(0.75f, 1.45f, t);
            p.right.To(new Arm(0.07f, Mathf.Lerp(-0.4f, -0.24f, pull), 0.3f, 0.9f, -0.1f, -0.7f, -0.05f, -1, 0.16f), k);
            p.spine.x += Mathf.Lerp(34, 9, pull) * k;
            p.drop += Mathf.Lerp(0.13f, 0.02f, pull) * k;
            p.look = new Vector2(-4, 34);
            p.looking = 0.8f * k;
        }

        /// How far along the shaft the left hand lies while he draws the string.
        float Pulls => Mathf.Lerp(0.42f, 0.12f, Ease(0.75f, 1.45f, actTime));

        /// Takes the flask out of his left hand and throws it far over his head. It leaves his hand at Figure.ImpactTime.
        void Throw(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.2f, t) * (1 - Ease(l - 0.45f, l, t)), back = Ease(0.18f, 0.48f, t), away = Ease(0.5f, 0.68f, t);
            var arm = new Arm(-0.1f, 0, 0.34f, 0.9f, -0.7f, 0, 0, 0.2f, 1);
            arm.To(new Arm(0.33f, 0.36f, -0.16f, 1, 0.1f, -0.2f, 0.1f, 0.9f, -0.5f), back);
            arm.To(new Arm(0.12f, 0.24f, 0.5f, 0.8f, -0.5f, 0, -0.05f, 0.2f, 1), away);
            p.right.To(arm, k);
            p.left.To(new Arm(-0.24f, Mathf.Lerp(0.02f, 0.18f, back) - 0.2f * away, 0.38f, -1, -0.4f, 0, 0.2f, 0, 1), k);
            p.spine += new Vector3(Mathf.Lerp(-12 * back, 17, away), Mathf.Lerp(30 * back, -26, away), 0) * k;
            p.shift.z += Mathf.Lerp(-0.05f * back, 0.1f, away) * k;
            p.split += 0.18f * k;
        }

        /// The right hand raised, the lantern held out towards them.
        void Bless(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.5f, t) * (1 - Ease(l - 0.6f, l, t)), s = Mathf.Sin(t * 2.4f);
            p.right.To(new Arm(0.25f, 0.42f + 0.02f * s, 0.24f, 1, -0.4f, 0, 0.1f, 1, -0.25f), k);
            if (monk) p.left.To(new Arm(-0.2f, 0.12f, 0.42f, -0.9f, -0.7f, 0, 0.02f, 1, 0.12f), k);
            p.spine.x -= 5 * k;
            p.look = new Vector2(0, -8);
            p.looking = 0.6f * k;
        }

        /// The lantern on the crook of the monk. True if he is one.
        bool Swings(Quaternion turnL, float spread)
        {
            if (!monk) return false;
            var hang = Quaternion.Euler(hangPitch.at, chestYaw * 0.4f, hangRoll.at);
            if (fallen > 0) hang = Quaternion.Slerp(hang, Quaternion.Euler(-80, 0, 0), spread);
            bones[Bone.Extra].localRotation = Quaternion.Inverse(turnL) * hang;
            return true;
        }
    }
}
