using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Every man keeps the place the player has given him. Whoever stands far out holds his post there; those near the carriage defend it. Nobody wanders off, not even in a fight.
    public sealed partial class Guard
    {
        /// Homes further from the king than this are posts of their own: they do not come running for everything.
        const float NearKing = 15;

        Vector2 Own => ArmyPlan.Home(number);
        internal bool Outpost { get { Vector2 at = Own; return at.x * at.x + at.y * at.y > NearKing * NearKing; } }
        /// He leaves his post for nobody, only when he goes with the commander or on an order.
        bool Stands => duty == Duty.Torch || Outpost;

        /// So far he may be from his post before he has to turn back: little while it is calm, more in a fight, a horseman more than a man on foot.
        float Tether => (opponent != null || mark != null || Aware ? 11 : 6.5f) + (rides ? 7 : 0);

        /// Where on the ground the player has put him, as the king drives now.
        internal Vector3 Post
        {
            get
            {
                var king = King.Instance;
                if (king == null) return Position;
                Vector2 at = Within(king, Own);
                Vector3 on = OnRoad(king, 0, at.y, out Vector3 way);
                return on + new Vector3(way.z, 0, -way.x) * at.x;
            }
        }

        /// The road has two ends: whoever would be before or behind them stands there in a loose crowd until there is road for him again.
        Vector2 Within(King king, Vector2 at)
        {
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 3 || Mathf.Abs(at.y) < 14) return at;
            int crowd = number % 9;
            float ahead = (path.Count - 3 - king.PathIndex) * 2 - crowd * 1.4f, behind = -king.PathIndex * 2 + crowd * 1.4f;
            if (at.y > 0 && at.y > ahead) return new Vector2(Mathf.Clamp(at.x, -2, 2) + (number % 3 - 1) * 1.2f, Mathf.Max(Mathf.Min(at.y, 12), ahead));
            if (at.y < 0 && at.y < behind) return new Vector2(Mathf.Clamp(at.x, -2, 2) + (number % 3 - 1) * 1.2f, Mathf.Min(Mathf.Max(at.y, -9), behind));
            return at;
        }

        /// He has been carried off too far, by a fight or by hurry: back to his post before anything else. True while he goes.
        bool Return(King king)
        {
            Vector3 to = Walker.Flat(Post - Position);
            float away = to.magnitude;
            if (away < (returns ? 5 : 16)) { returns = false; return false; }
            returns = true;
            crouched = false;
            phase = Phase.None;
            if (pastime != Pastime.None) EndPastime();
            Say("Catching up");
            Go(Position + to * Mathf.Min(1, 24 / away), brisk || away > 30 ? Run : Jog);
            return true;
        }
        bool returns;

        /// In danger: at his post, weapon or light towards it, with a few steps to and fro. He does not run together with the others.
        void HoldPost(King king, string doing)
        {
            float now = Time.time;
            Vector3 way = Walker.Flat(DangerPlace - Position);
            way = way.sqrMagnitude > 1 ? way.normalized : king.Heading;
            if (now >= postShiftAt || postShiftAt > now + 20)
            {
                postShiftAt = now + Random.Range(4f, 9f);
                postShift = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(-1.2f, 1.2f));
                postWay = way;
            }
            Vector3 slot = Post + new Vector3(postShift.x, 0, postShift.y) + postWay * (duty == Duty.Torch ? 0.8f : 1.2f);
            Keep(slot, king.Heading, king.Velocity.magnitude, way, Run, 1.6f, doing);
            if (now < nextTrick || walker.Velocity.sqrMagnitude > 1) return;
            nextTrick = now + Random.Range(3.5f, 7);
            if (figure != null && !rides) figure.Play(duty == Duty.Torch || duty == Duty.Banner ? Gesture.RaiseLight : Random.value < 0.5f ? Gesture.LookAround : Gesture.Point);
        }
        Vector2 postShift;
        Vector3 postWay; // he turns to the danger at once, but does not walk after every hop of it
        float postShiftAt;

        /// For tests: how he is getting past the carriage.
        internal string TestWay => (round != 0 ? "round" + round : Time.time < queueUntil ? "queue" : "free") + (resting ? " rests" : "") + (returns ? " returns" : "");
        internal Threat TestFoe => opponent != null ? opponent : Standing(mark) ? mark : null;
        internal Threat TestMinds => minds;
        internal bool TestTense => stance != Stance.Easy;
        internal bool SentAway => errand != Errand.None || patient != null || bears != null || leansOn != null;
        internal Vector3 PushedNow => walker.Pushed;

        // ---- Past the carriage

        float queueUntil, queueSide, passBest, passAt, passSeen, failedAt;
        int passSide, failed; // -1: past its left side, 1: right

        /// From behind the carriage to a place beside or before it: he makes up his mind for one side and keeps to it, or he strolls after it until there is room. Never left and right by turns.
        /// a, b: where he is and where he wants to go, as the carriage sees it. False when that is not what he is about.
        bool Overtake(King king, Vector3 a, Vector3 b, float rear, float front, float half, float fast, out Vector3 spot)
        {
            float now = Time.time;
            spot = default;
            if (passSide != 0 && (b.z < rear + 1 || a.z > Mathf.Min(b.z, front) - 0.3f || now > passSeen + 1.5f || passSeen > now)) passSide = 0;
            if (passSide == 0)
            {
                if (a.z > rear + 0.8f || b.z < rear + 1) return false;
                if (now < queueUntil && queueUntil < now + 20) { spot = Queue(rear, fast); return true; }
                float need = CartSide(king) + (rides ? 1.4f : 0.65f), left = Mathf.Min(RoomAt(king, 0, -1), RoomAt(king, 8, -1)), right = Mathf.Min(RoomAt(king, 0, 1), RoomAt(king, 8, 1));
                int hand = Mathf.Abs(b.x) > 0.3f ? b.x < 0 ? -1 : 1 : left > right ? -1 : 1;
                if (Room(hand) < need || failed == hand && now < failedAt + 25 && failedAt <= now) hand = -hand;
                if (Room(hand) < need) { queueUntil = now + (brisk ? 1.5f : 4); spot = Queue(rear, fast); return true; }
                passSide = hand;
                passBest = a.z;
                passAt = now;
                float Room(int side) => side < 0 ? left : right;
            }
            passSeen = now;
            if (a.z > passBest + 0.8f) { passBest = a.z; passAt = now; }
            else if (now > passAt + 6 || passAt > now) // something bars that side
            {
                failed = passSide;
                failedAt = now;
                passSide = 0;
                queueUntil = now + (brisk ? 2 : 10);
                spot = Queue(rear, fast);
                return true;
            }
            round = passSide < 0 ? 1 : -1;
            roundUntil = now + 2;
            bool clear = a.x * passSide > half - 0.4f; // first out beside it, then along its wall
            float limit = 99;
            foreach (var g in All) // one behind the other, not through each other; who has turned to something else is no longer in the file
            {
                if (g == this || g.passSide != passSide || now > g.passSeen + 0.7f || (g.Position - Position).sqrMagnitude > 25) continue;
                float his = Cart.Instance.transform.InverseTransformPoint(g.Position).z;
                if (his > a.z || his == a.z && g.number < number) limit = Mathf.Min(limit, his - 1.3f);
            }
            spot = Ground(new Vector3(passSide * (half + 0.1f), 0, Mathf.Min(limit, clear ? Mathf.Min(Mathf.Min(front + 0.6f, b.z + 0.6f), a.z + 3.5f) : Mathf.Min(a.z, rear - 0.2f) + 0.5f) + fast * 0.9f));
            return true;
        }

        /// A place in the loose file behind the carriage.
        Vector3 Queue(float rear, float fast)
        {
            round = 0;
            float now = Time.time;
            int before = 0;
            foreach (var g in All) if (g.number < number && g.queueUntil > now && g.queueUntil < now + 20) before++;
            queueSide = Mathf.MoveTowards(queueSide, before % 2 == 0 ? -0.75f : 0.75f, 0.05f);
            return Ground(new Vector3(queueSide, 0, rear - 1.2f - before / 2 * 1.7f + fast * 0.9f));
        }

        Vector3 Ground(Vector3 inCart)
        {
            Vector3 at = Cart.Instance.transform.TransformPoint(inCart);
            at.y = Position.y;
            return at;
        }
    }
}
