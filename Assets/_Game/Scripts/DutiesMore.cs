using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the six kinds do that join later: crossbow, halberd, hound, monk, drummer and alchemist.
    public sealed partial class Guard
    {
        const float BoltRange = 28, BoltSpeed = 52, LongReach = 0.9f, BlessNear = 2.4f, BlessWide = 4.2f, DrumReach = 11, FarthestThrow = 16;

        static readonly string[] blessing = { "Hold still. It will pass.", "Breathe. The night is not done with you yet.", "Light, close this wound.", "Up with you. The king needs us all." };
        static readonly string[] banning = { "Back to your grave!", "This light is not for you!", "Rest, poor soul!" };
        static readonly string[] throwing = { "Fire! Stand clear!", "Mind your beards!", "This one burns well!", "Let there be light!" };
        static readonly string[] holding = { "Hold the line!", "None gets past us!", "Points down! Let them come!" };
        static readonly string[] scents = { "The hound has a scent", "He smells something", "Easy, boy. Something is there", "His hair stands up. There is something" };

        /// Those who help the others and strike only when something is upon them.
        bool Serves => duty == Duty.Monk || duty == Duty.Drummer;

        float LongArm => duty == Duty.Halberd ? LongReach : 0;

        /// How good he is with a blade, and how long he needs for a blow.
        float Skill => duty == Duty.Banner || duty == Duty.Torch || Marksman || Serves ? 0.7f : duty == Duty.Axeman ? 2 : duty == Duty.Halberd ? 1.25f : 1;
        float Slowness => (duty == Duty.Axeman ? 1.4f : duty == Duty.Halberd ? 1.25f : 1) * Courage(Position);

        /// How often they have done what only they can do, for tests.
        static int bolts, flasks, blessings, reels, rolls;
        internal static string Deeds => bolts + " bolts, " + flasks + " flasks, " + blessings + " blessings, " + reels + " reeled, " + rolls + " rolls, " + Hound.Bites + " bites, " + Hound.Smells + " scents";

        // ---- Reeling

        static readonly Dictionary<Threat, float> firm = new Dictionary<Threat, float>();

        /// It loses its blow. Not again and again: afterwards it stands firm for a while.
        internal static bool Reels(Threat t, Vector3 from, float chance)
        {
            float now = Time.time;
            if (!Standing(t) || Random.value > chance || firm.TryGetValue(t, out float until) && now < until && until < now + 9) return false;
            if (firm.Count > 60) firm.Clear();
            firm[t] = now + Random.Range(2.6f, 4.2f);
            t.Stagger(from);
            reels++;
            return true;
        }

        // ---- Every frame, and every beat

        void MoreDuty(float now)
        {
            if (duty == Duty.Drummer) Drum(now);
            else if (duty == Duty.Monk) { if (blessAt > 0 && now >= blessAt) Shine(now); }
            else if (duty == Duty.Alchemist && hurlAt > 0 && now >= hurlAt) Hurl();
        }

        // ---- Halberd

        float nextShout;

        /// His place in the line: across the way of the danger, some steps before the king.
        Vector3 InLine(King king)
        {
            Vector3 way = ToDanger(king);
            float across = (place - (mates - 1) * 0.5f) * 2;
            return king.Rides ? AtHull(king, Quaternion.Euler(0, across * 11, 0) * way, 3) : king.Position + Outward(new Vector2(across, 4), way);
        }

        bool HoldLine(King king)
        {
            if (!Defend(InLine(king), 5.5f, true, 3)) return false;
            if (place == 0 && Time.time > nextShout) { nextShout = Time.time + Random.Range(25f, 60f); Speech.Say(this, Of(holding), 0.7f); }
            return true;
        }

        /// The long point catches what comes running, and often stops the others too.
        void Thrust(bool runs)
        {
            if (Reels(opponent, Position, runs ? 1 : 0.4f) && runs) Sounds.Play(Noise.Crunch, opponent.Position + Vector3.up, 0.6f);
        }

        static string Of(string[] lines) => lines[Random.Range(0, lines.Length)];

        // ---- Monk

        Life blessed;
        float blessAt, blessUntil, nextBless, nextSeek;

        /// Goes to whoever is hurt worst and heals him and all around him. The restless dead cannot bear it. True while he does.
        bool Bless()
        {
            if (duty != Duty.Monk) return false;
            float now = Time.time;
            if (now < blessUntil)
            {
                walker.Stop();
                if (blessed != null && blessed != Life) walker.Face(blessed.Position - Position);
                Say("Blessing");
                return true;
            }
            if (now < nextBless || opponent != null && (opponent.Position - Position).sqrMagnitude < 6 && !Restless(opponent)) return false;
            if (Threat.Nearest(Position, 6, true) is Threat dead && Restless(dead)) { blessed = null; Raise(now, banning, 0.8f); return true; }
            if (!NeedsHelp(blessed))
            {
                if (now < nextSeek) return false;
                nextSeek = now + Random.Range(0.7f, 1.2f);
                blessed = FindHurt();
                if (blessed == null) return false;
            }
            Vector3 to = Walker.Flat(blessed.Position - Position);
            float away = to.magnitude;
            if (blessed != Life && away > BlessNear)
            {
                if (opponent != null) EndFight();
                Say("Going to the wounded");
                walker.Strafes = away < 3;
                Go(blessed.Position - to / away * 1.6f, Alarmed ? Run : Mathf.Clamp(away * 0.7f, 1.4f, Jog), 0.4f);
                return true;
            }
            Raise(now, blessing, 0.45f);
            return true;
        }

        void Raise(float now, string[] words, float chance)
        {
            BeginDuty();
            walker.Stop();
            blessAt = now + Figure.ImpactTime(Gesture.Bless);
            blessUntil = now + 2.3f;
            nextBless = now + Random.Range(7f, 10f);
            if (figure != null) figure.Play(Gesture.Bless);
            if (Random.value < chance) Speech.Say(this, Of(words), 0.6f);
        }

        static bool Restless(Threat t) => t != null && t.TryGetComponent<Creature>(out var one) && (one.Kind == Kind.Wraith || one.Kind == Kind.Zombie);

        bool NeedsHelp(Life who)
        {
            if (who == null || !who.isActiveAndEnabled || (who.Position - Position).sqrMagnitude > 26 * 26) return false;
            if (!who.Standing) return who.Who == Who.Guard && who.TryGetComponent<Guard>(out var man) && Fallen.Contains(man) && Threat.Nearest(who.Position, 5, true) == null;
            return who.Share < (who.Who == Who.Guard ? 0.68f : 0.8f);
        }

        Life FindHurt()
        {
            Life worst = null;
            float least = float.MaxValue;
            foreach (var one in Life.All)
            {
                if (!NeedsHelp(one)) continue;
                bool taken = false;
                foreach (var g in All) taken |= g != this && g.duty == Duty.Monk && g.blessed == one;
                float worth = (one.Position - Position).magnitude * 0.06f + one.Share * 2 - (one.Who == Who.Commander ? 0.8f : one.Who == Who.King ? 0.6f : one.Standing ? 0 : 0.5f) + (one == Life ? 0.5f : 0);
                if (!taken && worth < least) { least = worth; worst = one; }
            }
            return worst;
        }

        /// The lantern flares up.
        void Shine(float now)
        {
            blessAt = 0;
            blessings++;
            Vector3 middle = blessed != null ? Vector3.Lerp(Position, blessed.Position, 0.6f) : Position;
            Wonders.Pulse(middle, BlessWide, new Color(1, 0.88f, 0.55f, 0.3f), 1.5f, 4.5f);
            Sounds.Play(Noise.Chime, Position + Vector3.up * 2, 0.7f);
            for (int i = Life.All.Count - 1; i >= 0; i--)
            {
                var one = Life.All[i];
                if ((one.Position - middle).sqrMagnitude > BlessWide * BlessWide) continue;
                if (one.Standing) one.Heal(one.Full * (one.Who == Who.Guard ? 0.24f : one.Who == Who.Commander ? 0.16f : 0.05f));
                else if (one.TryGetComponent<Guard>(out var man)) man.Help(0.55f);
                else continue;
                if (one.Standing && one.Share > 0.75f && one == blessed) blessed = null;
            }
            for (int i = Threat.All.Count - 1; i >= 0; i--)
            {
                var t = Threat.All[i];
                if (!Standing(t) || !Restless(t) || (t.Position - Position).sqrMagnitude > 49) continue;
                t.Stagger(Position);
                t.TakeHit(damage * 3.4f, Position);
            }
        }

        // ---- Drummer

        static readonly float[] march = { 0.92f, 0.92f, 0.46f, 0.46f, 0.92f }, war = { 0.4f, 0.4f, 0.2f, 0.2f, 0.4f, 0.2f, 0.2f };
        float nextBeat, heardAt, playUntil, pauseUntil, nextRoll;
        int beat;
        bool warlike;

        /// A slow step now and then on the road, and the quick one in a fight.
        void Drum(float now)
        {
            if (heardAt > 0 && now >= heardAt)
            {
                heardAt = 0;
                Sounds.Play(Noise.Drum, Position + Vector3.up, warlike ? beat % war.Length == 1 ? 1.5f : 1 : 0.5f);
            }
            if (figure == null || seated || landsAt > 0 || blockAt > 0 || now < winceAt || CastleLife.Home && !CastleLife.Raided) return;
            var king = King.Instance;
            bool fight = Alarmed && Aware;
            if (fight != warlike) { warlike = fight; beat = 0; nextBeat = now + 0.4f; playUntil = 0; nextRoll = now + 3; if (!fight) pauseUntil = now + Random.Range(12f, 30f); }
            if (!fight)
            {
                bool walks = king != null && king.Velocity.sqrMagnitude > 0.3f && !Story.Plays && !crouched && spied == null;
                if (now >= playUntil && now >= pauseUntil && walks) { playUntil = now + Random.Range(13f, 24f); pauseUntil = playUntil + Random.Range(45f, 100f); beat = 0; nextBeat = now; }
                if (now >= playUntil || !walks) return;
            }
            if (now < nextBeat) return;
            var step = fight ? war : march;
            nextBeat = now + step[beat++ % step.Length];
            heardAt = now + Figure.Upbeat;
            figure.Beat();
            if (!fight) return;
            if (now < nextRoll) return;
            // The roll that crawlers and stalkers cannot stand.
            nextRoll = now + Random.Range(6f, 9f);
            rolls++;
            Wonders.Pulse(Position, 3, new Color(1, 0.62f, 0.24f, 0.4f), 0.7f, 0);
            foreach (var t in Threat.All) if (Standing(t) && (t.Position - Position).sqrMagnitude < 81 && t.TryGetComponent<Creature>(out var one)) one.Startle(Position);
        }

        /// Blows follow each other faster near a drummer who beats for a fight, and near the colours.
        static float Courage(Vector3 at)
        {
            float heart = Colours(at);
            if (many[(int)Duty.Drummer] == 0) return heart;
            foreach (var g in All) if (g.duty == Duty.Drummer && g.warlike && !g.down && (g.Position - at).sqrMagnitude < DrumReach * DrumReach) return 0.72f * heart;
            return heart;
        }

        // ---- Alchemist

        float hurlAt, nextHurl;
        Vector3 hurlTo;

        /// Keeps away from the enemies and throws fire where several of them are, but never among friends.
        bool ThrowFire(Vector3 centre, float reach, bool onlyScary, Vector3 stand)
        {
            if (hurlAt <= 0 && Defend(Position, 0, true, TooNear)) { mark = null; return true; }
            float now = Time.time;
            if (hurlAt <= 0 && (!Standing(mark) || now >= chooseMarkAt)) { chooseMarkAt = now + 1.4f; mark = FindMark(centre, reach, 30, onlyScary); }
            if (mark == null && hurlAt <= 0) return false;
            Vector3 way = hurlAt > 0 ? hurlTo - Position : Walker.Flat(mark.Position - Position);
            walker.Strafes = true;
            walker.Face(way);
            Say(hurlAt > 0 || now >= nextHurl ? "Throwing fire" : "Mixing fire");
            if (hurlAt > 0) { walker.Stop(); return true; }
            if (now >= nextHurl && now >= winceAt && FindHeap(out hurlTo))
            {
                walker.Stop();
                walker.Face(hurlTo - Position);
                hurlAt = now + Figure.ImpactTime(Gesture.Throw);
                nextHurl = now + Random.Range(8f, 12.5f);
                if (figure != null) { figure.LookAt(hurlTo); figure.Play(Gesture.Throw); }
                if (Random.value < 0.35f) Speech.Say(this, Of(throwing), 0.7f);
                return true;
            }
            float away = Walker.Flat(stand - Position).magnitude;
            if (away > (resting ? 2.2f : 0.8f)) { resting = false; Go(stand, Mathf.Clamp(1.5f + away * 0.5f, 1.8f, Run), 0.5f); }
            else { resting = true; walker.Stop(); }
            return true;
        }

        bool FindHeap(out Vector3 best)
        {
            best = default;
            float most = 0;
            foreach (var t in Threat.All)
            {
                if (!Standing(t) || !t.ScaresKing) continue;
                Vector3 at = t.Position;
                if (t.TryGetComponent<Walker>(out var runs)) at += Vector3.ClampMagnitude(runs.Velocity * 1.1f, 5);
                float far = Walker.Flat(at - Position).magnitude;
                if (far < 4.5f || far > FarthestThrow || Wonders.Burns(at) || Aimed(at) || !FreeOfFriends(at)) continue;
                float worth = t.Full * 0.004f;
                foreach (var other in Threat.All) if (Standing(other) && (other.Position - t.Position).sqrMagnitude < 9) worth++;
                if (worth > most) { most = worth; best = at; }
            }
            return most > 0;
        }

        /// Another one throws there just now.
        static bool Aimed(Vector3 at)
        {
            foreach (var g in All) if (g.duty == Duty.Alchemist && g.nextHurl > Time.time + 5.5f && (g.hurlTo - at).sqrMagnitude < 30) return true;
            return false;
        }

        static bool FreeOfFriends(Vector3 at)
        {
            foreach (var one in Life.All) if (Walker.Flat(one.Position - at).sqrMagnitude < (one.Who == Who.Guard ? 3.6f : 14)) return false;
            return Cart.Gap(at) > 3.4f;
        }

        void Hurl()
        {
            hurlAt = 0;
            flasks++;
            Wonders.Throw(Position + Vector3.up * 1.95f + transform.forward * 0.35f + transform.right * 0.25f, hurlTo, damage);
            Sounds.Play(Noise.Swing, Position + Vector3.up * 1.6f, 0.5f);
        }

        // ---- Hound

        Hound hound;
        /// The dog that goes with him, or null.
        internal Hound Dog => hound;
        internal bool Down => down;
        internal static bool Danger => Alarmed;

        void CallHound() { hound = GetComponentInChildren<Hound>(true); if (hound != null) hound.Keeper = this; }

        /// How far he notices what hides, and how surely.
        float Nose => duty == Duty.Hound ? 25 : duty == Duty.Scout ? 14 : 9;
    }
}
