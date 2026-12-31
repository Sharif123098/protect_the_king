using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Nobody only watches a fight. Whoever finds no room at an enemy closes the ring around it: weapon up, a feint, a quick stab from the side, a cry, and in for a comrade who can bear no more. When king or carriage are struck everybody runs there.
    public sealed partial class Guard
    {
        const float NearBy = 26, FarOff = 45, PostNear = 17, PostFar = 34; // from how far he comes: to any enemy, to one that is at the king; the last two for those with a post further out

        static Threat kingsFoe; // who has struck at king or carriage last
        static float kingsFoeUntil, nextKingCry, nextFightCry, rearAt;

        Threat joined; // what he has gone for although it is not at his own post
        Threat minds; // whom he keeps in the ring
        Threat hurtBy;
        float hurtByAt = -99, ringTurn, ringTurnAt, ringBeat, dartUntil, nextDart, breathUntil, getUpAt;
        bool rear, darts;

        static void ForgetFight() { kingsFoe = null; kingsFoeUntil = nextKingCry = nextFightCry = rearAt = 0; }

        /// King or carriage have been struck from there: all who can still run come.
        internal static void KingStruck(Vector3 from)
        {
            float now = Time.time;
            var by = Threat.Nearest(from, 3.5f, true);
            if (by != null) { kingsFoe = by; kingsFoeUntil = now + 6; }
            if (now < nextKingCry) return;
            nextKingCry = now + Random.Range(11f, 20f);
            Speech.Say(ClosestTo(from, 30), Of(kingCries), 0.95f);
        }

        static readonly string[] kingCries = { "The king! To the king!", "They are at the carriage! All of you, here!", "Get them away from him!", "To the king, quick!", "Not one step nearer to him!" },
            helpCries = { "Hold on, I am coming!", "Leave him alone, you beast!", "Get it off him!", "Here! Look at me!", "I am with you!" },
            swapCries = { "Get back, I have it!", "Catch your breath, my turn!", "Behind me, you are bleeding!" },
            ringCries = { "Close the ring!", "Do not let it out!", "From the left! From the left!", "Come on then!", "Keep it busy!", "Now, all together!", "Mind the claws!" };

        /// Everybody in earshot hears it, but not all the time.
        void FightCry(string[] lines, float chance)
        {
            if (Time.time < nextFightCry || Random.value > chance) return;
            nextFightCry = Time.time + Random.Range(5f, 9f);
            Speech.Say(this, Of(lines), 0.72f);
        }

        /// The enemy that concerns him most: at the king, on a comrade who is hurt or down, or simply near. Null when it is not his fight.
        Threat Concern(King king)
        {
            Threat best = null;
            bool post = Outpost;
            float least = float.MaxValue, now = Time.time;
            foreach (var t in Threat.All)
            {
                if (!Standing(t) || !t.ScaresKing) continue;
                bool pressing = Pressing(t) || t == kingsFoe && now < kingsFoeUntil;
                float d = Walker.Flat(t.Position - Position).magnitude, reach = pressing ? post ? PostFar : FarOff : post ? PostNear : NearBy;
                if (d > reach || king != null && Walker.Flat(t.Position - king.Position).sqrMagnitude > 38 * 38 && d > 12) continue;
                float worth = d - (pressing ? 12 : 0) - (t == minds || t == joined ? 3 : 0);
                foreach (var g in All) if (g != this && g.hurtBy == t && now < g.hurtByAt + 4) { worth -= g.Floor ? 9 : 4; break; }
                foreach (var g in Fallen) if ((g.Middle - t.Position).sqrMagnitude < 9) { worth -= 3; break; }
                int on = 0;
                foreach (var g in All) if (g != this && (g.opponent == t || g.minds == t)) on++;
                worth += on * 1.4f;
                if (worth < least) { least = worth; best = t; }
            }
            return best;
        }

        bool Floor => getUpAt > 0;

        /// One man in seven keeps the back of the king free, always the one who stands best for it. All others are for the fight.
        static void ShareRear(King king)
        {
            float now = Time.time;
            if (now < rearAt && rearAt < now + 9) return;
            rearAt = now + 3;
            Vector3 way = ToDanger(king);
            int need = All.Count < 5 ? 0 : (All.Count + 2) / 7;
            foreach (var g in All) if (g.duty == Duty.Shield) need = Mathf.Max(0, need - 1);
            foreach (var g in All) g.rear = false;
            for (; need > 0; need--)
            {
                Guard best = null;
                float most = float.MinValue;
                foreach (var g in All)
                {
                    if (g.rear || g.opponent != null || g.Outpost || g.duty != Duty.Outer && g.duty != Duty.Axeman && g.duty != Duty.Scout || g.Order != Order.ProtectKing || g.ForCommander) continue;
                    Vector3 off = Walker.Flat(g.Position - king.Position);
                    float worth = -Vector3.Dot(off, way) - off.magnitude * 0.3f;
                    if (worth > most) { most = worth; best = g; }
                }
                if (best == null) return;
                best.rear = true;
            }
        }

        /// He takes part: at the enemy if there is room, otherwise in the ring around it. False when nothing near needs him.
        bool Join(King king)
        {
            joined = null;
            if (!Aware || king == null || Marksman || rides || Serves || duty == Duty.Shield || duty == Duty.Banner || ForCommander || patient != null) { minds = null; return false; }
            ShareRear(king);
            var foe = Concern(king);
            if (foe == null) { minds = null; return false; }
            float now = Time.time, away = Walker.Flat(foe.Position - Position).magnitude;
            if (rear && !Pressing(foe) && away > 7) { minds = null; HoldRear(king); return true; }
            if (minds != foe) { if (minds == null && away > 5) FightCry(Pressing(foe) ? kingCries : helpCries, 0.4f); minds = foe; ringTurnAt = 0; ringBeat = now + Random.Range(0.3f, 1.6f); }
            if (duty != Duty.Torch && now >= breathUntil && Room(foe) > 0)
            {
                joined = foe;
                StartFight(foe);
                if (Fight()) return true;
                EndFight();
                joined = null;
            }
            else if (duty != Duty.Torch && now >= breathUntil) Relieve(foe, now);
            if (opponent == null) Ring(foe);
            return true;
        }

        /// How many more can go for it.
        int Room(Threat foe)
        {
            int on = 0;
            foreach (var g in All) if (g != this && g.opponent == foe && !g.darts) on++;
            return Enough(foe) - on;
        }

        /// At the wall behind the king, eyes outward.
        void HoldRear(King king)
        {
            Vector3 way = -ToDanger(king);
            int before = 0;
            foreach (var g in All) if (g.rear && g.number < number) before++;
            way = Quaternion.Euler(0, before % 2 == 0 ? -28 - before * 9 : 28 + before * 9, 0) * way;
            Keep(AtHull(king, way, 1.3f), king.Heading, king.Velocity.magnitude, way, Run, 0.9f, "Covering the rear");
        }

        /// In for one who can bear no more: that one steps back out of reach and gets his breath.
        void Relieve(Threat foe, float now)
        {
            if (Walker.Flat(foe.Position - Position).sqrMagnitude > 49 || Life.Share < 0.4f) return;
            foreach (var g in All)
            {
                if (g == this || g.opponent != foe || g.Life.Share > 0.4f || g.Life.Share > Life.Share - 0.25f || g.duty == Duty.Shield || g.landsAt > 0) continue;
                g.EndFight();
                g.breathUntil = now + Random.Range(6f, 10f);
                g.minds = foe;
                g.joined = null;
                if (g.figure != null) g.figure.Play(Gesture.Dodge);
                joined = foe;
                StartFight(foe);
                nextBlow = now + 0.25f;
                FightCry(swapCries, 0.8f);
                return;
            }
        }

        /// Around the enemy with the others, just out of its reach, and never quite still.
        void Ring(Threat foe)
        {
            float now = Time.time, wide = foe.Girth + (duty == Duty.Torch ? 4.4f : now < breathUntil ? 5.6f : 3.1f + number % 3 * 0.35f);
            Vector3 from = Walker.Flat(Position - foe.Position);
            float away = from.magnitude, bearing = Bearing(from);
            if (now >= ringTurnAt || ringTurnAt > now + 9)
            {
                // Where the next one stands too near, a step on around it.
                ringTurnAt = now + Random.Range(1.6f, 3.6f);
                float push = 0;
                foreach (var g in All)
                {
                    if (g == this || g.opponent != foe && g.minds != foe) continue;
                    float gap = Mathf.DeltaAngle(Bearing(Walker.Flat(g.Position - foe.Position)), bearing);
                    if (Mathf.Abs(gap) < 38) push += (gap == 0 ? number % 2 * 2 - 1 : Mathf.Sign(gap)) * (38 - Mathf.Abs(gap));
                }
                if (Mathf.Abs(push) < 8 && Random.value < 0.35f) push = Random.Range(-26f, 26f);
                ringTurn = bearing + Mathf.Clamp(push, -55, 55);
            }
            float angle = ringTurn * Mathf.Deg2Rad;
            Vector3 slot = foe.Position + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * wide;
            if (CartBetween(slot, foe.Position)) { ringTurn = bearing; slot = foe.Position + (away > 0.2f ? from / away : Vector3.forward) * wide; }
            float off = Walker.Flat(slot - Position).magnitude;
            walker.Strafes = away < 8;
            walker.Face(-from);
            // Too near is worse than too far: out of its claws, else only when it is worth a step.
            if (off < (resting ? 1.3f : 0.45f) && away > wide - 0.9f) { resting = true; walker.Stop(); }
            else { resting = false; Go(slot, away > 9 ? Run : Mathf.Clamp(1.2f + off * 1.1f, 1.5f, 4.2f), 0.3f); }
            Say(now < breathUntil ? "Catching his breath" : away > 9 ? "Coming to help" : duty == Duty.Torch ? "Lighting the fight" : "Closing the ring");
            if (away > wide + 2.5f || now < ringBeat || now < winceAt || landsAt > 0) return;
            ringBeat = now + Random.Range(1.3f, 3.4f);
            if (now < breathUntil) return;
            float dice = Random.value;
            if (duty != Duty.Torch && dice < 0.45f && now >= nextDart && !Darting(foe) && !CartBetween(Position, foe.Position))
            {
                // In from where it does not look, one blow, and out again.
                nextDart = now + Random.Range(3.5f, 7f);
                dartUntil = now + 2.6f;
                darts = true;
                joined = foe;
                StartFight(foe);
                darts = true; // StartFight has cleared it
                nextBlow = now;
                return;
            }
            if (figure == null) return;
            if (dice < 0.75f) { var was = opponent; opponent = foe; PickBlow(now); opponent = was; figure.Strike(mark3, plane, stabs, Random.Range(0.3f, 0.42f), 1, true); Sounds.Play(Noise.Swing, Position + Vector3.up, 0.35f); if (walker.Velocity.sqrMagnitude < 1) walker.Shove(-from.normalized * 1.6f); }
            else { figure.Play(Gesture.Taunt); FightCry(ringCries, 0.7f); }
        }

        bool Darting(Threat foe)
        {
            foreach (var g in All) if (g != this && g.darts && g.opponent == foe) return true;
            return false;
        }

        /// One of the ring has struck, or his chance is gone: back to his place.
        void EndDart()
        {
            var foe = opponent;
            EndFight();
            darts = false;
            joined = null;
            minds = foe;
            settleUntil = 0;
            if (Standing(foe)) walker.Shove(Walker.Flat(Position - foe.Position).normalized * 2.6f);
            ringBeat = Time.time + Random.Range(1f, 2.4f);
            ringTurnAt = 0;
        }

        // ---- Being struck

        /// Leaps back out of a blow that he has seen coming.
        void Evade(Threat from)
        {
            Vector3 back = Walker.Flat(Position - from.Position).normalized, across = new Vector3(back.z, 0, -back.x) * (Random.value < 0.5f ? 1 : -1);
            landsAt = 0;
            nextBlow = Mathf.Max(nextBlow, Time.time + 0.45f);
            walker.Shove((back * 0.8f + across * 0.6f).normalized * 4.6f);
            if (figure != null) figure.Play(Gesture.Dodge);
        }

        /// The blow has thrown him to the ground. He is up again after a moment, if somebody keeps it off him.
        void Tumble(float now)
        {
            if (rides || figure == null || down || getUpAt > 0) return;
            landsAt = shotAt = blockAt = hurlAt = 0;
            bool fought = opponent != null;
            var foe = opponent;
            EndFight();
            if (fought) minds = foe;
            walker.Stop();
            walker.Drift(Vector3.zero);
            Topples(true);
            getUpAt = now + Random.Range(1.5f, 2.3f);
            upAt = getUpAt + 1.35f;
            Sounds.Play(Noise.ManFalls, Position, 0.8f);
            Say("Thrown down");
            foreach (var g in All)
            {
                if (g == this || g.opponent != null || g.Floor || g.Marksman || (g.Position - Position).sqrMagnitude > 200) continue;
                g.nextThink = 0;
                g.breathUntil = 0;
                g.FightCry(helpCries, 0.8f);
            }
        }

        /// True while he lies or struggles to his feet.
        bool Floored(float now)
        {
            if (getUpAt <= 0) return false;
            ComeToRest();
            if (now >= getUpAt && getUpAt > 0) { upAt = now + 1.35f; getUpAt = 0; figure.Rise(1.3f); nextThink = upAt; winceAt = upAt; return true; }
            return true;
        }
    }
}
