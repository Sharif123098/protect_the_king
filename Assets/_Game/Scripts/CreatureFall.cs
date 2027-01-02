using UnityEngine;

namespace ProtectTheKing
{
    /// The body in the hands of its own weight: how it loses its footing, lies, and gets up again from the way it lies. The falling itself is in Tumble.cs.
    public sealed partial class CreatureBody
    {
        /// Losing: struck, one more frame on its feet, to see how fast every part moves. Rising: from the way it lay into its own movements.
        enum Fall { None, Losing, Falling, Lying, Rising }

        const float Blends = 0.55f, TooFar = 32; // seconds; metres from the eye at which nobody sees how it falls

        Fall fall;
        Tumble tumble;
        readonly Transform[] limbs = new Transform[12];
        Quaternion[] lay;
        Vector3 layAt, going, pushAt, pushWay, along;
        float push, rising, holds;
        int failing;
        bool limp, faceDown, rehearsed;
        Vector3 alsoAt, alsoWay; float also; // a second push of the same blow

        /// It falls or lies there, and nothing but its weight moves it.
        public bool Falls => fall == Fall.Losing || fall == Fall.Falling || fall == Fall.Lying;
        /// It lies still.
        public bool Lies => fall == Fall.Lying;
        /// Where its hips are, while it falls.
        public Vector3 Middle => fall == Fall.Falling || fall == Fall.Lying && tumble != null ? tumble.Middle : bones[0].position;

        /// Loses its footing. speed: how fast it is going, in the world. quick: the push of the blow, metres per second where it struck. dies: nothing in it holds any longer. leg, seconds: which one gives way (0 left, 1 right, -1 neither), and how long the other still carries.
        /// False when this body cannot, or nobody would see it: then the old ways of falling have to do.
        public bool Topple(Vector3 speed, Vector3 place, Vector3 way, float quick, bool dies, int leg, float seconds)
        {
            if (kind == Kind.Rootfiend || kind == Kind.Wraith || gone || beyond || Carrier != null || frame.localPosition.y < -0.05f) return false;
            if (fall == Fall.Falling || fall == Fall.Lying && tumble != null)
            {
                fall = Fall.Falling;
                tumble.Hit(place, way, quick);
                if (dies) { tumble.Slacken(); Dies(); }
                return true;
            }
            if (!rehearsed && Away() > TooFar || !(Rig is BeastRig)) return false;
            tumble ??= Tumble.Take();
            if (tumble == null) return false;
            for (int i = 0; i < 12; i++) limbs[i] = bones[7 + i / 3 * 4 + i % 3];
            tumble.Watch(new Tumble.Bones
            {
                root = transform, hips = bones[0], waist = bones[1], chest = bones[2], neck = bones[3], nape = bones[4], head = bones[5], limbs = limbs,
                size = frame.localScale.y, crown = 0.07f, palm = kind == Kind.Stalker ? 0.2f : 0.13f, trunk = kind == Kind.Stalker ? 0.13f : variant % 5 == 2 ? 0.17f : 0.11f
            });
            fall = Fall.Losing;
            also = 0;
            (Rig as BeastRig).Unhurt();
            going = speed; pushAt = place; pushWay = way; push = quick; failing = leg; holds = seconds;
            limp = dies;
            settled = false;
            if (dies) Dies();
            return true;
        }

        void Dies() { dead = limp = true; wantsManner = Manner.None; SetEyes(false); }

        /// One frame after the blow, when its own movements have gone on once more.
        void Lose(float since)
        {
            tumble.Begin(going, since, !limp, failing < 0 ? -1 : 2 + failing, holds);
            if (push > 0) tumble.Hit(pushAt, pushWay, push);
            if (also > 0) tumble.Hit(alsoAt, alsoWay, also);
            fall = Fall.Falling;
        }

        /// What its own speed adds while it loses its footing: a turn to one side, legs that run on. Right after Topple.
        internal void Also(Vector3 place, Vector3 way, float quick) { if (fall == Fall.Losing) { alsoAt = place; alsoWay = way; also = quick; } }

        /// A blow at one that is falling or lies there.
        public void Push(Vector3 place, Vector3 way, float quick) { if (tumble != null && (fall == Fall.Falling || fall == Fall.Lying)) { tumble.Hit(place, way, quick); fall = Fall.Falling; } }

        /// Something stands in its way: back by so much.
        public void Hold(Vector3 back) { if (fall == Fall.Falling) tumble.Hold(back); }

        /// Every frame while it falls or lies.
        void Sink(float dt)
        {
            if (((Time.frameCount + turn) & 7) == 0) Detail(Away());
            if (fall != Fall.Falling) return;
            tumble.Step(dt);
            tumble.Show();
            if (!tumble.Rests) return;
            fall = Fall.Lying;
            along = tumble.Along;
            faceDown = tumble.FaceDown;
            if (dead) LetGo();
        }

        void LetGo() { tumble?.Release(); tumble = null; }

        /// Which way it will look when it gets up from here.
        public Vector3 Upward => along;

        /// Gets up from the way it lies. Turn the creature to Upward first. Returns the seconds that takes.
        public float GetUp()
        {
            LetGo();
            lay ??= new Quaternion[bones.Length];
            for (int i = 1; i < bones.Length; i++) lay[i] = bones[i].localRotation;
            lay[0] = bones[0].rotation;
            layAt = bones[0].position;
            fall = Fall.Rising;
            rising = 0;
            dead = limp = started = false;
            Rig.supine = faceDown ? 0 : Random.value < 0.5f ? -1 : 1;
            Rig.Afresh();
            Play(CreatureMove.Up);
            return Length(CreatureMove.Up);
        }

        /// Out of the way it lay into what its own movements make of it.
        void Mix(float dt)
        {
            rising += dt / Blends;
            if (rising >= 1) { fall = Fall.None; return; }
            float k = rising * rising * (3 - 2 * rising);
            for (int i = 1; i < bones.Length; i++) bones[i].localRotation = Quaternion.Slerp(lay[i], bones[i].localRotation, k);
            bones[0].SetPositionAndRotation(Vector3.Lerp(layAt, bones[0].position, k), Quaternion.Slerp(lay[0], bones[0].rotation, k));
        }

        /// Somebody else now, or gone.
        void Unfall() { fall = Fall.None; limp = false; LetGo(); }
        void OnDisable() { LetGo(); if (fall != Fall.None && !dead) fall = Fall.None; }

        /// For the films: loses its footing without the game.
        internal void RehearseFall(Vector3 speed, Vector3 place, Vector3 way, float quick, bool dies, int leg, float seconds) { fall = Fall.None; LetGo(); rehearsed = true; if (Topple(speed, place, way, quick, dies, leg, seconds)) return; throw new System.InvalidOperationException("does not fall"); }
        internal bool RehearseSink(float dt, in CreatureNow now)
        {
            if (fall == Fall.Losing) { Rig.Step(dt, now); Lose(dt); }
            else if (fall == Fall.Falling) Sink(dt);
            else if (fall == Fall.Rising) { Rig.Step(dt, now); Mix(dt); }
            return fall == Fall.Lying;
        }
    }
}
