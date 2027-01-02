using UnityEngine;

namespace ProtectTheKing
{
    /// A light hand on the aim: when the middle of the view comes close to an enemy it is drawn to his body, slows down a little on it and goes along with him when he walks.
    /// It is only a nudge. Whoever turns away is free at once, and nothing holds him for a moment after that.
    public static class AimHelp
    {
        const float FarBlade = 7, FarShot = 34;          // metres
        const float Wide = 1.1f, Least = 3.2f, Most = 11; // how near the view must come: metres beside the body, and the degrees between which that counts
        const float Draws = 5, Fastest = 15, Goes = 0.45f, Holds = 0.35f; // share of the way in a second, degrees in a second, share of his own walk, share of the turn that is taken off on the body
        const float Free = 0.45f;                        // seconds without help after turning away

        static Threat held;
        static float looksAt, freeUntil, seenAt;
        static Vector2 was; // where he stood in the view: degrees to the right and up

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { held = null; looksAt = freeUntil = 0; seenAt = -1; TestHand = Vector2.zero; }

        /// For tests: a thumb that turns so many degrees in a second.
        internal static Vector2 TestHand;
        /// For tests: whom it holds, and how far beside him the view is, in degrees.
        internal static string Tell(Transform eye) { var t = Threat.Nearest(eye.position, FarShot); if (t == null) return "nobody"; Vector2 at = Seen(eye, t.Position + Vector3.up * 1.1f); return (held != null ? "holds " : "free ") + t.Title + ", " + at.x.ToString("0.0") + " right " + at.y.ToString("0.0") + " up, " + (t.Position - eye.position).magnitude.ToString("0.0") + " m"; }

        /// What the hand wants to turn, in degrees to the right and up; gives back what the view shall turn.
        public static Vector2 Steady(Vector2 hand, Transform eye, float dt)
        {
            hand += TestHand * dt;
            if (dt <= 0 || Phone.Help <= 0 || !Wanted()) { held = null; return hand; }
            float now = Time.time;
            bool blade = Arsenal.Instance == null || Arsenal.Instance.Weapon == Weapon.Sword;
            if (now >= looksAt) { looksAt = now + 0.1f; var one = Find(eye, blade); if (one != held) { held = one; seenAt = -1; } }
            if (held == null || !held.Alive) { held = null; return hand; }

            Vector3 feet = held.Position;
            float high = Mathf.Max(1, held.Height > 0 ? held.Height : 1.75f), away = (feet - eye.position).magnitude;
            // The nearest place on his body: whoever aims at the head stays at the head.
            Vector2 low = Seen(eye, feet + Vector3.up * 0.45f), top = Seen(eye, feet + Vector3.up * (high - 0.12f));
            var off = new Vector2((low.x + top.x) * 0.5f, Mathf.Clamp(0, low.y, top.y));
            float body = Mathf.Atan2(held.Girth * 0.55f, away) * Mathf.Rad2Deg, reach = Reach(away);
            off.x = Mathf.Sign(off.x) * Mathf.Max(0, Mathf.Abs(off.x) - body);
            float beside = off.magnitude;

            // How far he himself has gone in the view since the last frame, without our own turning.
            float yaw = eye.eulerAngles.y, pitch = -eye.eulerAngles.x;
            var at = new Vector2((low.x + top.x) * 0.5f + yaw, (low.y + top.y) * 0.5f + pitch);
            var walked = seenAt < 0 ? Vector2.zero : new Vector2(Mathf.DeltaAngle(was.x, at.x), Mathf.DeltaAngle(was.y, at.y));
            was = at;
            seenAt = now;

            if (beside > reach) return hand;
            float pace = hand.magnitude / dt;
            // Away from him: nothing holds.
            bool leaves = pace > 12 && (beside > 0.05f ? Vector2.Dot(hand, off) < 0 : pace > 55);
            if (leaves) freeUntil = now + Free;
            if (now < freeUntil) return hand;

            float near = 1 - beside / reach;
            near *= near * (3 - 2 * near);
            var drawn = Vector2.ClampMagnitude(off * (Draws * dt), Fastest * dt) * near;
            drawn.y *= 0.6f;
            walked = Vector2.ClampMagnitude(walked, 40 * dt) * (Goes * near);
            return hand * (1 - Holds * near) + (drawn + walked) * Phone.Help;
        }

        static bool Wanted()
        {
            if (Time.timeScale == 0 || Journey.Over || Story.Plays || Choices.Open) return false;
            var commander = Commander.Instance;
            var cart = Cart.Instance;
            return !(commander != null && commander.WheelOpen) && !(cart != null && cart.Driving);
        }

        static float Reach(float away) => Mathf.Clamp(Mathf.Atan2(Wide, away) * Mathf.Rad2Deg, Least, Most);

        /// Where a place stands in the view: degrees to the right and up of its middle.
        static Vector2 Seen(Transform eye, Vector3 place)
        {
            Vector3 to = eye.InverseTransformDirection(place - eye.position);
            return new Vector2(Mathf.Atan2(to.x, to.z), Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude)) * Mathf.Rad2Deg;
        }

        /// The one nearest to the middle of the view. Only whom one can see: it must not betray anybody behind a tree or in the fog.
        static Threat Find(Transform eye, bool blade)
        {
            Threat best = null;
            float least = 1, far = Mathf.Min(blade ? FarBlade : FarShot, FogWeather.DistanceAt(RenderSettings.fogDensity));
            Vector3 from = eye.position;
            foreach (var one in Threat.All)
            {
                if (!one.Alive || one.Hidden) continue;
                float away = (one.Position - from).magnitude;
                if (away > far || away < 0.4f) continue;
                Vector2 off = Seen(eye, one.Position + Vector3.up * 1.1f);
                off.y *= 0.5f; // a body is tall
                float share = off.magnitude / (Reach(away) * 1.25f) * (one == held ? 0.75f : 1);
                if (share < least) { least = share; best = one; }
            }
            if (best == null || best == held) return best;
            Vector3 chest = best.Position + Vector3.up * 1.2f;
            return Physics.Linecast(from, chest, out var wall, 1, QueryTriggerInteraction.Ignore) && (wall.point - chest).sqrMagnitude > 1 ? null : best;
        }
    }
}
