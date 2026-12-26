using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// A horse that walks, trots or gallops the way its own transform moves. It carries a rider or draws the king's cart, and can run away.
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

        readonly float[] lifts = new float[4];
        Vector3 last;
        float speed, turning, yaw, climb, phase, clock, moving, gallop, seed, habitAt, habitTime, fear, waited, nextCall;
        int habit; // 1 shakes its head, 2 paws the ground, 3 looks around
        bool ready, rough;
        float gone = -1; // seconds since it ran away
        Vector3 flight;
        Transform home;

        /// Where a rider sits, as seen from its own feet. Moves with its step.
        public Vector3 Seat { get; private set; } = new Vector3(0, HorseBody.Saddle, -0.03f);
        public bool Away => gone >= 0;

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

        void Awake() { seed = Random.value * 100; phase = Random.value; habitAt = Random.Range(2f, 9f); nextCall = Time.time + Random.Range(20f, 70f); home = transform.parent; }

        /// Something frightens it: ears back, head up.
        public void Scare(float seconds) => fear = Mathf.Max(fear, seconds);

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

        void Update()
        {
            if (frame == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (Away) Run(dt);
            Travel(dt);
            Voice();
            waited += dt;
            if (eye == null) eye = Camera.main;
            float away = !skin.isVisible || eye == null ? float.MaxValue : Vector3.Distance(eye.transform.position, transform.position);
            if (away > FarAway) { Seat = new Vector3(0, HorseBody.Saddle, -0.03f); waited = 0; return; }
            if (away > (rough ? Rough - 1.5f : Rough) != rough) skin.sharedMesh = (rough = !rough) ? far : near;
            Move(Mathf.Min(waited, 0.1f));
            waited = 0;
        }

        /// One step without the game running, for pictures.
        public void Rehearse(float dt) { Travel(dt); Move(dt); }

        /// Reads how it really moves.
        void Travel(float dt)
        {
            Vector3 at = transform.position, moved = at - last;
            float heading = transform.eulerAngles.y;
            if (!ready || moved.sqrMagnitude > 9) { moved = Vector3.zero; yaw = heading; speed = turning = climb = 0; ready = true; }
            last = at;
            clock += dt;
            float level = Vector3.Dot(moved, transform.forward) / dt, soft = 1 - Mathf.Exp(-9 * dt);
            speed = Mathf.Lerp(speed, level, soft);
            turning = Mathf.Lerp(turning, Mathf.DeltaAngle(yaw, heading) / dt, soft);
            yaw = heading;
            if (Mathf.Abs(speed) > 0.6f) climb = Mathf.Lerp(climb, Mathf.Clamp(Mathf.Atan2(moved.y / dt, Mathf.Abs(speed)) * Mathf.Rad2Deg, -24, 24), 1 - Mathf.Exp(-5 * dt));
            moving = Mathf.MoveTowards(moving, Mathf.Clamp01(Mathf.Abs(speed) / 0.8f + Mathf.Abs(turning) / 70), dt * 5);
            gallop = Mathf.MoveTowards(gallop, speed > 5.8f ? 1 : speed < 5.2f ? 0 : gallop, dt * 3);
            fear = Mathf.Max(0, fear - dt);
        }

        void Voice()
        {
            if (Time.time < nextCall) return;
            nextCall = Time.time + Random.Range(30f, 110f) * (Guard.Alarmed ? 0.3f : 1);
            if (!Away) { Sounds.Play(Noise.HorseCall, transform.position + Vector3.up * 2, Guard.Alarmed ? 1 : 0.5f); habit = 1; habitTime = 0; }
        }

        static float Ease(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3 - 2 * t); }

        void Move(float dt)
        {
            float v = Mathf.Max(Mathf.Abs(speed), Mathf.Abs(turning) * 0.012f), trot = Mathf.InverseLerp(1.9f, 2.8f, v) * (1 - gallop);
            // Strides in a second, and how much of each a foot is on the ground.
            float beat = Mathf.Lerp(Mathf.Lerp(0.55f + v * 0.27f, 0.85f + v * 0.16f, trot), 1.25f + v * 0.09f, gallop), ground = Mathf.Lerp(Mathf.Lerp(0.64f, 0.5f, trot), 0.36f, gallop);
            phase = Mathf.Repeat(phase + beat * dt * Mathf.Sign(speed + 0.01f), 1);
            float round = phase * Mathf.PI * 2, breath = Mathf.Sin(clock * 1.7f + seed);

            // In a walk the trunk sways, in a trot it bounces, in a gallop it rocks.
            float up = moving * (0.012f * Mathf.Sin(round * 2) * (1 - trot) + 0.04f * Mathf.Sin(round * 2 + 0.6f) * trot + 0.07f * Mathf.Sin(round) * gallop) + 0.003f * breath;
            float pitch = -climb + moving * (1.2f * Mathf.Sin(round * 2 + 1) + 6 * gallop * Mathf.Sin(round + 1.2f)), roll = moving * 1.6f * Mathf.Sin(round) * (1 - gallop) - Mathf.Clamp(turning * speed * 0.02f, -9, 9);
            var trunk = Quaternion.Euler(pitch, 0, roll);
            Vector3 middle = HorseBody.Rest(HorseBody.Trunk) + new Vector3(0, up - 0.03f * gallop, 0);
            bones[HorseBody.Trunk].SetLocalPositionAndRotation(middle, trunk);
            Seat = middle + trunk * new Vector3(0, HorseBody.Saddle - 1.15f, -0.03f);

            for (int leg = 0; leg < 4; leg++) Leg(leg, dt, v, beat, ground, trot, middle, trunk);
            HeadAndTail(dt, round, pitch, breath);
        }

        /// When in the stride each foot comes: one after the other in a walk, crosswise in a trot, in two pairs in a gallop.
        static readonly float[] walk = { 0.25f, 0.75f, 0, 0.5f }, cross = { 0, 0.5f, 0.5f, 0 }, leap = { 0.5f, 0.62f, 0, 0.12f };

        void Leg(int leg, float dt, float v, float beat, float ground, float trot, Vector3 middle, Quaternion trunk)
        {
            bool hind = leg > 1;
            float offset = gallop > 0.5f ? leap[leg] : trot > 0.5f ? cross[leg] : walk[leg], at = Mathf.Repeat(phase + offset, 1), half = 0.5f * v * ground / beat, z, high = 0;
            if (at < ground) z = Mathf.Lerp(half, -half, at / ground);
            else
            {
                float t = (at - ground) / (1 - ground);
                z = Mathf.Lerp(-half, half, t * t * (3 - 2 * t));
                high = Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI) * (0.11f + 0.12f * trot + 0.2f * gallop);
            }
            z *= Mathf.Sign(speed + 0.01f);
            bool wasUp = lifts[leg] > 0;
            if (wasUp && high <= 0 && moving > 0.5f) Sounds.Play(Noise.Hoof, transform.position, Mathf.Clamp01(0.25f + v * 0.08f));
            lifts[leg] = high;
            z *= moving; high *= moving;
            if (habit == 2 && leg == 1 && moving < 0.3f)
            {
                float k = Ease(0, 0.4f, habitTime) * (1 - Ease(2, 2.4f, habitTime)), s = Mathf.Sin(habitTime * 7);
                z += (0.2f + 0.16f * s) * k; high += (0.13f + 0.1f * Mathf.Cos(habitTime * 7)) * k;
            }

            // Upper and lower bone reach for the fetlock. Knees bend to the front, hocks to the back.
            Vector3 rest = HorseBody.Joint(leg), joint = middle + trunk * (rest - HorseBody.Rest(HorseBody.Trunk));
            float slope = Mathf.Tan(climb * Rad) * (rest.z + z);
            Vector3 foot = new Vector3(rest.x, HorseBody.Hoof + high + slope, rest.z + z + (hind ? -0.05f : 0.02f)), d = foot - joint;
            const float a = HorseBody.Upper, b = HorseBody.Cannon;
            float far = Mathf.Clamp(d.magnitude, 0.3f, (a + b) * 0.998f), aim = Mathf.Atan2(-d.z, -d.y) * Mathf.Rad2Deg;
            float first = Mathf.Acos(Mathf.Clamp((a * a + far * far - b * b) / (2 * a * far), -1, 1)) * Mathf.Rad2Deg, second = Mathf.Acos(Mathf.Clamp((b * b + far * far - a * a) / (2 * b * far), -1, 1)) * Mathf.Rad2Deg, bend = hind ? 1 : -1;
            float upper = aim + first * bend, lower = aim - second * bend;
            int bone = HorseBody.Legs + leg * 3;
            bones[bone].localRotation = Quaternion.Inverse(trunk) * Quaternion.Euler(upper, 0, 0);
            bones[bone + 1].localRotation = Quaternion.Euler(lower - upper, 0, 0);
            bones[bone + 2].localRotation = Quaternion.Euler(-lower - climb + high * 260, 0, 0);
        }

        void HeadAndTail(float dt, float round, float pitch, float breath)
        {
            if (habit != 0)
            {
                habitTime += dt;
                if (habitTime > (habit == 1 ? 1.1f : 2.6f)) { habit = 0; habitAt = clock + Random.Range(3f, 12f); }
            }
            else if (clock > habitAt) { habit = moving > 0.3f ? 1 : Random.Range(1, 4); habitTime = 0; }

            float scared = Mathf.Clamp01(fear * 2), nod = moving * (Mathf.Lerp(5, 2, Mathf.InverseLerp(2, 4, speed)) * Mathf.Sin(round * 2 + 0.8f) + 7 * gallop * Mathf.Sin(round + 0.4f)), low = (1 - moving) * (6 + 4 * Mathf.Sin(clock * 0.23f + seed));
            float neck = -pitch * 0.5f + nod + low + gallop * 16 - 20 * scared, head = -nod * 0.6f - low * 0.3f - gallop * 14 + 10 * scared + breath, side = Mathf.Clamp(turning * 0.22f, -24, 24), shake = 0;
            if (habit == 1) shake = Mathf.Sin(habitTime * 26) * 13 * Mathf.Sin(Mathf.Clamp01(habitTime / 1.1f) * Mathf.PI);
            if (habit == 3) side += 32 * Mathf.Sin(habitTime / 2.6f * Mathf.PI) * (seed > 50 ? 1 : -1);
            bones[HorseBody.Neck].localRotation = Quaternion.Euler(neck, side * 0.6f, shake * 0.4f);
            bones[HorseBody.Head].localRotation = Quaternion.Euler(head, side * 0.4f, shake);
            float swish = Mathf.Sin(clock * 1.3f + seed) * 9 + Mathf.Max(0, Mathf.Sin(clock * 0.41f + seed)) * Mathf.Sin(clock * 5) * 16, stream = Mathf.Clamp(speed * 6, 0, 52) + 14 * scared;
            bones[HorseBody.Tail].localRotation = Quaternion.Euler(stream * 0.7f, 0, swish * 0.6f);
            bones[HorseBody.TailEnd].localRotation = Quaternion.Euler(stream * 0.3f + 4 * Mathf.Sin(round * 2), 0, swish);
        }
    }
}
