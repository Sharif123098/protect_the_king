using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// Something the commander carries or works with, before his eye, with his own hands on it. His sword is put away meanwhile, and comes back at once when there is danger.
    [DefaultExecutionOrder(90)] // after the sword arm, whose sway it follows
    sealed partial class Burden : MonoBehaviour
    {
        struct Grip { public Vector3 at, along, back; public bool on; }

        public static Burden Now { get; private set; }

        Cargo what;
        Transform thing, right, left, armR, armL, other;
        MeshRenderer[] parts;
        Grip gripR, gripL;
        Vector3 at, lifted, struck; // where it is held: at rest, raised for a blow, and at the end of it
        Quaternion way, liftedWay, struckWay;
        Vector3 place;
        Quaternion turn = Quaternion.identity;
        float blow = 9, shown;
        bool hidden;
        static Material surface;

        /// 0 to 1: how far the tool is raised. A gauge that fills lifts it.
        public float Lift { get; set; }
        /// Leans to the left (below 0) or to the right, for the arm wrestling.
        public float Lean { get; set; }
        /// The end of the rod, the wick of the candle.
        public Vector3 Tip => thing != null ? thing.TransformPoint(0, 0, what == Cargo.Rod ? 1.6f : 0.225f) : transform.position;
        public Transform Hand => right;

        /// Brings the tool down, or pulls.
        public void Strike() => blow = 0;

        public static Burden Take(Cargo what)
        {
            if (Now != null) { Now.gameObject.SetActive(false); Destroy(Now.gameObject); Now = null; }
            var eye = Ambushes.Eye;
            if (what == Cargo.None || eye == null) { if (Sword.Instance != null) Sword.Instance.Drawn = true; return null; }
            if (Arsenal.Instance != null && Arsenal.Instance.Weapon != Weapon.Sword) Arsenal.Instance.Take(Weapon.Sword);
            var go = new GameObject("Burden");
            go.transform.SetParent(eye, false);
            Now = go.AddComponent<Burden>();
            Now.Hold(what, eye);
            Sounds.Play(Noise.Rustle, 0.5f);
            return Now;
        }

        void OnDestroy() { if (Now == this) Now = null; }

        void Hold(Cargo load, Transform eye)
        {
            what = load;
            var arsenal = eye.Find("Arsenal");
            Mesh glove = null, gloveLeft = null, arm = null;
            Material skin = null;
            if (arsenal != null)
                foreach (var part in arsenal.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (part.name == "Right Hand") glove = part.sharedMesh; else if (part.name == "Left Hand") gloveLeft = part.sharedMesh; else if (part.name == "Right Arm") arm = part.sharedMesh;
                    skin = part.GetComponent<MeshRenderer>().sharedMaterial;
                }
            if (surface == null && skin != null) { surface = new Material(skin) { name = "Burden" }; surface.SetFloat("_Trace", 0.1f); } // a load is dull cloth and wood: it needs a little more light than steel
            thing = Part("Thing", LoadShape.Of(load), surface);
            Pose();
            if (gripR.on) { right = Part("Right Hand", glove, skin); armR = Part("Right Arm", arm, skin); Put(right, gripR); }
            if (gripL.on) { left = Part("Left Hand", gloveLeft, skin); armL = Part("Left Arm", arm, skin); Put(left, gripL); }
            if (load == Cargo.Taper) Flame();
            parts = GetComponentsInChildren<MeshRenderer>(true);
            place = at + new Vector3(0, -0.6f, -0.1f);
            turn = way;
            Settle(0);
        }

        Transform Part(string name, Mesh mesh, Material material)
        {
            var part = new GameObject(name).transform;
            part.SetParent(name == "Thing" || name.EndsWith("Arm") || name == "Other" ? transform : thing, false);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = part.gameObject.AddComponent<MeshRenderer>();
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            skin.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return part;
        }

        static void Put(Transform hand, in Grip grip) => hand.SetLocalPositionAndRotation(grip.at, Quaternion.LookRotation(grip.along, grip.back));
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Grip On(Vector3 at, Vector3 along, Vector3 knuckles) => new Grip { at = at, along = along, back = knuckles, on = true };

        /// How each thing is held. Fists: where on the thing, along what they grip, and where the knuckles look.
        void Pose()
        {
            Vector3 up = Vector3.up, ahead = Vector3.forward, side = Vector3.right;
            switch (what)
            {
                case Cargo.Sack: // in both arms before the chest, the neck in the right fist
                    at = V(-0.02f, -0.315f, 0.64f); way = Quaternion.Euler(-14, -10, 9);
                    gripR = On(V(0.028f, 0.196f, -0.012f), V(0.25f, 1, 0.1f), V(-0.2f, 0, 1)); gripL = On(V(-0.196f, 0.004f, -0.085f), V(0.35f, 0.9f, 0.3f), V(0.6f, -0.1f, 1));
                    break;
                case Cargo.Bucket:
                    at = V(0.05f, -0.33f, 0.6f); way = Quaternion.Euler(0, -12, 0);
                    gripR = On(V(0.01f, 0.16f, 0), side, V(0, 0.3f, 1)); gripL = On(V(-0.158f, -0.02f, -0.03f), V(0.1f, 0.2f, 1), V(0.3f, -1, 0));
                    break;
                case Cargo.Stones: case Cargo.Ore: case Cargo.Fish: case Cargo.Logs:
                    at = V(0, -0.31f, 0.58f); way = Quaternion.Euler(-12, 0, 0);
                    gripR = On(V(0.222f, -0.06f, -0.03f), V(-0.1f, 0.1f, 1), V(-0.3f, -1, 0)); gripL = On(V(-0.222f, -0.06f, -0.03f), V(0.1f, 0.1f, 1), V(0.3f, -1, 0));
                    break;
                case Cargo.Axe: case Cargo.Pick: case Cargo.Spade:
                    at = V(0.2f, -0.3f, 0.52f); way = Quaternion.LookRotation(V(-0.45f, 0.75f, 0.55f), V(-0.4f, -0.5f, 0.7f));
                    lifted = V(0.2f, -0.02f, 0.44f); liftedWay = Quaternion.LookRotation(V(0.08f, 0.9f, -0.2f), V(-0.15f, 0.2f, 0.95f));
                    struck = V(0.05f, -0.3f, 0.62f); struckWay = Quaternion.LookRotation(V(-0.05f, -0.28f, 0.95f), V(-0.05f, -0.95f, -0.28f));
                    if (what == Cargo.Spade) { at = V(0.16f, -0.3f, 0.56f); way = Quaternion.LookRotation(V(-0.35f, -0.35f, 0.85f), V(0, 1, 0.4f)); lifted = V(0.16f, -0.16f, 0.46f); liftedWay = Quaternion.LookRotation(V(-0.25f, -0.2f, 0.95f), up); struck = V(0.1f, -0.36f, 0.66f); struckWay = Quaternion.LookRotation(V(-0.15f, -0.75f, 0.65f), V(0, 0.6f, 0.8f)); }
                    gripR = On(V(0, 0, 0.02f), ahead, V(-0.2f, 1, 0)); gripL = On(V(0, 0, -0.24f), ahead, V(0.3f, 1, 0));
                    break;
                case Cargo.Hammer:
                    at = V(0.27f, -0.27f, 0.52f); way = Quaternion.LookRotation(V(-0.15f, 0.75f, 0.6f), V(-0.3f, -0.55f, 0.7f));
                    lifted = V(0.29f, -0.06f, 0.42f); liftedWay = Quaternion.LookRotation(V(0.05f, 0.95f, -0.25f), V(-0.1f, 0.2f, 0.95f));
                    struck = V(0.13f, -0.29f, 0.66f); struckWay = Quaternion.LookRotation(V(-0.1f, -0.1f, 1), V(0, -1, -0.1f));
                    gripR = On(Vector3.zero, ahead, up);
                    break;
                case Cargo.Tongs:
                    at = V(0.2f, -0.25f, 0.45f); way = Quaternion.LookRotation(V(-0.22f, -0.12f, 1), up);
                    gripR = On(Vector3.zero, ahead, V(-0.5f, 1, 0));
                    break;
                case Cargo.Rod:
                    at = V(0.17f, -0.25f, 0.5f); way = Quaternion.LookRotation(V(-0.1f, 0.42f, 0.9f), up);
                    lifted = V(0.17f, -0.2f, 0.46f); liftedWay = Quaternion.LookRotation(V(-0.06f, 0.95f, 0.5f), up);
                    struck = V(0.17f, -0.16f, 0.42f); struckWay = Quaternion.LookRotation(V(-0.05f, 1, 0.1f), Vector3.back);
                    gripR = On(Vector3.zero, ahead, V(-0.3f, 1, 0)); gripL = On(V(0, 0, -0.2f), ahead, V(0.4f, 1, 0));
                    break;
                case Cargo.Taper:
                    at = V(0.16f, -0.2f, 0.5f); way = Quaternion.LookRotation(V(-0.08f, 1, 0.12f), V(-0.4f, 0, 1));
                    gripR = On(V(0, 0, -0.035f), ahead, up);
                    break;
                case Cargo.Rope:
                    at = V(0.03f, -0.12f, 0.5f); way = Quaternion.LookRotation(V(0.02f, 1, 0.06f), Vector3.back);
                    lifted = V(0.03f, 0.03f, 0.5f); liftedWay = way; struck = V(0.03f, -0.42f, 0.46f); struckWay = way;
                    gripR = On(V(0, 0, 0.05f), ahead, V(0, -1, 0)); gripL = On(V(0, 0, -0.09f), ahead, V(0, -1, 0));
                    break;
                case Cargo.Fist:
                    at = V(0.03f, -0.17f, 0.52f); way = Quaternion.identity;
                    gripR = On(Vector3.zero, V(-0.35f, 0.9f, 0.1f), V(-0.5f, 0, 0.9f));
                    break;
                case Cargo.Bandage: case Cargo.Letter: case Cargo.Bread:
                    at = V(0.1f, -0.22f, 0.5f); way = Quaternion.Euler(-24, -14, 0);
                    lifted = V(0.02f, -0.17f, 0.56f); liftedWay = Quaternion.Euler(-24, 24, -14); struck = at; struckWay = way;
                    gripR = what == Cargo.Bandage ? On(V(0.01f, -0.055f, 0), up, V(-0.4f, 0, 1)) : On(V(0.055f, -0.012f, -0.02f), V(-0.2f, 0, 1), V(-1, 0.2f, 0));
                    if (what == Cargo.Bandage) gripL = On(V(-0.17f, -0.02f, 0.02f), V(0.2f, 1, 0), V(0.8f, 0, 0.6f));
                    break;
            }
        }

        void Flame()
        {
            var flame = new GameObject("Flame");
            flame.transform.SetParent(thing, false);
            flame.transform.localPosition = new Vector3(0, 0, 0.212f);
            flame.transform.localRotation = Quaternion.Euler(90, 0, 0); // it burns along the candle
            flame.transform.localScale = Vector3.one * 0.55f;
            flame.AddComponent<MeshFilter>().sharedMesh = LoadShape.Flame;
            flame.AddComponent<MeshRenderer>().sharedMaterial = TownThings.Glow;
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.localPosition = new Vector3(0.1f, 0.1f, 0.75f);
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = new Color(1, 0.72f, 0.42f);
            light.range = 6;
            light.intensity = 2.2f;
            fire = flame;
            glow = light;
        }

        GameObject fire;
        Light glow;
        /// The candle in his hand burns.
        public bool Burns { get => fire != null && fire.activeSelf; set { if (fire == null || fire.activeSelf == value) return; fire.SetActive(value); glow.enabled = value; } }

        /// Somebody else's fist against his own, the arm goes to the shoulder.
        public void Against(Vector3 shoulder)
        {
            if (other == null) { other = Part("Other", LoadShape.Sleeve, surface); parts = GetComponentsInChildren<MeshRenderer>(true); }
            Vector3 from = transform.InverseTransformPoint(thing.TransformPoint(-0.02f, 0.012f, 0.045f)), to = transform.InverseTransformPoint(shoulder) - from;
            other.SetLocalPositionAndRotation(from, Quaternion.LookRotation(to));
            other.localScale = new Vector3(1, 1, Mathf.Max(0.45f, to.magnitude));
        }

        void LateUpdate()
        {
            bool danger = Guard.Alarmed || CastleLife.Raided || Story.Plays || Cart.Instance != null && Cart.Instance.Seated;
            if (danger != hidden)
            {
                hidden = danger;
                if (danger && Sword.Instance != null && !Story.Plays) Sword.Instance.Drawn = true;
            }
            if (!danger && Sword.Instance != null && Sword.Instance.Drawn) Sword.Instance.Drawn = false;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            shown = Mathf.MoveTowards(shown, hidden ? 0 : 1, dt * 3.4f);
            bool seen = shown > 0;
            if (parts.Length > 0 && parts[0].enabled != seen) foreach (var part in parts) if (part != null) part.enabled = seen;
            if (!Handing(dt) || enabled) if (seen) Settle(dt);
        }

        void Settle(float dt)
        {
            Vector3 to = at;
            var look = way;
            float raised = Mathf.SmoothStep(0, 1, Lift);
            if (liftedWay.w != 0 || liftedWay.x != 0 || liftedWay.y != 0 || liftedWay.z != 0)
            {
                to = Vector3.Lerp(at, lifted, raised);
                look = Quaternion.Slerp(way, liftedWay, raised);
                blow += dt;
                if (blow < 0.7f)
                {
                    float down = blow < 0.11f ? Mathf.Pow(blow / 0.11f, 2) : 1 - Mathf.SmoothStep(0, 1, (blow - 0.2f) / 0.5f);
                    to = Vector3.Lerp(blow < 0.11f ? lifted : to, struck, down);
                    look = Quaternion.Slerp(blow < 0.11f ? liftedWay : look, struckWay, down);
                }
            }
            if (Lean != 0) { look = Quaternion.Euler(0, 0, -Lean * 62) * look; to += new Vector3(Lean * 0.17f, -Mathf.Abs(Lean) * 0.07f, 0); }
            to.y -= 0.62f * (1 - Mathf.SmoothStep(0, 1, shown));
            float k = dt <= 0 ? 0 : 1 - Mathf.Exp(-(blow < 0.2f ? 60 : 13) * dt);
            place = Vector3.Lerp(place, to, k);
            turn = Quaternion.Slerp(turn, look, k);
            Vector3 drift = Vector3.zero;
            var give = Quaternion.identity;
            if (Sword.Instance != null) Sword.Instance.Hang(0.9f, out drift, out give);
            thing.SetLocalPositionAndRotation(place + drift, give * turn);
            if (armR != null) Arm(armR, right, false, new Vector3(0.5f, -0.62f, 0.05f));
            if (armL != null) Arm(armL, left, true, new Vector3(-0.46f, -0.62f, 0.1f));
        }

        /// From the wrist to an elbow outside the picture.
        void Arm(Transform arm, Transform hand, bool mirrored, Vector3 elbow)
        {
            Vector3 offset = SwordShape.Wrist, back = new Vector3(-1, 0.3f, 0);
            if (mirrored) { offset.x = -offset.x; back.x = 1; }
            Vector3 wrist = transform.InverseTransformPoint(hand.TransformPoint(offset));
            arm.SetLocalPositionAndRotation(wrist, Quaternion.LookRotation(elbow - wrist, transform.InverseTransformDirection(hand.TransformDirection(back))));
        }
    }
}
