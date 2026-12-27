using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// How the whole escort marches. Road and danger decide it, and a little their mood: loosely, in a column, close together, far apart, or with the strong ones in front.
    public enum Formation { Loose, Column, Close, Wide, Vanguard }

    /// What keeps the march from being the same all the time: formations, changing pace, and what a man does on a long way besides his duty.
    public sealed partial class Guard
    {
        enum Pastime { None, Chat, Boot, Listen, RunAhead, Probe, Cross, Warm, LetPass }

        public static Formation Marching { get; private set; }
        /// How fast they like to go just now, as a share of the usual pace.
        public static float MarchPace { get; private set; } = 1;
        /// The escort begins to march in another way.
        public static event Action<Formation> MarchChanged;

        static float changeAt, lastPastime, paceAt;

        Pastime pastime;
        Guard friend;
        float pastimeUntil, nextPastime, nextWord;
        float chatHand;
        bool begun, squeezed; // squeezed: no room for him beside the carriage

        /// A new way to march, one that suits road and danger. As long as it does they keep it for a minute or so.
        static void VaryMarch()
        {
            float now = Time.time;
            if (now >= paceAt || paceAt > now + 100) // in the dark they press on, in the open they stroll
            {
                paceAt = now + Random.Range(14f, 45f);
                MarchPace = Mathf.Clamp(Mathf.Lerp(1.06f, 0.98f, Looseness) + Random.Range(-0.09f, 0.13f), 0.88f, 1.2f);
            }
            bool tight = Looseness < 0.3f, wide = Looseness > 0.62f, suits = narrow ? Marching == Formation.Column : tight ? Marching != Formation.Wide && Marching != Formation.Loose : !wide || Marching == Formation.Wide || Marching == Formation.Loose;
            if (suits && now < changeAt && changeAt < now + 200) return;
            if (Alarmed) { changeAt = now + 10; return; }
            changeAt = now + Random.Range(30f, 85f);
            float r = Random.value;
            var next = narrow ? Formation.Column : tight ? r < 0.55f ? Formation.Close : r < 0.8f ? Formation.Vanguard : Formation.Column : wide ? r < 0.6f ? Formation.Wide : Formation.Loose : r < 0.6f ? Formation.Loose : r < 0.75f ? Formation.Wide : r < 0.88f ? Formation.Column : Formation.Vanguard;
            if (next == Marching) return;
            Marching = next;
            MarchChanged?.Invoke(next);
        }

        /// What the present formation makes of his place. Only a little, for his home is the player's wish.
        Vector2 Formed(Vector2 at, King king) => at + Vector2.ClampMagnitude(Shaped(at, king) - at, 2);

        Vector2 Shaped(Vector2 at, King king)
        {
            float front = CartFront(king), rear = CartRear(king), hand = at.x < 0 ? -1 : 1;
            bool beside = at.y < front && at.y > -rear;
            switch (Marching)
            {
                case Formation.Column: if (!beside) at = new Vector2(at.x * 0.6f, at.y * 1.1f); break;
                case Formation.Close: if (!beside) at = new Vector2(at.x * 0.85f, Mathf.Lerp(at.y, at.y > 0 ? front : -rear, 0.15f)); break;
                case Formation.Wide: at = new Vector2(at.x + (beside ? hand * 0.7f : at.x * 0.3f), at.y * 1.06f); break;
                case Formation.Vanguard: if ((duty == Duty.Axeman || duty == Duty.Gunner) && place % 2 == 0 && at.y > -4) at = new Vector2(at.x * 0.7f, front + 1.4f + Mathf.Abs(at.y) * 0.4f); break;
            }
            return at;
        }

        /// Clear of the carriage, and where the road is too narrow for a man beside it, before or behind it.
        Vector2 Fitted(Vector2 at, King king)
        {
            float front = CartFront(king) + 0.7f, rear = -CartRear(king) - 0.7f, least = CartSide(king) + (squeezed ? 0.95f : 0.55f), hand = Mathf.Abs(at.x) > 0.25f ? Mathf.Sign(at.x) : number % 2 == 0 ? 1 : -1;
            if (at.y >= front || at.y <= rear) return new Vector2(Fit(king, at.x, at.y), at.y);
            float room = Beside(hand), other = Beside(-hand);
            if (room < least && (duty == Duty.Shield || duty == Duty.Axeman) && other >= least) { hand = -hand; room = other; } // both on the other side then
            squeezed = room < least;
            if (!squeezed) return new Vector2(hand * Mathf.Max(Mathf.Min(Mathf.Abs(at.x), room), CartSide(king) + 0.7f), at.y);
            bool before = Vector3.Dot(Position - king.Position, king.Heading) > (at.y > 0.3f ? -2.6f : 2.6f); // to the end that is nearer to his home, unless he would have to squeeze past
            return new Vector2(Mathf.Clamp(at.x, -0.7f, 0.7f), before ? front + 0.4f + Mathf.Abs(at.y) * 0.4f : rear - 0.4f - Mathf.Abs(at.y) * 0.4f);

            float Beside(float side) => Mathf.Min(RoomAt(king, 0, side), RoomAt(king, 8, side)); // he sees it coming
        }

        // ---- Besides his duty

        /// Now and then a man walks up to a comrade, ties his boot, stops to listen, or follows a whim (Straying.cs). True while he does.
        bool Amuse(King king)
        {
            float now = Time.time;
            if (nextPastime <= 0) nextPastime = now + Random.Range(8f, 50f);
            if (king.State == KingState.Afraid || duty == Duty.Scout || rides) { pastime = Pastime.None; return false; }
            if (pastime == Pastime.None)
            {
                if (crossed && now > crossedUntil && !Alarmed) // back to his own side
                {
                    if (king.Velocity.sqrMagnitude < 0.4f) crossed = false; else { pastime = Pastime.Cross; begunAt = now; pastimeUntil = now + 14; }
                    return false;
                }
                if (now < nextPastime || now < lastPastime + 2.2f || Doing == "Catching up") return false;
                nextPastime = now + Random.Range(18f, 65f) / (curious * Mathf.Lerp(0.5f, 1.4f, free)) * (duty == Duty.Shield ? 2 : 1);
                lastPastime = now;
                Choose(king);
                if (pastime == Pastime.None) return false;
            }
            if (now > pastimeUntil || Walker.Flat(Post - Position).sqrMagnitude > 11 * 11) { bool turned = pastime == Pastime.Cross; EndPastime(); if (turned) crossed = false; return false; }
            switch (pastime)
            {
                case Pastime.Chat: return Chat();
                case Pastime.Probe: return Probe(king);
                case Pastime.Cross: return Cross(king);
                case Pastime.Warm: return WarmUp(king);
                case Pastime.LetPass: return LetPass(king);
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
                        if (Random.value < 0.6f) { Sounds.Play(Noise.Rustle, Position + dark * 12, 0.7f); Suspect(Position + dark * 12); }
                        foreach (var g in All) if (g != this && g.opponent == null && (g.Position - Position).sqrMagnitude < 40 && Random.value < 0.6f) g.LookTo(Position + dark * 10 + Vector3.up, Random.Range(1f, 2.4f));
                    }
                    Say("Listening");
                    return true;
            }
        }

        void Choose(King king)
        {
            float now = Time.time, r = Random.value;
            bool walking = king.State == KingState.Walking, stays = duty == Duty.Shield || duty == Duty.Banner || Looseness < 0.2f || TooManyAbsent();
            Vector2 home = HomeNow(king);
            begun = false;
            begunAt = now;
            if (r < 0.26f) // to a comrade, or to the fire of a torch
            {
                friend = null;
                float closest = 30;
                foreach (var g in All)
                {
                    float d = (g.Position - Position).sqrMagnitude * (g.duty == Duty.Torch ? 0.5f : 1);
                    if (g == this || g.rides || g.duty == Duty.Scout || g.errand != Errand.None || g.pastime != Pastime.None || g.opponent != null || d > closest) continue;
                    closest = d;
                    friend = g;
                }
                if (friend == null || duty == Duty.Shield) return;
                pastime = Pastime.Chat;
                pastimeUntil = now + Random.Range(7f, 16f);
                nextWord = now + 1;
            }
            else if (r < 0.33f) { pastime = Pastime.Boot; pastimeUntil = now + Figure.Length(Gesture.Kneel); }
            else if (r < 0.43f) { pastime = Pastime.Listen; pastimeUntil = now + Random.Range(2.5f, 5); }
            else if (r < 0.46f) { if (figure != null) { figure.Play(Gesture.Hit); Sounds.Play(Noise.TwigSnap, Position, 0.4f); } } // stumbles over a root
            else if (r < 0.52f) { if (Looseness > 0.4f) ChangePlaces(); }
            else if (stays) nextPastime = now + Random.Range(6f, 20f);
            else if (r < 0.66f)
            {
                if (!walking) return;
                pastime = Pastime.RunAhead;
                pastimeUntil = now + 14;
                hand = home.x < 0 ? -1 : 1;
                float at = Along(king), v = king.Velocity.magnitude, ahead = Mathf.Min(home.y + 7, at + Random.Range(3f, 6f) * 3.2f / Mathf.Max(0.9f, 3.2f - v)); // the others come on meanwhile
                goal = OnRoad(king, Fit(king, hand * 2, ahead), ahead, out _);
            }
            else if (r < 0.8f) { if (PlanProbe(king, walking)) { pastime = Pastime.Probe; pastimeUntil = now + 12; } }
            else if (r < 0.87f) { if (walking && !crossed && stands == null && !Stands && Mathf.Abs(home.x) > 1.2f && Mathf.Abs(home.x) < 3.2f && Along(king) > 0 == home.y > -2) { pastime = Pastime.Cross; pastimeUntil = now + 14; } }
            else if (r < 0.94f)
            {
                if (Stands || !NightLights.Nearest(Position + king.Heading * (walking ? 4 : 0), 6, out whimWay)) return;
                pastime = Pastime.Warm;
                pastimeUntil = now + 14;
                Vector3 off = Walker.Flat(Position - whimWay);
                goal = whimWay + (off.sqrMagnitude > 0.1f ? off.normalized : -king.Heading) * 1.3f;
                goal.y = Position.y;
            }
            else if (walking && !Stands && home.y > -2 && home.y < 7)
            {
                pastime = Pastime.LetPass;
                pastimeUntil = now + 16;
                passTo = -CartRear(king) - Random.Range(2.5f, 7);
                Vector3 right = new Vector3(king.Heading.z, 0, -king.Heading.x);
                hand = Vector3.Dot(Position - king.Position, right) < 0 ? -1 : 1;
                float along = Along(king) + 2.5f;
                goal = king.Beside(hand * Mathf.Max(CartSide(king) + 0.9f, RoomAt(king, along, hand) - 0.3f), along);
            }
        }

        /// Walks beside a comrade; they look at each other and talk with their hands.
        bool Chat()
        {
            if (friend == null || friend.down || friend.opponent != null || friend.pastime != Pastime.None) { EndPastime(); return false; }
            Vector3 way = friend.walker.Velocity.sqrMagnitude > 0.5f ? friend.walker.Velocity.normalized : friend.transform.forward, right = new Vector3(way.z, 0, -way.x);
            if (!begun) { begun = true; chatHand = Vector3.Dot(Position - friend.Position, right) < 0 ? -1 : 1; } // he stays on that side
            float hand = chatHand;
            Vector3 beside = friend.Position + right * (hand * 1.2f);
            if (Cart.Outside(beside, 0.6f) != beside) { chatHand = -hand; beside = friend.Position - right * (hand * 1.2f); } // not between him and the carriage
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
