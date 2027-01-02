using UnityEngine;

namespace ProtectTheKing
{
    /// How the carriage goes along the road: on one smooth curve through the points, with the weight of a carriage. It gathers way slowly, rolls out slowly, and its speed never depends on where the next point lies.
    public sealed partial class King
    {
        const float Gathers = 0.95f, Brakes = 2.1f, Widest = 1.5f; // metres per second squared; how far beside the middle it may be driven
        const float Spacing = 2; // metres between two points of the road, about

        float along = -1, wish, pace, push, sideways; // along: the point of the road, with its fraction; push: how hard it speeds up just now
        Vector3 off, way = Vector3.forward; // off: how far he is still from the curve, as when he got in beside it

        /// Asks for a speed; the carriage takes its time to reach it.
        void Ride(float speed) => wish = speed;

        /// A place on the curve, at a point of the road with its fraction. Three of four points pull on it at any time, so neither the way nor the bend ever jumps.
        static Vector3 Curve(RoyalPath path, float at, out Vector3 along)
        {
            int i = Mathf.FloorToInt(at);
            float t = at - i, u = 1 - t, tt = t * t, ttt = tt * t;
            Vector3 a = path[i - 1], b = path[i], c = path[i + 1], d = path[i + 2];
            along = (a * (-u * u) + b * (3 * tt - 4 * t) + c * (-3 * tt + 2 * t + 1) + d * tt) * 0.5f;
            return (a * (u * u * u) + b * (3 * ttt - 6 * tt + 4) + c * (-3 * ttt + 3 * tt + 3 * t + 1) + d * ttt) / 6;
        }

        /// Where the road will have led the carriage so many metres on, as it is driven now.
        internal Vector3 Before(float metres)
        {
            Vector3 place = Curve(RoyalPath.Instance, Mathf.Max(0, along) + metres / Spacing, out var on);
            on = Walker.Flat(on).normalized;
            return place + new Vector3(on.z, 0, -on.x) * aside;
        }

        /// Every frame.
        void Roll(float dt)
        {
            if (!Rides || Acting || !HasPath || dt <= 0) { along = -1; pace = push = wish = sideways = 0; return; }
            var path = RoyalPath.Instance;
            Vector3 here = walker.Place;
            Vector3 middle = along < 0 ? here : Curve(path, along, out _) + Right * aside + off;
            if (along < 0 || Walker.Flat(here - middle).sqrMagnitude > 1) Join(path, here);

            // The reins are leaned on, not switched: it swings out and comes back, and only while it rolls.
            float leans = Driven && gear > 0 ? steers * 0.95f : Driven ? 0 : Mathf.Clamp(-aside, -0.3f, 0.3f);
            if (leans * aside > 0) leans *= Mathf.Clamp01((Widest - Mathf.Abs(aside)) / 0.5f);
            sideways = Mathf.Lerp(sideways, leans * Mathf.Clamp01(pace / 2), 1 - Mathf.Exp(-3 * dt));
            aside = Mathf.Clamp(aside + sideways * dt, -Widest, Widest);

            push = Mathf.MoveTowards(push, Mathf.Clamp((wish - pace) * 1.6f, -Brakes, Gathers), dt * 4);
            pace = Mathf.Max(0, pace + push * dt);
            if (wish <= 0 && pace < 0.06f) pace = push = 0;
            if (pace == 0) return;

            Curve(path, along, out var on);
            along = Mathf.Min(along + pace * dt / Mathf.Max(0.5f, Walker.Flat(on).magnitude), path.Count - 1);
            Vector3 place = Curve(path, along, out on);
            on = Walker.Flat(on);
            if (on.sqrMagnitude > 0.01f) way = on.normalized;
            off = Vector3.MoveTowards(off, Vector3.zero, dt * 0.25f * pace);
            walker.Nudge(Walker.Flat(place + Right * aside + off - here));
        }

        Vector3 Right => new Vector3(way.z, 0, -way.x);

        /// Finds the place on the curve where he is now.
        void Join(RoyalPath path, Vector3 here)
        {
            int near = path.Nearest(here, PathIndex, 12);
            along = near;
            for (int i = 0; i < 3; i++) // a few steps are enough: the points lie close
            {
                Vector3 place = Curve(path, along, out var on);
                on = Walker.Flat(on);
                if (on.sqrMagnitude < 0.01f) break;
                way = on.normalized;
                along = Mathf.Clamp(along + Vector3.Dot(Walker.Flat(here - place), on) / on.sqrMagnitude, Mathf.Max(0, near - 2), near + 2);
            }
            off = Walker.Flat(here - Curve(path, along, out _) - Right * aside);
        }
    }
}
