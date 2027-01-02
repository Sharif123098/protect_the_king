using UnityEngine;

namespace ProtectTheKing
{
    /// What the fighters ask of a body: blows and parries aimed at real places, falls that begin in the pose and speed of this moment, and getting up from the way he really lies.
    public sealed partial class Figure
    {
        const float FallsFor = 32; // metres from the eye: further off nobody sees how he falls

        // ---- Blows

        /// See FigureMotion.Strike. Nothing is played twice: every blow is made for its mark.
        public void Strike(Vector3 at, float plane, bool stab, float lands, float strong, bool fake = false) { if (dead) return; Ready(); motion?.Strike(at, plane, stab, lands, strong, fake); }
        public void Aim(Vector3 at) => motion?.Aim(at);
        public void Miss() => motion?.Miss();
        /// Holds shield or weapon against what comes from there. begins: the first call; after that it follows the claw.
        public void Ward(Vector3 from, bool begins, float seconds = 0) { if (dead) return; Ready(); motion?.Ward(from, begins, seconds); }
        public void Meet(float strong) => motion?.Meet(strong);
        public void Flinch() { if (dead) return; Ready(); motion?.Flinch(); }

        /// Closes the hand that is free around a flask.
        public void Grasp(Transform flask)
        {
            if (motion == null) return;
            flask.SetParent(bones[motion.DrinksRight ? Bone.HandR : Bone.HandL], false);
            flask.localPosition = new Vector3(0, -Bone.Grip, 0);
            flask.localRotation = Quaternion.Euler(90, 0, 0);
        }

        /// 0 to 1, how much his arms and breath have had to do lately.
        public float Tired { get; set; }
        /// Down on one knee because he can no longer stand.
        public bool Sinks { get; set; }

        void Suffer()
        {
            if (role != Role.Guard) return;
            float share = life == null ? 1 : life.Share;
            motion.Worn = Mathf.Max(Tired, Mathf.InverseLerp(0.65f, 0.1f, share) * 0.85f);
            motion.Hurts = Mathf.InverseLerp(0.5f, 0.2f, share);
            motion.Kneels = Sinks || low > 0 ? 1 : 0;
            motion.Holds = Sinks;
        }

        // ---- Falling

        enum Fall { None, Watched, Falling, Landed, Lying, Rising }
        Fall fall;
        Tumble tumble;
        readonly Transform[] limbs = new Transform[12];
        Vector3 going, struckAt, struckWay, lainAt;
        float struckHard, low, up;
        bool alive, onBelly;
        Quaternion[] lain;

        /// The ground has him, by his own weight and not by a drawn pose.
        public bool Loose => fall != Fall.None && fall != Fall.Rising;
        /// The middle of his body, wherever he has come to lie.
        public Vector3 Middle => bones == null || bones.Length <= Bone.Hips ? transform.position : bones[Bone.Hips].position;

        /// He loses his footing: with the speed he had, pushed where he was struck. alive: he throws out his hands. When too many fall at once, or nobody sees it, the drawn fall has to do.
        public void Topple(Vector3 speed, Vector3 place, Vector3 way, float hard, bool lives)
        {
            if (dead) return;
            Ready();
            if (motion == null || sits || bones.Length <= Bone.FootR || Application.isPlaying && Away() > FallsFor || (tumble = Tumble.Take()) == null) { Drop(); return; }
            dead = true;
            settled = playing = false;
            fall = Fall.Watched;
            going = speed; struckAt = place; struckWay = way.normalized; struckHard = hard; alive = lives;
            for (int i = 0; i < 3; i++)
            {
                limbs[i] = bones[Bone.ArmL + i]; limbs[3 + i] = bones[Bone.ArmR + i];
                limbs[6 + i] = bones[Bone.ThighL + i]; limbs[9 + i] = bones[Bone.ThighR + i];
            }
            tumble.Watch(new Tumble.Bones
            {
                root = transform, hips = bones[Bone.Hips], waist = bones[Bone.Waist], chest = bones[Bone.Chest], neck = bones[Bone.Neck], head = bones[Bone.Head], limbs = limbs,
                size = frame.localScale.y, crown = 0.1f, trunk = 0.12f, palm = 0.1f
            });
        }

        /// One frame of it. True as long as the falling moves him and not he himself.
        bool Falls(float dt)
        {
            if (fall == Fall.None || fall == Fall.Rising) return false;
            if (fall == Fall.Watched)
            {
                motion.Step(dt, 0, 0);
                tumble.Begin(going, dt, alive, -1, alive ? 0.12f : 0.04f);
                if (struckHard > 0) tumble.Hit(struckAt, struckWay, struckHard);
                fall = Fall.Falling;
                return true;
            }
            if (fall != Fall.Falling) return true;
            tumble.Step(dt);
            Lay(dt);
            if (tumble.Rests) { fall = Fall.Landed; onBelly = tumble.FaceDown; }
            return true;
        }

        void Lay(float dt)
        {
            tumble.Show();
            motion.Slack(dt);
        }

        /// Once, when he has come to rest: where his feet belong now and which way he looks, so that he gets up where he lies.
        public bool Landed(out Vector3 feet, out Vector3 ahead)
        {
            feet = ahead = default;
            if (fall != Fall.Landed) return false;
            ahead = onBelly ? tumble.Along : -tumble.Along;
            feet = tumble.Middle + ahead * (onBelly ? 0.1f : 0.44f * frame.localScale.y);
            return true;
        }
        /// His feet have been set there: the body stays where it was.
        public void Laid() { if (fall != Fall.Landed) return; tumble.Show(); motion.Slack(0); LetGo(); fall = Fall.Lying; settled = true; }

        void LetGo() { tumble?.Release(); tumble = null; }

        /// From the ground up: out of the pose in which he lies.
        void RiseUp()
        {
            if (fall == Fall.None || fall == Fall.Rising) return;
            if (tumble != null) { onBelly = tumble.FaceDown; LetGo(); }
            lain ??= new Quaternion[Bone.Hem + 1];
            for (int i = 0; i < lain.Length; i++) lain[i] = bones[i].localRotation;
            lain[0] = bones[0].rotation;
            lainAt = bones[0].position;
            up = 0;
            low = onBelly ? 1 : 0;
            fallen = onBelly ? 0 : 1;
            fall = Fall.Rising;
            motion.Skip(0);
        }

        /// Lets the lying pose go bit by bit: hips and trunk first, the head last of all.
        void Mix(float dt)
        {
            up += dt / riseTime;
            low = onBelly && up < 0.62f ? 1 : 0;
            if (up >= 0.8f) { if (up >= 1) fall = Fall.None; return; }
            float k = Mathf.SmoothStep(0, 1, up / 0.8f);
            var hips = bones[0];
            hips.SetPositionAndRotation(Vector3.Lerp(lainAt, hips.position, k), Quaternion.Slerp(lain[0], hips.rotation, k));
            for (int i = 1; i < lain.Length; i++) bones[i].localRotation = Quaternion.Slerp(lain[i], bones[i].localRotation, i == Bone.Head || i == Bone.Neck ? k * k : k);
        }

        void OnDisable()
        {
            all.Remove(this); if (tumble == null) return; LetGo(); fall = Fall.Lying; settled = true; }
    }

    sealed partial class FigureMotion
    {
        /// While the ground has him: the blade stays in his fist, cloak and what he carries hang down.
        public void Slack(float dt)
        {
            act = None;
            mix = 0;
            if (sheathed && inHand) bones[Bone.Weapon].SetPositionAndRotation(bones[Bone.HandR].TransformPoint(0, -Bone.Grip, 0), bones[Bone.HandR].rotation);
            float k = Follow(5, dt);
            bones[Bone.Cloak].localRotation = Quaternion.Slerp(bones[Bone.Cloak].localRotation, Quaternion.identity, k);
            bones[Bone.Hem].localRotation = Quaternion.Slerp(bones[Bone.Hem].localRotation, Quaternion.identity, k);
        }
    }
}
