using UnityEngine;

namespace ProtectTheKing
{
    /// The part of a body that a blow strikes.
    public enum BodyPart { Head, Chest, Belly, ArmL, ArmR, LegL, LegR }

    /// How a body gives way to blows: every part hangs on a spring of its own, is thrown by what strikes it, swings back too far and comes to rest. A rig lays this over whatever the body does just then.
    /// Everything as seen from the body: x to its right, z ahead.
    sealed class Reel
    {
        /// A weight on a spring, in three directions.
        public struct Give
        {
            public Vector3 at, speed;
            public void Pull(float stiff, float damp, float dt) { for (int parts = dt > 0.02f ? Mathf.CeilToInt(dt / 0.02f) : 1, i = parts; i > 0; i--) { float d = dt / parts; speed += (-at * stiff - speed * damp) * d; at += speed * d; } }
            /// So that it swings about as far as this at its widest.
            public void Kick(Vector3 widest, float stiff) => speed += widest * (Mathf.Sqrt(stiff) * 1.65f);
        }

        const float Trunk = 95, Neck = 150, Arm = 70, Knee = 60, Way = 80;

        public Give shift, hips, chest, head, armL, armR, knees; // metres; turns as axis times degrees; metres of the hands; x and y: left and right leg give way
        /// 1 fresh to 0 healed: the arm hangs, the leg limps.
        public float lameL, lameR, slackL, slackR;
        /// A leg that has been struck hard never heals quite: the least of its limp.
        public float hurtL, hurtR;
        /// Of the last blow: which way it went, how hard it was, where it struck, on which side (-1 left, 1 right), and with what.
        public Vector3 way = Vector3.back;
        public float force;
        public BodyPart part;
        public int side;
        public Weapon weapon;

        public bool Busy { get; private set; }

        public void Forget() { shift = hips = chest = head = armL = armR = knees = default; lameL = lameR = slackL = slackR = hurtL = hurtR = force = 0; way = Vector3.back; side = 0; Busy = false; }

        /// lever: from the middle of the body, about a metre above the ground, to the place that is struck. hard: 0.4 a scratch, 1 a good blow, 1.7 a gun from near by.
        public void Take(BodyPart where, Vector3 lever, Vector3 to, float hard, Weapon with, bool hurts)
        {
            Busy = true;
            part = where;
            way = to;
            force = hard;
            weapon = with;
            side = where == BodyPart.ArmL || where == BodyPart.LegL ? -1 : where == BodyPart.ArmR || where == BodyPart.LegR ? 1 : lever.x + Random.Range(-0.06f, 0.06f) < 0 ? -1 : 1;
            hard *= Random.Range(0.8f, 1.25f);
            float aside = Mathf.Clamp(lever.x * 5, -1.2f, 1.2f);
            // Pushed high it leans, pushed on one side it turns: the lever and the way decide.
            Vector3 Twist(float up, float wide) => Vector3.Cross(new Vector3(wide, up, 0), to);
            float loose = with == Weapon.Gun ? 1.15f : with == Weapon.Bow ? 0.8f : 1;
            switch (where)
            {
                case BodyPart.Head:
                    head.Kick(Vector3.Cross(new Vector3(aside * 0.7f + Random.Range(-0.3f, 0.3f), 1, 0), to) * (62 * hard), Neck);
                    chest.Kick(Twist(0.8f, aside * 0.4f) * (22 * hard), Trunk);
                    break;
                case BodyPart.Chest:
                    chest.Kick(Twist(0.75f, aside * 1.25f) * (38 * hard * loose), Trunk);
                    hips.Kick(Twist(0.35f, aside * 0.5f) * (18 * hard), Trunk);
                    head.Kick(Twist(-0.7f, -aside) * (24 * hard), Neck); // stays behind
                    if (aside < -0.3f) armL.Kick((to * 0.45f + Vector3.up * 0.18f + Vector3.left * 0.15f) * hard, Arm); else if (aside > 0.3f) armR.Kick((to * 0.45f + Vector3.up * 0.18f + Vector3.right * 0.15f) * hard, Arm);
                    break;
                case BodyPart.Belly:
                    hips.Kick(Twist(-0.5f, aside * 0.6f) * (26 * hard), Trunk); // bends over the blow
                    chest.Kick(Twist(-0.9f, aside * 0.4f) * (34 * hard), Trunk);
                    head.Kick(Twist(-0.8f, 0) * (24 * hard), Neck);
                    shift.Kick((to * 0.13f + Vector3.down * 0.05f) * hard, Way);
                    armL.Kick((-to * 0.2f + Vector3.right * 0.12f) * hard, Arm); armR.Kick((-to * 0.2f + Vector3.left * 0.12f) * hard, Arm);
                    break;
                case BodyPart.ArmL:
                case BodyPart.ArmR:
                    chest.Kick(Twist(0.25f, side * 1.3f) * (32 * hard), Trunk);
                    Vector3 fling = (to * 0.75f + Vector3.up * Random.Range(0.1f, 0.5f) + new Vector3(side * 0.3f, 0, 0)) * hard;
                    if (side < 0) armL.Kick(fling, Arm); else armR.Kick(fling, Arm);
                    head.Kick(Twist(0, side) * (16 * hard), Neck);
                    if (hurts) { if (side < 0) slackL = 1; else slackR = 1; }
                    break;
                default:
                    knees.Kick(side < 0 ? new Vector3(1.1f * hard, 0, 0) : new Vector3(0, 1.1f * hard, 0), Knee);
                    hips.Kick(new Vector3(0, 0, -side * 13) * hard, Trunk);
                    chest.Kick(new Vector3(17, 0, side * 9) * hard, Trunk);
                    if (side < 0) armL.Kick(new Vector3(-0.2f, 0.35f, 0.1f) * hard, Arm); else armR.Kick(new Vector3(0.2f, 0.35f, 0.1f) * hard, Arm);
                    if (hurts) { if (side < 0) lameL = 1; else lameR = 1; }
                    break;
            }
            shift.Kick(to * (0.07f * hard), Way);
        }

        public void Step(float dt)
        {
            if (!Busy) return;
            shift.Pull(Way, 10, dt); hips.Pull(Trunk, 8.5f, dt); chest.Pull(Trunk, 7.5f, dt); head.Pull(Neck, 9, dt); armL.Pull(Arm, 6, dt); armR.Pull(Arm, 6, dt); knees.Pull(Knee, 8, dt);
            lameL = Mathf.Max(hurtL, lameL - dt / 9); lameR = Mathf.Max(hurtR, lameR - dt / 9); slackL = Mathf.Max(0, slackL - dt / 7); slackR = Mathf.Max(0, slackR - dt / 7);
            Busy = lameL + lameR + slackL + slackR > 0 || chest.at.sqrMagnitude + chest.speed.sqrMagnitude * 0.01f + head.at.sqrMagnitude + head.speed.sqrMagnitude * 0.01f > 0.2f || armL.at.sqrMagnitude + armR.at.sqrMagnitude + knees.at.sqrMagnitude + shift.at.sqrMagnitude > 1e-4f;
            if (!Busy) { shift = hips = chest = head = armL = armR = knees = default; }
        }

        /// A turn given as an axis times degrees, never further than so many.
        public static Quaternion Turn(Vector3 turn, float most)
        {
            float much = turn.magnitude;
            return much < 0.01f ? Quaternion.identity : Quaternion.AngleAxis(Mathf.Min(much, most), turn / much);
        }

        public float Sinks => Mathf.Clamp01(Mathf.Max(knees.at.x, knees.at.y));
    }
}
