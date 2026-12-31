using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// What a blow sets free: the body falls with the speed it had and the push it got, see Tumble. The mind only follows after it, and gets it up again.
    public sealed partial class Creature
    {
        Vector3 going; // how fast it went when it was struck
        float hitAt = -9, standAt, reelAt;
        bool falls; // dead already, but still in the air
        int lamed; // legs that limp: 1 left, 2 right

        /// It has limbs that can give way: neither a tree nor a ghost.
        bool Topples => Kind != Kind.Rootfiend && Kind != Kind.Wraith;

        /// Metres per second that the blow gives to the place it strikes.
        float Kick => Hard * sways[(int)Kind] * (part == BodyPart.Head ? 4.4f : part >= BodyPart.ArmL ? 3.6f : 3) * (hit.weapon == Weapon.Gun ? 1.15f : hit.weapon == Weapon.Bow ? 0.85f : 1);

        /// A blow or a shot that really goes into the skull, not one that only passes near it.
        bool Clean(in Blow blow)
        {
            if (blow.weapon == Weapon.Bow && blow.damage < 18) return false; // a bow that was hardly drawn
            Vector3 head = body.Spot(BodyPart.Head), from = blow.place, way = blow.way;
            bool blade = blow.weapon == Weapon.Sword;
            if (blade) { if (Ambushes.Eye == null) return false; from = Ambushes.Eye.position; way = Ambushes.Eye.forward; }
            return Vector3.Cross(head - from, way).magnitude < (blade ? 0.15f : 0.18f) * Mathf.Max(1, body.Tall);
        }

        /// Nothing holds it up any more. speed: how fast it goes just now.
        void Collapse(Vector3 speed)
        {
            slide = Vector3.zero;
            spun = 0;
            bool leg = part >= BodyPart.LegL, head = part == BodyPart.Head;
            Vector3 way = (hit.way + Vector3.up * (head ? 0.12f : 0.05f)).normalized;
            if (Topples && body.Topple(speed, hitPlace, way, Time.time - hitAt < 0.1f ? Kick : 0, true, leg ? part - BodyPart.LegL : -1, head ? 0.05f : Random.Range(0.08f, 0.24f))) return;
            body.Play(CreatureMove.Die);
            if (!Topples) return;
            // Too far away to be seen well: the simple way.
            slide = Vector3.ClampMagnitude(speed * 0.7f + Walker.Flat(hit.way) * (Hard * (hit.weapon == Weapon.Gun ? 2.6f : 1.3f)), 6);
            if (part == BodyPart.ArmL || part == BodyPart.ArmR) spun = (part == BodyPart.ArmL ? -1 : 1) * Mathf.Sign(Vector3.Dot(hit.way, -transform.forward) + 0.2f) * Random.Range(220f, 420f) * Mathf.Min(Hard, 1.5f);
        }

        /// The creature is where its body lies. Walls and trees stop it.
        void Follow()
        {
            if (body.Lies) return;
            Vector3 here = Position, to = body.Middle, step = Walker.Flat(to - here);
            if (step.sqrMagnitude < 1e-4f) return;
            if (State != CreatureState.Dead) walker.Nudge(step);
            else
            {
                bool wall = NavMesh.Raycast(here, here + step, out var edge, NavMesh.AllAreas);
                if (OnGround(wall ? edge.position : here + step, 1.2f, out var place)) transform.position = place;
            }
            Vector3 left = Walker.Flat(to - Position);
            float far = left.magnitude;
            if (far > 0.4f) body.Hold(left * (0.4f / far - 1));
        }

        /// Alive, but down: every frame.
        void Tumbles(float now)
        {
            Follow();
            downUntil = busyUntil = now + 0.5f;
            if (!body.Lies || now < standAt) return;
            transform.rotation = Quaternion.LookRotation(body.Upward);
            downUntil = busyUntil = now + body.GetUp() * 0.94f;
        }

        /// The leg that was struck limps from now on, and it is slower for that.
        void Lame()
        {
            int leg = part - BodyPart.LegL, mark = 1 << leg;
            if ((lamed & mark) != 0) return;
            lamed |= mark;
            body.Lame(leg);
            brisk *= 0.74f;
        }
    }
}
