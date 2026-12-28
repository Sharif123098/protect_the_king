using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The commander's own two hands at work: against the carriage, on a rope, around a spade. They lie on real places in the world, and his body leans into it.
    /// Whoever lets him work calls Show in every frame; without a call the hands go down and his weapon comes back.
    [DefaultExecutionOrder(92)] // after the sword arm, which moves the view, and after Burden
    sealed class WorkHands : MonoBehaviour
    {
        const float Upper = 0.31f, Fore = 0.3f, Reach = 0.585f;

        static WorkHands one;
        static Material dull;

        /// Whole numbers are strokes.
        public static float Beat { get; private set; }
        /// True in the frame in which a blow lands or a heave is strongest.
        public static bool Struck { get; private set; }
        public static bool Busy => one != null && one.shown > 0.02f;

        Labour kind;
        Vector3 pointL, pointR, seenL, seenR; // in the world
        float effort, given = -1, shown, lean, heave, nod;
        int askedAt = -9, stroke = int.MinValue;
        bool took, wasDrawn;
        Transform eye, palmL, palmR, fistL, fistR, armL, armR, tool;
        Held toolIs;
        MeshRenderer[] parts;

        /// left, right: where the hands touch, in the world.
        public static void Show(Labour kind, Vector3 left, Vector3 right, float effort = 1, float beat = -1)
        {
            if (kind == Labour.None || Burden.Now != null || !Ready()) return;
            if (one.kind != kind && one.shown > 0.05f) { one.askedAt = Time.frameCount - 2; return; } // first the hands come down
            if (one.kind != kind || one.shown <= 0) { one.kind = kind; one.stroke = int.MinValue; if (beat < 0) Beat = 0; one.seenL = left; one.seenR = right; if (kind != Labour.Light) flask = null; one.Take(ToolOf(kind)); }
            one.pointL = left; one.pointR = right; one.effort = effort; one.given = beat;
            one.askedAt = Time.frameCount;
            if (!one.enabled) one.enabled = true;
        }

        /// Good places for both hands around one point.
        public static void Show(Labour kind, Vector3 place, float effort = 1)
        {
            var view = Ambushes.Eye;
            if (view == null) return;
            Vector3 side = Vector3.Cross(Vector3.up, Walker.Flat(place - view.position).normalized);
            float wide = kind == Labour.Push ? 0.19f : kind == Labour.Lift ? 0.22f : kind == Labour.Pull || kind == Labour.Ring ? 0 : 0.06f;
            Vector3 high = kind == Labour.Pull || kind == Labour.Ring ? Vector3.up * 0.06f : Vector3.zero;
            if (kind == Labour.Haul) { side = Vector3.zero; high = Vector3.up * -0.25f; }
            Show(kind, place - side * wide - high, place + side * wide + high, effort);
        }

        /// Leans against a wall, a gate or a cart: a point of its surface and the way out of it. He is drawn close, as long as he is not far off.
        public static void Against(Vector3 surface, Vector3 outward, float effort = 1, float high = 1.38f)
        {
            var move = Commander.Instance != null ? Commander.Instance.GetComponent<CharacterController>() : null;
            if (move == null) return;
            outward = Walker.Flat(outward).normalized;
            Vector3 me = move.transform.position, aside = Vector3.Cross(Vector3.up, outward);
            float away = Vector3.Dot(me - surface, outward);
            if (away > 1.7f || away < 0) return;
            if (move.enabled && Mathf.Abs(away - 0.52f) > 0.02f) move.Move(outward * (Mathf.Clamp((0.52f - away) * 4, -1, 1) * Time.deltaTime));
            Vector3 at = surface + aside * Vector3.Dot(me - surface, aside);
            at.y = me.y - 1 + high;
            Show(Labour.Push, at, effort);
        }

        /// What the hands do for a deed, by its words.
        public static void ForDeed(string what, Vector3 place, float done)
        {
            var kind = what.StartsWith("dig") ? Labour.Dig : what.StartsWith("cut") ? Labour.Chop : what.StartsWith("open the chest") ? Labour.Lift : what.StartsWith("pull") ? Labour.Pull : what.StartsWith("light") ? Labour.Light : Labour.Lift;
            if (kind == Labour.Lift) place += Vector3.up * (0.45f + 0.2f * done);
            if (kind == Labour.Pull) place += Vector3.up * (0.95f + 0.25f * done);
            if (kind == Labour.Chop) place += Vector3.up * 0.42f;
            if (kind == Labour.Light) place += Vector3.up * 0.9f;
            Show(kind, place, 0.6f + 0.4f * done);
        }

        static Mesh flask;
        static float tips;

        /// Holds a healing potion to somebody's mouth. done: 0 to 1, the bottle tips over meanwhile.
        internal static void Pour(Vector3 mouth, float done)
        {
            var models = WareModels.Now;
            if (models == null || Burden.Now != null || !Ready()) return;
            flask = models.potion;
            tips = done;
            // Low enough to belong to him who lies there, high enough to be seen.
            var view = Ambushes.Eye;
            Vector3 at = view.position + (mouth - view.position).normalized * 0.42f + view.forward * 0.16f - view.up * 0.06f;
            Show(Labour.Light, at, at, 0.5f);
            if (one.kind == Labour.Light) one.tool.GetComponent<MeshFilter>().sharedMesh = flask;
        }

        /// Drinks from a mug of his own.
        internal static void Sip(Mesh mug, float done)
        {
            if (mug == null || Burden.Now != null || !Ready()) return;
            flask = mug;
            tips = -1; // stands upright in his fist
            var view = Ambushes.Eye;
            float up = Mathf.Sin(Mathf.Clamp01(done) * Mathf.PI);
            Vector3 at = view.position + view.forward * (0.56f - 0.05f * up) - view.up * (0.36f - 0.17f * up) + view.right * (0.17f * (1 - 0.7f * up));
            Show(Labour.Light, at, at, 0.5f);
            if (one.kind == Labour.Light) one.tool.GetComponent<MeshFilter>().sharedMesh = flask;
        }

        /// Makes the hands while the world is being loaded.
        public static void Prepare() => Ready();

        static Held ToolOf(Labour kind) => kind == Labour.Dig ? Held.Spade : kind == Labour.Pick ? Held.Pick : kind == Labour.Chop ? Held.Axe : kind == Labour.Hammer ? Held.Hammer : kind == Labour.Saw ? Held.Saw : kind == Labour.Light ? Held.Lantern : Held.None;

        static bool Ready()
        {
            if (one != null) return true;
            var view = Ambushes.Eye;
            var arsenal = view != null ? view.Find("Arsenal") : null;
            if (arsenal == null) return false;
            var go = new GameObject("Work Hands");
            go.transform.SetParent(view, false);
            one = go.AddComponent<WorkHands>();
            one.Make(view, arsenal);
            return true;
        }

        void Make(Transform view, Transform arsenal)
        {
            eye = view;
            Mesh glove = null, gloveLeft = null, arm = null;
            Material skin = null;
            foreach (var part in arsenal.GetComponentsInChildren<MeshFilter>(true))
            {
                if (part.name == "Right Hand") glove = part.sharedMesh; else if (part.name == "Left Hand") gloveLeft = part.sharedMesh; else if (part.name == "Right Arm") arm = part.sharedMesh;
                skin = part.GetComponent<MeshRenderer>().sharedMaterial;
            }
            if (dull == null) { dull = new Material(skin) { name = "Work Tool" }; dull.SetFloat("_Trace", 0.1f); }
            palmR = Part("Right Palm", WorkShape.Palm(false), skin); palmL = Part("Left Palm", WorkShape.Palm(true), skin);
            fistR = Part("Right Fist", glove, skin); fistL = Part("Left Fist", gloveLeft, skin);
            armR = Part("Right Arm", arm, skin); armL = Part("Left Arm", arm, skin);
            tool = Part("Tool", null, dull);
            parts = GetComponentsInChildren<MeshRenderer>(true);
            foreach (var part in parts) part.enabled = false;
            enabled = false;
        }

        Transform Part(string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name).transform;
            part.SetParent(transform, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = part.gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return part;
        }

        void OnDestroy() { if (one == this) one = null; }
        void OnDisable() { Back(); shown = 0; Struck = false; }

        void Take(Held what)
        {
            toolIs = what;
            tool.GetComponent<MeshFilter>().sharedMesh = what == Held.None ? null : TownThings.Of(what);
        }

        bool Flat => kind == Labour.Push;

        /// The weapon goes away, and comes back.
        void Away()
        {
            if (took) return;
            took = true;
            var sword = Sword.Instance;
            wasDrawn = sword != null && sword.Drawn;
            if (sword != null) sword.Drawn = false;
            if (Arsenal.Instance != null) Arsenal.Instance.Aside = true;
            foreach (var part in parts) part.enabled = true;
            foreach (var part in new[] { palmL, palmR }) part.gameObject.SetActive(Flat);
            foreach (var part in new[] { fistL, fistR }) part.gameObject.SetActive(!Flat);
        }

        void Back()
        {
            if (!took) return;
            took = false;
            if (Arsenal.Instance != null) Arsenal.Instance.Aside = false;
            if (Sword.Instance != null && wasDrawn && Burden.Now == null && (Arsenal.Instance == null || Arsenal.Instance.Weapon == Weapon.Sword)) Sword.Instance.Drawn = true;
            if (parts != null) foreach (var part in parts) if (part != null) part.enabled = false;
        }

        static float Ease(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3 - 2 * t); }

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Struck = false;
            if (dt <= 0) return;
            bool on = askedAt >= Time.frameCount - 1 && !Story.Plays;
            if (on) Away();
            shown = Mathf.MoveTowards(shown, on ? 1 : 0, dt / (on ? 0.34f : 0.28f));
            if (shown <= 0) { Back(); enabled = false; return; }

            Beat = given >= 0 ? given : Beat + dt * (kind == Labour.Hammer ? 0.9f : kind == Labour.Chop || kind == Labour.Pick ? 0.62f : kind == Labour.Dig ? 0.42f : kind == Labour.Haul || kind == Labour.Bandage ? 0.7f : 0.45f);
            float lands = kind == Labour.Chop || kind == Labour.Pick || kind == Labour.Hammer ? 0.74f : kind == Labour.Dig ? 0.24f : 0.3f, c = Beat - Mathf.Floor(Beat);
            int now = Mathf.FloorToInt(Beat - lands);
            if (stroke == int.MinValue) stroke = now; else if (now != stroke) { stroke = now; Struck = on; if (on) Jolt(); }
            heave = Ease(0.02f, 0.3f, c) * (1 - Ease(0.52f, 0.92f, c));

            // He bends towards his work, and his weight goes into every heave.
            bool strains = kind == Labour.Push || kind == Labour.Lever || kind == Labour.Lift || kind == Labour.Wheel || kind == Labour.Winch;
            lean = Mathf.Lerp(lean, on ? 1 : 0, 1 - Mathf.Exp(-6 * dt));
            float back = kind == Labour.Pull || kind == Labour.Ring ? -1 : 1, load = heave * effort;
            Vector3 ahead = Walker.Flat(eye.forward).normalized, work = (pointL + pointR) * 0.5f - eye.position;
            // He looks at what his hands do: low work draws his eyes down a little.
            float below = Mathf.Atan2(-work.y, Mathf.Max(0.2f, Vector3.Dot(work, ahead))) * Mathf.Rad2Deg - Mathf.DeltaAngle(0, eye.eulerAngles.x);
            nod = Mathf.Lerp(nod, on ? Mathf.Clamp(below - 19, 0, 24) : 0, 1 - Mathf.Exp(-4 * dt));
            eye.position += (ahead * (back * (0.05f + 0.08f * load)) - Vector3.up * (strains ? 0.1f + 0.05f * load : 0.06f)) * lean;
            eye.localRotation *= Quaternion.Euler((strains ? 3 + 3 * load : 2) * lean + nod, 0, (strains ? 0.8f * Mathf.Sin(Time.time * 31) * load * effort : 0) * lean);

            float k = 1 - Mathf.Exp(-16 * dt);
            seenL = Vector3.Lerp(seenL, pointL, k); seenR = Vector3.Lerp(seenR, pointR, k);
            Pose(c);
        }

        void Jolt()
        {
            if (Sword.Instance == null) return;
            if (toolIs != Held.None && toolIs != Held.Lantern) Sword.Instance.Kick(new Vector3(-0.9f, Random.Range(-0.4f, 0.4f), Random.Range(-0.5f, 0.5f)));
            else if (kind == Labour.Push) Sword.Instance.Kick(new Vector3(0.7f * effort, Random.Range(-0.3f, 0.3f), Random.Range(-0.6f, 0.6f)));
        }

        void Pose(float c)
        {
            Vector3 L = eye.InverseTransformPoint(seenL), R = eye.InverseTransformPoint(seenR), up = eye.InverseTransformDirection(Vector3.up), low = new Vector3(0, -0.55f, -0.12f) * (1 - Ease(0, 1, shown));
            Vector3 l = L, r = R, al = up, ar = up, middle = (L + R) * 0.5f;
            switch (kind)
            {
                case Labour.Push:
                {
                    // The heels of the hands press harder with every heave; the wood does not give, the arms do.
                    Vector3 face = Vector3.Cross(R - L, up).normalized; // away from him, into the wood
                    if (face.z < 0) face = -face;
                    Palm(palmL, true, L, face, up); Palm(palmR, false, R, face, up);
                    Arm(armL, true, palmL, low); Arm(armR, false, palmR, low);
                    palmL.localPosition += low; palmR.localPosition += low;
                    return;
                }
                case Labour.Haul:
                {
                    Vector3 rope = R - L;
                    float a = Ease(0, 0.55f, c) - Ease(0.55f, 1, c), d = Mathf.Repeat(c + 0.5f, 1), b = Ease(0, 0.55f, d) - Ease(0.55f, 1, d);
                    l = L + rope * a; r = L + rope * b; al = ar = rope.normalized;
                    break;
                }
                case Labour.Pull: case Labour.Ring: { var rope = R - L; al = ar = rope.sqrMagnitude > 0.003f ? rope.normalized : up; Vector3 give = new Vector3(0, 0.02f, -0.05f) * (heave * effort); l += give; r += give; break; }
                case Labour.Winch: case Labour.Lever: case Labour.Bellows: case Labour.Wheel: al = ar = Vector3.right; break;
                case Labour.Lift: case Labour.Carry: { al = new Vector3(0, 0.1f, 1); ar = al; Vector3 raise = up * (0.03f * heave * effort); l += raise; r += raise; break; }
                case Labour.Bandage:
                {
                    float a = Beat * Mathf.PI * 2;
                    var round = new Vector3(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f, 0.03f * Mathf.Sin(a));
                    r = R + new Vector3(0.05f, 0.02f, -0.05f) + round; l = L + new Vector3(-0.05f, 0.02f, -0.05f) - round * 0.8f;
                    ar = new Vector3(-0.6f, 0.3f, 1); al = new Vector3(0.6f, 0.3f, 1);
                    break;
                }
                case Labour.Light: r = Within(R + up * 0.1f - new Vector3(0, 0, 0.1f), 1); ar = new Vector3(0, 0, 1); l = new Vector3(-0.3f, -0.9f, 0.3f); break;
                default: Tools(c, middle, up, ref l, ref r, ref al, ref ar); break;
            }
            l = Within(l, -1) + low; r = Within(r, 1) + low;
            Fist(fistL, true, l, al); Fist(fistR, false, r, ar);
            Arm(armL, true, fistL, Vector3.zero); Arm(armR, false, fistR, Vector3.zero);
            if (toolIs == Held.None) return;
            var turn = toolIs == Held.Lantern ? Quaternion.Inverse(eye.rotation) * Quaternion.Euler(0, eye.eulerAngles.y, 0) : Quaternion.LookRotation(ar, Vector3.ProjectOnPlane(up - Vector3.forward * 0.4f, ar)) * Quaternion.Euler(0, 0, toolIs == Held.Axe ? 180 : 0);
            if (flask != null && tips < 0) turn *= Quaternion.Euler(-90, 0, 0);
            else if (flask != null) { turn *= Quaternion.Euler(0, 0, 105 * Ease(0.1f, 0.6f, tips)); r += turn * new Vector3(0, 0.045f, 0.03f); }
            tool.SetLocalPositionAndRotation(r, turn);
        }

        /// Axe, pick, hammer, spade and saw: both fists on the shaft, the end of it where the blow goes.
        void Tools(float c, Vector3 mark, Vector3 up, ref Vector3 l, ref Vector3 r, ref Vector3 al, ref Vector3 ar)
        {
            float length = kind == Labour.Hammer ? 0.255f : kind == Labour.Dig ? 0.72f : kind == Labour.Saw ? 0.35f : 0.4f;
            if (kind == Labour.Saw) { r = mark + new Vector3(0.02f, 0.02f, -0.3f + 0.15f * Mathf.Cos(c * Mathf.PI * 2)); ar = (mark - r).normalized; l = mark + new Vector3(-0.2f, 0, -0.05f); al = Vector3.right; return; }
            if (mark.magnitude > 0.62f + length) mark = mark.normalized * (0.62f + length);
            Vector3 way = (mark - new Vector3(0.1f, -0.34f, 0.12f)).normalized, hit = mark - way * length;
            if (kind == Labour.Dig)
            {
                float down = Ease(0.06f, 0.24f, c) * (1 - Ease(0.42f, 0.56f, c)), cast = Ease(0.5f, 0.72f, c) * (1 - Ease(0.82f, 1, c));
                r = hit + way * Mathf.Lerp(-0.2f, 0.07f, down);
                ar = Vector3.Slerp(way, (way + up * 0.4f).normalized, Ease(0.28f, 0.42f, c) * down);
                r = Vector3.Lerp(r, new Vector3(-0.02f, -0.3f, 0.5f), cast); ar = Vector3.Slerp(ar, new Vector3(-0.8f, 0.12f, 0.55f).normalized, cast);
                l = r - ar * 0.36f; al = ar;
                return;
            }
            float raised = Ease(0.08f, 0.52f, c) * (1 - Ease(0.61f, 0.74f, c));
            r = Vector3.LerpUnclamped(hit + up * (kind == Labour.Hammer ? 0.05f : 0.1f), kind == Labour.Hammer ? new Vector3(0.3f, 0.02f, 0.42f) : new Vector3(0.16f, 0.06f, 0.42f), raised);
            ar = Vector3.Slerp(way, new Vector3(kind == Labour.Hammer ? 0.1f : 0.2f, 0.86f, -0.45f).normalized, raised);
            if (kind == Labour.Hammer) { l = mark + new Vector3(-0.1f, 0, -0.03f); al = Vector3.right; }
            else { l = r - ar * Mathf.Lerp(0.27f, 0.2f, raised); al = ar; }
        }

        static Vector3 Shoulder(float side) => new Vector3(side * 0.2f, -0.27f, -0.04f);

        /// No arm is longer than it is.
        static Vector3 Within(Vector3 at, float side)
        {
            Vector3 from = Shoulder(side), way = at - from;
            float far = way.magnitude;
            return far > Reach ? from + way * (Reach / far) : at;
        }

        /// An open hand with its inner side on a surface. face: into the surface.
        void Palm(Transform hand, bool left, Vector3 at, Vector3 face, Vector3 up)
        {
            at = Within(at, left ? -1 : 1);
            hand.SetLocalPositionAndRotation(at, Quaternion.LookRotation(face, up + new Vector3(left ? 0.22f : -0.22f, 0, 0)));
        }

        void Fist(Transform hand, bool left, Vector3 at, Vector3 along)
        {
            Vector3 arm = (at - Shoulder(left ? -1 : 1) - new Vector3(left ? -0.12f : 0.12f, -0.1f, 0)).normalized;
            if (Mathf.Abs(Vector3.Dot(arm, along.normalized)) > 0.96f) arm = Vector3.up;
            hand.SetLocalPositionAndRotation(at, Quaternion.LookRotation(along, arm));
        }

        /// The forearm from the wrist to where the elbow is.
        void Arm(Transform arm, bool left, Transform hand, Vector3 low)
        {
            float side = left ? -1 : 1;
            Vector3 wrist = Flat ? hand.localPosition + low + hand.localRotation * new Vector3(0, -0.052f, -0.024f) : hand.localPosition + hand.localRotation * new Vector3(SwordShape.Wrist.x * -side * -1, SwordShape.Wrist.y, SwordShape.Wrist.z);
            FigureMotion.Limb(Shoulder(side), wrist, Upper, Fore, new Vector3(side * 0.75f, -1, -0.1f), -1, out _, out _, out var elbow, out _);
            Vector3 way = elbow - wrist;
            if (way.sqrMagnitude < 0.001f) way = new Vector3(side * 0.2f, -0.5f, -0.5f);
            arm.SetLocalPositionAndRotation(wrist, Quaternion.LookRotation(way, hand.localRotation * (Flat ? new Vector3(0, 0.3f, -1) : new Vector3(-side, 0.3f, 0))));
        }
    }
}
