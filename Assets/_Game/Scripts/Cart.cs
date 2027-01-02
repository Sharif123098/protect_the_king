using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    /// The king's carriage with its two horses. It goes where the king's Walker takes him.
    /// The commander may climb on with E, walk about on it with WASD, stand on the balcony, visit the king, and drive.
    [DefaultExecutionOrder(50)] // after everybody has walked
    public sealed partial class Cart : MonoBehaviour
    {
        const float Reach = 1.5f, ArrowEvery = 1.5f, ShotEvery = 4, Trail = 1.9f, MostHitch = 24, Climb = 0.6f;

        public static Cart Instance { get; private set; }

        [SerializeField] Transform body, shafts, backDoor, frontDoor;
        [SerializeField] Transform[] wheels = new Transform[4]; // front left, front right, rear left, rear right
        [SerializeField] Horse[] horses = new Horse[2];
        [SerializeField] Light lamp, cabinLamp;
        [SerializeField] Figure coachman;
        [SerializeField] int castleStop; // counted from the throne: the carriage does not go into the castle
        int lastStop; // the point of the path where the king gets out
        /// Where it stands in the village, counted from there.
        public const int VillageStop = 10;

        readonly float[] ground = new float[4]; // front, rear, left, right: height over the king's feet
        readonly bool[] open = new bool[2];
        King king;
        Figure kingFigure;
        Transform player, eye;
        PlayerMovement movement;
        CharacterController walks;
        Vector3 last, trailer, climbFrom;
        Vector2 feet; // of the commander on the deck: right and ahead
        Quaternion lie = Quaternion.identity;
        float deckYaw, rolled, horseYaw, steer, speed, nextProbe, nextCreak, nextArrow, nextShot, leftAt = -10, jolt, joltSpeed, climbed = 1, sat, wind = 1, nextTalk;
        float backOpen, frontOpen, droveAt;
        int probe, gear;
        bool ready;

        /// The king sits in it.
        public bool Carries { get; private set; }
        /// The commander is on it: on the balcony, in the cabin, or on the coachman's bench.
        public bool Seated { get; private set; }
        /// He holds the reins.
        public bool Driving { get; private set; }
        /// He stands near enough to climb on.
        public bool CanSit { get; private set; }
        /// One line for the screen: what E does here, or null.
        public string Prompt { get; private set; }
        public Vector3 Heading => transform.forward;
        public int LastStop => lastStop;
        /// The point of the path where it waits before the journey.
        public int FirstStop { get; private set; }
        /// 0 to 1: how long the horses can still trot, or how much steam the engine has.
        public float Wind => wind;

        /// A wheel is stuck between roots. The axemen push, and faster with the commander's help.
        public bool Stuck { get; private set; }
        public float Freed { get; private set; }
        /// The commander stands where he can push.
        public bool CanPush { get; private set; }

        public bool Stick()
        {
            if (Stuck || !Carries || speed < 0.8f || king.PathIndex > lastStop - 10 || Random.value < firm) return false;
            Stuck = true;
            Freed = 0;
            jolt = 4;
            gear = 0;
            BeginHeaving();
            king.Hinder("The carriage is stuck");
            Scare(2);
            Sounds.Play(Noise.WoodHit, transform.position, 1.5f);
            Cry(1);
            if (Seated) Feel.Shake(0.5f);
            return true;
        }

        bool gripped;
        /// The body that sways: whoever sits on the roof goes with it.
        internal Transform Hull => body;
        /// Metres per second, forwards.
        internal float Speed => speed;

        /// Something holds a wheel. It does not come free until Ungrab.
        internal bool Grab()
        {
            if (Stuck || !Carries || king.PathIndex > lastStop - 10) return false;
            Stuck = gripped = true;
            Freed = 0;
            jolt = 4;
            gear = 0;
            king.Hinder("Something holds the wheel");
            Scare(2);
            Sounds.Play(Noise.WoodHit, transform.position, 1.5f);
            Cry(1);
            if (Seated) Feel.Shake(0.5f);
            return true;
        }
        internal void Ungrab() { if (!gripped) return; gripped = false; Freed = 1; }

        /// Something heavy comes down on its roof, at a place of the Hull.
        internal void Stamped(Vector3 at, float strength)
        {
            joltSpeed += (at.x > 0 ? 20 : -20) * strength;
            body.localPosition += Vector3.down * (0.05f * strength);
            Sounds.Play(Noise.WoodHit, body.TransformPoint(at), 1.3f * strength);
            if (Seated) Feel.Shake(0.4f * strength);
        }

        /// Beside a rear wheel, and beside the horses. side: 1 right, -1 left.
        internal Vector3 Wheel(int side) => transform.TransformPoint(new Vector3(side * (CartBody.Side + 0.55f), 0, CartBody.Rear));
        internal Vector3 Flank(int side) { Vector3 at = shafts.TransformPoint(new Vector3(side * 1.6f, 0, CartBody.HorseAhead - CartBody.Hitch)); at.y = transform.position.y; return at; }
        /// Claws among the horses, or at the pipes of the engine: then steam is lost.
        internal void Torment() { Scare(2); Cry(1.2f); if (!Steams) return; wind = Mathf.Max(0, wind - 0.12f); Sounds.Play(Noise.SteelHit, engine.Root.TransformPoint(EngineShape.Cock), 0.8f); }

        float lean;

        /// Builds carriage, wheels, doors and horses. The meshes join the figures' meshes, which the builder saves.
        public void Build(Material[] palette, int stop)
        {
            castleStop = stop;
            body = Part("Body", transform, CartBody.Body("Cart", true), palette[0]);
            shafts = Part("Shafts", body, CartBody.Shafts("Cart Shafts", true), palette[0]);
            shafts.localPosition = new Vector3(0, 0.98f, CartBody.Hitch);
            Mesh small = CartBody.Wheel("Cart Wheel Small", CartBody.FrontWheel, true), big = CartBody.Wheel("Cart Wheel Big", CartBody.RearWheel, true), door = CartBody.Door("Cart Door", true);
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2;
                wheels[i] = Part("Wheel", body, front ? small : big, palette[0]);
                wheels[i].localPosition = new Vector3((i % 2 * 2 - 1) * CartBody.Half, front ? CartBody.FrontWheel : CartBody.RearWheel, front ? CartBody.Front : CartBody.Rear);
            }
            backDoor = Part("Back Door", body, door, palette[0]);
            backDoor.localPosition = CartBody.BackHinge;
            frontDoor = Part("Front Door", body, door, palette[0]);
            frontDoor.localPosition = CartBody.FrontHinge;
            for (int i = 0; i < 2; i++)
            {
                var animal = new GameObject(i == 0 ? "King's Horse" : "King's Second Horse");
                animal.transform.SetParent(transform, false);
                animal.transform.localPosition = new Vector3((i * 2 - 1) * CartBody.Apart, 0, CartBody.HorseAhead);
                horses[i] = animal.AddComponent<Horse>();
                horses[i].Setup(i == 0 ? 2 : 1, false);
                horses[i].Build(palette[0]);
            }
            gameObject.AddComponent<Reins>().Build(body, horses, palette[0]);
            // The others walk around it; the king's own way does not mind it.
            Room(gameObject, new Vector3(0, 1, (CartBody.Tail + CartBody.Nose) * 0.5f), new Vector3(CartBody.Side * 2, 2, CartBody.Nose - CartBody.Tail));
            Room(shafts.gameObject, new Vector3(0, 0, CartBody.HorseAhead - CartBody.Hitch), new Vector3(1.9f, 2, 2.9f));
            lamp = Shine("Light", new Vector3(0, CartBody.Lamp.y + 0.3f, CartBody.Lamp.z + 0.9f), LampReach);
            cabinLamp = Shine("Cabin Light", CartBody.CabinLamp, 4.5f);
        }

        /// The man on the bench. He moves over when the commander drives.
        public void Seat(Figure man)
        {
            coachman = man;
            man.transform.SetParent(transform, false);
            man.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Engine.Seat(man);
            if (TryGetComponent<Reins>(out var reins)) reins.Hold(man);
        }

        Light Shine(string name, Vector3 at, float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(body, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = new Color(1, 0.7f, 0.4f);
            light.range = range;
            light.intensity = 3;
            return light;
        }

        /// Colour, strength and reach of its lamp, as the lamps and bow lanterns from the shop make them. usual: its strength with plain oil. Gives its strength now.
        internal static float Kindle(Light lamp, float usual)
        {
            var oil = Goods.First(Shelf.Lamps).Glow;
            var lamps = Purse.Worn(Shelf.Lamps);
            var front = Purse.Worn(Shelf.Front);
            float Eye(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
            lamp.color = lamps.Glow;
            lamp.range = LampReach * lamps.Far * front.Far;
            bool ahead = front.Number > 0;
            lamp.transform.localPosition = new Vector3(0, CartBody.Lamp.y + (ahead ? 0.55f : 0.3f), CartBody.Lamp.z + (ahead ? 1.25f : 0.9f));
            return lamp.intensity = usual * Mathf.Clamp(Eye(oil) / Eye(lamps.Glow), 0.8f, 1.35f) * lamps.Bright * front.Bright;
        }

        static void Room(GameObject of, Vector3 middle, Vector3 size)
        {
            var room = of.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            room.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            room.center = middle;
            room.size = size;
            room.carving = false;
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

        void Awake()
        {
            Instance = this;
            RoyalPath.Changed += Measure;
            Measure();
        }

        /// Every road has its own length.
        void Measure()
        {
            var path = RoyalPath.Instance;
            FirstStop = Game.Homeward ? VillageStop : castleStop;
            if (path != null) lastStop = path.Count - 1 - (Game.Homeward ? castleStop : VillageStop);
        }

        /// It waits there, empty, until the king gets in.
        public void Wait(Vector3 at, Vector3 way)
        {
            last = at;
            trailer = at - way * Trail;
            horseYaw = Quaternion.LookRotation(way).eulerAngles.y;
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
            for (int i = 0; i < 4; i++) Probe(i, 1);
        }

        /// The place on the ground behind its steps, where one reaches into it.
        public Vector3 Steps => transform.TransformPoint(new Vector3(0, 0, CartBody.Tail - 0.55f));
        void OnEnable() { Journey.Ended += OnEnded; Journey.Rested += Patch; }
        void OnDisable() { Journey.Ended -= OnEnded; Journey.Rested -= Patch; Dismiss(); if (Seated) StepOut(); }
        void OnDestroy() { RoyalPath.Changed -= Measure; if (panesNow != null) Destroy(panesNow); if (scarsNow != null) Destroy(scarsNow); if (Instance == this) Instance = null; }
        void OnEnded(Outcome how) { if (Seated) StepOut(); }

        void Start()
        {
            Prepare();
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
            if (Stuck) Loosen(dt); else Settle(dt);
            if (Carries) Roll(dt); else speed = 0;
            if (Carries) parkedAt = Time.time; else if (!parked && Time.time > parkedAt + 2.5f && king.PathIndex > lastStop - 5) Park();
            Lie(dt);
            Harnessed(dt);
            if (player != null) { Player(dt); if (Seated) Ride(dt); else KeepOut(); }
            Doors(dt);
            Work(dt);
            float flicker = 0.8f + 0.35f * Mathf.PerlinNoise(Time.time * 2.6f, 7), left = NightLights.Left(lamp.transform.position);
            lamp.intensity = burns * Missions.Lamps * flicker * left * lit * Falter;
            bool near = eye != null && (eye.position - transform.position).sqrMagnitude < 18 * 18;
            if (cabinLamp.enabled != near) cabinLamp.enabled = near;
            if (eye != null) ShowGlass(eye.position);
            cabinLamp.intensity = 0.55f * lit * (0.9f + 0.2f * Mathf.PerlinNoise(Time.time * 1.9f, 3));
        }

        float parkedAt;
        bool parked;

        /// It goes no further: from now on every way leads around it.
        void Park()
        {
            parked = true;
            foreach (var room in GetComponentsInChildren<UnityEngine.AI.NavMeshObstacle>())
            {
                room.carving = true;
                room.carveOnlyStationary = false;
            }
        }

        // ---- Moving

        void Roll(float dt)
        {
            Vector3 at = king.transform.position;
            if (!ready || (at - last).sqrMagnitude > 16)
            {
                ready = true;
                last = at;
                Vector3 way = RoyalPath.Instance != null && RoyalPath.Instance.Count > 1 ? RoyalPath.Instance.Direction(king.PathIndex) : king.transform.forward;
                trailer = at - way * Trail;
                horseYaw = Quaternion.LookRotation(way).eulerAngles.y;
                transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
                for (int i = 0; i < 4; i++) Probe(i, 1);
            }
            // The rear wheels do not slip sideways: they follow where the middle is pulled.
            Vector3 pull = Walker.Flat(at - trailer);
            if (pull.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(pull);
            transform.position = at;
            trailer = at - transform.forward * Trail;
            king.transform.rotation = transform.rotation;
            float moved = Vector3.Dot(at - last, transform.forward);
            last = at;
            speed = Mathf.Lerp(speed, moved / dt, 1 - Mathf.Exp(-8 * dt));
            rolled += moved;
            steer = Mathf.Lerp(steer, Mathf.Clamp(Mathf.DeltaAngle(transform.eulerAngles.y, horseYaw), -14, 14), 1 - Mathf.Exp(-4 * dt));
            for (int i = 0; i < 4; i++) wheels[i].localRotation = Quaternion.Euler(0, i < 2 ? steer : 0, 0) * Quaternion.Euler((rolled + surge) / (i < 2 ? CartBody.FrontWheel : CartBody.RearWheel) * Mathf.Rad2Deg % 360, 0, 0);
            // Stones on the way shake it, the more the faster it goes and the worse the road.
            float going = RoyalPath.Instance != null ? 2 - RoyalPath.Instance.Going(king.PathIndex) : 1;
            float stones = (Mathf.PerlinNoise(rolled * 0.9f, 3) - 0.5f) * Mathf.Clamp(speed, 0, 5) * 0.75f * going * shakes;
            joltSpeed += ((stones - jolt) * 120 - joltSpeed * 12) * Mathf.Min(dt, 0.03f);
            jolt = Mathf.Clamp(jolt + joltSpeed * Mathf.Min(dt, 0.03f), -5, 5);
            if (Mathf.Abs(speed) > 0.4f && Time.time >= nextCreak)
            {
                nextCreak = Time.time + Random.Range(0.7f, 1.3f) * Mathf.Lerp(1.3f, 0.6f, speed / 5);
                Sounds.Play(Noise.CartRoll, transform.position + Vector3.up * 0.5f, Mathf.Clamp01(0.35f + speed * 0.14f));
            }
        }

        /// One ray after the other, so that at most one is cast in a frame.
        void Lie(float dt)
        {
            if (Carries && Time.time >= nextProbe) { nextProbe = Time.time + 0.05f; Probe(probe, 0.6f); probe = (probe + 1) % 4; }
            float length = CartBody.Front - CartBody.Rear, wide = CartBody.Half * 2;
            var to = Quaternion.Euler(-Mathf.Atan2(ground[0] - ground[1], length) * Mathf.Rad2Deg + jolt * 0.5f, 0, Mathf.Atan2(ground[3] - ground[2], wide) * Mathf.Rad2Deg * 0.8f + jolt * 0.8f) * Tilted * Hangs;
            lie = Quaternion.Slerp(lie, to, 1 - Mathf.Exp(-5 * dt));
            float high = Mathf.Lerp(ground[1], ground[0], -CartBody.Rear / length);
            body.localRotation = lie;
            body.localPosition = new Vector3(0, Mathf.Lerp(body.localPosition.y, high, 1 - Mathf.Exp(-7 * dt)), surge);
            if (Carries && kingFigure != null) kingFigure.Sit(body.localPosition + lie * CartBody.KingSeat, false);
            if (coachman != null && !onFoot && !Steams) coachman.Sit(body.localPosition + lie * CartBody.CoachSeat, false);
        }

        void Probe(int i, float part)
        {
            Vector3 off = i == 0 ? new Vector3(0, 0, CartBody.Front) : i == 1 ? new Vector3(0, 0, CartBody.Rear) : new Vector3((i * 2 - 5) * CartBody.Half, 0, 0), at = transform.TransformPoint(off);
            if (!Physics.Raycast(at + Vector3.up * 1.3f, Vector3.down, out var hit, 3, ~(1 << 2), QueryTriggerInteraction.Ignore) || hit.normal.y < 0.6f || hit.collider is CharacterController) return;
            ground[i] = Mathf.Lerp(ground[i], Mathf.Clamp(hit.point.y - transform.position.y, -0.9f, 0.9f), part);
        }

        /// The horses walk where the way goes, a little before the carriage turns after them.
        void Harnessed(float dt)
        {
            Outfit(dt);
            var path = RoyalPath.Instance;
            Vector3 hinge = transform.TransformPoint(new Vector3(0, 0, CartBody.Hitch));
            float yaw = transform.eulerAngles.y, to = yaw;
            if (Carries && path != null && path.Count > 1 && speed > 0.3f)
            {
                Vector3 way = Walker.Flat(king.Before(CartBody.HorseAhead + 0.6f) - hinge); // on the same curve as the carriage
                if (way.sqrMagnitude > 1) to = Quaternion.LookRotation(way).eulerAngles.y;
            }
            else to = horseYaw;
            horseYaw = Mathf.LerpAngle(horseYaw, to, 1 - Mathf.Exp(-1.6f * Mathf.Clamp(Mathf.Abs(speed), 0.2f, 3) * dt));
            horseYaw = yaw + Mathf.Clamp(Mathf.DeltaAngle(yaw, horseYaw), -MostHitch, MostHitch);
            var turned = Quaternion.Euler(0, horseYaw, 0);
            shafts.rotation = turned * Quaternion.Euler(body.localEulerAngles.x + droop * 11, 0, 0);
            if (Steams) { Steam(hinge, dt); if (coachman != null && !onFoot) Engine.Seat(coachman); return; }
            for (int i = 0; i < 2; i++)
            {
                // Each keeps its own small distance: now one is ahead, now the other.
                float ahead = (Mathf.PerlinNoise(Time.time * 0.23f, i * 9) - 0.5f) * 0.22f * Mathf.Clamp01(speed);
                Vector3 at = hinge + turned * new Vector3((i * 2 - 1) * CartBody.Apart, 0, CartBody.HorseAhead - CartBody.Hitch + ahead);
                // The ground under the horses: carried on from the slope under the carriage, and from the path.
                at.y = transform.position.y + Mathf.LerpUnclamped(ground[1], ground[0], (CartBody.HorseAhead - CartBody.Rear) / (CartBody.Front - CartBody.Rear));
                if (path != null && Carries) at.y = Mathf.Lerp(at.y, king.Before(CartBody.HorseAhead).y, 0.6f);
                if (!Elsewhere(i, at, turned)) horses[i].transform.SetPositionAndRotation(at, turned);
            }
        }

        /// The horses are frightened by something near. An engine is not.
        public void Scare() => Scare(3);
        void Scare(float seconds) { if (Steams) return; foreach (var h in horses) if (h != null) h.Scare(seconds * Random.Range(0.7f, 1.2f)); }

        void Doors(float dt)
        {
            bool within = Seated && !Driving && climbed >= 1 && !OnRoof;
            SlideDoors(dt);
            Swing(backDoor, ref backOpen, Forced ? 1 : within ? CartBody.Opens(feet, true) : 0, -100, 0, dt);
            Swing(frontDoor, ref frontOpen, within ? CartBody.Opens(feet, false) : 0, 100, 1, dt);
        }

        void Swing(Transform door, ref float now, float to, float angle, int which, float dt)
        {
            float was = now;
            now = Mathf.MoveTowards(now, to > 0.02f ? 1 : 0, dt * 2.6f);
            if (now == was) return;
            door.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, 1, now) * angle, 0);
            if (open[which] == now > 0.05f) return;
            open[which] = now > 0.05f;
            Sounds.Play(Noise.CartRoll, door.position, 0.5f);
        }

        // ---- The nearest place outside

        /// The nearest place outside the carriage and its horses. margin: how much room to leave, half a man at least. Places outside already come back unchanged.
        public static Vector3 Outside(Vector3 place, float margin = 0.45f)
        {
            var cart = Instance;
            if (cart == null || cart.shafts == null) return place;
            for (int i = 0; i < 2; i++) // out of one it may lie in the other
            {
                place = Out(cart.transform, place, CartBody.Side + margin, CartBody.Tail - margin, CartBody.Nose + margin);
                place = Out(cart.shafts, place, 0.95f + margin, CartBody.HorseAhead - CartBody.Hitch - 1.4f - margin, CartBody.HorseAhead - CartBody.Hitch + 1.7f + margin);
            }
            return place;
        }

        static Vector3 Out(Transform what, Vector3 place, float half, float rear, float front)
        {
            Vector3 at = what.InverseTransformPoint(place);
            float right = half - Mathf.Abs(at.x), ahead = front - at.z, back = at.z - rear;
            if (right <= 0 || ahead <= 0 || back <= 0) return place;
            if (right <= ahead && right <= back) at.x = at.x < 0 ? -half : half; else at.z = ahead < back ? front : rear;
            Vector3 to = what.TransformPoint(at);
            to.y = place.y;
            return to;
        }

        /// How far a place is from the outer wall of the carriage and the horses. 0: touches them.
        public static float Gap(Vector3 place) => Instance == null ? 99 : Mathf.Min(Off(Instance.transform, place, CartBody.Side, CartBody.Tail, CartBody.Nose),
            Off(Instance.shafts, place, 0.95f, CartBody.HorseAhead - CartBody.Hitch - 1.4f, CartBody.HorseAhead - CartBody.Hitch + 1.7f));

        static float Off(Transform what, Vector3 place, float half, float rear, float front)
        {
            Vector3 at = what.InverseTransformPoint(place);
            return new Vector2(Mathf.Max(0, Mathf.Abs(at.x) - half), Mathf.Max(0, at.z - front, rear - at.z)).magnitude;
        }

        /// Something strikes the carriage from outside: it shakes and booms.
        public void Struck(Vector3 from, float strength = 1)
        {
            joltSpeed += (Vector3.Dot(from - transform.position, transform.right) > 0 ? 24 : -24) * strength;
            Sounds.Play(Noise.WoodHit, Vector3.Lerp(transform.position + Vector3.up * 1.5f, from, 0.5f), 1.2f * strength);
            if (Seated) Feel.Shake(0.35f * strength);
        }

        // ---- The commander on it

        void Player(float dt)
        {
            Prompt = null;
            Vector3 there = player.position + Vector3.down;
            bool near = !Seated && Carries && !Journey.Over && !Story.Plays && Time.time > leftAt + 0.6f && Mathf.Abs(there.y - transform.position.y) < 1.6f && Off(transform, there, CartBody.Side, CartBody.Tail, CartBody.Nose) < Reach && (Rescue.Instance == null || Rescue.Instance.Near == null);
            CanSit = near && !Stuck;
            CanPush = near && Stuck && !gripped && Holds(out _, out _, out _, out _);
            wind = Mathf.Clamp01(wind + (speed > 2.8f ? -dt * 0.4f / pull.Lasts : dt / pull.Rest));
            if (Time.timeScale == 0) return;
            bool pressed = Controls.Down(Act.Use);
            if (!Seated) { if (CanSit) { Prompt = Controls.Tell(Act.Use, "climb onto the carriage"); if (Prompts.Offer(Prompt) && pressed) SitDown(); } return; }
            if (!Carries || Journey.Over) { StepOut(); return; }
            Refill();
            if (climbed < 1 || Aloft(pressed)) return;
            bool front = feet.y > CartBody.FrontHinge.z, ahead = front && (!Steams || onEngine), behind = front && !ahead || feet.y < CartBody.BackHinge.z;
            if (Driving)
            {
                Drive(dt);
                if (Time.time < droveAt + 8) Prompts.Offer(Controls.Touch ? "Stick: faster, slower, steer    Hand: " + (Steams ? "leave the levers" : "give back the reins") : "W S: faster, slower    A D: steer    E: " + (Steams ? "leave the levers" : "give back the reins"));
                if (pressed) LetGo();
            }
            else if (ahead) { Prompt = Controls.Tell(Act.Use, Steams ? "drive the engine" : "take the reins") + "    " + Controls.Tell(Act.Jump, "jump off"); if (pressed) TakeReins(); }
            else if (behind && Saloon && !front) { Prompt = Controls.Tell(Act.Use, "climb onto the roof") + "    " + Controls.Tell(Act.Jump, "step down"); if (pressed) TakeLadder(true); }
            else if (behind) { Prompt = Controls.Tell(Act.Use, "step down"); if (pressed) StepOut(); }
            else if (Vector2.Distance(feet, new Vector2(CartBody.KingSeat.x, CartBody.KingSeat.z)) < 1.15f) { Prompt = Controls.Tell(Act.Use, "speak with the king"); if (pressed) Talk(); }
            if (Prompt != null && Seated && !Driving) Prompts.Offer(Prompt);
            if (Seated && !Driving && (ahead || behind) && Controls.Down(Act.Jump)) StepOut();
        }

        /// There is powder and there are arrows in the cabin.
        void Refill()
        {
            var arms = Arsenal.Instance;
            if (arms == null) return;
            if (Time.time >= nextArrow) { nextArrow = Time.time + ArrowEvery; arms.Give(1, 0); }
            if (Time.time >= nextShot) { nextShot = Time.time + ShotEvery; arms.Give(0, 1); }
        }

        /// Climbs on: at the front to the bench, otherwise to the balcony.
        public void SitDown() => Board(player != null && transform.InverseTransformPoint(player.position).z > 0.6f);

        /// The story needs him on the ground.
        public void StepDown() { if (Seated) StepOut(); }

        public void Board(bool front)
        {
            if (Seated || movement == null) return;
            climbFrom = body.InverseTransformPoint(player.position);
            Seated = true;
            CanSit = false;
            climbed = sat = 0;
            feet = front ? new Vector2(0.5f, 2.2f) : new Vector2(0.4f, -2.2f);
            movement.seated = true;
            walks.enabled = false;
            deckYaw = transform.eulerAngles.y;
            nextArrow = Time.time + ArrowEvery;
            nextShot = Time.time + ShotEvery;
            Sounds.Play(Noise.CartRoll, 0.6f);
            joltSpeed += transform.InverseTransformPoint(player.position).x > 0 ? 8 : -8;
        }

        /// He walks on the deck and is carried along and turned with it.
        void Ride(float dt)
        {
            float yaw = transform.eulerAngles.y, turned = Mathf.DeltaAngle(deckYaw, yaw), pace = 0;
            GoAlong(deckYaw, ref turned);
            deckYaw = yaw;
            player.rotation = Quaternion.Euler(0, player.eulerAngles.y + turned, 0);
            if (climbed >= 1 && !Driving && rung < 0)
            {
                var wish = Vector2.ClampMagnitude(Controls.Move + PlayerMovement.TestPush, 1);
                Vector3 way = Quaternion.Euler(0, player.eulerAngles.y - yaw, 0) * new Vector3(wish.x, 0, wish.y) * (Controls.Held(Act.Run) ? 2.4f : 1.6f);
                Vector2 before = feet;
                Vector2 step = new Vector2(way.x, way.z) * dt;
                feet = OnRoof ? CartBody.WalkAbove(feet, step) : CartBody.Walk(feet, step, Steams ? Hitched : (float?)null, Saloon);
                pace = (feet - before).magnitude / dt;
            }
            movement.OnDeck(pace, dt);
            sat = Mathf.MoveTowards(sat, Driving ? 1 : 0, dt * 2.5f);
            float s = Mathf.SmoothStep(0, 1, sat);
            if (Steams && Driving && sat < 1) player.rotation = Quaternion.Slerp(player.rotation, Quaternion.Euler(0, horseYaw, 0), 1 - Mathf.Exp(-9 * dt)); // he leans out and looks along the boiler
            Vector3 at = rung >= 0 ? OnLadder(dt) : Vector3.Lerp(Stands(feet), Steams ? engine.Root.TransformPoint(engine.Post) : body.TransformPoint(CartBody.GuestSeat + Vector3.up * 0.06f), s);
            if (climbed < 1)
            {
                climbed = Mathf.Min(1, climbed + dt / Climb);
                float c = Mathf.SmoothStep(0, 1, climbed);
                at = Vector3.Lerp(body.TransformPoint(climbFrom), at, c) + Vector3.up * (Mathf.Sin(c * Mathf.PI) * 0.18f);
            }
            player.position = at;
        }

        /// Test and code entrance: stands on the deck at once.
        public void PlaceOnDeck(float x, float z) { if (Seated) { feet = new Vector2(x, z); climbed = 1; } }

        public void TakeReins()
        {
            if (!Seated || Driving || Stuck) return;
            Driving = true;
            droveAt = Time.time;
            gear = speed > 2.8f ? 2 : speed > 0.5f || king.State == KingState.Walking ? 1 : 0;
            if (Sword.Instance != null) Sword.Instance.Drawn = false;
            king.Drive(true);
            king.Rein(gear, 0);
            Cry(0.5f, 1, true);
        }

        void LetGo()
        {
            Driving = false;
            feet = Steams ? CartBody.ToDeck(new Vector2(EngineShape.Stand.x, EngineShape.Stand.z), Hitched) : new Vector2(0.4f, 2.2f);
            king.Drive(false);
            if (Sword.Instance != null && (Arsenal.Instance == null || Arsenal.Instance.Weapon == Weapon.Sword)) Sword.Instance.Drawn = true;
        }

        /// W and S change between standing, walking and trotting; he need not hold them down.
        void Drive(float dt)
        {
            if (Stuck) return;
            if (Controls.Down(Act.Faster)) Shift(1);
            if (Controls.Down(Act.Slower)) Shift(-1);
            if (gear < 2) tiredSaid = false;
            else if (wind <= 0 && !tiredSaid) { tiredSaid = true; CommandScreen.Say(Steams ? "The steam runs low. Let the boiler rest at a walk" : "The horses are tired. Let them rest at a walk"); }
            lean = Mathf.MoveTowards(lean, Controls.Move.x, dt * 3);
            king.Rein(gear, lean);
        }

        bool tiredSaid;
        /// How fast they trot: fresh ones quicker. They tire little by little and never drop into a walk by themselves.
        internal float Trot => Mathf.Lerp(3.5f, 4.4f, Mathf.InverseLerp(0, 0.4f, wind));

        /// One gear up or down: 0 stand, 1 walk, 2 trot.
        public void Shift(int by)
        {
            int to = Mathf.Clamp(gear + by, 0, 2);
            if (to == gear) return;
            gear = to;
            if (Steams || by < 0) Cry(by > 0 ? 1 : 0.4f, 0, by > 0); else Sounds.Play(Noise.Swing, horses[0].transform.position + Vector3.up * 2, 0.6f);
        }

        static readonly string[] Calm =
        {
            "King: You keep a good watch, captain.", "King: Is it still far?", "King: I do not like how quiet it is.", "King: My father drove this road once. By day.",
            "King: Did you see that light between the trees?", "King: The men look up to you.", "King: When we arrive, you shall have a real bed.", "King: Count the lamps. It helps.",
            "King: They say the dead walk in this forest.", "King: Take powder from the chest, if you need it."
        };
        static readonly string[] Scared = { "King: Go! They need you outside!", "King: Something is scratching at the wall!", "King: Do not let them in!", "King: Drive, captain, drive!" };
        int saidLast = -1;

        void Talk()
        {
            if (Time.time < nextTalk) return;
            nextTalk = Time.time + 3;
            bool afraid = king.State == KingState.Afraid;
            var words = afraid ? Scared : Calm;
            int which = Random.Range(0, words.Length);
            if (which == saidLast) which = (which + 1) % words.Length;
            CommandScreen.Say(words[saidLast = which]);
            if (kingFigure != null) { kingFigure.LookAt(eye.position); if (!afraid) kingFigure.Play(Random.value < 0.5f ? Gesture.Beckon : Gesture.Point); }
        }

        void StepOut()
        {
            if (Driving) LetGo();
            LeaveRoof();
            Seated = false;
            leftAt = Time.time;
            if (movement == null) return;
            bool front = feet.y > CartBody.FrontHinge.z;
            Vector3 at = Outside(transform.TransformPoint(front ? new Vector3(onEngine ? 2.2f : 1.9f, 0, onEngine ? CartBody.Hitch + 1.5f : 2.2f) : new Vector3(0.4f, 0, CartBody.Tail - 0.7f)), 0.5f);
            if (UnityEngine.AI.NavMesh.SamplePosition(at, out var hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas)) at = hit.position;
            player.position = at + Vector3.up * 1.1f;
            movement.seated = false;
            walks.enabled = true;
        }

        /// Nobody walks through carriage and horses: he is pushed out on the shorter way.
        void KeepOut()
        {
            if (walks == null || !walks.enabled || Mathf.Abs(player.position.y - transform.position.y - 1) > 2.5f) return;
            Vector3 way = Walker.Flat(Outside(player.position, Time.time < closeUntil ? -0.15f : 0.42f) - player.position);
            if (way.sqrMagnitude > 0.000001f) walks.Move(way);
        }
    }
}
