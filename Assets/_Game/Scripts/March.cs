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

        static float changeAt, lastPastime;

        Pastime pastime;
        Guard friend;
        float pastimeUntil, nextPastime, nextWord;
        bool begun;

        /// A new way to march, more seldom the one they had.
        static void VaryMarch()
        {
            float now = Time.time;
            if (now < changeAt && changeAt < now + 200) return;
            bool first = changeAt <= 0 || changeAt > now + 200;
            changeAt = now + Random.Range(30f, 85f);
            if (Alarmed) { changeAt = now + 10; return; }
            var next = first ? Formation.Loose : (Formation)Random.Range(0, 5);
            MarchPace = first ? 1 : next == Formation.Close ? Random.Range(0.85f, 1) : next == Formation.Column ? Random.Range(1f, 1.2f) : Random.Range(0.86f, 1.12f);
            if (next == Marching) return;
            Marching = next;
            MarchChanged?.Invoke(next);
        }

        /// Where his usual place lies in the present formation, and never inside the cart or its horse.
        Vector2 Formed(Vector2 at, King king)
        {
            switch (Marching)
            {
                case Formation.Column: at = new Vector2(at.x * 0.6f, at.y * 1.45f); break;
                case Formation.Close: at = new Vector2(at.x * 0.85f, at.y * 0.7f); break;
                case Formation.Wide: at = new Vector2(at.x * 1.7f, at.y * 1.15f); break;
                case Formation.Vanguard: if (duty == Duty.Axeman || duty == Duty.Gunner || duty == Duty.Shield && place % 2 == 0) at.y = Mathf.Abs(at.y) + 3.5f; break;
            }
            return king.Rides ? BesideCart(at) : at;
        }

        /// The cart takes the middle of the road from 2 m behind the king to 5 m before him.
        Vector2 BesideCart(Vector2 at)
        {
            if (at.y < -2.6f || at.y > 5.4f || Mathf.Abs(at.x) > 1.75f) return at;
            float hand = Mathf.Abs(at.x) > 0.25f ? Mathf.Sign(at.x) : number % 2 == 0 ? 1 : -1;
            if ((hand > 0 ? roomRight : roomLeft) < 1.5f) return new Vector2(at.x, at.y > 1.4f ? 6 : -3.2f); // a narrow place: before or behind it
            return new Vector2(hand * 1.8f, at.y);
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
                if (now < nextPastime || now < lastPastime + 2.5f) return false;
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
                        if (Walker.Flat(goal - Position).sqrMagnitude > 2 && !walker.Arrived || now < begunAt + 0.5f) { walker.GoTo(goal, 5.6f); Say("Running ahead"); return true; }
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
                    if (g == this || g.rides || g.duty == Duty.Scout || g.pastime != Pastime.None || g.opponent != null || d > closest) continue;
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
                pastimeUntil = now + 9;
                float hand = Random.value < 0.5f ? -1 : 1;
                goal = WalkOut(king.Beside(Fit(hand * 2.4f), Random.Range(9f, 15f)), new Vector3(king.Heading.z, 0, -king.Heading.x) * hand, 0.5f, false);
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
            Vector3 beside = friend.Position + right * (hand * 1.05f) + friend.walker.Velocity * 0.45f;
            float away = Walker.Flat(beside - Position).magnitude;
            walker.GoTo(beside, Mathf.Clamp(friend.walker.Velocity.magnitude + away * 0.8f, 1.2f, 5.5f), 0.35f);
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
