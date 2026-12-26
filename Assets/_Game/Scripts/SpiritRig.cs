using System;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the walking tree and the ghost share: joints placed in body space, two-part limbs, springs, chance, and bent tubes to draw with.
    abstract class SpiritRig : CreatureRig
    {
        /// A weight on a spring.
        protected struct Spring
        {
            public float at, speed;
            public void Pull(float to, float stiff, float damp, float dt) { dt = Mathf.Min(dt, 0.045f); speed += ((to - at) * stiff - speed * damp) * dt; at += speed * dt; }
        }

        protected const float Rad = Mathf.Deg2Rad;

        readonly int[] parents;
        readonly Quaternion[] back; // the turn of every joint undone, for its children
        protected readonly Vector3[] rest, place;
        protected readonly Quaternion[] turn;
        uint dice;

        protected float size = 1, clock;
        protected bool ready;
        CreatureMove act;
        float lastTime = -1;

        protected SpiritRig()
        {
            parents = new int[Count];
            rest = new Vector3[Count];
            place = new Vector3[Count];
            turn = new Quaternion[Count];
            back = new Quaternion[Count];
            for (int i = 0; i < Count; i++) Rest(i, out parents[i], out rest[i], out turn[i]);
        }

        /// Once, before the first step.
        protected void Wake()
        {
            ready = true;
            size = bones[0].parent.localScale.y;
            dice = (uint)(root.GetInstanceID() * 7919) | 1;
            for (int i = 0; i < 4; i++) Next();
            clock = Next(0, 100);
        }

        /// The great blows are the known ones, drawn out: what the pose is at a time of the longer move.
        protected static float Drawn(float t, float hit, float wasHit) => t < hit ? t * wasHit / hit : t - hit + wasHit;

        /// A new move has just begun, also the same one again.
        protected bool Begins(in CreatureNow now)
        {
            bool begins = now.time >= 0 && (lastTime < 0 || now.time < lastTime || now.move != act);
            act = now.move;
            lastTime = now.time;
            return begins;
        }

        protected float Next() { dice ^= dice << 13; dice ^= dice >> 17; dice ^= dice << 5; return (dice & 0xFFFFFF) / 16777216f; }
        protected float Next(float from, float to) => from + (to - from) * Next();
        protected static float Ease(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3 - 2 * t); }
        /// Slow at first, fast when it lands.
        protected static float Rush(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (1.6f - 0.6f * t); }
        protected static float Follow(float rate, float dt) => 1 - Mathf.Exp(-rate * dt);
        /// Never the same twice, from -1 to 1.
        protected float Drift(float speed, float own) => 0.6f * Mathf.Sin(clock * speed + own) + 0.4f * Mathf.Sin(clock * speed * 1.73f + own * 2.7f);

        /// Puts a joint somewhere in body space. Its parent has to be placed first.
        protected void Put(int bone, Vector3 at, Quaternion way)
        {
            place[bone] = at;
            turn[bone] = way;
            back[bone] = Quaternion.Inverse(way);
            int parent = parents[bone];
            if (parent < 0) bones[bone].SetLocalPositionAndRotation(at, way);
            else bones[bone].SetLocalPositionAndRotation(back[parent] * (at - place[parent]), back[parent] * way);
        }

        /// The same for a joint that stays where it grew on its parent. Only for parents that rest unturned.
        protected void Grow(int bone, Quaternion way) => Put(bone, Grown(bone), way);
        protected Vector3 Grown(int bone) => place[parents[bone]] + turn[parents[bone]] * (rest[bone] - rest[parents[bone]]);

        /// Two bones of length a and b from one place towards another, bent to the side of the hint. Bones point along their -y; z looks to the outside of the bend.
        protected static void Limb(Vector3 from, Vector3 to, float a, float b, Vector3 hint, out Quaternion upper, out Quaternion lower, out Vector3 middle, out Vector3 end)
        {
            Vector3 way = to - from;
            float far = way.magnitude;
            way = far > 0.001f ? way / far : Vector3.down;
            far = Mathf.Clamp(far, Mathf.Abs(a - b) + 0.05f, (a + b) * 0.998f);
            Vector3 aside = hint - way * Vector3.Dot(hint, way);
            float length = aside.magnitude;
            aside = length > 0.001f ? aside / length : Vector3.Cross(way, Vector3.right).normalized;
            float c = Mathf.Clamp((a * a + far * far - b * b) / (2 * a * far), -1, 1), s = Mathf.Sqrt(1 - c * c);
            Vector3 first = way * c + aside * s;
            middle = from + first * a;
            end = from + way * far;
            Vector3 second = (end - middle) / b;
            upper = Quaternion.LookRotation(aside * c - way * s, -first);
            lower = Quaternion.LookRotation(aside * Vector3.Dot(second, way) - way * Vector3.Dot(second, aside), -second);
        }

        /// The turn of a bone that points along a direction, with its z as near to outside as possible.
        protected static Quaternion Along(Vector3 way, Vector3 outside)
        {
            outside -= way * Vector3.Dot(way, outside);
            return Quaternion.LookRotation(outside, -way);
        }

        // ---------------------------------------------------------------- Drawing

        /// Always the same number from 0 to 1 for the same question.
        protected static float Fixed(float a, float b = 0) { float v = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f; return v - Mathf.Floor(v); }

        /// Bones that follow each other along a straight line, each point bends softly at the joints between them.
        protected static Func<Vector3, (int, int, float)> Chain(int first, Vector3 from, Vector3 way, float soft, params float[] joints) => p =>
        {
            float along = Vector3.Dot(p - from, way);
            int i = 0;
            while (i < joints.Length && along > joints[i] + soft) i++;
            return i == joints.Length || along < joints[i] - soft ? (first + i, first + i, 0) : (first + i, first + i + 1, Mathf.Clamp01((along - joints[i] + soft) / (2 * soft)));
        };

        /// A bent tube through some points. Relief: how much a point sticks out, by angle and place along the way; valleys are darker.
        protected static void Tube(Shape s, Vector3[] path, float[] radius, Ink ink, int sides, float shade = 0, Func<float, float, float> relief = null)
        {
            var rings = new Ring[path.Length];
            var turns = new Quaternion[path.Length];
            for (int i = 0; i < path.Length; i++)
            {
                rings[i] = new Ring(i, 1);
                Vector3 way = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                turns[i] = Quaternion.LookRotation(Vector3.Cross(Mathf.Abs(way.x) < 0.8f ? Vector3.right : Vector3.forward, way), way);
            }
            s.Loft(sides, ink, rings, false, 0, 2, p =>
            {
                int i = Mathf.RoundToInt(p.y);
                float swell = relief == null ? 0 : relief(Mathf.Atan2(p.x, p.z), i);
                Vector3 at = path[i] + turns[i] * new Vector3(p.x, 0, p.z) * (radius[i] * (1 + swell));
                return new Vector4(at.x - p.x, at.y - p.y, at.z - p.z, shade + swell * 1.7f);
            });
        }
    }
}
