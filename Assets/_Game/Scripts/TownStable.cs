using UnityEngine;

namespace ProtectTheKing
{
    /// The stable hand waters the horses of the carriage while they stand at the rail.
    public sealed partial class Townsman
    {
        int watered = -1, walks;
        float waterAt;
        HandLoad bucket;

        /// For test plays: he comes with a full bucket at once.
        internal static string TestWater()
        {
            foreach (var one in All) if (one.castle && one.title == "Stable boy")
            {
                if (one.acting) return "the stable boy is busy";
                one.Leave(); one.transform.position = Cart.Instance.HorseOf(0).transform.TransformPoint(1.6f, 0, 3.4f); one.Figure.Rest(); one.Figure.Hold(Held.Bucket); one.busyUntil = 0; one.dayAt = Time.time + 90;
                bool found = one.Thirsty();
                if (found) { Vector3 near = Cart.Instance.HorseOf(one.watered).transform.TransformPoint(1.6f, 0, 3.4f); one.transform.position = one.stand = one.goal = near; one.going = false; one.plan = Plan.Water; one.leg = 3; one.stage = 10; }
                return "stable boy: " + (found ? "to horse " + one.watered : "no horse at the rail, loose " + Cart.Instance.Loose(0) + Cart.Instance.Loose(1) + ", " + Vector3.Distance(Cart.Instance.HorseOf(0).transform.position, one.transform.position) + " m");
            }
            return "no stable boy";
        }

        /// A horse is there that he can bring water to.
        bool Thirsty()
        {
            if (!castle || !CastleLife.Home || Cart.Instance == null) return false;
            for (int k = 1; k <= 2; k++)
            {
                int i = (Mathf.Max(0, watered) + k) % 2;
                if (!Cart.Instance.Loose(i) || (Cart.Instance.HorseOf(i).transform.position - transform.position).sqrMagnitude > 45 * 45) continue;
                watered = i; walks = 0;
                return true;
            }
            return false;
        }

        /// Stage 10: he goes to its head. 11: it drinks out of the bucket that he holds under its mouth. 12: he takes the empty bucket back.
        void Waters(float now)
        {
            var cart = Cart.Instance;
            bool gone = cart == null || !cart.Loose(watered);
            if (gone) { if (bucket != null) bucket.LetGo(); Figure.Rest(); Figure.Hold(Held.None); stage = 3; return; }
            var horse = cart.HorseOf(watered);
            Vector3 ahead = Walker.Flat(horse.transform.forward).normalized, aside = new Vector3(ahead.z, 0, -ahead.x), mouth = horse.transform.position + ahead * 1.5f;
            if (stage == 10)
            {
                float hand = Vector3.Dot(transform.position - mouth, aside) < 0 ? -1 : 1;
                Vector3 place = mouth + (aside * hand * 0.9f + ahead * 0.35f).normalized * 0.56f;
                if (Walker.Flat(place - transform.position).magnitude > 0.3f && ++walks < 6) { Figure.Rest(); GoTo(place, natural); return; }
                stand = transform.position;
                Face(mouth - transform.position);
                if (Walker.Flat(mouth - transform.position).magnitude > 1.1f) { stage = 3; return; } // no way to it
                if (walks < 50) { walks = 50; busyUntil = now + 0.8f; return; }
                Vector3 hangs = Figure.Hand(true) + Vector3.down * 0.47f;
                Figure.Hold(Held.None);
                bucket = HandLoad.Lay(Held.Bucket, hangs, transform.rotation, Figure);
                bucket.Grab(Figure);
                bucket.Bring(new Vector3(mouth.x, transform.position.y + 0.72f, mouth.z), transform.rotation, 1.4f, 0);
                bucket.Water(horse);
                bucket.Tip(14);
                busyUntil = now + Between(9, 15);
                stage = 11;
                return;
            }
            if (stage == 11 && bucket != null && bucket.InHands)
            {
                bucket.Raise(0.9f);
                bucket.Water(null);
                bucket.Tip(0);
                busyUntil = now + 1.1f;
                stage = 12;
                return;
            }
            if (bucket != null) { bucket.LetGo(); Destroy(bucket.gameObject); }
            bucket = null;
            Figure.Rest();
            Figure.Hold(Held.Bucket);
            Made();
            Once(Gesture.Nod, now, 0.5f);
            stage = 3;
        }
    }
}
