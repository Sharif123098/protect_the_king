using UnityEngine;

namespace ProtectTheKing
{
    /// A body that falls by its own weight. Fifteen points with bones between them take over the pose and the speed a body has at this moment, get the push of the blow where it struck, and then only weight, ground and joints decide.
    /// For anybody with two arms, two legs and a head whose bones are transforms. Nothing in here costs anything while nobody falls.
    /// Use: Take one, Watch in the frame of the blow, Begin one frame later, then Step and Show every frame until it Rests, and Release it.
    public sealed class Tumble
    {
        /// The bones it moves. limbs: left arm, right arm, left leg, right leg, with three each: upper, lower, hand or foot. waist and nape may be missing.
        public struct Bones
        {
            public Transform root, hips, waist, chest, neck, nape, head;
            public Transform[] limbs;
            /// 1 for a man of 1.8 m; how far the middle of the skull is above its bone; how thick the trunk is; how far hands and feet reach beyond their joint.
            public float size, crown, trunk, palm;
            /// Its legs are not there.
        }

        const int Head = 0, Neck = 1, Hips = 2, Arm = 3, Leg = 5, Elbow = 7, Hand = 9, Knee = 11, Foot = 13, Points = 15, Most = 8;
        const float Weight = 9.8f, Fastest = 9, Rub = 0.5f;
        const int Earth = 1; // the layer of everything that does not move

        enum Kind : byte { Bone, NotNearer }
        struct Stick { public int a, b; public float length, now; public Kind kind; }

        static readonly Tumble[] all = new Tumble[Most];
        /// Inverse weights: a skull is swung more easily than hips.
        static readonly float[] light = { 0.75f, 0.45f, 0.35f, 0.5f, 0.5f, 0.45f, 0.45f, 1, 1, 1.5f, 1.5f, 0.75f, 0.75f, 1.1f, 1.1f };
        static readonly RaycastHit[] rays = new RaycastHit[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() => System.Array.Clear(all, 0, Most);

        /// One that nobody uses just now, or null: so many bodies at once are enough.
        public static Tumble Take()
        {
            for (int i = 0; i < Most; i++)
            {
                all[i] ??= new Tumble();
                if (all[i].taken) continue;
                all[i].taken = true;
                return all[i];
            }
            return null;
        }
        public void Release() => taken = false;

        bool taken, alive;
        Bones b;
        // Seen from a place near the body, so that small steps stay exact far away from the middle of the world.
        Vector3 origin;
        readonly Vector3[] at = new Vector3[Points], was = new Vector3[Points], speed = new Vector3[Points], seen = new Vector3[Points];
        readonly float[] thick = new float[Points];
        readonly Stick[] sticks = new Stick[40];
        int count;
        readonly Vector3[] bend = new Vector3[4]; // to which side elbows and knees may go, as seen from the trunk
        readonly float[] firm = new float[4]; // seconds that a limb still holds
        // Three patches of ground: below chest, hips and feet.
        readonly Vector3[] ground = new Vector3[3], normal = new Vector3[3];
        int probe;
        /// For the films: the ground is level, where its feet are.
        internal static bool Level;
        float owed, calm;
        // Trees, roots and rocks around it, and whether something that was built stands there.
        readonly Solids.Solid[] wood = new Solids.Solid[6];
        static readonly Collider[] walls = new Collider[6];
        int woods;
        bool walled;
        Vector3 looked;
        /// The halves of long bones lie between two points: these also have to stay out.
        static readonly (int a, int b)[] halves = { (Neck, Hips), (Arm, Elbow), (Arm + 1, Elbow + 1), (Elbow, Hand), (Elbow + 1, Hand + 1), (Leg, Knee), (Leg + 1, Knee + 1), (Knee, Foot), (Knee + 1, Foot + 1) };

        // How the bones lay when it began.
        readonly Quaternion[] limb0 = new Quaternion[12];
        readonly Vector3[] upper0 = new Vector3[4], lower0 = new Vector3[4], tip0 = new Vector3[4];
        Quaternion hips0, waist0, chest0, neck0, nape0, head0, pelvis0, ribs0;
        Vector3 nod0;

        public bool Rests { get; private set; }
        /// Seconds since it began.
        public float Age { get; private set; }
        /// The hips in the world.
        public Vector3 Middle => origin + at[Hips];
        /// How fast the trunk moves.
        public Vector3 Speed => (speed[Neck] + speed[Hips]) * 0.5f;
        /// Lies on its belly.
        public bool FaceDown => (Trunk(Arm) * Vector3.forward).y < 0;
        /// From the hips to the head, level.
        public Vector3 Along { get { Vector3 v = at[Neck] - at[Hips]; v.y = 0; return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward; } }

        /// Remembers how the body is held in the frame of the blow, to know in the next how fast every part moves.
        public void Watch(in Bones bones)
        {
            b = bones;
            Read(seen);
            Vector3 root = b.root.position;
            var back = Quaternion.Inverse(b.root.rotation);
            for (int i = 0; i < Points; i++) seen[i] = back * (seen[i] - root);
        }

        void Read(Vector3[] into)
        {
            into[Head] = b.head.position + b.head.up * (b.crown * b.size);
            into[Neck] = b.neck.position;
            into[Hips] = b.hips.position;
            for (int i = 0; i < 4; i++)
            {
                into[Arm + i] = b.limbs[i * 3].position;
                into[(i < 2 ? Elbow : Knee - 2) + i] = b.limbs[i * 3 + 1].position;
                into[(i < 2 ? Hand : Foot - 2) + i] = b.limbs[i * 3 + 2].position;
            }
        }
        static int Joint(int limb) => (limb < 2 ? Elbow : Knee - 2) + limb;
        static int End(int limb) => (limb < 2 ? Hand : Foot - 2) + limb;

        /// It loses its footing now. going: how fast the whole body moves; since: seconds since Watch, 0 when it was not watched. alive: it puts out its hands and holds on to what stands.
        /// failing: the limb that gives way at once, or -1 (0 left arm, 1 right arm, 2 left leg, 3 right leg). holds: seconds that the other leg still carries.
        public void Begin(Vector3 going, float since, bool alive, int failing, float holds)
        {
            this.alive = alive;
            origin = b.hips.position;
            Read(at);
            Vector3 root = b.root.position;
            var turn = b.root.rotation;
            var back = Quaternion.Inverse(turn);
            for (int i = 0; i < Points; i++)
            {
                Vector3 moved = since > 1e-4f ? turn * (back * (at[i] - root) - seen[i]) / since : Vector3.zero;
                speed[i] = going + (moved.sqrMagnitude < 150 ? Vector3.ClampMagnitude(moved, 6) : Vector3.zero);
                at[i] -= origin;
                thick[i] = (i == Head ? 0.1f : i <= Leg + 1 ? b.trunk : i >= Hand && i < Knee || i >= Foot ? 0.045f : 0.055f) * b.size;
            }
            for (int i = 0; i < 4; i++) firm[i] = i == failing ? 0 : i < 2 ? 0.2f : holds;
            for (int i = 0; i < 3; i++) { normal[i] = Vector3.up; ground[i] = root - origin; }
            for (int i = 0; i < 3; i++) Probe();
            Look();
            Tie();
            Remember();
            Age = owed = calm = 0;
            Rests = false;
        }

        // ---- The blow

        /// A push at a place in the world. quick: metres per second for what is struck; the rest of the body takes its share by how near it is.
        public void Hit(Vector3 place, Vector3 way, float quick)
        {
            place -= origin;
            int near = 0;
            float least = float.MaxValue;
            for (int i = 0; i < Points; i++) { float d = (at[i] - place).sqrMagnitude; if (d < least) { least = d; near = i; } }
            for (int i = 0; i < Points; i++)
            {
                float d = (at[i] - at[near]).magnitude / b.size, share = i == near ? 1 : 0.75f * Mathf.Exp(-d * d * 7) + (near >= Knee ? 0.03f : 0.12f);
                speed[i] += way * (quick * share);
            }
            Rests = false;
            calm = 0;
            Age = Mathf.Min(Age, 1);
        }

        /// It died while it fell: nothing holds any more.
        public void Slacken() { alive = false; firm[0] = firm[1] = firm[2] = firm[3] = 0; }

        /// Something stands in its way: the body is put back so far and loses its speed in that direction.
        public void Hold(Vector3 back)
        {
            Vector3 way = back.normalized;
            for (int i = 0; i < Points; i++)
            {
                at[i] += back;
                float into = Vector3.Dot(speed[i], way);
                if (into < 0) speed[i] -= way * (into * 1.15f);
            }
        }

        // ---- What holds it together

        void Add(int a, int c, Kind kind, float length)
        {
            float is_ = (at[a] - at[c]).magnitude;
            // A limit that the pose breaks already comes on slowly.
            sticks[count++] = new Stick { a = a, b = c, kind = kind, length = kind == Kind.Bone ? is_ : length, now = kind == Kind.Bone ? is_ : Mathf.Min(is_, length) };
        }

        static float Bent(float a, float c, float cosine) => Mathf.Sqrt(a * a + c * c + 2 * a * c * cosine);

        void Tie()
        {
            count = 0;
            float Far(int a, int c) => (at[a] - at[c]).magnitude;
            Add(Neck, Arm, Kind.Bone, 0); Add(Neck, Arm + 1, Kind.Bone, 0); Add(Arm, Arm + 1, Kind.Bone, 0);
            Add(Hips, Leg, Kind.Bone, 0); Add(Hips, Leg + 1, Kind.Bone, 0); Add(Leg, Leg + 1, Kind.Bone, 0);
            Add(Neck, Hips, Kind.Bone, 0); Add(Arm, Hips, Kind.Bone, 0); Add(Arm + 1, Hips, Kind.Bone, 0); Add(Leg, Neck, Kind.Bone, 0); Add(Leg + 1, Neck, Kind.Bone, 0);
            // The spine turns in itself only so far.
            Add(Arm, Leg, Kind.NotNearer, Far(Arm, Leg) * 0.93f); Add(Arm + 1, Leg + 1, Kind.NotNearer, Far(Arm + 1, Leg + 1) * 0.93f);
            Add(Neck, Head, Kind.Bone, 0);
            float spine = Far(Neck, Hips), skull = Far(Neck, Head), wide = 0.13f * b.size;
            Add(Head, Hips, Kind.NotNearer, Bent(spine, skull, 0.35f));
            for (int i = 0; i < 4; i++)
            {
                int from = Arm + i, mid = Joint(i), end = End(i);
                float a = Far(from, mid), c = Far(mid, end);
                Add(from, mid, Kind.Bone, 0); Add(mid, end, Kind.Bone, 0);
                Add(from, end, Kind.NotNearer, (a + c) * (i < 2 ? 0.34f : 0.4f));
                if (i < 2) { Add(mid, Hips, Kind.NotNearer, spine * 0.45f); Add(end, Hips, Kind.NotNearer, spine * 0.4f); Add(end, Neck, Kind.NotNearer, spine * 0.35f); }
                else { Add(mid, Neck, Kind.NotNearer, spine * 0.75f); Add(mid, i == 2 ? Leg + 1 : Leg, Kind.NotNearer, a * 0.6f); }
            }
            Add(Knee, Knee + 1, Kind.NotNearer, wide); Add(Foot, Foot + 1, Kind.NotNearer, wide);
            // Elbows and knees go on bending to the side they are bent to.
            for (int i = 0; i < 4; i++)
            {
                var trunk = Trunk(i < 2 ? Arm : Leg);
                Vector3 off = Off(i, out _);
                bend[i] = off.magnitude > 0.05f * b.size ? Quaternion.Inverse(trunk) * off.normalized : i < 2 ? new Vector3(0, 0, -1) : new Vector3(0, 0, 1);
            }
        }

        /// How far elbow or knee is off the straight line of its limb.
        Vector3 Off(int limb, out float part)
        {
            Vector3 from = at[Arm + limb], line = at[End(limb)] - from, to = at[Joint(limb)] - from;
            part = Mathf.Clamp01(Vector3.Dot(to, line) / Mathf.Max(1e-5f, line.sqrMagnitude));
            return to - line * part;
        }

        /// How the trunk lies, at the shoulders (Arm) or at the hips (Leg): x to its right, y to the head.
        Quaternion Trunk(int side)
        {
            Vector3 up = at[Neck] - at[Hips], ahead = Vector3.Cross(at[side + 1] - at[side], up);
            return ahead.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(ahead, up) : Quaternion.identity;
        }

        // ---- Time

        static int Patch(int point) => point <= Neck || point == Arm || point == Arm + 1 || point >= Elbow && point < Knee ? 0 : point >= Knee ? 2 : 1;

        /// Looks at one of the three patches of ground.
        void Probe()
        {
            if (Level) return;
            probe = (probe + 1) % 3;
            Vector3 spot = probe == 0 ? at[Neck] : probe == 1 ? at[Hips] : (at[Foot] + at[Foot + 1]) * 0.5f;
            int many = Physics.RaycastNonAlloc(origin + new Vector3(spot.x, Mathf.Max(spot.y, at[Hips].y) + 0.6f, spot.z), Vector3.down, rays, 6, Earth, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < many; i++)
            {
                if (rays[i].distance >= best || rays[i].normal.y < 0.55f || rays[i].collider is CharacterController || rays[i].rigidbody != null) continue;
                best = rays[i].distance;
                ground[probe] = rays[i].point - origin;
                normal[probe] = rays[i].normal;
            }
        }

        /// What stands so near that it could fall against it.
        void Look()
        {
            looked = at[Hips];
            woods = 0;
            walled = false;
            if (Level) return;
            woods = Solids.Near(Middle, 3.6f, wood);
            int many = Physics.OverlapSphereNonAlloc(Middle, 1.9f, walls, Earth, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < many; i++) if (!(walls[i] is TerrainCollider || walls[i] is CharacterController)) walled = true;
        }

        void Clear()
        {
            for (int k = 0; k < woods; k++)
            {
                for (int i = 0; i < Points; i++) { Vector3 p = origin + at[i]; if (Solids.Out(wood[k], ref p, thick[i], true)) at[i] = p - origin; }
                foreach (var (a, c) in halves)
                {
                    Vector3 middle = origin + (at[a] + at[c]) * 0.5f, p = middle;
                    if (!Solids.Out(wood[k], ref p, Mathf.Min(thick[a], thick[c]), true)) continue;
                    at[a] += p - middle; at[c] += p - middle;
                }
            }
        }

        /// Nothing of it goes through a wall or into a rock: seen from where the hips were, every part has to be in sight.
        void Against(Vector3 before)
        {
            Vector3 from = origin + before + Vector3.up * 0.05f;
            for (int n = 0; n < Points; n++)
            {
                int i = n == 0 ? Hips : n == Hips ? 0 : n; // the hips first
                Vector3 way = origin + at[i] - from;
                float far = way.magnitude;
                if (far < 0.01f) continue;
                way /= far;
                int many = Physics.RaycastNonAlloc(from, way, rays, far + thick[i], Earth, QueryTriggerInteraction.Ignore), hit = -1;
                for (int k = 0; k < many; k++) if (!(rays[k].collider is TerrainCollider || rays[k].collider is CharacterController) && rays[k].rigidbody == null && (hit < 0 || rays[k].distance < rays[hit].distance)) hit = k;
                if (hit >= 0)
                {
                    Vector3 side = rays[hit].normal;
                    float deep = thick[i] - Vector3.Dot(origin + at[i] - rays[hit].point, side);
                    if (deep > 0)
                    {
                        at[i] += side * deep;
                        float into = Vector3.Dot(speed[i], side);
                        if (into < 0) speed[i] -= side * (into * 1.1f);
                    }
                }
                if (n == 0) from = origin + at[Hips] + Vector3.up * 0.05f;
            }
        }

        public void Step(float dt)
        {
            if (Rests) return;
            owed += dt;
            if (owed < 0.004f) return; // time holds its breath
            dt = Mathf.Min(owed, 0.07f);
            owed = 0;
            Age += dt;
            Probe();
            if ((at[Hips] - looked).sqrMagnitude > 0.8f) Look();
            int parts = Mathf.CeilToInt(dt / 0.0175f);
            Vector3 before = at[Hips];
            for (int i = 0; i < parts; i++) Part(dt / parts);
            if (walled) Against(before);
            float most = 0;
            for (int i = 0; i < Foot; i++) most = Mathf.Max(most, speed[i].sqrMagnitude);
            calm = most < 0.03f ? calm + dt : 0;
            if (calm > 0.2f || Age > 4) Rests = true;
        }

        void Part(float h)
        {
            // The longer it lies the less it stirs.
            float keep = Mathf.Exp(-(0.35f + Mathf.Max(0, Age - 1.4f) * 3) * h);
            var ribs = Trunk(Arm);
            if (alive && Age < 0.9f) Brace(h, ribs);
            for (int i = 0; i < Points; i++)
            {
                speed[i].y -= Weight * h;
                speed[i] = Vector3.ClampMagnitude(speed[i] * keep, Fastest);
                was[i] = at[i];
                at[i] += speed[i] * h;
            }
            for (int i = 0; i < count; i++) if (sticks[i].kind == Kind.NotNearer) sticks[i].now = Mathf.MoveTowards(sticks[i].now, sticks[i].length, 1.6f * h * b.size);
            for (int i = 0; i < 4; i++) firm[i] -= h;
            for (int round = 0; round < 6; round++)
            {
                for (int i = 0; i < count; i++)
                {
                    ref var s = ref sticks[i];
                    Vector3 way = at[s.b] - at[s.a];
                    float far = way.magnitude;
                    if (far < 1e-5f || s.kind == Kind.NotNearer && far >= s.now) continue;
                    float la = light[s.a], lb = light[s.b], off = (far - s.now) / (far * (la + lb));
                    at[s.a] += way * (off * la);
                    at[s.b] -= way * (off * lb);
                }
                if (round % 2 == 0) for (int i = 0; i < 4; i++) Hinge(i, i < 2 ? ribs : Trunk(Leg));
                for (int i = 0; i < Points; i++)
                {
                    int patch = Patch(i);
                    float deep = Vector3.Dot(at[i] - ground[patch], normal[patch]) - thick[i];
                    if (deep >= 0) continue;
                    at[i] -= normal[patch] * deep;
                    // What presses on the ground rubs on it; a foot that still stands does not slide.
                    Vector3 slid = at[i] - was[i];
                    slid -= normal[patch] * Vector3.Dot(slid, normal[patch]);
                    float far = slid.magnitude, held = -deep * (i >= Foot && firm[i - Foot + 2] > 0 ? 3 : Rub);
                    if (far > 1e-6f) at[i] -= slid * Mathf.Min(1, held / far);
                }
                if (woods > 0 && round % 2 == 1) Clear();
            }
            for (int i = 0; i < Points; i++) speed[i] = (at[i] - was[i]) / h;
        }

        /// Joints bend one way only, and a leg that still carries does not fold.
        void Hinge(int limb, Quaternion trunk)
        {
            int from = Arm + limb, mid = Joint(limb), end = End(limb);
            Vector3 line = at[end] - at[from], side = trunk * bend[limb];
            float long_ = line.sqrMagnitude;
            if (long_ < 1e-5f) return;
            side -= line * (Vector3.Dot(side, line) / long_);
            float wrong = Vector3.Dot(Off(limb, out _), side);
            if (wrong < 0)
            {
                Vector3 back = side * (-wrong / Mathf.Max(0.05f, side.sqrMagnitude) * 0.5f);
                at[mid] += back; at[from] -= back * 0.4f; at[end] -= back * 0.6f;
            }
            if (limb < 2) return;
            // It still stands on this one.
            if (firm[limb] > 0)
            {
                float full = sticks[LegBone(limb)].length + sticks[LegBone(limb) + 1].length, far = Mathf.Sqrt(long_), least = full * 0.86f;
                if (far < least) { Vector3 push = line * ((least - far) / far * 0.5f * Mathf.Clamp01(firm[limb] * 8)); at[end] += push; at[from] -= push; }
            }
        }
        /// Where the bones of a leg are among the sticks, see Tie.
        static int LegBone(int limb) => 15 + 2 * 6 + (limb - 2) * 5;

        /// Whoever lives throws his hands where he is going to meet the ground.
        void Brace(float h, Quaternion ribs)
        {
            Vector3 going = Speed;
            going.y = 0;
            for (int i = 0; i < 2; i++)
            {
                if (firm[i] <= 0 && Age < 0.05f) continue;
                Vector3 to = at[Arm + i] + (Vector3.ClampMagnitude(going * 0.3f, 0.35f) + Vector3.down * 0.4f + ribs * new Vector3(i == 0 ? -0.12f : 0.12f, 0, 0.1f)) * b.size;
                speed[Hand + i] += Vector3.ClampMagnitude((to - at[Hand + i]) * (55 * h), 30 * h);
            }
        }

        // ---- Onto the bones

        void Remember()
        {
            pelvis0 = Quaternion.Inverse(Trunk(Leg));
            ribs0 = Quaternion.Inverse(Trunk(Arm));
            hips0 = b.hips.rotation;
            if (b.waist != null) waist0 = b.waist.rotation;
            chest0 = b.chest.rotation;
            neck0 = b.neck.rotation;
            if (b.nape != null) nape0 = b.nape.rotation;
            head0 = b.head.rotation;
            nod0 = at[Head] - at[Neck];
            for (int i = 0; i < 12; i++) limb0[i] = b.limbs[i].rotation;
            for (int i = 0; i < 4; i++)
            {
                upper0[i] = at[Joint(i)] - at[Arm + i];
                lower0[i] = at[End(i)] - at[Joint(i)];
                tip0[i] = -(limb0[i * 3 + 2] * Vector3.up) * (b.palm * b.size);
            }
        }

        static Quaternion Swing(Quaternion before, Vector3 from, Vector3 to) => from.sqrMagnitude < 1e-4f || to.sqrMagnitude < 1e-4f ? before : Quaternion.FromToRotation(before * from, to) * before;

        /// Puts the bones where the points are.
        public void Show()
        {
            Quaternion pelvis = Trunk(Leg) * pelvis0, ribs = Trunk(Arm) * ribs0;
            b.hips.SetPositionAndRotation(origin + at[Hips], pelvis * hips0);
            if (b.waist != null) b.waist.rotation = Quaternion.Slerp(pelvis, ribs, 0.5f) * waist0;
            b.chest.rotation = ribs * chest0;
            var nod = Swing(ribs, nod0, at[Head] - at[Neck]);
            b.neck.rotation = Quaternion.Slerp(ribs, nod, 0.4f) * neck0;
            if (b.nape != null) b.nape.rotation = Quaternion.Slerp(ribs, nod, 0.7f) * nape0;
            b.head.rotation = nod * head0;
            for (int i = 0; i < 4; i++)
            {
                int k = i * 3, end = End(i);
                var upper = Swing(i < 2 ? ribs : pelvis, upper0[i], at[Joint(i)] - at[Arm + i]);
                var lower = Swing(upper, lower0[i], at[end] - at[Joint(i)]);
                b.limbs[k].rotation = upper * limb0[k];
                b.limbs[k + 1].rotation = lower * limb0[k + 1];
                // Hands and feet lie on the ground and do not go into it.
                Vector3 tip = lower * tip0[i];
                int patch = i < 2 ? 0 : 2;
                float deep = Vector3.Dot(at[end] + tip - ground[patch], normal[patch]) - 0.02f * b.size;
                if (deep < 0) lower = Quaternion.FromToRotation(tip, tip - normal[patch] * deep) * lower;
                b.limbs[k + 2].rotation = lower * limb0[k + 2];
            }
        }
    }
}
