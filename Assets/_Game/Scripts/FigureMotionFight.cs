using UnityEngine;

namespace ProtectTheKing
{
    /// How the men fight and how blows go through their bodies: weight back, the hips lead, the blade bites and swings through; and whoever is struck gives way to the side the blow drives him.
    sealed partial class FigureMotion
    {
        // ---------------------------------------------------------------- What a blow does to him

        Spring joltPitch, joltRoll, joltYaw, joltHead, joltTip, joltDrop;
        Vector3 joltWay = new Vector3(0, 0, -1); // where the last blow drove him, as seen from his body
        float jolted, bite, biteAt = -9;

        /// A blow goes through him. way: in the world, where it drives him; hard: about 0.3 to 1.6.
        public void Jolt(Vector3 way, float hard)
        {
            Vector3 b = ToBody(way) * size;
            b.y = 0;
            b = b.sqrMagnitude > 0.01f ? b.normalized : new Vector3(0, 0, -1);
            joltWay = b;
            jolted = 1.6f;
            joltHard = hard;
            float twist = Mathf.Abs(b.x) > 0.25f ? Mathf.Sign(b.x) : Next() < 0.5f ? -1 : 1;
            joltPitch.speed += b.z * 190 * hard;
            joltRoll.speed -= b.x * 170 * hard;
            joltYaw.speed += twist * 190 * hard;
            joltHead.speed -= b.z * 240 * hard; // the head stays behind at first, then it is whipped along
            joltTip.speed += b.x * 200 * hard;
            joltDrop.speed += 0.75f * hard;
        }

        /// His blade has met something: it stops for a moment before it goes on.
        public void Bite() { if (act == (int)Gesture.Attack) { bite = 0.05f + 0.03f * force; biteAt = clock; met = 1; } }

        void Reeling(ref Pose p, float dt)
        {
            if (jolted <= 0) return;
            jolted -= dt;
            joltPitch.Pull(0, 95, 10, dt); joltRoll.Pull(0, 95, 10, dt); joltYaw.Pull(0, 80, 9, dt);
            joltHead.Pull(0, 150, 11, dt); joltTip.Pull(0, 150, 11, dt); joltDrop.Pull(0, 90, 13, dt);
            float out_ = Ease(0, 0.4f, jolted), pitch = Mathf.Clamp(joltPitch.at, -30, 34) * out_, roll = Mathf.Clamp(joltRoll.at, -26, 26) * out_, yaws = Mathf.Clamp(joltYaw.at, -32, 32) * out_;
            p.spine += new Vector3(pitch, yaws, roll);
            p.neck += new Vector3(Mathf.Clamp(joltHead.at, -32, 28), -yaws * 0.5f, Mathf.Clamp(joltTip.at, -26, 26)) * out_;
            p.drop += Mathf.Clamp(joltDrop.at, -0.02f, 0.16f) * out_;
            p.shift += new Vector3(-roll * 0.0035f, 0, pitch * 0.0035f);
            // The arms fly the other way and come back.
            Vector3 fling = new Vector3(roll * 0.0035f, Mathf.Abs(pitch) * 0.004f, -pitch * 0.005f);
            p.right.hand += fling + new Vector3(0.0025f * Mathf.Abs(roll), 0, 0);
            p.left.hand += fling - new Vector3(0.0025f * Mathf.Abs(roll), 0, 0);
        }

        /// Struck so hard that he forgets everything else for half a second.
        void Struck(ref Pose p, float t, float l)
        {
            float amp = Mathf.Clamp(joltHard, 0.45f, 1.5f), k = Ease(0, 0.06f, t) * (1 - Ease(0.14f + 0.08f * amp, l, t)) * amp, side = joltWay.x;
            p.spine += new Vector3(15 * joltWay.z, 9 * flip, -15 * side) * k;
            p.neck += new Vector3(9 * joltWay.z, 0, -9 * side) * k;
            p.shift += new Vector3(0.07f * side, 0, 0.08f * joltWay.z) * k;
            p.drop += (0.06f + 0.14f * Mathf.Max(0, amp - 0.8f)) * k; // a hard one bends his knees
            p.split += 0.12f * k;
            p.shrug += 0.035f * k;
            // One hand goes to where it hurts, if it is free.
            if (!shielded && !bearer && !archer && !(gunner || axeman || halberd)) p.left.To(new Arm(0.03f, -0.12f, 0.2f, -1, -0.4f, 0.1f), Ease(0.08f, 0.24f, t) * (1 - Ease(l - 0.2f, l, t)));
            else p.left.hand += new Vector3(-0.05f, 0.05f, 0.03f) * k;
            p.right.hand += new Vector3(0.06f, 0.03f, 0.02f) * k;
        }

        // ---------------------------------------------------------------- Around the enemy

        /// As if he would strike: a quick step and half a thrust, and at once back behind his guard.
        void Feint(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.12f, t) * (1 - Ease(l - 0.3f, l, t)), thrust = Ease(0.12f, 0.27f, t) * (1 - Ease(0.32f, 0.52f, t)), back = Ease(0, 0.14f, t) * (1 - Ease(0.14f, 0.26f, t));
            float up = flip > 0 ? 0.14f : -0.1f;
            if (outer || rider) { p.right.hand += new Vector3(-0.08f * thrust, up * thrust, 0.36f * thrust - 0.14f * back); p.right.aim = Vector3.Lerp(p.right.aim, new Vector3(-0.04f, up > 0 ? -0.2f : 0.1f, 1), k * 0.8f); }
            else p.right.To(Arm3(new Arm(0.32f, 0.16f + up, -0.02f, 1, -0.3f, -0.4f, 0.1f, 0.75f, 0.1f), new Arm(0.12f, 0.06f + up, 0.52f, 0.8f, -0.8f, 0, -0.1f, 0.25f, 1), thrust), k);
            if (shielded) p.left.To(new Arm(-0.13f, 0.05f, 0.36f + 0.06f * back - 0.08f * thrust, -1, -0.6f, 0), k * 0.8f);
            p.spine += new Vector3(-5 * back + 11 * thrust, 12 * back - 17 * thrust, 0);
            p.shift.z += 0.12f * thrust - 0.05f * back;
            p.drop += 0.05f * k + 0.03f * thrust;
            p.split += 0.2f * k;
        }

        /// Come on, then: beats on shield or chest, spreads his arms, shouts.
        void Taunt(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.25f, t) * (1 - Ease(l - 0.35f, l, t)), hit = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 7.2f)), 3);
            if (shielded && !outer) p.right.To(new Arm(0.04f + 0.13f * (1 - hit), 0.12f, 0.4f, 1, -0.6f, 0, -0.75f, 0.55f, 0.3f), k);
            else if (outer) p.right.To(new Arm(0.32f, 0.1f + 0.13f * hit, 0.16f, 1, -0.4f, -0.2f, 0.05f, 1, 0.25f), k); // the shaft goes up and down over his head
            else p.right.To(new Arm(0.42f, 0.28f + 0.1f * hit, 0.2f, 1, -0.6f, 0, 0.35f, 1, 0.3f), k);
            if (shielded) p.left.To(new Arm(-0.16f - 0.05f * hit, 0.08f, 0.35f, -1, -0.6f, 0), k);
            else if (!bearer && !(gunner || axeman || halberd || archer)) p.left.To(new Arm(-0.46f, 0.1f + 0.05f * hit, 0.28f, -1, -0.6f, -0.1f), k);
            p.spine += new Vector3(-4 + 9 * hit, 6 * flip * Mathf.Sin(t * 3.6f), 0) * k;
            p.neck += new Vector3(-11 + 6 * hit, 0, 5 * flip) * k;
            p.shrug += 0.02f * k;
            p.drop += 0.04f * k + 0.02f * hit * k;
        }

        /// Throws himself back out of reach: bends away, arms wide, and is on his guard again.
        void Dodge(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.08f, t) * (1 - Ease(l * 0.45f, l, t)), low = Ease(0, 0.09f, t) * (1 - Ease(0.12f, 0.3f, t)) + Ease(0.26f, 0.4f, t) * (1 - Ease(0.42f, l, t));
            p.spine += new Vector3(-15, 22 * flip, 13 * flip) * k;
            p.neck += new Vector3(8, -14 * flip, -6 * flip) * k;
            p.shift += new Vector3(-0.05f * flip, 0, -0.12f) * k;
            p.drop += 0.13f * low;
            p.split += 0.2f * k;
            p.right.hand += new Vector3(0.12f, 0.08f, -0.07f) * k;
            p.left.hand += new Vector3(-0.12f, 0.1f, 0) * k;
        }

        // ---------------------------------------------------------------- Blows

        static Arm Arm3(in Arm a, in Arm b, float t)
        {
            var one = a;
            one.hand = Vector3.LerpUnclamped(a.hand, b.hand, t);
            one.elbow = Vector3.LerpUnclamped(a.elbow, b.elbow, t);
            one.aim = Vector3.SlerpUnclamped(a.aim, b.aim, Mathf.Clamp(t, 0, 1.1f)); // a blade swings, it does not shrink through the middle
            return one;
        }

        /// Winds up, strikes so that it lands at Figure.ImpactTime, swings through and comes back to his guard.
        void Attack(ref Pose p, float t, float l)
        {
            const float Back = 0.19f, Lands = 0.35f, Out = 0.54f;
            Arm wind = default, hit = default, on = default;
            float turn = -30, bow = 6, arc = 0.1f, step = 0.12f; // how far his body turns, how deep it bends; how far the hand swings out; how far he goes in
            bool thrust = false;
            if (rider)
            {
                wind = new Arm(0.3f, 0.2f, -0.2f, 1, 0.1f, -0.5f, -0.05f, -0.1f, 1);
                hit = new Arm(0.2f, 0.0f, 0.52f, 1, -0.6f, 0, swing % 2 * -0.16f, -0.42f, 1);
                on = new Arm(0.22f, -0.04f, 0.5f, 1, -0.6f, 0, swing % 2 * -0.1f, -0.34f, 1);
                arc = step = 0;
            }
            else if (halberd && swing % 3 == 1)
            {
                wind = new Arm(0.2f, 0.36f, 0.04f, 1, 0.1f, 0, 0.12f, 0.85f, -0.45f); hit = new Arm(0.1f, 0.02f, 0.36f, 0.9f, -0.7f, -0.3f, -0.03f, 0.12f, 1); on = new Arm(0.06f, -0.2f, 0.3f, 0.9f, -0.7f, -0.3f, -0.08f, -0.35f, 1);
                turn = -24; bow = 14; arc = 0.08f;
            }
            else if (halberd && swing % 3 == 2)
            {
                wind = new Arm(0.38f, 0.04f, 0.0f, 1, -0.2f, -0.6f, 0.85f, 0.2f, 0.3f); hit = new Arm(0.14f, 0.0f, 0.38f, 0.8f, -0.8f, 0, -0.05f, 0.02f, 1); on = new Arm(-0.04f, -0.03f, 0.3f, 0.8f, -0.8f, 0, -0.85f, -0.08f, 0.5f);
                turn = -50; bow = 5; arc = 0.05f;
            }
            else if (outer || halberd)
            {
                thrust = true;
                arc = 0;
                switch (halberd ? 0 : swing % 4)
                {
                    case 0: wind = new Arm(0.29f, -0.05f, -0.24f, 0.9f, 0.2f, -0.8f, -0.06f, 0.08f, 1); hit = new Arm(0.1f, 0.08f, 0.6f, 0.8f, -1, 0, -0.03f, 0.01f, 1); break;
                    case 1: wind = new Arm(0.31f, 0.36f, -0.16f, 1, 0, -0.3f, -0.06f, -0.12f, 1); hit = new Arm(0.12f, 0.24f, 0.56f, 1, -0.6f, 0, -0.04f, -0.3f, 1); bow = 13; break;
                    case 2: wind = new Arm(0.27f, -0.26f, -0.2f, 0.9f, 0.2f, -0.8f, -0.06f, 0.16f, 1); hit = new Arm(0.1f, -0.1f, 0.6f, 0.8f, -1, 0, -0.03f, 0.18f, 1); bow = 11; break;
                    default: // the shaft swung round like a staff
                        thrust = false;
                        wind = new Arm(0.4f, 0.12f, -0.08f, 1, -0.2f, -0.6f, 0.9f, 0.18f, 0.2f); hit = new Arm(0.17f, 0.03f, 0.42f, 0.8f, -0.8f, 0, 0.0f, 0.03f, 1); on = new Arm(-0.06f, 0, 0.32f, 0.8f, -0.8f, 0.1f, -0.85f, -0.05f, 0.5f);
                        turn = -46; arc = 0.05f; break;
                }
            }
            else
                switch (swing)
                {
                    case 0: // down from above
                        wind = new Arm(0.21f, 0.5f, -0.02f, 1, 0.2f, 0.2f, 0.1f, 0.6f, -0.8f); hit = new Arm(0.08f, 0.16f, 0.56f, 0.8f, -0.8f, -0.2f, 0, 0.3f, 1); on = new Arm(-0.08f, -0.28f, 0.42f, 0.8f, -0.8f, -0.2f, -0.12f, -0.75f, 0.65f);
                        turn = -26; bow = 15; break;
                    case 1: // from the right
                        wind = new Arm(0.48f, 0.22f, -0.14f, 1, -0.2f, -0.6f, 0.7f, 0.5f, -0.5f); hit = new Arm(0.1f, 0.08f, 0.56f, 0.7f, -0.8f, 0.1f, -0.1f, 0.05f, 1); on = new Arm(-0.25f, -0.1f, 0.32f, 0.6f, -0.8f, 0.2f, -0.98f, -0.2f, 0.15f);
                        turn = -46; break;
                    case 2: // back from the left
                        wind = new Arm(-0.18f, 0.18f, 0.22f, 0.8f, -0.4f, 0.5f, -0.88f, 0.4f, -0.2f); hit = new Arm(0.1f, 0.09f, 0.56f, 0.8f, -0.8f, 0, 0.1f, 0.08f, 1); on = new Arm(0.48f, 0.03f, 0.2f, 0.8f, -0.7f, -0.4f, 0.98f, 0, -0.08f);
                        turn = 42; break;
                    case 3: // a stab
                        thrust = true;
                        wind = new Arm(0.29f, -0.06f, -0.17f, 0.8f, 0, -1, -0.05f, 0.1f, 1); hit = new Arm(0.08f, 0.11f, 0.63f, 0.8f, -1, 0, -0.03f, 0.02f, 1);
                        turn = -36; arc = 0; break;
                    case 4: // rising out of the low guard
                        wind = new Arm(0.42f, -0.4f, -0.08f, 0.9f, 0, -0.8f, 0.5f, -0.75f, -0.25f); hit = new Arm(0.12f, 0.02f, 0.55f, 0.8f, -0.8f, 0, 0, 0.05f, 1); on = new Arm(-0.17f, 0.38f, 0.32f, 0.7f, -0.4f, 0.3f, -0.45f, 0.88f, 0.1f);
                        turn = -38; bow = -3; break;
                    default: // from the left shoulder down to the right hip
                        wind = new Arm(-0.12f, 0.42f, 0.12f, 0.9f, 0, 0.4f, -0.55f, 0.7f, -0.45f); hit = new Arm(0.07f, 0.1f, 0.56f, 0.8f, -0.8f, 0, 0.05f, 0.2f, 1); on = new Arm(0.38f, -0.3f, 0.3f, 0.8f, -0.6f, -0.5f, 0.75f, -0.6f, 0.3f);
                        turn = 32; bow = 12; break;
                }
            if (thrust) { on = hit; on.hand.z -= 0.05f; }

            float back = Ease(0, Back, t), blow = Mathf.Clamp01((t - Back) / (Lands - Back)), through = Ease(Lands, Out, t), home = Ease(Out + 0.02f, l, t);
            blow = blow * blow * (1.7f - 0.7f * blow); // fastest where it lands
            float k = back * (1 - home);
            var arm = t < Lands ? Arm3(wind, hit, blow) : Arm3(hit, on, through);
            if (t < Lands) arm.hand.z += arc * Mathf.Sin(blow * Mathf.PI);
            // The hips go first, then the chest, then the hand.
            float lead = Ease(Back - 0.07f, Lands - 0.04f, t), after = 0.25f * through, shudder = biteAt > clock - 0.16f && bite <= 0 ? Mathf.Sin((clock - biteAt) * 60) * 0.012f : 0;
            arm.hand.z += shudder;
            p.right.To(arm, k);
            p.spine += new Vector3(Mathf.Lerp(-6, bow, lead) + bow * 0.4f * after, Mathf.Lerp(-turn * 0.6f, turn * 0.62f, lead) + turn * after, turn * 0.09f * lead) * k;
            p.neck += new Vector3(0, Mathf.Lerp(turn * 0.35f, -turn * 0.35f, lead), 0) * k; // his eyes stay on it
            p.shift.z += Mathf.Lerp(-0.07f, step, lead) * k;
            p.drop += (0.03f + 0.06f * lead) * k;
            p.split += Mathf.Lerp(0.08f, 0.24f, Ease(Back - 0.05f, Lands - 0.06f, t)) * k;
            p.heel = Mathf.Max(p.heel, 0.3f * lead * k * (1 - moving));
            if (shielded) p.left.To(new Arm(-0.2f - 0.07f * lead, 0.02f - 0.04f * lead, Mathf.Lerp(0.36f, 0.16f, lead), -1, -0.5f, -0.3f), k * 0.85f);
            else if (!bearer && !(gunner || axeman || halberd || archer || rider)) p.left.To(new Arm(Mathf.Lerp(-0.14f, -0.36f, lead), 0.02f, Mathf.Lerp(0.34f, -0.02f, lead), -1, -0.4f, -0.4f), k * 0.8f); // the other arm keeps the balance
        }

        /// While he falls he goes where the blow drives him, and holds the place where it hurts.
        void Lurch(ref Quaternion chestAt, ref Quaternion headAt)
        {
            float f = fallen, k = Mathf.Sin(Mathf.Clamp01(f / 0.62f) * Mathf.PI);
            if (k <= 0) return;
            hips += new Vector3(joltWay.x * 0.1f, 0, joltWay.z > 0 ? 0.12f : 0) * k;
            var way = Quaternion.Euler(joltWay.z > 0 ? 26 * joltWay.z * k : 14 * joltWay.z * k, 0, -30 * joltWay.x * k);
            hipsTurn = Quaternion.SlerpUnclamped(Quaternion.identity, way, 0.45f) * hipsTurn;
            chestAt = way * chestAt;
            headAt = way * headAt;
        }
    }
}
