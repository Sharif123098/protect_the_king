using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the beasts with arms and legs share: feet and hands that stay where they are put, limbs of four parts, a bending spine, a gaze, smooth changes.
    /// Works in the space of the body (feet at the origin, z ahead, in the size it was drawn). In the rest pose it stands upright with its arms and claws hanging.
    abstract partial class BeastRig : CreatureRig
    {
        protected const int Hips = 0, Waist = 1, Chest = 2, Neck = 3, Nape = 4, Head = 5, Jaw = 6, Hair = 23, Rag = 24;
        protected const int ArmL = 0, ArmR = 1, LegL = 2, LegR = 3; // limbs; each has four bones: upper, lower, palm, claws

        /// Where the bones lie, each as seen from the one it hangs on, for the right side.
        protected struct Measures
        {
            public float hips, low, high, upper, fore, palm, thigh, shin, sole;
            public Vector3 shoulder, leg, neck, nape, head, jaw, hair;
            public int hairOn;
        }

        /// How one limb is held. Free: 0 it stands on the ground, 1 it is held up at a place as seen from the chest (arms) or the hips (legs).
        protected struct Limb
        {
            public Vector3 at, bend; // bend: where elbow or knee point to
            public float free, wrist, curl;
            public Limb(float x, float y, float z, float bx, float by, float bz, float wrist, float curl) { at = new Vector3(x, y, z); bend = new Vector3(bx, by, bz); free = 1; this.wrist = wrist; this.curl = curl; }
            public void To(in Limb other, float k)
            {
                at = Vector3.LerpUnclamped(at, other.at, k); bend = Vector3.LerpUnclamped(bend, other.bend, k);
                free = Mathf.LerpUnclamped(free, other.free, k); wrist = Mathf.LerpUnclamped(wrist, other.wrist, k); curl = Mathf.LerpUnclamped(curl, other.curl, k);
            }
        }

        protected struct Pose
        {
            public Vector3 hips, hipTurn, chestTurn; // turns: pitch, yaw, lean
            public float hipSpin, chestSpin; // around the spine
            public Vector3 head; // added to the gaze
            public float gaze, loose, jaw; // loose: the head hangs on the chest instead of looking
            public Limb armL, armR, legL, legR;

            public void To(in Pose other, float k)
            {
                hips = Vector3.LerpUnclamped(hips, other.hips, k); hipTurn = Vector3.LerpUnclamped(hipTurn, other.hipTurn, k); chestTurn = Vector3.LerpUnclamped(chestTurn, other.chestTurn, k);
                hipSpin = Mathf.LerpUnclamped(hipSpin, other.hipSpin, k); chestSpin = Mathf.LerpUnclamped(chestSpin, other.chestSpin, k);
                head = Vector3.LerpUnclamped(head, other.head, k); gaze = Mathf.LerpUnclamped(gaze, other.gaze, k); loose = Mathf.LerpUnclamped(loose, other.loose, k); jaw = Mathf.LerpUnclamped(jaw, other.jaw, k);
                armL.To(other.armL, k); armR.To(other.armR, k); legL.To(other.legL, k); legR.To(other.legR, k);
            }
        }

        /// A hand or foot on the ground, held by its knuckles.
        protected struct Paw
        {
            public Vector3 at, from, home; // in the world, home in the body
            public float yaw, fromYaw, part, time, lift, roll, offset, splay; // splay: how far it is turned aside, in degrees
            public bool up;
        }

        /// A weight on a spring.
        protected struct Spring
        {
            public float at, speed;
            public void Pull(float to, float stiff, float damp, float dt)
            {
                // In small parts, so that it stays calm at a low frame rate.
                for (int parts = dt > 0.02f ? Mathf.CeilToInt(dt / 0.02f) : 1, i = parts; i > 0; i--) { float d = dt / parts; speed += ((to - at) * stiff - speed * damp) * d; at += speed * d; }
            }
        }

        const float Rad = Mathf.Deg2Rad;
        const int Ground = ~(1 << 2); // all but what rays ignore

        protected readonly Measures m;
        readonly Vector3[] rest = new Vector3[25];
        protected readonly Paw[] paws = new Paw[4];

        Transform frame;
        float size, yaw, sin, cos, probeAt, level, levelTo;
        Vector2 slope, slopeTo;
        Vector3 last;
        uint dice;
        protected float clock, speed, moving, phase, turning, side = 1; // side: which hand comes first, changes from move to move
        protected Vector3 velocity, slow, target;
        protected bool walking, fresh;
        protected Vector2 look; // where it looks: yaw and pitch
        Vector2 lookSpeed;
        float stretch;

        Pose shown, before;
        float mix;
        protected bool softly; // the next change of pose takes its time
        CreatureMove playing;
        float played = -1;

        // Results of a step.
        protected Vector3 hips, chest;
        protected Quaternion hipsTurn, chestTurn, headTurn, lie = Quaternion.identity;

        protected BeastRig(Measures measures)
        {
            m = measures;
            for (int i = 0; i < rest.Length; i++) rest[i] = (i == Hips ? Vector3.zero : rest[Parent(i)]) + Offset(i);
        }

        public override int Count => 25;
        public override float Varies => 0.035f;
        public override void Rest(int bone, out int parent, out Vector3 place, out Quaternion turn) { parent = Parent(bone); place = rest[bone]; turn = Quaternion.identity; }

        public override bool Target(int bone, out BodyPart part, out Vector3 middle)
        {
            middle = Vector3.zero;
            part = BodyPart.Belly;
            if (bone <= Waist) return true;
            if (bone <= Neck) { part = BodyPart.Chest; if (bone == Chest) middle.y = 0.07f; return true; }
            if (bone <= Jaw) { part = BodyPart.Head; middle.y = 0.05f; return bone == Head; }
            if (bone >= Hair) return false;
            int limb = (bone - 7) / 4, piece = (bone - 7) % 4;
            part = (BodyPart)((int)BodyPart.ArmL + limb);
            middle.y = -0.5f * (piece == 0 ? limb < 2 ? m.upper : m.thigh : piece == 1 ? limb < 2 ? m.fore : m.shin : 0);
            return piece < 2;
        }

        int Parent(int bone)
        {
            if (bone == Hair) return m.hairOn;
            if (bone == Rag) return Hips;
            if (bone <= Jaw) return bone - 1;
            return (bone - 7) % 4 > 0 ? bone - 1 : bone < 15 ? Chest : Hips;
        }

        Vector3 Offset(int bone)
        {
            switch (bone)
            {
                case Hips: return new Vector3(0, m.hips, 0);
                case Waist: return new Vector3(0, m.low, 0);
                case Chest: return new Vector3(0, m.high, 0);
                case Neck: return m.neck;
                case Nape: return m.nape;
                case Head: return m.head;
                case Jaw: return m.jaw;
                case Hair: return m.hair;
                case Rag: return Vector3.zero;
            }
            int limb = (bone - 7) / 4, part = (bone - 7) % 4;
            if (part == 0) { var joint = limb < 2 ? m.shoulder : m.leg; joint.x *= Side(limb); return joint; }
            return Vector3.down * (limb < 2 ? part == 1 ? m.upper : part == 2 ? m.fore : m.palm : part == 1 ? m.thigh : part == 2 ? m.shin : m.sole);
        }

        // ---------------------------------------------------------------- For drawing

        protected static int Side(int limb) => (limb & 1) * 2 - 1;
        protected static int First(int limb) => 7 + limb * 4;
        protected Vector3 Place(int bone) => rest[bone];
        protected static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        protected static float Part(float from, float to, float t) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, t));

        /// The next step begins as if it had just been put here.
        public override void Afresh() => last = Vector3.one * 1e6f;

        /// Which bones carry the skin of the trunk and the neck.
        protected (int, int, float) Trunk(Vector3 p)
        {
            float waist = rest[Waist].y, ribs = rest[Chest].y, neck = rest[Neck].y, nape = rest[Nape].y, head = rest[Head].y;
            if (p.y < (waist + ribs) * 0.5f) return (Hips, Waist, Part(waist - 0.09f, waist + 0.09f, p.y));
            if (p.y < neck - 0.05f) return (Waist, Chest, Part(ribs - 0.09f, ribs + 0.08f, p.y));
            if (p.y < (neck + nape) * 0.5f) return (Chest, Neck, Part(neck - 0.03f, neck + 0.03f, p.y));
            if (p.y < (nape + head) * 0.5f) return (Neck, Nape, Part(nape - 0.03f, nape + 0.03f, p.y));
            return (Nape, Head, Part(head - 0.03f, head + 0.03f, p.y));
        }

        /// The same for a limb.
        protected Func<Vector3, (int, int, float)> Along(int limb)
        {
            int first = First(limb);
            float middle = rest[first + 1].y, end = rest[first + 2].y;
            return p => p.y > (middle + end) * 0.5f ? (first, first + 1, Part(middle + 0.04f, middle - 0.04f, p.y)) : (first + 1, first + 2, Part(end + 0.025f, end - 0.025f, p.y));
        }

        /// Outlines given from the top down, as limbs hang.
        protected static Ring[] Upward(params Ring[] rings) { Array.Reverse(rings); return rings; }

        /// A thin pointed thing: a claw, a tooth, a thorn, a lock of fur.
        protected static void Spike(Shape s, Vector3 from, Vector3 to, float thick, Ink ink, float shade = 0, int sides = 3) => s.Rod(from, to, thick, 0, ink, sides, shade);

        /// A strip of rag, skin or hair that tapers to its end, seen from both sides.
        protected static void Shred(Shape s, Vector3 a, Vector3 b, Vector3 end, Ink ink, float shade, Vector3 outward)
        {
            Vector3 middle = Vector3.Lerp((a + b) * 0.5f, end, 0.55f), half = (b - a) * 0.36f;
            foreach (int face in new[] { 1, -1 })
            {
                s.Facet(outward * face, ink, shade + (face < 0 ? -0.15f : 0), a, b, middle + half, middle - half);
                s.Facet(outward * face, ink, shade + (face < 0 ? -0.2f : -0.05f), middle - half, middle + half, end);
            }
        }

        // ---------------------------------------------------------------- Small tools

        protected float Next() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return (dice & 0xFFFFFF) / 16777216f; }
        protected void Shuffle(uint seed) => dice = seed * 2654435761u | 1;
        protected float Next(float from, float to) => from + (to - from) * Next();
        protected static float Ease(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3 - 2 * t); }
        /// Up and down again.
        protected static float Bump(float a, float b, float c, float d, float t) => Ease(a, b, t) * (1 - Ease(c, d, t));
        protected static float Follow(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
        protected static Quaternion Turn(Vector3 turn, float spin) => Quaternion.Euler(turn.x, turn.y, turn.z) * Quaternion.Euler(0, spin, 0);
        Vector3 ToBody(Vector3 v) => new Vector3(cos * v.x - sin * v.z, v.y, sin * v.x + cos * v.z) / size;
        Vector3 ToWorld(Vector3 v) => new Vector3(cos * v.x + sin * v.z, v.y, cos * v.z - sin * v.x) * size;
        float Floor(Vector3 at) => last.y + level + slope.x * (at.x - last.x) + slope.y * (at.z - last.z);
        /// How high the ground is somewhere in the body's space.
        protected float Rise(Vector3 at) { var w = ToWorld(new Vector3(at.x, 0, at.z)); return (level + slope.x * w.x + slope.y * w.z) / size; }

        // ---------------------------------------------------------------- One step

        /// Reads how it really moves and what lies under it. Returns true at the start of a new move.
        protected bool Sense(float dt, in CreatureNow now)
        {
            Vector3 at = root.position, f = root.forward;
            float heading = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            if (frame == null)
            {
                frame = bones[0].parent;
                dice = (uint)root.GetInstanceID() * 2654435761u | 1;
                for (int i = 0; i < 4; i++) Next();
                clock = Next(0, 100); phase = Next();
                fresh = true;
            }
            else fresh = (at - last).sqrMagnitude > 6;
            size = frame.localScale.y; // may be another one each time it wakes
            last = at;
            clock += dt;
            if (fresh) { yaw = heading; probeAt = 0; look = lookSpeed = Vector2.zero; slow = Vector3.zero; }
            float was = yaw;
            yaw += Mathf.DeltaAngle(yaw, heading) * Follow(13, dt);
            float off = Mathf.DeltaAngle(yaw, heading);
            if (Mathf.Abs(off) > 60) { yaw = heading - Mathf.Sign(off) * 60; off = Mathf.Sign(off) * 60; }
            turning = Mathf.Lerp(turning, Mathf.DeltaAngle(was, yaw) / dt, Follow(9, dt));
            sin = Mathf.Sin(yaw * Rad); cos = Mathf.Cos(yaw * Rad);
            var back = Quaternion.Euler(0, off, 0);
            frame.localRotation = Quaternion.Euler(0, -off, 0);

            velocity = back * now.velocity / size;
            velocity.y = 0;
            slow = Vector3.Lerp(slow, velocity, Follow(4.5f, dt));
            target = back * now.target / size;
            speed = velocity.magnitude;
            moving = Mathf.Lerp(moving, Mathf.Clamp01(speed / 0.7f), Follow(12, dt));

            if ((probeAt -= dt) <= 0)
            {
                probeAt = 0.2f;
                if (planks) { slopeTo = Vector2.zero; levelTo = 0; }
                else if (Physics.Raycast(at + Vector3.up * 0.45f, Vector3.down, out var hit, 2, Ground, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.7f && hit.transform != root)
                {
                    slopeTo = new Vector2(-hit.normal.x, -hit.normal.z) / hit.normal.y;
                    levelTo = Mathf.Clamp(hit.point.y - at.y, -0.4f, 0.3f);
                }
                if (fresh) { slope = slopeTo; level = levelTo; }
            }
            slope = Vector2.Lerp(slope, slopeTo, Follow(7, dt));
            level = Mathf.Lerp(level, levelTo, Follow(9, dt));
            lie = Quaternion.FromToRotation(Vector3.up, new Vector3(-(cos * slope.x - sin * slope.y), 1, -(sin * slope.x + cos * slope.y)));

            bool begins = now.time >= 0 && (played < 0 || now.move != playing || now.time < played);
            if (begins || now.time < 0 && played >= 0) { before = shown; mix = fresh ? 0 : 1; if (begins) side = Next() < 0.25f ? side : -side; if (begins && reel.side != 0 && (now.move == CreatureMove.Hit || now.move == CreatureMove.Die || now.move == CreatureMove.Down)) side = reel.side; }
            played = now.time;
            playing = now.move;
            return begins;
        }

        /// Hands and feet: which are on the ground and where the others go. High: how far they are lifted. Hover: how long they wait before they are put down.
        protected void Gait(float dt, in Pose p, int first, float grounded, float beat, float high, float hover = 0)
        {
            bool was = walking;
            walking = speed > (was ? 0.15f : 0.3f);
            if (walking) phase = Mathf.Repeat(phase + beat * dt, 1);
            int up = 0;
            for (int i = first; i < 4; i++) if (paws[i].up) up++;
            Vector3 way = ToWorld(velocity);
            for (int i = 0; i < 4; i++)
            {
                ref var paw = ref paws[i];
                float free = i == ArmL ? p.armL.free : i == ArmR ? p.armR.free : i == LegL ? p.legL.free : p.legR.free;
                Vector3 home = last + ToWorld(paw.home), goal = home;
                float toes = yaw + Side(i) * (i < 2 ? 14 : 20) * (walking ? 0.5f : 1) + paw.splay;
                if (fresh || i < first || free > 0.6f)
                {
                    // In the air: when it comes back, it is put down below.
                    paw.at = home + way * (walking ? 0.3f * grounded / beat : 0);
                    paw.at.y = Floor(paw.at);
                    paw.yaw = toes; paw.lift = 0; paw.up = false; paw.roll = 0.3f;
                    continue;
                }
                float q = 0.3f;
                if (walking)
                {
                    float at = Mathf.Repeat(phase + paw.offset, 1);
                    if (at >= grounded)
                    {
                        float part = (at - grounded) / (1 - grounded);
                        if (!paw.up && part < 0.6f) Lift(ref paw, 0.3f);
                        if (paw.up) paw.part = Mathf.Max(paw.part, part);
                    }
                    else if (paw.up) paw.part += dt / 0.08f;
                    else if ((paw.at - home).sqrMagnitude > 0.65f * size * size) Lift(ref paw, 0.15f);
                    float left = Mathf.Max(0, 1 - paw.part) * (1 - grounded) / beat;
                    goal = home + way * (left + 0.47f * grounded / beat);
                    toes += Mathf.Clamp(turning * left, -40, 40);
                    q = Mathf.Clamp01(at / grounded);
                }
                else if (paw.up) paw.part += dt / paw.time;
                else
                {
                    Vector3 wrong = paw.at - home;
                    float far = (Mathf.Abs(wrong.x) + Mathf.Abs(wrong.z)) / (0.13f * size) + Mathf.Abs(Mathf.DeltaAngle(paw.yaw, toes)) / 38;
                    if (far > 1 && up < (first == 0 ? 2 : 1) && !paws[i ^ 1].up) { Lift(ref paw, Mathf.Lerp(0.3f, 0.12f, (far - 1) * 0.5f)); up++; }
                }
                if (paw.up)
                {
                    float t = Mathf.Min(1, paw.part), e = Ease(0, 1 - 0.3f * hover, t);
                    paw.at = Vector3.LerpUnclamped(paw.from, goal, e);
                    paw.at.y = Floor(paw.at);
                    paw.yaw = paw.fromYaw + Mathf.DeltaAngle(paw.fromYaw, toes) * e;
                    paw.lift = (walking ? high : high * 0.6f) * Mathf.Sin(Mathf.Pow(t, 0.8f - 0.15f * hover) * Mathf.PI);
                    q = 1 - e;
                    if (t >= 1) { paw.up = false; paw.lift = 0; }
                }
                else paw.at.y = Mathf.Lerp(paw.at.y, Floor(paw.at), Follow(10, dt));
                paw.roll = Mathf.Lerp(paw.roll, q, Follow(30, dt));
            }
        }

        static void Lift(ref Paw paw, float time) { paw.up = true; paw.from = paw.at; paw.fromYaw = paw.yaw; paw.part = 0; paw.time = time; }

        /// Turns the gaze to a place or a direction.
        protected void Gaze(float dt, bool looks, Vector2 otherwise, float quick, float widest)
        {
            Vector2 to = otherwise;
            if (looks)
            {
                Vector3 d = target - (chest + chestTurn * m.neck);
                float around = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(around) > 140 && around * look.x < 0) around = Mathf.Sign(look.x) * 180;
                to = new Vector2(Mathf.Clamp(around, -widest, widest), Mathf.Clamp(-Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg, -50, 45));
            }
            float h = Mathf.Min(dt, 0.04f);
            lookSpeed += ((to - look) * (quick * quick) - 1.8f * quick * lookSpeed) * h;
            look += lookSpeed * h;
        }

        /// Puts all bones into the pose. Follows: how much the trunk lies along the slope.
        protected void Show(float dt, ref Pose p, float follows, float solePitch, float palmPitch)
        {
            if (mix > 0) { p.To(before, Ease(0, 1, mix)); mix -= dt / (softly ? 0.5f : 0.17f); if (mix <= 0) softly = false; }
            shown = p;
            if (duck > 0) { p.hips.y *= 1 - 0.24f * duck; p.chestTurn.x += 13 * duck; p.head.x -= 12 * duck; }
            if (hurt != Hurt.None) Pain(ref p, dt);
            reel.Step(dt);
            bool struck = reel.Busy;
            if (struck) GiveWay(ref p);
            var along = follows >= 1 ? lie : Quaternion.SlerpUnclamped(Quaternion.identity, lie, follows);
            hipsTurn = along * Turn(p.hipTurn, p.hipSpin);
            chestTurn = along * Turn(p.chestTurn, p.chestSpin);
            if (struck) { hipsTurn = Reel.Turn(reel.hips.at, 55) * hipsTurn; chestTurn = Reel.Turn(reel.chest.at, 80) * chestTurn; }
            hips = p.hips;
            hips.y += Rise(hips);

            // Feet and hands on the ground first: the hips go only as high as the legs reach.
            float low = 0;
            Stand(LegL, solePitch, out var ankleL, out var soleL);
            Stand(LegR, solePitch, out var ankleR, out var soleR);
            if (p.legL.free < 0.5f && !paws[LegL].up) low = Mathf.Max(low, TooHigh(LegL, ankleL));
            if (p.legR.free < 0.5f && !paws[LegR].up) low = Mathf.Max(low, TooHigh(LegR, ankleR));
            stretch = Mathf.Lerp(stretch, low, Follow(26, dt));
            hips.y -= stretch;

            var waistTurn = Quaternion.SlerpUnclamped(hipsTurn, chestTurn, 0.5f);
            chest = hips + hipsTurn * new Vector3(0, m.low, 0) + waistTurn * new Vector3(0, m.high, 0);
            bones[Hips].SetLocalPositionAndRotation(hips, hipsTurn);
            bones[Waist].localRotation = Quaternion.Inverse(hipsTurn) * waistTurn;
            bones[Chest].localRotation = Quaternion.Inverse(waistTurn) * chestTurn;

            // The head turns against the chest only as far as a neck allows, and that is too far.
            var toHead = Quaternion.Inverse(chestTurn) * Quaternion.Euler(look.y * p.gaze + p.head.x, look.x * p.gaze + p.head.y, 0) * Quaternion.Euler(0, 0, p.head.z);
            toHead = Quaternion.RotateTowards(Quaternion.identity, toHead, 135);
            if (struck) toHead = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(chestTurn) * Reel.Turn(reel.head.at, 75) * chestTurn * toHead, 130);
            if (p.loose > 0) toHead = Quaternion.SlerpUnclamped(toHead, Quaternion.Euler(p.head.x, p.head.y, p.head.z), p.loose);
            var third = Quaternion.SlerpUnclamped(Quaternion.identity, toHead, 0.36f);
            var half = Quaternion.SlerpUnclamped(Quaternion.identity, toHead, 0.72f);
            bones[Neck].localRotation = third;
            bones[Nape].localRotation = Quaternion.Inverse(third) * half;
            bones[Head].localRotation = Quaternion.Inverse(half) * toHead;
            bones[Jaw].localRotation = Quaternion.Euler(p.jaw, 0, 0);
            headTurn = chestTurn * toHead;

            Stand(ArmL, palmPitch, out var wristL, out var palmL);
            Stand(ArmR, palmPitch, out var wristR, out var palmR);
            Bend(ArmL, p.armL, wristL, palmL);
            Bend(ArmR, p.armR, wristR, palmR);
            Bend(LegL, p.legL, ankleL, soleL);
            Bend(LegR, p.legR, ankleR, soleR);
        }

        /// What a blow does to the pose: the whole body is pushed, a knee buckles, an arm flies up or hangs, a hurt leg limps.
        void GiveWay(ref Pose p)
        {
            float left = Mathf.Max(0, reel.knees.at.x), right = Mathf.Max(0, reel.knees.at.y), round = phase * Mathf.PI * 2, height = m.hips * 0.27f;
            p.hips += reel.shift.at;
            float limp = moving * (reel.lameL * Mathf.Max(0, Mathf.Sin(round)) + reel.lameR * Mathf.Max(0, -Mathf.Sin(round)));
            p.hips.y = Mathf.Max(0.1f, p.hips.y - height * Mathf.Min(1.3f, left + right) - 0.09f * limp);
            p.hips.x += 0.09f * (right - left);
            p.chestTurn.x += 13 * limp;
            p.hipTurn.z += 7 * moving * (reel.lameL * Mathf.Max(0, Mathf.Sin(round)) - reel.lameR * Mathf.Max(0, -Mathf.Sin(round)));
            Fling(ref p.armL, ArmL, reel.armL.at, played < 0 ? reel.slackL : 0);
            Fling(ref p.armR, ArmR, reel.armR.at, played < 0 ? reel.slackR : 0);
        }

        void Fling(ref Limb arm, int limb, Vector3 thrown, float slack)
        {
            float much = thrown.magnitude;
            if (arm.free < 0.5f)
            {
                // It stood on that hand: it comes off the ground, and a hurt one is held against the chest.
                float k = Mathf.Clamp01(Mathf.Max(much * 3.5f, slack * 3));
                if (k > 0.05f) arm.To(new Limb(Side(limb) * 0.2f, -0.2f, 0.26f, Side(limb), 0.4f, -0.5f, 40, 50), k * 0.95f);
            }
            else if (slack > 0) arm.To(new Limb(Side(limb) * 0.23f, -(m.upper + m.fore) * 0.94f, 0.05f, Side(limb), 0.1f, -0.8f, 8, 24), 0.85f * Mathf.Min(1, slack * 5));
            arm.at += thrown;
        }

        /// Where the wrist or ankle of a paw on the ground is. It rolls over its knuckles, which do not move.
        void Stand(int limb, float pitch, out Vector3 joint, out Quaternion turn)
        {
            ref var paw = ref paws[limb];
            Vector3 at = ToBody(paw.at - last);
            at.y += paw.lift + 0.022f;
            turn = Quaternion.Euler(0, Mathf.DeltaAngle(yaw, paw.yaw), 0) * Quaternion.Euler(-pitch * Mathf.Lerp(1.25f, 0.5f, paw.roll) + (paw.up ? paw.lift * 90 : 0), 0, 0);
            joint = at + turn * new Vector3(0, limb < 2 ? m.palm : m.sole, 0);
        }

        float TooHigh(int limb, Vector3 ankle)
        {
            var offset = m.leg; offset.x *= Side(limb);
            Vector3 d = hips + hipsTurn * offset - ankle;
            float most = m.thigh + m.shin - 0.004f;
            return d.y - Mathf.Sqrt(Mathf.Max(0.04f, most * most - d.x * d.x - d.z * d.z));
        }

        void Bend(int limb, in Limb p, Vector3 joint, Quaternion palm)
        {
            bool arm = limb < 2;
            var offset = arm ? m.shoulder : m.leg; offset.x *= Side(limb);
            var above = arm ? chestTurn : hipsTurn;
            Vector3 from = (arm ? chest : hips) + above * offset, to = joint;
            if (p.free > 0)
            {
                Vector3 held = (arm ? chest : hips) + p.at;
                held.y = Mathf.Max(held.y, Rise(held) + 0.05f);
                to = Vector3.LerpUnclamped(joint, held, p.free);
            }
            Fold(from, to, arm ? m.upper : m.thigh, arm ? m.fore : m.shin, p.bend, arm ? -1 : 1, out var upper, out var lower);
            var hand = lower * Quaternion.Euler(p.wrist, 0, 0);
            var claws = Quaternion.Euler(p.curl, 0, 0);
            if (p.free < 1)
            {
                // Fingers lie flat on the ground, and hang down when the hand is lifted.
                ref var paw = ref paws[limb];
                hand = Quaternion.SlerpUnclamped(palm, hand, p.free);
                var flat = Quaternion.Inverse(palm) * lie * Quaternion.Euler(0, Mathf.DeltaAngle(yaw, paw.yaw), 0) * Quaternion.Euler(-86 + Mathf.Min(1, paw.lift * 12) * 45, 0, 0);
                claws = Quaternion.SlerpUnclamped(flat, claws, p.free);
            }
            int first = First(limb);
            bones[first].localRotation = Quaternion.Inverse(above) * upper;
            bones[first + 1].localRotation = Quaternion.Inverse(upper) * lower;
            bones[first + 2].localRotation = Quaternion.Inverse(lower) * hand;
            bones[first + 3].localRotation = claws;
        }

        /// Bends a limb of two parts so that its end reaches a place, its middle towards the hint. Front: 1 for knees, -1 for elbows.
        static void Fold(Vector3 from, Vector3 to, float a, float b, Vector3 hint, float front, out Quaternion upper, out Quaternion lower)
        {
            Vector3 way = to - from;
            float far = way.magnitude;
            way = far > 0.001f ? way / far : Vector3.down;
            far = Mathf.Clamp(far, Mathf.Abs(a - b) + 0.05f, (a + b) * 0.999f);
            Vector3 aside = hint - way * Vector3.Dot(hint, way);
            float length = aside.magnitude;
            aside = length > 0.001f ? aside / length : Vector3.Cross(way, Vector3.right).normalized;
            float c = Mathf.Clamp((a * a + far * far - b * b) / (2 * a * far), -1, 1), s = Mathf.Sqrt(1 - c * c);
            Vector3 first = way * c + aside * s, second = (way * far - first * a) / b;
            float c2 = Vector3.Dot(second, way), s2 = Vector3.Dot(second, aside);
            upper = Quaternion.LookRotation((aside * c - way * s) * front, -first);
            lower = Quaternion.LookRotation((aside * c2 - way * s2) * front, -second);
        }
    }
}
