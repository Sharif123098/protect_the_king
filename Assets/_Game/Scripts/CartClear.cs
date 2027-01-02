using UnityEngine;

namespace ProtectTheKing
{
    /// The carriage is solid: whoever got into its walls in spite of everything is put out at the nearest side that is free. Soldiers and the guards of the castle both ask here.
    public sealed partial class Cart
    {
        const float Patience = 0.2f; // so long a gentle push may take

        /// Is somebody of this width within the walls or between the horses? way: how he gets out on the shortest way, in the measure of the carriage.
        bool Within(Vector3 place, int hand, out Vector3 way, out float deep)
        {
            way = Vector3.zero;
            deep = 0;
            Vector3 at = transform.InverseTransformPoint(place);
            if (Mathf.Abs(at.y) > 2.5f || at.z > CartBody.HorseAhead + 1.7f) return false;
            float half = at.z < CartBody.Nose + 0.3f ? CartBody.Side + 0.3f : 1.15f, aside = half - Mathf.Abs(at.x), back = at.z - CartBody.Tail + 0.3f;
            if (aside <= 0 || back <= 0) return false;
            float side = Mathf.Abs(at.x) < 0.1f ? hand : Mathf.Sign(at.x);
            way = back < aside ? new Vector3(0, 0, -back) : new Vector3(side * aside, 0, 0);
            deep = Mathf.Min(aside, back);
            return true;
        }

        /// Every frame for everybody who walks near it. since: when he got in, 0 while he is outside. True: he is still within.
        internal static bool PutOut(Walker who, int hand, ref float since)
        {
            var cart = Instance;
            if (cart == null || !cart.isActiveAndEnabled) { since = 0; return false; }
            Vector3 here = who.Place;
            if ((here - cart.transform.position).sqrMagnitude > 64 || !cart.Within(here, hand, out var way, out float deep)) { since = 0; return false; }
            if (since == 0) since = Time.time;
            bool atOnce = Time.timeSinceLevelLoad < 1.5f || Time.time > since + Patience && deep > 0.35f;
            if (!atOnce) { who.Nudge(cart.transform.TransformDirection(Vector3.ClampMagnitude(way, 3.2f * Time.deltaTime))); return true; }
            // A wall or a rock may bar the nearest side: then over the other one, or behind it.
            float across = cart.transform.InverseTransformPoint(here).x, side = Mathf.Sign(way.x == 0 ? hand : way.x), edge = CartBody.Side + 0.45f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 local = i < 2 ? new Vector3((i == 0 ? side : -side) * edge - across, 0, 0) : new Vector3(0, 0, CartBody.Tail - 0.5f - cart.transform.InverseTransformPoint(here).z);
                if (who.Stand(here + cart.transform.TransformDirection(local), 0.7f)) return false;
            }
            return true;
        }
    }
}
