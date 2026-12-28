using UnityEngine;

namespace ProtectTheKing
{
    /// Moves the bones of one figure: feet that stay where they are put, two-part limbs, balance, gaze, gestures and small habits.
    /// Works in the space of the figure (feet at the origin, z ahead) and touches each bone once per step.
    sealed partial class FigureMotion
    {
        /// Hand and elbow as seen from the chest; aim is where a held thing points, as seen from the body. No aim: the hand hangs naturally.
        struct Arm
        {
            public Vector3 hand, elbow, aim;
            public Arm(float x, float y, float z, float ex, float ey, float ez, float ax = 0, float ay = 0, float az = 0)
            { hand = new Vector3(x, y, z); elbow = new Vector3(ex, ey, ez); aim = new Vector3(ax, ay, az); }
            public void To(in Arm other, float k) { hand = Vector3.LerpUnclamped(hand, other.hand, k); elbow = Vector3.LerpUnclamped(elbow, other.elbow, k); aim = Vector3.LerpUnclamped(aim, other.aim, k); }
        }

        struct Pose
        {
            public Arm right, left;
            public Vector3 spine, neck, shift, touch, touchAim; // touch: a place for the right hand as seen from the body
            public Vector2 look;
            public float touching, looking, drop, shrug, split, heel, shield, loose; // loose: the second hand lets go of gun or axe

            public void To(in Pose other, float k)
            {
                right.To(other.right, k); left.To(other.left, k);
                spine = Vector3.LerpUnclamped(spine, other.spine, k); neck = Vector3.LerpUnclamped(neck, other.neck, k); shift = Vector3.LerpUnclamped(shift, other.shift, k);
                touch = Vector3.LerpUnclamped(touch, other.touch, k); touchAim = Vector3.LerpUnclamped(touchAim, other.touchAim, k); look = Vector2.LerpUnclamped(look, other.look, k);
                touching = Mathf.Lerp(touching, other.touching, k); looking = Mathf.Lerp(looking, other.looking, k); drop = Mathf.Lerp(drop, other.drop, k); shrug = Mathf.Lerp(shrug, other.shrug, k);
                split = Mathf.Lerp(split, other.split, k); heel = Mathf.Lerp(heel, other.heel, k); shield = Mathf.Lerp(shield, other.shield, k); loose = Mathf.Lerp(loose, other.loose, k);
            }
        }

        struct Foot
        {
            public Vector3 at, from; // in the world
            public float yaw, fromYaw, part, time, lift, pitch, height; // height of the ground it steps on
            public bool up, felt;
        }

        /// A weight on a spring.
        struct Spring
        {
            public float at, speed;
            public void Pull(float to, float stiff, float damp, float dt) { dt = Mathf.Min(dt, 0.045f); speed += ((to - at) * stiff - speed * damp) * dt; at += speed * dt; }
            public void Set(float value) { at = value; speed = 0; }
        }

        /// Small habits, numbered after the gestures.
        const int OverShoulder = 60, ShiftGrip = 61, Shoulders = 62, Thump = 63, Headgear = 64, Warm = 65, Peer = 66, NeckRoll = 67, Listen = 68, Stamp = 69, Flick = 70, None = -1;
        const float Rad = Mathf.Deg2Rad, StandHigh = 0.935f;
        static readonly Vector3 HiltFromHips = Bone.Sheath - Bone.Rest[Bone.Hips];

        readonly Transform root, frame, flame;
        readonly Transform[] bones;
        readonly bool king, enemy, shielded, sheathed, torch, scout, outer, banner, bearer, archer, gunner, axeman, rider, coachman;
        readonly float size, own, tempo, width, seed;
        float longer, armful, bounce, rolling, toesOut, stoop; // his own way of walking
        readonly int bad; // the leg that limps when he is hurt
        uint dice;

        readonly Foot[] feet = new Foot[2]; // left, right
        Vector3 last, velocity, slow, butt;
        Vector2 slope;
        float clock, yaw, pointYaw, sin, cos, turning, speed, moving, run, phase, grounded = 0.6f, beat, wary, crouch, stretch;
        float gazeYaw, gazeSpeed, gazePitch, chestYaw, chestSpeed, glanceAt, glanceYaw, glancePitch, wantYaw;
        float weight, weightTo, weightAt, ahead, habitAt, actTime, actLength, actFade, flip = 1, mix, drawn, fallen;
        int act = None, swing;
        float jog, grade, floor, behind, turnTo, turnSpeed, turnPause, tired;
        bool walking, planted, ready, inHand, jogs, steps;
        Pose before, shown;
        Spring cloakPitch, cloakRoll, hemPitch, hangPitch, hangRoll;
        // Results of a step, used by the next parts of it.
        Vector3 hips, chest;
        Quaternion hipsTurn, chestTurn;

        public bool LooksAt;
        public Vector3 Target;
        public Stance Stance;
        /// 0 to 1: how badly he limps.
        public float Lame;
        /// Feels the real ground under every step. Only for those near the eye.
        public bool Feels;

        Quaternion seatTurn = Quaternion.identity;
        Vector3 seat;
        bool sits, astride;

        /// The seat as seen from the feet of the figure, in metres, and how it is turned and tilted.
        public void Sit(Vector3 place, bool rides, Quaternion turn) { if (!sits) ready = false; sits = true; seat = place / size; astride = rides; seatTurn = turn; }
        public void GetUp() { sits = false; ready = false; }

        public FigureMotion(Transform root, Transform frame, Transform[] bones, Transform flame, Role role, Duty duty, int man)
        {
            this.root = root; this.frame = frame; this.bones = bones; this.flame = flame;
            king = role == Role.King; enemy = role == Role.Enemy; coachman = role == Role.Coachman;
            bool guard = role == Role.Guard;
            shielded = FigureBody.HasShield(role, duty); sheathed = FigureBody.Sheathed(role, duty);
            torch = guard && duty == Duty.Torch; scout = guard && duty == Duty.Scout; outer = guard && (duty == Duty.Outer || duty == Duty.Halberd); banner = guard && (duty == Duty.Banner || duty == Duty.Monk);
            archer = guard && duty == Duty.Archer; gunner = guard && (duty == Duty.Gunner || duty == Duty.Crossbow); axeman = guard && duty == Duty.Axeman; rider = guard && duty == Duty.Rider;
            bearer = torch || scout || banner;
            if (guard) Learn(duty);
            size = frame.localScale.y;
            dice = (uint)(man * 7919 + (int)role * 104729 + (int)duty * 1299709 + (enemy ? root.GetInstanceID() : 0)) | 1;
            for (int i = 0; i < 4; i++) Next();
            own = Next(0.9f, 1.12f); tempo = Next(0.93f, 1.07f); width = Next(0.85f, 1.25f); seed = Next(0, 100);
            phase = Next(0, 1); clock = seed; habitAt = clock + Next(2, 9);
            // The armoured roll from side to side, scouts and archers step out lightly.
            bool heavy = guard && (duty == Duty.Shield || duty == Duty.Axeman), light = scout || archer;
            longer = Next(0.93f, 1.07f) * (heavy ? 0.95f : light ? 1.04f : king ? 0.93f : 1);
            armful = Next(0.7f, 1.25f) * (heavy ? 0.85f : 1); bounce = Next(0.75f, 1.3f) * (heavy ? 0.8f : light ? 1.2f : 1); rolling = Next(0.7f, 1.3f) * (heavy ? 1.4f : light ? 0.8f : 1);
            toesOut = Next(2, 10); stoop = Next(-1.5f, 3.5f); bad = Next() < 0.5f ? 0 : 1;
            Folk(role, man);
            weaponAt = bones[Bone.Weapon].localPosition; weaponTurn = bones[Bone.Weapon].localRotation;
        }

        internal bool Strained => run > 0.2f || Lame > 0.5f;
        internal Vector3 Velocity => velocity;
        internal string State => (walking ? "walk" : steps ? "turns" : "stands") + " " + Mathf.RoundToInt(velocity.magnitude * 2) / 2f + (Mathf.Abs(turning) > 40 ? " turning" : "");

        internal const float Ball = 0.115f;
        internal bool Stands(int foot) => !feet[foot].up && feet[foot].pitch >= 0;

        float Next() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return (dice & 0xFFFFFF) / 16777216f; }
        float Next(float from, float to) => from + (to - from) * Next();
        static float Ease(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3 - 2 * t); }
        static float Follow(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
        Vector3 ToBody(Vector3 v) => new Vector3(cos * v.x - sin * v.z, v.y, sin * v.x + cos * v.z) / size;
        Vector3 ToWorld(float x, float z) => new Vector3(cos * x + sin * z, 0, cos * z - sin * x) * size;
        Vector3 ToWorld(float yaw, float x, float z) { float s = Mathf.Sin(yaw * Rad), c = Mathf.Cos(yaw * Rad); return new Vector3(c * x + s * z, 0, c * z - s * x) * size; }

        public void Play(Gesture gesture)
        {
            if (gesture == Gesture.Attack) swing = (swing + 1 + (Next() < 0.4f ? 1 : 0)) % 4;
            Begin((int)gesture, Figure.Length(gesture));
        }

        void Begin(int what, float length)
        {
            if (act != None) { before = shown; mix = 1; }
            act = what;
            actTime = 0;
            actLength = length;
            flip = Next() < 0.5f ? -1 : 1;
            pointYaw = 0;
        }

        /// Gestures go on although nobody sees them.
        public void Skip(float dt) { ToilOn(dt); if (act != None && (actTime += dt) > actLength) act = None; ready = false; }

        // ---------------------------------------------------------------- One step

        public void Step(float dt, float fallen, float slopeBehind)
        {
            if (dt <= 0) return;
            this.fallen = fallen;
            Travel(dt);
            Gait(dt);
            if (sits) StaySeated();
            float wanted = toil != Labour.None ? 0 : Stance == Stance.Wary ? 1 : Stance == Stance.Crouched ? 0.35f : 0;
            wary = Mathf.MoveTowards(wary, fallen > 0 ? 0 : wanted, dt * 3.2f);
            crouch = Mathf.MoveTowards(crouch, Stance == Stance.Crouched && fallen <= 0 ? 1 : 0, dt * 2.2f);

            if (act != None && (actTime += dt) > actLength) { act = None; habitAt = clock + Next(4, 14); }
            Again();
            Habits(dt);
            var p = Usual(dt);
            if (folk) Manner(ref p);
            if (act != None) Perform(ref p);
            if (mix > 0) { p.To(before, Ease(0, 1, mix)); mix -= dt / 0.16f; }
            shown = p;
            if (toil != Labour.None || toilK > 0 || stowed > 0) Toiling(ref p, dt);
            if (revel != Revel.None || revelK > 0 || joinL > 0 || joinR > 0) Reveling(ref p, dt);

            Feet(dt, p);
            Gaze(dt, p);
            Trunk(dt, p);
            Arms(dt, p);
            frame.localRotation = Quaternion.Euler(slopeBehind * Ease(0.3f, 0.9f, fallen), Mathf.DeltaAngle(root.eulerAngles.y, yaw), 0);
        }

        /// Reads how the figure really moves.
        void Travel(float dt)
        {
            Vector3 at = root.position, f = root.forward;
            float heading = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            Vector3 moved = at - last;
            last = at;
            clock += dt * tempo;
            if (!ready || moved.sqrMagnitude > 4)
            {
                yaw = heading;
                sin = Mathf.Sin(yaw * Rad); cos = Mathf.Cos(yaw * Rad);
                velocity = slow = Vector3.zero;
                turning = 0;
                cloakPitch.Set(3); hemPitch.Set(3); cloakRoll.Set(0); hangPitch.Set(0); hangRoll.Set(0);
                for (int i = 0; i < 2; i++) feet[i] = new Foot { at = at + ToWorld((i * 2 - 1) * 0.1f, 0), yaw = yaw };
                for (int i = 0; i < 2; i++) feet[i].height = at.y;
                walking = planted = steps = false;
                stretch = floor = behind = 0;
                ready = true;
            }
            else
            {
                velocity = Vector3.Lerp(velocity, moved / dt, Follow(14, dt));
                slow = Vector3.Lerp(slow, velocity, Follow(4, dt));
                float before = yaw, off = Mathf.DeltaAngle(yaw, heading), wide = Mathf.Abs(off);
                if (walking) { yaw += off * Follow(9, dt); steps = false; }
                else if (wary > 0.4f || act != None && act <= (int)Gesture.Reload && act != (int)Gesture.Point && act != (int)Gesture.LookAround) { yaw += off * Follow(8, dt); steps = false; }
                else if (steps)
                {
                    yaw = Mathf.MoveTowardsAngle(yaw, turnTo, dt * turnSpeed * (wide > 60 ? 1.7f : 1));
                    if (Mathf.Abs(Mathf.DeltaAngle(yaw, turnTo)) < 0.5f) { steps = false; turnPause = clock + (wide > 40 ? 0 : Next(0.05f, 0.35f)); }
                }
                else if (wide > 13 && clock > turnPause)
                {
                    // Nobody spins: the head goes first, then he turns with a few steps.
                    steps = true;
                    turnTo = yaw + Mathf.Sign(off) * Mathf.Min(wide, Next(34, 80));
                    turnSpeed = Next(95, 160);
                }
                off = Mathf.DeltaAngle(yaw, heading);
                if (Mathf.Abs(off) > 72) yaw = heading - Mathf.Sign(off) * 72;
                behind = Mathf.Lerp(behind, Mathf.DeltaAngle(yaw, heading), Follow(12, dt));
                turning = Mathf.Lerp(turning, Mathf.DeltaAngle(before, yaw) / dt, Follow(9, dt));
                sin = Mathf.Sin(yaw * Rad); cos = Mathf.Cos(yaw * Rad);
            }
            float level = Mathf.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z);
            speed = level / size;
            if (level > 0.6f)
            {
                float climb = Mathf.Clamp(velocity.y / level, -0.6f, 0.6f) / level;
                slope = Vector2.Lerp(slope, new Vector2(velocity.x, velocity.z) * climb, Follow(6, dt));
            }
            moving = Mathf.Lerp(moving, Mathf.Clamp01(speed / 0.9f), Follow(12, dt));
            run = king ? Mathf.InverseLerp(2.8f, 5.2f, speed) : Mathf.InverseLerp(2.4f, 4.6f, speed);
            jogs = speed > (jogs ? 2.4f : 2.7f);
            jog = Mathf.MoveTowards(jog, jogs ? 1 : 0, dt * 3.5f);
            grade = Mathf.Clamp(slope.x * sin + slope.y * cos, -0.6f, 0.6f) * moving;
            tired = Mathf.Clamp01(Mathf.PerlinNoise(clock * 0.012f, seed) * 2 - 0.9f) * (king || outer ? 0.6f : 1);
        }

        /// Who sits is carried: his legs are still, and he turns with what carries him.
        void StaySeated()
        {
            // Who rides turns and tilts with the back of his horse.
            float aside = seatTurn.eulerAngles.y;
            yaw = root.eulerAngles.y + aside;
            var back = Quaternion.Inverse(Quaternion.Euler(0, aside, 0));
            place = back * seat;
            tilt = back * seatTurn;
            sin = Mathf.Sin(yaw * Rad); cos = Mathf.Cos(yaw * Rad);
            speed = moving = run = jog = turning = behind = grade = floor = 0;
            slope = Vector2.zero;
            for (int i = 0; i < 2; i++) feet[i] = new Foot { at = last + ToWorld((i * 2 - 1) * 0.1f, 0), yaw = yaw };
        }

        Vector3 place;
        Quaternion tilt = Quaternion.identity;

        float Ground(Vector3 at) => last.y + slope.x * (at.x - last.x) + slope.y * (at.z - last.z);

        /// The height of what a foot will really step on.
        float Feel(Vector3 at)
        {
            float plain = Ground(at);
            if (!Feels || !Physics.Raycast(new Vector3(at.x, plain + 0.5f, at.z), Vector3.down, out var hit, 0.9f, ~(1 << 2), QueryTriggerInteraction.Ignore) || hit.collider is CharacterController || hit.normal.y < 0.6f || Mathf.Abs(hit.point.y - plain) > 0.26f) return plain;
            return hit.point.y;
        }

        // ---------------------------------------------------------------- Feet

        void Feet(float dt, in Pose p)
        {
            bool was = walking;
            walking = fallen <= 0 && speed > (was ? 0.2f : 0.35f);
            grounded = Mathf.Lerp(0.63f - 0.013f * speed, Mathf.Clamp(0.46f - 0.027f * speed, 0.26f, 0.4f), jog);
            // Both the length and the number of his steps grow with the speed. Short steps uphill, careful ones downhill, tired or hurt.
            float stride = Mathf.Lerp(0.72f + 0.5f * speed, 1.05f + 0.42f * speed, jog) * longer * StrideShare * (1 - 0.2f * crouch) * (1 - 0.6f * Mathf.Max(0, grade) - 0.5f * Mathf.Max(0, -grade)) * (1 - 0.07f * tired - 0.16f * Lame);
            beat = Mathf.Max(0.55f, speed / stride);
            if (walking && !was)
            {
                // The foot that is further behind, or already in the air, goes first.
                Vector3 way = velocity;
                int first = feet[0].up ? 0 : feet[1].up ? 1 : Vector3.Dot(feet[0].at - feet[1].at, way) < 0 ? 0 : 1;
                phase = grounded + (feet[first].up ? feet[first].part * (1 - grounded) : 0) + first * 0.5f;
            }
            if (walking) phase = Mathf.Repeat(phase + beat * dt, 1);

            for (int i = 0; i < 2 && !sits; i++)
            {
                float side = i * 2 - 1, at = Mathf.Repeat(phase + i * 0.5f + (i == bad ? 0.07f * Lame : 0), 1), tilt = 0;
                ref var foot = ref feet[i];
                float apart = walking ? Mathf.Lerp(0.075f * (0.7f + 0.3f * width), 0.045f, jog) + 0.02f * wary + 0.03f * careful : 0.105f * width + 0.05f * wary + 0.03f * crouch;
                float along = walking ? 0 : side * -(p.split + 0.1f * wary + 0.12f * crouch) + (i == 0 ? ahead : -ahead) * (1 - wary);
                float relaxed = walking ? 0 : Mathf.Max(0, -side * weight) * (1 - wary) * (1 - p.heel);
                float x = side * (apart + relaxed * 0.03f), z = along + relaxed * 0.05f;
                if (toilSoft > 0 && !walking) { x = Mathf.Lerp(x, stanceX[i], toilSoft); z = Mathf.Lerp(z, stanceZ[i], toilSoft); }
                if (danceSoft > 0 && !walking) { x = Mathf.Lerp(x, danceX[i], danceSoft); z = Mathf.Lerp(z, danceZ[i], danceSoft); }
                float facing = steps ? Mathf.MoveTowardsAngle(yaw, turnTo, 55) : yaw;
                Vector3 home = last + ToWorld(facing, x, z), goal = home;
                float toes = facing + side * (walking ? toesOut * (1 - 0.6f * jog) : 11 + relaxed * 14);
                if (walking)
                {
                    if (at >= grounded)
                    {
                        float part = (at - grounded) / (1 - grounded);
                        if (!foot.up && part < 0.6f) Lift(ref foot, 0.3f);
                        if (foot.up) foot.part = Mathf.Max(foot.part, part);
                    }
                    else if (foot.up) foot.part += dt / 0.1f;
                    else if ((foot.at - home).sqrMagnitude > 0.85f * 0.85f * size * size) Lift(ref foot, 0.2f);
                    float left = Mathf.Max(0, 1 - foot.part) * (1 - grounded) / beat;
                    float turn = Mathf.Clamp(turning * (left + 0.3f * grounded / beat), -45, 45);
                    goal = last + ToWorld(yaw + turn, x, z) + Level(velocity) * (left + Mathf.Lerp(0.42f, 0.38f, jog) * grounded / beat);
                    toes += turn;
                }
                else if (foot.up) foot.part += dt / foot.time;
                else if (fallen <= 0)
                {
                    ref var other = ref feet[1 - i];
                    float wrong = Wrong(foot, home, toes);
                    if (!other.up && wrong > 1)
                    {
                        float hurry = Mathf.Clamp01((wrong - 1.2f) / 2.5f);
                        Lift(ref foot, Mathf.Lerp(steps ? 0.33f : 0.42f, 0.17f, hurry) / tempo);
                    }
                }

                if (foot.up)
                {
                    float t = Mathf.Min(1, foot.part), e = t * t * (3 - 2 * t);
                    float high = walking ? Mathf.Lerp((0.06f + 0.012f * speed) * (0.8f + 0.2f * bounce) * (1 - 0.4f * Mathf.Max(tired * 0.5f, i == bad ? Lame : 0)), 0.13f + 0.024f * speed, jog) * (king ? 0.85f : 1) + 0.04f * crouch + 0.1f * Mathf.Max(0, grade) : 0.055f;
                    if (!foot.felt) { foot.height = Ground(goal); if (t > 0.35f) { foot.felt = true; foot.height = Feel(goal); } }
                    foot.at = Vector3.LerpUnclamped(foot.from, goal, e);
                    foot.at.y = Mathf.Lerp(foot.from.y, foot.height, e);
                    foot.yaw = foot.fromYaw + Mathf.DeltaAngle(foot.fromYaw, toes) * e;
                    foot.lift = high * Mathf.Sin(Mathf.Pow(t, 0.85f) * Mathf.PI);
                    float push = Mathf.Lerp(PushOff, 54, jog) + 26 * run * Ease(0, 0.3f, t);
                    tilt = walking ? Mathf.Lerp(push, Mathf.Lerp(-19, -3, jog) * (1 - crouch), Ease(0.1f, 0.88f, t)) * moving : 16 * Mathf.Sin(t * Mathf.PI);
                    if (t >= 1) { foot.up = false; foot.lift = 0; }
                }
                else
                {
                    foot.lift = 0;
                    foot.at.y = Mathf.Clamp(foot.at.y, Ground(foot.at) - 0.3f, Ground(foot.at) + 0.3f);
                    if (walking)
                    {
                        float q = at / grounded;
                        tilt = (Mathf.Lerp(-19, -3, jog) * (1 - crouch) * (1 - Ease(0, 0.17f, q)) + Mathf.Lerp(PushOff, 54, jog) * Ease(0.56f, 1, q)) * moving;
                        // Turns on the ball of the foot when the body turns far away from it.
                        float off = Mathf.DeltaAngle(foot.yaw, toes);
                        if (Mathf.Abs(off) > 35)
                        {
                            float next = foot.yaw + off - Mathf.Sign(off) * 35;
                            foot.at += ToWorld(foot.yaw, 0, Ball) - ToWorld(next, 0, Ball);
                            foot.yaw = next;
                        }
                    }
                    else if (i == (toilK > 0 ? rear : 1)) tilt = p.heel * 58;
                }
                foot.pitch = Mathf.Lerp(foot.pitch, tilt, Follow(28, dt));
            }
        }

        const float PushOff = 46;

        float Wrong(in Foot foot, Vector3 home, float toes) => Level(foot.at - home).magnitude / (0.1f * size) + Mathf.Abs(Mathf.DeltaAngle(foot.yaw, toes)) / 40;
        static Vector3 Level(Vector3 v) => new Vector3(v.x, 0, v.z);
        static void Lift(ref Foot foot, float time) { foot.up = true; foot.felt = false; foot.from = foot.at; foot.fromYaw = foot.yaw; foot.part = 0; foot.time = time; }

        // ---------------------------------------------------------------- Looking

        void Gaze(float dt, in Pose p)
        {
            Vector2 to;
            if (LooksAt)
            {
                Vector3 d = ToBody(Target - last) - new Vector3(0, 1.6f - 0.4f * crouch, 0);
                float side = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(side) > 140 && side * wantYaw < 0) side = Mathf.Sign(wantYaw) * 140; // does not flip behind his back
                wantYaw = side;
                to = new Vector2(Mathf.Clamp(side, -108, 108), Mathf.Clamp(-Mathf.Atan2(d.y, Mathf.Sqrt(d.x * d.x + d.z * d.z)) * Mathf.Rad2Deg, -45, 50));
            }
            else
            {
                if (clock > glanceAt) Glance();
                to = new Vector2(Mathf.Clamp(glanceYaw * (1 - Mathf.Min(1, Mathf.Abs(behind) / 25)) + behind * 1.1f, -88, 88), glancePitch + 6 * tired * moving + 9 * Mathf.Max(0, -grade));
            }
            to = Vector2.Lerp(to, p.look, p.looking);
            if (fallen > 0) to = Vector2.Lerp(to, new Vector2(28 * flip, 0), Mathf.Min(1, fallen * 2));
            float quick = 8 + 4 * wary, h = Mathf.Min(dt, 0.045f);
            gazeSpeed += ((to.x - gazeYaw) * quick * quick - 2 * quick * gazeSpeed) * h;
            gazeSpeed = Mathf.Clamp(gazeSpeed, -420, 420);
            gazeYaw += gazeSpeed * dt;
            gazePitch = Mathf.Lerp(gazePitch, to.y, Follow(7, dt));
            // The chest comes after the head and not as far.
            float follow = Mathf.Clamp(to.x * Mathf.Lerp(0.45f, 0.3f, moving), -46, 46);
            if (Mathf.Abs(to.x) < 15) follow = 0;
            follow = Mathf.Clamp(follow + behind * 0.25f, -46, 46);
            chestSpeed += ((follow - chestYaw) * 16 - 8 * chestSpeed) * h;
            chestYaw += chestSpeed * dt;
        }

        void Glance()
        {
            float r = Next(), wide;
            if (coachman) { wide = r < 0.45f ? 10 : r < 0.85f ? 45 : 80; glanceAt = clock + Next(0.8f, r < 0.45f ? 4 : 2.2f); }
            else
            if (wary > 0.5f) { wide = moving > 0.5f ? 60 : 88; glanceAt = clock + (king ? Next(0.35f, 0.9f) : Next(0.7f, 1.9f)); }
            else if (moving > 0.5f)
            {
                wide = outer ? 72 : scout ? 58 : r < 0.6f ? 12 : king ? 50 : 40;
                glanceAt = clock + (outer || scout ? Next(0.8f, 2.4f) : Next(1, 3.5f));
            }
            else { wide = r < 0.5f ? 24 : r < 0.85f ? 60 : 88; glanceAt = clock + Next(1.1f, 4.2f); }
            float to = Next(-wide, wide);
            // Rather to the other side than to the same place again.
            if (Mathf.Abs(to - glanceYaw) < wide * 0.3f) to = -to;
            glanceYaw = to;
            glancePitch = Next(-7, 9) + (moving > 0.5f && r < 0.3f ? 8 : 0);
        }

        // ---------------------------------------------------------------- What he does when nothing is asked of him

        void Habits(float dt)
        {
            if (clock > weightAt)
            {
                weightAt = clock + Next(3, 9);
                weightTo = weightTo > 0 ? Next(-1, -0.5f) : Next(0.5f, 1);
                ahead = Next(-0.1f, 0.1f);
            }
            weight = Mathf.Lerp(weight, weightTo, Follow(2.2f, dt));
            if (act != None || clock < habitAt || fallen > 0 || toil != Labour.None || revel != Revel.None) return;
            habitAt = clock + Next(5, 15);
            if (folk) { Pastime(); return; }
            if (wary > 0.3f || crouch > 0.3f) return;
            if (coachman && sits)
            {
                float what = Next();
                habitAt = clock + Next(3, 11);
                if (what < 0.55f) Begin(Flick, Next(0.7f, 1.3f)); else if (what < 0.72f) Begin(OverShoulder, Next(1.6f, 2.6f)); else if (what < 0.86f) Begin(Shoulders, 1.9f); else Begin(NeckRoll, 2.4f);
                return;
            }
            bool free = sheathed && !inHand;
            if (walking)
            {
                // Only what goes with walking.
                float r = Next();
                if (r < 0.3f) Begin(OverShoulder, 1.7f); else if (r < 0.5f) Begin(ShiftGrip, 1.1f); else if (r < 0.6f && free) Begin(Headgear, 1.7f);
                return;
            }
            switch ((int)(Next() * 10))
            {
                case 0: Begin(OverShoulder, Next(2, 3)); break;
                case 1: Begin(ShiftGrip, 1.2f); break;
                case 2: Begin(Shoulders, 1.9f); break;
                case 3: if (outer || banner) Begin(Thump, 1.4f); else Begin(NeckRoll, 2.4f); break;
                case 4: if (free) Begin(Headgear, 1.9f); else Begin(ShiftGrip, 1.2f); break;
                case 5: if (free && !king) Begin(Warm, 3); else Begin(Shoulders, 1.9f); break;
                case 6: if (free) Begin(Peer, 3.2f); else Begin(OverShoulder, Next(2, 3)); break;
                case 7: Begin(NeckRoll, 2.4f); break;
                case 8: Begin(Listen, 2.6f); break;
                default: if (king) Begin(OverShoulder, 2.5f); else Begin(Stamp, 1.6f); break;
            }
        }

        /// How he holds himself: his duty, his stance and the swing of his walk.
        Pose Usual(float dt)
        {
            var p = new Pose { touchAim = Vector3.forward };
            float breath = Mathf.Sin(clock * 1.55f), wave = Mathf.Cos(phase * Mathf.PI * 2 - 0.38f) * moving, calm = Mathf.Sin(clock * 0.73f) * (1 - moving), W = wary * (1 - 0.35f * run);
            float reach = Mathf.Lerp(Mathf.Lerp(0.09f, 0.18f, (speed - 0.6f) / 1.6f), 0.24f, run) * armful * armsNow * (king ? 0.8f : enemy ? 1.2f : 1) * (1 - 0.3f * tired), up = run * 0.2f + moving * 0.02f;
            float front = Mathf.Max(0, wave), rear = Mathf.Max(0, -wave);
            p.shrug = breath * 0.004f + 0.012f * wary;
            p.spine = new Vector3(1.5f + stoop + 4 * tired + breath * (0.7f + 0.9f * run) + 7 * wary + 21 * crouch + (enemy ? 15 : 0), 0, 0);
            p.drop = 0.055f * wary + 0.17f * crouch + (enemy ? 0.05f : 0);

            // Hanging arms that swing against the legs.
            var right = new Arm(0.245f - 0.045f * front, -0.405f + up + 0.085f * front + 0.02f * rear, 0.04f + wave * reach + run * 0.13f, 0.4f, -0.1f, -1);
            var left = new Arm(-0.245f + 0.045f * rear, -0.405f + up + 0.085f * rear + 0.02f * front, 0.04f - wave * reach + run * 0.13f, -0.4f, -0.1f, -1);
            right.hand.x += calm * 0.006f; left.hand.z += calm * 0.012f;

            if (king)
            {
                // One hand on his sword while he stands; ducked with raised hands when afraid.
                left.To(new Arm(-0.25f, -0.235f, 0.12f, -0.9f, -0.1f, -0.7f, 0, -0.35f, 0.9f), 0.85f * (1 - moving));
                right.To(new Arm(0.13f, 0.02f + calm * 0.02f, 0.3f, 0.7f, -1, 0, 0, 1, 0), W);
                left.To(new Arm(-0.15f, 0.1f, 0.27f, -0.7f, -1, 0, 0, 1, 0), W);
                p.drop += 0.035f * W;
                p.spine.x += 11 * W;
            }
            else if (enemy)
            {
                right.To(new Arm(0.3f, -0.3f + 0.03f * wave, 0.14f + wave * 0.08f, 0.8f, 0, -0.8f, 0.1f, -0.3f + 0.1f * wave, 1), 1);
                left.To(new Arm(-0.27f, -0.3f, 0.2f - wave * 0.14f, -0.9f, 0, -0.6f), 0.7f);
                right.To(new Arm(0.33f, 0.14f + breath * 0.012f, 0.16f + wave * 0.05f, 1, -0.5f, -0.4f, -0.1f, 0.85f, -0.15f), W);
                left.To(new Arm(-0.24f, -0.04f - breath * 0.012f, 0.38f, -1, -0.5f, 0), W);
            }
            else
            {
                if (outer)
                {
                    // The spear stands beside him, swings along like a staff, or points ahead.
                    right.To(new Arm(0.31f, -0.25f, 0.2f, 0.9f, -0.3f, -0.6f, 0.03f, 1, 0.05f), 1);
                    right.To(new Arm(0.27f, -0.16f + 0.02f * wave, 0.13f + wave * 0.09f, 0.6f, -0.3f, -0.9f, 0, 0.88f, 0.42f + 0.1f * wave), moving);
                    right.To(new Arm(0.25f, -0.16f + breath * 0.006f, 0.1f + wave * 0.03f, 0.7f, -0.2f, -1, -0.07f, 0.1f, 1), W);
                }
                else if (rider)
                {
                    // The lance stands upright in its rest, or comes down.
                    right.To(new Arm(0.32f, -0.2f + breath * 0.004f, 0.16f, 0.9f, -0.4f, -0.6f, 0.05f, 1, 0.12f), 1);
                    right.To(new Arm(0.31f, -0.05f, 0.08f, 0.9f, -0.2f, -0.9f, -0.04f, 0.12f, 1), W * 0.85f);
                }
                else if (gunner)
                {
                    // The musket across the chest, or ready before him.
                    right.To(new Arm(0.2f, -0.24f + 0.01f * wave, 0.2f, 0.8f, -0.5f, -0.6f, -0.62f, 0.72f, 0.22f), 1);
                    right.To(new Arm(0.2f, -0.06f + breath * 0.006f, 0.16f, 0.9f, -0.5f, -0.5f, -0.18f, 0.16f, 1), W);
                }
                else if (axeman)
                {
                    // The long axe over his shoulder, or held with both hands.
                    right.To(new Arm(0.17f, -0.02f + 0.012f * wave, 0.27f, 0.9f, -0.8f, -0.1f, 0.18f, 0.72f, -0.68f), 1);
                    right.To(new Arm(0.16f, -0.08f + breath * 0.008f, 0.33f, 0.9f, -0.6f, -0.1f, 0.35f, 0.85f, 0.25f), W);
                }
                else if (!sheathed && !folk)
                    right.To(new Arm(0.27f, -0.36f + up * 0.6f, 0.07f + wave * reach * 0.5f + run * 0.1f, 0.2f, 0, -1, 0.06f, -0.5f + 0.12f * wave + 0.4f * run, 0.86f), 1);
                if (!outer && !rider && !gunner && !axeman && !folk && (inHand || !sheathed))
                    right.To(new Arm(0.25f, -0.1f + breath * 0.008f, 0.29f + wave * 0.04f, 0.9f, -0.6f, -0.3f, -0.2f, 0.72f, 0.6f), sheathed ? Mathf.Max(W, 0.6f) : W);

                if (shielded)
                {
                    left.To(new Arm(-0.29f, -0.33f + up * 0.7f, 0.07f - wave * reach * 0.4f + run * 0.12f, -0.6f, 0, -1), 1);
                    left.To(new Arm(-0.12f, 0.0f - breath * 0.006f, 0.33f - wave * 0.02f, -0.9f, -0.7f, -0.1f), W);
                    p.shield = Mathf.Max(W, 0.12f + 0.2f * run);
                }
                else if (torch)
                {
                    left.To(new Arm(-0.27f, 0.23f + calm * 0.012f + 0.015f * wave, 0.27f - wave * 0.03f, -0.8f, -1, -0.1f, -0.1f - calm * 0.04f, 1, 0.24f + 0.05f * wave), 1);
                    left.To(new Arm(-0.29f, 0.36f, 0.33f, -0.8f, -1, 0, -0.12f, 0.9f, 0.45f), W);
                }
                else if (scout)
                {
                    left.To(new Arm(-0.25f, 0.0f + calm * 0.01f, 0.3f - wave * 0.04f, -0.8f, -1, -0.2f, -0.12f, 0.72f, 0.75f), 1);
                    left.To(new Arm(-0.27f, 0.12f, 0.37f, -0.8f, -1, 0, -0.1f, 0.75f, 0.7f), W * (1 - crouch));
                    left.To(new Arm(-0.24f, -0.06f, 0.4f, -0.9f, -0.8f, 0, -0.05f, 0.55f, 0.85f), crouch);
                }
                else if (archer)
                {
                    // The bow hangs at his side, or is held ready before him.
                    left.To(new Arm(-0.29f, -0.33f + up * 0.6f, 0.08f - wave * reach * 0.5f, -0.6f, 0, -1, -0.05f, 0.45f, 0.9f), 1);
                    left.To(new Arm(-0.2f, -0.02f + breath * 0.006f, 0.42f, -0.9f, -0.6f, -0.1f, 0.35f, 0.95f, 0.05f), W);
                }
                else if (banner)
                {
                    left.To(new Arm(-0.26f, -0.15f, 0.25f, -0.8f, -0.8f, -0.3f, 0.02f, 1, 0.02f), 1);
                    left.To(new Arm(-0.2f, -0.06f + 0.012f * wave, 0.27f, -0.8f, -0.8f, -0.3f, 0.04f, 1, 0.1f + 0.02f * wave), Mathf.Max(moving, W));
                }
            }
            if (coachman && sits)
            {
                // Both fists before him, never quite level; they give with the mouths of the horses and with the jolts of the road.
                float level = Mathf.Min(1, velocity.magnitude * 0.6f), pull = Mathf.Sin(clock * 5.3f) * 0.012f * level, play = (Mathf.PerlinNoise(clock * 0.5f, seed) - 0.5f) * 0.09f;
                right = new Arm(0.115f, -0.23f + pull + play, 0.31f - pull, 0.7f, -0.9f, -0.5f, -0.05f, -0.16f, 1);
                left = new Arm(-0.12f, -0.245f - pull * 0.7f - play * 0.6f, 0.33f + pull, -0.7f, -0.9f, -0.5f, 0.05f, -0.16f, 1);
                p.spine += new Vector3(8 + 2.5f * (Mathf.PerlinNoise(clock * 1.9f, seed) - 0.5f) * 2 * level, 0, 5 * (Mathf.PerlinNoise(seed, clock * 1.3f) - 0.5f) * level);
                p.shrug += 0.008f;
            }
            Carry(ref p, ref right, ref left, W);
            if (drummer || alchemist) Keep(ref p, ref right, ref left, W, dt);
            p.right = right;
            p.left = left;
            return p;
        }

        // ---------------------------------------------------------------- Gestures and habits

        void Perform(ref Pose p)
        {
            float t = actTime, l = actLength, k = Ease(0, 0.35f, t) * (1 - Ease(l - 0.4f, l, t)), s, still = 1 - moving;
            bool light = torch || scout;
            var hand = Vector3.zero;
            switch (act)
            {
                case (int)Gesture.Attack: Attack(ref p, t, l); break;
                case (int)Gesture.Shoot: Shoot(ref p, t, l); break;
                case (int)Gesture.Reload: if (bolter) Span(ref p, t, l); else Reload(ref p, t, l); break;
                case (int)Gesture.Throw: Throw(ref p, t, l); break;
                case (int)Gesture.Bless: Bless(ref p, t, l); break;

                case (int)Gesture.Block:
                    k = Ease(0, 0.11f, t) * (1 - Ease(l - 0.3f, l, t));
                    s = Ease(0.1f, 0.16f, t) * (1 - Ease(0.18f, 0.45f, t)); // the blow lands
                    if (shielded) { p.left.To(new Arm(-0.07f, 0.16f - 0.03f * s, 0.4f - 0.12f * s, -1, -0.6f, 0), k); p.shield = Mathf.Lerp(p.shield, 1, k); }
                    else p.right.To(new Arm(0.1f, 0.24f, 0.38f - 0.1f * s, 1, -0.6f, 0, -0.95f, 0.35f, 0.1f), k);
                    p.drop += 0.09f * k;
                    p.spine += new Vector3(6 - 16 * s, 12, 0) * k;
                    p.shift.z -= 0.07f * s;
                    p.split += 0.1f * k;
                    break;

                case (int)Gesture.Hit:
                    k = Ease(0, 0.07f, t) * (1 - Ease(0.12f, l, t));
                    p.spine += new Vector3(-17, 20 * flip, 10 * flip) * k;
                    p.neck += new Vector3(-10, -14 * flip, 12 * flip) * k;
                    p.shift += new Vector3(0.05f * flip, 0, -0.09f) * k;
                    p.drop += 0.07f * k;
                    p.shrug += 0.03f * k;
                    p.right.hand += new Vector3(0.07f, 0.1f, 0.05f) * k;
                    p.left.hand += new Vector3(-0.07f, 0.12f, 0.05f) * k;
                    break;

                case (int)Gesture.Point:
                {
                    if (LooksAt) pointYaw = gazeYaw; else { p.look = Vector2.zero; p.looking = k; }
                    float around = Mathf.Clamp(pointYaw - chestYaw, -50, 60), nudge = Mathf.Sin(Mathf.Clamp01((t - 0.4f) / 0.5f) * Mathf.PI) * 0.04f;
                    var way = Quaternion.Euler(0, around, 0);
                    hand = new Vector3(0.2f, 0.2f, 0) + way * new Vector3(0, 0.03f, 0.55f + nudge);
                    if (outer || rider) hand = new Vector3(0.22f, 0.02f, 0) + way * new Vector3(0, 0, 0.42f + nudge);
                    p.right.To(new Arm { hand = hand, elbow = new Vector3(0.6f, -1, -0.2f), aim = Quaternion.Euler(0, pointYaw, 0) * new Vector3(0, outer || rider ? 0.12f : sheathed && !inHand ? 0.9f : 0.15f, outer || rider || !sheathed || inHand ? 1 : 0.1f) }, k);
                    p.spine += new Vector3(4, -14, 0) * k;
                    break;
                }

                case (int)Gesture.Salute:
                    if (sheathed && !inHand) p.right.To(new Arm(-0.03f, 0.13f, 0.235f, 1, -0.5f, 0.1f, 0, 1, 0.1f), k);
                    else if (outer || rider || gunner || axeman) p.right.To(new Arm(0.2f, 0.02f, 0.34f, 0.8f, -1, -0.2f, 0, 1, 0), k);
                    else p.right.To(new Arm(0.05f, 0.14f, 0.3f, 1, -0.8f, 0, 0, 1, 0.02f), k);
                    p.spine.x += 9 * k;
                    p.neck.x += 15 * Ease(0.3f, 0.6f, t) * (1 - Ease(l - 0.55f, l - 0.2f, t));
                    p.looking = k;
                    break;

                case (int)Gesture.Cheer:
                    s = Mathf.Sin(t * 10.5f);
                    p.right.To(new Arm(0.29f, 0.6f + 0.09f * s, 0.12f, 1, -0.3f, 0.2f, 0.05f, 1, 0.15f), k);
                    if (king || bearer) p.left.To(new Arm(-0.24f, (banner ? 0.3f : 0.55f) - 0.09f * s, 0.14f, -1, -0.3f, 0.2f, -0.05f, 1, 0.1f), k);
                    else if (shielded) p.left.To(new Arm(-0.3f, 0.25f - 0.06f * s, 0.25f, -1, -0.6f, 0), k * 0.8f);
                    p.spine.x -= 9 * k;
                    p.neck.x -= 9 * k;
                    p.drop += (0.03f - 0.035f * s) * k;
                    break;

                case (int)Gesture.LookAround:
                    k = Ease(0, 0.3f, t) * (1 - Ease(l - 0.45f, l, t));
                    s = Ease(0.2f, 0.9f, t) - 2 * Ease(1.25f, 2.35f, t) + Ease(l - 0.5f, l, t);
                    p.look = new Vector2(82 * s * flip, 3 + 3 * Mathf.Sin(t * 3));
                    p.looking = k;
                    p.spine += new Vector3(6, 0, 0) * k;
                    p.drop += 0.03f * k;
                    if (sheathed && !inHand && !king) Shade(ref p, k * Ease(0.1f, 0.6f, t));
                    break;

                case (int)Gesture.Kneel:
                    k = Ease(0, 0.6f, t) * (1 - Ease(l - 0.65f, l, t)) * still;
                    p.drop = Mathf.Lerp(p.drop, 0.43f, k);
                    p.split = 0.34f * Ease(0, 0.15f, t) * (1 - Ease(l - 0.5f, l - 0.3f, t)) * still;
                    p.heel = k;
                    p.spine.x = Mathf.Lerp(p.spine.x, 24, k);
                    p.look = new Vector2(16 * Mathf.Sin(t * 2.1f) * flip, 42);
                    p.looking = k;
                    p.touch = new Vector3(0.12f + 0.06f * Mathf.Sin(t * 2.6f), 0.1f, 0.42f + 0.04f * Mathf.Cos(t * 3.3f));
                    p.touchAim = new Vector3(0, 0.15f, 1);
                    if (outer) { p.right.To(new Arm(0.32f, 0.02f, 0.22f, 0.9f, -0.5f, -0.4f, 0, 1, 0.05f), k); p.touching = 0; }
                    else p.touching = k;
                    if (light) p.left.To(new Arm(-0.24f, -0.02f, 0.4f, -1, -0.6f, 0, -0.1f, 0.75f, 0.6f), k);
                    break;

                case (int)Gesture.Beckon:
                    s = Mathf.Sin(t * 8.5f - 1) * 0.5f + 0.5f;
                    if (outer) p.right.To(new Arm(0.3f, 0.18f + 0.14f * s, 0.22f, 1, -0.7f, 0, 0, 1, 0.35f - 0.5f * s), k);
                    else p.right.To(new Arm(0.27f - 0.03f * s, 0.14f + 0.29f * s, 0.5f - 0.36f * s, 1, -0.75f, 0.1f, 0, 0.6f, 0.3f), k);
                    p.spine += new Vector3(-3 * s, -8, 0) * k;
                    p.neck += new Vector3(-7 * s, 0, 5) * k;
                    break;

                case (int)Gesture.RaiseLight:
                    k = Ease(0, 0.5f, t) * (1 - Ease(l - 0.55f, l, t));
                    s = Mathf.Sin(Ease(0.35f, l - 0.4f, t) * Mathf.PI * 2) * flip;
                    if (light || banner) p.left.To(new Arm(-0.2f + 0.14f * s, banner ? 0.2f : 0.55f, 0.24f, -1, -0.5f, 0.3f, 0.35f * s, 1, 0.2f), k);
                    else p.right.To(new Arm(0.16f + 0.18f * s, 0.5f, 0.24f, 1, -0.5f, 0.3f, 0.3f * s, 1, 0.2f), k);
                    p.look = new Vector2(58 * s, -4);
                    p.looking = k;
                    p.spine += new Vector3(-3, 0, -5) * k;
                    p.shrug += 0.015f * k;
                    break;

                // Signs for the commander.
                case (int)Gesture.Nod:
                    s = Ease(0.08f, 0.3f, t) * (1 - Ease(0.34f, 0.56f, t)) + 0.55f * Ease(0.56f, 0.7f, t) * (1 - Ease(0.74f, 1, t));
                    p.neck.x += 21 * s;
                    p.spine.x += 7 * s;
                    p.shrug -= 0.008f * s;
                    break;
                case (int)Gesture.Halt: // the flat hand before him: no further
                    s = Ease(0.35f, 0.5f, t) * (1 - Ease(0.5f, 0.75f, t)); // it stops with a small jerk
                    Free(ref p, new Arm(0.2f, 0.19f + 0.02f * s, 0.46f + 0.05f * s, 0.9f, -1, -0.1f, 0, 1, -0.12f), k);
                    p.neck += new Vector3(4, 7 * Mathf.Sin(t * 5.5f), 0) * k;
                    p.spine.x -= 3 * k;
                    p.split += 0.08f * k * still;
                    break;
                case (int)Gesture.Wave: // in a wide bow over his head, with the light if he has one
                    s = Mathf.Sin(t * 5.6f);
                    if (light) p.left.To(new Arm(-0.41f - 0.15f * s, 0.57f - 0.07f * Mathf.Abs(s), 0.12f, -1, -0.4f, 0.2f, -0.55f * s, 1, 0.12f), k);
                    else Free(ref p, new Arm(0.41f + 0.15f * s, 0.57f - 0.07f * Mathf.Abs(s), 0.1f, 1, -0.4f, 0.2f, 0.55f * s, 1, 0.1f), k);
                    p.spine += new Vector3(-5, 0, (light ? 4 : -4) * s) * k;
                    p.neck.x -= 5 * k;
                    break;
                case (int)Gesture.Hush: // a finger on his lips, then the hand presses the air down
                    s = Ease(1.05f, 1.35f, t);
                    var lips = new Arm(0.035f, 0.32f, 0.22f, 1, -0.9f, 0.1f, 0, 1, -0.15f);
                    lips.To(new Arm(0.2f, -0.02f - 0.05f * Mathf.Sin((t - 1.3f) * 9), 0.4f, 1, -0.5f, -0.1f, 0, 0.1f, 1), s);
                    Free(ref p, lips, k);
                    p.spine.x += 9 * k;
                    p.drop += 0.05f * k;
                    p.neck.x += 5 * k;
                    break;
                case (int)Gesture.Bandage: // both hands wind the linen round and round
                    k = Ease(0, 0.45f, t) * (1 - Ease(l - 0.5f, l, t));
                    s = t * 7.5f;
                    if (!(outer || rider || gunner || axeman)) p.right.To(new Arm(0.08f + 0.06f * Mathf.Sin(s), -0.05f + 0.06f * Mathf.Cos(s), 0.43f + 0.03f * Mathf.Sin(s), 0.8f, -0.9f, -0.1f, -0.5f, 0.2f, 1), k);
                    if (!light && !shielded && !archer && !banner) { p.left.To(new Arm(-0.09f - 0.05f * Mathf.Sin(s), -0.07f - 0.05f * Mathf.Cos(s), 0.42f, -0.8f, -0.9f, -0.1f, 0.5f, 0.2f, 1), k); p.loose = Mathf.Max(p.loose, k); }
                    p.spine.x += 15 * k;
                    p.drop += 0.1f * k;
                    p.look = new Vector2(4 * Mathf.Sin(t * 1.7f), 24);
                    p.looking = 0.85f * k;
                    break;

                // Habits.
                case OverShoulder:
                    p.look = new Vector2(100 * flip, 2);
                    p.looking = k;
                    p.spine.y += 14 * flip * k * still;
                    break;
                case ShiftGrip:
                    s = Mathf.Sin(Mathf.Clamp01(t / l) * Mathf.PI);
                    p.right.hand += new Vector3(0, 0.055f * Mathf.Sin(t / l * Mathf.PI * 2), 0.05f * s);
                    if (!sheathed && !outer) p.right.aim += new Vector3(0, 0.35f * s, 0);
                    p.left.hand += new Vector3(0, 0.045f * s, 0.03f * s);
                    p.look = new Vector2(20, 26);
                    p.looking = moving > 0.5f ? 0 : 0.7f * k;
                    break;
                case Shoulders:
                    s = t * Mathf.PI * 2 / (l * 0.5f);
                    p.shrug += (0.02f - 0.022f * Mathf.Cos(s)) * k;
                    p.spine += new Vector3(-5 * Mathf.Sin(s), 0, 3 * flip) * k;
                    p.neck += new Vector3(0, 0, -8 * flip) * k;
                    break;
                case Thump: // lifts the pole and plants it again
                    s = Ease(0.1f, 0.5f, t) * (1 - Ease(0.6f, 0.72f, t));
                    if (outer) p.right.hand.y += 0.12f * s; else p.left.hand.y += 0.1f * s;
                    p.spine.x -= 3 * s;
                    p.neck.x -= 5 * s;
                    p.drop += 0.02f * Ease(0.68f, 0.76f, t) * (1 - Ease(0.8f, 1.1f, t));
                    break;
                case Headgear:
                    p.right.To(new Arm(0.155f, 0.47f + 0.012f * Mathf.Sin(t * 9), 0.1f, 1, -0.4f, 0.2f, 0, 0.5f, -1), k);
                    p.neck += new Vector3(7, 0, -7 + 4 * Mathf.Sin(t * 9)) * k;
                    break;
                case Warm: // breathes into his hand
                    p.right.To(new Arm(0.03f, 0.33f + 0.008f * Mathf.Sin(t * 14), 0.215f, 1, -0.9f, 0.1f, 0, 0.7f, -0.7f), k);
                    p.neck.x += 14 * k;
                    p.shrug += 0.022f * k;
                    p.looking = 0.6f * k;
                    break;
                case Peer:
                    p.look = new Vector2(45 * flip * Mathf.Cos(t * 1.5f), 0);
                    p.looking = k;
                    p.spine.x += 7 * k;
                    Shade(ref p, k);
                    break;
                case NeckRoll:
                    s = t / l * Mathf.PI * 2;
                    p.neck += new Vector3(10 * Mathf.Sin(s), 0, 17 * Mathf.Sin(s * 1.5f) * flip) * k;
                    break;
                case Listen: // stands quite still, head turned aside
                    p.look = new Vector2(52 * flip, -5);
                    p.looking = k;
                    p.neck.z += 11 * flip * k;
                    p.spine.x += 5 * k;
                    break;
                case Flick: // the reins snap on the backs of the horses, once or twice
                    s = Mathf.Sin(Mathf.Clamp01(t / l) * Mathf.PI * (l > 1 ? 4 : 2));
                    p.right.hand += new Vector3(0, 0.11f * s, 0.05f * s) * k;
                    p.left.hand += new Vector3(0, 0.09f * s, 0.04f * s) * k;
                    p.right.aim.y += 0.5f * s * k; p.left.aim.y += 0.5f * s * k;
                    p.spine.x += 4 * s * k;
                    p.look = new Vector2(6 * flip, 10);
                    p.looking = 0.8f * k;
                    break;
                case Stamp:
                    s = Mathf.Abs(Mathf.Sin(t / l * Mathf.PI * 3));
                    if (!walking && s > 0.5f) { ref var foot = ref feet[(int)(t / l * 3) % 2]; if (!foot.up && !feet[1 - (int)(t / l * 3) % 2].up) Lift(ref foot, 0.3f); }
                    p.shrug += 0.015f * k;
                    p.drop += 0.015f * s * k;
                    break;
                default: Trade(ref p, t, l); break;
            }
        }

        /// A sign with the hand that carries nothing: the left one of those who hold spear, gun or axe in the right.
        void Free(ref Pose p, in Arm arm, float k)
        {
            if (!(outer || rider || gunner || axeman)) { p.right.To(arm, k); return; }
            var other = arm;
            other.hand.x = -other.hand.x; other.elbow.x = -other.elbow.x; other.aim.x = -other.aim.x;
            p.left.To(other, k);
            p.loose = Mathf.Max(p.loose, k);
        }

        /// The right hand above the eyes; it goes along with the head.
        void Shade(ref Pose p, float k)
        {
            float around = Mathf.Clamp((gazeYaw - chestYaw) * 0.9f, -28, 62);
            k *= 1 - Ease(22, 50, chestYaw - gazeYaw); // the arm does not reach across his face
            var way = Quaternion.Euler(0, around, 0);
            p.right.To(new Arm { hand = new Vector3(0, 0.5f, 0.02f) + way * new Vector3(0.075f, 0, 0.165f), elbow = new Vector3(1, -0.35f, 0.25f), aim = way * new Vector3(0.1f, 0, -1) }, k);
        }

        /// Draws the bow to his cheek and lets go, or raises the gun and is thrown back by the shot. Impact time: 0.95 s.
        void Shoot(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.35f, t) * (1 - Ease(l - 0.4f, l, t)), draw = Ease(0.35f, 0.85f, t), shot = Ease(0.94f, 0.99f, t), kick = shot * (1 - Ease(1, 1.4f, t)) * (bolter ? 0.35f : 1);
            float up = LooksAt ? Mathf.Clamp(-gazePitch * Rad, -0.5f, 0.5f) : 0;
            if (archer)
            {
                p.left.To(new Arm(-0.44f, 0.2f + up * 0.5f, 0.46f, -0.9f, -0.5f, 0, 0.12f, 1, -up), k);
                p.right.To(new Arm(Mathf.Lerp(-0.27f, 0.07f, draw) + 0.08f * kick, 0.21f + up * 0.3f, Mathf.Lerp(0.3f, 0.06f, draw) - 0.05f * kick, 1, 0.05f, -0.3f, -0.2f, 0.2f, 1), k);
                p.spine += new Vector3(-2, 30, 0) * k;
                p.split += 0.14f * k;
            }
            else
            {
                p.right.To(new Arm(0.12f, 0.17f + up * 0.2f + 0.05f * kick, 0.12f - 0.1f * kick, 1, -0.5f, -0.2f, -0.04f, up + 0.28f * kick, 1), k);
                p.spine += new Vector3(3 - 11 * kick, 16, 0) * k;
                p.neck += new Vector3(2, 0, -9) * k;
                p.split += 0.16f * k;
                p.shift.z -= 0.05f * kick;
            }
            p.drop += 0.03f * k;
        }

        /// Stands the gun before him and rams powder and ball down with the other hand.
        void Reload(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.4f, t) * (1 - Ease(l - 0.45f, l, t));
            p.right.To(new Arm(0.1f, -0.36f, 0.3f, 0.9f, -0.2f, -0.6f, -0.1f, 1, 0.12f), k);
            p.look = new Vector2(-6, 26);
            p.looking = 0.8f * k;
            p.spine.x += 7 * k;
        }

        void Attack(ref Pose p, float t, float l)
        {
            float k = Ease(0, 0.17f, t) * (1 - Ease(0.52f, l, t)), hit = Ease(0.19f, 0.36f, t), arc = Mathf.Sin(hit * Mathf.PI) * 0.16f, turn;
            Arm from = default, to = default;
            turn = 0;
            if (Hew(ref from, ref to, ref turn, ref arc)) { }
            else if (rider)
            {
                // The lance comes down past the neck of the horse.
                from = new Arm(0.3f, 0.2f, -0.2f, 1, 0.1f, -0.5f, -0.05f, -0.1f, 1);
                to = new Arm(0.2f, 0.0f, 0.52f, 1, -0.6f, 0, swing % 2 * -0.16f, -0.42f, 1);
                turn = -30;
                arc = 0;
            }
            else if (outer)
            {
                // Thrusts: straight, from above, and low.
                int way = swing % 3;
                from = way == 1 ? new Arm(0.3f, 0.32f, -0.14f, 1, 0, -0.3f, -0.06f, -0.15f, 1) : new Arm(0.27f, way == 0 ? -0.05f : -0.24f, -0.2f, 0.9f, 0.2f, -0.8f, -0.06f, way == 0 ? 0.08f : 0.16f, 1);
                to = way == 1 ? new Arm(0.12f, 0.2f, 0.58f, 1, -0.6f, 0, -0.04f, -0.3f, 1) : new Arm(0.1f, way == 0 ? 0.08f : -0.1f, 0.6f, 0.8f, -1, 0, -0.03f, way == 0 ? 0 : 0.14f, 1);
                turn = -34;
                arc = 0;
            }
            else
                switch (swing)
                {
                    case 0: // from above
                        from = new Arm(0.24f, 0.46f, -0.04f, 1, 0.1f, 0.1f, 0.1f, 0.55f, -0.85f);
                        to = new Arm(0.04f, -0.16f, 0.5f, 0.8f, -0.8f, -0.2f, -0.05f, -0.35f, 1);
                        turn = -26; break;
                    case 1: // from the right
                        from = new Arm(0.45f, 0.2f, -0.1f, 1, -0.2f, -0.6f, 0.65f, 0.5f, -0.5f);
                        to = new Arm(-0.16f, -0.04f, 0.42f, 0.7f, -0.8f, 0.1f, -0.8f, -0.12f, 0.6f);
                        turn = -46; break;
                    case 2: // back from the left
                        from = new Arm(-0.14f, 0.16f, 0.22f, 0.8f, -0.4f, 0.5f, -0.85f, 0.4f, -0.2f);
                        to = new Arm(0.4f, 0.02f, 0.38f, 0.8f, -0.8f, -0.2f, 0.85f, -0.05f, 0.55f);
                        turn = 40; break;
                    default: // a stab
                        from = new Arm(0.29f, -0.1f, -0.12f, 0.8f, 0, -1, -0.05f, 0.1f, 1);
                        to = new Arm(0.08f, 0.1f, 0.6f, 0.8f, -1, 0, -0.03f, 0.03f, 1);
                        turn = -34; arc = 0; break;
                }
            from.To(to, hit);
            from.hand.z += arc;
            if (from.aim.sqrMagnitude < 0.16f) from.aim = new Vector3(from.aim.x, from.aim.y, 0.4f);
            p.right.To(from, k);
            p.spine += new Vector3(Mathf.Lerp(-9, 15, hit), Mathf.Lerp(-turn * 0.55f, turn * 0.6f, hit), 0) * k;
            p.shift.z += Mathf.Lerp(-0.05f, 0.11f, hit) * k;
            p.drop += Mathf.Lerp(0.02f, 0.09f, hit) * k;
            p.split += 0.16f * k;
            if (shielded) p.left.To(new Arm(-0.24f, -0.06f, 0.26f - 0.14f * hit, -1, -0.5f, -0.3f), k * 0.8f);
        }

        // ---------------------------------------------------------------- Body and legs

        void Trunk(float dt, in Pose p)
        {
            float round = phase * Mathf.PI * 2, forth = Mathf.Cos(round) * moving, over = Mathf.Cos(round - grounded * Mathf.PI) * moving, bob = Mathf.Cos(2 * round - grounded * Mathf.PI * 2) * moving;
            float stand = (1 - moving) * (1 - wary) * weight, dignity = king ? 0.55f : 1;
            Vector3 push = ToBody(velocity - slow);
            float limp = Lame * Mathf.Cos(round - grounded * Mathf.PI + bad * Mathf.PI) * moving; // 1: he stands on the bad leg
            float lean = Mathf.Clamp(push.z * 5.5f, -11, 13) + (run * 7 + jog * 2 + speed * 0.5f) * dignity + (grade > 0 ? 30 : 14) * grade + 3 * Lame, tip = Mathf.Clamp(-turning * speed * 0.028f, -9, 9) - Mathf.Clamp(push.x * 3, -6, 6);
            float pelvisYaw = (5 + 1.9f * Mathf.Min(speed, 3)) * forth * dignity, roll = -4.6f * over * rolling + 4 * stand + limp * (bad * 2 - 1) * -5, swayX = -0.026f * over * rolling * (1 - 0.6f * jog) + 0.045f * stand;

            hipsTurn = Quaternion.Euler(lean * 0.4f + p.spine.x * 0.35f, pelvisYaw + chestYaw * 0.35f + p.spine.y * 0.35f, roll + tip * 0.5f);
            chestTurn = Quaternion.Euler(lean + p.spine.x, chestYaw + p.spine.y - (5 + 1.6f * Mathf.Min(speed, 4)) * Mathf.Cos(round - 0.2f) * moving * armful * dignity, tip - roll * 0.7f + p.spine.z - limp * (bad * 2 - 1) * 4);
            float high = StandHigh - moving * (0.02f + 0.015f * run) + bob * Mathf.Lerp(0.017f, -0.036f, jog) * bounce - p.drop - 0.03f * Mathf.Max(0, limp) - 0.09f * Mathf.Max(0, -grade) - 0.012f * Mathf.Clamp(-push.z, 0, 3);
            floor = Mathf.Lerp(floor, Mathf.Clamp((feet[0].height + feet[1].height) / 2 - last.y, -0.25f, 0.25f) / size, Follow(8, dt));
            high += floor * (1 - fallen);
            hips = new Vector3(swayX + p.shift.x - tip * 0.004f, high, p.shift.z + (lean - p.spine.x * 0.45f) * 0.0045f);
            var headTurn = Quaternion.Euler(gazePitch + p.neck.x + 2, gazeYaw + p.neck.y, tip * 0.4f + p.neck.z);

            // Where the ankles are, and how low the hips must be for the legs to reach.
            Ankle(0, out var ankleL, out var footL);
            Ankle(1, out var ankleR, out var footR);
            float low = Mathf.Min(feet[0].up ? 9 : Highest(ankleL, -1), feet[1].up ? 9 : Highest(ankleR, 1));
            float need = Mathf.Max(0, hips.y - low);
            stretch = Mathf.Lerp(stretch, need, Follow(need > stretch ? 45 : 16, dt));
            hips.y -= stretch;
            if (fallen <= 0 && !sits) { Reach(0, ref ankleL, ref footL); Reach(1, ref ankleR, ref footR); }
            if (rungs && toilK > 0) OnRungs(ref ankleL, ref footL, ref ankleR, ref footR);
            if (sits) Seated(p, out ankleL, out footL, out ankleR, out footR);

            Vector3 knee = Vector3.forward;
            if (fallen > 0) Fall(ref ankleL, ref footL, ref ankleR, ref footR, ref headTurn, ref knee);
            var waistTurn = Quaternion.SlerpUnclamped(hipsTurn, chestTurn, 0.5f);
            chest = hips + hipsTurn * new Vector3(0, 0.12f, 0) + waistTurn * new Vector3(0, 0.15f, 0);

            bones[Bone.Hips].SetLocalPositionAndRotation(hips, hipsTurn);
            bones[Bone.Waist].localRotation = Quaternion.Inverse(hipsTurn) * waistTurn;
            bones[Bone.Chest].localRotation = Quaternion.Inverse(waistTurn) * chestTurn;
            // The head turns against the chest only as far as a neck allows.
            var toHead = Quaternion.Inverse(chestTurn) * headTurn;
            toHead = Quaternion.RotateTowards(Quaternion.identity, toHead, 78);
            var half = Quaternion.SlerpUnclamped(Quaternion.identity, toHead, 0.4f);
            bones[Bone.Neck].localRotation = half;
            bones[Bone.Head].localRotation = Quaternion.Inverse(half) * toHead;

            Leg(Bone.ThighL, -1, ankleL, footL, knee);
            Leg(Bone.ThighR, 1, ankleR, footR, knee);
            Cloth(dt, p, push);
        }

        /// Hips on the seat, feet in the stirrups or on the floor before the bench.
        void Seated(in Pose p, out Vector3 ankleL, out Quaternion footL, out Vector3 ankleR, out Quaternion footR)
        {
            hips = place + tilt * new Vector3(p.shift.x * 0.5f, 0.1f - p.drop * 0.15f, p.shift.z * 0.5f);
            hipsTurn = Quaternion.SlerpUnclamped(Quaternion.identity, tilt, 0.7f) * Quaternion.Euler(-4, hipsTurn.eulerAngles.y, 0);
            float wide = astride ? 0.37f : 0.13f, down = astride ? -0.6f : -0.36f, before = astride ? 0.12f : 0.42f;
            ankleL = place + tilt * new Vector3(-wide, down, before); ankleR = place + tilt * new Vector3(wide, down, before + (astride ? 0 : -0.06f));
            footL = Quaternion.Euler(astride ? -8 : 0, astride ? -16 : -9, 0); footR = Quaternion.Euler(astride ? -8 : 0, astride ? 16 : 9, 0);
        }

        void Ankle(int i, out Vector3 ankle, out Quaternion turn)
        {
            ref var foot = ref feet[i];
            float side = Mathf.DeltaAngle(yaw, foot.yaw);
            Vector3 at = ToBody(foot.at - last);
            at.y += foot.lift / size;
            // Rolls over the ball of the foot, or over the heel.
            var level = Quaternion.Euler(0, side, 0);
            Vector3 pivot = new Vector3(0, 0, foot.pitch > 0 ? 0.115f : -0.05f);
            float rise = Mathf.Atan2(slope.x * sin + slope.y * cos, 1) * Mathf.Rad2Deg;
            var ground = level * Quaternion.Euler(-rise, 0, 0);
            turn = level * Quaternion.Euler(foot.pitch - rise, 0, 0);
            ankle = at + ground * pivot + turn * (new Vector3(0, Bone.Ankle, 0) - pivot);
        }

        /// A leg that is stretched behind him lifts its heel a little more, instead of dragging the foot along.
        void Reach(int i, ref Vector3 ankle, ref Quaternion turn)
        {
            ref var foot = ref feet[i];
            if (foot.up || ankle.z > hips.z) return;
            float over = hips.y - Highest(ankle, i * 2 - 1) + 0.004f;
            if (over <= 0) return;
            foot.pitch = Mathf.Min(foot.pitch + Mathf.Min(over * 560, 30), 78);
            Ankle(i, out ankle, out turn);
        }

        /// The greatest height of the hips from which a leg still reaches its ankle.
        float Highest(Vector3 ankle, float side)
        {
            float x = hips.x + side * Bone.ThighX - ankle.x, z = hips.z - ankle.z, most = Bone.Thigh + Bone.Shin - 0.002f;
            return ankle.y + 0.03f + Mathf.Sqrt(Mathf.Max(0.09f, most * most - x * x - z * z));
        }

        void Leg(int thigh, float side, Vector3 ankle, Quaternion foot, Vector3 knee)
        {
            Vector3 joint = hips + hipsTurn * new Vector3(side * Bone.ThighX, -0.03f, 0);
            // Knees point between the way of the foot and the way of the hips.
            Vector3 hint = fallen > 0 ? knee + new Vector3(side * 0.25f, 0, 0) : foot * Vector3.forward + hipsTurn * Vector3.forward + new Vector3(side * 0.12f, 0, 0);
            if (sits) hint = new Vector3(side * (astride ? 0.85f : 0.12f), 0.35f, 1);
            if (hint.y < -0.6f) hint.y = -0.6f;
            Limb(joint, ankle, Bone.Thigh, Bone.Shin, hint, 1, out var upper, out var lower, out _, out _);
            bones[thigh].localRotation = Quaternion.Inverse(hipsTurn) * upper;
            bones[thigh + 1].localRotation = Quaternion.Inverse(upper) * lower;
            bones[thigh + 2].localRotation = Quaternion.Inverse(lower) * foot;
        }

        /// Bends a limb of two parts so that its end reaches a place, its middle towards the hint. Front: 1 for knees, -1 for elbows.
        internal static void Limb(Vector3 from, Vector3 to, float a, float b, Vector3 hint, float front, out Quaternion upper, out Quaternion lower, out Vector3 middle, out Vector3 end)
        {
            Vector3 way = to - from;
            float far = way.magnitude;
            way = far > 0.001f ? way / far : Vector3.down;
            far = Mathf.Clamp(far, Mathf.Abs(a - b) + 0.03f, (a + b) * 0.999f);
            Vector3 aside = hint - way * Vector3.Dot(hint, way);
            float length = aside.magnitude;
            aside = length > 0.001f ? aside / length : Vector3.Cross(way, Vector3.right).normalized;
            float c = Mathf.Clamp((a * a + far * far - b * b) / (2 * a * far), -1, 1), s = Mathf.Sqrt(1 - c * c);
            Vector3 first = way * c + aside * s;
            middle = from + first * a;
            end = from + way * far;
            Vector3 second = (end - middle) / b;
            float c2 = Vector3.Dot(second, way), s2 = Vector3.Dot(second, aside);
            upper = Quaternion.LookRotation((aside * c - way * s) * front, -first);
            lower = Quaternion.LookRotation((aside * c2 - way * s2) * front, -second);
        }

        /// The knees give way, he sits down hard and falls on his back.
        void Fall(ref Vector3 ankleL, ref Quaternion footL, ref Vector3 ankleR, ref Quaternion footR, ref Quaternion head, ref Vector3 knee)
        {
            float f = fallen, sink = Ease(0, 0.5f, f), sit = Ease(0.22f, 0.66f, f), back = Ease(0.42f, 0.92f, f), side = flip;
            hips.y = Mathf.Lerp(Mathf.Lerp(hips.y, 0.52f, sink), 0.115f, sit);
            hips.z = Mathf.Lerp(hips.z, -0.44f, sit);
            hips.x += 0.05f * side * sink;
            hipsTurn = Quaternion.SlerpUnclamped(hipsTurn, Quaternion.Euler(Mathf.Lerp(8, -80, back), 8 * side, 6 * side * (1 - back)), sink);
            chestTurn = Quaternion.SlerpUnclamped(chestTurn, Quaternion.Euler(Mathf.Lerp(34, -87, back), 12 * side, 10 * side * (1 - back)), sink);
            head = Quaternion.SlerpUnclamped(head, Quaternion.Euler(Mathf.Lerp(48, -84, Ease(0.55f, 1, f)), 0, 0) * Quaternion.Euler(0, 38 * side, 0), sink);
            float slide = Ease(0.4f, 0.85f, f);
            Vector3 farL = new Vector3(-0.2f, 0.075f, side > 0 ? 0.36f : 0.08f), farR = new Vector3(0.2f, 0.075f, side > 0 ? 0.08f : 0.36f);
            ankleL = Vector3.Lerp(ankleL, farL, slide); ankleR = Vector3.Lerp(ankleR, farR, slide);
            footL = Quaternion.Slerp(footL, Quaternion.Euler(side > 0 ? -62 : -14, -34, 0), slide);
            footR = Quaternion.Slerp(footR, Quaternion.Euler(side > 0 ? -14 : -62, 34, 0), slide);
            knee = Vector3.Slerp(Vector3.forward, new Vector3(0, 1, 0.1f), sit);
        }

        /// Cloak, lantern and banner hang on springs.
        void Cloth(float dt, in Pose p, Vector3 push)
        {
            float flutter = Mathf.Sin(phase * Mathf.PI * 4) * Mathf.Min(speed, 5), wind = Mathf.Sin(clock * 1.1f) + 0.6f * Mathf.Sin(clock * 2.3f + 1), leanOf = Mathf.Asin(Mathf.Clamp((chestTurn * Vector3.up).z, -1, 1)) * Mathf.Rad2Deg;
            cloakPitch.Pull(Mathf.Min(3 + speed * 6.5f, 42) + push.z * 6 + flutter * 0.9f + wind * 0.7f, 60, 7, dt);
            cloakRoll.Pull(Mathf.Clamp(-turning * 0.07f, -22, 22) - push.x * 5 + wind * 0.5f, 45, 6, dt);
            hemPitch.Pull(Mathf.Min(4 + speed * 7.5f, 50) + push.z * 9 - flutter * 1.4f + wind * 1.4f + p.drop * 65, 34, 5, dt);
            hangPitch.Pull(Mathf.Clamp(speed * 2.2f + push.z * 9, -30, 30) + flutter * 0.8f, 48, 3.5f, dt);
            hangRoll.Pull(Mathf.Clamp(-turning * 0.08f, -25, 25) - push.x * 8 + Mathf.Sin(phase * Mathf.PI * 2) * moving * 4 + wind * 0.8f, 40, 3, dt);

            // Never through his own back.
            float pitch = Mathf.Max(cloakPitch.at, leanOf + (sits ? astride ? 16 : 4 : 1)), hem = Mathf.Max(hemPitch.at, sits ? astride ? 42 : 78 : 2);
            if (sits && !astride) { pitch = leanOf + 2; hem = -88; } // tucked in on the bench
            var cloak = Quaternion.Euler(pitch, chestYaw * 0.7f + p.spine.y * 0.6f, cloakRoll.at * 0.6f);
            var end = Quaternion.Euler(hem, chestYaw * 0.35f, cloakRoll.at);
            if (fallen > 0) { float k = Ease(0.3f, 0.8f, fallen); cloak = Quaternion.Slerp(cloak, chestTurn, k); end = Quaternion.Slerp(end, Quaternion.Euler(-88, 0, 0) * Quaternion.Euler(0, 6 * flip, 0), k); }
            bones[Bone.Cloak].localRotation = Quaternion.Inverse(chestTurn) * cloak;
            bones[Bone.Hem].localRotation = Quaternion.Inverse(cloak) * end;
        }

        // ---------------------------------------------------------------- Arms and what they hold

        void Arms(float dt, in Pose p)
        {
            var right = p.right;
            var left = p.left;
            float touching = p.touching, spread = Ease(0.25f, 0.8f, fallen);
            Vector3 touch = p.touch, touchAim = p.touchAim;

            // Draws his blade, or puts it back.
            if (sheathed)
            {
                bool strike = act == (int)Gesture.Attack || act == (int)Gesture.Block;
                bool want = fallen <= 0 && (strike || !king && !alchemist && !monk && wary > 0.45f && crouch < 0.5f || inHand && act != None && act < OverShoulder && act < (int)Gesture.Throw) && (strike || toil == Labour.None);
                if (strike) drawn = Mathf.Max(drawn, 0.98f);
                drawn = Mathf.MoveTowards(drawn, want ? 1 : 0, dt * 2.2f);
                bool now = drawn > 0.5f;
                float reach = drawn > 0 && drawn < 1 ? 1 - Mathf.Abs(2 * drawn - 1) : 0;
                if (reach > 0 && !strike)
                {
                    reach = Ease(0, 1, reach);
                    touch = Vector3.Lerp(touch, hips + hipsTurn * HiltFromHips, reach);
                    touchAim = Vector3.Lerp(touchAim, hipsTurn * (Bone.SheathTurn * Vector3.forward), reach);
                    touching = Mathf.Max(touching, reach);
                }
                if (inHand && !now) bones[Bone.Weapon].SetLocalPositionAndRotation(HiltFromHips, Bone.SheathTurn);
                inHand = now;
            }
            if (fallen > 0)
            {
                right.To(new Arm(0.46f, 0.02f, -0.03f, 0.4f, -0.4f, -1, 0.8f, 0.02f, -0.6f), spread);
                left.To(new Arm(-0.45f, 0.18f, -0.03f, -0.4f, -0.4f, -1, -0.5f, 0.02f, -0.8f), spread);
                touching = 0;
            }

            Vector3 shoulderR = chest + chestTurn * new Vector3(shoulder, 0.2f + p.shrug, 0), shoulderL = chest + chestTurn * new Vector3(-shoulder, 0.2f + p.shrug, 0);
            Vector3 handR = chest + chestTurn * right.hand, handL = chest + chestTurn * left.hand;
            Vector3 aimR = right.aim, aimL = left.aim;
            if (touching > 0) { handR = Vector3.LerpUnclamped(handR, touch, touching); aimR = Vector3.LerpUnclamped(aimR, touchAim, touching); }

            // A pole that stands on the ground stays there while he sways.
            if (outer || banner)
            {
                float above = outer ? 0.96f : 1.09f;
                bool stands = !walking && !steps && Mathf.Abs(behind) < 12 && moving < 0.12f && wary < 0.05f && fallen <= 0 && mix <= 0 && toilK <= 0 && stowed <= 0 && (act == None || act >= OverShoulder && act != Thump && act != ShiftGrip);
                ref Vector3 hand = ref handR; ref Vector3 aim = ref aimR;
                if (!outer) { hand = ref handL; aim = ref aimL; }
                if (stands && !planted) { Vector3 foot = hand - aim.normalized * above; foot.y = 0; butt = last + ToWorld(foot.x, foot.z); pinned = 0; }
                planted = stands;
                if (stands)
                {
                    pinned = Mathf.Min(1, pinned + dt * 4);
                    Vector3 foot = ToBody(butt - last), pole = hand - foot;
                    pole = pole.sqrMagnitude > 0.01f ? pole.normalized : Vector3.up;
                    if (pole.y < 0.93f) planted = false; // he has turned away from it: sets it down anew
                    aim = Vector3.Lerp(aim, pole, pinned);
                    hand = Vector3.Lerp(hand, foot + pole * above, pinned);
                }
                else if (aim.y > 0.5f && fallen <= 0) // and is never pushed into the ground
                {
                    float low = hand.y - aim.normalized.y * above;
                    if (low < 0.02f) hand.y += 0.02f - low;
                }
            }

            // The other hand on what needs two of them.
            if ((gunner || axeman || halberd) && fallen <= 0 && aimR.sqrMagnitude > 0.05f)
            {
                Vector3 along = aimR.normalized;
                float far = axeman ? -0.3f : halberd ? 0.52f : 0.4f;
                if (bolter && act == (int)Gesture.Reload) far = Pulls;
                else if (gunner && act == (int)Gesture.Reload) far = 0.72f + 0.16f * Mathf.Sin(actTime * 9) * Ease(0.3f, 0.6f, actTime);
                float held = (1 - p.loose) * Grips;
                handL = Vector3.Lerp(handL, handR + along * far, held);
                aimL = Vector3.Lerp(aimL, act == (int)Gesture.Reload ? Vector3.up * 0.3f : along, held);
                left.elbow = Vector3.Lerp(left.elbow, new Vector3(-0.8f, -1, axeman ? -0.2f : 0.1f), held);
            }

            if (both > 0) Grasp(ref handL, ref aimL, ref left, handR, aimR);
            PutAway(ref handR, ref aimR);
            Hands(ref handR, ref aimR, ref right, ref handL, ref aimL, ref left);
            if (joinL > 0 || joinR > 0) Joined(ref handR, ref aimR, ref right, ref handL, ref aimL, ref left);
            var turnR = Limb(Bone.ArmR, shoulderR, handR, chestTurn * right.elbow, aimR, out _, out var wristR);
            var turnL = Limb(Bone.ArmL, shoulderL, handL, chestTurn * left.elbow, aimL, out var elbowL, out var wristL);
            if (held != null) Dangle(turnR);
            if (sheathed && inHand)
            {
                var back = Quaternion.Inverse(hipsTurn);
                bones[Bone.Weapon].SetLocalPositionAndRotation(back * (wristR + turnR * new Vector3(0, -Bone.Grip, 0) - hips), back * turnR);
            }

            Stow(wristR + turnR * new Vector3(0, -Bone.Grip, 0), turnR);

            if (shielded)
            {
                var level = Quaternion.Euler(0, chestYaw + p.spine.y, 0);
                Vector3 face = level * Vector3.Lerp(new Vector3(-1, 0.02f, 0.1f), new Vector3(-0.12f, 0.08f, 1), p.shield), up = Vector3.up;
                if (p.shield > 0 && p.shield < 1) face += level * new Vector3(-0.5f, 0, 0.5f) * (p.shield * (1 - p.shield) * 2);
                Vector3 grip = wristL + turnL * new Vector3(0, -Bone.Grip, 0), middle = Vector3.Lerp(elbowL, grip, 0.62f) + face.normalized * 0.085f;
                if (outer) middle = Vector3.Lerp(elbowL, grip, 0.7f) + face.normalized * 0.075f;
                Vector3 front = face.normalized;
                middle += front * Mathf.Max(0, Vector3.Dot(grip - middle, front) + 0.07f); // the fist stays behind it
                if (fallen > 0) { face = Vector3.Slerp(face, Vector3.up, spread); up = Vector3.Slerp(up, new Vector3(-0.4f, 0, -1), spread); middle = Vector3.Lerp(middle, grip + new Vector3(-0.05f, 0.05f, 0), spread); }
                if (stowed > 0) // over his back while he needs both hands
                {
                    float s = Ease(0.15f, 0.8f, stowed);
                    face = Vector3.Slerp(face.normalized, chestTurn * new Vector3(-0.1f, 0, -1), s); up = Vector3.Slerp(up, chestTurn * Vector3.up, s);
                    middle = Vector3.Lerp(middle, chest + chestTurn * new Vector3(0, 0.02f, outer ? -0.24f : -0.27f), s);
                }
                var turn = Quaternion.LookRotation(face, up) * Quaternion.Euler(0, 0, 3 * Mathf.Sin(phase * Mathf.PI * 2) * moving);
                var back = Quaternion.Inverse(turnL);
                bones[Bone.Extra].SetLocalPositionAndRotation(back * (middle - wristL), back * turn);
            }
            else if (scout)
            {
                var hang = Quaternion.Euler(hangPitch.at, gazeYaw * 0.2f, hangRoll.at);
                if (fallen > 0) hang = Quaternion.Slerp(hang, turnL, spread);
                bones[Bone.Extra].localRotation = Quaternion.Inverse(turnL) * hang;
                Burn(Quaternion.Euler(-hangPitch.at * 0.6f, 0, -hangRoll.at * 0.6f));
            }
            else if (Swings(turnL, spread)) { }
            else if (banner)
            {
                float wind = Mathf.Sin(clock * 1.7f) * 3 + Mathf.Sin(clock * 2.9f + 1) * 2, press = Mathf.Clamp(hangPitch.at, -24, 9);
                var hang = Quaternion.Euler(press, chestYaw * 0.3f, hangRoll.at * 0.6f + wind * 0.4f);
                if (fallen > 0) hang = Quaternion.Slerp(hang, Quaternion.Euler(-88, 0, 0), spread);
                bones[Bone.Extra].localRotation = Quaternion.Inverse(turnL) * hang;
                bones[Bone.Extra2].localRotation = Quaternion.Euler(fallen > 0 ? 0 : press * 0.9f + wind * 1.6f, wind * 0.9f, hangRoll.at * 0.3f);
            }
            else if (torch) Burn(Quaternion.Inverse(turnL) * Quaternion.Euler(-Mathf.Clamp(speed * 9 + hangPitch.at, -40, 50), 0, -hangRoll.at));
        }

        float pinned;

        /// The flame flickers and leans away from the wind of walking.
        void Burn(Quaternion turn)
        {
            if (flame == null) return;
            float a = Mathf.Sin(clock * 13.1f) * 0.5f + Mathf.Sin(clock * 21.7f + 2) * 0.3f + Mathf.Sin(clock * 34.3f) * 0.2f;
            flame.localRotation = turn * Quaternion.Euler(a * 7, clock * 90 % 360, Mathf.Sin(clock * 17.3f) * 6);
            flame.localScale = new Vector3(1 - a * 0.1f, 1 + a * 0.2f, 1 - a * 0.1f);
        }

        Quaternion Limb(int bone, Vector3 shoulder, Vector3 hand, Vector3 elbow, Vector3 aim, out Vector3 middle, out Vector3 wrist)
        {
            Limb(shoulder, hand, Bone.Upper, Bone.Fore + Bone.Grip, elbow, -1, out var upper, out var lower, out middle, out var end);
            Vector3 along = (end - middle) / (Bone.Fore + Bone.Grip);
            wrist = middle + along * Bone.Fore;
            float held = Mathf.Min(1, aim.magnitude);
            var turn = lower;
            if (held > 0.01f)
            {
                Vector3 front = aim + lower * Vector3.forward * (1 - held);
                if (Mathf.Abs(Vector3.Dot(front.normalized, along)) < 0.995f) turn = Quaternion.LookRotation(front, -along);
            }
            bones[bone].SetLocalPositionAndRotation(Quaternion.Inverse(chestTurn) * (shoulder - chest), Quaternion.Inverse(chestTurn) * upper);
            bones[bone + 1].localRotation = Quaternion.Inverse(upper) * lower;
            bones[bone + 2].localRotation = Quaternion.Inverse(lower) * turn;
            return turn;
        }
    }
}
