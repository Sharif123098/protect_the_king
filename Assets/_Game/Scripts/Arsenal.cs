using UnityEngine;
using UnityEngine.Rendering;

namespace ProtectTheKing
{
    public enum Weapon { Sword, Bow, Gun }

    /// What the commander fights with. Mouse wheel or V changes between sword, bow and gun.
    /// Bow: hold the left button to draw, let go to shoot. Gun: one shot, then he has to load. The right button aims.
    [DefaultExecutionOrder(-39)] // after Sword, which moves the view
    public sealed class Arsenal : MonoBehaviour
    {
        const int MostArrows = 24, MostShots = 10;
        const float DrawTime = 0.75f, LoadTime = 2.2f, SwapTime = 0.24f, Pull = 0.36f;
        const float ArrowEvery = 5, ShotEvery = 10; // seconds until the next one is in his quiver or pouch, always

        public static Arsenal Instance { get; private set; }

        [SerializeField] Transform bow, bowHand, cordUp, cordLow, arrow, pullHand, gun, gunHand, foreHand, armRight, armLeft;

        /// What he has in his hands, or takes into them.
        public Weapon Weapon { get; private set; }
        public int Arrows { get; private set; } = MostArrows;
        public int Shots { get; private set; } = MostShots;
        /// 0 to 1: how near the next arrow or shot is.
        public float NextArrow { get; private set; }
        public float NextShot { get; private set; }
        /// 0 to 1: how far the gun is loaded.
        public float Loaded { get; private set; } = 1;
        /// 0 to 1: how far the bow is drawn.
        public float Drawn => draw;
        /// Both hands are needed for something else: see WorkHands.
        public bool Aside { get; set; }
        /// An enemy who sees him now has reason to duck.
        public bool Threatens => Weapon == Weapon.Bow ? draw > 0.35f : Weapon == Weapon.Gun && Loaded >= 1 && aim > 0.4f;

        Transform eye;
        Camera view;
        Life life;
        Commander commander;
        Weapon held; // what is seen just now
        float shown, draw, aim, recoil, twang, wide, nocked = 1, scroll;
        bool drawing, wheelBefore, byCode;
        Vector3 at;
        Quaternion way = Quaternion.identity;

        /// Puts the weapons before the eye. Call after Sword.Build: they share its material and its arm.
        public static void Build(Transform eye)
        {
            var old = eye.Find("Arsenal");
            if (old != null) DestroyImmediate(old.gameObject);
            var material = eye.Find("Sword").GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
            var all = new GameObject("Arsenal").AddComponent<Arsenal>();
            all.transform.SetParent(eye, false);
            Mesh cord = ArmsShape.Cord(), right = ArmsShape.Glove(false), left = ArmsShape.Glove(true), arm = Figure.Meshes["Commander Arm"];
            all.bow = Part("Bow", all.transform, ArmsShape.Bow());
            all.bowHand = Part("Left Hand", all.bow, left);
            all.cordUp = Part("Upper String", all.bow, cord);
            all.cordLow = Part("Lower String", all.bow, cord);
            all.arrow = Part("Arrow", all.bow, ArmsShape.Arrow());
            all.pullHand = Part("Right Hand", all.bow, right);
            all.gun = Part("Gun", all.transform, ArmsShape.Gun());
            all.gunHand = Part("Right Hand", all.gun, right);
            all.foreHand = Part("Left Hand", all.gun, left);
            all.armRight = Part("Right Arm", all.transform, arm);
            all.armLeft = Part("Left Arm", all.transform, arm);
            var upright = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            all.bowHand.SetLocalPositionAndRotation(Vector3.zero, upright);
            all.gunHand.SetLocalPositionAndRotation(new Vector3(0, -0.022f, -0.075f), Quaternion.LookRotation(new Vector3(0, 0.2f, 1), Vector3.down));
            all.Show(Weapon.Sword);

            Transform Part(string name, Transform parent, Mesh mesh)
            {
                Figure.Meshes[mesh.name] = mesh;
                var part = new GameObject(name);
                part.transform.SetParent(parent, false);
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
            view = eye.GetComponent<Camera>();
            life = GetComponentInParent<Life>();
            commander = GetComponentInParent<Commander>();
            if (view != null) wide = view.fieldOfView;
            shown = 1;
        }

        Goods bowIs = Goods.First(Shelf.Bows), gunIs = Goods.First(Shelf.Guns); // what he has bought and uses
        Mesh usualBow, usualGun;
        Material plain;
        float limb = ArmsShape.Limb, bent = ArmsShape.Bent, barrel = ArmsShape.Barrel, nextShotAt;
        int chamber = 1; // shots that are loaded

        /// Bow and gun from the shop, and the sleeves in the colour of his men.
        void Dress()
        {
            bowIs = Purse.Worn(Shelf.Bows);
            Put(bow, bowIs, ref usualBow);
            var size = bowIs.Number > 0 ? WareShape.BowSize(bowIs.Number) : new Vector2(ArmsShape.Limb, ArmsShape.Bent);
            limb = size.x; bent = size.y;
            if (gunIs != Purse.Worn(Shelf.Guns)) { gunIs = Purse.Worn(Shelf.Guns); chamber = gunIs.Shots; }
            Put(gun, gunIs, ref usualGun);
            barrel = gunIs.Number > 0 ? WareShape.Barrel(gunIs.Number) : ArmsShape.Barrel;
            foreach (var part in GetComponentsInChildren<MeshRenderer>(true)) { if (plain == null) plain = part.sharedMaterial; part.sharedMaterial = Paints.Coat(plain); }

            void Put(Transform what, Goods ware, ref Mesh usual)
            {
                var held = what.GetComponent<MeshFilter>();
                if (usual == null) usual = held.sharedMesh;
                var mesh = ware.Number > 0 ? Goods.Shaped(ware) : null;
                held.sharedMesh = mesh != null ? mesh : usual;
            }
        }

        void OnEnable() { Journey.Rested += Fill; Purse.Changed += Dress; Dress(); }
        void OnDisable() { Journey.Rested -= Fill; Purse.Changed -= Dress; if (view != null && wide > 0) view.fieldOfView = wide; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Fill() { Arrows = MostArrows; Shots = MostShots; }

        /// More arrows and shots, as far as he can carry them.
        public void Give(int arrows, int shots) { Arrows = Mathf.Min(MostArrows, Arrows + arrows); Shots = Mathf.Min(MostShots, Shots + shots); }

        /// His men and his own hands always make more, whatever he holds: one after the other, faster with every rank.
        void Restock(float dt)
        {
            dt *= Renown.Might;
            if (Arrows >= MostArrows) NextArrow = 0;
            else if ((NextArrow += dt / ArrowEvery) >= 1) { NextArrow = 0; if (Arrows++ == 0 && Weapon == Weapon.Bow) Sounds.Play(Noise.BowDraw, 0.25f); }
            if (Shots >= MostShots) NextShot = 0;
            else if ((NextShot += dt / ShotEvery) >= 1) { NextShot = 0; if (Shots++ == 0 && Weapon == Weapon.Gun) Sounds.Play(Noise.GunLoad, 0.35f); }
        }

        static string In(float left) => "in " + Mathf.Max(1, Mathf.CeilToInt(left / Renown.Might)) + " s.";

        bool Able => (life == null || life.Standing) && !Journey.Over && !(Cart.Instance != null && Cart.Instance.Driving); // the reins need both hands
        bool Ready => held == Weapon && shown >= 1;

        public void Take(Weapon weapon)
        {
            if (weapon == Weapon || !Able) return;
            Weapon = weapon;
            drawing = false;
            if (weapon != Weapon.Sword && Sword.Instance != null) Sword.Instance.Drawn = false;
            Sounds.Play(weapon == Weapon.Bow ? Noise.BowDraw : weapon == Weapon.Gun ? Noise.GunLoad : Noise.Swing, 0.3f);
        }

        void Update()
        {
            bool wheel = commander != null && commander.WheelOpen, closed = wheel || wheelBefore;
            wheelBefore = wheel;
            if (closed || !Able || Aside || Time.timeScale == 0) { drawing = byCode = false; return; }
            scroll += Input.mouseScrollDelta.y;
            if (Mathf.Abs(scroll) >= 0.9f) { Take((Weapon)(((int)Weapon + (scroll > 0 ? 2 : 1)) % 3)); scroll = 0; }
            if (Controls.Down(Act.Swap)) Take((Weapon)(((int)Weapon + 1) % 3));
            if (Weapon == Weapon.Bow) { if (Controls.Down(Act.Strike)) DrawBow(); if (drawing && !Controls.Held(Act.Strike) && !byCode) LetGo(); }
            else if (Weapon == Weapon.Gun && Controls.Down(Act.Strike)) Fire();
        }

        /// Uses the weapon without a mouse, for tests: draws the bow and lets go when it is drawn, or fires.
        public void Use() { if (Weapon == Weapon.Bow) { DrawBow(); byCode = drawing; } else if (Weapon == Weapon.Gun) Fire(); }

        /// Holds a weapon in one position without the game running, for pictures.
        public void Rehearse(Weapon what, float drawn, float loaded, float aimed)
        {
            Show(Weapon = what);
            shown = 1; draw = drawn; Loaded = loaded; aim = aimed; recoil = twang = 0; nocked = 1;
            if (what == Weapon.Bow) MoveBow(9); else if (what == Weapon.Gun) MoveGun(9);
        }

        void DrawBow()
        {
            if (!Ready || drawing || nocked < 1) return;
            if (Arrows <= 0) { CommandScreen.Say("Quiver empty. The next arrow comes " + In((1 - NextArrow) * ArrowEvery)); return; }
            drawing = true;
            Sounds.Play(Noise.BowDraw, 0.7f);
        }

        void LetGo()
        {
            drawing = byCode = false;
            if (draw < 0.3f) return; // changed his mind
            Arrows--;
            float power = Mathf.SmoothStep(0, 1, draw), pace = Mathf.Lerp(16, bowIs.Number == 3 ? 58 : 46, power);
            Vector3 from = eye.position + eye.forward * 0.6f - eye.up * 0.07f, to = eye.position + eye.forward * 16;
            to += Random.insideUnitSphere * Mathf.Lerp(0.9f, 0.12f, draw);
            for (int i = 0; i < bowIs.Balls && Volley.Instance != null; i++)
            {
                Vector3 aside = eye.right * ((i - (bowIs.Balls - 1) * 0.5f) * 2);
                Volley.Instance.Shoot(from + aside * 0.05f, Volley.Aim(from + aside * 0.05f, to + aside * (bowIs.Spread * 16), pace), Mathf.Lerp(12, 50, power) * Renown.Might * bowIs.Might, true, bowIs.Reels > 0 && draw >= 0.9f);
            }
            Creature.Heard(eye.position, 6);
            twang = 1;
            nocked = 0;
            Shake(new Vector3(-0.5f, 0.4f, 0));
        }

        void Fire()
        {
            if (!Ready || Loaded < 1 || Time.time < nextShotAt) return;
            if (Shots <= 0) { CommandScreen.Say("No powder. The next shot comes " + In((1 - NextShot) * ShotEvery)); return; }
            Shots--;
            nextShotAt = Time.time + 0.32f;
            if (--chamber <= 0 || Shots <= 0) { Loaded = 0; chamber = gunIs.Shots; }
            recoil = 1;
            Vector3 to = eye.forward + Random.insideUnitSphere * Mathf.Lerp(0.022f, 0.004f, aim);
            // From the eye, so that it strikes what he looks at; flash and smoke come from the muzzle.
            Vector3 muzzle = eye.position + eye.forward * 0.75f + eye.right * (0.12f * (1 - aim)) - eye.up * 0.12f;
            var volley = Volley.Instance;
            if (volley != null) volley.Fire(muzzle, to, 120 * Renown.Might * gunIs.Might, true);
            if (volley != null && gunIs.Reels > 0 && volley.Met != null) Guard.Reels(volley.Met, eye.position, gunIs.Reels);
            for (int i = 1; i < gunIs.Balls && volley != null; i++) volley.Fire(muzzle, to + Random.insideUnitSphere * (gunIs.Spread * (1 - 0.35f * aim)), 120 * Renown.Might * gunIs.Might, true, true);
            Creature.Heard(eye.position, 45);
            Shake(new Vector3(-5, Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
        }

        static void Shake(Vector3 degrees) { if (Sword.Instance != null) { Sword.Instance.Kick(degrees); Sword.Instance.Wake(); } }

        // ---- Moving

        void Show(Weapon what)
        {
            held = what;
            bow.gameObject.SetActive(what == Weapon.Bow);
            gun.gameObject.SetActive(what == Weapon.Gun);
            armLeft.gameObject.SetActive(what != Weapon.Sword);
            armRight.gameObject.SetActive(what != Weapon.Sword);
        }

        static float Soft(float t) => t * t * (3 - 2 * t);

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0) return;
            Restock(Time.deltaTime);
            bool down = !Able || wheelBefore || Aside, sword = held == Weapon.Sword;
            shown = Mathf.MoveTowards(shown, held == Weapon && !down ? 1 : 0, dt / SwapTime);
            if (held != Weapon && shown <= 0)
            {
                Show(Weapon);
                at = new Vector3(0, -0.8f, 0.4f);
                if (Weapon == Weapon.Sword && Sword.Instance != null) Sword.Instance.Drawn = Able;
            }

            bool aims = !sword && Ready && !down && Controls.Held(Act.Guard);
            aim = Mathf.MoveTowards(aim, aims ? 1 : 0, dt * 5);
            if (view != null) { float to = wide * (1 - 0.26f * Soft(aim) - (held == Weapon.Bow ? 0.06f * draw : 0)); if (Mathf.Abs(view.fieldOfView - to) > 0.01f) view.fieldOfView = to; }
            draw = Mathf.MoveTowards(draw, drawing ? 1 : 0, dt * Brews.Hands / (drawing ? DrawTime / bowIs.Haste : 0.05f));
            if (byCode && draw >= 1) LetGo();
            twang = Mathf.MoveTowards(twang, 0, dt * 3.5f);
            recoil = Mathf.MoveTowards(recoil, 0, dt * 2.6f);
            if (nocked < 1 && Arrows > 0) nocked = Mathf.MoveTowards(nocked, 1, dt / 0.55f);
            if (Loaded < 1 && held == Weapon.Gun && shown >= 1 && Shots > 0)
            {
                float before = Loaded;
                Loaded = Mathf.MoveTowards(Loaded, 1, dt * Renown.Might * Brews.Hands * gunIs.Haste / LoadTime);
                if (before < 0.16f && Loaded >= 0.16f) Sounds.Play(Noise.GunLoad, 0.8f);
            }
            if (held == Weapon.Bow) MoveBow(dt); else if (held == Weapon.Gun) MoveGun(dt);
        }

        /// Follows softly and hangs on the steps and turns of the sword arm.
        void Follow(Transform what, Vector3 to, Quaternion turn, float dt)
        {
            float k = 1 - Mathf.Exp(-14 * dt), low = 1 - Soft(shown);
            to += new Vector3(0, -0.75f * low, -0.1f * low);
            at = Vector3.Lerp(at, to, k);
            way = Quaternion.Slerp(way, turn, k);
            Vector3 drift = Vector3.zero;
            var give = Quaternion.identity;
            if (Sword.Instance != null) Sword.Instance.Hang(1 - 0.75f * Mathf.Max(aim, draw), out drift, out give);
            what.SetLocalPositionAndRotation(at + drift, give * way);
        }

        void MoveBow(float dt)
        {
            float d = Soft(draw), tremble = draw >= 1 ? Mathf.Sin(Time.time * 31) * 0.0012f : 0;
            Follow(bow, Vector3.Lerp(Vector3.Lerp(new Vector3(-0.2f, -0.27f, 0.62f), new Vector3(0.015f, -0.13f, 0.84f), d), new Vector3(0.012f, -0.1f, 0.84f), aim * d) + new Vector3(tremble, tremble, 0),
                Quaternion.Euler(Mathf.Lerp(8, -13, d), Mathf.Lerp(16, -19, d), Mathf.Lerp(-38, -20, d)), dt);
            float back = bent + 0.012f + Pull * d - 0.03f * twang * Mathf.Sin(twang * 40);
            var nock = new Vector3(0.004f, 0.02f, -back);
            Stretch(cordUp, new Vector3(0, limb * 0.985f, -bent + 0.05f), nock);
            Stretch(cordLow, new Vector3(0, -limb * 0.985f, -bent + 0.05f), nock);
            bool has = Arrows > 0 && nocked > 0.45f;
            if (arrow.gameObject.activeSelf != has) arrow.gameObject.SetActive(has);
            float fetch = 1 - Soft(Mathf.InverseLerp(0.45f, 1, nocked)); // the next arrow comes from below
            arrow.SetLocalPositionAndRotation(nock + new Vector3(0.018f, 0.012f - 0.25f * fetch, 0.4f), Quaternion.Euler(-25 * fetch, 0, 0));
            float rest = 1 - Mathf.Clamp01(draw * 6), reach = Mathf.Sin(nocked * Mathf.PI) * rest;
            pullHand.SetLocalPositionAndRotation(nock + new Vector3(0.02f + 0.07f * rest, -0.03f - 0.06f * rest - 0.4f * reach, -0.03f - 0.05f * rest), Quaternion.LookRotation(new Vector3(0.12f, 1, 0), new Vector3(-0.25f, 0, 1)));
            Arm(armLeft, bowHand, true, new Vector3(-0.44f, -0.6f, 0.12f));
            Arm(armRight, pullHand, false, new Vector3(0.62f, -0.5f, -0.05f));
        }

        void MoveGun(float dt)
        {
            float load = Loaded < 1 && Shots > 0 ? Mathf.Sin(Mathf.Clamp01(Mathf.Min(Loaded * 7, (1 - Loaded) * 7)) * Mathf.PI * 0.5f) : 0, a = Soft(aim) * (1 - load), k = recoil * recoil;
            Vector3 rest = Vector3.Lerp(new Vector3(0.17f, -0.2f, 0.42f), new Vector3(0, -0.1f, 0.56f), a);
            Follow(gun, Vector3.Lerp(rest, new Vector3(0.12f, -0.42f, 0.5f), load) + new Vector3(0, 0.03f * k, -0.13f * k), Quaternion.Slerp(Quaternion.Euler(-1 - 9 * k, Mathf.Lerp(-5, 0, a), Mathf.Lerp(3, 0, a)), Quaternion.Euler(-62, -24, 6), load), dt);
            // The left hand holds the barrel, or rams the ball down.
            float ram = load * (0.5f + 0.5f * Mathf.Sin(Loaded * LoadTime * 8.5f));
            foreHand.SetLocalPositionAndRotation(Vector3.Lerp(new Vector3(0, -0.014f, 0.34f), new Vector3(0, 0.02f, barrel - 0.03f + 0.13f * ram), load), Quaternion.LookRotation(Vector3.forward, Vector3.right));
            Arm(armRight, gunHand, false, new Vector3(0.46f, -0.6f - 0.35f * a, 0.02f + 0.14f * a));
            Arm(armLeft, foreHand, true, new Vector3(-0.42f, -0.62f, 0.2f));
        }

        static void Stretch(Transform cord, Vector3 from, Vector3 to)
        {
            Vector3 along = to - from;
            cord.SetLocalPositionAndRotation(from, Quaternion.LookRotation(along));
            cord.localScale = new Vector3(1, 1, along.magnitude);
        }

        /// From the wrist to an elbow outside the picture.
        void Arm(Transform arm, Transform hand, bool left, Vector3 elbow)
        {
            Vector3 offset = SwordShape.Wrist, back = new Vector3(-1, 0.3f, 0);
            if (left) { offset.x = -offset.x; back.x = 1; }
            Vector3 wrist = transform.InverseTransformPoint(hand.TransformPoint(offset));
            arm.SetLocalPositionAndRotation(wrist, Quaternion.LookRotation(elbow - wrist, transform.InverseTransformDirection(hand.TransformDirection(back))));
        }
    }
}
