using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The commander's own sword arm: carried before the eye, strikes with the left mouse button, blocks with the right one.
    [DefaultExecutionOrder(-40)] // after Commander, so that the click that closes the wheel is no order to the sword
    public sealed class Sword : MonoBehaviour
    {
        internal const float Reach = 2.4f;
        const float Damage = 35, PerfectTime = 0.24f, Blocked = 0.25f, BlockAngle = 70;

        /// How the hand is held, seen from the eye: where, along what the blade points, and where its edge looks.
        struct Pose
        {
            public Vector3 at;
            public Quaternion way;
            public Pose(float x, float y, float z, Vector3 blade, Vector3 edge) { at = new Vector3(x, y, z); way = Quaternion.LookRotation(blade, edge); }
            public static Pose Mix(in Pose a, in Pose b, float t) => new Pose { at = Vector3.LerpUnclamped(a.at, b.at, t), way = Quaternion.SlerpUnclamped(a.way, b.way, t) };
        }

        /// Wind up, land, follow through, linger, and back to rest.
        sealed class Stroke
        {
            public Pose Up, Land, Through;
            public float UpTime, LandTime, ThroughTime, StayTime, BackTime, Angle, Weight;
            public Vector3 Push; // of the view while the blow lands: down, right, tilt
            public Color Tint = new Color(0.85f, 0.72f, 0.58f);
            public float Streak = 0.16f, Lasts = 0.11f; // of its trail
            public bool Thrust;
        }

        static readonly Pose
            Ready = new Pose(0.32f, -0.27f, 0.56f, new Vector3(0.24f, 0.68f, 0.6f), new Vector3(-0.35f, -0.5f, 0.6f)),
            Easy = new Pose(0.38f, -0.35f, 0.56f, new Vector3(0.26f, 0.5f, 0.8f), new Vector3(-0.3f, -0.8f, 0.4f)),
            Low = new Pose(0.36f, -0.58f, 0.5f, new Vector3(-0.1f, -0.25f, 0.95f), new Vector3(-0.3f, -0.9f, -0.2f)),
            Away = new Pose(0.42f, -1.0f, 0.36f, new Vector3(-0.1f, -0.1f, 0.95f), new Vector3(-0.3f, -0.9f, -0.2f)),
            Guard = new Pose(0.27f, -0.17f, 0.52f, new Vector3(-0.86f, 0.44f, 0.22f), new Vector3(0.3f, 0.75f, 0.6f)),
            Bump = new Pose(0.31f, -0.2f, 0.42f, new Vector3(-0.78f, 0.6f, 0.02f), new Vector3(0.4f, 0.6f, 0.6f));

        /// The first two open and answer, the last ones end it. Within each group chance decides, so no two fights go alike.
        static readonly int[][] turns = { new[] { 0, 3, 5 }, new[] { 1, 4, 5 }, new[] { 2, 6, 7 } };

        static readonly Stroke[] strokes =
        {
            new Stroke // from the right shoulder down to the left
            {
                Up = new Pose(0.4f, -0.02f, 0.44f, new Vector3(0.6f, 0.72f, -0.2f), new Vector3(-0.7f, 0.5f, 0.3f)),
                Land = new Pose(0.12f, -0.13f, 0.66f, new Vector3(0, 0.22f, 1), new Vector3(-0.85f, -0.6f, 0)),
                Through = new Pose(-0.2f, -0.36f, 0.52f, new Vector3(-0.8f, -0.3f, 0.45f), new Vector3(-0.35f, -0.7f, -0.6f)),
                UpTime = 0.14f, LandTime = 0.09f, ThroughTime = 0.15f, StayTime = 0.05f, BackTime = 0.32f, Angle = 48, Weight = 1, Push = new Vector3(1, -1.4f, 1.2f)
            },
            new Stroke // back again, flat from left to right
            {
                Up = new Pose(-0.24f, -0.21f, 0.46f, new Vector3(-0.88f, 0.28f, -0.05f), new Vector3(0.2f, 0.3f, 0.9f)),
                Land = new Pose(0.06f, -0.16f, 0.67f, new Vector3(-0.05f, 0.14f, 1), new Vector3(0.95f, 0.18f, 0)),
                Through = new Pose(0.42f, -0.13f, 0.46f, new Vector3(0.9f, 0.3f, 0.18f), new Vector3(0.2f, 0.2f, -0.9f)),
                UpTime = 0.13f, LandTime = 0.09f, ThroughTime = 0.16f, StayTime = 0.05f, BackTime = 0.3f, Angle = 52, Weight = 1, Push = new Vector3(-0.3f, 1.9f, -1.3f)
            },
            new Stroke // over the head, with the whole body behind it
            {
                Up = new Pose(0.19f, 0.17f, 0.42f, new Vector3(0.22f, 0.78f, -0.55f), new Vector3(-0.1f, 0.5f, 0.8f)),
                Land = new Pose(0.07f, -0.07f, 0.7f, new Vector3(-0.02f, 0.34f, 0.94f), new Vector3(0, -0.94f, 0.34f)),
                Through = new Pose(0.0f, -0.42f, 0.56f, new Vector3(-0.12f, -0.52f, 0.85f), new Vector3(-0.1f, -0.85f, -0.5f)),
                UpTime = 0.21f, LandTime = 0.1f, ThroughTime = 0.13f, StayTime = 0.12f, BackTime = 0.4f, Angle = 34, Weight = 1.6f, Push = new Vector3(3, 0, 0.5f), Tint = new Color(1, 0.8f, 0.5f), Streak = 0.26f, Lasts = 0.17f
            },
            new Stroke // out of the low guard, rising to the left
            {
                Up = new Pose(0.42f, -0.42f, 0.42f, new Vector3(0.72f, -0.5f, 0.1f), new Vector3(-0.5f, -0.2f, 0.8f)),
                Land = new Pose(0.1f, -0.17f, 0.68f, new Vector3(0.05f, 0.05f, 1), new Vector3(-0.7f, 0.7f, 0)),
                Through = new Pose(-0.14f, 0.03f, 0.5f, new Vector3(-0.6f, 0.75f, 0.2f), new Vector3(-0.3f, 0.4f, -0.8f)),
                UpTime = 0.13f, LandTime = 0.09f, ThroughTime = 0.15f, StayTime = 0.05f, BackTime = 0.32f, Angle = 46, Weight = 1, Push = new Vector3(-1.6f, -1.1f, -1), Tint = new Color(0.72f, 0.78f, 0.88f)
            },
            new Stroke // from the left shoulder down to the right hip
            {
                Up = new Pose(-0.2f, 0.02f, 0.44f, new Vector3(-0.55f, 0.75f, -0.25f), new Vector3(0.6f, 0.5f, 0.4f)),
                Land = new Pose(0.08f, -0.14f, 0.67f, new Vector3(0, 0.18f, 1), new Vector3(0.8f, -0.6f, 0)),
                Through = new Pose(0.4f, -0.42f, 0.48f, new Vector3(0.75f, -0.45f, 0.4f), new Vector3(0.2f, -0.6f, -0.75f)),
                UpTime = 0.14f, LandTime = 0.09f, ThroughTime = 0.15f, StayTime = 0.05f, BackTime = 0.3f, Angle = 48, Weight = 1.05f, Push = new Vector3(1.1f, 1.5f, -1.2f), Tint = new Color(0.8f, 0.76f, 0.68f)
            },
            new Stroke // a short straight thrust
            {
                Up = new Pose(0.3f, -0.24f, 0.3f, new Vector3(-0.08f, 0.1f, 1), new Vector3(-0.9f, -0.3f, 0)),
                Land = new Pose(0.09f, -0.15f, 0.84f, new Vector3(-0.05f, 0.08f, 1), new Vector3(-0.8f, -0.6f, 0)),
                Through = new Pose(0.1f, -0.17f, 0.86f, new Vector3(-0.02f, 0.05f, 1), new Vector3(-0.5f, -0.85f, 0)),
                UpTime = 0.12f, LandTime = 0.08f, ThroughTime = 0.08f, StayTime = 0.05f, BackTime = 0.28f, Angle = 26, Weight = 1.1f, Push = new Vector3(0.4f, 0.4f, 1.4f), Tint = new Color(0.75f, 0.8f, 0.9f), Streak = 0.1f, Lasts = 0.09f, Thrust = true
            },
            new Stroke // a wide sweep through everything that stands before him
            {
                Up = new Pose(0.46f, -0.1f, 0.34f, new Vector3(0.95f, 0.25f, -0.3f), new Vector3(-0.3f, 0, 0.95f)),
                Land = new Pose(0.08f, -0.12f, 0.7f, new Vector3(0, 0.1f, 1), new Vector3(-0.98f, -0.1f, 0)),
                Through = new Pose(-0.36f, -0.16f, 0.4f, new Vector3(-0.95f, 0.05f, -0.1f), new Vector3(-0.1f, 0, -1)),
                UpTime = 0.2f, LandTime = 0.11f, ThroughTime = 0.17f, StayTime = 0.1f, BackTime = 0.42f, Angle = 72, Weight = 1.45f, Push = new Vector3(0.3f, -3, 1.6f), Tint = new Color(1, 0.72f, 0.48f), Streak = 0.24f, Lasts = 0.18f
            },
            new Stroke // the whole weight behind the point
            {
                Up = new Pose(0.26f, -0.12f, 0.2f, new Vector3(-0.12f, 0.02f, 1), new Vector3(-0.7f, 0.5f, 0)),
                Land = new Pose(0.05f, -0.12f, 0.92f, new Vector3(-0.03f, 0.03f, 1), new Vector3(-0.9f, -0.3f, 0)),
                Through = new Pose(0.12f, -0.2f, 0.9f, new Vector3(0.12f, -0.05f, 1), new Vector3(-0.2f, -1, 0)),
                UpTime = 0.2f, LandTime = 0.09f, ThroughTime = 0.12f, StayTime = 0.12f, BackTime = 0.36f, Angle = 28, Weight = 1.7f, Push = new Vector3(1.6f, 0.6f, 2.4f), Tint = new Color(1, 0.85f, 0.62f), Streak = 0.2f, Lasts = 0.14f, Thrust = true
            }
        };

        public static Sword Instance { get; private set; }

        [SerializeField] Transform hand, arm;

        public bool Striking => stroke != null;
        public bool Blocking { get; private set; }
        /// In his hand, or put away for bow and gun.
        public bool Drawn { get => drawn; set { drawn = value; if (!value) { Block(false); stroke = null; wants = false; } } }
        bool drawn = true, seen = true;

        Transform eye;
        Life life;
        Commander commander;

        SwordTrail trail;
        Stroke stroke;
        Pose from, held = Low; // where the present stroke began, and where the hand is now
        float strokeTime, nextUntil, blockSince = -10, block, bump, alert = 0, tension, awakeUntil;
        int next;
        bool landed, wants, wheelBefore, heldByCode;

        // Springs: the view and the hand give way and swing back.
        Vector3 kick, kickSpeed, sway, swaySpeed;
        Quaternion viewLeft, viewTrue, lookBefore;
        Vector3 eyeHome;
        bool viewTouched;
        float fallen; // the commander lies on the ground
        float stride;
        int lastStep, lastStroke = -1;
        PlayerMovement legs;

        /// Puts the sword before the eye. The mesh joins the figures' meshes, which the builder saves. Calling it again replaces the old one.
        public static void Build(Transform eye, Material figures)
        {
            var old = eye.Find("Sword");
            if (old != null) DestroyImmediate(old.gameObject);
            var material = new Material(Shader.Find("ProtectTheKing/Sword")) { name = "Sword" };
            material.SetTexture("_BaseMap", figures.GetTexture("_BaseMap"));
            material.SetTexture("_GrainMap", Grain.Map);
            var sword = new GameObject("Sword").AddComponent<Sword>();
            sword.transform.SetParent(eye, false);
            sword.hand = Part("Hand", SwordShape.Hand());
            sword.arm = Part("Arm", SwordShape.Arm());
            sword.Place(Easy, Vector3.zero);

            Transform Part(string name, Mesh mesh)
            {
                Figure.Meshes[mesh.name] = mesh;
                var part = new GameObject(name);
                part.transform.SetParent(sword.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var skin = part.AddComponent<MeshRenderer>();
                skin.sharedMaterial = material;
                skin.shadowCastingMode = ShadowCastingMode.Off;
                skin.receiveShadows = false;
                skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
                skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                return part.transform;
            }
        }

        void Awake()
        {
            Instance = this;
            eye = transform.parent;
            legs = GetComponentInParent<PlayerMovement>();
            life = GetComponentInParent<Life>();
            commander = GetComponentInParent<Commander>();
            lookBefore = eye.rotation;
            eyeHome = eye.localPosition;
            trail = new SwordTrail(transform);
        }

        void OnEnable() { if (life != null) life.Softens = Soften; Purse.Changed += Dress; Dress(); }
        void OnDisable() { if (life != null) life.Softens = null; Blocking = false; Purse.Changed -= Dress; }

        Goods blade = Goods.First(Shelf.Blades); // what he has bought and uses
        Mesh usual;
        Material plain;

        /// The blade from the shop, and the sleeve in the colour of his men.
        void Dress()
        {
            if (hand == null) return;
            blade = Purse.Worn(Shelf.Blades);
            var held = hand.GetComponent<MeshFilter>();
            if (usual == null) usual = held.sharedMesh;
            var mesh = blade.Number > 0 ? Goods.Shaped(blade) : null;
            if (held.sharedMesh != (mesh != null ? mesh : usual)) held.sharedMesh = mesh != null ? mesh : usual;
            var drawn = hand.GetComponent<MeshRenderer>();
            if (plain == null) plain = drawn.sharedMaterial;
            drawn.sharedMaterial = arm.GetComponent<MeshRenderer>().sharedMaterial = Paints.Coat(plain);
        }
        void OnDestroy() { trail?.Destroy(); if (Instance == this) Instance = null; }

        bool Able => (life == null || life.Standing) && !Journey.Over;

        void Update()
        {
            bool wheel = commander != null && commander.WheelOpen, closed = wheel || wheelBefore;
            wheelBefore = wheel;
            if (closed || !Able || !drawn || Time.timeScale == 0) { wants = false; if (closed || !Able || !drawn) Block(false); return; }
            if (Controls.Down(Act.Strike)) Strike();
            if (Controls.Down(Act.Guard)) Block(true);
            else if (Blocking && !Controls.Held(Act.Guard) && !heldByCode) Block(false);
        }

        /// Holds the block without a mouse, for tests and scenes.
        public void HoldBlock(bool on) { heldByCode = on; Block(on); }

        /// Begins the next stroke of a row of three, or remembers the wish until the present one is through. Who is nearly beaten gets the last one at once.
        public void Strike()
        {
            if (!Able || !drawn) return;
            if (stroke != null) { if (strokeTime > 0.08f) wants = true; return; }
            if (Blocking) return;
            if (Time.time > nextUntil) next = 0;
            if (next < 2) { var weak = Threat.Nearest(eye.position + Walker.Flat(eye.forward).normalized * 1.6f + Vector3.down * 1.6f, 1.7f); if (weak != null && weak.Health < weak.Full * 0.3f) next = 2; }
            var group = turns[next];
            int which = group[Random.Range(0, group.Length)];
            if (which == lastStroke) which = group[(System.Array.IndexOf(group, which) + 1) % group.Length];
            stroke = strokes[lastStroke = which];
            trail.Tint = blade.Streak ?? stroke.Tint; trail.Strength = stroke.Streak; trail.Lasts = stroke.Lasts;
            next = (next + 1) % turns.Length;
            from = held;
            strokeTime = 0;
            landed = wants = false;
            awakeUntil = Time.time + 8;
        }

        void Block(bool on)
        {
            if (on == Blocking || (on && !drawn)) return;
            if (on && stroke != null && !landed && strokeTime > stroke.UpTime) return; // the blow is already on its way
            Blocking = on;
            if (!on) return;
            if (stroke != null) { from = held; stroke = null; }
            wants = false;
            blockSince = Time.time;
            awakeUntil = Time.time + 8;
            Sounds.Play(Noise.Swing, 0.25f);
        }

        /// A blow at the commander: what the sword leaves of it.
        float Soften(float damage, Vector3 where)
        {
            awakeUntil = Time.time + 10;
            if (!Blocking) return damage;
            Vector3 way = where - eye.position, ahead = eye.forward;
            way.y = ahead.y = 0;
            if (way.sqrMagnitude > 0.01f && Vector3.Angle(way, ahead) > BlockAngle) return damage;
            bool perfect = Time.time - blockSince < PerfectTime;
            bump = perfect ? 0.6f : 1;
            Kick(new Vector3(perfect ? -1 : -2.2f, Random.Range(-1f, 1f), Random.Range(-1.5f, 1.5f)));
            Sounds.Play(Noise.SteelHit, perfect ? 1 : 0.8f);
            if (Creature.Crushing)
            {
                // No blade holds that up: the arms are beaten down. One has to step aside.
                Kick(new Vector3(-4, Random.Range(-2f, 2f), Random.Range(-3f, 3f)));
                Feel.Shake(0.4f);
                return damage * (perfect ? 0.4f : 0.7f);
            }
            if (!perfect) return damage * Blocked;
            Sounds.Play(Noise.Parry, 0.9f);
            var enemy = Threat.Nearest(where, 2.5f);
            if (enemy != null) enemy.Stagger(eye.position);
            return 0;
        }

        /// Jolts the view: degrees down, right and tilt. PlayerMovement turns the eye anew every frame, so this never adds up.
        public void Kick(Vector3 degrees) => kickSpeed += degrees * 22;

        /// Jolts the arms and what they hold, as a blow does that gets through.
        public void Jar(Vector3 degrees) => swaySpeed += degrees * 26;

        /// Keeps the arms raised for a while.
        public void Wake() => awakeUntil = Time.time + 8;

        /// How breath, steps and turning move what else he carries.
        public void Hang(float share, out Vector3 drift, out Quaternion give)
        {
            drift = Alive(Time.time) * share;
            give = Quaternion.Euler(new Vector3(sway.x * 0.9f + drift.y * 160, sway.y * 0.9f, sway.z - drift.x * 170) * share);
        }

        // ---- Landing

        void Land()
        {
            landed = true;
            nextUntil = Time.time + 1.1f;
            Vector3 at = eye.position, ahead = eye.forward;
            float steep = ahead.y;
            ahead.y = 0;
            ahead.Normalize();
            bool struck = false, wood = false;
            Vector3 place = at + eye.forward, goes = eye.TransformDirection(stroke.Thrust ? new Vector3(0, 0, 1) : new Vector3(stroke.Push.y * 0.55f, -stroke.Push.x * 0.4f, 0.75f)).normalized;
            float might = Damage * stroke.Weight * Renown.Might * blade.Might;
            for (int i = Threat.All.Count - 1; i >= 0; i--)
            {
                var threat = Threat.All[i];
                if (!threat.Alive) continue;
                Vector3 way = threat.Position - at;
                float height = way.y;
                way.y = 0;
                float away = way.magnitude - threat.Girth;
                if (away > Reach + blade.Reach || height < -3.2f || height > 1.2f) continue;
                // Close by nearly everything before him is in the way of the blade.
                float angle = Mathf.Lerp(85, stroke.Angle, Mathf.InverseLerp(0.2f, 1.4f, away));
                if (way.sqrMagnitude > 0.04f && Vector3.Angle(way, ahead) > angle) continue;
                place = threat.Position + Vector3.up * 1.1f;
                if (!threat.Strikeable(true)) { wood = true; continue; } // nobody knows yet that this is no tree
                struck = true;
                if (threat.Body == null) Sounds.Play(Noise.WoodHit, place, 1);
                else { place = at + eye.forward * Mathf.Clamp(way.magnitude, 0.6f, 1.9f); threat.Body.PartAt(ref place, eye.forward, false, out _); } // what he looks at
                threat.TakeHit(might, place, goes, Weapon.Sword, true);
                if (blade.Reels > 0) ProtectTheKing.Guard.Reels(threat, at, blade.Reels);
            }
            if (!struck && !wood && steep > -0.55f && Physics.SphereCast(at, 0.12f, eye.forward, out var hit, 1.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.normal.y < 0.6f && hit.collider.GetComponentInParent<Life>() == null) { wood = true; place = hit.point; }
            if (wood && !struck) Sounds.Play(Noise.WoodHit, place, 0.8f);
            Creature.Heard(at, 11); // only now: whom the blade finds unaware has not heard it coming
            if (struck || wood)
            {
                tension = wood && !struck ? 0.09f : 0.055f + 0.02f * stroke.Weight; // the blade bites and stays for a moment
                Kick(new Vector3(-0.8f, stroke.Push.y * -0.5f, stroke.Push.z * 0.8f) * (struck ? stroke.Weight : 1.2f));
            }
            else Kick(stroke.Push * 0.45f);
        }

        // ---- Moving

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0) return;
            Turn(dt);
            Walk(dt);

            float now = Time.time;
            bool danger = now < awakeUntil || (Ambushes.Instance != null && Ambushes.Instance.Fighting);
            alert = Mathf.MoveTowards(alert, danger ? 1 : 0, dt * (danger ? 4 : 0.7f));
            bool down = wheelBefore || !Able;
            var rest = Pose.Mix(Easy, Ready, Soft(alert));

            if (stroke != null) held = Swing(dt, rest);
            else
            {
                // Rest, wheel and block are one place to go to; the hand follows it quickly but never jumps.
                block = Mathf.MoveTowards(block, Blocking ? 1 : 0, dt * (Blocking ? 9 : 5));
                bump = Mathf.MoveTowards(bump, 0, dt * 5);
                var goal = !drawn ? Away : down ? Low : rest;
                if (Blocking) goal = Pose.Mix(Guard, Bump, bump * bump);
                held = Pose.Mix(held, goal, 1 - Mathf.Exp(-(Blocking ? 24 : down ? 9 : 12) * dt));
            }
            Place(held, Alive(now));
            bool sees = drawn || held.at.y > -0.93f;
            if (sees != seen) { seen = sees; hand.gameObject.SetActive(sees); arm.gameObject.SetActive(sees); }
            bool cuts = stroke != null && strokeTime > stroke.UpTime && strokeTime < stroke.UpTime + stroke.LandTime + stroke.ThroughTime * 0.7f;
            trail.Follow(hand, cuts, dt);
        }

        static float Soft(float t) => t * t * (3 - 2 * t);

        Pose Swing(float dt, in Pose rest)
        {
            if (tension > 0) { tension -= dt; dt *= 0.08f; }
            strokeTime += dt *= blade.Haste * Brews.Hands;
            float t = strokeTime;
            var s = stroke;
            if (t < s.UpTime) { float k = t / s.UpTime; return Pose.Mix(from, s.Up, 1 - (1 - k) * (1 - k)); }
            t -= s.UpTime;
            if (t < s.LandTime) { if (t - dt <= 0) Sounds.Play(Noise.Swing, s.Weight > 1 ? 1 : 0.8f); float k = t / s.LandTime; return Pose.Mix(s.Up, s.Land, Mathf.Pow(k, 1.6f)); }
            if (!landed) { Land(); if (tension > 0) strokeTime = s.UpTime + s.LandTime; }
            t = strokeTime - s.UpTime - s.LandTime;
            if (t < s.ThroughTime) { float k = t / s.ThroughTime; return Pose.Mix(s.Land, s.Through, 1 - (1 - k) * (1 - k)); }
            t -= s.ThroughTime;
            if (wants && t > s.StayTime * 0.5f) { stroke = null; Strike(); return held; }
            if (t < s.StayTime) return Pose.Mix(s.Through, rest, 0.03f * t / s.StayTime);
            t -= s.StayTime;
            if (t < s.BackTime) return Pose.Mix(Pose.Mix(s.Through, rest, 0.03f), rest, Soft(t / s.BackTime));
            stroke = null;
            return rest;
        }

        float stepsBefore;

        /// Breathing, steps and the weight of the sword when he turns.
        Vector3 Alive(float now)
        {
            float quiet = stroke != null || Blocking ? 0.35f : 1, hurt = life != null ? 1 - life.Share : 0;
            float breath = Mathf.Sin(now * (1.5f + hurt * 1.6f)) * (0.004f + hurt * 0.006f);
            float step = legs != null ? legs.Steps * Mathf.PI : 0, size = Mathf.Clamp01(stride / 2.4f) * (1 + Mathf.InverseLerp(2.4f, 4.8f, stride) * 0.9f);
            var bob = new Vector3(Mathf.Sin(step) * 0.017f, -Mathf.Abs(Mathf.Cos(step)) * 0.02f + 0.01f, Mathf.Sin(step * 2) * 0.006f) * size;
            return (new Vector3((Mathf.PerlinNoise(now * 0.4f, 3) - 0.5f) * 0.008f, breath, 0) + bob) * quiet;
        }

        void Place(in Pose pose, Vector3 drift)
        {
            var give = Quaternion.Euler(sway.x * 0.9f + drift.y * 160, sway.y * 0.9f, sway.z - drift.x * 170);
            Vector3 at = pose.at + drift + new Vector3(sway.y * -0.0028f, sway.x * 0.0028f, 0);
            hand.SetLocalPositionAndRotation(at, give * pose.way);
            Vector3 wrist = at + hand.localRotation * SwordShape.Wrist;
            // The elbow stays outside the picture, at the lower right.
            Vector3 elbow = new Vector3(0.4f + pose.at.x * 0.25f, -0.62f + pose.at.y * 0.3f, 0.1f);
            arm.SetLocalPositionAndRotation(wrist, Quaternion.LookRotation(elbow - wrist, hand.localRotation * new Vector3(-1, 0.3f, 0)));
        }

        void Turn(float dt)
        {
            if (viewTouched && eye.localRotation == viewLeft) eye.localRotation = viewTrue; // nobody has turned the eye since
            var look = eye.rotation;
            var turned = (Quaternion.Inverse(lookBefore) * look).eulerAngles;
            lookBefore = look;
            float right = Mathf.DeltaAngle(0, turned.y) / dt, down = Mathf.DeltaAngle(0, turned.x) / dt;
            var goal = new Vector3(Mathf.Clamp(-down * 0.02f, -7, 7), Mathf.Clamp(-right * 0.02f, -8, 8), Mathf.Clamp(right * 0.012f, -5, 5));
            swaySpeed += ((goal - sway) * 130 - swaySpeed * 15) * dt;
            sway += swaySpeed * dt;

            kickSpeed += (-kick * 260 - kickSpeed * 21) * dt;
            kick = Vector3.ClampMagnitude(kick + kickSpeed * dt, 9);
            float before = fallen;
            fallen = Mathf.MoveTowards(fallen, life != null && !life.Standing ? 1 : 0, dt * 1.3f);
            float drop = fallen * fallen;
            if (fallen != before) eye.localPosition = eyeHome + new Vector3(0.25f, -1.4f, 0) * drop;
            viewTouched = kick.sqrMagnitude > 1e-5f || fallen > 0;
            if (!viewTouched) return;
            viewTrue = eye.localRotation;
            eye.localRotation = viewLeft = viewTrue * Quaternion.Euler(kick) * Quaternion.Euler(-14 * drop, 0, -68 * drop);
        }

        void Walk(float dt)
        {
            if (legs == null) return;
            float moved = legs.Steps - stepsBefore;
            stepsBefore = legs.Steps;
            float pace = moved <= 0 ? 0 : Mathf.Min(6, moved / dt * 0.52f / Mathf.Max(0.25f, 1 - moved / dt * 0.13f)); // back from steps to metres
            stride = Mathf.Lerp(stride, pace, 1 - Mathf.Exp(-9 * dt));
            int step = Mathf.FloorToInt(legs.Steps);
            if (step == lastStep) return;
            lastStep = step;
            Sounds.Play(Noise.Step, legs.Crouching ? 0.14f : legs.Running ? 0.8f : 0.4f);
        }
    }
}
