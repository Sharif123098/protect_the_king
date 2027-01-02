using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// Thief: a man of the forest, they come in gangs and want the king alive. Stalker: tall, starved, antlered, circles in the fog. Rootfiend: a dead tree that wakes up. Wraith: a drifting spirit before which lights die. Zombie: the buried, slow and many.
    public enum Kind { Thief, Stalker, Rootfiend, Wraith, Zombie }
    /// Return: gets up again after it has died. Down: thrown off its feet, and up again. Low: a sweep at the legs. Long: a lunge from further off. Hold: a grip. Hurl: throws something. Great and Doom: only champions. Daze: off its balance, open to every blow. Up: gets up from the way it lies, see CreatureFall.
    public enum CreatureMove { Emerge, Attack, Heavy, Scream, Hit, Die, Return, Down, Low, Long, Hold, Hurl, Great, Doom, Daze, Up }
    /// What it does while it believes itself alone.
    public enum Manner { None, Stand, Sit, Sleep, Feed, Dig, Lean, Squat, Scratch, Weep, Tug, Wrench, Threaten }
    /// Lurk: slow and watchful. Hunt: goes for someone.
    public enum CreatureMood { Lurk, Hunt }

    /// What a rig needs to know to move the body this frame.
    public struct CreatureNow
    {
        public Vector3 velocity; // in body space: x to its right, z ahead, metres per second
        public float turning; // degrees per second
        public bool looks;
        public Vector3 target; // in body space
        public CreatureMood mood;
        public CreatureMove move;
        public float time; // seconds since the move began, -1: none
        public float hidden; // 1: completely in its hiding pose, 0: awake
        public float dead; // 0 to 1 while it dies, stays 1
        public bool near; // close enough to the eye for small details
        public Manner manner;
        public float mannered; // 1: completely in that pose
    }

    /// One kind of creature: its bones, its shape and how it moves. One object per living creature; Rest, Draw and the like may not depend on its state.
    abstract class CreatureRig
    {
        public Transform root; // the creature: feet on the ground, looks along z
        public Transform[] bones;
        public int variant;
        /// Its hiding place is a grave: it comes out of the ground.
        public bool buried;
        /// It stands on planks, which have nothing a ray could find: even, and right under its feet.
        public bool planks;
        /// How it gives way to blows.
        public readonly Reel reel = new Reel();

        public abstract int Count { get; }
        /// How thick it is round its bones, for shots.
        public virtual float Thick => 0.17f;
        /// Belongs a bone to something that can be struck, and where is its middle, in its own space?
        public abstract bool Target(int bone, out BodyPart part, out Vector3 middle);
        /// The bone that is gone when a part has been struck off, or -1.
        public virtual int Loses(BodyPart part) => -1;
        /// Rest place and turn of a bone in body space. Parents come before their children; -1: the body itself.
        public abstract void Rest(int bone, out int parent, out Vector3 place, out Quaternion turn);
        /// Draws the body in its rest pose with s.On(bone) or s.Bones. s.Fine is false for the simple version.
        public abstract void Draw(Shape s, int variant);
        /// Everything it can ever reach in any pose, in body space, for culling.
        public abstract Bounds Reach { get; }
        /// How big the whole creature is for a variant.
        public virtual float Size(int variant) => 1;
        /// How much bigger or smaller one may be than another, as a part of its size.
        public virtual float Varies => 0;
        /// How small it makes itself, 0 to 1.
        public float duck;
        /// It gets up from its back, and rolls over to this side, -1 or 1. 0: it lay on its belly.
        public float supine;
        /// What it remembers of its last step is worth nothing any more: it has been moved by others.
        public virtual void Afresh() { }
        /// It wakes as somebody else: draws lots for all that is its own.
        public virtual void Fate(uint dice) { }
        /// Uses the ghost material instead of the solid one.
        public virtual bool Ghostly => false;
        /// The bone that carries the glowing eyes, their places in that bone's space, their size and colour.
        public abstract void Eyes(int variant, out int bone, out Vector3[] places, out float size, out Color colour);
        /// Seconds until a move lands (when an attack should hurt), and until it is over.
        public abstract float Impact(CreatureMove move);
        public abstract float Length(CreatureMove move);
        /// Poses the bones. Called every frame while someone can see it.
        public abstract void Step(float dt, in CreatureNow now);

        public static CreatureRig For(Kind kind)
        {
            switch (kind)
            {
                case Kind.Thief: return new ThiefRig();
                case Kind.Stalker: return new StalkerRig();
                case Kind.Rootfiend: return new RootfiendRig();
                case Kind.Zombie: return new ZombieRig();
                default: return new WraithRig();
            }
        }
    }

    /// The visible body of a creature of the jungle. The brain only talks to this class; the rigs draw and move it.
    public sealed partial class CreatureBody : MonoBehaviour
    {
        const float FarAway = 55, HalfRate = 25, SlowHalfRate = 12, Rough = 13; // metres from the eye; the slow ones need fewer pictures

        [SerializeField] Kind kind;
        [SerializeField] int variant;
        [SerializeField, HideInInspector] Transform frame;
        [SerializeField, HideInInspector] Transform[] bones;
        [SerializeField, HideInInspector] SkinnedMeshRenderer skin;
        [SerializeField, HideInInspector] Renderer[] eyes;
        [SerializeField, HideInInspector] Transform head;
        [SerializeField, HideInInspector] Mesh near, far;
        [SerializeField, HideInInspector] float eyeSize = 0.01f;

        static Camera eye;
        static int count;

        CreatureRig rig;
        CreatureNow now;
        Vector3 was, target;
        float yaw, waited, moveTime = -1, hidden, wantsHidden, hideSpeed = 1, mannered;
        bool dead, settled, rough, started, gone, beyond; // gone: not there, or under the earth. beyond: the fog hides all of it
        Manner wantsManner;
        bool maimed;
        int turn;

        public Kind Kind => kind;
        /// It lies in a grave, and not on the ground.
        public bool Hides => wantsHidden > 0;
        public bool OnPlanks { set => Rig.planks = value; }
        public bool Buried { get => Rig.buried; set => Rig.buried = value; }
        public int Variant => variant;
        /// Somebody can see it right now.
        public bool Seen => skin != null && skin.isVisible;
        /// Where its head is, to look at, to hear it from, to strike at.
        public Vector3 Head => head != null ? head.position : transform.position + Vector3.up;
        public CreatureMood Mood { get; set; }

        public Material Skin => skin.sharedMaterial;

        Disguise costume;
        Transform carrier;
        /// What it clings to while that moves on: its own steps count, not those of the carriage.
        public Transform Carrier { get => carrier; set { carrier = value; started = false; } }
        /// Leaves and moss, or the coat of a soldier.
        internal void Dress(Costume what) { if (what == Costume.None && costume == null) return; (costume ??= new Disguise(skin, head, BoneOf(BodyPart.Chest), kind == Kind.Thief ? bones[9] : Hand)).Wear(what); }
        /// How big it is, 1: as it was drawn.
        public float Tall => frame.localScale.y;
        public bool Torch => costume != null && costume.Burns;
        public void Quench() => costume?.Quench();

        CreatureRig Rig => rig ??= Wake();
        public float ImpactTime(CreatureMove move) => Rig.Impact(move);
        public float Length(CreatureMove move) => Rig.Length(move);

        public void Setup(Kind what, int which) { kind = what; variant = which; }
        public void LookAt(Vector3 place) { target = place; now.looks = true; }
        public void LookAhead() => now.looks = false;
        /// The two lights in the dark. They shine through the fog further than the body can be seen.
        public void SetEyes(bool open) { if (eyes != null) foreach (var one in eyes) one.enabled = open; }

        /// Goes into its hiding pose (a tree, flat on the ground, thin air), or comes out of it over some seconds. 0 seconds: at once.
        public void Hide(bool hide, float seconds = 0)
        {
            wantsHidden = hide ? 1 : 0;
            hideSpeed = seconds > 0 ? 1 / seconds : 1000;
            if (seconds <= 0) hidden = wantsHidden;
            settled = false;
        }

        /// Sits, sleeps, feeds and so on; gets out of one pose before it goes into the next. None: up and awake.
        public void Behave(Manner manner, bool atOnce = false)
        {
            wantsManner = manner;
            settled = false;
            if (!atOnce) return;
            now.manner = manner;
            mannered = manner == Manner.None ? 0 : 1;
        }

        /// Which part a blow meets first. place moves to where it goes in. line: goes on straight through, like a shot; otherwise what is nearest to the place.
        public BodyPart PartAt(ref Vector3 place, Vector3 way, bool line, out Transform bone)
        {
            var best = BodyPart.Chest;
            bone = head;
            float least = float.MaxValue;
            Vector3 at = place;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!Rig.Target(i, out var part, out var middle)) continue;
                Vector3 spot = bones[i].TransformPoint(middle), to = spot - place;
                float along = line ? Mathf.Clamp(Vector3.Dot(to, way), -2, 2) : 0, off = (to - way * along).magnitude - (part == BodyPart.Head ? 0.07f : part == BodyPart.Chest ? 0.05f : 0);
                if (off >= least) continue;
                least = off;
                best = part;
                bone = bones[i];
                at = line ? place + way * along : Vector3.Lerp(place, spot, 0.5f);
            }
            place = at;
            return best;
        }

        /// Where a part of it is just now, to aim at.
        public Vector3 Spot(BodyPart part)
        {
            for (int i = 0; i < bones.Length; i++) if (Rig.Target(i, out var one, out var middle) && one == part) return bones[i].TransformPoint(middle);
            return Head;
        }

        /// Does a stretch of flight touch the body, in whatever pose it is? part: how far along. wide: how much one may miss by.
        public bool Meets(Vector3 from, Vector3 step, float wide, out float part)
        {
            part = 1;
            bool met = false;
            float all = Mathf.Max(1e-6f, step.sqrMagnitude), reach = (Rig.Thick + wide) * frame.localScale.y;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!Rig.Target(i, out _, out var middle)) continue;
                Vector3 to = bones[i].TransformPoint(middle) - from;
                float k = Mathf.Clamp01(Vector3.Dot(to, step) / all);
                if ((to - step * k).sqrMagnitude > reach * reach) continue;
                met = true;
                part = Mathf.Min(part, k);
            }
            return met;
        }

        /// A blow throws that part of it. hard: 0.4 a scratch, 1 a good blow, 1.7 a gun.
        public void Give(BodyPart part, Vector3 place, Vector3 way, float hard, Weapon weapon, bool hurts)
        {
            if (Falls) return;
            Vector3 lever = transform.InverseTransformPoint(place) / frame.localScale.y - Vector3.up;
            Rig.reel.Take(part, lever, transform.InverseTransformDirection(way), hard, weapon, hurts && !dead);
            settled = false;
        }

        /// Leaves a cut or a hole where the blow has gone in. along: which way the blade went.
        public void Gash(Vector3 place, Vector3 way, Vector3 along, bool hole, float size)
        {
            if (gone || kind == Kind.Wraith || Carrier != null) return;
            int bone = -1;
            float least = float.MaxValue;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!Rig.Target(i, out _, out var middle)) continue;
                float d = (bones[i].TransformPoint(middle) - place).sqrMagnitude;
                if (d < least) { least = d; bone = i; }
            }
            Gashes.Open(this, near, bones, bone, place, way, along, hole, kind == Kind.Rootfiend, size * (kind == Kind.Rootfiend ? 2 : 1));
        }

        /// Part of it is struck off, as dry wood breaks. False when that kind does not come apart.
        public bool Lose(BodyPart part, out Vector3 place)
        {
            int bone = Rig.Loses(part);
            place = bone < 0 ? Head : bones[bone].position;
            if (bone < 0) return false;
            bones[bone].localScale = Vector3.one * 0.001f;
            return maimed = true;
        }

        /// slow: seconds that the end of the wind-up is drawn out.
        public void Play(CreatureMove move, float slow = 0)
        {
            if (dead) return;
            drawn = slow;
            flare = 0;
            now.move = move;
            moveTime = 0;
            settled = false;
            if (move == CreatureMove.Die) { dead = true; SetEyes(false); var reel = Rig.reel; reel.lameL = reel.lameR = reel.slackL = reel.slackR = reel.hurtL = reel.hurtR = 0; }
            if (move != CreatureMove.Hit) wantsManner = Manner.None;
            if (move == CreatureMove.Emerge) Hide(false, Length(move));
        }

        /// It gives in to the pain for so many seconds.
        public void Suffer(Hurt what, float seconds) { if (!dead && !Falls && Rig is BeastRig rig) { rig.Suffer(what, seconds); settled = false; } }
        /// The arm with the weapon hangs.
        public bool Weak => Rig.reel.slackR > 0.3f;

        /// Breaks off what it is doing.
        public void Break() { if (!dead) { moveTime = -1; flare = 0; } }
        /// That leg (0 left, 1 right) limps from now on.
        public void Lame(int leg) { var reel = Rig.reel; if (leg == 0) { reel.hurtL = 0.6f; reel.lameL = 1; } else { reel.hurtR = 0.6f; reel.lameR = 1; } }

        /// The eyes blaze up: a blow comes that nobody can hold up.
        public void Flare(float seconds) { flare = 1; flareUntil = Time.time + seconds; }
        float drawn, flare, flareUntil;

        /// How fast the move goes on: before it strikes it may wait.
        float Haste()
        {
            if (drawn <= 0) return 1;
            float hit = Rig.Impact(now.move), a = hit * 0.4f, b = hit * 0.72f;
            return moveTime < a || moveTime > b ? 1 : (b - a) / (b - a + drawn);
        }

        public float Duck { get; set; }
        /// The bone of the hand it throws with.
        public Transform Hand => bones[kind == Kind.Rootfiend || kind == Kind.Wraith ? BoneIndex(BodyPart.ArmR) + 1 : 13];
        int BoneIndex(BodyPart part) { for (int i = 0; i < bones.Length; i++) if (Rig.Target(i, out var one, out _) && one == part) return i; return 0; }

        /// It was dead, and gets up again.
        public float Return()
        {
            SetEyes(true);
            if (fall == Fall.Lying) return GetUp();
            dead = false;
            Play(CreatureMove.Return);
            return Length(CreatureMove.Return);
        }

        // ---- A great one

        Regalia regalia;
        bool great;
        float open;
        /// 0: its heart is only a glimmer, 1: it lies open.
        public float Heart { get; set; }

        static readonly float[] hearts = { 0.12f, 0.15f, 0.42f, 0.15f, 0.13f }, fronts = { 0.12f, 0.13f, 0.34f, 0.1f, 0.11f }; // how big it is, how far before the bone it sits

        Transform BoneOf(BodyPart part)
        {
            for (int i = 0; i < bones.Length; i++) if (Rig.Target(i, out var one, out _) && one == part) return bones[i];
            return head;
        }

        /// Bigger, with horns and thorns. heart: where one has to strike it.
        public void Crown(float size, BodyPart heart)
        {
            great = true;
            frame.localScale = Vector3.one * (Rig.Size(variant) * size);
            var reach = Rig.Reach; reach.Expand(1.2f); skin.localBounds = reach;
            regalia ??= new Regalia(kind, head, BoneOf(BodyPart.Chest), Ambushes.Stuff);
            regalia.Show(true);
            regalia.Seat(BoneOf(heart), new Vector3(0, heart == BodyPart.Chest ? 0.06f : heart == BodyPart.Head ? 0.13f : 0, fronts[(int)kind]) );
            open = Heart = 0;
            regalia.Beat(0, hearts[(int)kind], null);
        }

        /// As new, for one that is used again.
        public void Restore()
        {
            Unfall();
            dead = settled = started = false;
            now = default;
            moveTime = -1;
            hidden = wantsHidden = 0;
            Mood = CreatureMood.Lurk;
            wantsManner = Manner.None;
            mannered = 0;
            if (maimed) foreach (var bone in bones) bone.localScale = Vector3.one;
            maimed = beyond = false;
            Carrier = null;
            Dress(Costume.None);
            Gashes.Heal(this);
            Rig.reel.Forget();
            Rig.buried = false;
            Duck = Rig.duck = drawn = flare = 0;
            Rig.Fate((uint)Random.Range(1, int.MaxValue));
            if (great) { great = false; regalia.Show(false); skin.localBounds = Rig.Reach; }
            frame.localScale = Vector3.one * (Rig.Size(variant) * Random.Range(1 - Rig.Varies, 1 + Rig.Varies));
            Vanish(false);
            SetEyes(true);
        }

        void Awake() => turn = count++;
        void OnEnable() => started = false;

        CreatureRig Wake()
        {
            var made = CreatureRig.For(kind);
            made.root = transform;
            made.bones = bones;
            made.variant = variant;
            return made;
        }

        void LateUpdate()
        {
            if (frame == null) return;
            costume?.Follow(gone || beyond, eye != null ? eye.transform : null);
            if (((Time.frameCount + turn) & 7) == 0) { Fog(); Notice(); }
            if (eyes.Length > 0 && eyes[0].enabled && ((Time.frameCount + turn) & 3) == 0) Widen();
            if (great && skin.isVisible) { open = Mathf.MoveTowards(open, dead ? 0 : Heart, Time.deltaTime * 4); regalia.Beat(open, hearts[(int)kind], eye != null ? eye.transform : null); }
            if (fall == Fall.Falling || fall == Fall.Lying) { Sink(Time.deltaTime); return; }
            if (settled) { if (((Time.frameCount + turn) & 7) == 0) Detail(Away()); return; }
            float dt = Time.deltaTime;
            if (moveTime >= 0 && (moveTime += dt * Haste()) > Length(now.move) && !dead) moveTime = -1;
            hidden = Mathf.MoveTowards(hidden, wantsHidden, hideSpeed * dt);
            if (kind == Kind.Wraith)
            {
                bool thin = (hidden >= 1 && wantsHidden >= 1) || (dead && moveTime >= Length(CreatureMove.Die));
                if (gone != thin) Vanish(thin);
                if (gone) { waited = 0; started = false; return; }
            }
            else if (kind == Kind.Zombie)
            {
                // Nobody draws what is under the earth.
                bool under = Rig.buried && hidden >= 1 && wantsHidden >= 1;
                if (gone != under) Vanish(under);
                if (gone) { waited = 0; started = false; return; }
            }
            if (now.manner != wantsManner) { mannered -= dt / (now.manner == Manner.Sleep ? 1.1f : 0.7f); if (mannered <= 0) { mannered = 0; now.manner = wantsManner; } }
            else if (now.manner != Manner.None) mannered = Mathf.Min(1, mannered + dt / 1.2f);
            waited += dt;
            float away = fall == Fall.Losing ? 0 : Away();
            if (away > FarAway) { if (dead && moveTime > Length(CreatureMove.Die)) moveTime = Length(CreatureMove.Die); if (waited > 0.3f) started = false; return; }
            Detail(away);
            if (away > (kind == Kind.Zombie ? SlowHalfRate : HalfRate) && ((Time.frameCount + turn) & 1) == 0) return;
            if (waited <= 0) return;

            Vector3 here = transform.position;
            float heading = transform.eulerAngles.y;
            if (carrier != null) { here = carrier.InverseTransformPoint(here); heading -= carrier.eulerAngles.y; }
            if (!started) { started = true; was = here; yaw = heading; now.velocity = Vector3.zero; now.turning = 0; }
            Vector3 speed = Quaternion.Euler(0, -heading, 0) * ((here - was) / waited);
            if (speed.sqrMagnitude > 400) speed = Vector3.zero; // it was put somewhere else
            float blend = 1 - Mathf.Exp(-14 * waited);
            now.velocity = Vector3.Lerp(now.velocity, speed, blend);
            now.turning = Mathf.Lerp(now.turning, Mathf.DeltaAngle(yaw, heading) / waited, blend);
            was = here;
            yaw = heading;
            now.target = transform.InverseTransformPoint(target);
            now.mood = Mood;
            now.time = moveTime;
            now.hidden = hidden * hidden * (3 - 2 * hidden);
            now.dead = dead && fall == Fall.None ? Mathf.Clamp01(moveTime / Length(CreatureMove.Die)) : 0;
            now.near = away < Rough;
            now.mannered = mannered * mannered * (3 - 2 * mannered);
            Rig.duck = Mathf.MoveTowards(Rig.duck, dead ? 0 : Duck, waited * 6);
            Rig.Step(Mathf.Min(waited, 0.1f), now);
            if (fall == Fall.Losing) Lose(waited); else if (fall == Fall.Rising) Mix(waited);
            waited = 0;
            if (fall != Fall.None) return;
            settled = (dead && now.dead >= 1 && !Rig.reel.Busy) || (hidden >= 1 && wantsHidden >= 1 && moveTime < 0 && (kind == Kind.Rootfiend || kind == Kind.Zombie));
        }

        /// One step of its movement without the game, to look at it in the editor.
        public void Rehearse(float dt, in CreatureNow state, bool buried, uint fate)
        {
            if (fate > 0) Rig.Fate(fate);
            Rig.buried = buried;
            Rig.Step(dt, state);
        }

        /// The same for a blow.
        public void RehearseBlow(BodyPart part, Vector3 lever, Vector3 way, float hard, Weapon weapon) => Rig.reel.Take(part, lever, way, hard, weapon, true);

        public void RehearseHurt(Hurt what, float seconds) => (Rig as BeastRig)?.Suffer(what, seconds);

        float noticed;
        int told;
        /// How much its hide stands out in the dark, see Stuff.shader. What hides or pretends to be a man looks like everything else; what comes stands out, and most of all what strikes.
        void Notice()
        {
            if (gone || beyond || kind == Kind.Wraith) return;
            float want = costume != null && costume.Man ? 0 : (dead ? 0.3f : Time.time < flareUntil ? 1 : Mood == CreatureMood.Hunt ? 0.8f : 0.5f) * (1 - hidden) * (kind == Kind.Thief ? 0.9f : 1); // their cloth is lighter than a hide: they would look like statues
            noticed = Mathf.MoveTowards(noticed, want, 0.12f);
            int now = Mathf.RoundToInt(noticed * 255) | (turn * 97 & 255) << 8;
            if (now != told) skin.SetShaderUserValue((uint)(told = now));
        }

        /// What the fog hides completely needs no drawing. The eyes are seen from further off.
        void Fog()
        {
            if (eye == null) eye = Camera.main;
            if (eye == null) return;
            float away = Vector3.Distance(eye.transform.position, transform.position), sight = Ambushes.Sight + 6;
            bool far = away > (beyond ? sight : sight + 3);
            if (far == beyond) return;
            beyond = far;
            Vanish(gone);
        }

        /// From afar the eyes would be a single pixel; they grow with distance, so that they can be seen in the dark before the body.
        void Widen()
        {
            if (eye == null) eye = Camera.main;
            if (eye == null) return;
            var size = Vector3.one * Mathf.Clamp(Vector3.Distance(eye.transform.position, transform.position) * 0.002f / eyeSize, 1, 3.5f) * (1 + 0.5f * flare);
            if (Time.time > flareUntil) flare = 0;
            foreach (var one in eyes) one.transform.localScale = size;
        }

        void Vanish(bool away)
        {
            gone = away;
            skin.forceRenderingOff = gone || beyond;
            foreach (var one in eyes) one.forceRenderingOff = gone || beyond;
            Gashes.Hide(this, gone || beyond);
        }

        void Detail(float away)
        {
            if (away < FarAway && away > (rough ? Rough - 1.5f : Rough) != rough) skin.sharedMesh = (rough = !rough) ? far : near;
        }

        float Away()
        {
            if (!skin.isVisible) return float.MaxValue;
            if (eye == null) eye = Camera.main;
            return eye == null ? 0 : Vector3.Distance(eye.transform.position, transform.position);
        }

        // ---------------------------------------------------------------- Building

        /// Every mesh made so far, by name. Save these as assets; Clear before making new versions.
        public static readonly Dictionary<string, Mesh> Meshes = new Dictionary<string, Mesh>();

        /// [0] solid bodies, [1] ghosts, [2] eyes. Save the textures first, then the materials.
        public static Material[] MakePalette(out Texture2D[] textures)
        {
            var colours = Figure.PaintPalette("Creature Palette");
            var light = Figure.PaintLight("Creature Light");
            textures = new[] { colours, light };
            var solid = new Material(Shader.Find("ProtectTheKing/Stuff")) { name = "Creature" };
            solid.SetTexture("_GrainMap", Grain.Map);
            solid.SetTexture("_BaseMap", colours);
            solid.SetColor("_BaseColor", Color.white);
            solid.EnableKeyword("_EMISSION");
            solid.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            solid.SetTexture("_EmissionMap", light);
            solid.SetColor("_EmissionColor", Color.white);
            return new[] { solid, WraithRig.GhostMaterial(colours, light), OrderMarker.GlowMaterial(Color.white) };
        }

        /// Makes the body as a child of this object. Call Setup first. Calling it again replaces the old body.
        public void Build(Material[] palette)
        {
            var old = transform.Find("Body");
            if (old != null) { if (Application.isPlaying) Destroy(old.gameObject); else DestroyImmediate(old.gameObject); }
            rig = null;
            var plan = CreatureRig.For(kind);
            frame = new GameObject("Body").transform;
            frame.SetParent(transform, false);
            frame.localScale = Vector3.one * plan.Size(variant);

            bones = new Transform[plan.Count];
            var places = new Vector3[bones.Length];
            var turns = new Quaternion[bones.Length];
            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                plan.Rest(i, out int parent, out places[i], out turns[i]);
                bones[i] = new GameObject("Bone " + i).transform;
                bones[i].SetParent(parent < 0 ? frame : bones[parent], false);
                var back = parent < 0 ? Quaternion.identity : Quaternion.Inverse(turns[parent]);
                bones[i].SetLocalPositionAndRotation(back * (places[i] - (parent < 0 ? Vector3.zero : places[parent])), back * turns[i]);
                bind[i] = Matrix4x4.TRS(places[i], turns[i], Vector3.one).inverse;
            }
            near = Drawn(plan, true, bind);
            far = Drawn(plan, false, bind);

            skin = frame.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = near;
            skin.bones = bones;
            skin.rootBone = frame;
            skin.localBounds = plan.Reach;
            skin.updateWhenOffscreen = false;
            skin.quality = SkinQuality.Bone2;
            skin.skinnedMotionVectors = false;
            Plain(skin, palette[plan.Ghostly ? 1 : 0]);

            plan.Eyes(variant, out int bone, out var spots, out float size, out var colour);
            eyeSize = size;
            head = bones[bone];
            string key = kind + " Eye " + variant;
            if (!Meshes.TryGetValue(key, out var glow) || glow == null) Meshes[key] = glow = EyeMesh(key, size, colour);
            eyes = new Renderer[spots.Length]; // one each, so that every eye grows in its own socket
            for (int i = 0; i < spots.Length; i++)
            {
                var one = new GameObject("Eye");
                one.transform.SetParent(head, false);
                one.transform.localPosition = spots[i];
                one.AddComponent<MeshFilter>().sharedMesh = glow;
                eyes[i] = one.AddComponent<MeshRenderer>();
                Plain(eyes[i], palette[2]);
            }
        }

        Mesh Drawn(CreatureRig plan, bool fine, Matrix4x4[] bind)
        {
            string name = kind + " " + variant + (fine ? "" : " Far");
            if (Meshes.TryGetValue(name, out var mesh) && mesh != null) return mesh;
            var shape = new Shape(fine) { Living = true };
            plan.Draw(shape, variant);
            return Meshes[name] = shape.Finish(name, bind);
        }

        /// A small star with a soft halo, seen from every side.
        static Mesh EyeMesh(string name, float size, Color colour)
        {
            var spots = new List<Vector3>();
            var tints = new List<Color>();
            var tris = new List<int>();
            void Star(float r, Color tint)
            {
                int first = spots.Count;
                foreach (var way in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back }) { spots.Add(way * r); tints.Add(tint); }
                foreach (int up in new[] { 0, 1 })
                    foreach (var (a, b) in new[] { (2, 4), (4, 3), (3, 5), (5, 2) }) { tris.Add(first + up); tris.Add(first + a); tris.Add(first + b); }
            }
            Star(size * 2.2f, new Color(colour.r, colour.g, colour.b, 0.22f));
            Star(size * 1.3f, new Color(colour.r, colour.g, colour.b, 0.6f));
            Star(size * 0.7f, Color.Lerp(colour, Color.white, 0.6f));
            var mesh = new Mesh { name = name };
            mesh.SetVertices(spots);
            mesh.SetColors(tints);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static void Plain(Renderer surface, Material material)
        {
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.lightProbeUsage = LightProbeUsage.Off;
            surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
            surface.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
        }
    }
}
