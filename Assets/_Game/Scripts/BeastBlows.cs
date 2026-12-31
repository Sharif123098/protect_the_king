using UnityEngine;

namespace ProtectTheKing
{
    /// Blows that all beasts with arms and legs know, each in its own size: a sweep at the legs, a long lunge, a grip, a throw, two great ones, and how they lose their balance.
    abstract partial class BeastRig
    {
        /// How far its claws go from the chest when it strikes.
        protected abstract float Span { get; }
        /// Upright and ready, from which these blows begin.
        protected abstract void Stance(ref Pose p, float k);

        protected static float NewImpact(CreatureMove move)
        {
            switch (move)
            {
                case CreatureMove.Low: return 0.62f;
                case CreatureMove.Long: return 0.78f;
                case CreatureMove.Hold: return 0.74f;
                case CreatureMove.Hurl: return 1.15f;
                case CreatureMove.Great: return 1.3f;
                case CreatureMove.Doom: return 1.45f;
                default: return 0.1f;
            }
        }

        /// Seconds until it stands again.
        protected abstract float RiseTime { get; }
        /// It never stands upright: rolls over, and is up.
        protected virtual bool Creeps => false;

        /// From the ground: over onto its belly, onto its hands, onto its feet. It begins as it lies, see CreatureBody.Mix.
        void GetUp(ref Pose p, float t)
        {
            t /= RiseTime;
            Pose usual = p;
            float leg = (m.thigh + m.shin) * 0.93f;
            p.hips = V(0, 0.15f, 0);
            p.hipTurn = V(86, 0, 0); p.chestTurn = V(83, 0, 0);
            p.chestSpin = 180 * supine * (1 - Ease(0, 0.34f, t)); p.hipSpin = 180 * supine * (1 - Ease(0.06f, 0.42f, t));
            p.gaze = 0; p.loose = 0; p.head = V(-12 * Ease(0.3f, 0.5f, t), 0, 0); p.jaw = 14;
            p.armL = new Limb(-0.27f, -0.06f, 0.2f, -1, 0.3f, -0.5f, 20, 10); p.armR = new Limb(0.27f, -0.06f, 0.2f, 1, 0.3f, -0.5f, 20, 10);
            p.legL = new Limb(-0.11f, -0.04f, -leg, -0.3f, -1, 0, 40, 0); p.legR = new Limb(0.11f, -0.04f, -leg, 0.3f, -1, 0, 40, 0);
            if (Creeps) { p.To(usual, Ease(0.36f, 0.9f, t)); return; }
            var props = p; // on its hands, one knee drawn up
            props.hips = V(0, m.hips * 0.52f, -0.16f); props.hipTurn = V(58, 0, 0); props.chestTurn = V(50, 6 * side, 0);
            props.head = V(-18, 0, 0); props.gaze = 0.5f;
            props.armL = new Limb(-0.2f, -(m.upper + m.fore) * 0.93f, 0.2f, -1, 0.1f, -0.6f, -50, 10); props.armR = new Limb(0.2f, -(m.upper + m.fore) * 0.93f, 0.2f, 1, 0.1f, -0.6f, -50, 10);
            props.legL = usual.legL; props.legR = usual.legR;
            p.To(props, Ease(0.33f, 0.62f, t));
            p.To(usual, Ease(0.6f, 1, t));
        }

        protected float NewLength(CreatureMove move)
        {
            switch (move)
            {
                case CreatureMove.Low: return 1.35f;
                case CreatureMove.Long: return 1.75f;
                case CreatureMove.Hold: return 2.5f;
                case CreatureMove.Hurl: return 1.8f;
                case CreatureMove.Great: return 2.7f;
                case CreatureMove.Doom: return 3.1f;
                case CreatureMove.Up: return RiseTime;
                default: return 1.7f; // Daze
            }
        }

        protected void Blow(ref Pose p, CreatureMove move, float t)
        {
            switch (move)
            {
                case CreatureMove.Up: GetUp(ref p, t); break;
                case CreatureMove.Low: Reap(ref p, t); break;
                case CreatureMove.Long: Lunge(ref p, t); break;
                case CreatureMove.Hold: Clutch(ref p, t); break;
                case CreatureMove.Hurl: Hurl(ref p, t); break;
                case CreatureMove.Great: Whirl(ref p, t); break;
                case CreatureMove.Doom: Crash(ref p, t); break;
                case CreatureMove.Daze: Daze(ref p, t); break;
            }
        }

        static void Give(ref Pose p, int which, in Limb limb, float k) { if (which < 0) p.armL.To(limb, k); else p.armR.To(limb, k); }

        Vector3 Toward(float across, float down, float share)
        {
            Vector3 d = target - chest;
            d.y = Mathf.Clamp(d.y + down, -0.9f, 0.2f); d.x = Mathf.Clamp(d.x, -0.5f, 0.5f); d.z = Mathf.Max(d.z, 0.4f);
            d = d.normalized * (Span * share);
            d.x += across;
            return d;
        }

        /// Squats with one arm far out behind, then mows with it across the ground.
        void Reap(ref Pose p, float t)
        {
            float x = side, k = Bump(0, 0.3f, 0.95f, 1.33f, t), load = Bump(0, 0.36f, 0.42f, 0.6f, t), swing = Ease(0.42f, 0.7f, t), high = m.hips;
            Stance(ref p, k);
            p.hips += V(0.06f * x * (load - swing), -0.3f * high * k, -0.1f * load + 0.2f * swing);
            p.hipTurn += V(12 * k, x * (24 * load - 24 * swing), 0);
            p.chestTurn += V(26 * k, x * (58 * load - 62 * swing), x * (-10 * load + 16 * swing));
            p.head += V(-20 * k, 0, -14 * x * load + 18 * x * swing * k);
            p.jaw = Mathf.Lerp(p.jaw, 40, k);
            var arm = new Limb(x * Span * 0.8f, -0.12f, -Span * 0.4f, x, 0.5f, -0.5f, -16, 0);
            arm.To(new Limb(x * Span * 0.85f, -0.3f, Span * 0.4f, x, 0.7f, -0.3f, -8, 4), Ease(0.42f, 0.53f, t));
            arm.To(new Limb(0, 0, 0, x, 0.8f, -0.2f, 10, 14) { at = Toward(0, -0.7f, 1) }, Ease(0.52f, 0.63f, t));
            arm.To(new Limb(-x * Span * 0.6f, -0.3f, Span * 0.4f, x, 0.7f, 0.2f, 26, 30), Ease(0.62f, 0.8f, t));
            Give(ref p, side < 0 ? -1 : 1, arm, k);
            Give(ref p, side < 0 ? 1 : -1, new Limb(-x * Span * 0.4f, -Span * 0.55f, 0.24f - 0.3f * swing, -x, 0.4f, -0.6f, -30, 8), k * 0.9f);
        }

        /// Sinks back on its haunches, trembling, and throws its whole length forward; afterwards it has to catch itself on its hands.
        void Lunge(ref Pose p, float t)
        {
            float load = Bump(0, 0.42f, 0.55f, 0.7f, t), fly = Bump(0.55f, 0.76f, 0.9f, 1.2f, t), fall = Bump(0.92f, 1.12f, 1.3f, 1.72f, t), shake = load * Mathf.Sin(t * 47), high = m.hips;
            Stance(ref p, Mathf.Max(load, Mathf.Max(fly, fall)));
            p.hips += V(0.006f * shake, high * (-0.34f * load + 0.06f * fly - 0.42f * fall), -0.2f * load + 0.34f * fly + 0.2f * fall);
            p.hipTurn += V(22 * load + 34 * fly + 38 * fall, 0, 0);
            p.chestTurn += V(18 * load + 42 * fly + 46 * fall, 10 * side * fly, shake);
            p.head += V(-26 * load - 34 * fly + 10 * fall, 0, 16 * side * fly);
            p.jaw = Mathf.Lerp(p.jaw, 22 + 40 * fly, Mathf.Max(load, fly));
            for (int x = -1; x <= 1; x += 2)
            {
                float late = x == side ? 0 : 0.05f;
                var arm = new Limb(x * Span * 0.45f, -0.05f, -Span * 0.35f, x, 0.6f, -0.6f, 10, 20);
                arm.To(new Limb(0, 0, 0, x, 0.4f, -0.3f, 0, -6) { at = Toward(x * 0.1f, 0, 1.05f) }, Ease(0.57f + late, 0.74f + late, t));
                arm.To(new Limb(x * Span * 0.3f, -Span * 0.62f, Span * 0.5f, x, 0.5f, -0.4f, -50, 6), Ease(0.92f, 1.12f, t));
                Give(ref p, x, arm, Bump(0.04f, 0.3f, 1.35f, 1.72f, t));
            }
        }

        /// Opens both arms as if to welcome somebody, and shuts them.
        void Clutch(ref Pose p, float t)
        {
            float open = Bump(0, 0.36f, 0.56f, 0.74f, t), shut = Bump(0.58f, 0.76f, 2.05f, 2.45f, t), shake = shut * Mathf.Sin(t * 21), pull = shut * Mathf.Sin(t * 8.3f);
            Stance(ref p, Mathf.Max(open, shut));
            p.hips += V(0, 0.05f * m.hips * open, -0.09f * open + 0.17f * shut);
            p.hipTurn.x += -9 * open + 9 * shut;
            p.chestTurn += V(-22 * open + 17 * shut, 7 * pull, 5 * shake);
            p.head += V(-16 * open + 7 * shut + 5 * shake, 6 * pull, 24 * side * shut);
            p.jaw = Mathf.Lerp(p.jaw, 62 - 26 * Mathf.Abs(pull), Mathf.Max(open, shut));
            for (int x = -1; x <= 1; x += 2)
            {
                var arm = new Limb(x * Span * 0.95f, 0.2f, Span * 0.25f, x * 0.3f, -0.8f, -0.6f, -30, -16);
                arm.To(new Limb(0, 0, 0, x, 0.1f, 0, 30, 34) { at = Toward(x * 0.17f + 0.02f * shake, 0.1f, 0.9f - 0.12f * Mathf.Max(0, pull)) }, Ease(0.6f, 0.75f, t));
                Give(ref p, x, arm, Bump(0.04f, 0.3f, 2.05f, 2.42f, t));
            }
        }

        /// Bends down for a stone, weighs it behind its head, throws.
        void Hurl(ref Pose p, float t)
        {
            float bend = Bump(0, 0.3f, 0.42f, 0.7f, t), load = Bump(0.45f, 0.8f, 0.98f, 1.16f, t), cast = Bump(1, 1.17f, 1.3f, 1.75f, t);
            Stance(ref p, Bump(0, 0.3f, 1.35f, 1.78f, t));
            p.hips += V(0, -0.38f * m.hips * bend - 0.05f * cast, -0.1f * load + 0.16f * cast);
            p.hipTurn += V(26 * bend - 6 * load + 10 * cast, 22 * load - 16 * cast, 0);
            p.chestTurn += V(46 * bend - 20 * load + 32 * cast, 46 * load - 38 * cast, 0);
            p.head.x += 20 * bend * (1 - load) - 8 * load;
            var arm = new Limb(0.14f, -Span * 0.95f, 0.26f, 1, 0.2f, -0.6f, 10, 40);
            arm.To(new Limb(0.34f, Span * 0.5f, -0.24f, 1, 0, -0.5f, -30, 44), Ease(0.42f, 0.8f, t));
            arm.To(new Limb(0, 0, 0, 1, 0.3f, -0.3f, 10, 0) { at = Toward(0, 0.25f, 1) }, Ease(1, 1.15f, t));
            arm.To(new Limb(-0.18f, -Span * 0.6f, 0.3f, 1, 0.3f, -0.2f, 30, 26), Ease(1.17f, 1.4f, t));
            Give(ref p, 1, arm, Bump(0.03f, 0.25f, 1.35f, 1.75f, t));
            Give(ref p, -1, new Limb(-0.26f, 0.05f - 0.3f * cast, Span * 0.6f * load, -1, -0.2f, -0.5f, 0, 6), Bump(0.4f, 0.7f, 1.25f, 1.7f, t) * 0.9f);
        }

        /// Winds itself up like a rope, arms wide, and lets go.
        void Whirl(ref Pose p, float t)
        {
            float x = side, load = Bump(0, 0.75f, 1.08f, 1.3f, t), swing = Ease(1.08f, 1.5f, t), k = Bump(0, 0.4f, 1.75f, 2.6f, t), spent = Bump(1.6f, 1.9f, 2.2f, 2.68f, t), shake = load * Mathf.Sin(t * 43);
            Stance(ref p, k);
            p.hips += V(0, m.hips * (-0.2f * load - 0.12f * swing * k - 0.16f * spent), 0.1f * swing * k);
            p.hipTurn += V(8 * k, x * (34 * load - 30 * swing * k), 0);
            p.chestTurn += V(14 * k + 26 * spent, x * (74 * load - 78 * swing * k * (1 - spent)) + shake, x * 9 * swing * k);
            p.head += V(-10 * load + 30 * spent, -x * 40 * load, 2 * shake);
            p.jaw = Mathf.Lerp(p.jaw, 60, k);
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = new Limb(s * Span * 0.95f, 0.08f, -Span * 0.2f, s * 0.4f, 0.8f, -0.5f, -24, -14);
                arm.To(new Limb(s * Span, -0.12f, Span * 0.35f, s * 0.4f, 0.8f, -0.3f, 4, 4), swing);
                arm.To(new Limb(s * Span * 0.35f, -Span * 0.9f, 0.16f, s, 0.2f, -0.6f, 8, 20), spent);
                Give(ref p, s, arm, k);
            }
        }

        /// Goes down on its haunches, springs into the air with both fists above it, and comes down like a tree. Then it kneels there, out of breath.
        void Crash(ref Pose p, float t)
        {
            float load = Bump(0, 0.6f, 0.88f, 1.02f, t), air = Bump(0.92f, 1.16f, 1.26f, 1.45f, t), down = Bump(1.28f, 1.45f, 2.3f, 3.05f, t), jolt = Bump(1.43f, 1.5f, 1.5f, 1.75f, t), shake = load * Mathf.Sin(t * 41), breath = down * Mathf.Sin(t * 9);
            Stance(ref p, Bump(0, 0.4f, 2.3f, 3.05f, t));
            p.hips += V(0, m.hips * (-0.42f * load + 0.5f * air - 0.46f * down) - 0.05f * jolt, -0.12f * load + 0.12f * down);
            p.hipTurn += V(24 * load - 14 * air + 26 * down, 0, 0);
            p.chestTurn += V(30 * load - 26 * air + 44 * down + 8 * jolt + 3 * breath, shake, 0);
            p.head += V(-30 * load + 26 * down + 4 * breath, 0, shake);
            p.jaw = Mathf.Lerp(p.jaw, 64, Mathf.Max(air, 0.6f * down));
            for (int x = -1; x <= 1; x += 2)
            {
                var arm = new Limb(x * Span * 0.5f, -Span * 0.35f, -Span * 0.45f, x, 0.6f, -0.5f, 10, 40);
                arm.To(new Limb(x * 0.2f, Span * 0.95f, 0.02f, x, 0, -0.5f, 10, 44), Ease(0.9f, 1.12f, t));
                arm.To(new Limb(x * 0.2f, -Span * 0.8f, Span * 0.55f, x, 0.6f, -0.3f, 6, 40), Ease(1.27f, 1.45f, t));
                Give(ref p, x, arm, Bump(0.05f, 0.4f, 2.35f, 3, t));
            }
            // Its feet leave the ground too.
            float up = Bump(0.94f, 1.1f, 1.3f, 1.43f, t);
            p.legL.To(new Limb(-0.17f, -m.hips * 0.66f, -0.1f, -0.4f, 0, 1, 30, 0), up); p.legR.To(new Limb(0.17f, -m.hips * 0.6f, 0.06f, 0.4f, 0, 1, 30, 0), up);
        }

        /// Its claws have met steel: thrown back, arms flung open, the head rolls; it does not know where it is.
        void Daze(ref Pose p, float t)
        {
            float x = side, back = Bump(0, 0.13f, 0.3f, 0.7f, t), k = Bump(0, 0.16f, 1.15f, 1.65f, t), sway = k * Mathf.Sin(t * 5.2f);
            Stance(ref p, k);
            p.hips += V(0.05f * x * back + 0.05f * sway, -0.1f * m.hips * k, -0.22f * back);
            p.hipTurn += V(-14 * back + 6 * k, 12 * x * back, 5 * sway);
            p.chestTurn += V(-34 * back + 15 * k, 30 * x * back + 8 * sway, 11 * sway);
            p.gaze *= 1 - 0.85f * k;
            p.head += V(-24 * back + 22 * k, -20 * x * back + 16 * sway, 24 * sway);
            p.jaw = Mathf.Lerp(p.jaw, 38, k);
            for (int s = -1; s <= 1; s += 2)
            {
                var arm = new Limb(s * Span * 0.85f, 0.26f, -Span * 0.15f, s * 0.4f, -0.5f, -0.7f, -30, -10);
                arm.To(new Limb(s * 0.27f, -Span * 0.85f, 0.1f + 0.05f * s * sway, s, 0.1f, -0.8f, 6, 26), Ease(0.35f, 0.8f, t));
                Give(ref p, s, arm, k);
            }
        }

        /// The leg that was shot folds under it: it goes down over that side, onto the shoulder, and lies there half turned.
        protected void Trip(ref Pose p, float f)
        {
            float x = side, fold = Ease(0.02f, 0.22f, f), fall = Ease(0.17f, 0.46f, f), jolt = Bump(0.43f, 0.48f, 0.48f, 0.6f, f), end = Bump(0.62f, 0.7f, 0.76f, 0.92f, f), long_ = m.thigh + m.shin;
            p.hips = Vector3.Lerp(p.hips, V(0.12f * x, m.hips * 0.6f, 0.04f), fold);
            p.hips = Vector3.Lerp(p.hips, V(0.16f * x, 0.13f + 0.02f * jolt, 0), fall);
            p.hipTurn = Vector3.Lerp(Vector3.Lerp(p.hipTurn, V(34, -10 * x, -17 * x), fold), V(88, 14 * x, 0), fall);
            p.chestTurn = Vector3.Lerp(Vector3.Lerp(p.chestTurn, V(52, 16 * x, -20 * x), fold), V(90 - 6 * jolt, -16 * x, 0), fall);
            p.hipSpin = Mathf.Lerp(p.hipSpin, 34 * x, fall); p.chestSpin = Mathf.Lerp(p.chestSpin, 46 * x, fall);
            p.gaze *= 1 - fold; p.loose = fall;
            p.head = Vector3.Lerp(p.head, V(-6 - 12 * jolt + 10 * end, 30 * x, 24 * x), fall);
            p.jaw = Mathf.Lerp(p.jaw, 34 + 10 * end, fold);
            var shot = new Limb(0.12f * x, -0.04f, -long_ * 0.34f, x, 0.2f, 0.7f, 40, 20);
            var other = new Limb(-0.16f * x, 0, -long_ * 0.88f, -x, 0.4f, 0.4f, 40, 24);
            if (x < 0) { p.legL.To(shot, fall); p.legR.To(other, fall); } else { p.legR.To(shot, fall); p.legL.To(other, fall); }
            var under = new Limb(x * 0.28f, -Span * 0.5f, Span * 0.7f, x, 0.2f, -0.4f, -40, 8);
            under.To(new Limb(x * 0.12f, -0.06f, Span * 0.8f, x, 0.5f, -0.2f, 0, 20 + 34 * end), fall);
            var over = new Limb(-x * 0.42f, -0.1f, 0.24f, -x, 0, -0.6f, 10, 10);
            over.To(new Limb(-x * 0.24f, 0.02f, 0.36f, -x, 0.7f, -0.1f, 24, 34), fall);
            Give(ref p, x < 0 ? -1 : 1, under, Ease(0.02f, 0.2f, f)); Give(ref p, x < 0 ? 1 : -1, over, Ease(0.04f, 0.24f, f));
        }
    }
}
