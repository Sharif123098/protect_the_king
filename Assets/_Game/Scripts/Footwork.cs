using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// How a guard sets his feet: his own changing step, slower uphill and in armour, round the cart and never through it, and clear of everybody else.
    public sealed partial class Guard
    {
        const float Jog = 3.9f; // when he has really fallen behind, or on an order

        float gait, stride = 1, weary, ground = 1, nextGround, infront = 99; // infront: how fast he goes who walks right in front of him
        int round; // which way he goes around the cart, 0: straight on
        float roundUntil;
        Vector2 slotAt; // his place in the march, right and ahead of the king
        float slotUntil;
        bool brisk;

        /// He has come to the place he was sent to, not only to a corner of the cart.
        bool There => round == 0 && walker.Arrived;
        /// He has understood that there is danger. Some need longer than others.
        /// The cries of the others have reached him: he turns to it, hand on the weapon, but has not yet made out what it is.
        bool Stirred => Alarmed && Time.time >= Mathf.Min(stirsAt, noticeAt) && (sees != null || Walker.Flat(DangerPlace - Position).sqrMagnitude < Earshot * Earshot);
        bool Aware => Alarmed && Time.time >= noticeAt && (sees != null || Walker.Flat(DangerPlace - Position).sqrMagnitude < Earshot * Earshot);

        // ---- Where the cart stands, in metres from the king

        static float CartSide(King king) => king.Rides ? CartBody.Side : 0.8f;
        static float CartRear(King king) => king.Rides ? -CartBody.Tail : 1;
        static float CartFront(King king) => king.Rides ? CartBody.HorseAhead + 1.6f : 2.2f;

        /// A place at the wall of the carriage in a direction from the king, so far off it. On foot: beside the king.
        static Vector3 AtHull(King king, Vector3 way, float off)
        {
            var cart = Cart.Instance;
            if (!king.Rides || cart == null) return king.Position + way * (0.9f + off);
            Vector3 to = cart.transform.InverseTransformDirection(way);
            float aside = CartBody.Side / Mathf.Max(0.001f, Mathf.Abs(to.x)), along = (to.z > 0 ? CartBody.Nose : -CartBody.Tail) / Mathf.Max(0.001f, Mathf.Abs(to.z));
            return Cart.Outside(cart.transform.position + way * (Mathf.Min(aside, along) + off), Mathf.Min(off, 0.7f));
        }

        // ---- Walking

        /// Every beat: how he steps just now.
        void Stride()
        {
            float now = Time.time, speed = walker.Velocity.sqrMagnitude;
            weary = Mathf.Clamp01(weary + (speed > 0.6f ? Beat / 300 : -Beat / 50));
            float iron = duty == Duty.Shield || duty == Duty.Axeman || duty == Duty.Banner || duty == Duty.Halberd ? 0.05f : duty == Duty.Gunner || duty == Duty.Drummer || duty == Duty.Crossbow ? 0.02f : 0;
            stride = own + Sway(0.03f, 8) * 0.08f + Sway(0.13f, 9) * 0.04f - iron - weary * 0.08f - (Life != null ? (1 - Life.Share) * 0.12f : 0);
            if (now >= nextGround) { nextGround = now + Random.Range(0.35f, 0.6f); ground = Pace.At(Position, speed > 0.1f ? walker.Velocity : transform.forward); }
            bool danger = Aware || opponent != null;
            if (danger == brisk) return;
            brisk = danger;
            Shoes();
        }

        /// Nobody starts and stops at once, except in danger.
        void Shoes()
        {
            if (rides) walker.Setup(1.05f, 2.4f, brisk ? 6 : 3, brisk ? 3 : 2.2f);
            else walker.Setup(0.45f, 1.8f, brisk ? 11 : 4.5f, brisk ? 7 : 4.5f);
        }

        /// Walks to a place: never into the cart, around it if it stands in between, at the pace of a man and not of a machine.
        void Go(Vector3 place, float speed, float near = 0.4f)
        {
            bool urgent = brisk;
            place = Cart.Outside(place, rides ? 1.1f : 0.65f);
            Vector3 corner = AroundCart(place);
            if (Plants(corner)) return;
            bool passes = round != 0 && King.Instance != null && King.Instance.Velocity.sqrMagnitude > 0.2f;
            if (passes) speed = Mathf.Max(speed, King.Instance.Velocity.magnitude + 1.5f); // whoever wants to get past a rolling carriage steps out, or he never does
            if (passes != unyielding && insideSince == 0) { unyielding = passes; walker.Yield(!passes); } // the avoidance of the ground would hold him back behind it
            speed *= ground;
            if (!urgent) speed = Mathf.Min(speed * stride, passes ? Mathf.Max(infront + 0.35f, King.Instance.Velocity.magnitude + 0.6f) : Doing == "Catching up" ? 99 : infront + 0.35f);
            float from = Mathf.Clamp(gait, 0.4f, Walker.Flat(walker.Velocity).magnitude + 0.8f); // whoever stands begins slowly
            gait = Mathf.MoveTowards(from, speed, urgent ? 1.6f : speed > from ? 0.3f : 0.45f);
            walker.GoTo(corner, Mathf.Max(0.5f, gait), round == 0 ? near : 0.3f);
        }

        Vector3 trod; // the way he has walked just now
        float trodAt, plantedUntil;

        /// Nobody turns on his heel after every hop of an enemy: he plants his feet, looks, and only then goes the other way. True: he stands.
        bool Plants(Vector3 goal)
        {
            var king = King.Instance;
            float now = Time.time;
            if (rides || !brisk || king == null || king.Velocity.sqrMagnitude > 0.5f) { trod = Vector3.zero; return false; }
            if (now < plantedUntil) { walker.Stop(); gait = 0; return true; }
            Vector3 way = Walker.Flat(goal - Position), flow = Walker.Flat(walker.Velocity);
            float far = way.magnitude;
            if (trod != Vector3.zero && now < trodAt + 0.7f && far > 0.05f && Vector3.Dot(way, trod) < far * 0.1f)
            {
                trod = Vector3.zero;
                plantedUntil = now + (far > 4 ? Random.Range(0.15f, 0.35f) : Random.Range(0.4f, 0.8f));
                walker.Stop();
                gait = 0;
                return true;
            }
            if (flow.sqrMagnitude > 0.3f) { trod = flow.normalized; trodAt = now; }
            return false;
        }

        /// The next corner of the carriage on the shorter way around it, or the place itself.
        Vector3 AroundCart(Vector3 place)
        {
            var cart = Cart.Instance;
            var king = King.Instance;
            if (cart == null || king == null || !king.Rides || (Position - cart.transform.position).sqrMagnitude > 1600) { round = 0; return place; }
            float fast = Vector3.Dot(king.Velocity, cart.transform.forward), room = rides ? 1.3f : 0.75f, half = CartBody.Side + room, rear = CartBody.Tail - room, front = CartBody.HorseAhead + 1.6f + room + Mathf.Clamp(fast, 0, 5) * 0.9f, length = front - rear, wide = half * 2, all = (length + wide) * 2;
            Vector3 a = cart.transform.InverseTransformPoint(Position), b = cart.transform.InverseTransformPoint(place);
            if (b.z > CartBody.HorseAhead && b.z < front + 0.4f && Mathf.Abs(b.x) < half) // a place right under the noses of the trotting horses is meant a few steps before them
            {
                b.z = front + 0.4f;
                float level = place.y;
                place = cart.transform.TransformPoint(b);
                place.y = level;
            }
            if (a.z > CartBody.HorseAhead + 1.6f + room * 0.5f && b.z > a.z || !Crosses(a, b, half - 0.2f, rear + 0.2f, front - 0.2f)) { round = 0; return place; }
            if (Overtake(king, a, b, rear, CartBody.HorseAhead + 1.6f + room, half, Mathf.Max(0, fast), out Vector3 past)) return past;

            // Measured along the edge of the box: up its left side, across the front, down the right side, across the rear.
            float mine = Along(a), goal = Along(b), up = Mathf.Repeat(goal - mine, all);
            // Not right under the hoofs of moving horses: rather let them pass and go behind.
            float under = fast > 0.5f && a.z < front - 1.5f ? 7 : 0, down = all - up;
            if (Mathf.Repeat(length - mine, all) < up) up += under; else down += under;
            int shorter = up < down ? 1 : -1;
            if (round == 0 || Time.time > roundUntil && Mathf.Abs(up - down) > 5) { round = shorter; roundFrom = mine; roundAt = Time.time; turned = 0; }
            else if (Time.time > roundAt + 3.5f) // does he get on? If a rock or trunk bars this side, then around the other way, once. If that is barred too he waits behind.
            {
                if (Mathf.Abs(Mathf.DeltaAngle(mine / all * 360, roundFrom / all * 360)) / 360 * all < 0.7f) { round = -round; if (++turned > 1) { turned = 0; queueUntil = Time.time + 9; } }
                roundFrom = mine;
                roundAt = Time.time;
            }
            roundUntil = Time.time + 2;
            Vector3 corner = Corner(mine, round);
            if (!NavMesh.SamplePosition(corner, out _, 1.2f, NavMesh.AllAreas)) // rock or water on this side
            {
                Vector3 other = Corner(mine, -round);
                if (NavMesh.SamplePosition(other, out _, 1.2f, NavMesh.AllAreas)) { round = -round; roundUntil = Time.time + 6; corner = other; }
            }
            return corner;

            float Along(Vector3 p)
            {
                bool level = p.z > rear && p.z < front;
                if (Mathf.Abs(p.x) >= half || (level && half - Mathf.Abs(p.x) < Mathf.Min(p.z - rear, front - p.z)))
                    return p.x < 0 ? Mathf.Clamp(p.z, rear, front) - rear : length + wide + front - Mathf.Clamp(p.z, rear, front);
                return p.z > (front + rear) * 0.5f ? length + p.x + half : length * 2 + wide + half - p.x;
            }

            Vector3 Corner(float at, int hand)
            {
                int best = 0;
                float least = float.MaxValue;
                for (int i = 0; i < 4; i++)
                {
                    float where = i == 0 ? 0 : i == 1 ? length : i == 2 ? length + wide : length * 2 + wide, way = Mathf.Repeat((where - at) * hand, all);
                    if (way < 0.8f || way >= least) continue; // he is at this one already
                    least = way;
                    best = i;
                }
                // The rear corner rolls away from who comes from behind: aimed ahead of it, or he never gets past.
                Vector3 spot = cart.transform.TransformPoint(new Vector3(best < 2 ? -half : half, 0, best == 0 || best == 3 ? rear + (a.z < rear + 0.5f ? Mathf.Clamp(fast, 0, 3) * 0.7f : 0) : front));
                spot.y = Position.y;
                return spot;
            }
        }

        /// A level line runs through a box around the origin.
        static bool Crosses(Vector3 a, Vector3 b, float half, float rear, float front)
        {
            float from = 0, to = 1;
            return Clip(a.x, b.x - a.x, -half, half) && Clip(a.z, b.z - a.z, rear, front) && from < to;

            bool Clip(float start, float way, float low, float high)
            {
                if (Mathf.Abs(way) < 0.0001f) return start > low && start < high;
                float s = (low - start) / way, t = (high - start) / way;
                from = Mathf.Max(from, Mathf.Min(s, t));
                to = Mathf.Min(to, Mathf.Max(s, t));
                return from < to;
            }
        }

        /// The carriage stands between two places.
        static bool CartBetween(Vector3 a, Vector3 b)
        {
            var cart = Cart.Instance;
            return cart != null && King.Instance != null && King.Instance.Rides && Crosses(cart.transform.InverseTransformPoint(a), cart.transform.InverseTransformPoint(b), CartBody.Side, CartBody.Tail, CartBody.HorseAhead + 1.4f);
        }

        /// Every frame: whoever got into the carriage in spite of everything is put out at its side, at once when the game has just begun.
        void StayOut()
        {
            var king = King.Instance;
            var cart = Cart.Instance;
            if (cart == null || king == null || !king.Rides || (Position - king.Position).sqrMagnitude > 70) { Outdoors(); return; }
            Vector3 at = cart.transform.InverseTransformPoint(Position);
            float half = at.z < CartBody.Nose + 0.3f ? CartBody.Side + 0.3f : 1.15f, aside = half - Mathf.Abs(at.x), back = at.z - CartBody.Tail + 0.3f;
            if (aside <= 0 || back <= 0 || at.z > CartBody.HorseAhead + 1.7f) { Outdoors(); return; }
            // The avoidance of the ground drags whoever is inside along with the rolling box: off with it, and out at once if a gentle push does not do.
            if (insideSince == 0) { insideSince = Time.time; walker.Yield(false); }
            bool caught = Time.timeSinceLevelLoad < 1.5f || Time.time - insideSince > 0.6f && Mathf.Min(aside, back) > 0.35f;
            Vector3 way = back < aside ? new Vector3(0, 0, -back) : new Vector3((Mathf.Abs(at.x) < 0.1f ? number % 2 * 2 - 1 : Mathf.Sign(at.x)) * aside, 0, 0);
            walker.Nudge(cart.transform.TransformDirection(caught ? way : Vector3.ClampMagnitude(way, 3.2f * Time.deltaTime)));
        }

        float insideSince, roundFrom, roundAt;
        int turned;
        bool unyielding;

        void Outdoors()
        {
            if (insideSince == 0) return;
            insideSince = 0;
            unyielding = false;
            walker.Yield(true);
        }

        // ---- Room for everybody

        Vector3 crowd;
        float squash; // 0: nobody touches him, 1: somebody stands in him

        /// Every beat: a gentle push away from whoever is too near. A horse is as long as three men.
        void KeepClear(King king)
        {
            crowd = Vector3.zero;
            squash = 0;
            if (AtWork) return; // his hands are on the carriage
            infront = 99;
            float past = 0;
            Vector3 here = Position, going = Walker.Flat(walker.Velocity);
            float pace = going.magnitude;
            if (pace > 0.4f) going /= pace; else going = Vector3.zero;
            foreach (var g in All)
            {
                if (g == this || g == bears || g == leansOn) continue;
                Vector3 off = here - g.Position;
                if (off.x * off.x + off.z * off.z > 25 || Mathf.Abs(off.y) > 1.8f) continue;
                float weight = rides ? (g.rides ? 1 : 0.35f) : g.rides ? 1.5f : 1, need = rides && g.rides ? 1.5f : rides || g.rides ? 1.25f : brisk ? 0.85f : 1;
                for (int i = rides ? -1 : 0; i <= (rides ? 1 : 0); i++)
                    for (int k = g.rides ? -1 : 0; k <= (g.rides ? 1 : 0); k++)
                        Away(here + transform.forward * (i * 1.05f), g.Position + g.transform.forward * (k * 1.05f), need, weight);
                if (rides != g.rides) // nobody is ridden down: both swerve in time
                {
                    Vector3 rush = Walker.Flat(rides ? walker.Velocity : g.walker.Velocity), way = rides ? -off : off;
                    float fast = rush.magnitude;
                    if (fast > 2.5f)
                    {
                        rush /= fast;
                        float along = Vector3.Dot(way, rush), across = Vector3.Dot(way, new Vector3(rush.z, 0, -rush.x));
                        if (along > 0 && along < 1.5f + fast * 0.5f && Mathf.Abs(across) < 1.3f) crowd += new Vector3(rush.z, 0, -rush.x) * ((across < 0 ? -1 : 1) * (rides ? -0.35f : 0.6f));
                    }
                }
                if (going == Vector3.zero || brisk) continue;
                float ahead = -Vector3.Dot(off, going), reach = (rides ? 3.4f : 1.5f) + (g.rides ? 1.1f : 0);
                if (ahead > 0.2f && ahead < reach && Walker.Flat(off + going * ahead).sqrMagnitude < (rides || g.rides ? 0.8f : 0.25f)) { infront = Mathf.Min(infront, Mathf.Max(0.4f, Vector3.Dot(g.walker.Velocity, going))); past = Vector3.Dot(off, new Vector3(going.z, 0, -going.x)) < 0 ? -1 : 1; }
            }
            if (past != 0 && gait > infront + 0.25f) crowd += new Vector3(going.z, 0, -going.x) * (past * 0.22f); // he is slower: past him
            foreach (var lying in Fallen) if (lying != patient) Away(here, lying.Middle, 1, 0.8f);
            foreach (var t in Threat.All) if (t.Alive && !t.Hidden) Away(here, t.Position, t.Girth + 0.55f, 1);
            if (player != null && !aboard && Mathf.Abs(player.position.y - 1 - here.y) < 1.6f) Away(here, player.position, rides ? 1.4f : 0.95f, 1.2f);
            if (king != null && !king.Rides) Away(here, king.Position, 1, 1.3f);
            crowd = Vector3.ClampMagnitude(crowd * (2.4f + squash * 3), (brisk ? 2.2f : 1.1f) + squash * 2.2f); // in peace nobody jumps aside, but nobody stands in another either
            if (king != null && king.Rides && (here - king.Position).sqrMagnitude < 200)
                for (int i = rides ? -1 : 0; i <= (rides ? 1 : 0); i++)
                {
                    Vector3 at = here + transform.forward * (i * 1.05f);
                    crowd += Vector3.ClampMagnitude(Walker.Flat(Cart.Outside(at, rides ? 0.75f : 0.5f) - at) * 4, 2);
                }
            // The horses come up behind him: out of their track.
            if (king != null && king.Rides && king.Velocity.sqrMagnitude > 0.2f && Cart.Instance != null)
            {
                Vector3 at = Cart.Instance.transform.InverseTransformPoint(here);
                float front = CartBody.HorseAhead + 1.6f, fast = king.Velocity.magnitude;
                if (at.z > front - 0.5f && at.z < front + (rides ? 3 : 1.5f) + fast * 1.2f && Mathf.Abs(at.x) < (rides ? 2.1f : 1.5f) && Vector3.Dot(walker.Velocity, king.Heading) < fast - 0.25f)
                {
                    if (rides && phase == Phase.Looking) phase = Phase.None;
                    float hand = Mathf.Abs(at.x) > 0.2f ? Mathf.Sign(at.x) : roomLeft > roomRight ? -1 : 1;
                    crowd += Cart.Instance.transform.right * (hand * 1.6f);
                    if (pastime != Pastime.None) EndPastime();
                }
            }
            walker.Drift(crowd.sqrMagnitude > 0.02f ? crowd : Vector3.zero);
        }

        void Away(Vector3 mine, Vector3 other, float need, float weight)
        {
            float x = mine.x - other.x, z = mine.z - other.z, d = x * x + z * z;
            if (d >= need * need) return;
            d = Mathf.Sqrt(d);
            squash = Mathf.Max(squash, 1 - d / 0.72f);
            crowd += (d > 0.05f ? new Vector3(x / d, 0, z / d) : transform.right * (number % 2 * 2 - 1)) * ((need - d) / need * weight);
        }

        /// His place in the march, so that nobody else has the same: whoever has the higher number makes way along the road.
        Vector2 Spaced(Vector2 at)
        {
            float now = Time.time;
            for (int turn = 0; turn < 2; turn++)
                foreach (var g in All)
                {
                    if (g.number >= number) break;
                    if (now > g.slotUntil) continue;
                    Vector2 off = at - g.slotAt;
                    if (Mathf.Abs(off.x) >= 1.25f || Mathf.Abs(off.y) >= 1.25f) continue;
                    float hand = Mathf.Abs(off.y) < 0.3f ? number % 2 * 2 - 1 : Mathf.Sign(off.y);
                    at.y = g.slotAt.y + hand * 1.3f;
                }
            slotAt = at;
            slotUntil = now + 0.6f;
            return at;
        }
    }
}
