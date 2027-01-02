using UnityEngine;

namespace ProtectTheKing
{
    /// What it does after a blow depends on where it was struck and on what it was doing just then. Running at somebody, a leg, the head, the belly or an arm each bring it down in a way of their own;
    /// standing, it goes down on that knee, doubles over, holds its face or its arm, and is open for so long.
    public sealed partial class Creature
    {
        float hurtsUntil; // it does not fall from one pain into the next

        /// Only what walks upright and is no ghost has these. The dead feel nothing, but a knee is a knee.
        bool Feels => Kind == Kind.Thief || Kind == Kind.Zombie;

        /// Running: it falls as its own speed and the blow have it. True when it lies.
        bool Tripped(float share)
        {
            Vector3 run = Walker.Flat(going);
            bool against = Vector3.Dot(hit.way, run.normalized) < -0.2f;
            bool falls = part >= BodyPart.LegL || part == BodyPart.Head && against && share > 0.12f || part == BodyPart.Belly && against && share > 0.16f && Random.value < 0.65f
                || (part == BodyPart.ArmL || part == BodyPart.ArmR) && share > 0.2f && Random.value < 0.45f;
            if (!falls) return false;
            Knock();
            Trip(body, part, run);
            return true;
        }

        /// What the speed of a runner makes of a blow. Right after Topple.
        internal static void Trip(CreatureBody body, BodyPart part, Vector3 run)
        {
            Vector3 ahead = run.normalized, right = Vector3.Cross(Vector3.up, ahead);
            float fast = run.magnitude, side = part == BodyPart.LegL || part == BodyPart.ArmL ? -1 : 1;
            switch (part)
            {
                // That leg is gone in the middle of a step: over this side, shoulder first, and it rolls.
                case BodyPart.LegL: case BodyPart.LegR: body.Also(body.Spot(BodyPart.Chest) - right * (side * 0.2f), (right * (side * 0.8f) + ahead * 0.5f + Vector3.down * 0.4f).normalized, 1.6f + 0.25f * fast); break;
                // The head stays where it met the blow, the legs run on: flat on its back.
                case BodyPart.Head: body.Also(body.Spot(Random.value < 0.5f ? BodyPart.LegL : BodyPart.LegR), (ahead + Vector3.up * 0.55f).normalized, 2.2f + 0.4f * fast); break;
                // Folds over the blow, onto its knees and its face.
                case BodyPart.Belly: body.Also(body.Spot(BodyPart.Head), (ahead + Vector3.down * 0.9f).normalized, 2.6f); break;
                // Whirled round by the shoulder: one side is held up, the other still runs.
                case BodyPart.ArmL: case BodyPart.ArmR: body.Also(body.Spot(side < 0 ? BodyPart.ArmR : BodyPart.ArmL), (ahead + right * (side * 0.35f)).normalized, 2.8f); break;
            }
        }

        /// Standing or slow: it stays up, but for a moment there is nothing but the pain. True when it does.
        bool Hurts(float share)
        {
            if (Time.time < hurtsUntil || share < 0.09f) return false;
            bool dead = Kind == Kind.Zombie, behind = Vector3.Dot(hit.way, transform.forward) > 0.4f;
            Hurt what; float seconds;
            switch (part)
            {
                case BodyPart.LegL: what = Hurt.KneeL; seconds = Random.Range(1.3f, 1.8f); break;
                case BodyPart.LegR: what = Hurt.KneeR; seconds = Random.Range(1.3f, 1.8f); break;
                case BodyPart.Belly: what = Hurt.Gut; seconds = Random.Range(1, 1.4f); break;
                case BodyPart.Head: what = Hurt.Face; seconds = Random.Range(0.9f, 1.3f); break;
                case BodyPart.ArmL: what = Hurt.ArmL; seconds = Random.Range(0.8f, 1.1f); break;
                case BodyPart.ArmR: what = Hurt.ArmR; seconds = Random.Range(0.9f, 1.3f); break;
                default: what = Hurt.Chest; seconds = Random.Range(0.6f, 0.8f); break;
            }
            if (dead && what != Hurt.KneeL && what != Hurt.KneeR) return false;
            // Struck from behind there is nothing to hold on to: forward it goes.
            if (behind && (part == BodyPart.Chest || part == BodyPart.Head) && share > 0.2f && Random.value < 0.5f) { Knock(); return true; }
            pain = landsAt = feignAt = 0;
            Letgo();
            body.Break();
            body.Suffer(what, seconds);
            hurtsUntil = Time.time + seconds + Random.Range(0.8f, 1.6f);
            busyUntil = Time.time + seconds * 0.88f;
            if (walker != null) walker.Stop();
            return true;
        }

        /// An arm that hangs strikes no hard blows.
        float Strength => body.Weak ? 0.6f : 1;
    }
}
