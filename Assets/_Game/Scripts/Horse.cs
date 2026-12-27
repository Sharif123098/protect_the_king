using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// A horse that walks, trots or gallops the way its own transform moves. It carries a rider or draws the king's cart, and can run away.
    [DefaultExecutionOrder(60)] // after the cart has placed it
    public sealed class Horse : MonoBehaviour
    {
        const float FarAway = 60, Rough = 14, Rad = Mathf.Deg2Rad;

        [SerializeField] int coat;
        [SerializeField] bool war;
        [SerializeField, HideInInspector] Transform frame;
        [SerializeField, HideInInspector] Transform[] bones;
        [SerializeField, HideInInspector] SkinnedMeshRenderer skin;
        [SerializeField, HideInInspector] Mesh near, far;

        static Camera eye;

        struct Foot
        {
            public Vector3 at, from; // in the world
            public float yaw, fromYaw, part, time, lift, pitch, height, firm, own; // height of the ground it steps on; firm: how much weight it carries; own: stands a little off its place
            public bool up, felt;
        }

        struct Spring
        {
            public float at, speed;
            public void Pull(float to, float stiff, float damp, float dt) { dt = Mathf.Min(dt, 0.045f); speed += ((to - at) * stiff - speed * damp) * dt; at += speed * dt; }
        }

        const int LongSniff = 4, Toss = 5, Snort = 6, Shiver = 7, Flank = 8;

        readonly Foot[] feet = new Foot[4]; // front left, front right, hind left, hind right
        Vector3 last, velocity, slow;
        Vector2 slope;
        float speed, turning, yaw, sin, cos, phase, clock, moving, trot, gallop, beat = 1, grounded = 0.6f, seed, own = 1, habitAt, habitTime, habitLength = 1, fear, waited, nextCall;
        float turnTo, turnSpeed, turnPause, bend, rearBend, neckYaw, headYaw, weightAt, resting, sagFore, sagHind, foreGround, hindGround, tilt, poise, nextBreath, earAt, swishAt, swish;
        readonly float[] ears = new float[4], earsTo = new float[4]; // tilt and turn of the left and the right one
        Spring shove, tail;
        int habit, side = 1, rest = -1; // habit: 1 shakes its head, 2 paws the ground, 3 looks around, and the names above; rest: the hind leg that rests
        bool ready, rough, walking, trots, gallops, swung, steps, stale = true, feels = true;
        float gone = -1; // seconds since it ran away
        Vector3 flight;
        Transform home;

        /// Where a rider sits, as seen from its own feet. Moves with its step.
        public Vector3 Seat { get; private set; } = new Vector3(0, HorseBody.Saddle, -0.03f);
        /// How the saddle is turned and tilted against the horse's own transform: the body comes after it in a turn.
        public Quaternion SeatTurn { get; private set; } = Quaternion.identity;
        /// Where the reins end, in the world.
        public Vector3 Bit => bones[HorseBody.Head].TransformPoint(0, -0.3f, 0.36f);
        /// How far a horse can turn in a second, in degrees. Whoever drives it should not turn it faster.
        public static float MostTurn(float speed) => Mathf.Lerp(55, 95, speed / 4);
        public bool Away => gone >= 0;

        /// It lowers its head to the water there and drinks. Called every frame for as long as the bucket is held.
        public void Drink(Vector3 water) { water_ = water; drinkUntil = Time.time + 0.4f; }
        /// Its lips are in the water.
        public bool Drinks => sips > 0.95f;
        Vector3 water_;
        float drinkUntil, sips, bows;

        public void Setup(int coat, bool war) { this.coat = coat; this.war = war; }

        /// Makes the body as a child of this object. Call Setup first.
        public void Build(Material body)
        {
            var old = transform.Find("Horse Body");
            if (old != null) DestroyImmediate(old.gameObject);
            frame = new GameObject("Horse Body").transform;
            frame.SetParent(transform, false);
            string name = (war ? "War Horse " : "Cart Horse ") + (coat + 1);
            near = Drawn(name, true);
            far = Drawn(name + " Far", false);
            bones = new Transform[HorseBody.Count];
            for (int i = 0; i < bones.Length; i++)
            {
                int parent = HorseBody.Parent(i);
                bones[i] = new GameObject("Bone " + i).transform;
                bones[i].SetParent(parent < 0 ? frame : bones[parent], false);
                bones[i].localPosition = HorseBody.Rest(i) - (parent < 0 ? Vector3.zero : HorseBody.Rest(parent));
            }
            skin = frame.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = near;
            skin.bones = bones;
            skin.rootBone = frame;
            skin.localBounds = new Bounds(new Vector3(0, 1.1f, 0.2f), new Vector3(1.8f, 2.8f, 3.6f));
            skin.sharedMaterial = body;
            skin.quality = SkinQuality.Bone2;
            skin.updateWhenOffscreen = false;
            skin.skinnedMotionVectors = false;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        }

        Mesh Drawn(string name, bool fine)
        {
            if (!Figure.Meshes.TryGetValue(name, out var mesh) || mesh == null) Figure.Meshes[name] = mesh = HorseBody.Draw(name, coat, war, fine);
            return mesh;
        }

        void Awake() { seed = Random.value * 100; own = Random.Range(0.94f, 1.06f); phase = Random.value; side = Random.value < 0.5f ? -1 : 1; habitAt = Random.Range(2f, 9f); nextCall = Time.time + Random.Range(20f, 70f); home = transform.parent; }

        /// Something frightens it: ears back, head up.
        public void Scare(float seconds) { fear = Mathf.Max(fear, seconds); if (habit > 1) habitTime = habitLength; }

        /// Loses its rider and gallops into the dark.
        public void Flee(Vector3 from)
        {
            if (Away) return;
            transform.SetParent(null, true);
            flight = Walker.Flat(transform.position - from);
            flight = flight.sqrMagnitude > 0.1f ? flight.normalized : transform.forward;
            gone = 0;
            Sounds.Play(Noise.HorseCall, transform.position + Vector3.up * 2, 1.5f);
        }

        /// Is with its rider again.
        public void Return()
        {
            gone = -1;
            transform.SetParent(home, false);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            ready = false;
            skin.enabled = true;
        }

        void Run(float dt)
        {
            gone += dt;
            if (gone > 6) { if (skin.enabled) skin.enabled = false; return; }
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(flight), 200 * dt);
            Vector3 at = transform.position + transform.forward * (Mathf.Min(9, 2 + gone * 6) * dt);
            if (Physics.Raycast(at + Vector3.up * 1.5f, Vector3.down, out var ground, 5, ~(1 << 2), QueryTriggerInteraction.Ignore)) at.y = Mathf.Lerp(at.y, ground.point.y, 1 - Mathf.Exp(-12 * dt));
            transform.position = at;
        }

        void LateUpdate()
        {
            if (frame == null || bones.Length != HorseBody.Count) return; // made by an older version
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (Away) Run(dt);
            Travel(dt);
            Voice();
            waited += dt;
            if (eye == null) eye = Camera.main;
            float away = !skin.isVisible || eye == null ? float.MaxValue : Vector3.Distance(eye.transform.position, transform.position);
            if (away > FarAway)
            {
                Seat = new Vector3(0, HorseBody.Saddle, -0.03f);
                SeatTurn = frame.localRotation = Quaternion.identity;
                yaw = transform.eulerAngles.y;
                waited = 0;
                stale = true;
                return;
            }
            if (away > (rough ? Rough - 1.5f : Rough) != rough) skin.sharedMesh = (rough = !rough) ? far : near;
            feels = away < 24;
            Move(Mathf.Min(waited, 0.1f));
            waited = 0;
            if (away < 14 && Time.time > nextBreath) Breathe();
        }

        /// One step without the game running, for pictures.
        public void Rehearse(float dt) { feels = false; Travel(dt); Move(dt); }

        /// Where the tip of a hoof really is while it stands on the ground. For checks: it must not slide.
        public bool Stands(int foot, out Vector3 place)
        {
            place = bones[HorseBody.Legs + foot * 3 + 2].TransformPoint(0, -HorseBody.Hoof, Toe);
            return !stale && !feet[foot].up && feet[foot].pitch >= 0 && !(habit == 2 && foot == paw);
        }

        static float Ease(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3 - 2 * t); }
        static float Follow(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
        static float Wave(float turns) => Mathf.Cos(turns * Mathf.PI * 2);
        Vector3 ToBody(Vector3 v) => new Vector3(cos * v.x - sin * v.z, v.y, sin * v.x + cos * v.z);
        static Vector3 Turned(float yaw, float x, float z) { float s = Mathf.Sin(yaw * Rad), c = Mathf.Cos(yaw * Rad); return new Vector3(c * x + s * z, 0, c * z - s * x); }

        void Voice()
        {
            if (Time.time < nextCall) return;
            nextCall = Time.time + Random.Range(30f, 110f) * (Guard.Alarmed ? 0.3f : 1);
            if (!Away) { Sounds.Play(Noise.HorseCall, transform.position + Vector3.up * 2, Guard.Alarmed ? 1 : 0.5f); Begin(Toss); }
        }

        void Breathe()
        {
            nextBreath = Time.time + Random.Range(2.4f, 3.6f) / (1 + gallop * 1.6f + trot * 0.7f + fear * 0.2f);
            var head = bones[HorseBody.Head];
            MistField.Puff(head.TransformPoint(0, -0.4f, 0.47f), head.TransformDirection(0, -0.6f, 0.7f) * (habit == Snort ? 1.6f : 0.7f) + velocity, habit == Snort ? 0.42f : 0.3f);
        }

        // ---------------------------------------------------------------- How it goes

        /// Reads how it really moves. The body comes after the transform: in an arc while it goes, step by step while it stands.
        void Travel(float dt)
        {
            Vector3 at = transform.position, moved = at - last;
            float heading = transform.eulerAngles.y;
            last = at;
            clock += dt;
            fear = Mathf.Max(0, fear - dt);
            if (!ready || moved.sqrMagnitude > 9)
            {
                yaw = turnTo = heading;
                velocity = slow = Vector3.zero;
                speed = turning = bend = rearBend = neckYaw = headYaw = 0;
                slope = Vector2.zero;
                ready = stale = true;
                steps = false;
            }
            velocity = Vector3.Lerp(velocity, moved.sqrMagnitude > 9 ? Vector3.zero : moved / dt, Follow(11, dt));
            slow = Vector3.Lerp(slow, velocity, Follow(3, dt));
            float before = yaw, off = Mathf.DeltaAngle(yaw, heading), wide = Mathf.Abs(off);
            speed = new Vector2(velocity.x, velocity.z).magnitude;
            walking = speed > (walking ? 0.18f : 0.32f);
            if (walking)
            {
                yaw = Mathf.MoveTowardsAngle(yaw, yaw + off * Follow(war ? 4.5f : 9, dt), dt * (90 + 12 * speed));
                steps = false;
                turnPause = clock + 0.2f;
            }
            else if (steps)
            {
                yaw = Mathf.MoveTowardsAngle(yaw, turnTo, dt * turnSpeed * (wide > 60 ? 1.8f : 1));
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, turnTo)) < 0.5f) { steps = false; turnPause = clock + (wide > 50 ? 0.05f : Random.Range(0.15f, 0.7f)); }
            }
            else if (wide > 7 && clock > turnPause)
            {
                // It never spins: a few steps, a short halt, a few steps.
                steps = true;
                rest = -1;
                turnTo = yaw + Mathf.Sign(off) * Mathf.Min(wide, Random.Range(17f, 36f));
                turnSpeed = Random.Range(38f, 58f);
            }
            off = Mathf.DeltaAngle(yaw, heading);
            if (Mathf.Abs(off) > 80) yaw = heading - Mathf.Sign(off) * 80;
            sin = Mathf.Sin(yaw * Rad); cos = Mathf.Cos(yaw * Rad);
            turning = Mathf.Lerp(turning, Mathf.DeltaAngle(before, yaw) / dt, Follow(7, dt));
            if (speed > 0.5f) slope = Vector2.Lerp(slope, new Vector2(velocity.x, velocity.z) * (Mathf.Clamp(velocity.y / speed, -0.5f, 0.5f) / speed), Follow(4, dt));

            // The gaits, each with some reluctance to change.
            moving = Mathf.MoveTowards(moving, walking ? Mathf.Clamp01(speed / 0.7f) : 0, dt * 3.5f);
            trots = speed > (trots ? 2.25f : 2.65f);
            bool fast = speed > (gallops ? 5.2f : 5.9f);
            if (fast && !gallops) swung = Random.value < 0.5f; // the leg that leads
            gallops = fast;
            trot = Mathf.MoveTowards(trot, trots ? 1 : 0, dt * 1.7f);
            gallop = Mathf.MoveTowards(gallop, gallops ? 1 : 0, dt * 2.2f);
            float grade = Vector2.Dot(slope, new Vector2(sin, cos));
            beat = Mathf.Lerp(Mathf.Lerp(0.52f + speed * 0.31f, 1.05f + speed * 0.125f, trot), 1.35f + speed * 0.075f, gallop) * own * (1 + Mathf.Abs(grade) * 0.5f) * (0.97f + 0.06f * Mathf.PerlinNoise(clock * 0.35f, seed));
            grounded = Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(0.7f, 0.6f, speed / 2.2f), Mathf.Clamp(0.51f - 0.065f * (speed - 2.4f), 0.34f, 0.5f), trot), 0.26f, gallop);
        }

        /// When in the stride each foot comes: one after the other in a walk, crosswise in a trot, in two pairs with a leap in a gallop.
        static readonly float[] walk = { 0.25f, 0.75f, 0, 0.5f }, cross = { 0.5f, 1, 0, 0.5f }, leap = { 0.38f, 0.54f, 0, 0.16f }, leapOther = { 0.04f, 0.88f, -0.34f, 0.5f };
        float Lag(int leg) => Mathf.Lerp(Mathf.Lerp(walk[leg], cross[leg], trot), swung ? leapOther[leg] : leap[leg], gallop);

        const float Toe = 0.075f;

        float Ground(Vector3 at) => last.y + slope.x * (at.x - last.x) + slope.y * (at.z - last.z);

        /// The height of what a hoof will really step on.
        float Feel(Vector3 at)
        {
            float plain = Ground(at);
            if (!feels || !Physics.Raycast(new Vector3(at.x, plain + 0.6f, at.z), Vector3.down, out var hit, 1.1f, ~(1 << 2), QueryTriggerInteraction.Ignore) || hit.collider is CharacterController || Mathf.Abs(hit.point.y - plain) > 0.36f) return plain;
            return hit.point.y;
        }

        /// The place under a leg, when the body is turned so and so.
        Vector3 Under(int leg, float yaw)
        {
            Vector3 rest = HorseBody.Joint(leg);
            float narrow = 1 - 0.3f * Mathf.Max(trot, gallop) * moving;
            return last + Turned(yaw + (leg < 2 ? bend : -rearBend), rest.x * narrow, rest.z + (leg < 2 ? 0.02f : -0.05f) + feet[leg].own * (1 - moving));
        }

        static void Lift(ref Foot foot, float time) { foot.up = true; foot.felt = false; foot.from = foot.at; foot.fromYaw = foot.yaw; foot.part = 0; foot.time = time; }

        void Hooves(float dt)
        {
            if (stale)
            {
                stale = false;
                for (int i = 0; i < 4; i++)
                {
                    Vector3 at = Under(i, yaw);
                    at.y = Ground(at);
                    feet[i] = new Foot { at = at, yaw = yaw, height = at.y, firm = 1, own = Random.Range(-0.06f, 0.06f) };
                }
                sagFore = sagHind = 0;
                foreGround = hindGround = 0;
                swinging = walking;
            }
            if (walking && !swinging)
            {
                // The hind leg that is further back goes first.
                int first = Vector3.Dot(feet[2].at - feet[3].at, velocity) < 0 ? 2 : 3;
                phase = grounded + walk[first];
            }
            swinging = walking;
            if (walking) phase = Mathf.Repeat(phase + beat * dt, 1);

            int inAir = 0;
            for (int i = 0; i < 4; i++) if (feet[i].up) inAir++;
            for (int i = 0; i < 4; i++)
            {
                ref var foot = ref feet[i];
                bool hind = i > 1;
                float at = Mathf.Repeat(phase - Lag(i), 1), pitch = 0, left;
                Vector3 goal;
                float aims = yaw + (hind ? -rearBend : bend);
                if (walking)
                {
                    if (at >= grounded)
                    {
                        float part = (at - grounded) / (1 - grounded);
                        if (!foot.up && part < 0.6f) Lift(ref foot, 0.3f);
                        if (foot.up) foot.part = Mathf.Max(foot.part, part);
                    }
                    else if (foot.up) foot.part += dt / 0.1f;
                    else if (Flat(foot.at - Under(i, yaw)).sqrMagnitude > 0.55f) Lift(ref foot, 0.2f);
                    left = Mathf.Max(0, 1 - foot.part) * (1 - grounded) / beat;
                    float turn = Mathf.Clamp(turning * (left + 0.4f * grounded / beat), -40, 40);
                    goal = Under(i, yaw + turn) + Flat(velocity) * (left + 0.47f * grounded / beat);
                    aims += turn;
                }
                else
                {
                    if (foot.up) foot.part += dt / foot.time;
                    left = foot.up ? (1 - foot.part) * foot.time : 0.4f;
                    float turn = steps ? Mathf.MoveTowardsAngle(yaw, turnTo, turnSpeed * (left + 0.25f)) : yaw;
                    goal = Under(i, turn);
                    aims += Mathf.DeltaAngle(yaw, turn);
                    if (!foot.up)
                    {
                        // One foot after the other, never two of the same end.
                        float wrong = Flat(foot.at - goal).magnitude / (steps ? 0.09f : 0.075f) + Mathf.Abs(Mathf.DeltaAngle(foot.yaw, aims)) / 32;
                        bool may = !feet[i ^ 1].up && inAir < (steps || fear > 0 ? 2 : 1) && i != rest;
                        if (may && wrong > 1) { Lift(ref foot, Mathf.Lerp(0.46f, 0.3f, (wrong - 1) * 0.35f) * Random.Range(0.9f, 1.15f)); inAir++; }
                    }
                }

                if (foot.up)
                {
                    float t = Mathf.Min(1, foot.part), e = Ease(0.04f, 0.97f, t);
                    if (!foot.felt) { foot.height = Ground(goal); if (t > 0.35f) { foot.felt = true; foot.height = Feel(goal); } }
                    foot.at = Vector3.LerpUnclamped(foot.from, goal, e);
                    foot.at.y = Mathf.Lerp(foot.from.y, foot.height, e);
                    foot.yaw = foot.fromYaw + Mathf.DeltaAngle(foot.fromYaw, aims) * e;
                    float high = walking ? (hind ? 0.085f : 0.115f) + (hind ? 0.08f : 0.11f) * trot * (1 - gallop) + (hind ? 0.13f : 0.2f) * gallop : 0.07f;
                    foot.lift = high * Mathf.Sin(Mathf.Pow(t, 0.75f) * Mathf.PI) * (0.9f + 0.2f * Mathf.PerlinNoise(clock * 0.7f, seed + i));
                    pitch = walking ? (32 + (34 + 26 * gallop) * Mathf.Sin(Mathf.Min(1, t * 2) * Mathf.PI)) * (1 - Ease(0.4f, 0.85f, t)) - 9 * Ease(0.6f, 0.95f, t) : 30 * Mathf.Sin(t * Mathf.PI);
                    foot.firm = Mathf.MoveTowards(foot.firm, 0, dt * 9);
                    if (t >= 1)
                    {
                        foot.up = false;
                        foot.lift = 0;
                        inAir--;
                        if (feels) Sounds.Play(Noise.Hoof, foot.at, Mathf.Clamp01(0.2f + speed * 0.08f));
                    }
                }
                else
                {
                    foot.lift = 0;
                    foot.firm = Mathf.MoveTowards(foot.firm, i == rest ? 0.2f : 1, dt * 9);
                    if (walking)
                    {
                        float q = at / grounded;
                        pitch = (-9 * (1 - Ease(0, 0.12f, q)) + (at < grounded ? 38 : 0) * Ease(0.72f, 1, q)) * moving;
                    }
                    else if (i == rest) pitch = 40 * resting;
                }
                foot.pitch = Mathf.Lerp(foot.pitch, pitch, Follow(26, dt));
            }
        }

        bool swinging;
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);

        // ---------------------------------------------------------------- Body

        void Move(float dt)
        {
            float off = Mathf.DeltaAngle(yaw, transform.eulerAngles.y), ahead = Mathf.Clamp(off * 0.5f + turning * 0.12f, -17, 17);
            // The shoulders turn first, the hindquarters come after them.
            bend = Mathf.Lerp(bend, ahead * 0.8f, Follow(5, dt));
            rearBend = Mathf.Lerp(rearBend, bend * 0.75f, Follow(2.2f, dt));
            Rest(dt);
            Hooves(dt);

            float calm = 1 - moving, step = moving * (1 - trot) * (1 - gallop), bounce = moving * trot * (1 - gallop), leaps = moving * gallop, late = swung ? 0.5f : 0, breath = Mathf.Sin(clock * 1.7f + seed);
            // Withers and croup rise when their legs stand straight: by turns in a walk, together in a trot, rocking in a gallop.
            float fore = 0.031f * step * Wave(2 * (phase - 0.25f - grounded / 2)) - 0.042f * bounce * Wave(2 * (phase - grounded / 2)) - 0.075f * leaps * Wave(phase - 0.46f - late - grounded / 2) + 0.003f * breath;
            float hindHigh = 0.037f * step * Wave(2 * (phase - grounded / 2)) - 0.036f * bounce * Wave(2 * (phase - grounded / 2) - 0.06f) - 0.06f * leaps * Wave(phase - 0.08f - late - grounded / 2);
            Vector3 push = ToBody(velocity - slow);
            shove.Pull(Mathf.Clamp(-push.z * 0.075f, -0.12f, 0.13f), 55, 8, dt);
            hindHigh -= Mathf.Min(0.085f, Mathf.Abs(push.z) * 0.05f); // starts and halts from the haunches
            fore -= Mathf.Clamp(push.z * 0.02f, -0.02f, 0.035f);
            float low = 0.012f + 0.022f * moving + 0.02f * bounce + 0.02f * leaps;
            foreGround = Mathf.Lerp(foreGround, (Rise(0) + Rise(1)) / 2, Follow(7, dt));
            hindGround = Mathf.Lerp(hindGround, (Rise(2) + Rise(3)) / 2, Follow(7, dt));
            tilt = Mathf.Lerp(tilt, Mathf.Clamp((Rise(1) + Rise(3) - Rise(0) - Rise(2)) / 0.64f * Mathf.Rad2Deg, -14, 14) * 0.6f, Follow(5, dt));
            float foreAt = foreGround + fore - low - sagFore, hindAt = hindGround + hindHigh - low - sagHind;

            float swing = Wave(phase - (1 + grounded) / 2) * moving * (1 - 0.65f * trot) * (1 - gallop), foreSwing = Wave(phase - 0.25f - (1 + grounded) / 2) * moving * (1 - 0.65f * trot) * (1 - gallop); // 1: the left leg is in the air
            float shiver = habit == Shiver ? Mathf.Sin(habitTime * 52) * 4.5f * Mathf.Sin(Mathf.Clamp01(habitTime / habitLength) * Mathf.PI) : 0;
            poise = Mathf.Lerp(poise, rest >= 0 ? (rest == 2 ? 1 : -1) : 0, Follow(2, dt));
            float pitch = Mathf.Atan2(hindAt - foreAt, 1.1f) * Mathf.Rad2Deg, lean = Mathf.Clamp(-turning * speed * 0.03f, -11, 11);
            var trunk = Quaternion.Euler(pitch, 1.2f * Wave(phase - 0.12f) * step, tilt + lean - 2.4f * swing + shiver + poise * 0.8f);
            Vector3 middle = HorseBody.Rest(HorseBody.Trunk) + new Vector3(0.019f * swing - 0.02f * poise * calm, Mathf.Lerp(hindAt, foreAt, 0.55f), shove.at);
            var turned = Quaternion.Euler(0, Mathf.DeltaAngle(transform.eulerAngles.y, yaw), 0);
            frame.localRotation = turned;
            bones[HorseBody.Trunk].SetLocalPositionAndRotation(middle, trunk);
            var foreTurn = Quaternion.Euler(0, bend + 2.4f * Wave(phase - 0.25f) * step, 2 * foreSwing + 2.4f * swing * 0.6f - shiver * 0.5f);
            var rearTurn = Quaternion.Euler(2.2f * leaps * Wave(phase - late), -rearBend + 3.2f * Wave(phase) * step, 5.4f * swing + 5 * poise * resting - shiver * 0.6f);
            bones[HorseBody.Fore].localRotation = foreTurn;
            bones[HorseBody.Croup].localRotation = rearTurn;
            Seat = turned * (middle + trunk * new Vector3(0, HorseBody.Saddle - 1.15f, -0.03f));
            SeatTurn = turned * trunk;

            float needFore = 0, needHind = 0;
            for (int leg = 0; leg < 4; leg++)
            {
                bool hind = leg > 1;
                int end = hind ? HorseBody.Croup : HorseBody.Fore;
                float need = Leg(leg, dt, middle + trunk * (HorseBody.Rest(end) - HorseBody.Rest(HorseBody.Trunk)), trunk * (hind ? rearTurn : foreTurn), HorseBody.Rest(end));
                if (hind) needHind = Mathf.Max(needHind, need); else needFore = Mathf.Max(needFore, need);
            }
            sagFore = Mathf.Lerp(sagFore, Mathf.Clamp(sagFore + needFore, 0, 0.17f), Follow(needFore > 0 ? 30 : 9, dt));
            sagHind = Mathf.Lerp(sagHind, Mathf.Clamp(sagHind + needHind, 0, 0.17f), Follow(needHind > 0 ? 30 : 9, dt));
            HeadAndTail(dt, pitch, off, push.z, step, bounce, leaps, late, breath, swing);
        }

        float Rise(int leg) => Mathf.Clamp(feet[leg].height - last.y, -0.4f, 0.4f);

        /// Returns how much lower this end of the body must come for the leg to reach its foot (below 0: how much higher it may go).
        float Leg(int leg, float dt, Vector3 root, Quaternion turn, Vector3 rest)
        {
            bool hind = leg > 1;
            ref var foot = ref feet[leg];
            Vector3 at = ToBody(foot.at - last);
            at.y += foot.lift;
            float pitch = foot.pitch, side = Mathf.DeltaAngle(yaw, foot.yaw);
            if (habit == 2 && leg == paw && !foot.up)
            {
                float k = Ease(0, 0.4f, habitTime) * (1 - Ease(habitLength - 0.4f, habitLength, habitTime)), s = Mathf.Sin(habitTime * 6.5f);
                at.z += (0.2f + 0.17f * s) * k; at.y += (0.12f + 0.1f * Mathf.Cos(habitTime * 6.5f)) * k; pitch += (30 - 25 * s) * k;
            }
            var level = Quaternion.Euler(0, side, 0);
            Vector3 pivot = new Vector3(0, 0, pitch > 0 ? Toe : -0.05f);
            float rise = Mathf.Atan(slope.x * sin + slope.y * cos) * Mathf.Rad2Deg;
            var hoof = level * Quaternion.Euler(pitch - rise, 0, 0);
            Vector3 fetlock = at + level * (Quaternion.Euler(-rise, 0, 0) * pivot) + hoof * (new Vector3(0, HorseBody.Hoof, 0) - pivot);

            // Shoulder blade and pelvis swing along: the top of the leg glides under the hide.
            Vector3 joint = root + turn * (HorseBody.Joint(leg) - rest);
            const float most = HorseBody.Upper + HorseBody.Cannon - 0.004f;
            float ahead = Mathf.Clamp((fetlock.z - joint.z) * 0.36f, -0.18f, 0.18f), z = fetlock.z - joint.z - ahead, x = fetlock.x - joint.x;
            float high = fetlock.y + Mathf.Sqrt(Mathf.Max(0.25f, most * most - x * x - z * z)), need = joint.y - high;
            joint += new Vector3(0, Mathf.Clamp(-need - (hind ? 0.02f : 0.002f), 0, hind ? 0.05f : 0.09f) * foot.firm, ahead);
            FigureMotion.Limb(joint, fetlock, HorseBody.Upper, HorseBody.Cannon, level * new Vector3(0, 0, hind ? -1 : 1), hind ? -1 : 1, out var upper, out var lower, out _, out _);
            int bone = HorseBody.Legs + leg * 3;
            bones[bone].SetLocalPositionAndRotation(Quaternion.Inverse(turn) * (joint - root), Quaternion.Inverse(turn) * upper);
            bones[bone + 1].localRotation = Quaternion.Inverse(upper) * lower;
            bones[bone + 2].localRotation = Quaternion.Inverse(lower) * hoof;
            return foot.up ? -1 : need;
        }

        int paw;

        /// While it stands: takes the weight off one hind leg, changes over, stands a little differently.
        void Rest(float dt)
        {
            bool still = !walking && !steps && fear <= 0 && moving < 0.1f;
            if (!still) { rest = -1; weightAt = Mathf.Max(weightAt, clock + 1.5f); }
            else if (clock > weightAt)
            {
                weightAt = clock + Random.Range(4f, 17f);
                rest = rest >= 0 && Random.value < 0.6f ? -1 : Random.value < 0.7f ? (rest == 2 ? 3 : 2) : -1;
                if (rest < 0) feet[Random.Range(0, 4)].own = Random.Range(-0.12f, 0.12f);
            }
            if (fear > 0 && !walking && clock > weightAt - 1) { weightAt = clock + 1.4f; feet[Random.Range(0, 4)].own = Random.Range(-0.15f, 0.15f); }
            resting = Mathf.MoveTowards(resting, rest >= 0 ? 1 : 0, dt * 1.8f);
        }

        void Begin(int what)
        {
            habit = what;
            habitTime = 0;
            side = Random.value < 0.5f ? -1 : 1;
            paw = Random.Range(0, 2);
            habitLength = what == 1 ? Random.Range(0.8f, 1.3f) : what == 2 ? Random.Range(1.6f, 3.4f) : what == 3 ? Random.Range(2.2f, 5) : what == LongSniff ? Random.Range(3f, 7) : what == Toss ? Random.Range(0.9f, 1.5f) : what == Snort ? 0.9f : what == Shiver ? Random.Range(0.8f, 1.2f) : Random.Range(1.6f, 2.8f);
            if (what == Snort) nextBreath = 0;
        }

        void HeadAndTail(float dt, float pitch, float off, float push, float step, float bounce, float leaps, float late, float breath, float swing)
        {
            if (habit != 0)
            {
                habitTime += dt;
                if (habitTime > habitLength || walking && (habit == 2 || habit == LongSniff || habit == Flank)) { habit = 0; habitAt = clock + Random.Range(2.5f, 11f); }
            }
            else if (clock > habitAt && !steps)
            {
                float r = Random.value;
                if (moving > 0.3f) Begin(r < 0.35f ? 1 : r < 0.65f ? Toss : Snort);
                else Begin(r < 0.12f ? 1 : r < 0.27f ? 2 : r < 0.5f ? 3 : r < 0.67f ? LongSniff : r < 0.76f ? Toss : r < 0.88f ? Snort : r < 0.94f ? Shiver : Flank);
            }
            float t = habitTime, l = habitLength, k = habit == 0 ? 0 : Ease(0, 0.45f, t) * (1 - Ease(l - 0.5f, l, t)), scared = Mathf.Clamp01(fear * 2), calm = 1 - moving;

            // Nods twice in a stride, down when the withers rise.
            float nod = 9 * step * Wave(2 * (phase - 0.25f - grounded / 2) - 0.04f) + 1.8f * bounce * Wave(2 * (phase - grounded / 2) + 0.4f) - 9 * leaps * Wave(phase - 0.46f - late - grounded / 2 + 0.12f);
            float idle = calm * (5 + 14 * (Mathf.PerlinNoise(clock * 0.11f, seed) - 0.4f)) * (1 - scared), rises = Vector2.Dot(slope, new Vector2(sin, cos));
            float neck = -pitch * 0.75f + nod + idle + 7 * step - 4 * bounce + 17 * leaps - 22 * scared + Mathf.Clamp(push * 5, -13, 9) + 14 * Mathf.Max(0, rises), head = -nod * 0.55f - idle * 0.35f - 3 * step - 15 * leaps + 11 * scared + breath - Mathf.Clamp(push * 2, -6, 5), roll = 0;
            float look = Mathf.Clamp(off * 0.85f + turning * 0.3f, -52, 52);
            sips = Mathf.MoveTowards(sips, Time.time < drinkUntil && fear <= 0 && !walking ? 1 : 0, dt * 0.75f);
            if (sips > 0)
            {
                habit = 0; habitAt = Mathf.Max(habitAt, clock + 2);
                var skull = bones[HorseBody.Head];
                Vector3 lips = skull.TransformPoint(0, -0.4f, 0.47f);
                if (sips >= 1) bows = Mathf.Clamp(bows + (lips.y - water_.y) * 70 * dt, 5, 88); // as low as it needs to
                float s = sips * sips * (3 - 2 * sips), gulp = Mathf.Sin(clock * 7.5f) * s;
                neck = Mathf.Lerp(neck, bows, s) + gulp * 0.9f; head = Mathf.Lerp(head, -16, s) + gulp * 1.6f;
                Vector3 to = transform.InverseTransformPoint(water_);
                look = Mathf.Lerp(look, Mathf.Clamp(Mathf.Atan2(to.x, Mathf.Max(0.5f, to.z - 0.6f)) * Mathf.Rad2Deg, -40, 40), s);
            }
            else bows = 48;
            switch (habit)
            {
                case 1: roll = Mathf.Sin(t * 27) * 13 * Mathf.Sin(Mathf.Clamp01(t / l) * Mathf.PI); neck += 6 * k; break;
                case 3: look += side * 38 * Mathf.Sin(t / l * Mathf.PI * (l > 3.6f ? 2 : 1)); neck -= 7 * k; break;
                case LongSniff: neck += (52 + 6 * Mathf.Sin(t * 1.9f)) * Ease(0, 1.1f, t) * (1 - Ease(l - 0.9f, l, t)); head -= 14 * k; look += side * 9 * Mathf.Sin(t * 1.1f); break;
                case Toss: { float s = Mathf.Sin(t / l * Mathf.PI * 3) * k; neck -= 15 * s; head -= 17 * s; break; }
                case Snort: { float s = Ease(0.15f, 0.3f, t) * (1 - Ease(0.35f, 0.8f, t)); neck += 9 * s; head += 13 * s; break; }
                case Flank: look += side * 95 * k; neck += 10 * k; roll += side * -14 * k; break;
            }
            neckYaw = Mathf.Lerp(neckYaw, look, Follow(5.5f, dt));
            headYaw = Mathf.Lerp(headYaw, look, Follow(8, dt));
            bones[HorseBody.Neck].localRotation = Quaternion.Euler(neck, neckYaw * 0.6f - bend * 0.5f, roll * 0.4f - swing);
            bones[HorseBody.Head].localRotation = Quaternion.Euler(head, headYaw * 0.42f, roll);

            if (clock > earAt)
            {
                earAt = clock + Random.Range(0.25f, 2.6f);
                int one = Random.Range(0, 3);
                for (int i = 0; i < 2; i++) if (one == 2 || one == i) { earsTo[i] = Random.Range(-34f, 14f); earsTo[i + 2] = Random.Range(-12f, 58f); }
            }
            for (int i = 0; i < 2; i++)
            {
                ears[i] = Mathf.Lerp(ears[i], Mathf.Lerp(earsTo[i], -62, Mathf.Max(scared, 0.55f * gallop)), Follow(13, dt));
                ears[i + 2] = Mathf.Lerp(ears[i + 2], earsTo[i + 2] * (1 - scared), Follow(13, dt));
                bones[HorseBody.EarL + i].localRotation = Quaternion.Euler(ears[i], (i * 2 - 1) * ears[i + 2], 0);
            }

            // The tail hangs on a spring, swings with the croup and strikes at flies.
            if (clock > swishAt) { swishAt = clock + Random.Range(0.4f, 1) * (Random.value < 0.35f ? 9 : 1.2f); swish = Random.Range(-34f, 34f); }
            swish = Mathf.MoveTowards(swish, 0, dt * 45);
            tail.Pull(swish + 9 * Wave(phase - 0.2f) * step - turning * 0.12f + FogWeather.Gust * 16 * Mathf.Sin(clock * 3.1f + seed), 46, 4.5f, dt);
            float stream = Mathf.Clamp(speed * 6, 0, 52) + 16 * scared + 3 * bounce * Wave(2 * phase);
            bones[HorseBody.Tail].localRotation = Quaternion.Euler(stream * 0.7f, 0, tail.at * 0.55f);
            bones[HorseBody.TailEnd].localRotation = Quaternion.Euler(stream * 0.3f + 4 * Wave(2 * phase) * moving, 0, tail.at * 0.9f + 3 * Mathf.Sin(clock * 1.3f + seed));
        }
    }
}
