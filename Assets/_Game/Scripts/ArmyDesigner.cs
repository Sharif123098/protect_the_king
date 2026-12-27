using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Where the player draws up his escort. He sees the real men from above, takes one with mouse or finger and puts him where he wants him.
    /// It works on a copy of the plan; only "Done" hands it to ArmyPlan. MenuScreen moves the camera to the View it asks for.
    public sealed partial class ArmyDesigner : MonoBehaviour
    {
        const float Room = 0.95f, HorseRoom = 1.6f, TorchReach = 8.5f, LanternReach = 4.5f, LampReach = 6; // metres
        const float High = 40, Closest = 2.8f; // metres to the camera, and how many times nearer it may come
        const int Steps = 40; // to undo

        /// One man of the pool with everything that is drawn for him.
        sealed class Mark
        {
            public MenuMan Man;
            public GameObject Disc, Light;
            public RectTransform Tag;
            public Vector2 At;
        }

        sealed class Number { public RectTransform Tag; public Vector3 At; }

        Camera eye;
        Material lines;
        Sprite[] faces; // a picture of each kind
        Mark[] pool;
        readonly int[] first = new int[ArmyPlan.Kinds]; // where a kind begins in the pool
        readonly List<ArmyPlan.Place> plan = new List<ArmyPlan.Place>();
        readonly List<Mark> marks = new List<Mark>(); // the man for each place of the plan
        readonly List<ArmyPlan.Place[]> before = new List<ArmyPlan.Place[]>();
        readonly List<Number> numbers = new List<Number>();
        readonly List<Mesh> meshes = new List<Mesh>();
        Transform ground;
        GameObject ringed, ahead, aside;
        Action closed;
        int chosen = -1;
        bool open, changed, sure, stale = true;

        // The view: what it looks at, and how much nearer than usual.
        Vector2 look, lookNow;
        float zoom = 1, zoomNow = 1;
        Vector3 eyeWas;

        public bool Open => open;
        internal Vector3 Focus => new Vector3(lookNow.x, 0, lookNow.y);
        internal float Away => High / zoomNow;

        static Vector2 Middle => new Vector2(0, -0.3f);

        internal void Setup(Camera eye, MenuMan[] men, Material lines, Sprite[] faces, Action closed)
        {
            this.faces = faces ?? new Sprite[0];
            this.eye = eye;
            this.lines = lines;
            this.closed = closed;
            pool = new Mark[men.Length];
            for (int i = 0; i < men.Length; i++) pool[i] = new Mark { Man = men[i] };
            for (int kind = 0, at = 0; kind < ArmyPlan.Kinds; at += ArmyPlan.Most[kind++]) first[kind] = at;
            look = lookNow = Middle;
            Take(ArmyPlan.Now);
            Muster(true);
        }

        internal void Begin()
        {
            if (ground == null) { BuildGround(); BuildScreen(); BuildFilms(); Films.Changed += OnFilms; }
            Take(ArmyPlan.Now);
            before.Clear();
            changed = sure = false;
            Pick(-1);
            look = lookNow = Middle;
            zoom = zoomNow = 1;
            open = stale = true;
            ground.gameObject.SetActive(true);
            Muster(false);
            Turn(0);
            Tell("");
            Films.Prepare(); // so that nobody has to wait for one
        }

        void Close()
        {
            open = false;
            Pick(-1);
            closed();
        }

        /// How much of the signs and panels can be seen, 0 to 1.
        internal void Show(float share)
        {
            if (screen == null) return;
            fade.alpha = share;
            fade.interactable = fade.blocksRaycasts = open && share > 0.6f;
            bool seen = share > 0;
            if (screen.enabled != seen) { screen.enabled = seen; stale = true; }
            if (ground.gameObject.activeSelf != seen) ground.gameObject.SetActive(seen);
        }

        void OnDestroy()
        {
            Films.Changed -= OnFilms;
            foreach (var mesh in meshes) Destroy(mesh);
            MenuKit.Drop(film);
            MenuKit.Drop(bolt);
            if (joy != null) Destroy(joy);
        }

        // ---- The plan

        void Take(ArmyPlan.Place[] from) { plan.Clear(); plan.AddRange(from); }

        /// Remembers how it is now, before something changes.
        void Remember()
        {
            if (before.Count == Steps) before.RemoveAt(0);
            before.Add(plan.ToArray());
            changed = true;
            sure = false;
        }

        void Undo()
        {
            if (before.Count == 0) return;
            Take(before[before.Count - 1]);
            before.RemoveAt(before.Count - 1);
            Pick(-1);
            Muster(false);
        }

        void Mirror()
        {
            Remember();
            for (int i = 0; i < plan.Count; i++) plan[i] = new ArmyPlan.Place(plan[i].duty, -plan[i].right, plan[i].ahead);
            Muster(false);
            Pick(chosen);
        }

        void Use(Ready ready)
        {
            Remember();
            Take(ready.Plan());
            Pick(-1);
            Muster(false);
            Tell(ready.Words);
        }

        /// Gives every place of the plan its man, as the world will do it: the first of a kind gets the first place of his kind.
        void Muster(bool atOnce)
        {
            marks.Clear();
            var called = new int[ArmyPlan.Kinds];
            foreach (var place in plan)
            {
                var mark = pool[first[(int)place.duty] + called[(int)place.duty]++];
                mark.At = place.At;
                if (atOnce) mark.Man.Place(place.At); else mark.Man.Go(place.At);
                marks.Add(mark);
            }
            foreach (var mark in pool)
            {
                bool serves = marks.Contains(mark);
                if (!serves) { if (atOnce) mark.Man.Hide(); else mark.Man.Leave(); }
                if (mark.Disc == null) continue;
                mark.Disc.SetActive(serves);
                if (mark.Light != null) mark.Light.SetActive(serves);
                mark.Tag.gameObject.SetActive(serves);
                if (serves) Lay(mark);
            }
            if (screen != null) Write();
        }

        void Lay(Mark mark)
        {
            mark.Disc.transform.localPosition = new Vector3(mark.At.x, 0.05f, mark.At.y);
            if (mark.Light != null) mark.Light.transform.localPosition = new Vector3(mark.At.x, 0.04f, mark.At.y);
            stale = true;
        }

        void More(int kind)
        {
            var duty = (Duty)kind;
            if (ArmyPlan.Count(plan, duty) >= ArmyPlan.Most[kind] || !Unlocks.Open(duty)) return;
            if (plan.Count >= ArmyPlan.Slots)
            {
                Tell("All " + ArmyPlan.Slots + " places are taken. Send somebody away with -" + (Unlocks.MoreSlots ? ", or win one more place with a short film." : "."));
                Sounds.Play(Noise.ShieldBlock, 0.3f);
                return;
            }
            Remember();
            plan.Add(new ArmyPlan.Place(duty, 0, 0));
            int i = plan.Count - 1;
            Vector2 at = Free(i, kinds[kind].Usual);
            plan[i] = new ArmyPlan.Place(duty, at.x, at.y);
            Muster(false);
            Pick(i);
        }

        void Fewer(int kind)
        {
            int last = plan.FindLastIndex(p => (int)p.duty == kind);
            if (last < 0) return;
            Remember();
            // Of the same kind as the chosen one: then his place is given up. The last of them takes over, so that the others stay where they are.
            if (chosen >= 0 && (int)plan[chosen].duty == kind) plan[chosen] = plan[last];
            plan.RemoveAt(last);
            Pick(-1);
            Muster(false);
        }

        /// The nearest free place around another.
        Vector2 Free(int man, Vector2 wish)
        {
            if (Crowd(man, new Vector2(-wish.x, wish.y)) < Crowd(man, wish)) wish.x = -wish.x; // on the side with fewer men
            for (int i = 0; i < 260; i++)
            {
                float turn = i * 2.4f, far = 0.55f * Mathf.Sqrt(i);
                Vector2 at = Rounded(ArmyPlan.Allowed(wish + new Vector2(Mathf.Sin(turn), Mathf.Cos(turn)) * far));
                if (Fits(man, at)) return at;
            }
            return ArmyPlan.Allowed(wish);
        }

        /// How many stand close to a place.
        int Crowd(int man, Vector2 at)
        {
            int near = 0;
            for (int i = 0; i < plan.Count; i++) if (i != man && (plan[i].At - at).sqrMagnitude < 7) near++;
            return near;
        }

        /// The plan is kept in tenths of a metre.
        static Vector2 Rounded(Vector2 at) => new Vector2(Mathf.Round(at.x * 10) / 10, Mathf.Round(at.y * 10) / 10);

        float Between(int a, int b) => plan[a].duty == Duty.Rider || plan[b].duty == Duty.Rider ? HorseRoom : Room;

        bool Fits(int man, Vector2 at)
        {
            for (int i = 0; i < plan.Count; i++) if (i != man && (plan[i].At - at).sqrMagnitude < Between(i, man) * Between(i, man)) return false;
            return true;
        }

        /// Puts a man as near to a place as carriage, field and comrades allow.
        void Put(int man, Vector2 wish)
        {
            Vector2 at = ArmyPlan.Allowed(wish);
            for (int tries = 0; tries < 6 && !Fits(man, at); tries++)
            {
                for (int i = 0; i < plan.Count; i++)
                {
                    if (i == man) continue;
                    Vector2 off = at - plan[i].At;
                    float near = off.magnitude, room = Between(i, man) + 0.01f;
                    if (near < room) at = plan[i].At + (near > 0.01f ? off / near : Vector2.right) * room;
                }
                at = ArmyPlan.Allowed(at);
            }
            at = Rounded(at);
            if (!Fits(man, at) && !Fits(man, at = Free(man, at)) || at == plan[man].At) return;
            plan[man] = new ArmyPlan.Place(plan[man].duty, at.x, at.y);
            var mark = marks[man];
            mark.At = at;
            mark.Man.Go(at, true);
            Lay(mark);
            Point();
        }

        // ---- The chosen man

        void Pick(int man)
        {
            chosen = man >= 0 && man < plan.Count ? man : -1;
            if (ringed == null) return;
            bool any = chosen >= 0;
            ringed.SetActive(any); ahead.SetActive(any); aside.SetActive(any);
            if (any) Point(); else Tell("");
        }

        /// Ring, lines and words for him. The lines go the way the words say: so far ahead, and then so far to the side.
        void Point()
        {
            if (chosen < 0) return;
            var place = plan[chosen];
            Vector2 at = place.At, knee = new Vector2(0, at.y);
            ringed.transform.localPosition = new Vector3(at.x, 0.07f, at.y);
            Stretch(ahead, Vector2.zero, knee);
            Stretch(aside, knee, at);
            Tell(ArmyPlan.NameOf(place.duty, marks[chosen].Man.Number) + ", " + ArmyPlan.KindOf(place.duty) + ":  " + Where(at));
        }

        static void Stretch(GameObject line, Vector2 from, Vector2 to)
        {
            Vector2 way = to - from;
            line.transform.localPosition = new Vector3(from.x, 0.06f, from.y);
            if (way.sqrMagnitude > 0.0001f) line.transform.localRotation = Quaternion.LookRotation(new Vector3(way.x, 0, way.y));
            line.transform.localScale = new Vector3(1, 1, way.magnitude);
        }

        /// "10.2 m ahead, 1.3 m to the left of the carriage"
        static string Where(Vector2 at)
        {
            string along = Mathf.Abs(at.y) < 0.05f ? "" : MenuKit.Number(Mathf.Abs(at.y)) + (at.y > 0 ? " m ahead" : " m behind"),
                across = Mathf.Abs(at.x) < 0.05f ? "" : MenuKit.Number(Mathf.Abs(at.x)) + " m to the " + (at.x < 0 ? "left" : "right") + " of the carriage";
            if (across.Length == 0) return along + (at.y > 0 ? " of the carriage" : " the carriage");
            return along.Length == 0 ? across : along + ", " + across;
        }

        // ---- Mouse, fingers and keys

        bool holds, drags, pans;
        Vector2 downAt, lastAt, grip;
        float spread;

        void Update()
        {
            if (!open) return;
            float dt = Time.unscaledDeltaTime, k = 1 - Mathf.Exp(-9 * dt);
            zoomNow = Mathf.Lerp(zoomNow, zoom, k);
            lookNow = Vector2.Lerp(lookNow, look, k);
            Rejoice(dt);
            if (Busy) { Answer(); holds = drags = pans = false; }
            else if (fade.interactable) { Hands(); Keys(dt); }
            if (chosen >= 0) ringed.transform.localScale = Vector3.one * (1.06f + 0.06f * Mathf.Sin(Time.unscaledTime * 4));
        }

        void Hands()
        {
            if (Input.touchCount > 1) { Pinch(); return; }
            spread = 0;
            bool touch = Input.touchCount == 1, down = touch || Input.GetMouseButton(0);
            Vector2 at = touch ? Input.GetTouch(0).position : (Vector2)Input.mousePosition;
            if (touch && Input.GetTouch(0).phase >= TouchPhase.Ended) down = false;
            if (!touch && Input.mouseScrollDelta.y != 0 && !OnPanel(at)) Nearer(Mathf.Pow(1.14f, Input.mouseScrollDelta.y), at);
            if (!down) { Drop(); return; }
            if (!holds)
            {
                if (touch ? Input.GetTouch(0).phase != TouchPhase.Began : !Input.GetMouseButtonDown(0)) return;
                if (OnPanel(at)) return;
                holds = true;
                downAt = lastAt = at;
                int man = Under(at);
                Pick(man);
                pans = man < 0;
                if (man >= 0) { grip = plan[man].At - Ground(at); marks[man].Man.Play(Gesture.Salute); }
                return;
            }
            if (pans)
            {
                if (zoom > 1.01f) { look = Kept(look + Ground(lastAt) - Ground(at)); lookNow = look; }
            }
            else if (chosen >= 0)
            {
                if (!drags && (at - downAt).magnitude > Screen.height * 0.006f) { drags = true; Remember(); Write(); }
                if (drags && at != lastAt) Put(chosen, Ground(at) + grip);
            }
            lastAt = at;
        }

        void Drop()
        {
            if (drags && chosen >= 0) { marks[chosen].Man.Play(Gesture.Nod); Sounds.Play(Noise.Step, 0.5f); }
            holds = drags = pans = false;
        }

        /// Two fingers draw the field nearer.
        void Pinch()
        {
            Drop();
            Vector2 a = Input.GetTouch(0).position, b = Input.GetTouch(1).position;
            float now = Mathf.Max(1, (a - b).magnitude);
            if (spread > 0) Nearer(now / spread, (a + b) / 2);
            spread = now;
        }

        /// What lies under the pointer stays there.
        void Nearer(float times, Vector2 pixel)
        {
            float to = Mathf.Clamp(zoom * times, 1, Closest);
            look += (Ground(pixel) - look) * (1 - zoom / to);
            zoom = to;
            look = Kept(look);
        }

        /// The whole field stays within reach, and comes back to the middle when it is seen from far.
        Vector2 Kept(Vector2 at)
        {
            float free = 1 - 1 / zoom;
            return new Vector2(Mathf.Clamp(at.x, -ArmyPlan.Wide * free, ArmyPlan.Wide * free), Mathf.Clamp(at.y, Mathf.Lerp(Middle.y, ArmyPlan.Back, free), Mathf.Lerp(Middle.y, ArmyPlan.Front, free)));
        }

        Vector2 Ground(Vector2 pixel)
        {
            var ray = eye.ScreenPointToRay(pixel);
            if (ray.direction.y > -0.05f) return look;
            Vector3 at = ray.origin - ray.direction * (ray.origin.y / ray.direction.y);
            return new Vector2(at.x, at.z);
        }

        /// The man whose feet or body are nearest to the pointer, or -1.
        int Under(Vector2 pixel)
        {
            int best = -1;
            float least = Screen.height * (Controls.Touch ? 0.06f : 0.04f);
            for (int i = 0; i < marks.Count; i++)
            {
                Vector2 home = marks[i].At, now = marks[i].Man.At;
                float d = Mathf.Min(Off(pixel, new Vector3(home.x, 0, home.y)), Off(pixel, new Vector3(now.x, 1, now.y)));
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        float Off(Vector2 pixel, Vector3 place) { Vector2 at = eye.WorldToScreenPoint(place); return (at - pixel).magnitude; }

        bool OnPanel(Vector2 pixel) => RectTransformUtility.RectangleContainsScreenPoint(left, pixel) || RectTransformUtility.RectangleContainsScreenPoint(right, pixel);

        Vector2 pushed;

        void Keys(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Back(); return; }
            if (holds) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { Done(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) Pick((chosen + 1) % Mathf.Max(1, plan.Count));
            if (Input.GetKeyDown(KeyCode.Z)) Undo();
            if (Input.GetKeyDown(KeyCode.M)) Mirror();
            if (chosen < 0) return;
            var way = new Vector2((Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.LeftArrow) ? 1 : 0), (Input.GetKey(KeyCode.UpArrow) ? 1 : 0) - (Input.GetKey(KeyCode.DownArrow) ? 1 : 0));
            if (way == Vector2.zero) { pushed = Vector2.zero; return; }
            if (pushed == Vector2.zero) { Remember(); Write(); pushed = plan[chosen].At; }
            pushed += way * (3 * dt);
            pushed = new Vector2(Mathf.Clamp(pushed.x, -ArmyPlan.Wide, ArmyPlan.Wide), Mathf.Clamp(pushed.y, ArmyPlan.Back, ArmyPlan.Front));
            Put(chosen, pushed);
        }

        void Done()
        {
            var made = plan.ToArray();
            if (!ArmyPlan.Set(made)) { Tell(ArmyPlan.Fault(made)); return; }
            foreach (var mark in marks) if (mark.Man.Duty != Duty.Rider) mark.Man.Play(UnityEngine.Random.value < 0.5f ? Gesture.Salute : Gesture.Cheer);
            Close();
        }

        /// Away without saving. Asks once if something would be lost.
        void Back()
        {
            if (changed && !sure) { sure = true; Write(); return; }
            Take(ArmyPlan.Now);
            Muster(false);
            Close();
        }

        // ---- What stands on the ground

        /// Names and numbers stay under what they belong to. Only when something has moved.
        void LateUpdate()
        {
            if (screen == null || !screen.enabled) return;
            if (eye.transform.position != eyeWas) { eyeWas = eye.transform.position; stale = true; }
            if (!stale) return;
            stale = false;
            foreach (var mark in marks) Hang(mark.Tag, new Vector3(mark.At.x, 0, mark.At.y - (mark.Man.Duty == Duty.Rider ? 1.45f : 1.05f)));
            foreach (var number in numbers) Hang(number.Tag, number.At);
        }

        void Hang(RectTransform tag, Vector3 place)
        {
            Vector3 at = eye.WorldToScreenPoint(place);
            tag.anchoredPosition = at.z > 0 ? new Vector2(at.x, at.y) / screen.scaleFactor : new Vector2(-999, 0);
        }

        GameObject Sign(string name, Mesh mesh, float up, int order)
        {
            if (!meshes.Contains(mesh)) meshes.Add(mesh);
            var sign = new GameObject(name);
            sign.transform.SetParent(ground, false);
            sign.transform.localPosition = Vector3.up * up;
            sign.AddComponent<MeshFilter>().sharedMesh = mesh;
            var drawn = sign.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = lines;
            drawn.sortingOrder = order;
            drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            return sign;
        }

        static Color Thin(Color colour, float alpha) { colour.a = alpha; return colour; }

        void BuildGround()
        {
            ground = new GameObject("Signs on the Ground").transform;
            ground.SetParent(transform, false);
            var field = new Rect(-ArmyPlan.Wide, ArmyPlan.Back, ArmyPlan.Wide * 2, ArmyPlan.Front - ArmyPlan.Back);
            Color ring = Thin(MenuKit.Bone, 0.3f), faint = Thin(MenuKit.Bone, 0.13f), edge = Thin(MenuKit.Gold, 0.4f);
            var signs = new MenuShape();
            for (int r = 5; r <= 30; r += 5) signs.Circle(r, r % 10 == 0 ? 0.09f : 0.06f, ring, field);
            signs.Line(new Vector2(0, field.yMin), new Vector2(0, field.yMax), 0.05f, faint).Line(new Vector2(field.xMin, 0), new Vector2(field.xMax, 0), 0.05f, faint);
            Vector2 a = field.min, c = field.max, b = new Vector2(a.x, c.y), d = new Vector2(c.x, a.y);
            signs.Line(a, b, 0.07f, edge).Line(b, c, 0.07f, edge).Line(c, d, 0.07f, edge).Line(d, a, 0.07f, edge);
            float beside = ArmyPlan.Wide + 1.8f;
            signs.Arrow(new Vector2(beside, 2), new Vector2(beside, 11), 0.5f, Thin(MenuKit.Gold, 0.65f)).Arrow(new Vector2(-beside, 2), new Vector2(-beside, 11), 0.5f, Thin(MenuKit.Gold, 0.65f));
            Sign("Field", signs.Finish("Field"), 0.03f, 1);

            Color warm = new Color(1, 0.62f, 0.26f);
            Mesh Pool(string name, float reach, float strong) => new MenuShape().Band(0, reach * 0.7f, Thin(warm, strong), Thin(warm, strong * 0.65f), 48).Band(reach * 0.7f, reach, Thin(warm, strong * 0.65f), Thin(warm, 0), 48)
                .Band(reach * 0.965f, reach, Thin(warm, 0), Thin(warm, strong * 1.6f), 48).Finish(name);
            Mesh torch = Pool("Torchlight", TorchReach, 0.13f), lantern = Pool("Lanternlight", LanternReach, 0.1f);
            Sign("Lamp of the Carriage", Pool("Lamplight", LampReach, 0.1f), 0.04f, 0).transform.localPosition = new Vector3(CartBody.Lamp.x, 0.04f, CartBody.Lamp.z + 0.9f);
            var discs = new Mesh[ArmyPlan.Kinds];
            for (int i = 0; i < discs.Length; i++)
            {
                float size = (Duty)i == Duty.Rider ? 0.95f : 0.6f;
                Color colour = kinds[i].Colour;
                discs[i] = new MenuShape().Band(0, size * 0.86f, Thin(colour, 0.3f), Thin(colour, 0.45f)).Band(size * 0.86f, size, Thin(colour, 1), Thin(colour, 1)).Finish(kinds[i].Short);
            }
            foreach (var mark in pool)
            {
                var duty = mark.Man.Duty;
                mark.Disc = Sign("Place", discs[(int)duty], 0.05f, 2);
                if (duty == Duty.Torch || duty == Duty.Scout) mark.Light = Sign("Light", duty == Duty.Torch ? torch : lantern, 0.04f, 0);
            }
            ringed = Sign("Chosen", new MenuShape().Band(0.75f, 0.87f, Color.white, Color.white).Band(0.87f, 1.25f, new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0)).Finish("Chosen"), 0.07f, 4);
            var line = new MenuShape().Line(Vector2.zero, Vector2.up, 0.11f, Thin(MenuKit.Gold, 0.95f)).Finish("Line");
            ahead = Sign("Ahead", line, 0.06f, 3);
            aside = Sign("Aside", line, 0.06f, 3);
        }
    }
}
