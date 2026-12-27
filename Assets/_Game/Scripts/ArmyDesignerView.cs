using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// How the player looks at his escort and takes hold of it: the view turns all the way around, tilts from flat to straight above, comes near and goes far enough for the whole field.
    /// One finger on a man moves him, on the ground it turns the view; two fingers move, turn and draw it nearer. The same with a mouse: left button, right button, wheel.
    /// Over every man hangs a badge with his portrait. It has the same size from everywhere, so nobody gets lost, and those who stand close together make room for each other.
    public sealed partial class ArmyDesigner
    {
        internal const float Angle = 46; // of the camera
        const float Nearest = 7, Flat = 9, Steep = 88.5f, LeftWide = 414, RightWide = 268, LowHigh = 118, TopHigh = 70; // metres, degrees, and what the panels take of the screen in units of 720 a height

        // The view: what it looks at, from which side, how steep and from how far. The second of each follows softly.
        Vector2 look, lookNow;
        float turn, turnNow, tilt = 45, tiltNow = 45, far = 40, farNow = 40;

        internal Vector3 Focus => new Vector3(lookNow.x, 0, lookNow.y);
        internal float Away => farNow;
        internal float Turned => turnNow;
        internal float Tilted => tiltNow;
        /// How far the camera goes to the side and down, so that what it looks at lies in the middle of the free part of the screen.
        internal Vector2 Aside { get { var free = FreePart(); float half = Mathf.Tan(Angle * 0.5f * Mathf.Deg2Rad) * farNow; return new Vector2(free.center.x * half * eye.aspect, free.center.y * half); } }

        static Vector2 Way(float degrees) { float a = degrees * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }

        float Unit => Mathf.Min(eye.pixelWidth / 1280f, eye.pixelHeight / 720f);

        /// The free part between the panels, from -1 to 1 in both directions.
        Rect FreePart()
        {
            float w = eye.pixelWidth, h = eye.pixelHeight, unit = Unit;
            Rect safe = Screen.safeArea;
            float l = safe.xMin / Screen.width * w + LeftWide * unit, r = safe.xMax / Screen.width * w - RightWide * unit, b = safe.yMin / Screen.height * h + LowHigh * unit, t = h - TopHigh * unit;
            return Rect.MinMaxRect(l / w * 2 - 1, b / h * 2 - 1, r / w * 2 - 1, t / h * 2 - 1);
        }

        /// The view for so much turning and tilt from which all these places are seen.
        void Fit(float turned, float tilted, List<Vector2> places)
        {
            turn += Mathf.DeltaAngle(turn, turned);
            tilt = tilted;
            Vector2 ahead = Way(turn), right = new Vector2(ahead.y, -ahead.x), low = Vector2.one * 999, high = Vector2.one * -999;
            foreach (var p in places) { var q = new Vector2(Vector2.Dot(p, right), Vector2.Dot(p, ahead)); low = Vector2.Min(low, q); high = Vector2.Max(high, q); }
            Vector2 middle = (low + high) / 2;
            var free = FreePart();
            float half = Mathf.Tan(Angle * 0.5f * Mathf.Deg2Rad), tx = half * eye.aspect * free.width / 2, ty = half * free.height / 2, sin = Mathf.Sin(tilt * Mathf.Deg2Rad), cos = Mathf.Cos(tilt * Mathf.Deg2Rad), needs = Nearest;
            foreach (var p in places)
            {
                float x = Vector2.Dot(p, right) - middle.x, y = Vector2.Dot(p, ahead) - middle.y;
                needs = Mathf.Max(needs, (Mathf.Abs(x) + 2) / tx - y * cos, (Mathf.Abs(y) * sin + 2.5f) / ty - y * cos);
            }
            far = Mathf.Clamp(needs * 1.06f, Nearest, Farthest);
            look = Kept(right * middle.x + ahead * middle.y);
        }

        float Farthest { get { var free = FreePart(); return Mathf.Max(120, (ArmyPlan.Front + 8) / (Mathf.Tan(Angle * 0.5f * Mathf.Deg2Rad) * eye.aspect * free.width / 2) * 1.1f); } }

        List<Vector2> Everybody()
        {
            var places = new List<Vector2> { new Vector2(-ArmyPlan.CartSide, ArmyPlan.CartTail), new Vector2(ArmyPlan.CartSide, ArmyPlan.CartNose) };
            foreach (var one in plan) places.Add(one.At);
            return places;
        }

        static List<Vector2> Corners() => new List<Vector2> { new Vector2(-ArmyPlan.Wide, ArmyPlan.Back), new Vector2(ArmyPlan.Wide, ArmyPlan.Back), new Vector2(-ArmyPlan.Wide, ArmyPlan.Front), new Vector2(ArmyPlan.Wide, ArmyPlan.Front) };

        void Again(bool atOnce = false)
        {
            Fit(0, 46, Everybody());
            if (atOnce) { lookNow = look; turnNow = turn; tiltNow = tilt; farNow = far; }
        }
        void FromAbove() => Fit(0, Steep, Everybody());
        void FromBehind() => Fit(0, 17, Everybody());
        /// The long side of the field along the long side of the screen, forward to the right.
        void WholeField() => Fit(-90, Steep, Corners());

        // ---- Mouse, fingers and keys

        enum Grip { Free, Man, Turns, Moves, Two, Nothing }

        Grip grips;
        int tipsBefore;
        Vector2 downAt, lastAt, other, pushed;
        Vector2 hold; // from the pointer to his feet, in dots of the screen
        bool drags;
        /// For tests: where fingers touch the screen, or null.
        internal static List<Vector2> Tips;

        void Glide(float dt)
        {
            float k = 1 - Mathf.Exp(-10 * dt);
            lookNow = Vector2.Lerp(lookNow, look, k);
            turnNow = Mathf.Lerp(turnNow, turn, k);
            tiltNow = Mathf.Lerp(tiltNow, tilt, k);
            farNow = Mathf.Lerp(farNow, far, k);
        }

        int Fingers(out Vector2 a, out Vector2 b)
        {
            a = b = Vector2.zero;
            int n = 0;
            if (Tips != null) { foreach (var tip in Tips) { if (n++ == 0) a = tip; else b = tip; } return Mathf.Min(n, 2); }
            for (int i = 0; i < Input.touchCount && n < 2; i++)
            {
                var touch = Input.GetTouch(i);
                if (touch.phase >= TouchPhase.Ended) continue;
                if (n++ == 0) a = touch.position; else b = touch.position;
            }
            return n;
        }

        void Hands(float dt)
        {
            int tips = Fingers(out var at, out var second);
            bool finger = tips > 0 || tipsBefore > 0, right = false;
            if (!finger)
            {
                at = Input.mousePosition;
                right = Input.GetMouseButton(1) || Input.GetMouseButton(2);
                tips = 0;
                if (Input.mouseScrollDelta.y != 0 && !OnPanel(at) && grips == Grip.Free) Nearer(Mathf.Pow(1.16f, Input.mouseScrollDelta.y), at);
            }
            bool down = finger ? tips > 0 : right || Input.GetMouseButton(0);
            int before = tipsBefore;
            tipsBefore = finger ? tips : 0;
            if (!down) { Drop(); grips = Grip.Free; return; }

            if (tips == 2)
            {
                if (grips != Grip.Two && before < 2) { bool may = grips != Grip.Nothing && (grips != Grip.Free || !OnPanel(at)) && !OnPanel(second); Drop(); grips = may ? Grip.Two : Grip.Nothing; }
                else if (grips == Grip.Two) Both(lastAt, other, at, second);
                lastAt = at;
                other = second;
                return;
            }
            if (grips == Grip.Two) { grips = Grip.Nothing; return; } // one finger is left over: he has to begin anew

            if (grips == Grip.Free)
            {
                if (finger ? before > 0 : !Input.GetMouseButtonDown(0) && !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(2)) return;
                downAt = lastAt = at;
                if (OnPanel(at) || !eye.pixelRect.Contains(at)) { grips = Grip.Nothing; return; }
                int man = right ? -1 : Under(at);
                if (!right) Pick(man);
                grips = right ? Grip.Moves : man >= 0 ? Grip.Man : Grip.Turns;
                if (man >= 0) { hold = (Vector2)eye.WorldToScreenPoint(new Vector3(plan[man].right, 0, plan[man].ahead)) - at; marks[man].Man.Play(Gesture.Salute); }
                return;
            }
            Vector2 way = at - lastAt;
            if (grips == Grip.Turns) { turn += way.x / eye.pixelWidth * 230; tilt = Mathf.Clamp(tilt - way.y / eye.pixelHeight * 120, Flat, Steep); }
            else if (grips == Grip.Moves) Slide(lastAt, at);
            else if (grips == Grip.Man && chosen >= 0)
            {
                if (!drags && (at - downAt).magnitude > eye.pixelHeight * 0.012f) { drags = true; Remember(); Write(); }
                if (drags && (Push(at, dt) || way != Vector2.zero)) Put(chosen, Ground(at + hold));
            }
            lastAt = at;
        }

        // For tests: how it stands, where a man's badge is, and the list at a part of its way.
        internal string Told => "turn " + turnNow.ToString("0") + ", tilt " + tiltNow.ToString("0") + ", from " + farNow.ToString("0") + " m, at " + lookNow + ", " + grips + ", chosen " + (chosen < 0 ? "nobody" : plan[chosen].duty + " " + plan[chosen].At) + ", " + plan.Count + " men";
        internal Vector2 Badge(Duty duty) { int i = plan.FindIndex(p => p.duty == duty); return i < 0 ? Vector2.zero : marks[i].Spot * Unit; }
        internal void Roll(float part) => list.verticalNormalizedPosition = 1 - part;

        void Drop()
        {
            if (drags && chosen >= 0) { marks[chosen].Man.Play(Gesture.Nod); Sounds.Play(Noise.Step, 0.5f); }
            drags = false;
        }

        /// Near the edge the field comes along. True if it does.
        bool Push(Vector2 at, float dt)
        {
            var free = FreePart();
            var spot = new Vector2(at.x / eye.pixelWidth * 2 - 1, at.y / eye.pixelHeight * 2 - 1);
            const float edge = 0.13f;
            float across = edge / eye.aspect;
            var wish = new Vector2(Mathf.Clamp01((spot.x - free.xMax + across) / across) - Mathf.Clamp01((free.xMin + across - spot.x) / across), Mathf.Clamp01((spot.y - free.yMax + edge) / edge) - Mathf.Clamp01((free.yMin + edge - spot.y) / edge));
            if (wish.sqrMagnitude < 0.0001f) return false;
            Vector2 ahead = Way(turnNow), right = new Vector2(ahead.y, -ahead.x);
            look = lookNow = Kept(look + (right * wish.x + ahead * wish.y) * (Mathf.Clamp(far, 14, 120) * 0.8f * dt));
            return true;
        }

        void Slide(Vector2 from, Vector2 to) => look = lookNow = Kept(look + Limited(Ground(from) - Ground(to)));
        /// Near the horizon a dot is many metres.
        Vector2 Limited(Vector2 way) => Vector2.ClampMagnitude(way, far * 0.25f);

        /// Two fingers: what lies under them stays there.
        void Both(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            Slide((a + b) / 2, (c + d) / 2);
            Vector2 was = b - a, now = d - c;
            float least = eye.pixelHeight * 0.06f;
            if (was.magnitude < least || now.magnitude < least) return;
            Nearer(now.magnitude / was.magnitude, (c + d) / 2);
            turn += Vector2.SignedAngle(was, now);
            turnNow = turn;
            farNow = far;
            lookNow = look;
        }

        /// What lies under the pointer stays there.
        void Nearer(float times, Vector2 pixel)
        {
            float to = Mathf.Clamp(far / times, Nearest, Farthest);
            look = Kept(look + Limited((Ground(pixel) - look) * (1 - to / far)));
            far = to;
        }

        static Vector2 Kept(Vector2 at) => new Vector2(Mathf.Clamp(at.x, -ArmyPlan.Wide, ArmyPlan.Wide), Mathf.Clamp(at.y, ArmyPlan.Back, ArmyPlan.Front));

        Vector2 Ground(Vector2 pixel)
        {
            var ray = eye.ScreenPointToRay(pixel);
            Vector3 way = ray.direction;
            way.y = Mathf.Min(way.y, -0.03f); // over the horizon it goes no further
            Vector3 at = ray.origin - way * (ray.origin.y / way.y);
            return new Vector2(at.x, at.z);
        }

        /// The man whose badge, body or feet are nearest to the pointer, or -1.
        int Under(Vector2 pixel)
        {
            int best = -1;
            float least = eye.pixelHeight * (Controls.Touch ? 0.065f : 0.045f), unit = Unit;
            for (int i = 0; i < marks.Count; i++)
            {
                Vector2 home = marks[i].At, now = marks[i].Man.At;
                float d = Mathf.Min(Off(pixel, new Vector3(home.x, 0, home.y)), Off(pixel, new Vector3(now.x, 1, now.y)));
                if (marks[i].Seen) d = Mathf.Min(d, (marks[i].Spot * unit - pixel).magnitude * 0.8f);
                if (d < least) { least = d; best = i; }
            }
            return best;
        }

        float Off(Vector2 pixel, Vector3 place) { Vector3 at = eye.WorldToScreenPoint(place); return at.z > 0 ? ((Vector2)at - pixel).magnitude : 9999; }

        /// Panels, buttons and the line of words belong to the menu, not to the field.
        bool OnPanel(Vector2 pixel)
        {
            float unit = Unit, x = pixel.x / unit, y = pixel.y / unit, wide = eye.pixelWidth / unit, high = eye.pixelHeight / unit, l = Screen.safeArea.xMin / Screen.width * wide, r = wide - Screen.safeArea.xMax / Screen.width * wide;
            return x < l + LeftWide || x > wide - r - RightWide && y > high - 588 || y < 56 || y < 112 && Mathf.Abs(x - (l + LeftWide + wide - r - RightWide) / 2) < 290;
        }

        void Keys(float dt)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Back(); return; }
            if (grips != Grip.Free) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) { Done(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) Pick((chosen + 1) % Mathf.Max(1, plan.Count));
            if (Input.GetKeyDown(KeyCode.Z)) Undo();
            if (Input.GetKeyDown(KeyCode.M)) Mirror();
            float Held(KeyCode more, KeyCode less) => (Input.GetKey(more) ? 1 : 0) - (Input.GetKey(less) ? 1 : 0);
            turn += Held(KeyCode.Q, KeyCode.E) * 90 * dt;
            tilt = Mathf.Clamp(tilt + Held(KeyCode.PageUp, KeyCode.PageDown) * 50 * dt, Flat, Steep);
            var way = new Vector2(Held(KeyCode.RightArrow, KeyCode.LeftArrow), Held(KeyCode.UpArrow, KeyCode.DownArrow));
            if (way == Vector2.zero) { pushed = Vector2.zero; return; }
            Vector2 ahead = Way(turnNow), right = new Vector2(ahead.y, -ahead.x), step = right * way.x + ahead * way.y; // as it looks on the screen
            if (chosen < 0) { look = Kept(look + step * (far * 0.7f * dt)); return; }
            if (pushed == Vector2.zero) { Remember(); Write(); pushed = plan[chosen].At; }
            pushed = Kept(pushed + step * (Mathf.Clamp(far * 0.1f, 3, 14) * dt));
            Put(chosen, pushed);
        }

        // ---- What hangs over the field

        static readonly Vector2[] wants = new Vector2[Unlocks.MostSlots];
        static readonly Vector2[] spots = new Vector2[Unlocks.MostSlots];
        Vector3 eyeWas;
        Quaternion eyeTurned;
        float shown = -1; // from how far the lines on the ground were made as thick as they are
        bool named = true;

        void LateUpdate()
        {
            if (screen == null || !screen.enabled) return;
            var eyes = eye.transform;
            if (eyes.position != eyeWas || eyes.rotation != eyeTurned) stale = true;
            if (stale) Hang();
        }

        /// Badges, numbers and signs, whenever the view or the plan has changed.
        internal void Hang()
        {
            stale = false;
            eyeWas = eye.transform.position;
            eyeTurned = eye.transform.rotation;
            Thicken();
            float unit = 1 / Unit;
            var free = FreePart();
            Vector2 whole = new Vector2(eye.pixelWidth, eye.pixelHeight) * unit;
            named = farNow < (named ? 62 : 56);
            float size = Mathf.Lerp(50, 36, Mathf.InverseLerp(20, 140, farNow)), wide = named ? size + 12 : size + 4, high = named ? size + 20 : size + 4;
            int count = marks.Count;
            for (int i = 0; i < count; i++)
            {
                var mark = marks[i];
                Vector3 top = eye.WorldToScreenPoint(new Vector3(mark.At.x, mark.Man.Duty == Duty.Rider ? 2.7f : 2.05f, mark.At.y));
                mark.Seen = top.z > 0.5f;
                wants[i] = spots[i] = new Vector2(top.x, top.y) * unit + Vector2.up * (high * 0.5f + 12 + i * 0.01f);
                if (!mark.Seen) wants[i] = spots[i] = new Vector2(-999 - i * 200, -999);
            }
            // They push each other aside, and are drawn back to where they belong.
            for (int round = 0; round < 7; round++)
            {
                for (int i = 0; i < count; i++)
                    for (int k = i + 1; k < count; k++)
                    {
                        Vector2 off = spots[k] - spots[i];
                        float x = wide - Mathf.Abs(off.x), y = high - Mathf.Abs(off.y);
                        if (x <= 0 || y <= 0) continue;
                        Vector2 push = x < y ? new Vector2(off.x < 0 ? -x : x, 0) : new Vector2(0, off.y < 0 ? -y : y);
                        spots[i] -= push * 0.5f;
                        spots[k] += push * 0.5f;
                    }
                if (round < 4) for (int i = 0; i < count; i++) spots[i] = Vector2.Lerp(spots[i], wants[i], 0.12f);
            }
            for (int i = 0; i < count; i++)
            {
                var mark = marks[i];
                bool mine = i == chosen;
                mark.Spot = spots[i];
                mark.Tag.anchoredPosition = spots[i];
                mark.Tag.sizeDelta = Vector2.one * (mine ? size + 10 : size);
                if (mark.Name.gameObject.activeSelf != (named || mine)) mark.Name.gameObject.SetActive(named || mine);
                Vector3 feet = eye.WorldToScreenPoint(new Vector3(mark.At.x, 0, mark.At.y));
                Vector2 foot = new Vector2(feet.x, feet.y) * unit, down = foot - spots[i];
                float length = mark.Seen ? down.magnitude - size * 0.5f : 0;
                bool stands = length > 4;
                if (mark.Stem.gameObject.activeSelf != stands) mark.Stem.gameObject.SetActive(stands);
                if (!stands) continue;
                mark.Stem.anchoredPosition = foot;
                mark.Stem.sizeDelta = new Vector2(mine ? 3 : 2, length);
                mark.Stem.localRotation = Quaternion.Euler(0, 0, Vector2.SignedAngle(Vector2.up, -down));
            }
            // A number that would lie over a badge or over another number waits until there is room.
            // The carriage is left free, too.
            Vector2 from = Vector2.one * 9999, to = -from;
            for (int i = 0; i < 8; i++)
            {
                Vector2 at = (Vector2)eye.WorldToScreenPoint(new Vector3(i % 2 == 0 ? -1.4f : 1.4f, i % 4 < 2 ? 0.3f : 2.6f, i < 4 ? -3 : 6)) * unit;
                from = Vector2.Min(from, at);
                to = Vector2.Max(to, at);
            }
            int kept = 0;
            foreach (var number in numbers)
            {
                Vector3 at = eye.WorldToScreenPoint(number.At);
                Vector2 spot = new Vector2(at.x, at.y) * unit, half = new Vector2(number.Wide * 0.5f, 11);
                bool fits = at.z > 0.5f && farNow >= number.From && farNow <= number.To && spot.x - half.x > (free.xMin + 1) / 2 * whole.x && spot.x + half.x < (free.xMax + 1) / 2 * whole.x && spot.y > (free.yMin + 1) / 2 * whole.y && spot.y < whole.y - 12 && !(spot.x + half.x * 0.7f > from.x && spot.x - half.x * 0.7f < to.x && spot.y + 6 > from.y && spot.y - 6 < to.y);
                for (int i = 0; fits && i < count; i++) if (Mathf.Abs(spots[i].x - spot.x) < half.x + wide * 0.5f && Mathf.Abs(spots[i].y - spot.y) < half.y + high * 0.5f) fits = false;
                for (int i = 0; fits && i < kept; i++) { var taken = numbers[order[i]]; if (Mathf.Abs(taken.Spot.x - spot.x) < half.x + taken.Wide * 0.5f + 6 && Mathf.Abs(taken.Spot.y - spot.y) < 24) fits = false; }
                if (number.Tag.gameObject.activeSelf != fits) number.Tag.gameObject.SetActive(fits);
                if (!fits) continue;
                number.Tag.anchoredPosition = number.Spot = spot;
                order[kept++] = numbers.IndexOf(number);
            }
            needle.localRotation = Quaternion.Euler(0, 0, turnNow);
        }

        readonly int[] order = new int[64];

        /// From far away lines and discs are drawn thicker.
        void Thicken()
        {
            float now = Mathf.Clamp(farNow / 34, 1, 3.4f);
            if (Mathf.Abs(now - shown) < 0.04f) return;
            shown = now;
            int which = farNow < 48 ? 0 : farNow < 100 ? 1 : 2;
            for (int i = 0; i < fields.Length; i++) if (fields[i].activeSelf != (i == which)) fields[i].SetActive(i == which);
            foreach (var mark in pool) if (mark.Disc != null) mark.Disc.transform.localScale = Vector3.one * now;
            Point();
        }

        void BuildViews(RectTransform root)
        {
            var low = new Vector2(0.5f, 0);
            views = new GameObject("Views", typeof(RectTransform)).GetComponent<RectTransform>();
            views.SetParent(root, false);
            views.anchorMin = views.anchorMax = views.pivot = low;
            views.anchoredPosition = new Vector2((LeftWide - RightWide) / 2, 58);
            views.sizeDelta = new Vector2(572, 52);
            var acts = new (string, System.Action)[] { ("From above", FromAbove), ("From behind", FromBehind), ("Whole field", WholeField), ("Reset view", () => Again()) };
            for (int i = 0; i < acts.Length; i++)
            {
                var act = acts[i].Item2;
                var button = MenuKit.Button(acts[i].Item1, views, low, new Vector2((i - 1.5f) * 143, 2), new Vector2(137, 48), 18, () => { Pick(-1); act(); }, TextAnchor.MiddleCenter);
                button.Usual = Clear;
                button.Raised = true;
                button.Paint();
            }
            // The compass: where the journey goes.
            var top = new Vector2(1, 1);
            var plate = MenuKit.Box("Compass", root, top, new Vector2(-RightWide - 18, -16), new Vector2(66, 66), new Color(0.03f, 0.038f, 0.052f, 0.7f), Disc());
            needle = MenuKit.Box("Forward", plate.transform, Vector2.one * 0.5f, Vector2.zero, new Vector2(46, 46), MenuKit.Gold, needleShape = MenuKit.Paint(48, 48, (x, y) => Soft(0.95f - y) * Soft((y > -0.15f ? 0.62f * (0.95f - y) : 0.2f) - Mathf.Abs(x)) * Soft(y + 0.8f))).rectTransform;
            Shaded(MenuKit.Label("Words", plate.transform, new Vector2(0.5f, 0), new Vector2(0, -20), new Vector2(90, 18), 14, TextAnchor.MiddleCenter, MenuKit.Gold, "Forward"));
        }

        Sprite round, needleShape;
        Sprite Disc() => round = MenuKit.Paint(64, 64, (x, y) => Soft(0.97f - new Vector2(x, y).magnitude));
    }
}
