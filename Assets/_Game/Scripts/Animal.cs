using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// A dog, cat, hen, sheep, goat, pig or cow. Wanders about its home, eats, rests, shies away from people and creatures. Town moves it.
    /// The feet stay where they are while they carry it: a step is as long as the way it makes.
    public sealed partial class Animal : MonoBehaviour
    {
        enum Act { Stand, Eat, Look, Sit, Lie, Wash, Scrape }

        [SerializeField] Beast kind;
        [SerializeField] int coat;
        [SerializeField] float range = 4;
        [SerializeField] Townsman friend; // whom a dog follows
        [SerializeField, HideInInspector] Transform frame;
        [SerializeField, HideInInspector] Transform[] bones;
        [SerializeField, HideInInspector] SkinnedMeshRenderer skin;
        [SerializeField, HideInInspector] Mesh near, far;

        public Beast Kind => kind;
        internal float Girth => kind == Beast.Cow ? 0.62f : kind == Beast.Pig ? 0.36f : kind == Beast.Sheep || kind == Beast.Goat ? 0.3f : kind == Beast.Dog ? 0.2f : 0.12f;

        BeastFrame f;
        Vector3 home, goal, heading;
        Act act;
        bool going, rough, scared;
        float pace, speed, thinkAt, until, clock, size, seed;
        float round, steps, sit, lie, eat, look, yaw, yawTo, wag, wash, scrape, flap, tilt, foreY, hindY, slope, lift;
        float waited;

        /// Call before Build. range: how far it goes from the place where it stands now.
        public void Setup(Beast what, int which, float range, Townsman friend = null) { kind = what; coat = which; this.range = range; this.friend = friend; }

        public void Build(Material body)
        {
            var old = transform.Find("Animal Body");
            if (old != null) DestroyImmediate(old.gameObject);
            frame = new GameObject("Animal Body").transform;
            frame.SetParent(transform, false);
            frame.localScale = Vector3.one * (0.93f + coat * 7 % 5 * 0.035f);
            string name = kind + " " + (coat % AnimalBody.Coats + 1);
            near = Drawn(name, true);
            far = Drawn(name + " Far", false);
            bones = new Transform[AnimalBody.Count];
            for (int i = 0; i < bones.Length; i++)
            {
                int parent = AnimalBody.Parent(i);
                bones[i] = new GameObject("Bone " + i).transform;
                bones[i].SetParent(parent < 0 ? frame : bones[parent], false);
                bones[i].localPosition = AnimalBody.Rest(kind, i) - (parent < 0 ? Vector3.zero : AnimalBody.Rest(kind, parent));
            }
            var m = AnimalBody.Frame(kind);
            float high = m.head.y + m.skull * 2.5f, length = m.head.z + m.face - m.rear + 0.4f;
            skin = frame.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = near;
            skin.bones = bones;
            skin.rootBone = frame;
            skin.localBounds = new Bounds(new Vector3(0, high * 0.5f, 0.1f), new Vector3(m.side * 4 + 0.3f, high * 1.3f, length * 1.25f));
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
            if (!Figure.Meshes.TryGetValue(name, out var mesh) || mesh == null) Figure.Meshes[name] = mesh = AnimalBody.Draw(name, kind, coat % AnimalBody.Coats, fine);
            return mesh;
        }

        /// Called once by Town.
        internal void Settle()
        {
            f = AnimalBody.Frame(kind);
            size = frame.localScale.x;
            seed = Random.value * 100;
            clock = seed;
            home = goal = transform.position;
            heading = Walker.Flat(transform.forward).normalized;
            round = Random.value;
            foreY = hindY = transform.position.y;
            until = Random.Range(0f, 6f);
            if (kind == Beast.Cow || kind == Beast.Sheep) { if (Random.value < 0.4f) { act = Act.Lie; lie = 1; until += 20; } }
            else if (kind == Beast.Cat && Random.value < 0.5f) { act = Act.Sit; sit = 1; until += 8; }
        }

        /// Somebody has it in his arms.
        internal bool Carried { get => carried; set { carried = value; going = false; if (!value) { foreY = hindY = transform.position.y; until = 0; } } }
        bool carried;

        /// It runs away from there, whoever stands about.
        internal void Bolt(Vector3 from, float far)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector3 here = transform.position, to = here + Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * Walker.Flat(here - from).normalized * far * Random.Range(0.6f, 1);
                if (NavMesh.Raycast(here, to, out var hit, NavMesh.AllAreas)) to = hit.position;
                if ((to - here).sqrMagnitude < 4 && i < 5) continue;
                home = to; // it feels at home there for now
                Go(to, f.run);
                break;
            }
            flap = 1;
            until = Time.time + 1;
        }

        internal void Live(float dt, float now, Vector3 eye)
        {
            if (carried) { flap = Mathf.Max(flap, Mathf.PerlinNoise(now, seed) > 0.62f ? 1 : 0); Pose(Mathf.Min(dt, 0.1f)); return; }
            if (now >= thinkAt) Think(now);
            Follow(dt, eye);
        }

        /// Moves it, and draws it as finely as it is seen.
        void Follow(float dt, Vector3 eye)
        {
            float away = (transform.position - eye).sqrMagnitude;
            Walk(dt, away);
            waited += dt;
            if (!skin.isVisible) return;
            if (away > 13 * 13 != rough) skin.sharedMesh = (rough = !rough) ? far : near;
            if (away > 28 * 28 && ((Time.frameCount + (int)seed) & 1) == 0) return;
            Pose(Mathf.Min(waited, 0.1f));
            waited = 0;
        }

        // ---- What it wants

        void Think(float now)
        {
            bool shy = kind == Beast.Hen || kind == Beast.Cat;
            thinkAt = now + Random.Range(0.2f, 0.45f);
            Vector3 here = transform.position;
            if (Town.Danger(here, 20))
            {
                if (!going || !scared) { scared = true; Flee(here, Guard.DangerPlace, f.run * Random.Range(0.75f, 1)); }
                until = now + Random.Range(3f, 6f);
                return;
            }
            if (scared && !going) scared = false;
            if (shy || kind == Beast.Sheep || kind == Beast.Goat)
            {
                float reach = kind == Beast.Hen ? 1.9f : kind == Beast.Cat ? 1.6f : 1.4f;
                if (Close(here, reach, out var who))
                {
                    Flee(here, who, f.run * Random.Range(0.6f, 1));
                    if (kind == Beast.Hen) { flap = 1; if (Town.Heard(here, 9) && Random.value < 0.5f) Sounds.Play(Noise.Rustle, here, 0.25f); }
                    until = now + Random.Range(1f, 3f);
                    return;
                }
            }
            if (friend != null && friend.isActiveAndEnabled)
            {
                Vector3 to = friend.Position - here;
                float d = to.magnitude;
                if (d > 2.6f && d < 30) { Go(friend.Position - to / d * 1.3f + Quaternion.Euler(0, seed * 40, 0) * Vector3.forward * 0.7f, Mathf.Clamp(0.9f + d * 0.45f, 1.2f, f.run)); wag = 1; until = now + Random.Range(1f, 4f); return; }
                if (!going && Random.value < 0.3f) { yawTo = Mathf.Clamp(Vector3.SignedAngle(heading, to, Vector3.up), -70, 70); wag = Random.value < 0.7f ? 1 : 0.2f; }
            }
            if (going || now < until) return;
            Choose(now, here);
        }

        void Choose(float now, Vector3 here)
        {
            float r = Random.value;
            act = Act.Stand;
            yawTo = 0;
            wag = kind == Beast.Dog ? Random.Range(0f, 1f) : 0.3f;
            until = now + Random.Range(2f, 6f);
            bool grazes = kind == Beast.Cow || kind == Beast.Sheep || kind == Beast.Goat || kind == Beast.Pig;
            if (kind == Beast.Hen)
            {
                if (r < 0.52f) { act = Act.Eat; until = now + Random.Range(1.5f, 5f); }
                else if (r < 0.62f) { act = Act.Scrape; until = now + Random.Range(1.2f, 2.4f); }
                else if (r < 0.72f) { act = Act.Look; until = now + Random.Range(1f, 2.5f); }
                else Roam(here, 1.8f, f.pace * Random.Range(0.6f, 1.2f));
            }
            else if (kind == Beast.Cat)
            {
                if (r < 0.35f) { act = Act.Sit; until = now + Random.Range(8f, 25f); }
                else if (r < 0.55f) { act = Act.Wash; until = now + Random.Range(5f, 12f); }
                else if (r < 0.65f) { act = Act.Lie; until = now + Random.Range(15f, 45f); }
                else Roam(here, range, f.pace * Random.Range(0.7f, 1.3f));
            }
            else if (kind == Beast.Dog)
            {
                if (r < 0.32f) { act = Act.Sit; until = now + Random.Range(4f, 14f); }
                else if (r < 0.52f) { act = Act.Eat; until = now + Random.Range(1.5f, 4f); } // sniffs
                else if (r < 0.6f) { act = Act.Lie; until = now + Random.Range(8f, 25f); }
                else if (r < 0.68f) { act = Act.Look; yawTo = Random.Range(-60f, 60f); }
                else Roam(here, range, f.pace * Random.Range(0.8f, 1.9f));
            }
            else if (grazes)
            {
                if (r < 0.48f) { act = Act.Eat; until = now + Random.Range(5f, 16f); }
                else if (r < 0.6f) { act = Act.Look; yawTo = Random.Range(-55f, 55f); until = now + Random.Range(3f, 8f); }
                else if (r < (kind == Beast.Goat ? 0.62f : 0.7f)) { act = Act.Lie; until = now + Random.Range(25f, 70f); }
                else Roam(here, 3, f.pace * Random.Range(0.6f, 1));
            }
            if (act == Act.Sit || act == Act.Lie) yawTo = Random.Range(-50f, 50f);
        }

        void Roam(Vector3 here, float wide, float quick)
        {
            Vector3 place = here + Quaternion.Euler(0, Random.Range(-110f, 110f), 0) * heading * Random.Range(0.35f, 1f) * wide;
            if (Walker.Flat(place - home).sqrMagnitude > range * range) place = Vector3.Lerp(place, home + Town.Some(range * 0.6f), 0.7f);
            Go(place, quick);
        }

        void Flee(Vector3 here, Vector3 from, float quick)
        {
            Vector3 way = Walker.Flat(here - from).normalized;
            if (way == Vector3.zero) way = heading;
            // Turns aside where a wall or a fence is in the way.
            float best = 0;
            Vector3 place = here;
            for (int i = 0; i < 3; i++)
            {
                Vector3 to = here + Quaternion.Euler(0, (i == 0 ? 0 : i == 1 ? 65 : -65) + Random.Range(-25f, 25f), 0) * way * Random.Range(2.2f, 3.8f);
                if (NavMesh.Raycast(here, to, out var hit, NavMesh.AllAreas)) to = hit.position;
                float far = (to - here).sqrMagnitude - (Walker.Flat(to - home).sqrMagnitude > (range + 4) * (range + 4) ? 6 : 0);
                if (far > best) { best = far; place = to; }
            }
            if (best > 0.3f) Go(place, quick);
        }

        void Go(Vector3 place, float quick)
        {
            Vector3 here = transform.position;
            if (!NavMesh.SamplePosition(here, out var start, 1, NavMesh.AllAreas)) return;
            if (NavMesh.Raycast(start.position, place, out var hit, NavMesh.AllAreas)) place = hit.position;
            if (Walker.Flat(place - here).sqrMagnitude < 0.04f) return;
            goal = place;
            pace = quick;
            going = true;
            act = Act.Stand;
            yawTo = 0;
        }

        /// Is somebody so near that it would rather go?
        bool Close(Vector3 here, float reach, out Vector3 who)
        {
            who = Town.PlayerAt;
            if (Walker.Flat(who - here).sqrMagnitude < reach * reach && Mathf.Abs(who.y - here.y) < 3) return true;
            if (Town.NearCart(here) && Cart.Gap(here) < reach + 0.6f) { who = Cart.Instance.transform.position; return true; }
            foreach (var one in Town.Present) if ((one.Position - here).sqrMagnitude < reach * reach * (one.Child ? 1.2f : 0.3f) && one.Does != Trade.Feed) { who = one.Position; return true; }
            return false;
        }

        // ---- How it moves

        void Walk(float dt, float away)
        {
            Vector3 here = transform.position, want = heading;
            float wanted = 0;
            if (going)
            {
                Vector3 to = Walker.Flat(goal - here);
                float left = to.magnitude;
                if (left < 0.12f) going = false;
                else { want = to / left; wanted = Mathf.Min(pace, 0.12f + left * 2.2f); }
            }
            bool up = sit < 0.15f && lie < 0.15f; // first it has to stand up
            if (!up) wanted = 0;
            bool asks = going || ((Time.frameCount + (int)seed) & 3) == 0;
            Vector3 aside = Vector3.zero, push = Vector3.zero;
            float brake = 1;
            if (asks) push = Town.Room(this, here, going ? want : Vector3.zero, out aside, out brake);
            if (going) { want = (want + aside).normalized; wanted *= Mathf.Max(brake, 0.25f); }
            if (!up) push *= 0.2f;
            float turned = spin;
            if (going && up)
            {
                float off = Vector3.SignedAngle(heading, want, Vector3.up), most = (kind == Beast.Cow ? 75 : kind == Beast.Hen || kind == Beast.Cat || kind == Beast.Dog ? 380 : 170) * dt;
                turned = Mathf.Clamp(off * Mathf.Min(1, dt * 7), -most, most);
                heading = Quaternion.Euler(0, turned, 0) * heading;
                wanted *= Mathf.Clamp(1.2f - Mathf.Abs(off) / 80, 0.1f, 1);
            }
            speed = Mathf.MoveTowards(speed, wanted, dt * (kind == Beast.Cow ? 1 : speed < wanted ? 4.5f : 6));
            Vector3 step = (heading * speed + Vector3.ClampMagnitude(push, 1.2f)) * dt;
            float made = 0;
            if (step.sqrMagnitude > 1e-9f)
            {
                if (NavMesh.SamplePosition(here + step, out var ground, 0.6f, NavMesh.AllAreas) && Walker.Flat(ground.position - here).sqrMagnitude < 0.16f)
                {
                    Vector3 next = ground.position;
                    made = Vector3.Dot(Walker.Flat(next - here), heading);
                    if (going && Walker.Flat(next - here).sqrMagnitude < step.sqrMagnitude * 0.05f) going = false;
                    Feel(ref next, dt, away);
                    here = next;
                }
                else going = false;
            }
            transform.SetPositionAndRotation(here, Quaternion.LookRotation(heading));
            Step(made / size, Mathf.Abs(turned) * Mathf.Deg2Rad * (f.fore - f.hind) * 0.6f, dt);
        }

        /// The real ground under fore and hind feet; the walkable one is only near it.
        void Feel(ref Vector3 place, float dt, float away)
        {
            int frame = Time.frameCount + (int)seed;
            if (away < 900 && frame % 5 == 0)
            {
                bool fore = frame % 10 == 0;
                Vector3 from = place + heading * ((fore ? f.fore : f.hind) * size) + Vector3.up * 0.45f;
                if (Physics.Raycast(from, Vector3.down, out var hit, 1.1f, ~(1 << 2), QueryTriggerInteraction.Ignore)) { if (fore) foreY = hit.point.y; else hindY = hit.point.y; }
            }
            else if (away >= 900) foreY = hindY = place.y;
            foreY = Mathf.Clamp(foreY, place.y - 0.35f, place.y + 0.35f);
            hindY = Mathf.Clamp(hindY, place.y - 0.35f, place.y + 0.35f);
            float real = kind == Beast.Hen ? foreY : (foreY + hindY) * 0.5f, soft = 1 - Mathf.Exp(-9 * dt);
            lift = Mathf.Lerp(lift, real - place.y, soft);
            slope = kind == Beast.Hen ? 0 : Mathf.Lerp(slope, Mathf.Atan2(hindY - foreY, (f.fore - f.hind) * size) * Mathf.Rad2Deg, soft);
        }

        float cycle = 1;

        void Step(float made, float around, float dt)
        {
            float quick = Mathf.Abs(made) / Mathf.Max(dt, 0.001f);
            float length = f.stride * Mathf.Lerp(0.75f, 1.75f, Mathf.InverseLerp(f.pace * 0.4f, f.run, quick));
            cycle = Mathf.Lerp(cycle, length, 1 - Mathf.Exp(-3 * dt));
            bool moves = quick > 0.05f || around > 0.02f * dt;
            steps = Mathf.MoveTowards(steps, moves ? 1 : 0, dt * (moves ? 6 : 2.2f));
            // When it stops, the feet still come to rest one after the other.
            round += made / cycle + (moves ? around / f.stride : steps > 0 ? dt * 1.1f : 0);
            round -= Mathf.Floor(round);
        }

        /// One step without the game running, for pictures. what: 0 stands, 1 walks, 2 eats, 3 sits, 4 lies, 5 runs.
        internal void Rehearse(float dt, int what)
        {
            if (f == null) Settle();
            act = what == 2 ? Act.Eat : what == 3 ? Act.Sit : what == 4 ? Act.Lie : Act.Stand;
            speed = what == 1 ? f.pace : what == 5 ? f.run : 0;
            flap = what == 5 ? 1 : 0;
            Step(speed * dt / size, 0, dt);
            Pose(dt);
        }

        // ---- Bones

        static float Soft(float from, float to, float speed, float dt) => Mathf.MoveTowards(from, to, dt * speed);

        void Pose(float dt)
        {
            clock += dt;
            bool hen = kind == Beast.Hen;
            float slow = kind == Beast.Cow ? 0.45f : kind == Beast.Sheep || kind == Beast.Pig ? 0.7f : 1.5f;
            bool still = speed < 0.05f;
            sit = Soft(sit, (act == Act.Sit || act == Act.Wash) && still ? 1 : 0, slow * 1.3f, dt);
            lie = Soft(lie, act == Act.Lie && still ? 1 : 0, slow, dt);
            eat = Soft(eat, act == Act.Eat && still ? 1 : 0, hen ? 5 : 1.4f, dt);
            wash = Soft(wash, act == Act.Wash && sit > 0.9f ? 1 : 0, 2, dt);
            scrape = Soft(scrape, act == Act.Scrape && still ? 1 : 0, 4, dt);
            flap = Soft(flap, 0, 1.1f, dt);
            bark = Soft(bark, 0, 4.5f, dt);
            leap = Soft(leap, 0, 2.6f, dt);
            float soft = 1 - Mathf.Exp(-(hen ? 14 : 3) * dt);
            if (hen && act == Act.Look && Mathf.PerlinNoise(clock * 1.3f, seed) > 0.55f) yawTo = 60 * (Mathf.PerlinNoise(seed, Mathf.Floor(clock * 1.5f)) * 2 - 1);
            yaw = Mathf.Lerp(yaw, yawTo, soft);

            float s = Mathf.SmoothStep(0, 1, sit), l = Mathf.SmoothStep(0, 1, lie), e = Mathf.SmoothStep(0, 1, eat), quick = Mathf.InverseLerp(f.pace, f.run, speed), breath = Mathf.Sin(clock * (kind == Beast.Cow ? 1.5f : 2.6f));
            float bob = steps * Mathf.Sin(round * Mathf.PI * 4) * f.high * Mathf.Lerp(0.012f, 0.05f, quick);

            // The trunk: sits on its hindquarters, or lies on its belly.
            float span = f.fore - f.hind, belly = f.middle - f.down;
            float pitch = hen ? e * 24 + scrape * 14 - flap * 6 : -Mathf.Atan2(f.high * 0.86f, span) * Mathf.Rad2Deg * s * 0.92f + slope * (1 - s) - Mathf.Sin(leap * Mathf.PI) * 20;
            Vector3 at = AnimalBody.Rest(kind, 0) + new Vector3(0, bob + lift / size + breath * f.high * 0.004f - s * f.high * 0.42f - l * (belly - 0.01f) + Mathf.Sin(leap * Mathf.PI) * 0.12f, Mathf.Sin(leap * Mathf.PI) * 0.3f);
            float roll = steps * Mathf.Sin(round * Mathf.PI * 2) * Mathf.Lerp(hen ? 5 : 1.6f, 1, quick) + l * (kind == Beast.Cat || hen ? 0 : (seed > 50 ? 7 : -7));
            var trunk = Quaternion.Euler(pitch, steps * Mathf.Sin(round * Mathf.PI * 2) * (hen ? 3 : 1.5f), roll);
            bones[0].SetLocalPositionAndRotation(at, trunk);

            // Neck and head: eats, nods with the steps, looks around.
            float nod = steps * Mathf.Sin(round * Mathf.PI * 4 + 0.8f) * (hen ? 0 : kind == Beast.Cow ? 5 : 3), graze = e * f.reach, bite = 0, forward = 0;
            if (hen)
            {
                // Pecks quickly, now and then; the head stays behind and jerks forward at every step.
                float beat = clock * 2.1f + seed, peck = Mathf.PerlinNoise(Mathf.Floor(beat), seed) > 0.32f ? Mathf.Pow(Mathf.Max(0, Mathf.Sin(beat % 1 * Mathf.PI)), 3) : 0;
                graze = e * Mathf.Lerp(34, f.reach, peck);
                float jerk = round * 2 % 1;
                forward = steps * (jerk < 0.25f ? Mathf.SmoothStep(-1, 1, jerk * 4) : Mathf.Lerp(1, -1, (jerk - 0.25f) / 0.75f)) * 0.016f;
            }
            else bite = e * Mathf.Sin(clock * 5.2f) * 3;
            float level = -pitch * 0.8f; // the head stays level
            float carried = quick * (hen ? 22 : kind == Beast.Dog || kind == Beast.Cat ? 26 : 14) + l * (kind == Beast.Cat ? 38 : 8);
            float bow = wash * 46;
            var neck = Quaternion.Euler(level * 0.6f + graze * 0.72f + nod + carried + bow + breath * 0.8f - Mathf.Sin(bark * Mathf.PI) * 30, yaw * 0.5f * (1 - e), 0);
            var head = Quaternion.Euler(level * 0.4f + graze * (hen ? 0.05f : -0.22f) + bite - carried * 0.8f + wash * (18 + 9 * Mathf.Sin(clock * 7)), yaw * 0.5f * (1 - e), (1 - e) * 5 * Mathf.Sin(clock * 0.37f + seed) + wash * 14);
            bones[1].localRotation = neck;
            bones[1].localPosition = f.neck - AnimalBody.Rest(kind, 0) + new Vector3(0, 0, forward);
            bones[2].localRotation = head;

            // The tail.
            float swing = kind == Beast.Dog ? wag * Mathf.Sin(clock * 15) * 32 : kind == Beast.Cat ? 26 * Mathf.Sin(clock * 0.9f + seed) : kind == Beast.Cow ? 22 * Mathf.Sin(clock * 2.3f) * Mathf.Clamp01(Mathf.PerlinNoise(clock * 0.3f, seed) * 3 - 1) : kind == Beast.Pig || kind == Beast.Goat ? 14 * Mathf.Sin(clock * 11) * Mathf.Clamp01(Mathf.PerlinNoise(clock * 0.5f, seed) * 4 - 2) : hen ? 0 : 9 * Mathf.Sin(clock * 9) * Mathf.Clamp01(Mathf.PerlinNoise(clock * 0.4f, seed) * 4 - 2);
            float droop = kind == Beast.Cat ? -Mathf.Lerp(20, 75, Mathf.Max(s, l)) : kind == Beast.Dog ? -Mathf.Lerp(0, 62, Mathf.Max(s, l)) - (scared ? 80 : 0) : hen ? -e * 14 : 0;
            bones[3].localRotation = Quaternion.Euler(droop, kind == Beast.Cow || kind == Beast.Sheep ? 0 : swing, kind == Beast.Cow || kind == Beast.Sheep ? swing : 0);

            // Legs.
            var back = Quaternion.Inverse(trunk);
            float carries = Mathf.Lerp(hen ? 0.62f : 0.68f, 0.45f, quick), part = f.high * 0.5f;
            for (int leg = 0; leg < (hen ? 2 : 4); leg++)
            {
                bool hind = leg > 1, folded = hind && s > 0.5f;
                int side = (leg & 1) * 2 - 1;
                Vector3 joint = AnimalBody.Joint(f, leg);
                // Walking: hind left, front left, hind right, front right. Running: crosswise pairs.
                float shift = hen ? leg * 0.5f : Mathf.Lerp(leg == 2 ? 0 : leg == 0 ? 0.25f : leg == 3 ? 0.5f : 0.75f, leg == 1 || leg == 2 ? 0 : 0.5f, quick);
                float t = round + shift;
                t -= Mathf.Floor(t);
                float z, y = 0, reach = carries * cycle;
                if (t < carries) z = reach * 0.5f - t * cycle;
                else { float w = (t - carries) / (1 - carries); z = Mathf.Lerp(-reach * 0.5f, reach * 0.5f, w * w * (3 - 2 * w)); y = Mathf.Sin(w * Mathf.PI) * f.high * Mathf.Lerp(0.16f, 0.36f, quick); }
                Vector3 foot = new Vector3(joint.x * (hen ? 0.8f : 0.94f), y * steps + (lift + (hen ? 0 : -Mathf.Sin(slope * Mathf.Deg2Rad) * joint.z * size)) / size, joint.z + z * steps);
                if (scrape > 0 && leg == (seed > 50 ? 1 : 0)) { float w = clock * 2.6f % 1; foot.z += scrape * Mathf.Lerp(0.05f, -0.06f, w < 0.6f ? w / 0.6f : 1 - (w - 0.6f) / 0.4f); foot.y += scrape * (w < 0.6f ? 0 : 0.03f); }
                Vector3 hint = hind || hen ? new Vector3(0, 0, -1) : new Vector3(0, 0, 1);
                if (s > 0)
                {
                    if (hind) { foot += new Vector3(side * f.wide * 0.6f, f.leg * 0.5f, f.high * 0.62f) * s; hint = Vector3.Lerp(hint, new Vector3(side * 0.8f, 1.2f, 0.7f), s); }
                    else foot.z -= f.high * 0.22f * s;
                    if (!hind && leg == 1 && wash > 0) foot = Vector3.Lerp(foot, new Vector3(joint.x * 0.4f, f.high * (1.02f + 0.1f * Mathf.Sin(clock * 7)), f.fore + f.high * 0.5f), wash);
                }
                if (l > 0)
                {
                    foot += new Vector3(side * f.wide * 0.55f, f.leg * 0.8f, hind ? f.high * 0.42f : f.high * (kind == Beast.Dog || kind == Beast.Cat ? 0.62f : 0.34f)) * l;
                    hint = Vector3.Lerp(hint, new Vector3(side * 1.1f, 0.35f, hind ? -0.5f : 0.4f), l);
                }
                Vector3 from = joint - AnimalBody.Rest(kind, 0), to = back * (foot - at);
                FigureMotion.Limb(from, to, part * 1.012f, part * 1.012f, back * hint, (hind || hen) && !folded ? -1 : 1, out var upper, out var lower, out _, out _);
                int bone = AnimalBody.Legs + leg * 2;
                // Keeps the foot flat: the lower part turns only about the axis across the body.
                bones[bone].localRotation = upper;
                bones[bone + 1].localRotation = Quaternion.Inverse(upper) * lower;
            }
            if (!hen) return;
            float beats = flap * (0.5f + 0.5f * Mathf.Sin(clock * 34)) * 95;
            bones[AnimalBody.WingL].localRotation = Quaternion.Euler(0, flap * 12, -beats);
            bones[AnimalBody.WingR].localRotation = Quaternion.Euler(0, -flap * 12, beats);
        }
    }
}
