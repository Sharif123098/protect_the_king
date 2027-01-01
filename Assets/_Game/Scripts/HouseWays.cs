using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the signs of the castle ask about the houses in its wall.
    public sealed partial class HouseLife
    {
        /// The place of a kind that is nearest to another: where it lies, and for a room its door to the yard.
        internal static bool Where(HouseHaunt haunt, bool inside, Vector3 near, out Vector3 at)
        {
            at = default;
            if (Instance == null) return false;
            float least = float.MaxValue;
            foreach (var place in Instance.places) { float far = (place.middle - near).sqrMagnitude; if (place.haunt == haunt && place.inside == inside && far < least) { least = far; at = place.middle; } }
            return least < float.MaxValue && (!inside || Out(at, out at));
        }

        /// The nearest door to the yard.
        internal static bool Out(Vector3 from, out Vector3 door)
        {
            door = from;
            if (Instance == null) return false;
            float least = float.MaxValue;
            foreach (var one in Instance.doors) { float far = (one - from).sqrMagnitude; if (far < least) { least = far; door = one; } }
            return least < 40 * 40;
        }

        const float Inner = 2.15f; // metres from the line where the rooms open into each other to the place before the door, see LodgeHouse

        /// The walkable ground knows nothing of the walls of a room, and not every room has a door to the yard. Who is in one: where he has to go next to come out.
        internal static bool Leave(Vector3 me, out Vector3 step)
        {
            step = me;
            if (Instance == null || !Physics.Raycast(me + Vector3.up, Vector3.up, 5, ~0, QueryTriggerInteraction.Ignore)) return false;
            float room = 9 * 9, least = 30;
            Vector3 middle = me;
            Transform inner = null;
            foreach (var place in Instance.places) { float far = (place.middle - me).sqrMagnitude; if (place.inside && place.inner != null && far < room) { room = far; inner = place.inner.transform; middle = place.middle; } }
            if (inner == null) return false;
            Vector3 yard = inner.forward, along = inner.right;
            if (Mathf.Abs(Vector3.Dot(me - middle, yard)) > 4 || Mathf.Abs(me.y - middle.y) > 2) return false; // under some other roof
            foreach (var door in Instance.doors)
            {
                float ahead = Vector3.Dot(door - me, yard), aside = Vector3.Dot(door - me, along), off = Mathf.Abs(aside);
                if (ahead < 0.9f || ahead > Inner + 6.5f || off > least) continue;
                least = off;
                step = off < 0.45f ? door : me + yard * (ahead - Inner) + along * (Mathf.Abs(ahead - Inner) > 0.3f ? Mathf.Clamp(aside, -0.8f, 0.8f) : aside); // never a point right before his feet: the arrow would spin
            }
            return least < 30;
        }

        internal static void Doors(List<Vector3> into) { if (Instance != null) into.AddRange(Instance.doors); }
    }
}
