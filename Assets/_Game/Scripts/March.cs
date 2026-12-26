using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// How the whole escort marches. It changes every minute or so: loosely, in a column, close together, far apart, or with the strong ones in front.
    public enum Formation { Loose, Column, Close, Wide, Vanguard }

    /// What keeps the march from being the same all the time: formations, changing pace, and what a man does on a long way besides his duty.
    public sealed partial class Guard
    {
        enum Pastime { None, Chat, Boot, RunAhead, Listen }

        public static Formation Marching { get; private set; }
        /// How fast they like to go just now, as a share of the usual pace.
        public static float MarchPace { get; private set; } = 1;
        /// The escort begins to march in another way.
        public static event Action<Formation> MarchChanged;

        static float changeAt, lastPastime, paceAt;

        Pastime pastime;
        Guard friend;
        float pastimeUntil, nextPastime, nextWord;
        bool begun, squeezed; // squeezed: no room for him beside the carriage

        /// A new way to march, more seldom the one they had.
        static void VaryMarch()
        {
            float now = Time.time;
            if (now >= paceAt || paceAt > now + 100) // sometimes they stroll, sometimes they press on
            {
                paceAt = now + Random.Range(14f, 45f);
                MarchPace = Mathf.Clamp((Marching == Formation.Close ? 0.93f : Marching == Formation.Column ? 1.06f : 1) + Random.Range(-0.1f, 0.18f), 0.9f, 1.22f);
            }
            if (now < changeAt && changeAt < now + 200) return;
            bool first = changeAt <= 0 || changeAt > now + 200;
            changeAt = now + Random.Range(30f, 85f);
            if (Alarmed) { changeAt = now + 10; return; }
            var next = first ? Formation.Loose : (Formation)Random.Range(0, 5);
            if (next == Marching) return;
            Marching = next;
            MarchChanged?.Invoke(next);
        }

        /// Where his usual place lies in the present formation.
        Vector2 Formed(Vector2 at, King king)
        {
            float front = CartFront(king), rear = CartRear(king), hand = at.x < 0 ? -1 : 1;
            bool beside = at.y < front && at.y > -rear;
            switch (Marching)
            {
                case Formation.Column: at = beside && number % 2 == 0 ? new Vector2(hand * 0.7f, at.y > 0 ? front + 1 + at.y * 0.6f : -rear - 1 + at.y * 0.6f) : new Vector2(at.x * (beside ? 1 : 0.6f), at.y * 1.15f); break;
                case Formation.Close: at = beside ? at : new Vector2(at.x * 0.8f, Mathf.Lerp(at.y, at.y > 0 ? front : -rear, 0.3f)); break;
                case Formation.Wide: at = new Vector2(at.x + (beside ? hand * 1.3f : at.x * 0.6f), at.y * 1.12f); break;
                case Formation.Vanguard: if (duty == Duty.Axeman || duty == Duty.Gunner || duty == Duty.Shield && place % 2 == 0) at = new Vector2(at.x * 0.7f, front + 1.4f + Mathf.Abs(at.y) * 0.4f); break;
            }
            return at;
        }

        /// Clear of the carriage, and where the road is too narrow for a man beside it, before or behind it.
        Vector2 Fitted(Vector2 at, King king)
        {
            float front = CartFront(king) + 0.7f, rear = -CartRear(king) - 0.7f, least = CartSide(king) + (squeezed ? 0.95f : 0.55f), hand = Mathf.Abs(at.x) > 0.25f ? Mathf.Sign(at.x) : number % 2 == 0 ? 1 : -1, room = hand > 0 ? roomRight : roomLeft;
            if (at.y >= front || at.y <= rear) return new Vector2(Fit(at.x), at.y);
            if (room < least && (duty == Duty.Shield || duty == Duty.Axeman) && (hand > 0 ? roomLeft : roomRight) >= least) { hand = -hand; room = hand > 0 ? roomRight : roomLeft; } // both on the other side then
            squeezed = room < least;
            if (!squeezed) return new Vector2(hand * Mathf.Max(Mathf.Min(Mathf.Abs(at.x), room), CartSide(king) + 0.7f), at.y);
            bool before = Vector3.Dot(Position - king.Position, king.Heading) > (at.y > 0 ? -1.5f : 1.5f); // he stays on the end where he is, instead of squeezing past
            return new Vector2(Mathf.Clamp(at.x, -0.7f, 0.7f), before ? front + 0.4f + Mathf.Abs(at.y) * 0.4f : rear - 0.4f - Mathf.Abs(at.y) * 0.4f);
        }

        static float SpreadAside => Marching == Formation.Close ? 0.62f : Marching == Formation.Wide ? 1.3f : Marching == Formation.Column ? 0.5f : 1;
        static float SpreadAlong => Marching == Formation.Close ? 0.75f : Marching == Formation.Column ? 1.35f : 1;

        // ---- Besides his duty

        /// Now and then a man walks up to a comrade, ties his boot, runs ahead or stops to listen. True while he does.
        bool Amuse(King king)
        {
            float now = Time.time;
            if (nextPastime <= 0) nextPastime = now + Random.Range(8f, 50f);
            if (king.State == KingState.Afraid || duty == Duty.Shield || duty == Duty.Scout || rides) { pastime = Pastime.None; return false; }
            if (pastime == Pastime.None)
            {
                if (now < nextPastime || now < lastPastime + 2.5f || Doing == "Catching up") return false;
                nextPastime = now + Random.Range(22f, 75f);
                lastPastime = now;
                Choose(king);
                if (pastime == Pastime.None) return false;
            }
            if (now > pastimeUntil || Walker.Flat(king.Position - Position).sqrMagnitude > 400) { EndPastime(); return false; }
            switch (pastime)
            {
                case Pastime.Chat: return Chat();
                case Pastime.Boot:
                    walker.Stop();
                    if (!begun) { begun = true; if (figure != null) figure.Play(Gesture.Kneel); }
                    Say("Tying his boot");
                    return true;
                case Pastime.RunAhead:
                    if (!begun)
                    {
                        if (Walker.Flat(goal - Position).sqrMagnitude > 2 && !There || now < begunAt + 0.5f) { Go(goal, Mathf.Max(Pace.Hurry, king.Velocity.magnitude * 1.3f)); Say("Going ahead"); return true; }
                        begun = true;
                        pastimeUntil = now + Random.Range(2.2f, 4);
                        walker.Stop();
                        if (figure != null) figure.Play(Random.value < 0.5f ? Gesture.LookAround : Gesture.Beckon);
                    }
                    Say("Looking ahead");
                    return true;
                default:
                    walker.Stop();
                    if (!begun)
                    {
                        begun = true;
                        Vector3 dark = Quaternion.Euler(0, Random.Range(50f, 130f) * (Random.value < 0.5f ? -1 : 1), 0) * king.Heading;
                        TurnTo(dark, pastimeUntil - now);
                        LookTo(Dark(dark, 10), pastimeUntil - now);
                        if (Random.value < 0.6f) Sounds.Play(Noise.Rustle, Position + dark * 12, 0.7f);
                        foreach (var g in All) if (g != this && g.opponent == null && (g.Position - Position).sqrMagnitude < 40 && Random.value < 0.6f) g.LookTo(Position + dark * 10 + Vector3.up, Random.Range(1f, 2.4f));
                    }
                    Say("Listening");
                    return true;
            }
        }

        void Choose(King king)
        {
            float now = Time.time, r = Random.value;
            begun = false;
            begunAt = now;
            if (r < 0.4f)
            {
                friend = null;
                float closest = 81;
                foreach (var g in All)
                {
                    float d = (g.Position - Position).sqrMagnitude;
                    if (g == this || g.rides || g.duty == Duty.Scout || g.errand != Errand.None || g.pastime != Pastime.None || g.opponent != null || d > closest) continue;
                    closest = d;
                    friend = g;
                }
                if (friend == null) return;
                pastime = Pastime.Chat;
                pastimeUntil = now + Random.Range(7f, 16f);
                nextWord = now + 1;
            }
            else if (r < 0.55f) { pastime = Pastime.Boot; pastimeUntil = now + Figure.Length(Gesture.Kneel); }
            else if (r < 0.72f && king.State == KingState.Walking)
            {
                pastime = Pastime.RunAhead;
                pastimeUntil = now + 13;
                float hand = Random.value < 0.5f ? -1 : 1;
                goal = WalkOut(king.Beside(Fit(hand * 2.4f), CartFront(king) + Random.Range(5f, 10f)), new Vector3(king.Heading.z, 0, -king.Heading.x) * hand, 0.5f, false);
            }
            else if (r < 0.88f) { pastime = Pastime.Listen; pastimeUntil = now + Random.Range(2.5f, 5); }
            else if (figure != null) { figure.Play(Gesture.Hit); Sounds.Play(Noise.TwigSnap, Position, 0.4f); } // stumbles over a root
        }

        /// Walks beside a comrade; they look at each other and talk with their hands.
        bool Chat()
        {
            if (friend == null || friend.down || friend.opponent != null || friend.pastime != Pastime.None) { EndPastime(); return false; }
            Vector3 way = friend.walker.Velocity.sqrMagnitude > 0.5f ? friend.walker.Velocity.normalized : friend.transform.forward, right = new Vector3(way.z, 0, -way.x);
            float hand = Vector3.Dot(Position - friend.Position, right) < 0 ? -1 : 1;
            Vector3 beside = friend.Position + right * (hand * 1.2f);
            if (Cart.Outside(beside, 0.6f) != beside) beside = friend.Position - right * (hand * 1.2f); // not between him and the carriage
            beside += friend.walker.Velocity * 0.9f;
            float away = Walker.Flat(beside - Position).magnitude;
            Go(beside, Mathf.Clamp(friend.walker.Velocity.magnitude + (away - friend.walker.Velocity.magnitude * 0.9f) * 0.6f, 0.8f, Pace.Hurry), 0.35f);
            Say("Talking");
            if (away > 2 || Time.time < nextWord) return true;
            nextWord = Time.time + Random.Range(1.8f, 4);
            bool mine = Random.value < 0.5f;
            Guard speaks = mine ? this : friend, hears = mine ? friend : this;
            hears.Watch(speaks.transform, Random.Range(1.4f, 2.8f));
            speaks.Watch(hears.transform, Random.Range(1f, 2.2f));
            if (speaks.figure != null && Random.value < 0.55f) speaks.figure.Play(Random.value < 0.6f ? Gesture.Beckon : Random.value < 0.5f ? Gesture.Point : Gesture.Cheer);
            return true;
        }

        /// Something bursts out of the dark: he looks there, and some raise their arms.
        public void Startled(Vector3 place, float seconds)
        {
            if (opponent != null || down) return;
            LookTo(place + Vector3.up * 2, seconds);
            if (!rides && Random.value < 0.35f && figure != null) figure.Play(Gesture.Block);
        }

        void EndPastime()
        {
            pastime = Pastime.None;
            friend = null;
            BeginDuty();
        }
    }
}
