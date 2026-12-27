using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// An animal that is led by something else than its own wishes: the hound of the escort.
    public sealed partial class Animal
    {
        static NavMeshPath track;
        static readonly Vector3[] corners = new Vector3[4];
        float bark, leap, spin;
        Vector3 facing;

        /// Bigger than its kind. Call after Build.
        internal void Grow(float times) => frame.localScale *= times;

        /// Runs to a place, around what is in the way.
        internal void Lead(Vector3 place, float quick)
        {
            Vector3 here = transform.position;
            facing = Vector3.zero;
            if (NavMesh.Raycast(here, place, out _, NavMesh.AllAreas))
            {
                if (track == null) track = new NavMeshPath();
                if (NavMesh.SamplePosition(place, out var on, 2, NavMesh.AllAreas) && NavMesh.SamplePosition(here, out var from, 1, NavMesh.AllAreas) && NavMesh.CalculatePath(from.position, on.position, NavMesh.AllAreas, track))
                {
                    int turns = track.GetCornersNonAlloc(corners);
                    for (int i = 1; i < turns; i++) { place = corners[i]; if (Walker.Flat(place - here).sqrMagnitude > 0.3f) break; } // not the one it has reached already
                }
            }
            if (Walker.Flat(place - here).sqrMagnitude < 0.03f) return;
            goal = place;
            pace = quick;
            going = true;
            act = Act.Stand;
            yawTo = 0;
            wag = 0.3f;
        }

        /// Stays where it is, looking some way.
        internal void Stay(bool sits, bool sniffs, bool lies, Vector3 way)
        {
            going = false;
            act = sits ? Act.Sit : sniffs ? Act.Eat : lies ? Act.Lie : Act.Stand;
            facing = Walker.Flat(way);
            wag = sits ? 0.8f : 0.1f;
        }

        internal void Bark() => bark = 1;
        internal void Leap() => leap = 1;

        internal void Place(Vector3 at)
        {
            if (!NavMesh.SamplePosition(at, out var on, 3, NavMesh.AllAreas)) return;
            transform.position = goal = on.position;
            foreY = hindY = on.position.y;
            going = false;
        }

        /// Beside a man in the menu: moves its legs as fast as it is taken along, and sits down when he stands.
        internal void Tag(float dt, float made, bool sits)
        {
            if (f == null) Settle();
            act = sits ? Act.Sit : Act.Stand;
            wag = sits ? 0.5f : 0.1f;
            speed = Mathf.Lerp(speed, made / Mathf.Max(dt, 0.001f), 1 - Mathf.Exp(-8 * dt));
            Step(made / size, 0, dt);
            Pose(dt);
        }

        internal void Heel(float dt, Vector3 eye)
        {
            spin = 0;
            if (!going && facing.sqrMagnitude > 0.01f && sit < 0.15f && lie < 0.15f)
            {
                float off = Vector3.SignedAngle(heading, facing, Vector3.up);
                if (Mathf.Abs(off) > 6) { spin = Mathf.Clamp(off * Mathf.Min(1, dt * 6), -240 * dt, 240 * dt); heading = Quaternion.Euler(0, spin, 0) * heading; }
            }
            Follow(dt, eye);
        }
    }
}
