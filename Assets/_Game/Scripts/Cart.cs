using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The king's cart with its horse. It goes where the king's Walker takes him; the commander may sit down beside him with E.
    [DefaultExecutionOrder(50)] // after everybody has walked
    public sealed class Cart : MonoBehaviour
    {
        const float Reach = 2.7f, ArrowEvery = 1.5f, ShotEvery = 4;

        public static Cart Instance { get; private set; }

        [SerializeField] Transform body, shafts;
        [SerializeField] Transform[] wheels = new Transform[4]; // front left, front right, rear left, rear right
        [SerializeField] Horse horse;
        [SerializeField] Light lamp;
        [SerializeField] int lastStop; // the point of the path where the king gets out: the cart does not go into the castle

        readonly float[] ground = new float[4]; // front, rear, left, right: height over the king's feet
        King king;
        Figure kingFigure;
        Transform player, eye;
        PlayerMovement movement;
        CharacterController walks;
        Vector3 last;
        Quaternion lie = Quaternion.identity;
        float seatYaw, rolled, horseYaw, speed, nextProbe, nextCreak, nextArrow, nextShot, leftAt = -10, jolt, joltSpeed;
        int probe;
        bool ready;

        /// The king sits in it.
        public bool Carries { get; private set; }
        /// The commander sits in it.
        public bool Seated { get; private set; }
        /// He stands near enough to get in.
        public bool CanSit { get; private set; }
        public Vector3 Heading => transform.forward;
        public int LastStop => lastStop;

        /// A wheel is stuck between roots. The axemen push, and faster with the commander's help.
        public bool Stuck { get; private set; }
        public float Freed { get; private set; }
        /// The commander stands where he can push.
        public bool CanPush { get; private set; }

        public bool Stick()
        {
            if (Stuck || !Carries || speed < 1 || king.PathIndex > lastStop - 10) return false;
            Stuck = true;
            Freed = 0;
            jolt = 5;
            king.Hinder("The cart is stuck");
            horse.Scare(2);
            Sounds.Play(Noise.WoodHit, transform.position, 1.5f);
            Sounds.Play(Noise.HorseCall, horse.transform.position + Vector3.up * 2, 1);
            return true;
        }

        void Loosen(float dt)
        {
            bool helps = CanPush && Input.GetKey(KeyCode.E);
            if (!Guard.Alarmed) Freed += dt / 17;
            if (helps) Freed += dt / 4.5f;
            if (helps || Random.value < dt) joltSpeed += Random.Range(-28f, 28f) * (helps ? dt * 14 : 1);
            if (Freed < 1 && Carries) return;
            Stuck = CanPush = false;
            king.Hinder(null);
            Sounds.Play(Noise.CartRoll, transform.position, 1.5f);
            CommandScreen.Say("The cart is free again");
        }

        /// Builds cart, wheels and horse. The meshes join the figures' meshes, which the builder saves.
        public void Build(Material[] palette, int stop)
        {
            lastStop = stop;
            body = Part("Body", transform, CartBody.Body("Cart", true), palette[0]);
            shafts = Part("Shafts", body, CartBody.Shafts("Cart Shafts", true), palette[0]);
            shafts.localPosition = new Vector3(0, 0.98f, CartBody.Front + 0.35f);
            Mesh small = CartBody.Wheel("Cart Wheel Small", CartBody.FrontWheel, true), big = CartBody.Wheel("Cart Wheel Big", CartBody.RearWheel, true);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                wheels[i] = Part("Wheel", body, front ? small : big, palette[0]);
                wheels[i].localPosition = new Vector3((i % 2 * 2 - 1) * CartBody.Half, front ? CartBody.FrontWheel : CartBody.RearWheel, front ? CartBody.Front : CartBody.Rear);
            }
            var animal = new GameObject("King's Horse");
            animal.transform.SetParent(transform, false);
            animal.transform.localPosition = new Vector3(0, 0, CartBody.HorseAhead);
            horse = animal.AddComponent<Horse>();
            horse.Setup(2, false);
            horse.Build(palette[0]);
            // The others walk around it; the king's own way does not mind it.
            var room = animal.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            room.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            room.center = new Vector3(0, 0.9f, 0);
            room.size = new Vector3(0.8f, 1.8f, 2.5f);
            room.carving = false;
            lamp = new GameObject("Light").AddComponent<Light>();
            lamp.transform.SetParent(body, false);
            lamp.transform.localPosition = new Vector3(0, 2.25f, CartBody.Lamp.z + 0.5f);
            lamp.type = LightType.Point;
            lamp.shadows = LightShadows.None;
            lamp.color = new Color(1, 0.7f, 0.4f);
            lamp.range = 11;
            lamp.intensity = 4;
        }

        static Transform Part(string name, Transform parent, Mesh mesh, Material material)
        {
            Figure.Meshes[mesh.name] = mesh;
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var skin = part.AddComponent<MeshRenderer>();
            skin.sharedMaterial = material;
            skin.shadowCastingMode = ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = LightProbeUsage.Off;
            skin.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return part.transform;
        }

        void Awake() => Instance = this;
        void OnEnable() => Journey.Ended += OnEnded;
        void OnDisable() { Journey.Ended -= OnEnded; if (Seated) StepOut(); }
        void OnDestroy() { if (Instance == this) Instance = null; }
        void OnEnded(Outcome how) { if (Seated) StepOut(); }

        void Start()
        {
            king = King.Instance;
            if (king == null) return;
            kingFigure = king.GetComponent<Figure>();
            var found = GameObject.FindWithTag("Player");
            if (found != null)
            {
                player = found.transform;
                movement = found.GetComponent<PlayerMovement>();
                walks = found.GetComponent<CharacterController>();
                eye = movement != null && movement.playerCamera != null ? movement.playerCamera.transform : player;
            }
        }

        /// The king gets in, or out beside it.
        public void Carry(bool on)
        {
            if (Carries == on) return;
            Carries = on;
            ready = false;
            if (kingFigure == null) return;
            if (on) kingFigure.Sit(CartBody.KingSeat, false); else kingFigure.GetUp();
        }

        void LateUpdate()
        {
            if (king == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            if (Stuck) Loosen(dt);
            if (Carries) Roll(dt); else speed = 0;
            Lie(dt);
            Harnessed(dt);
            if (player != null) { Player(dt); if (Seated) Ride(); else KeepOut(); }
            lamp.intensity = 4 * (0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 2.6f, 7)) * NightLights.Left(lamp.transform.position);
        }

        // ---- Moving

        void Roll(float dt)
        {
            Vector3 at = king.transform.position;
            float yaw = king.transform.eulerAngles.y;
            if (!ready || (at - last).sqrMagnitude > 16)
            {
                ready = true;
                last = at;
                horseYaw = yaw;
                transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                for (int i = 0; i < 4; i++) Probe(i, 1);
            }
            transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
            float moved = Vector3.Dot(at - last, transform.forward);
            last = at;
            speed = Mathf.Lerp(speed, moved / dt, 1 - Mathf.Exp(-8 * dt));
            rolled += moved;
            for (int i = 0; i < 4; i++) wheels[i].localRotation = Quaternion.Euler(rolled / (i < 2 ? CartBody.FrontWheel : CartBody.RearWheel) * Mathf.Rad2Deg % 360, 0, 0);
            // Stones on the way shake it, the more the faster it goes.
            float stones = (Mathf.PerlinNoise(rolled * 0.9f, 3) - 0.5f) * Mathf.Clamp(speed, 0, 6) * 0.9f;
            joltSpeed += ((stones - jolt) * 160 - joltSpeed * 14) * Mathf.Min(dt, 0.03f);
            jolt += joltSpeed * Mathf.Min(dt, 0.03f);
            if (Mathf.Abs(speed) > 0.5f && Time.time >= nextCreak)
            {
                nextCreak = Time.time + Random.Range(0.7f, 1.3f) * Mathf.Lerp(1.2f, 0.6f, speed / 6);
                Sounds.Play(Noise.CartRoll, transform.position + Vector3.up * 0.5f, Mathf.Clamp01(0.3f + speed * 0.12f));
            }
        }

        /// One ray after the other, so that at most one is cast in a frame.
        void Lie(float dt)
        {
            if (Carries && Time.time >= nextProbe) { nextProbe = Time.time + 0.05f; Probe(probe, 0.75f); probe = (probe + 1) % 4; }
            float length = CartBody.Front - CartBody.Rear, wide = CartBody.Half * 2;
            var to = Quaternion.Euler(-Mathf.Atan2(ground[0] - ground[1], length) * Mathf.Rad2Deg + jolt, 0, Mathf.Atan2(ground[3] - ground[2], wide) * Mathf.Rad2Deg + jolt * 0.6f);
            lie = Quaternion.Slerp(lie, to, 1 - Mathf.Exp(-7 * dt));
            float high = Mathf.Lerp(ground[1], ground[0], -CartBody.Rear / length);
            body.localRotation = lie;
            body.localPosition = new Vector3(0, Mathf.Lerp(body.localPosition.y, high, 1 - Mathf.Exp(-9 * dt)), 0);
            if (Carries && kingFigure != null) kingFigure.Sit(body.localPosition + lie * CartBody.KingSeat, false);
        }

        void Probe(int i, float part)
        {
            Vector3 off = i == 0 ? new Vector3(0, 0, CartBody.Front) : i == 1 ? new Vector3(0, 0, CartBody.Rear) : new Vector3((i * 2 - 5) * CartBody.Half, 0, 0), at = transform.TransformPoint(off);
            if (!Physics.Raycast(at + Vector3.up * 1.1f, Vector3.down, out var hit, 2.6f, ~(1 << 2), QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f || hit.collider is CharacterController) return;
            ground[i] = Mathf.Lerp(ground[i], Mathf.Clamp(hit.point.y - transform.position.y, -0.8f, 0.8f), part);
        }

        /// The horse walks where the way goes, a little before the cart turns after it.
        void Harnessed(float dt)
        {
            var path = RoyalPath.Instance;
            Vector3 hinge = transform.TransformPoint(new Vector3(0, 0, CartBody.Front + 0.35f));
            float yaw = transform.eulerAngles.y, to = yaw;
            if (Carries && path != null && path.Count > 1 && speed > 0.4f)
            {
                Vector3 way = Walker.Flat(path[king.PathIndex + 3] - hinge);
                if (way.sqrMagnitude > 1) to = Quaternion.LookRotation(way).eulerAngles.y;
            }
            else to = horseYaw;
            horseYaw = Mathf.MoveTowardsAngle(horseYaw, to, dt * (18 + 14 * Mathf.Abs(speed)));
            horseYaw = yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, horseYaw), -38, 38);
            shafts.rotation = Quaternion.Euler(0, horseYaw, 0) * Quaternion.Euler(body.localEulerAngles.x, 0, 0);
            Vector3 at = hinge + Quaternion.Euler(0, horseYaw, 0) * new Vector3(0, 0, CartBody.HorseAhead - CartBody.Front - 0.35f);
            // The ground under the horse: carried on from the slope under the cart.
            at.y = transform.position.y + Mathf.LerpUnclamped(ground[1], ground[0], (CartBody.HorseAhead - CartBody.Rear) / (CartBody.Front - CartBody.Rear));
            if (path != null && Carries) at.y = Mathf.Lerp(at.y, path[king.PathIndex + 1].y, 0.5f);
            horse.transform.SetPositionAndRotation(at, Quaternion.Euler(0, horseYaw, 0));
        }

        /// The horse is frightened by something near.
        public void Scare() => horse.Scare(3);

        // ---- The commander in the cart

        void Player(float dt)
        {
            Vector3 way = player.position - transform.position;
            bool near = !Seated && Carries && !Journey.Over && Time.time > leftAt + 0.6f && way.sqrMagnitude < Reach * Reach * 1.4f && Side(player.position) < Reach && (Rescue.Instance == null || Rescue.Instance.Near == null);
            CanSit = near && !Stuck;
            CanPush = near && Stuck;
            if (Seated)
            {
                if (!Carries || Journey.Over || Input.GetKeyDown(KeyCode.E) || Input.GetButtonDown("Jump")) { StepOut(); return; }
                // There is powder and there are arrows in the cart.
                var arms = Arsenal.Instance;
                if (arms == null) return;
                if (Time.time >= nextArrow) { nextArrow = Time.time + ArrowEvery; arms.Give(1, 0); }
                if (Time.time >= nextShot) { nextShot = Time.time + ShotEvery; arms.Give(0, 1); }
            }
            else if (CanSit && Input.GetKeyDown(KeyCode.E) && Time.timeScale > 0) SitDown();
        }

        float Side(Vector3 place) => Walker.Flat(transform.InverseTransformPoint(place)).magnitude;

        public void SitDown()
        {
            if (Seated || movement == null) return;
            Seated = true;
            CanSit = false;
            movement.seated = true;
            walks.enabled = false;
            seatYaw = transform.eulerAngles.y;
            nextArrow = Time.time + ArrowEvery;
            nextShot = Time.time + ShotEvery;
            Sounds.Play(Noise.CartRoll, 0.6f);
            CommandScreen.Say("E: get out. Arrows and powder fill up here.");
        }

        /// Carried along, and turned with the cart. The eye is a little lower than when he stands.
        void Ride()
        {
            float yaw = transform.eulerAngles.y, turned = Mathf.DeltaAngle(seatYaw, yaw);
            seatYaw = yaw;
            player.rotation = Quaternion.Euler(0, player.eulerAngles.y + turned, 0);
            Vector3 seat = body.TransformPoint(CartBody.GuestSeat + Vector3.up * 0.74f), above = eye.position - player.position;
            player.position = seat - new Vector3(0, above.y, 0);
        }

        void StepOut()
        {
            Seated = false;
            leftAt = Time.time;
            if (movement == null) return;
            Vector3 at = transform.TransformPoint(new Vector3(1.75f, 0, -0.3f));
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            player.position = at + Vector3.up * 1.1f;
            movement.seated = false;
            walks.enabled = true;
        }

        /// Nobody walks through cart and horse: he is pushed out on the shorter way.
        void KeepOut()
        {
            if (walks == null || !walks.enabled || Mathf.Abs(player.position.y - transform.position.y - 1) > 2) return;
            Push(transform, 0.95f, -1.55f, 1.75f);
            Push(horse.transform, 0.45f, -1.15f, 1.35f);
        }

        void Push(Transform what, float half, float rear, float front)
        {
            const float body = 0.42f;
            Vector3 at = what.InverseTransformPoint(player.position);
            float right = half + body - Mathf.Abs(at.x), ahead = front + body - at.z, back = at.z - rear + body;
            if (right <= 0 || ahead <= 0 || back <= 0) return;
            Vector3 way = right < ahead && right < back ? new Vector3(Mathf.Sign(at.x) * right, 0, 0) : new Vector3(0, 0, ahead < back ? ahead : -back);
            walks.Move(Walker.Flat(what.TransformDirection(way)));
        }
    }
}
