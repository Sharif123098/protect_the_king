using System.Collections;
using UnityEngine;

namespace ProtectTheKing
{
    /// Something goes from one hand into another, and both really touch it: the giver holds it out, the other reaches for it, for a moment they both have it, and only then does the giver let go.
    static class HandOver
    {
        /// So near to each other they must stand.
        internal const float Near = 1.08f;
        const float Out = 0.55f, Reach = 0.55f, Both = 0.45f, Draws = 0.45f; // seconds: until it is held out, until the other hand is there, both hold it, the giver draws back

        /// For test plays: how far the taking hand was from the thing at the moment in which it changed hands.
        internal static float Gap = -1;
        internal static bool Runs;

        internal static IEnumerator Pass(Figure giver, Figure taker, Held what)
        {
            Runs = true;
            giver.Hold(what);
            giver.LookAt(Meeting(giver, taker) + Walker.Flat(taker.transform.position - giver.transform.position) * 0.3f);
            giver.Play(Gesture.Give);
            for (float t = 0; t < Out + Reach + Both; t += Time.deltaTime)
            {
                Vector3 meets = Meeting(giver, taker), line = Walker.Flat(taker.transform.position - giver.transform.position).normalized;
                giver.Join(true, meets - line * 0.07f);
                if (t > Out * 0.6f)
                {
                    taker.LookAt(meets - line * 0.3f); // at the hand that gives: what lies right under his eyes would turn him round
                    taker.Join(true, Grip(giver, what, giver.Hand(true) + line * 0.04f + Vector3.up * 0.06f));
                }
                yield return null;
            }
            Gap = (taker.Hand(true) - Grip(giver, what, giver.Hand(true))).magnitude;
            giver.Give(taker);
            for (float t = 0; t < Draws; t += Time.deltaTime)
            {
                if (t < 0.15f) taker.Join(true, Meeting(giver, taker));
                yield return null;
            }
            giver.LookAt(taker.Eyes);
            taker.LookAt(giver.Eyes);
            Runs = false;
        }

        /// Two who are fond of each other take each other's hands. A hand that holds something stays out of it. They must stand as near as for a hand-over.
        internal static IEnumerator Clasp(Figure a, Figure b, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                Vector3 line = Walker.Flat(b.transform.position - a.transform.position).normalized, side = new Vector3(line.z, 0, -line.x);
                Vector3 meets = Meeting(a, b) + Vector3.up * (0.012f * Mathf.Sin(t * 1.9f) - 0.05f);
                // To the right of the one is to the left of the other. She lays her hands on his.
                Take(a, true, b, meets + side * 0.1f, line);
                Take(a, false, b, meets - side * 0.1f, line);
                a.LookAt(b.Eyes);
                b.LookAt(a.Eyes);
                yield return null;
            }
        }

        static void Take(Figure a, bool right, Figure b, Vector3 place, Vector3 line)
        {
            if (right && a.Carries || !right && b.Carries) return;
            a.Join(right, place - line * 0.03f - Vector3.up * 0.02f);
            b.Join(!right, place + line * 0.03f + Vector3.up * 0.02f);
        }

        /// One who kneels gives the sick to drink: a hand under the head, and the mouth of the bottle really at the lips.
        internal static IEnumerator Drink(Figure giver, Sickbed bed, float seconds)
        {
            Runs = true;
            giver.Play(Gesture.Feed);
            bool drinks = false;
            float off = 0;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                if (!drinks && t > 0.9f) { drinks = true; bed.Show(Sickbed.State.Drinks); }
                Vector3 lips = bed.Lips, near = Walker.Flat(giver.transform.position - lips).normalized;
                giver.LookAt(lips);
                if (t > 0.5f && t < seconds - 0.8f) giver.Join(false, bed.Nape + near * 0.05f);
                if (t > 1.1f && t < seconds - 1) { giver.Join(true, lips + near * 0.08f + Vector3.up * 0.06f); off = (giver.Hand(true) - lips).magnitude; }
                yield return null;
            }
            Gap = off;
            Runs = false;
        }

        /// Between them, at the height of the lower chest of the smaller one.
        static Vector3 Meeting(Figure a, Figure b) => Vector3.Lerp(a.transform.position, b.transform.position, 0.5f) + Vector3.up * (Mathf.Min(a.Eyes.y - a.transform.position.y, b.Eyes.y - b.transform.position.y) * 0.74f);

        /// Where the other hand takes hold: a hand's breadth further along a shaft, or over the other fist, for what hangs or is small.
        static Vector3 Grip(Figure giver, Held what, Vector3 otherwise)
        {
            switch (what)
            {
                case Held.Hammer: case Held.Staff: case Held.Spade: case Held.Pick: case Held.Axe: case Held.Rod: case Held.Broom: case Held.Pitchfork: return giver.Tip(0.15f);
                default: return otherwise;
            }
        }
    }

    public sealed partial class Figure
    {
        /// His right hand is not free.
        internal bool Carries => holds != Held.None;

        Vector3 cameAt;
        Quaternion cameTurn;
        float coming; // 1 to 0: what he was given just now still turns into his grip

        /// What he holds is now in the other one's hand, and nothing jumps.
        internal void Give(Figure to)
        {
            var what = holds;
            if (what == Held.None) return;
            Vector3 at = thing.position;
            var turn = thing.rotation;
            Hold(Held.None);
            to.Receive(what, at, turn);
        }

        /// Takes something that is at a place in the world now.
        internal void Receive(Held what, Vector3 at, Quaternion turn)
        {
            Hold(what);
            cameAt = at; cameTurn = turn;
            coming = 1;
            Arriving(0);
        }

        /// After every step of his movement.
        void Arriving(float dt)
        {
            if (coming <= 0 || thing == null) { coming = 0; return; }
            coming = Mathf.Max(0, coming - dt * 2.4f);
            thing.localPosition = new Vector3(0, -Bone.Grip, 0);
            float k = Mathf.SmoothStep(0, 1, coming);
            thing.SetPositionAndRotation(Vector3.Lerp(thing.position, cameAt, k), Quaternion.Slerp(thing.rotation, cameTurn, k));
        }
    }

    /// The commander's own hands give and take as well: what he carries goes over into the hand that is held out to him.
    sealed partial class Burden
    {
        Figure to;
        Held becomes;
        float handing;

        /// He gives what he carries to somebody, who takes it out of his hands. nothing: it is not kept in the hand afterwards.
        internal static void Give(Figure who, Held what, Gesture then = Gesture.Nod)
        {
            var load = Now;
            if (load == null || who == null || load.hidden) { Take(Cargo.None); return; }
            Now = null; // the next thing may come already
            load.to = who;
            load.becomes = what;
            load.after = then;
        }
        Gesture after;

        /// Every frame on the way over. False: nothing of this is going on.
        bool Handing(float dt)
        {
            if (ReferenceEquals(to, null)) return false;
            handing += dt;
            if (to != null)
            {
                Vector3 towards = transform.InverseTransformPoint(to.Chest(new Vector3(0, -0.12f, 0.35f)));
                towards = Vector3.ClampMagnitude(towards, 0.85f);
                at = Vector3.Lerp(at, towards, 1 - Mathf.Exp(-5 * dt));
                to.LookAt(thing.position);
                to.Join(true, thing.position + Vector3.up * 0.05f);
                if (becomes != Held.Bottle) to.Join(false, thing.position - to.transform.right * 0.12f);
            }
            if (to != null && handing < 0.75f) return true;
            if (to != null)
            {
                if (becomes != Held.None) to.Receive(becomes, thing.position, thing.rotation);
                to.Play(after);
                to.LookAt(transform.position);
                Sounds.Play(Noise.Rustle, thing.position, 0.5f);
            }
            if (Now == null && Sword.Instance != null) Sword.Instance.Drawn = true;
            to = null;
            Destroy(gameObject);
            enabled = false;
            return true;
        }

        /// He takes something out of somebody's hand: it comes from there.
        internal static void From(Figure who, Cargo what)
        {
            Vector3 hand = who != null ? who.Hand(true) : Vector3.zero;
            var load = Take(what);
            if (who != null) who.Hold(Held.None);
            if (load == null || who == null) return;
            load.place = Vector3.ClampMagnitude(load.transform.InverseTransformPoint(hand), 1.1f);
            load.shown = 1;
            load.Settle(0);
        }
    }
}
