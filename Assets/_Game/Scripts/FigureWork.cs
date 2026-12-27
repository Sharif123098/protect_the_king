using UnityEngine;

namespace ProtectTheKing
{
    /// Work for which the hands must be in the right place: they reach real points in the world, the body leans into the load, the feet brace and step.
    public enum Labour { None, Push, Wheel, Pull, Haul, Winch, Lever, Ring, Bellows, Lift, Carry, Dig, Pick, Chop, Hammer, Saw, Bandage, Light, Climb, Load, Fish, Support, Leaned }

    public sealed partial class Figure
    {
        Labour labour;
        Transform workThing;
        Vector3 workLeft, workRight;
        float workEffort, workBeat = -1;

        /// What his hands do now.
        public Labour Labour => labour;
        /// His strokes as a rising number, to turn a crank or to rock a load by.
        public float WorkBeat => motion == null ? 0 : motion.WorkBeat;
        /// 0 to 1: how firmly his hands have hold of it.
        public float Gripped => motion == null ? 0 : motion.Gripped;

        /// left, right: where the hands touch, in the world. Call it once, or every frame when they move. effort: 0 to 1. beat: a rising number that several men share, or -1 for his own rhythm.
        public void Work(Labour kind, Vector3 left, Vector3 right, float effort = 1, float beat = -1) => Work(kind, null, left, right, effort, beat);

        /// The same with places on a thing that moves: the hands go along with it.
        public void Work(Labour kind, Transform thing, Vector3 left, Vector3 right, float effort = 1, float beat = -1)
        {
            if (kind == Labour.None) { Rest(); return; }
            if (work >= 0) { work = -1; if (motion != null) motion.Loop(-1); }
            labour = kind; workThing = thing; workLeft = left; workRight = right; workEffort = effort; workBeat = beat;
            Ready();
            if (motion != null) motion.Toils(kind, thing, left, right, effort, beat);
        }

        void EndLabour()
        {
            if (labour == Labour.None) return;
            labour = Labour.None;
            workThing = null;
            if (motion != null) motion.Toils(Labour.None, null, Vector3.zero, Vector3.zero, 0, -1);
        }

        /// How far from his feet the thing should be, on the level, so that he works well.
        public static float Room(Labour kind)
        {
            switch (kind)
            {
                case Labour.Push: return 0.74f;
                case Labour.Pull: return 0.7f;
                case Labour.Dig: return 0.95f;
                case Labour.Pick: case Labour.Chop: return 1;
                case Labour.Hammer: case Labour.Light: return 0.6f;
                case Labour.Saw: return 0.52f;
                case Labour.Ring: case Labour.Carry: return 0.36f;
                case Labour.Climb: return 0.4f;
                case Labour.Load: return 0.45f;
                default: return 0.47f;
            }
        }
    }

    sealed partial class FigureMotion
    {
        Labour toil, doing; // asked for, and what the body still shows while it ends
        Transform toilThing;
        Vector3 toilL, toilR, wasL, wasR, gapL, gapR; // gap: what is left of a jump of the points
        float toilEffort, toilOwn = -1, toilAt, toilK, toilSoft, stowed, heave, twist;
        int toilStroke = -1, rear;
        bool toilSeen, overhead, rungs;
        readonly float[] stanceX = new float[2], stanceZ = new float[2];
        Vector3 weaponAt; // where it lies in the fist
        Quaternion weaponTurn;

        internal float WorkBeat => toilAt;
        internal float Gripped => toilSoft;

        internal void Toils(Labour kind, Transform thing, Vector3 left, Vector3 right, float effort, float beat)
        {
            if (kind != Labour.None && kind != toil) { toilStroke = -1; if (beat < 0) toilAt = toil == Labour.None ? Next(0, 0.6f) : toilAt; }
            toil = kind;
            if (kind == Labour.None) { toilOwn = -1; if (thing != toilThing && toilThing != null) { toilL = toilThing.TransformPoint(toilL); toilR = toilThing.TransformPoint(toilR); toilThing = null; } return; }
            toilThing = thing; toilL = left; toilR = right; toilEffort = effort; toilOwn = beat;
            if (doing == Labour.None) doing = kind;
        }

        /// Whose left hand holds something he does not put away.
        bool LeftBusy => torch || scout || banner || archer || monk || alchemist || drummer;
        /// Something long or a shield in his hands: it goes onto his back.
        bool Laden => !folk && !king && !coachman && !(sheathed && !shielded) && !(axeman && doing == Labour.Chop && holding == 0);
        static bool Tool(Labour what) => what == Labour.Dig || what == Labour.Pick || what == Labour.Chop || what == Labour.Hammer;

        static float Pace(Labour what)
        {
            switch (what)
            {
                case Labour.Hammer: return 0.9f;
                case Labour.Saw: return 0.8f;
                case Labour.Haul: return 0.62f;
                case Labour.Winch: return 0.45f;
                case Labour.Bandage: return 0.75f;
                case Labour.Dig: return 0.3f;
                case Labour.Pick: case Labour.Chop: return 0.44f;
                case Labour.Fish: return 1 / FishingTime;
                default: return 0.42f;
            }
        }

        static float Lands(Labour what) => what == Labour.Hammer ? 0.8f : what == Labour.Pick || what == Labour.Chop ? 0.74f : what == Labour.Dig ? 0.24f : 0.35f;

        internal const float FishingTime = 17; // seconds from one cast to the next
        /// How far the rod is swung back for the cast, how hard it is struck and pulled, and one pull of the line after the other.
        static void Angles(float c, out float back, out float strike, out float pull)
        {
            back = Ease(0, 0.05f, c) * (1 - Ease(0.072f, 0.09f, c));
            strike = Ease(0.8f, 0.812f, c) * (1 - Ease(0.955f, 0.998f, c));
            float t = Mathf.Clamp01((c - 0.82f) / 0.13f) * 4;
            pull = t <= 0 || t >= 4 ? 0 : 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2);
        }

        /// Time goes on whether he is seen or not.
        void ToilOn(float dt)
        {
            if (toil == Labour.None && toilK <= 0) return;
            toilAt = toilOwn >= 0 ? toilOwn : toilAt + dt * Pace(doing) * tempo;
            int now = Mathf.FloorToInt(toilAt - Lands(doing));
            if (toilStroke == -1 || now < toilStroke) toilStroke = now;
            else if (now > toilStroke) { toilStroke = now; if (toil != Labour.None) Strokes++; }
        }

        /// The whole body at work. Called after everything else has been laid down for this step.
        void Toiling(ref Pose p, float dt)
        {
            ToilOn(dt);
            bool upset = fallen > 0 && doing != Labour.Leaned || fallen > 0.6f || sits && doing != Labour.Lever || act != None && (act == (int)Gesture.Attack || act == (int)Gesture.Block || act == (int)Gesture.Hit || act == (int)Gesture.Shoot || act == (int)Gesture.Reload || act == (int)Gesture.Throw);
            bool wants = toil != Labour.None && toil == doing && !upset;
            stowed = Mathf.MoveTowards(stowed, toil != Labour.None && !upset && Laden || toilK > 0.3f && Laden ? 1 : 0, dt * 2.1f);
            toilK = Mathf.MoveTowards(toilK, wants && (!Laden || stowed > 0.55f) ? 1 : 0, dt * (wants ? 2 : upset ? 8 : 2.6f));
            toilSoft = Ease(0, 1, toilK);
            if (toilK <= 0) { rungs = false; toilSeen = false; if (doing != toil) { doing = toil; toilStroke = -1; } }
            if (doing == Labour.None || toilK <= 0) return;

            // Where the hands go. A jump of the points is walked, not leapt.
            bool on = toilThing != null;
            Vector3 l = on ? toilThing.TransformPoint(toilL) : toilL, r = on ? toilThing.TransformPoint(toilR) : toilR;
            if (toilSeen) { if ((l - wasL).sqrMagnitude > 0.03f) gapL += wasL - l; if ((r - wasR).sqrMagnitude > 0.03f) gapR += wasR - r; } else gapL = gapR = Vector3.zero;
            toilSeen = true; wasL = l; wasR = r;
            float left = Mathf.Exp(-7 * dt);
            gapL *= left; gapR *= left;
            Vector3 L = ToBody(l + gapL - last), R = ToBody(r + gapR - last), middle = (L + R) * 0.5f;
            if (Tool(doing) || doing == Labour.Saw || LeftBusy) middle = R;

            float c = toilAt - Mathf.Floor(toilAt), f = heave = Ease(0.02f, 0.3f, c) * (1 - Ease(0.52f, 0.92f, c)), e = toilEffort, k = toilSoft, want = 0.45f, most = 55, knees = 0;
            int beatNow = Mathf.FloorToInt(toilAt);
            var q = p;
            q.spine = new Vector3(p.spine.x * 0.3f, 0, 0); q.drop = 0.03f; q.shift = Vector3.zero; q.split = 0; q.heel = 0; q.neck *= 0.4f; q.looking = 0.85f;
            rear = bad; twist = 0; rungs = doing == Labour.Climb;
            float width = 0.13f, front = 0.06f, back = -0.1f, hand = rear == 0 ? -1 : 1; // hand: the side of the foot behind
            // One foot after the other is set anew while they push.
            float treadA = 0.13f * (beatNow >> 1 & 1), treadB = 0.13f * ((beatNow + 1) >> 1 & 1);
            switch (doing)
            {
                case Labour.Push:
                    want = Mathf.Lerp(0.37f, 0.55f, f * e);
                    q.spine.x = Mathf.Lerp(24, 37, f * e);
                    q.drop = Mathf.Lerp(0.1f, 0.05f, f) + 0.08f * e;
                    q.shift.z = Mathf.Lerp(-0.06f, 0.05f, f) * e;
                    q.heel = 0.3f + 0.45f * f * e;
                    front = -0.02f - treadA * 0.7f; back = -0.47f - 0.12f * e + treadB;
                    q.shrug = 0.03f * f * e; q.neck.x += 9 * f * e;
                    twist = hand * -4 * f;
                    most = 62;
                    break;
                case Labour.Wheel: // the legs lift, the arms turn
                    want = 0.5f; knees = 0.6f; most = 50;
                    q.spine.x = 34 - 12 * f * e;
                    q.drop = 0.24f - 0.12f * f * e;
                    front = 0.03f; back = -0.36f + treadB * 0.7f; width = 0.2f;
                    q.shrug = 0.03f * f * e;
                    twist = 9 * (f - 0.5f) * e;
                    break;
                case Labour.Pull:
                    want = Mathf.Lerp(0.57f, 0.5f, f * e);
                    q.spine.x = 6 - 24 * f * e; q.drop = 0.1f + 0.08f * f * e; q.shift.z = -0.16f * f * e - 0.03f;
                    front = 0.3f - treadA; back = -0.14f - treadB * 0.6f;
                    most = 42; q.shrug = 0.02f * f * e;
                    break;
                case Labour.Haul:
                    want = 0.42f; middle = Vector3.Lerp(L, R, 0.55f); most = 35;
                    q.spine.x = 6 + 7 * Mathf.Cos(c * Mathf.PI * 4) * e; q.drop = 0.06f + 0.05f * e * Mathf.Abs(Mathf.Sin(c * Mathf.PI * 2));
                    twist = 11 * Mathf.Cos(c * Mathf.PI * 2); front = 0.16f; back = -0.18f;
                    break;
                case Labour.Winch: want = 0.46f; q.spine.x = 14 + 6 * e; q.drop = 0.07f; front = 0.12f; back = -0.24f; width = 0.17f; twist = Mathf.Clamp((L.z - R.z) * 60, -14, 14); q.heel = 0.25f; break;
                case Labour.Lever: want = 0.45f; q.spine.x = 13 + 16 * f * e; q.drop = 0.05f + 0.07f * f * e; front = 0.12f; back = -0.24f; q.heel = 0.2f; q.shrug = -0.01f * f; break;
                case Labour.Ring: want = 0.44f; q.spine.x = 4; most = 48; knees = 0.45f; q.drop = 0.03f; front = 0.07f; back = -0.12f; q.neck.x -= 5; break;
                case Labour.Bellows: want = 0.44f; q.spine.x = 13; q.drop = 0.05f; front = 0.12f; back = -0.18f; break;
                case Labour.Lift: want = 0.5f; knees = 0.8f; most = 62; q.spine.x = 10; q.drop = 0.05f; width = 0.2f; front = 0.05f; back = -0.12f; q.shrug = 0.012f * e; break;
                case Labour.Carry: want = 0.44f; q.spine.x = 2 - 5 * e; most = 30; front = 0; back = 0; q.drop = 0.03f + 0.02f * e; q.looking = 0.25f; break;
                case Labour.Dig:
                {
                    float stab = Ease(0.06f, 0.24f, c) * (1 - Ease(0.42f, 0.6f, c)), cast = Ease(0.5f, 0.72f, c) * (1 - Ease(0.8f, 1, c));
                    want = 0.4f; most = 48; q.spine.x = 24 + 13 * stab - 13 * cast; q.drop = 0.1f + 0.07f * stab;
                    middle = new Vector3(0.1f, 0.62f - 0.1f * stab + 0.16f * cast, 0.45f);
                    twist = -34 * cast; front = 0.16f; back = -0.2f; width = 0.16f;
                    break;
                }
                case Labour.Pick:
                case Labour.Chop:
                {
                    float up = Ease(0.1f, 0.54f, c) * (1 - Ease(0.63f, 0.74f, c));
                    want = 0.55f; most = 46;
                    q.spine.x = 30 - 40 * up; q.drop = 0.13f - 0.1f * up; q.shift.z = 0.02f - 0.06f * up;
                    middle = Swung(R); if (up > 0) { want = 0.62f; middle = Vector3.Lerp(middle, new Vector3(0, 1.4f, 0.4f), up); }
                    front = 0.1f; back = -0.1f; width = 0.2f;
                    break;
                }
                case Labour.Hammer:
                {
                    float up = Ease(0.05f, 0.58f, c) * (1 - Ease(0.68f, 0.8f, c));
                    want = 0.5f; most = 50; q.spine.x = 18 - 9 * up; q.drop = 0.06f; middle = Swung(R); if (up > 0.2f) want = 0.6f;
                    twist = 10 - 20 * up; front = 0.13f; back = -0.14f;
                    if (R.y < 0.5f) { knees = 1; }
                    break;
                }
                case Labour.Saw:
                    want = 0.46f; most = 45; middle = R + new Vector3(0, 0, 0.16f * Mathf.Cos(c * Mathf.PI * 2) * 0.6f);
                    q.spine.x = 21 + 6 * Mathf.Cos(c * Mathf.PI * 2); q.drop = 0.08f; twist = -7 * Mathf.Cos(c * Mathf.PI * 2); front = 0.22f; back = -0.2f;
                    break;
                case Labour.Bandage:
                    want = 0.43f; most = 48; rear = 1;
                    if (middle.y < 0.8f) { q.drop = 0.43f; q.heel = 1; front = 0.24f; back = -0.24f; width = 0.12f; } else { front = 0.05f; back = -0.05f; }
                    q.spine.x = 16; q.neck.z = 5 * Mathf.Sin(toilAt * 0.7f);
                    break;
                case Labour.Light:
                    if (torch) middle = L = R;
                    want = 0.56f; most = 50; q.spine.x = 8; middle -= Vector3.forward * (torch ? 0.4f : 0.13f); front = 0.14f; back = -0.12f;
                    if (R.y < 0.6f) knees = 0.8f;
                    break;
                case Labour.Load: // from the ground with the knees, before the belly with a straight back, far away with the whole body
                {
                    float low = Ease(1, 0.55f, middle.y), far = Ease(0.42f, 0.7f, middle.z);
                    want = Mathf.Lerp(0.42f, 0.5f, low); knees = 0.8f * low; most = Mathf.Lerp(24, 62, Mathf.Max(low, far)); q.spine.x = Mathf.Lerp(-4, 10, low);
                    q.drop = 0.04f; width = Mathf.Lerp(0.12f, 0.2f, low); front = 0.05f + 0.16f * far * (1 - low); back = -0.1f - 0.08f * far * (1 - low); q.shrug = 0.01f * low; q.looking = 0.45f; q.heel = 0.3f * far;
                    break;
                }
                case Labour.Fish: // swings back, casts, waits, strikes and brings the line in
                {
                    Angles(c, out float swing, out float strike, out float pull);
                    float out_ = Ease(0.07f, 0.088f, c) * (1 - Ease(0.1f, 0.18f, c));
                    q.spine.x = 5 - 13 * swing + 12 * out_ - 9 * strike - 6 * strike * pull + 1.2f * Mathf.Sin(clock * 0.6f);
                    q.drop = 0.03f + 0.07f * strike + 0.03f * swing; q.shift.z = -0.05f * swing + 0.05f * out_ - 0.07f * strike;
                    front = 0.17f; back = -0.17f; width = 0.13f; q.heel = 0.6f * out_; twist = 16 * swing - 5 * out_ + 7 * strike * pull; q.looking = 0.6f;
                    break;
                }
                case Labour.Support: // holds another man up: first bent down to him, then upright beside him
                    want = 0.5f; most = 58; q.drop = 0.03f; width = 0.17f; front = 0.06f; back = -0.1f; q.looking = 0.5f;
                    if (R.y < 0.8f) knees = 0.8f; else { q.spine.x = 5; q.spine.z = 3; }
                    break;
                case Labour.Leaned: // his weight hangs on the other one, his head is down
                    q.spine.x = 15 + 3 * Mathf.Sin(clock * 1.7f); q.spine.z = 7; q.drop = 0.045f; q.neck.x += 13; front = back = 0; q.looking = 0.9f;
                    break;
                case Labour.Climb: want = 0.6f; q.spine.x = 7; q.shift.z = Rung(R.y - 0.3f, L, R).z - 0.4f; most = 16; front = back = 0; q.drop = 0.02f; q.looking = 0.5f; break;
            }
            // Some push with the left foot behind, some with the right one; the knees of all give a little.
            stanceX[rear] = rear == 0 ? -width : width; stanceX[1 - rear] = rear == 0 ? width : -width;
            stanceZ[rear] = back; stanceZ[1 - rear] = front;

            bool free = doing == Labour.Fish || doing == Labour.Leaned || doing == Labour.Support && R.y >= 0.8f; // his back has nothing to reach for
            if (free) middle = doing == Labour.Fish ? middle : new Vector3(0, 0.9f, 1);
            float leans = q.spine.z;
            if (doing != Labour.Climb && !free) Bend(ref q, L, R, middle, want, most, knees);
            q.spine.y = twist - chestYaw * 0.9f + Mathf.Clamp(Mathf.Atan2(middle.x, Mathf.Max(0.3f, middle.z)) * Mathf.Rad2Deg * 0.45f, -28, 28);
            float tremble = f * e * e;
            q.spine.z = leans + 0.5f * tremble * Mathf.Sin(clock * 47); q.shift.x += 0.002f * tremble * Mathf.Sin(clock * 53);
            // Eyes on the work, now and then up and around.
            float up2 = Ease(0.62f, 0.8f, Mathf.PerlinNoise(clock * 0.22f, seed + 3));
            q.look = new Vector2(Mathf.Atan2(middle.x, Mathf.Max(0.25f, middle.z)) * Mathf.Rad2Deg + 34 * up2 * flip, Mathf.Clamp(Mathf.Atan2(1.45f - q.drop - middle.y, Mathf.Max(0.3f, middle.z)) * Mathf.Rad2Deg, -45, 52) * (1 - up2));
            p.To(q, k);
            // The foot slips on the soft ground when he gives his all.
            if (doing == Labour.Push && e > 0.6f && f > 0.6f && toilK >= 1 && (beatNow + bad * 2 + (int)seed) % 4 == 0 && !walking && !feet[rear].up) feet[rear].at -= ToWorld(0, 0.24f * dt);
        }

        /// Bends back, knees and hips until both shoulders are as far from their hands as they should be.
        void Bend(ref Pose q, Vector3 L, Vector3 R, Vector3 middle, float want, float most, float knees)
        {
            float reachX = Mathf.Abs(middle.x) * 0.5f;
            if (!Tool(doing) && !LeftBusy && doing != Labour.Saw) reachX = Mathf.Max(0, Mathf.Abs(L.x - R.x) * 0.5f - shoulder);
            want = Mathf.Sqrt(Mathf.Max(0.05f, want * want - reachX * reachX));
            for (int i = 0; i < 4; i++)
            {
                float a = q.spine.x * Rad, h = StandHigh - q.drop;
                float z = q.shift.z - q.spine.x * 0.002f + 0.12f * Mathf.Sin(a * 0.35f) + 0.15f * Mathf.Sin(a * 0.675f) + 0.2f * Mathf.Sin(a), y = h + 0.12f * Mathf.Cos(a * 0.35f) + 0.15f * Mathf.Cos(a * 0.675f) + 0.2f * Mathf.Cos(a);
                float dz = middle.z - z, dy = middle.y - y, d = Mathf.Sqrt(dz * dz + dy * dy), off = d - want;
                if (Mathf.Abs(off) < 0.012f) break;
                if (off > 0 && knees > 0 && dy < 0) { float sink = Mathf.Min(off * knees * 1.2f, 0.45f - q.drop); if (sink > 0) { q.drop += sink; off -= sink * 0.8f; } }
                float along = (Mathf.Cos(a) * dz - Mathf.Sin(a) * dy) / Mathf.Max(0.05f, d), before = q.spine.x;
                q.spine.x = Mathf.Clamp(before + off / (0.42f * Mathf.Max(0.3f, along)) * Mathf.Rad2Deg * 0.75f, -14, most);
                float rest = off - (q.spine.x - before) * Rad * 0.42f * along;
                if (Mathf.Abs(rest) < 0.01f) continue;
                q.shift.z = Mathf.Clamp(q.shift.z + rest * 0.6f * Mathf.Sign(dz), -0.24f, 0.24f);
                if (rest > 0 && dy < -0.2f) q.drop = Mathf.Min(0.45f, q.drop + rest * 0.6f);
            }
        }

        /// Which way a tool points when it lands, as seen from the body, and where the fist is then.
        Vector3 Way(Vector3 at) => (at - new Vector3(at.x * 0.5f + 0.06f, Mathf.Max(0.55f, at.y * 0.35f + 0.72f), 0.12f)).normalized;
        Vector3 Swung(Vector3 at)
        {
            Vector3 way = Way(at), up = Vector3.Cross(way, Vector3.right).normalized;
            if (up.y < 0) up = -up;
            switch (doing)
            {
                case Labour.Hammer: return at - Level(at).normalized * 0.255f + Vector3.up * 0.065f;
                case Labour.Pick: return at - way * 0.42f + up * 0.14f;
                default: return at - way * (holding == 0 && axeman ? 0.53f : 0.38f) + up * (holding == 0 && axeman ? 0.24f : 0.13f);
            }
        }

        /// A place on the ladder at a height above his feet.
        static Vector3 Rung(float high, Vector3 foot, Vector3 top) => Vector3.LerpUnclamped(foot, top, (high - foot.y) / Mathf.Max(0.3f, top.y - foot.y));

        /// Hand or foot number i on its way from one rung to the next but one.
        Vector3 Climbs(float high, int i, Vector3 foot, Vector3 top, float aside, out float moves)
        {
            const float step = 0.3f;
            float at = (high - foot.y) / step, two = (at - i) * 0.5f, n = Mathf.Floor(two), part = Ease(0.45f, 1, two - n);
            moves = Mathf.Sin(part * Mathf.PI);
            Vector3 place = Rung(foot.y + (n * 2 + i + 2 * part) * step, foot, top);
            place.x += aside;
            return place;
        }

        /// Both hands where the work is. chest and chestTurn are those of this step.
        void Hands(ref Vector3 handR, ref Vector3 aimR, ref Arm right, ref Vector3 handL, ref Vector3 aimL, ref Arm left)
        {
            float k = toilSoft;
            if (k <= 0 || doing == Labour.None) return;
            Vector3 L = ToBody(wasL + gapL - last), R = ToBody(wasR + gapR - last), side = Vector3.right, l, r, al = Vector3.up, ar = Vector3.up, el = new Vector3(-0.9f, -0.8f, -0.2f), er = new Vector3(0.9f, -0.8f, -0.2f);
            float c = toilAt - Mathf.Floor(toilAt), kl = LeftBusy ? 0 : k, kr = k;
            l = L; r = R;
            switch (doing)
            {
                case Labour.Push: // the heels of the hands against it
                    l -= (L - shoulderAt(-1)).normalized * 0.05f; r -= (R - shoulderAt(1)).normalized * 0.05f;
                    al = new Vector3(0.35f, 1, 0.1f); ar = new Vector3(-0.35f, 1, 0.1f);
                    el = new Vector3(-1, -0.55f, 0); er = new Vector3(1, -0.55f, 0);
                    break;
                case Labour.Wheel: al = ar = side; el = new Vector3(-1, -0.3f, 0); er = new Vector3(1, -0.3f, 0); break;
                case Labour.Pull:
                case Labour.Ring: { Vector3 rope = R - L; al = ar = rope.sqrMagnitude > 0.0025f && Mathf.Abs(rope.x) < rope.magnitude * 0.7f ? rope.normalized : doing == Labour.Ring ? Vector3.up : side; break; }
                case Labour.Haul:
                {
                    Vector3 rope = (L - R).normalized;
                    l = Hauled(L, R, c); r = Hauled(L, R, c + 0.5f - Mathf.Floor(c + 0.5f));
                    al = ar = rope;
                    break;
                }
                case Labour.Winch:
                case Labour.Lever:
                case Labour.Bellows: al = ar = side; el = new Vector3(-1, -0.5f, -0.1f); er = new Vector3(1, -0.5f, -0.1f); break;
                case Labour.Lift: al = ar = new Vector3(0, 0.15f, 1); break;
                case Labour.Carry: al = ar = new Vector3(0, 0.1f, 1); el = new Vector3(-0.7f, -0.9f, -0.5f); er = new Vector3(0.7f, -0.9f, -0.5f); break;
                case Labour.Dig: Digs(c, R, out r, out ar); l = r - ar * 0.33f; al = ar; el = new Vector3(-0.9f, 0.1f, -0.5f); break;
                case Labour.Pick:
                case Labour.Chop:
                {
                    float up = Ease(0.1f, 0.54f, c) * (1 - Ease(0.63f, 0.74f, c));
                    Vector3 way = Way(R);
                    r = Vector3.LerpUnclamped(Swung(R), chest + chestTurn * new Vector3(0.11f, 0.47f, 0.06f), up) + chestTurn * Vector3.forward * (0.2f * Mathf.Sin(up * Mathf.PI));
                    ar = Vector3.Slerp(way, chestTurn * new Vector3(0.05f, 0.72f, -0.72f), up);
                    if (Vector3.Dot(ar, way) < -0.9f) ar.y += 0.4f;
                    l = r - ar.normalized * Mathf.Lerp(0.3f, 0.2f, up); al = ar;
                    er = new Vector3(1, -0.5f + 0.5f * up, 0.1f); el = new Vector3(-1, -0.5f + 0.5f * up, 0.1f);
                    break;
                }
                case Labour.Hammer:
                {
                    float up = Ease(0.05f, 0.58f, c) * (1 - Ease(0.68f, 0.8f, c));
                    r = Vector3.LerpUnclamped(Swung(R), chest + chestTurn * new Vector3(0.27f, 0.32f, 0.12f), up);
                    ar = Vector3.Slerp(Level(R).normalized, chestTurn * new Vector3(0.05f, 0.95f, -0.25f), up);
                    if ((L - R).sqrMagnitude < 0.0004f) kl = 0;
                    al = new Vector3(0.8f, 0.1f, 0.6f);
                    break;
                }
                case Labour.Saw:
                    r = R + Vector3.forward * (0.17f * Mathf.Cos(c * Mathf.PI * 2)); ar = new Vector3(0, -0.12f, 1); er = new Vector3(0.7f, 0.1f, -1);
                    al = new Vector3(0.6f, 0.1f, 0.8f);
                    break;
                case Labour.Bandage: // round and round, one hand after the other
                {
                    float a = toilAt * Mathf.PI * 2;
                    var round = new Vector3(Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.055f, 0.03f * Mathf.Sin(a));
                    r = R + new Vector3(0.055f, 0.03f, 0) + round; l = L + new Vector3(-0.055f, 0.03f, 0) - round * 0.8f;
                    ar = new Vector3(-0.5f, 0.2f, 1); al = new Vector3(0.5f, 0.2f, 1);
                    break;
                }
                case Labour.Light:
                {
                    var way = new Vector3(0, 0.4f, 0.92f);
                    if (torch) { l = R - way * 0.45f; al = way; kl = k; kr = 0; }
                    else if (scout) { kr = 0; kl = k; l = R - new Vector3(0, -0.2f, 0.42f); al = new Vector3(0, 0.1f, 1); }
                    else { r = R - way * 0.12f; ar = way; kl = 0; }
                    break;
                }
                case Labour.Load: al = ar = new Vector3(0, 0.12f, 1); el = new Vector3(-0.8f, -0.8f, -0.4f); er = new Vector3(0.8f, -0.8f, -0.4f); break;
                case Labour.Fish:
                {
                    Angles(c, out float swing, out float strike, out float pull);
                    float a = (26 + 2 * Mathf.Sin(clock * 0.9f) + 98 * swing + strike * (24 + 20 * pull)) * Rad;
                    ar = chestTurn * new Vector3(-0.04f, 0, 1); ar.y = 0; ar = ar.normalized * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                    r = chest + chestTurn * new Vector3(0.17f - 0.02f * swing, -0.13f + 0.36f * swing + 0.09f * strike, 0.29f - 0.14f * swing + 0.03f * strike);
                    // The left hand steadies the end of the rod; then it pulls in the line, arm's length by arm's length.
                    float draws = c > 0.82f && c < 0.95f ? 1 : 0;
                    drawing = Mathf.MoveTowards(drawing, draws, Time.deltaTime * 4);
                    l = Vector3.Lerp(r - ar * 0.22f + new Vector3(-0.02f, 0.01f, 0), Vector3.Lerp(r + ar * 0.13f + new Vector3(-0.03f, 0, 0), hips + new Vector3(-0.27f, 0.12f, 0.12f), pull), drawing);
                    al = Vector3.Slerp(ar, new Vector3(0.3f, 0.3f, 1), drawing);
                    el = new Vector3(-0.9f, -0.7f, -0.4f); er = new Vector3(0.9f, -0.6f + swing, -0.3f);
                    break;
                }
                case Labour.Support: // the right arm round his waist, the left hand holds his wrist at the own shoulder
                    ar = new Vector3(0.9f, 0.1f, 0.4f); er = new Vector3(0.5f, -0.4f, -1); al = new Vector3(0.2f, 0.9f, 0.3f); el = new Vector3(-0.8f, -1, 0.1f);
                    break;
                case Labour.Leaned: // the left arm over the shoulders of the other, the right hand on the wound
                    r = chest + chestTurn * new Vector3(0.03f, -0.2f, 0.17f); ar = new Vector3(-0.9f, 0.2f, 0.4f); er = new Vector3(0.9f, -0.5f, -0.2f);
                    al = new Vector3(-0.3f, -0.5f, 0.8f); el = new Vector3(-0.4f, 0.35f, -1);
                    if (torch || scout || banner) kl = 0;
                    if (outer || gunner) kr = stowed > 0.55f ? kr : 0;
                    break;
                case Labour.Climb:
                    l = Climbs(1.42f, 0, L, R, -0.15f, out float m); l.z -= 0.09f * m; r = Climbs(1.42f, 1, L, R, 0.15f, out m); r.z -= 0.09f * m;
                    al = ar = side; el = new Vector3(-1, -0.7f, -0.1f); er = new Vector3(1, -0.7f, -0.1f);
                    if (!LeftBusy) kl = k;
                    break;
            }
            handR = Vector3.LerpUnclamped(handR, r, kr); aimR = Vector3.LerpUnclamped(aimR, ar.normalized, kr); right.elbow = Vector3.LerpUnclamped(right.elbow, er, kr);
            handL = Vector3.LerpUnclamped(handL, l, kl); aimL = Vector3.LerpUnclamped(aimL, al.normalized, kl); left.elbow = Vector3.LerpUnclamped(left.elbow, el, kl);
        }

        float drawing;
        Vector3 shoulderAt(int side) => chest + chestTurn * new Vector3(side * shoulder, 0.2f, 0);

        /// Grips far out, pulls in, lets go and reaches out again beside the rope.
        static Vector3 Hauled(Vector3 far, Vector3 near, float c)
        {
            float t = c < 0.55f ? Ease(0, 0.55f, c) : 1 - Ease(0.55f, 1, c), free = c < 0.55f ? 0 : Mathf.Sin((c - 0.55f) / 0.45f * Mathf.PI);
            return Vector3.Lerp(far, near, t) + new Vector3(0, 0.02f, -0.07f) * free;
        }

        /// In with the spade, prises, lifts, and throws it to the left.
        void Digs(float c, Vector3 ground, out Vector3 fist, out Vector3 way)
        {
            const float length = 0.72f; // from the right fist to the tip
            var inWay = new Vector3(0.06f, -0.72f, 0.69f).normalized; var pried = new Vector3(0.04f, -0.4f, 0.91f).normalized; // flat enough that the upper hand is before his belly
            var ahead = Quaternion.Euler(0, chestYaw, 0);
            float down = Ease(0.08f, 0.24f, c), pry = Ease(0.3f, 0.46f, c), lift = Ease(0.46f, 0.64f, c), cast = Ease(0.62f, 0.76f, c), back = Ease(0.82f, 1, c);
            way = Vector3.Slerp(inWay, pried, pry);
            fist = ground + Vector3.up * Mathf.Lerp(0.2f, -0.1f, down) - way * length;
            Vector3 high = chest + ahead * new Vector3(0.14f, -0.12f, 0.46f), thrown = ahead * new Vector3(-0.1f, -0.02f, 0.99f);
            fist = Vector3.Lerp(fist, high, lift); way = Vector3.Slerp(way, ahead * new Vector3(0.28f, -0.2f, 0.94f), lift);
            fist = Vector3.Lerp(fist, high + ahead * new Vector3(-0.06f, 0.07f, 0.03f), cast); way = Vector3.Slerp(way, thrown, cast);
            fist = Vector3.Lerp(fist, ground + Vector3.up * 0.2f - inWay * length, back); way = Vector3.Slerp(way, inWay, back);
        }

        /// The right hand carries what he does not need to his back or his belt, and fetches it again.
        void PutAway(ref Vector3 handR, ref Vector3 aimR)
        {
            if (stowed <= 0 || stowed >= 1 || sheathed) return;
            float reach = Ease(0, 1, 1 - Mathf.Abs(2 * stowed - 1)) * (1 - toilSoft);
            bool belt = shielded && !outer && !rider;
            handR = Vector3.Lerp(handR, belt ? hips + hipsTurn * HiltFromHips : chest + chestTurn * new Vector3(0.21f, 0.33f, -0.1f), reach);
            aimR = Vector3.Lerp(aimR, belt ? hipsTurn * (Bone.SheathTurn * Vector3.forward) : chestTurn * new Vector3(-0.3f, 0.95f, 0), reach);
        }

        void Stow(Vector3 fist, Quaternion turnR)
        {
            if (sheathed || folk) return;
            if (stowed <= 0) { if (overhead) { overhead = false; bones[Bone.Weapon].SetLocalPositionAndRotation(weaponAt, weaponTurn); } return; }
            overhead = true;
            Vector3 to; Quaternion turned;
            if (shielded && !outer && !rider) { to = hips + hipsTurn * HiltFromHips; turned = hipsTurn * Bone.SheathTurn; }
            else
            {
                float deep = shielded ? -0.36f : -0.27f;
                to = chest + chestTurn * new Vector3(0.05f, outer ? 0.1f : -0.1f, deep);
                turned = chestTurn * Quaternion.LookRotation(new Vector3(outer ? -0.22f : -0.42f, 0.9f, -0.05f), Vector3.back);
            }
            float s = Ease(0.35f, 0.65f, stowed);
            Vector3 place = Vector3.Lerp(fist, to, s);
            var back = Quaternion.Inverse(turnR);
            bones[Bone.Weapon].SetLocalPositionAndRotation(back * (place - fist) + new Vector3(0, -Bone.Grip, 0), back * Quaternion.Slerp(turnR * weaponTurn, turned, s));
        }

        /// The feet on the rungs.
        void OnRungs(ref Vector3 ankleL, ref Quaternion footL, ref Vector3 ankleR, ref Quaternion footR)
        {
            Vector3 L = ToBody(wasL + gapL - last), R = ToBody(wasR + gapR - last);
            Vector3 a = Climbs(0.1f, 0, L, R, -0.09f, out float m) + new Vector3(0, Bone.Ankle, -0.1f - 0.06f * m), b = Climbs(0.1f, 1, L, R, 0.09f, out float n) + new Vector3(0, Bone.Ankle, -0.1f - 0.06f * n);
            ankleL = Vector3.Lerp(ankleL, a, toilSoft); ankleR = Vector3.Lerp(ankleR, b, toilSoft);
            footL = Quaternion.Slerp(footL, Quaternion.Euler(8, -8, 0), toilSoft); footR = Quaternion.Slerp(footR, Quaternion.Euler(8, 8, 0), toilSoft);
        }
    }
}
