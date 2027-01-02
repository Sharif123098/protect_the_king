using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The bed under the awning on the village square, in which Elin lies: asleep with fever, drinking, or sitting up and waving.
    /// Looks along z towards the road; her head is on the left of somebody who stands before it. The king kneels in front, her mother behind.
    public sealed class Sickbed : MonoBehaviour
    {
        public enum State { Sick, Drinks, Well }
        const float Away = 75, High = 0.585f, Before = 0.13f, Feet = 0.42f; // metres; how she lies on the mattress
        static readonly Vector3 kneel = new Vector3(-0.62f, 0, 0.92f);
        /// Where the others stand, for the builder.
        public static readonly Vector3 MotherSide = new Vector3(-0.55f, 0, -0.9f), HealerSide = new Vector3(1.55f, 0, 0.15f), ElderSide = new Vector3(2.35f, 0, 1.35f);

        [SerializeField, HideInInspector] Transform content, girl;
        [SerializeField, HideInInspector] SkinnedMeshRenderer skin;
        [SerializeField, HideInInspector] Mesh ill, well;
        [SerializeField, HideInInspector] Light lamp;

        public static Sickbed Instance { get; private set; }
        public State Now { get; private set; }
        /// Where the king kneels, on the ground beside the pillow.
        public Vector3 Kneel => transform.TransformPoint(kneel);
        /// Her head.
        public Vector3 Head => bones != null && bones.Length > Bone.Head ? bones[Bone.Head].TransformPoint(0, 0.1f, 0.05f) : transform.TransformPoint(-0.75f, High + 0.12f, Before);

        /// Her lips, and the back of her head.
        internal Vector3 Lips => Face(0.046f, 0.095f);
        internal Vector3 Nape => Face(0.06f, -0.09f);
        Vector3 Face(float up, float out_) => bones != null && bones.Length > Bone.Head ? bones[Bone.Head].TransformPoint(0, up, out_) : Head;

        float speaksUntil, mouth;
        internal void Speaks(float seconds) => speaksUntil = Time.time + seconds;

        /// She drinks, and later she speaks.
        void Mouth(float now)
        {
            int form = skin.sharedMesh.GetBlendShapeIndex("Mouth");
            if (form < 0) return;
            float opens = Now == State.Drinks && now > shownAt + 0.4f && now < shownAt + 2.8f ? 0.45f + 0.15f * Mathf.Sin(now * 6) : now < speaksUntil ? Mathf.Abs(Mathf.Sin(now * 12.5f)) * (0.3f + 0.6f * Mathf.PerlinNoise(now * 3, 4)) : 0;
            mouth = Mathf.Lerp(mouth, opens, 0.5f);
            skin.SetBlendShapeWeight(form, mouth * 100);
        }

        Transform[] bones;
        float lift, sit, wave, waveAt, lookAt, lookYaw, yaw, clock, bright;
        float shownAt;

        void Awake()
        {
            Instance = this;
            bones = skin != null ? skin.bones : null;
            bright = lamp != null ? lamp.intensity : 0;
            Now = State.Sick;
            if (Campaign.Now.Fever ? Game.Homeward : Campaign.Knows("fever")) { Show(State.Well); lift = sit = 1; waveAt = Time.time + 2; }
            else if (bones != null) Pose();
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        public void Show(State state)
        {
            Now = state;
            shownAt = Time.time;
            if (state == State.Well) waveAt = Time.time + 5.5f;
            if (skin != null) skin.sharedMesh = state == State.Well ? well : ill;
        }

        void LateUpdate()
        {
            var eye = Ambushes.Eye;
            float far = eye == null ? 0 : (eye.position - transform.position).sqrMagnitude;
            bool near = far < Away * Away;
            if (content.gameObject.activeSelf != near) content.gameObject.SetActive(near);
            if (!near || bones == null) return;
            float dt = Time.deltaTime, now = Time.time;
            clock += dt;
            lamp.intensity = bright * (0.93f + 0.14f * Mathf.PerlinNoise(clock * 2.3f, 0.5f));
            if (far > 900 && (Time.frameCount & 1) == 0 || !skin.isVisible) return;
            Live(dt, now);
        }

        void Live(float dt, float now)
        {
            lift = Mathf.MoveTowards(lift, Now == State.Sick ? 0 : 1, dt * 0.8f);
            sit = Mathf.MoveTowards(sit, Now == State.Well ? 1 : 0, dt * 0.42f);
            if (Now == State.Well && sit >= 1)
            {
                if (now > waveAt) { wave = 2.6f; waveAt = now + Random.Range(7f, 19f); }
                if (now > lookAt) { lookAt = now + Random.Range(1.2f, 4f); lookYaw = Random.Range(-60f, 60f); }
            }
            else if (Now == State.Well) lookYaw = 50 * Mathf.Sin((now - shownAt) * 1.6f); // looks around: where is she?
            else lookYaw = -14;
            if (wave > 0) { wave -= dt; lookYaw = -62; }
            yaw = Mathf.Lerp(yaw, lookYaw, 1 - Mathf.Exp(-3.5f * dt));
            Pose();
            Mouth(now);
        }

        /// One step without the game running, for pictures.
        internal void Rehearse(State state, float seconds, bool waves)
        {
            bones = skin.bones;
            Now = state;
            skin.sharedMesh = state == State.Well ? well : ill;
            lift = state == State.Sick ? 0 : 1; sit = state == State.Well ? 1 : 0; wave = waves ? 1.3f : 0; yaw = waves ? -50 : state == State.Well ? -25 : -14; clock = seconds;
            Pose();
        }

        /// Bends her at the hips, moves arms and head. Everything as seen from a body that stands upright.
        void Pose()
        {
            float up = Mathf.SmoothStep(0, 1, sit), head = Mathf.SmoothStep(0, 1, lift), breath = Now == State.Well ? Mathf.Sin(clock * 1.7f) : Mathf.Sin(clock * 0.95f), k = Mathf.SmoothStep(0, 1, Mathf.Min(wave, 2.6f - wave) * 3);
            var waist = Quaternion.Euler(Mathf.Lerp(3 + 9 * head, 44, up), 0, 0);
            var chest = Quaternion.Euler(Mathf.Lerp(4 + 9 * head, 27, up) - breath * Mathf.Lerp(1.6f, 0.8f, up), yaw * 0.25f * up, 2 * up * Mathf.Sin(clock * 0.6f));
            bones[Bone.Waist].localRotation = waist;
            bones[Bone.Chest].localRotation = chest;
            bones[Bone.Neck].localRotation = Quaternion.Euler(Mathf.Lerp(9 + 11 * head, 4, up), yaw * 0.35f, 0);
            bones[Bone.Head].localRotation = Quaternion.Euler(Mathf.Lerp(6 + 6 * head, 6 + 5 * Mathf.Sin(clock * 0.7f), up), yaw * 0.4f, 5 * up * Mathf.Sin(clock * 0.43f));
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 hand = Vector3.Lerp(new Vector3(side * 0.075f + 0.02f, -0.25f, 0.235f + 0.006f * breath), new Vector3(side * 0.12f, -0.27f, 0.3f), up), elbow = new Vector3(side, -0.3f, -0.25f), aim = new Vector3(-side * 0.7f, 0.7f, 0.2f);
                if (side < 0 && k > 0) // the arm on the side of the road
                {
                    hand = Vector3.Lerp(hand, new Vector3(-0.4f - 0.12f * Mathf.Sin(clock * 8.5f), 0.64f, 0.04f), k);
                    aim = Vector3.Lerp(aim, new Vector3(-0.5f * Mathf.Sin(clock * 8.5f), 1, 0.2f), k);
                }
                Reach(side, hand, elbow, aim);
            }
        }

        void Reach(int side, Vector3 hand, Vector3 elbow, Vector3 aim)
        {
            int bone = side < 0 ? Bone.ArmL : Bone.ArmR;
            Vector3 shoulder = new Vector3(side * 0.172f, 0.2f, 0);
            FigureMotion.Limb(shoulder, hand, Bone.Upper, Bone.Fore + Bone.Grip, elbow, -1, out var upper, out var lower, out var middle, out var end);
            bones[bone].SetLocalPositionAndRotation(shoulder, upper);
            bones[bone + 1].localRotation = Quaternion.Inverse(upper) * lower;
            bones[bone + 2].localRotation = Quaternion.Inverse(lower) * Quaternion.LookRotation(aim, middle - end);
        }

        // ---------------------------------------------------------------- Building

        /// Makes awning, bed and girl as a child of this object.
        public void Build(Material[] palette)
        {
            for (int i = transform.childCount - 1; i >= 0; i--) DestroyImmediate(transform.GetChild(i).gameObject);
            content = new GameObject("Bed").transform;
            content.SetParent(transform, false);
            Part("Sickbed", palette[0], () => Furniture(true));
            Part("Sickbed Flames", palette[1], Flames);

            var child = new GameObject("Elin");
            child.transform.SetParent(content, false);
            child.transform.localPosition = new Vector3(Feet, High, Before);
            child.transform.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
            // Two bodies with the same bones: the ill one and the healthy one. The Figure itself is not needed any more.
            var other = new GameObject("Other");
            var healthy = other.AddComponent<Figure>();
            healthy.Setup(Role.Patient, Duty.Shield, 1);
            healthy.Build(palette);
            well = other.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            DestroyImmediate(other);
            var body = child.AddComponent<Figure>();
            body.Setup(Role.Patient, Duty.Shield, 0);
            body.Build(palette);
            skin = child.GetComponentInChildren<SkinnedMeshRenderer>();
            ill = skin.sharedMesh;
            skin.localBounds = new Bounds(new Vector3(0, 0.95f, 0.4f), new Vector3(1.6f, 2.2f, 2));
            girl = child.transform;
            DestroyImmediate(body);

            lamp = new GameObject("Lantern Light").AddComponent<Light>();
            lamp.transform.SetParent(content, false);
            lamp.transform.localPosition = new Vector3(-0.35f, 1.75f, 0.75f);
            lamp.type = LightType.Point;
            lamp.color = new Color(1, 0.72f, 0.42f);
            lamp.range = 7.5f;
            lamp.intensity = 4;
            lamp.shadows = LightShadows.None;

            // Nobody walks through the bed.
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = new Vector3(0, 0.3f, 0);
            box.size = new Vector3(1.9f, 0.6f, 0.9f);
            var obstacle = gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = new Vector3(0, 0.4f, 0);
            obstacle.size = new Vector3(1.6f, 0.8f, 0.5f);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            bones = skin.bones;
            Pose();
        }

        void Part(string name, Material material, System.Func<Mesh> draw)
        {
            if (!Figure.Meshes.TryGetValue(name, out var mesh) || mesh == null) { mesh = draw(); mesh.name = name; Figure.Meshes[name] = mesh; }
            var part = new GameObject(name);
            part.transform.SetParent(content, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var surface = part.AddComponent<MeshRenderer>();
            surface.sharedMaterial = material;
            surface.shadowCastingMode = ShadowCastingMode.Off;
            surface.receiveShadows = false;
            surface.lightProbeUsage = LightProbeUsage.Off;
            surface.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static readonly Vector3[] lanterns = { new Vector3(-1.55f, 1.62f, 1.28f), new Vector3(1.55f, 1.55f, 1.28f) };

        static Mesh Furniture(bool fine)
        {
            var s = new Shape(fine);
            // Bed: four posts, boards, straw mattress, sheet and pillow.
            s.Group = 1;
            foreach (float x in new[] { -0.95f, 0.95f })
            {
                foreach (float z in new[] { -0.44f, 0.44f }) { s.Box(V(x, x < 0 ? 0.44f : 0.34f, z), V(0.075f, x < 0 ? 0.88f : 0.68f, 0.075f), Ink.Wood); s.Ball(V(x, x < 0 ? 0.9f : 0.7f, z), V(0.05f, 0.045f, 0.05f), Ink.Wood, -90, 7, 4, 0.05f); }
                s.Box(V(x, x < 0 ? 0.62f : 0.5f, 0), V(0.035f, x < 0 ? 0.4f : 0.2f, 0.86f), Ink.Wood, null, 0.05f);
            }
            foreach (float z in new[] { -0.445f, 0.445f }) s.Box(V(0, 0.33f, z), V(1.9f, 0.13f, 0.035f), Ink.Wood);
            s.Box(V(0, 0.42f, 0), V(1.84f, 0.17f, 0.86f), Ink.Straw, null, 0, 0.99f);
            s.Box(V(0, 0.488f, 0), V(1.83f, 0.045f, 0.88f), Ink.Fur, null, 0.1f, 0.98f);
            s.Ball(V(-0.72f, 0.535f, 0.07f), V(0.17f, 0.065f, 0.33f), Ink.White, -90, 12, 5, 0.05f);
            s.Ball(V(-0.8f, 0.6f, 0.07f), V(0.1f, 0.07f, 0.28f), Ink.White, -90, 10, 5, 0.05f, Quaternion.Euler(0, 0, 24));
            // A stool with a bowl and a cloth, a small box with jars.
            s.Group = 2;
            s.Rod(V(-1.35f, 0.4f, 0.32f), V(-1.35f, 0.44f, 0.32f), 0.17f, 0.17f, Ink.Wood, 12, 0.05f);
            for (int i = 0; i < 3; i++) { float a = i * 2.1f; s.Rod(V(-1.35f + Mathf.Sin(a) * 0.16f, 0, 0.32f + Mathf.Cos(a) * 0.16f), V(-1.35f + Mathf.Sin(a) * 0.09f, 0.41f, 0.32f + Mathf.Cos(a) * 0.09f), 0.02f, 0.02f, Ink.Wood, 5); }
            s.At(V(-1.35f, 0, 0.32f));
            s.Loft(10, Ink.Rust, new[] { new Ring(0.44f, 0.045f), new Ring(0.475f, 0.08f), new Ring(0.515f, 0.095f) }, true);
            s.Rod(V(0, 0.49f, 0), V(0, 0.492f, 0), 0.084f, 0.084f, Ink.Blue, 10);
            s.Box(V(0.09f, 0.51f, 0.05f), V(0.09f, 0.02f, 0.12f), Ink.White, Quaternion.Euler(0, 20, -14));
            s.AtFeet();
            s.Group = 3;
            s.Box(V(1.32f, 0.2f, -0.55f), V(0.55f, 0.4f, 0.36f), Ink.Leather, Quaternion.Euler(0, -8, 0));
            s.Box(V(1.32f, 0.41f, -0.55f), V(0.58f, 0.03f, 0.39f), Ink.Wood, Quaternion.Euler(0, -8, 0), 0.05f);
            for (int i = 0; i < 4; i++) { s.At(V(1.14f + i * 0.12f, 0.425f, -0.58f + i % 2 * 0.09f)); float h = 0.09f + i % 3 * 0.03f; s.Loft(8, i % 2 == 0 ? Ink.Rust : Ink.Moss, new[] { new Ring(0, 0.035f), new Ring(h * 0.5f, 0.045f), new Ring(h, 0.025f), new Ring(h + 0.012f, 0.03f), new Ring(h + 0.015f, 0.002f) }); }
            s.AtFeet();
            // The awning: four crooked poles and a striped cloth that sags between them.
            s.Group = 4;
            foreach (int side in new[] { -1, 1 })
            {
                s.Rod(V(side * 1.62f, -0.45f, 1.3f), V(side * 1.58f, 2.42f, 1.25f), 0.04f, 0.033f, Ink.Wood, 7);
                s.Rod(V(side * 1.6f, -0.45f, -1.62f), V(side * 1.62f, 1.98f, -1.6f), 0.04f, 0.033f, Ink.Wood, 7);
                s.Rod(V(side * 1.58f, 2.38f, 1.27f), V(side * 1.62f, 1.94f, -1.62f), 0.024f, 0.024f, Ink.Wood, 6);
                s.Rod(V(side * 1.6f, 1.9f, 1.26f), V(side * 1.55f, 1.86f, 1.28f), 0.01f, 0.01f, Ink.Iron, 4);
                s.Rod(V(side * 1.6f, 2.0f, 1.26f), V(side * 2.15f, 0, 1.95f), 0.008f, 0.008f, Ink.Rope, 4);
            }
            s.Rod(V(-1.68f, 2.39f, 1.27f), V(1.68f, 2.39f, 1.27f), 0.022f, 0.022f, Ink.Wood, 6);
            s.Rod(V(-1.68f, 1.95f, -1.62f), V(1.68f, 1.95f, -1.62f), 0.022f, 0.022f, Ink.Wood, 6);
            s.At(V(0, 2.42f, 1.42f), Quaternion.Euler(81.5f, 0, 0));
            s.Cloth(Vector3.zero, 3.5f, 3.2f, 24, 12, (u, v) => new Vector2(0, -0.13f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI) - 0.02f * Mathf.Sin(u * 19)), (u, v) => ((int)(u * 9.99f) % 2 == 0 ? Ink.Fur : Ink.DeepRed, 0.05f - 0.12f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI)));
            s.AtFeet();
            // The front edge hangs down in points.
            for (int i = 0; i < 10; i++) { float x = -1.575f + i * 0.35f; Vector3 a = V(x - 0.175f, 2.42f, 1.43f), b = V(x + 0.175f, 2.42f, 1.43f), c = V(x, 2.24f, 1.45f); var ink = i % 2 == 0 ? Ink.Fur : Ink.DeepRed; s.Facet(Vector3.forward, ink, 0, a, b, c); s.Facet(Vector3.back, ink, -0.15f, a - Vector3.forward * 0.004f, b - Vector3.forward * 0.004f, c - Vector3.forward * 0.004f); }
            // A cloth against the wind at the head end.
            s.At(V(-1.62f, 1.95f, -0.9f), Quaternion.Euler(0, 90, 0));
            s.Cloth(Vector3.zero, 1.35f, 1.75f, 9, 8, (u, v) => new Vector2(0, 0.035f * Mathf.Sin(u * 15) * v), (u, v) => (Ink.Sack, 0.06f * Mathf.Sin(u * 15) - 0.08f * v));
            // Lanterns.
            s.Group = 5;
            foreach (var at in lanterns)
            {
                s.At(at);
                s.Loft(6, Ink.Iron, new[] { new Ring(0.2f, 0.07f), new Ring(0.25f, 0.02f), new Ring(0.255f, 0.003f) });
                s.Loft(6, Ink.Iron, new[] { new Ring(0, 0.065f), new Ring(0.02f, 0.065f), new Ring(0.03f, 0.05f) });
                for (int i = 0; i < 4; i++) { float a = (i + 0.5f) * Mathf.PI / 2; s.Rod(V(Mathf.Sin(a) * 0.052f, 0.02f, Mathf.Cos(a) * 0.052f), V(Mathf.Sin(a) * 0.052f, 0.205f, Mathf.Cos(a) * 0.052f), 0.005f, 0.005f, Ink.Iron, 4); }
                s.Rod(V(0, 0.25f, 0), V(0, 0.31f, 0), 0.006f, 0.006f, Ink.Iron, 4);
            }
            return s.Finish("Sickbed", null);
        }

        static Mesh Flames()
        {
            var one = FigureBody.Glow("a", false, true, lanterns[0] + Vector3.up * 0.03f);
            var two = FigureBody.Glow("b", false, true, lanterns[1] + Vector3.up * 0.03f);
            var mesh = new Mesh();
            mesh.CombineMeshes(new[] { new CombineInstance { mesh = one }, new CombineInstance { mesh = two } }, true, false);
            DestroyImmediate(one);
            DestroyImmediate(two);
            return mesh;
        }
    }
}
