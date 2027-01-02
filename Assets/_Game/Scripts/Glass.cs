using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The buttons on the glass of a phone. The left thumb walks on a stick that always stays in its corner; pushed far ahead he runs.
    /// The right thumb looks around on the free glass, and also while it holds a button, so that a bow is drawn and aimed with one thumb.
    /// It only presses the buttons of Controls; nothing else in the game knows about fingers.
    [DefaultExecutionOrder(-1100)]
    public sealed partial class Glass : MonoBehaviour
    {
        const float High = 720, StickReach = 78, StickField = 2.4f, RunAt = 1.12f, Taught = 45;
        const int Fingers = 10;

        static readonly Color Bone = new Color(0.86f, 0.84f, 0.78f), Gold = new Color(0.92f, 0.72f, 0.36f), Night = new Color(0.02f, 0.03f, 0.045f, 0.42f);

        enum Part { None, Stick, Look, Strike, Guard, Jump, Sneak, Swap, Use, Wheel, Order, Pause, Menu, Heal, Brew, Plan, Slow }

        sealed class Button
        {
            public Part Part;
            public Act Act;
            public RectTransform Place;
            public Image Back, Sign, Rim;
            public Text Word;
            public Vector2 Middle; // in units of the canvas, from the lower left corner
            public float Size, Shown = -1, Lit, Drawn;
            public bool On = true, Pressed;
        }

        struct Finger { public Part On; public Vector2 At, From; public float Way; }

        /// A finger made by a test: number, where (0 to 1 of the screen), and whether it still touches.
        public static readonly Vector3[] Fakes = new Vector3[3];

        public static Glass Instance { get; private set; }

        readonly Finger[] fingers = new Finger[Fingers];
        readonly bool[] touched = new bool[Fingers];
        Button[] buttons;
        Button strike, guard, jump, sneak, swap, use, wheel, order, pause, brew, plan, slow;
        Canvas canvas, menuCanvas;
        RectTransform root, stickBase, stickTop;
        CanvasGroup stickFade;
        Image stickRing;
        Text teach;
        Rect safe;
        Vector2 size;
        Vector2Int screen;
        float began, unit = 1, flick, assistUntil;
        bool aims, sneaks, menuOpen, wheelByDrag;
        Weapon weapon;
        Font font;
        Sprite disc, ring, thin;
        Sprite[] arms;
        Texture2D[] painted = new Texture2D[24];
        int paintedCount;

        /// Made by the screen of the commander when the game runs on a phone.
        public static void Make()
        {
            if (Instance != null) return;
            new GameObject("Glass").AddComponent<Glass>();
        }

        void Awake()
        {
            Instance = this;
            Input.multiTouchEnabled = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            began = Time.unscaledTime;
            Build();
            Lay();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Release();
            for (int i = 0; i < paintedCount; i++) Destroy(painted[i]);
            if (menuOpen) { Time.timeScale = 1; AudioListener.pause = false; }
        }

        void OnApplicationPause(bool away) { if (away && !Journey.Over && canvas != null) OpenMenu(true); }
        void OnApplicationFocus(bool here) { if (!here) Release(); }

        // ---- Fingers

        void Release()
        {
            for (int i = 0; i < Fingers; i++) { fingers[i].On = Part.None; touched[i] = false; }
            if (buttons != null) foreach (var b in buttons) { b.Pressed = false; Controls.Press(b.Act, false); }
            Controls.Press(Act.Run, false); Controls.Press(Act.Faster, false); Controls.Press(Act.Slower, false); Controls.Press(Act.Confirm, false); Controls.Press(Act.Heal, false);
            Controls.PadMove = Controls.PadLook = Vector2.zero;
        }

        void Update()
        {
            if (screen.x != Screen.width || screen.y != Screen.height || safe != Screen.safeArea) Lay();
            Controls.PadLook = Vector2.zero;
            for (int i = 0; i < Fingers; i++) touched[i] = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.fingerId >= Fingers || t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                Feel(t.fingerId, t.position);
            }
#if UNITY_EDITOR
            if (Input.touchCount == 0 && Input.GetMouseButton(0)) Feel(0, Input.mousePosition);
#endif
            for (int i = 0; i < Fakes.Length; i++) if (Fakes[i].z > 0) Feel(Fingers - 1 - i, new Vector2(Fakes[i].x * Screen.width, Fakes[i].y * Screen.height));
            for (int i = 0; i < Fingers; i++) if (!touched[i] && fingers[i].On != Part.None) Lift(i);

            if (menuOpen) Spring();
            if (Input.GetKeyDown(KeyCode.Escape)) OpenMenu(!menuOpen); // the back button of the phone
            Controls.Press(Act.Confirm, Journey.Over && AnyFinger());
            Assist();
            Show();
        }

        bool AnyFinger() { for (int i = 0; i < Fingers; i++) if (touched[i] && !AdviceButton.Under(fingers[i].At * unit)) return true; return false; }

        void Feel(int id, Vector2 pixel)
        {
            touched[id] = true;
            ref var f = ref fingers[id];
            Vector2 at = pixel / unit;
            if (f.On == Part.None)
            {
                f = new Finger { At = at, From = at, On = Find(at) };
                if (Choices.Open) Choices.Tap(pixel);
                else if (menuOpen) Pick(at);
                else if (Story.Plays) Story.Instance.Tap(pixel);
                else Press(ref f);
                return;
            }
            Vector2 moved = at - f.At;
            f.At = at;
            f.Way += moved.magnitude;
            switch (f.On)
            {
                case Part.Stick: Stick(ref f); break;
                case Part.Wheel: Turn(f); break;
                case Part.Look: case Part.Strike: case Part.Guard: LookBy(moved); break;
            }
        }

        /// What lies under a new finger. Buttons are a little larger than they look; the stick may be missed by a thumb's width.
        Part Find(Vector2 at)
        {
            if (menuOpen || Journey.Over || Story.Plays || Choices.Open) return Part.Menu;
            if (Commander.Instance != null && Commander.Instance.WheelOpen) return Part.Wheel;
            if (WoundedCall.Hit(at * unit)) return Part.Heal;
            Button best = null;
            float closest = 1;
            foreach (var b in buttons)
            {
                if (!b.On) continue;
                float d = (at - b.Middle).magnitude / (b.Size * 0.5f + 12);
                if (d < closest) { closest = d; best = b; }
            }
            if (best != null) return best.Part;
            return (at - Rest).sqrMagnitude < StickReach * StickReach * StickField * StickField ? Part.Stick : Part.Look;
        }

        Button Of(Part part) { foreach (var b in buttons) if (b.Part == part) return b; return null; }

        void Press(ref Finger f)
        {
            switch (f.On)
            {
                case Part.Stick:
                    f.From = Rest; // the stick itself never moves
                    Stick(ref f);
                    return;
                case Part.Heal: Controls.Press(Act.Heal, true); return;
                case Part.Pause: OpenMenu(true); return;
                case Part.Sneak: sneaks = !sneaks; Controls.Press(Act.Sneak, sneaks); return;
                case Part.Guard when weapon != Weapon.Sword: aims = !aims; Controls.Press(Act.Guard, aims); return;
                case Part.Wheel:
                    var commander = Commander.Instance;
                    if (commander == null) return;
                    wheelByDrag = !commander.WheelOpen;
                    if (wheelByDrag) commander.OpenByTouch();
                    else if (commander.TouchGroup(f.At * unit)) f.On = Part.Menu; // a group was chosen, the wheel stays open
                    return;
                case Part.Look: case Part.Menu: case Part.None: return;
            }
            var b = Of(f.On);
            if (b == null) return;
            b.Pressed = true;
            Controls.Press(b.Act, true);
            if (f.On == Part.Strike) assistUntil = Time.time + 0.3f;
        }

        void Lift(int id)
        {
            var f = fingers[id];
            fingers[id].On = Part.None;
            switch (f.On)
            {
                case Part.Stick:
                    Controls.PadMove = Vector2.zero;
                    Controls.Press(Act.Run, false); Controls.Press(Act.Faster, false); Controls.Press(Act.Slower, false);
                    flick = 0;
                    return;
                case Part.Wheel:
                    var commander = Commander.Instance;
                    if (commander == null || !commander.WheelOpen) return;
                    // Dragged there and let go, or opened with a short tap: then the next tap on the wheel decides.
                    if (wheelByDrag && f.Way < 40) return;
                    commander.CloseByTouch();
                    return;
                case Part.Heal: Controls.Press(Act.Heal, false); return;
                case Part.Sneak: case Part.Pause: case Part.Look: case Part.Menu: return;
                case Part.Guard when weapon != Weapon.Sword: return;
            }
            var b = Of(f.On);
            if (b == null) return;
            b.Pressed = false;
            Controls.Press(b.Act, false);
        }

        void Stick(ref Finger f)
        {
            Vector2 off = (f.At - f.From) / StickReach;
            float far = off.magnitude;
            Vector2 move = far < 0.14f ? Vector2.zero : off / Mathf.Max(1, far);
            var cart = Cart.Instance;
            bool drives = cart != null && cart.Driving;
            Controls.PadMove = move;
            Controls.Press(Act.Run, !drives && far > RunAt && off.y > 0.55f * far);
            // On the driver's bench a push up or down is one gear.
            float to = drives ? off.y > 0.6f ? 1 : off.y < -0.6f ? -1 : Mathf.Abs(off.y) < 0.35f ? 0 : flick : 0;
            Controls.Press(Act.Faster, drives && to > 0 && flick <= 0);
            Controls.Press(Act.Slower, drives && to < 0 && flick >= 0);
            flick = to;
            stickTop.anchoredPosition = off / Mathf.Max(1, far / RunAt) * StickReach;
        }

        /// The wheel is picked by the direction of the thumb: from where it went down, or from the middle of the wheel.
        void Turn(Finger f)
        {
            var commander = Commander.Instance;
            if (commander == null || !commander.WheelOpen) return;
            Vector2 from = wheelByDrag ? f.From : size * 0.5f, off = f.At - from;
            commander.PointByTouch(off / (wheelByDrag ? 110 : 160));
        }

        void LookBy(Vector2 moved)
        {
            // The same way of the thumb turns equally far on every screen; quick strokes turn a little further.
            float quick = moved.magnitude / Mathf.Max(0.004f, Time.unscaledDeltaTime) / 1000;
            float turn = Phone.Feeling * 0.125f * (1 + Mathf.Min(0.5f, quick * 0.25f));
            if (Commander.Instance != null && Commander.Instance.Aimed != null) turn *= 0.62f; // finer near an enemy
            if (aims) turn *= 0.6f;
            Controls.PadLook += moved * turn;
        }

        /// Thumbs are less exact than a mouse: a stroke turns him to the enemy before him, and an aim is drawn gently to its goal.
        void Assist()
        {
            var commander = Commander.Instance;
            if (commander == null || commander.WheelOpen || Time.timeScale == 0 || Phone.Help <= 0) return;
            var aimed = commander.Aimed;
            var eye = Camera.main;
            if (aimed == null || eye == null) return;
            Vector3 to = aimed.Position + Vector3.up * 1.1f - eye.transform.position;
            float near = to.magnitude;
            bool blade = weapon == Weapon.Sword;
            if (blade ? near > 4 || Time.time > assistUntil : !strike.Pressed && !aims) return;
            Vector3 local = eye.transform.InverseTransformDirection(to);
            float aside = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, up = Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg;
            float most = (blade ? 110 : 16) * Phone.Help * Time.deltaTime;
            if (Mathf.Abs(aside) > (blade ? 40 : 9)) return;
            Controls.PadLook += new Vector2(Mathf.Clamp(aside, -most, most), blade ? 0 : Mathf.Clamp(up, -most, most) * 0.6f) * 0.5f;
        }

        // ---- What is shown

        void Show()
        {
            var arsenal = Arsenal.Instance;
            var cart = Cart.Instance;
            var commander = Commander.Instance;
            bool over = Journey.Over || Story.Plays, drives = cart != null && cart.Driving, seated = cart != null && cart.Seated, turning = commander != null && commander.WheelOpen, choosing = Choices.Open;
            if (arsenal != null && arsenal.Weapon != weapon)
            {
                weapon = arsenal.Weapon;
                aims = false;
                guard.Pressed = false;
                Controls.Press(Act.Guard, false);
                strike.Sign.sprite = arms[(int)weapon];
                guard.Sign.sprite = arms[weapon == Weapon.Sword ? 3 : 4];
                swap.Sign.sprite = arms[((int)weapon + 1) % 3];
            }
            if (sneaks && (over || seated)) { sneaks = false; Controls.Press(Act.Sneak, false); }
            bool plays = !over && !menuOpen && !turning && !choosing;
            strike.On = guard.On = swap.On = plays && !drives;
            jump.On = plays && !drives;
            sneak.On = plays && !seated;
            use.On = plays && (Prompts.Words != null || drives); // while driving the hand is the only way down
            wheel.On = order.On = plays;
            brew.On = plays && BrewBelt.Usable;
            plan.On = plays && CastlePlan.Usable;
            pause.On = !over && !menuOpen && !choosing;
            slow.On = plays;
            float dt = Time.unscaledDeltaTime, pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5);
            foreach (var b in buttons)
            {
                bool lit = b.Pressed || b == sneak && sneaks || b == guard && aims || b == slow && SlowMotion.On;
                b.Lit = Mathf.MoveTowards(b.Lit, lit ? 1 : b == use ? 0.35f + 0.35f * pulse : 0, dt * 9);
                float shown = Mathf.MoveTowards(Mathf.Max(0, b.Shown), b.On ? 1 : 0, dt * 7);
                float key = shown * 10 + b.Lit;
                if (shown == b.Shown && b.Drawn == key) continue;
                b.Shown = shown; b.Drawn = key;
                b.Back.color = Fade(Color.Lerp(Night, Gold * new Color(1, 1, 1, 0.45f), b.Lit), shown);
                b.Sign.color = Fade(Color.Lerp(new Color(Bone.r, Bone.g, Bone.b, 0.78f), Color.white, b.Lit), shown);
                b.Rim.color = Fade(Color.Lerp(new Color(Bone.r, Bone.g, Bone.b, 0.32f), Gold, b.Lit), shown);
                b.Place.localScale = Vector3.one * (0.85f + 0.15f * shown - (b.Pressed ? 0.05f : 0));
                if (b.Place.gameObject.activeSelf != shown > 0) b.Place.gameObject.SetActive(shown > 0);
            }
            bool walks = false;
            foreach (var f in fingers) walks |= f.On == Part.Stick;
            if (!walks) { stickTop.anchoredPosition = Vector2.MoveTowards(stickTop.anchoredPosition, Vector2.zero, dt * 900); }
            float stick = !plays ? 0 : walks ? 1 : 0.6f;
            if (stickFade.alpha != stick) stickFade.alpha = Mathf.MoveTowards(stickFade.alpha, stick, dt * 5);
            stickRing.color = Controls.Held(Act.Run) ? Gold : new Color(Bone.r, Bone.g, Bone.b, 0.5f);
            bool teaches = plays && Time.unscaledTime < began + Taught && Journey.Began == 0;
            if (teach.enabled != teaches)
            {
                teach.enabled = teaches;
                foreach (var b in buttons) if (b.Word != null) b.Word.enabled = teaches;
            }
        }

        static Color Fade(Color c, float by) { c.a *= by; return c; }

        Vector2 Rest => new Vector2(safe.xMin / unit + 150, 150);

        // ---- Building it

        /// Places everything inside the part of the screen without holes and round corners.
        void Lay()
        {
            screen = new Vector2Int(Screen.width, Screen.height);
            safe = Screen.safeArea;
            unit = Screen.height / High;
            size = new Vector2(Screen.width / unit, High);
            float right = safe.xMax / unit, top = safe.yMax / unit, low = safe.yMin / unit;
            foreach (var b in buttons)
            {
                Vector2 off = b.Part switch
                {
                    Part.Strike => new Vector2(130, 135), Part.Guard => new Vector2(282, 96), Part.Jump => new Vector2(82, 288), Part.Sneak => new Vector2(212, 262),
                    Part.Swap => new Vector2(398, 74), Part.Use => new Vector2(330, 236), Part.Brew => new Vector2(456, 156), Part.Plan => new Vector2(66, 392), Part.Wheel => new Vector2(168, High - 62), Part.Order => new Vector2(278, High - 62), _ => new Vector2(56, High - 52)
                };
                bool high = off.y > High / 2;
                b.Middle = b.Part == Part.Slow ? new Vector2(safe.xMin / unit + 66, low + 420) : new Vector2(right - off.x, high ? top - (High - off.y) : low + off.y); // that one is for the left thumb, above the stick
                b.Place.anchoredPosition = b.Middle;
            }
            stickBase.anchoredPosition = Rest;
        }

        void Build()
        {
            canvas = Layer("Buttons", 15, transform, out root);
            disc = Paint(96, p => 0.95f - p.magnitude);
            ring = Paint(128, p => 0.045f - Mathf.Abs(p.magnitude - 0.93f));
            thin = Paint(128, p => 0.02f - Mathf.Abs(p.magnitude - 0.95f));
            arms = new[] { Sign("0,-0.05,0.5,0.62 0.5,0.62,0.62,0.86 0.62,0.86,0.36,0.72 0.36,0.72,-0.1,0.08 -0.42,0.1,0.1,-0.36 -0.2,-0.12,-0.62,-0.62"), // sword
                Sign("-0.3,0.85,0.25,0.45 0.25,0.45,0.42,0 0.42,0,0.25,-0.45 0.25,-0.45,-0.3,-0.85 -0.3,0.85,-0.3,-0.85 -0.75,0,0.85,0 0.85,0,0.6,0.18 0.85,0,0.6,-0.18"), // bow
                Sign("-0.85,-0.3,-0.45,0.12 -0.45,0.12,0.9,0.28 -0.8,-0.42,-0.3,0 -0.3,0,0.4,0.1 -0.32,-0.02,-0.2,-0.3 -0.2,-0.3,0.02,-0.02 -0.3,0.32,-0.12,0.2"), // gun
                Sign("0,0.85,0.65,0.6 0.65,0.6,0.55,-0.2 0.55,-0.2,0,-0.85 0,-0.85,-0.55,-0.2 -0.55,-0.2,-0.65,0.6 -0.65,0.6,0,0.85 0,0.5,0,-0.45 -0.32,0.2,0.32,0.2"), // shield
                Sign("0,0.9,0,0.35 0,-0.9,0,-0.35 0.9,0,0.35,0 -0.9,0,-0.35,0 0.05,0,-0.05,0", 0.62f) }; // aim
            strike = Make(Part.Strike, Act.Strike, 150, arms[0], "strike");
            guard = Make(Part.Guard, Act.Guard, 104, arms[3], "block");
            jump = Make(Part.Jump, Act.Jump, 86, Sign("-0.55,0.05,0,0.6 0,0.6,0.55,0.05 -0.55,-0.5,0,0.05 0,0.05,0.55,-0.5"), "jump");
            sneak = Make(Part.Sneak, Act.Sneak, 86, Sign("-0.55,0.5,0,-0.05 0,-0.05,0.55,0.5 -0.7,-0.5,0.7,-0.5"), "sneak");
            swap = Make(Part.Swap, Act.Swap, 80, arms[1], "weapon");
            use = Make(Part.Use, Act.Use, 122, Sign("-0.35,-0.75,-0.6,-0.1 -0.6,-0.1,-0.42,0.02 -0.42,0.02,-0.22,-0.22 -0.22,-0.22,-0.3,0.5 -0.08,-0.1,-0.06,0.75 0.14,-0.1,0.18,0.68 0.32,-0.15,0.42,0.42 0.42,0.42,0.42,-0.4 0.42,-0.4,0.25,-0.75 0.25,-0.75,-0.35,-0.75"), null);
            wheel = Make(Part.Wheel, Act.Wheel, 90, Sign("0,0.9,0,0.45 0,-0.9,0,-0.45 0.9,0,0.45,0 -0.9,0,-0.45,0 0.64,0.64,0.36,0.36 -0.64,0.64,-0.36,0.36 0.64,-0.64,0.36,-0.36 -0.64,-0.64,-0.36,-0.36"), "orders");
            order = Make(Part.Order, Act.Order, 80, Sign("-0.45,-0.85,-0.45,0.85 -0.45,0.8,0.6,0.45 0.6,0.45,-0.45,0.1"), "attack, hold");
            pause = Make(Part.Pause, Act.Help, 66, Sign("-0.28,0.5,-0.28,-0.5 0.28,0.5,0.28,-0.5"), null);
            brew = Make(Part.Brew, Act.Brew, 80, MenuArt.Of(Crest.Flask), "potions");
            plan = Make(Part.Plan, Act.Plan, 74, Sign("-0.8,0.6,-0.3,0.8 -0.3,0.8,0.3,0.6 0.3,0.6,0.8,0.8 0.8,0.8,0.8,-0.6 0.8,-0.6,0.3,-0.8 0.3,-0.8,-0.3,-0.6 -0.3,-0.6,-0.8,-0.8 -0.8,-0.8,-0.8,0.6 -0.3,0.8,-0.3,-0.6 0.3,0.6,0.3,-0.8"), "plan");
            slow = Make(Part.Slow, Act.Slow, 82, Sign("-0.55,0.8,0.55,0.8 -0.55,-0.8,0.55,-0.8 -0.45,0.8,-0.45,0.5 0.45,0.8,0.45,0.5 -0.45,0.5,0.45,-0.5 0.45,0.5,-0.45,-0.5 -0.45,-0.5,-0.45,-0.8 0.45,-0.5,0.45,-0.8"), "slow motion"); // an hourglass
            buttons = new[] { strike, guard, jump, sneak, swap, use, wheel, order, pause, brew, plan, slow };

            stickBase = Box("Stick", root, new Vector2(StickReach * 2.3f, StickReach * 2.3f), ring, new Color(Bone.r, Bone.g, Bone.b, 0.5f), out stickRing);
            stickFade = stickBase.gameObject.AddComponent<CanvasGroup>();
            stickFade.alpha = 0;
            stickTop = Box("Thumb", stickBase, Vector2.one * 74, disc, new Color(Bone.r, Bone.g, Bone.b, 0.4f), out _);
            stickTop.anchorMin = stickTop.anchorMax = Vector2.one * 0.5f;
            teach = Word("Teach", stickBase, new Vector2(0, -118), 17, "walk    push far: run");
        }

        Button Make(Part part, Act act, float wide, Sprite sign, string word)
        {
            var b = new Button { Part = part, Act = act, Size = wide };
            b.Place = Box(part.ToString(), root, Vector2.one * wide, disc, Night, out b.Back);
            var rim = Box("Rim", b.Place, Vector2.one * wide, thin, new Color(Bone.r, Bone.g, Bone.b, 0.3f), out b.Rim);
            rim.anchorMin = rim.anchorMax = Vector2.one * 0.5f;
            var inside = Box("Sign", b.Place, Vector2.one * wide * 0.56f, sign, Bone, out b.Sign);
            inside.anchorMin = inside.anchorMax = Vector2.one * 0.5f;
            if (word != null) b.Word = Word("Word", b.Place, new Vector2(0, -wide * 0.5f - 11), 16, word);
            return b;
        }

        Text Word(string name, Transform parent, Vector2 at, int height, string words)
        {
            var text = new GameObject(name).AddComponent<Text>();
            var box = text.rectTransform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = Vector2.one * 0.5f;
            box.anchoredPosition = at;
            box.sizeDelta = new Vector2(240, 24);
            text.font = font; text.fontSize = height; text.alignment = TextAnchor.MiddleCenter; text.color = Bone; text.text = words; text.raycastTarget = false; text.enabled = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow; // or a tall line in a low box vanishes
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            return text;
        }

        static RectTransform Box(string name, Transform parent, Vector2 size, Sprite shape, Color colour, out Image image)
        {
            image = new GameObject(name).AddComponent<Image>();
            image.sprite = shape; image.color = colour; image.raycastTarget = false;
            var box = image.rectTransform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = Vector2.zero;
            box.pivot = Vector2.one * 0.5f;
            box.sizeDelta = size;
            return box;
        }

        static Canvas Layer(string name, int order, Transform parent, out RectTransform root)
        {
            var layer = new GameObject(name);
            layer.transform.SetParent(parent, false);
            var canvas = layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            var scaler = layer.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, High);
            scaler.matchWidthOrHeight = 1;
            root = (RectTransform)layer.transform;
            return canvas;
        }

        /// A sign drawn with strokes: x, y, x, y for each, from -1 to 1.
        Sprite Sign(string strokes, float round = 0)
        {
            var lines = strokes.Split(' ');
            var a = new Vector2[lines.Length];
            var b = new Vector2[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var n = System.Array.ConvertAll(lines[i].Split(','), s => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture));
                a[i] = new Vector2(n[0], n[1]);
                b[i] = new Vector2(n[2], n[3]);
            }
            return Paint(96, p =>
            {
                float d = round > 0 ? Mathf.Abs(p.magnitude - round) : 9;
                for (int i = 0; i < a.Length; i++)
                {
                    Vector2 way = b[i] - a[i];
                    d = Mathf.Min(d, (p - a[i] - way * Mathf.Clamp01(Vector2.Dot(p - a[i], way) / Mathf.Max(1e-4f, way.sqrMagnitude))).magnitude);
                }
                return 0.09f - d;
            });
        }

        /// inside: above zero where it is white, in halves of the picture.
        Sprite Paint(int wide, System.Func<Vector2, float> inside)
        {
            var picture = new Texture2D(wide, wide, TextureFormat.RGBA32, true) { name = "Sign", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[wide * wide];
            for (int y = 0; y < wide; y++)
                for (int x = 0; x < wide; x++)
                    pixels[y * wide + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(inside(new Vector2((x + 0.5f) * 2 / wide - 1, (y + 0.5f) * 2 / wide - 1)) * wide * 0.5f + 0.5f)));
            picture.SetPixels32(pixels);
            picture.Apply(true, true);
            painted[paintedCount++] = picture;
            return Sprite.Create(picture, new Rect(0, 0, wide, wide), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect);
        }
    }
}
