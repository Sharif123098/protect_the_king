using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    public enum Gesture { Point, Attack, Block, Hit, Salute, Cheer, Die, LookAround, Kneel, Beckon, RaiseLight, Shoot, Reload, Nod, Halt, Wave, Hush, Bandage,
        // Of the people in castle and village. King and queen know them too.
        Bow, Give, Take, Feed, Clap, Talk, Hammer, Sweep, Stir, Chop, Carry, Weep, Pray, Homage, Cower, WarmHands, CrossArms, Sow, Fork, Tend,
        // Of the alchemist and the monk.
        Throw, Bless,
        // Takes a bite of what he has in his right hand.
        Eat,
        // In a fight, around the enemy. Keep these three together.
        Feint, Taunt, Dodge,
        // Drinks from a flask that was thrown to him.
        Quaff }
    public enum Stance { Easy, Wary, Crouched }
    public enum Role { King, Guard, Enemy, Dummy, Coachman, Queen, Lady, Worker, Villager, Peasant, Healer, Elder, Child, Patient }
    /// What somebody carries in his right hand.
    public enum Held { None, Bottle, Basket, Broom, Hammer, Bucket, Sack, Bread, Lantern, Pitchfork, Axe, Ladle, Crate, Staff, Rod, Spade, Pick, Saw }

    /// The visible body of a character. FigureBody draws it, FigureMotion moves it; others only talk to this class.
    [DefaultExecutionOrder(70)] // after everybody has walked, and after cart and horses
    public sealed partial class Figure : MonoBehaviour
    {
        const float FarAway = 60, HalfRate = 25, Rough = 11; // metres from the eye

        [SerializeField] Role role;
        [SerializeField] Duty duty;
        [SerializeField] int variant; // makes every man look and move differently
        [SerializeField, HideInInspector] Transform frame, flame;
        [SerializeField, HideInInspector] Transform[] bones;
        [SerializeField, HideInInspector] Renderer body, ring;
        [SerializeField, HideInInspector] SkinnedMeshRenderer skin;
        [SerializeField, HideInInspector] Mesh near, far;

        static Camera eye;
        static int count;

        FigureMotion motion;
        Vector3 target;
        Stance stance;
        float gestureTime, fallen, lying, waited;
        Vector3 seat;
        bool looks, playing, dead, settled, rough, sits, astride;
        Horse mount;
        Life life;
        float nextBreath;
        int posed; // the frame in which he was moved last
        int turn;
        Transform thing;
        Held holds;
        int work = -1;

        /// Call before Build.
        public void Setup(Role what, Duty task, int which) { role = what; duty = task; variant = which; }

        /// Turns head and chest towards a place as far as a body can, whatever the legs do. Called every frame or once; holds until LookAhead.
        public void LookAt(Vector3 place)
        {
            target = place;
            looks = true;
            if (motion != null) { motion.Target = place; motion.LooksAt = true; }
        }

        /// Back to looking around by himself.
        public void LookAhead()
        {
            looks = false;
            if (motion != null) motion.LooksAt = false;
        }

        /// Easy, Wary (weapon ready, bent knees) or Crouched (a scout who sneaks). SetAlert(true) is the same as Wary.
        public void SetStance(Stance stance)
        {
            this.stance = stance;
            if (motion != null) motion.Stance = stance;
        }

        /// Weapon raised and watchful, or relaxed.
        public void SetAlert(bool alert) => SetStance(alert ? Stance.Wary : Stance.Easy);

        /// Where the light of his torch or lantern comes from right now: just above and before the flame, so that it does not burn out his face. Only for those who carry one.
        public Vector3 LightPoint => flame != null ? flame.position + Vector3.up * 0.2f + transform.forward * 0.12f : transform.position + Vector3.up * 2;
        public bool CarriesLight => role == Role.Guard && (duty == Duty.Torch || duty == Duty.Scout);

        /// Sits at a place as seen from his own feet: astride on a horse, or on a bench. May be called every frame.
        /// He drives an engine: his hands are on two levers and not around reins.
        internal bool Levers { get; set; }

        public void Sit(Vector3 seat, bool astride)
        {
            if (!sits && skin != null) skin.localBounds = new Bounds(new Vector3(0, 1.05f + seat.y * 0.5f, 0), new Vector3(3, 3.6f + seat.y, 3.4f));
            sits = true;
            this.seat = seat;
            this.astride = astride;
            if (astride && mount == null) mount = GetComponentInChildren<Horse>();
            if (motion != null) { motion.Levers = Levers; motion.Sit(seat, astride, Back); }
        }

        /// Riders turn and tilt with their horse.
        Quaternion Back => astride && mount != null ? mount.SeatTurn : Quaternion.identity;

        /// Stands on his own feet again.
        public void GetUp() { sits = false; if (motion != null) motion.GetUp(); }

        /// Where a fist is in the world, for reins and the like.
        /// Between his eyes, wherever his bent back carries them.
        public Vector3 Eyes => bones == null || bones.Length <= Bone.Head ? transform.position + Vector3.up * 1.6f : bones[Bone.Head].TransformPoint(0, 0.09f, 0);
        public Vector3 Hand(bool right) => bones == null || bones.Length <= Bone.HandR ? transform.position + Vector3.up : bones[right ? Bone.HandR : Bone.HandL].TransformPoint(0, -Bone.Grip, 0);

        /// Where the ball of a foot (0 left, 1 right) really is while it stands on the ground. For checks: it must not slide.
        public bool Stands(int foot, out Vector3 place)
        {
            place = bones[foot == 0 ? Bone.FootL : Bone.FootR].TransformPoint(0, -Bone.Ankle, FigureMotion.Ball);
            return motion != null && !sits && !dead && (posed == Time.frameCount || !Application.isPlaying) && motion.Stands(foot);
        }

        /// What his legs are doing, for checks.
        public string State() => motion == null ? "" : motion.State;

        /// Kept for the walkers. The body reads how it really moves from its transform.
        public void SetSpeed(float speed) { }

        public void Play(Gesture gesture)
        {
            if (dead) return;
            if (gesture == Gesture.Die) { Drop(); return; }
            gestureTime = 0;
            playing = true;
            Ready();
            if (motion != null) motion.Play(gesture);
        }

        /// A blow goes through his body on top of whatever he does. way: where it drives him, in the world; hard: about 0.3 to 1.6.
        public void Jolt(Vector3 way, float hard) { Ready(); if (motion != null) motion.Jolt(way, hard); }
        /// The blow he strikes just now has met something.
        public void Bite() { if (motion != null) motion.Bite(); }

        /// A drummer's stick comes down so many seconds after Beat.
        public const float Upbeat = 0.19f;
        /// One blow on his drum. Called for each of them; between them he holds the sticks over the skin.
        public void Beat() { Ready(); if (motion != null) motion.Beat(); }

        /// Goes on with a gesture until Rest, also after others that come between. For work such as Hammer, Sweep, Talk or Weep.
        public void Work(Gesture gesture) { EndLabour(); work = (int)gesture; Ready(); if (motion != null) motion.Loop(work); }

        /// Ends what Work began.
        public void Rest() { EndLabour(); work = -1; if (motion != null) motion.Loop(-1); }

        /// How many blows, strokes or stirs his work has done so far, for its sounds.
        public int Strokes => motion == null ? 0 : motion.Strokes;

        /// Puts something into his right hand, or takes it away with None.
        public void Hold(Held what)
        {
            if (what == holds || bones == null || bones.Length <= Bone.HandR) return;
            holds = what;
            if (thing != null) { if (Application.isPlaying) Destroy(thing.gameObject); else DestroyImmediate(thing.gameObject); }
            thing = null;
            if (what != Held.None)
            {
                thing = new GameObject("Held Thing").transform;
                thing.SetParent(bones[Bone.HandR], false);
                thing.localPosition = new Vector3(0, -Bone.Grip, 0);
                Dress(thing.gameObject, TownThings.Of(what), body.sharedMaterial);
                var glow = TownThings.GlowOf(what);
                if (glow != null)
                {
                    var shine = new GameObject("Shine");
                    shine.transform.SetParent(thing, false);
                    Dress(shine, glow, TownThings.Glow);
                }
            }
            if (motion != null) motion.Hold(thing, what);
        }

        /// What he carries now.
        public Held Holds => holds;

        /// Seconds from the start of a gesture until it lands (when an attack should hurt), and until it is over.
        public static float ImpactTime(Gesture gesture)
        {
            switch (gesture)
            {
                case Gesture.Attack: return 0.35f;
                case Gesture.Block: return 0.12f;
                case Gesture.Hit: return 0.06f;
                case Gesture.Die: return 0.9f;
                case Gesture.Kneel: return 0.7f;
                case Gesture.Shoot: return 0.95f;
                case Gesture.Bow: return 0.9f;
                case Gesture.Give: return 1;
                case Gesture.Take: return 1.9f; // has it in his hand
                case Gesture.Feed: return 2; // it touches the lips
                case Gesture.Homage: return 0.8f;
                case Gesture.Throw: return 0.62f; // the flask leaves his hand
                case Gesture.Bless: return 0.8f;
                case Gesture.Eat: return 0.85f; // the bite
                default: return 0.35f;
            }
        }

        public static float Length(Gesture gesture)
        {
            switch (gesture)
            {
                case Gesture.Attack: return 1.02f;
                case Gesture.Feint: return 0.85f;
                case Gesture.Taunt: return 1.7f;
                case Gesture.Dodge: return 0.62f;
                case Gesture.Block: return 0.75f;
                case Gesture.Hit: return 0.55f;
                case Gesture.Point: return 1.8f;
                case Gesture.Salute: return 1.6f;
                case Gesture.Cheer: return 2.2f;
                case Gesture.Die: return 1.25f;
                case Gesture.LookAround: return 3.4f;
                case Gesture.Kneel: return 3.1f;
                case Gesture.Beckon: return 2.1f;
                case Gesture.Shoot: return 1.7f;
                case Gesture.Nod: return 1.15f;
                case Gesture.Halt: return 2.4f;
                case Gesture.Wave: return 2.9f;
                case Gesture.Hush: return 2.1f;
                case Gesture.Bandage: return 3.3f;
                case Gesture.Bow: return 2.5f;
                case Gesture.Give: return 2.8f;
                case Gesture.Take: return 3.7f;
                case Gesture.Feed: return 4.6f;
                case Gesture.Clap: return 3.2f;
                case Gesture.Talk: return 4;
                case Gesture.Homage: return 4.2f;
                case Gesture.Hammer: case Gesture.Sweep: case Gesture.Stir: case Gesture.Chop: case Gesture.Carry: case Gesture.Fork: return 6;
                case Gesture.Weep: case Gesture.Pray: case Gesture.Cower: case Gesture.WarmHands: case Gesture.CrossArms: case Gesture.Tend: return 5;
                case Gesture.Sow: return 3;
                case Gesture.Eat: return 2.6f;
                case Gesture.Throw: return 1.45f;
                case Gesture.Bless: return 3.2f;
                case Gesture.Quaff: return 3.1f;
                default: return 3; // RaiseLight
            }
        }

        /// The commander has chosen this guard: show it on him, readable in fog and darkness.
        public void SetChosen(bool chosen) { if (ring != null) ring.enabled = chosen; }

        /// Gets back up after Die (training dummies).
        public void Rise(float seconds = 1.25f) { dead = settled = false; riseTime = seconds; RiseUp(); }
        float riseTime = 1.25f;

        /// A place on what he holds, along its length: the tip of a rod.
        public Vector3 Tip(float along) => thing != null ? thing.TransformPoint(0, 0, along) : Hand(true) + transform.forward * along;
        /// A place at his chest, wherever that is while he lies, rises or stands.
        public Vector3 Chest(Vector3 at) => bones == null || bones.Length <= Bone.Chest ? transform.position + Vector3.up * 1.3f : bones[Bone.Chest].TransformPoint(at);
        public Vector3 Waist(Vector3 at) => bones == null || bones.Length <= Bone.Hips ? transform.position + Vector3.up : bones[Bone.Hips].TransformPoint(at);

        /// One step of the movement without the game running, for pictures.
        public void Rehearse(float dt) { if (fall != Fall.None && fall != Fall.Rising && Falls(dt)) return; fallen = Mathf.MoveTowards(fallen, dead ? 1 : 0, dt / Length(Gesture.Die)); Ready(); Suffer(); motion.Step(dt, fallen, 0); }

        void Awake() => turn = count++;

        void Drop()
        {
            dead = true;
            settled = playing = false;
            Ready();
            // Lies along the ground behind him, also on a slope.
            const float length = 1.3f;
            Vector3 feet = transform.position;
            lying = 0;
            if (Physics.Raycast(feet - transform.forward * length + Vector3.up * 1.5f, Vector3.down, out var ground, 4, ~0, QueryTriggerInteraction.Ignore))
                lying = Mathf.Clamp(Mathf.Atan2(ground.point.y - feet.y, length) * Mathf.Rad2Deg, -35, 35);
        }

        void Ready()
        {
            if (motion != null || frame == null || role == Role.Dummy) return;
            motion = new FigureMotion(transform, frame, bones, flame, role, duty, variant) { LooksAt = looks, Target = target, Stance = stance };
            motion.Levers = Levers;
            if (sits) motion.Sit(seat, astride, Back);
            if (work >= 0) motion.Loop(work);
            motion.Hold(thing, holds);
            if (labour != Labour.None) motion.Toils(labour, workThing, workLeft, workRight, workEffort, workBeat);
            life = GetComponent<Life>();
        }

        void LateUpdate()
        {
            if (frame == null || settled) return;
            float dt = Time.deltaTime;
            if (fall != Fall.None && Falls(dt)) return;
            fallen = Mathf.MoveTowards(fallen, dead ? 1 : 0, dt / (dead ? Length(Gesture.Die) : riseTime));
            if (role == Role.Dummy) { Wobble(dt); return; }
            Ready();

            float away = Away();
            waited += dt;
            if (away > FarAway) { motion.Skip(waited); waited = 0; if (fall == Fall.Rising) { fall = Fall.None; low = 0; } return; }
            if (away > (rough ? Rough - 1.5f : Rough) != rough) skin.sharedMesh = (rough = !rough) ? far : near;
            if (away > HalfRate && fall == Fall.None && ((Time.frameCount + turn) & 1) == 0) return;
            motion.Feels = away < 13;
            motion.Lame = life == null || sits ? 0 : labour == Labour.Leaned ? 0.85f : Mathf.InverseLerp(0.6f, 0.15f, life.Share);
            Suffer();
            if (sits && astride && mount != null && !mount.Away) motion.Sit(mount.Seat, true, mount.SeatTurn);
            posed = Time.frameCount;
            motion.Step(Mathf.Min(waited, 0.1f), fallen, fall == Fall.Rising ? 0 : lying);
            if (fall == Fall.Rising) Mix(waited);
            if (coming > 0) Arriving(waited);
            Mimic(away);
            if (away < 9 && role != Role.Enemy && Time.time > nextBreath) Breathe();
            waited = 0;
            settled = dead && fallen >= 1;
        }

        /// His breath can be seen in the cold.
        void Breathe()
        {
            bool first = nextBreath == 0;
            nextBreath = Time.time + (motion.Strained ? Random.Range(1.1f, 1.7f) : Random.Range(2.6f, 4.2f));
            if (first || dead) return;
            var head = bones[Bone.Head];
            MistField.Puff(head.TransformPoint(0, 0.045f, 0.16f), head.TransformDirection(0, -0.15f, 1) * 0.5f + motion.Velocity, 0.2f);
        }

        /// Distance from the eye, or endless while nobody can see him.
        float Away()
        {
            if (!body.isVisible) return float.MaxValue;
            if (eye == null) eye = Camera.main;
            return eye == null ? 0 : Vector3.Distance(eye.transform.position, transform.position);
        }

        /// A straw man only shakes, or falls over like the post he is.
        void Wobble(float dt)
        {
            if (playing && (gestureTime += dt) > 1.2f) playing = false;
            if (Away() > FarAway) return;
            float swing = playing ? Mathf.Exp(-4 * gestureTime) * Mathf.Sin(gestureTime * 15) * 15 : 0, down = fallen * fallen;
            frame.localRotation = Quaternion.Euler((lying - 87) * down - swing, 0, 5 * fallen + swing * 0.4f);
            frame.localPosition = new Vector3(0, 0.1f * fallen, 0);
            settled = dead && fallen >= 1;
        }

        // ---------------------------------------------------------------- Building

        static readonly int[] inks = // in the order of Ink
        {
            0xCB9C79, 0xB07F5C, 0x7C533A, 0x4A3222, 0x201B19, 0x8A4524, 0xB08A4C, 0xB4B0A8, 0x8D98A7, 0x565D67, 0x4A5159, 0xCFD6DC, 0x3E6FA3, 0x27476E, 0x74502F, 0x3A2B20,
            0x56544E, 0xAE2226, 0x641318, 0xE0AC3C, 0xE8DFCC, 0x4C2C5A, 0x4B5A3C, 0x323E2E, 0x35302E, 0x211E21, 0x744A32, 0x6E5034, 0xC2A056, 0xA48A64, 0x8A7048, 0xBDB295,
            0x5C4634, 0xDCD9D0, 0x0B0A0D, 0xC41E30, 0x2E62C4, 0x4A3B2E,
            0x4B4136, 0x2E2923, 0x6F7A58, 0x7A4A2C, 0xA99F94, 0x6E5A62, 0x5E1418, 0x2B2523, 0x3A322C, 0xA89D82, 0x5A4A38, 0x59656E, 0x232A31, 0x1C0608, 0x17130F, 0x9C8F5E,
            0xFF6A1E, 0x86E03A, 0x7FD4FF, 0xFF2A14,
            0xF1E7DC, 0x1F6A5C, 0x7E3D1F, 0xB55C66, 0xE6BC9F, 0xCDC0B4 // the last six: see Dye
        };

        /// Every mesh made so far, by name. Figures of the same kind share them. Save these as assets; Clear before making new versions.
        public static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        /// The two materials every figure shares: [0] body colours, [1] the glow of rings, flames and eyes. Save the texture first, then both.
        public static Material[] MakePalette(out Texture2D texture)
        {
            texture = PaintPalette("Figure Palette");
            var cloth = new Material(Shader.Find("ProtectTheKing/Stuff")) { name = "Figure" };
            cloth.SetTexture("_GrainMap", Grain.Map);
            cloth.SetTexture("_BaseMap", texture);
            cloth.SetColor("_BaseColor", Color.white);
            // A trace of light of their own, so that friends do not vanish completely between the lamps.
            cloth.EnableKeyword("_EMISSION");
            cloth.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            cloth.SetTexture("_EmissionMap", texture);
            cloth.SetColor("_EmissionColor", new Color(0.05f, 0.05f, 0.05f));
            return new[] { cloth, OrderMarker.GlowMaterial(new Color(1, 0.78f, 0.36f, 0.9f)) };
        }

        /// What shines by itself: a trace of every colour, and much of the last four.
        public static Texture2D PaintLight(string name)
        {
            const int wide = Shape.Across * Shape.CellWide, high = Shape.Up * Shape.CellHigh;
            var colours = PaintPalette(name);
            var light = new Texture2D(wide, high, TextureFormat.RGBAHalf, false, true) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var from = colours.GetPixels();
            for (int i = 0; i < from.Length; i++)
            {
                int ink = i / wide / Shape.CellHigh * Shape.Across + i % wide / Shape.CellWide;
                from[i] = from[i].linear * (ink >= (int)Ink.EmberGlow && ink <= (int)Ink.BloodGlow ? 2.2f : 0.012f);
                from[i].a = 1;
            }
            light.SetPixels(from);
            light.Apply(false);
            if (Application.isPlaying) Destroy(colours); else DestroyImmediate(colours);
            return light;
        }

        public static Texture2D PaintPalette(string name)
        {
            const int wide = Shape.Across * Shape.CellWide, high = Shape.Up * Shape.CellHigh;
            var texture = new Texture2D(wide, high, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[wide * high];
            for (int i = 0; i < pixels.Length; i++)
            {
                int ink = i / wide / Shape.CellHigh * Shape.Across + i % wide / Shape.CellWide, c = ink < inks.Length ? inks[ink] : 0;
                float shade = i / wide % Shape.CellHigh / (Shape.CellHigh - 1f);
                Color tone = new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                // Shadows turn a little blue, lights a little pale.
                if (shade < 0.65f) { float k = shade / 0.65f; tone *= Color.Lerp(new Color(0.2f, 0.21f, 0.27f), Color.white, k * (0.55f + 0.45f * k)); }
                else tone = Color.Lerp(tone, tone * 1.25f + new Color(0.05f, 0.05f, 0.05f), (shade - 0.65f) / 0.35f);
                tone.a = 1;
                pixels[i] = tone;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false);
            return texture;
        }

        /// Makes the body as children of this object. Call Setup first. Calling it again replaces the old body.
        public void Build(Material[] palette)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var old = transform.GetChild(i).gameObject;
                if (old.name != "Body" && old.name != "Ring") continue;
                if (Application.isPlaying) Destroy(old); else DestroyImmediate(old);
            }
            motion = null;
            thing = null; holds = Held.None; work = -1; labour = Labour.None;
            bones = null; flame = null; skin = null; ring = null; rough = false;
            frame = new GameObject("Body").transform;
            frame.SetParent(transform, false);

            if (role == Role.Dummy) { body = Dress(frame.gameObject, Drawn("Dummy", 0, true), palette[0]); return; }

            bool guard = role == Role.Guard, folk = role >= Role.Queen;
            int man = variant >= FigureBody.Own && (folk || guard) ? FigureBody.Own + (variant - FigureBody.Own) % 4 : folk ? variant % FigureBody.Kinds(role) : guard ? variant % 11 : role == Role.Enemy ? variant % 2 : role == Role.Coachman ? 9 : 0;
            string kind = folk ? role + " " + (man + 1) : guard ? "Guard " + duty + " " + (man + 1) : role == Role.Enemy ? "Enemy " + (man + 1) : role == Role.Coachman ? "Coachman" : "King";
            frame.localScale = Vector3.one * (folk ? FigureBody.Tall(role, variant) : role == Role.King ? 1.04f : guard ? 0.97f + variant * 5 % 6 * 0.012f : 1.03f);
            near = Drawn(kind, man, true);
            far = Drawn(kind + " Far", man, false);

            bones = new Transform[FigureBody.Count(role, duty)];
            var places = new Vector3[bones.Length];
            var turns = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                FigureBody.Rest(role, duty, i, out places[i], out turns[i]);
                int parent = i == Bone.Weapon && FigureBody.Sheathed(role, duty) ? Bone.Hips : Bone.Parent[i];
                bones[i] = new GameObject(Bone.Names[i]).transform;
                bones[i].SetParent(parent < 0 ? frame : bones[parent], false);
                var back = parent < 0 ? Quaternion.identity : Quaternion.Inverse(turns[parent]);
                bones[i].SetLocalPositionAndRotation(back * (places[i] - (parent < 0 ? Vector3.zero : places[parent])), back * turns[i]);
            }

            if (role == Role.Child || role == Role.Patient) bones[Bone.Head].localScale = Vector3.one * 1.27f; // children have big heads

            skin = frame.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = near;
            skin.bones = bones;
            skin.rootBone = frame;
            bool tall = guard && (duty == Duty.Banner || duty == Duty.Outer || duty == Duty.Rider || duty == Duty.Halberd || duty == Duty.Monk);
            skin.localBounds = new Bounds(new Vector3(0, tall ? 1.5f : 1.05f, -0.1f), new Vector3(2.4f, tall ? 3.4f : 2.5f, 3));
            skin.updateWhenOffscreen = false;
            skin.quality = SkinQuality.Bone2;
            skin.skinnedMotionVectors = false;
            body = Plain(skin, palette[0]);

            if (palette.Length < 2) return;
            if (CarriesLight)
            {
                bool small = duty == Duty.Scout;
                flame = Glow("Flame", small ? "Lantern Flame" : "Torch Flame", false, small, bones[small ? Bone.Extra : Bone.HandL], palette[1]);
                flame.localPosition = small ? new Vector3(0, -0.19f, 0) : new Vector3(0, -Bone.Grip, 0.45f);
                if (!small) flame.localRotation = Quaternion.Euler(90, 0, 0);
            }
            if (role == Role.Enemy) Glow("Eyes", "Enemy Eyes", true, false, bones[Bone.Head], palette[1]);
            if (!guard) return;
            if (!Meshes.TryGetValue("Ring", out var glow) || glow == null) Meshes["Ring"] = glow = OrderMarker.GlowMesh(0.5f, 0.28f, 0);
            glow.name = "Ring";
            var circle = new GameObject("Ring");
            circle.transform.SetParent(transform, false);
            ring = Dress(circle, glow, palette[1]);
            ring.enabled = false;
        }

        Mesh Drawn(string name, int man, bool fine)
        {
            if (!Meshes.TryGetValue(name, out var mesh) || mesh == null) Meshes[name] = mesh = FigureBody.Draw(name, role, duty, man, fine);
            return mesh;
        }

        static Transform Glow(string name, string key, bool eyes, bool small, Transform parent, Material material)
        {
            if (!Meshes.TryGetValue(key, out var mesh) || mesh == null) Meshes[key] = mesh = FigureBody.Glow(key, eyes, small);
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            Dress(part, mesh, material);
            return part.transform;
        }

        static Renderer Dress(GameObject part, Mesh mesh, Material material)
        {
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            return Plain(part.AddComponent<MeshRenderer>(), material);
        }

        static Renderer Plain(Renderer surface, Material material)
        {
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.lightProbeUsage = LightProbeUsage.Off;
            surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
            surface.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            return surface;
        }
    }
}
