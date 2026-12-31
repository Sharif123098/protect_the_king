using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// How each man goes about his part in a fight, by what kind of man he is: one charges at once, one lifts his shield and lets it come, one waits for its blow to miss and is in before it has its balance again, one falls back to the king when he bleeds. Who does which part is shared out in BattleShares.cs.
    public sealed partial class Guard
    {
        enum Nerve { Bold, Steady, Wary, Patient, Protective, Nervous }
        /// The first moments when an enemy is his: goes at once, steps towards it with care, lets it come, looks first, shrinks back first.
        enum Taking { Charge, Prepare, Brace, Stare, Shrink }

        /// How often each kind of man takes it in which way, in the order of Taking.
        static readonly float[][] takings =
        {
            new[] { 6f, 2, 0.6f, 1, 0 }, new[] { 2f, 3, 3.6f, 1, 0 }, new[] { 1f, 2.6f, 3, 3, 0.5f }, new[] { 1f, 4, 1.6f, 2, 0 }, new[] { 3f, 2.6f, 3, 0.8f, 0 }, new[] { 1.6f, 1, 2, 2.4f, 3 }
        };
        static readonly string[] looksUp = { "What is that?", "There! Do you see it?", "By the king... look at that.", "Steady. Wait for it.", "Here it comes." },
            sideCries = { "This side is still quiet!", "Eyes out! There may be more of them!", "Watch the trees behind us!", "Do not all look one way!", "I have this side!" },
            closeCries = { "I stay with the king!", "Nobody leaves the carriage!", "Close up around him!", "Behind us, my king!" },
            coverCries = { "Stay down, I have you!", "Get behind me!", "Not him, you will not!" },
            openCries = { "Now!", "It is open! Strike!", "There, its back!" },
            hurtCries = { "I am bleeding! Take my place!", "I need a moment!", "Somebody, take it off me!" },
            whispers = { "Did you hear that?", "Something is there...", "Keep your hand on your sword." };

        static float nextUneasy;

        Nerve nerve;
        Taking taking;
        Threat met, shunned; // the one he has made up his mind about; the one he does not get at
        float metAt = -99, takeFrom, takeUntil, shunUntil, nextAct, nextFalter, glimpseUntil;
        Vector3 eyes; // the side he watches

        /// How long he needs until he does something: 1 is usual.
        float Slow => nerve == Nerve.Bold ? 0.5f : nerve == Nerve.Patient || nerve == Nerve.Wary ? 1.3f : nerve == Nerve.Nervous ? Random.Range(0.3f, 1.8f) : 0.9f;
        /// How little he likes to leave the king, in metres.
        float Leaves => nerve == Nerve.Protective ? -4 : nerve == Nerve.Nervous ? -2.5f : nerve == Nerve.Wary ? -1 : nerve == Nerve.Bold ? 4 : 0;
        /// How little he likes to go for it, in metres.
        float Shy(Threat t) => (nerve == Nerve.Bold ? -4 : nerve == Nerve.Wary ? 2.5f : nerve == Nerve.Patient ? 2 : nerve == Nerve.Protective ? 1 : nerve == Nerve.Nervous ? 4 : 0) + (duty == Duty.Halberd ? 3 : duty == Duty.Axeman ? t.Full > 400 ? -4 : -1.5f : 0);
        float WaitsBadly => nerve == Nerve.Patient ? -5 : nerve == Nerve.Wary ? -2 : nerve == Nerve.Bold ? 3 : 0;

        /// A new danger: he is the man he always is, but now and then not today.
        void Steel()
        {
            int which = number / 2 % 2;
            nerve = Random.value < 0.22f ? (Nerve)Random.Range(0, 6) : Temper == Temper.Stern ? which == 0 ? Nerve.Steady : Nerve.Protective : Temper == Temper.Warm ? which == 0 ? Nerve.Protective : Nerve.Steady
                : Temper == Temper.Timid ? which == 0 ? Nerve.Nervous : Nerve.Wary : which == 0 ? Nerve.Bold : Nerve.Patient;
            met = shunned = null;
            nextAct = 0;
        }

        /// His part of the fight. False when he has none, and does his duty.
        bool Acts(King king)
        {
            Share(king);
            if (task == Task.None) return false;
            float now = Time.time;
            if (Standing(opponent) && landsAt <= 0 && !darts)
            {
                bool his = opponent == quarry;
                float away = Walker.Flat(opponent.Position - Position).magnitude - opponent.Girth;
                if (his && task == Task.Strike) { if (Falters(away, now)) Share(king); }
                else if (away > (his ? 2.8f : task == Task.Close && Pressing(opponent) ? 8 : 4.5f)) EndFight(); // others have it in hand
            }
            joined = task == Task.Strike ? quarry : null;
            if ((opponent != null || task != Task.Strike || hurtBy != quarry && now < hurtByAt + 1) && Defend(Position, 0, true, task == Task.Circle ? 2.4f : task == Task.Close ? 7.5f : 4)) { if (!darts) minds = opponent; return true; }
            if (task != Task.Strike && task != Task.Circle) minds = null;
            if (now < taskFrom && task != Task.Strike) // has not taken it in yet
            {
                walker.Stop();
                walker.Face(DangerPlace - Position);
                Say("Looking up");
                return true;
            }
            switch (task)
            {
                case Task.Strike: Approach(quarry, now); break;
                case Task.Circle: minds = quarry; Ring(quarry); break;
                case Task.Close: HoldClose(king, now); break;
                case Task.Cover: StandOver(now); break;
                case Task.Second: HoldSecond(king, now); break;
                default: HoldSide(king, now); break;
            }
            return true;
        }

        /// He can bear little more, and somebody else is there: out of it, to get his breath.
        bool Falters(float away, float now)
        {
            float bears = nerve == Nerve.Bold ? 0.12f : nerve == Nerve.Nervous ? 0.42f : nerve == Nerve.Wary ? 0.34f : 0.24f;
            if (Life.Share > bears || now < nextFalter || away > 4 || Pressing(opponent)) return false;
            bool alone = true;
            foreach (var g in All) if (g != this && g.opponent == opponent && g.Life.Share > 0.4f) { alone = false; break; }
            if (alone) return false;
            nextFalter = now + 14;
            breathUntil = now + Random.Range(6f, 10f);
            Vector3 back = Walker.Flat(Position - opponent.Position).normalized;
            EndFight();
            if (figure != null) figure.Play(Gesture.Dodge);
            walker.Shove(back * 3);
            FightCry(hurtCries, 0.7f);
            shareAt = 0;
            return true;
        }

        // ---- When an enemy is his

        void MakeUpMind(Threat foe, float away, float now)
        {
            met = foe;
            bool alone = true;
            foreach (var g in All) if (g != this && (g.opponent == foe || g.quarry == foe && g.met == foe && g.taking == Taking.Charge && g.task == Task.Strike)) { alone = false; break; }
            if (Pressing(foe) || alone && away < 18) { taking = Taking.Charge; takeFrom = now + Random.Range(0f, 0.25f); takeUntil = now + 9; if (alone && away > 5) FightCry(Pressing(foe) ? kingCries : helpCries, 0.4f); return; }
            var odds = takings[(int)nerve];
            float sum = 0, hurt = Life.Share < 0.5f ? 0.4f : 1, big = foe.Full > 400 ? 0.6f : 1;
            for (int i = 0; i < odds.Length; i++) sum += odds[i] * (i == 0 ? hurt * big * (duty == Duty.Axeman ? 1.6f : 1) : 1);
            float dice = Random.value * sum;
            int how = 0;
            for (; how < odds.Length - 1; how++) { dice -= odds[how] * (how == 0 ? hurt * big * (duty == Duty.Axeman ? 1.6f : 1) : 1); if (dice < 0) break; }
            taking = (Taking)how;
            takeFrom = now + Slow * Random.Range(0.05f, 0.5f);
            takeUntil = takeFrom + (taking == Taking.Prepare ? Random.Range(0.8f, 2.4f) : taking == Taking.Brace ? Random.Range(1.2f, 3.4f) : taking == Taking.Stare ? Random.Range(0.6f, 1.5f) : Random.Range(0.7f, 1.4f)) * (nerve == Nerve.Patient ? 1.4f : 1);
            nextAct = takeFrom;
        }

        void Approach(Threat foe, float now)
        {
            Vector3 to = Walker.Flat(foe.Position - Position);
            float away = to.magnitude;
            if (met != foe || now > metAt + 12) MakeUpMind(foe, away, now);
            metAt = now;
            bool charges = taking == Taking.Charge, upon = away < 3.7f + foe.Girth;
            if (charges && now >= takeFrom || now >= takeUntil || upon || Pressing(foe) || hurtBy == foe && now < hurtByAt + 1.5f || !charges && away < 8 && Opens(foe, now))
            {
                bool awaited = upon && taking == Taking.Brace; // his point is there first
                taking = Taking.Charge;
                takeFrom = 0;
                StartFight(foe);
                if (awaited) nextBlow = now + 0.1f;
                if (Fight()) return;
                EndFight();
                joined = null;
                shunned = foe;
                shunUntil = now + 6;
                shareAt = 0;
                return;
            }
            minds = foe;
            walker.Strafes = true;
            walker.Face(to);
            bool acts = now >= nextAct && now >= takeFrom;
            if (acts) nextAct = now + Random.Range(1.4f, 2.4f);
            switch (taking)
            {
                case Taking.Prepare: // some careful steps, the blade before him
                    Say("Getting ready");
                    if (away > 5.5f) Go(foe.Position - to / away * 4.5f, 1.5f, 0.3f); else walker.Stop();
                    if (acts && figure != null && Random.value < 0.5f) figure.Play(Gesture.Feint);
                    break;
                case Taking.Brace:
                    Say("Bracing for it");
                    walker.Stop();
                    if (acts && figure != null) figure.Play(Gesture.Block);
                    break;
                case Taking.Stare:
                    Say("Alert");
                    walker.Stop();
                    if (acts && figure != null) { figure.Play(Random.value < 0.5f ? Gesture.Point : Gesture.Halt); FightCry(looksUp, 0.6f); }
                    break;
                case Taking.Shrink:
                    Say("Shrinks back");
                    if (acts) { if (away < 11) { walker.Shove(-to / Mathf.Max(away, 0.1f) * 2.6f); if (figure != null) figure.Play(Gesture.Dodge); } nextAct = takeUntil; }
                    walker.Stop();
                    break;
                default:
                    Say("Drawing");
                    walker.Stop();
                    break;
            }
        }

        /// It has just struck and missed its balance, it reels, or it shows him its back while somebody else keeps it busy.
        bool Opens(Threat foe, float now)
        {
            if (now >= foe.OpenFrom && now < foe.OpenUntil) return true;
            if (Vector3.Dot(foe.transform.forward, Walker.Flat(Position - foe.Position).normalized) > -0.2f) return false;
            foreach (var g in All) if (g != this && g.opponent == foe && g.landsAt <= 0) return true;
            return false;
        }

        /// How surely he takes a chance when he sees one, for each beat it lasts.
        float Eager => (nerve == Nerve.Bold ? 0.4f : nerve == Nerve.Patient ? 0.55f : nerve == Nerve.Steady || nerve == Nerve.Protective ? 0.25f : 0.12f) * Mathf.Clamp01(Life.Share * 2);

        // ---- With the king

        /// At the wall of the carriage on his own side, and between king and enemy when one comes for him.
        void HoldClose(King king, float now)
        {
            Vector3 way = Way(bearing), look = way;
            float off = 1.3f + number % 3 * 0.35f;
            string words = "Guarding the king";
            for (int i = 0; i < caseCount; i++)
            {
                if (!Standing(cases[i].foe) || cases[i].far > 15 || Mathf.Abs(Mathf.DeltaAngle(cases[i].bearing, bearing)) > 75) continue;
                look = Walker.Flat(cases[i].foe.Position - Position);
                if (cases[i].far > 9.5f) continue;
                way = Walker.Flat(cases[i].foe.Position - king.Position).normalized;
                off = 1;
                words = "Between it and the king";
                break;
            }
            eyes = look;
            Take(AtHull(king, way, off), king, look, 0.8f, words);
            Fidget(now, Gesture.Block, closeCries, 0.16f);
        }

        /// Between the king and the danger, ready to go in or to stop what breaks through.
        void HoldSecond(King king, float now)
        {
            Vector3 way = ToDanger(king);
            eyes = DangerPlace - Position;
            Vector3 slot = duty == Duty.Halberd ? InLine(king) : AtHull(king, Quaternion.Euler(0, bearing, 0) * way, 3.2f + number % 3 * 0.5f);
            Take(slot, king, eyes, 1, duty == Duty.Halberd ? "Holding the line" : nerve == Nerve.Bold ? "Itching to go" : "Second line");
            Fidget(now, nerve == Nerve.Bold ? Gesture.Taunt : nerve == Nerve.Patient ? Gesture.Feint : Gesture.Block, ringCries, 0.2f);
        }

        /// The other sides are his: his back to the fight, only now and then a look over his shoulder.
        void HoldSide(King king, float now)
        {
            bool post = Outpost;
            Vector3 way = post ? Walker.Flat(Post - king.Position).normalized : Way(bearing), slot = post ? Post + way * 0.8f : AtHull(king, way, 3.4f + number % 4 * 0.6f), danger = Walker.Flat(DangerPlace - Position);
            if (danger.sqrMagnitude < 144) way = danger.normalized; // too near to turn his back on it
            way = Quaternion.Euler(0, Sway(0.16f, 7) * 34, 0) * way;
            eyes = way;
            if ((duty == Duty.Scout || nerve == Nerve.Wary) && walker.Velocity.sqrMagnitude < 0.3f) { lowFrom = now; lowUntil = now + 0.4f; }
            Take(slot, king, way, post ? 1.8f : 1.2f, post ? "At his post" : "Covering this side");
            Fidget(now, Random.value < 0.5f ? Gesture.LookAround : Gesture.Point, sideCries, 0.22f);
        }

        /// To his place beside the king; the last steps sideways, so that he never turns his back on what he watches.
        void Take(Vector3 slot, King king, Vector3 look, float loose, string doing)
        {
            walker.Strafes = Walker.Flat(slot - Position).sqrMagnitude < 25;
            Keep(slot, king.Heading, king.Velocity.magnitude, look, Run, loose, doing);
        }

        /// Before a comrade on the ground.
        void StandOver(float now)
        {
            if (ward == null || !Standing(quarry)) { shareAt = 0; walker.Stop(); return; }
            Vector3 lies = ward.Middle, to = Walker.Flat(quarry.Position - lies);
            Vector3 slot = lies + to.normalized * 1.5f;
            slot.y = Position.y;
            eyes = Walker.Flat(quarry.Position - Position);
            float away = Walker.Flat(slot - Position).magnitude;
            Say("Covering a comrade");
            walker.Strafes = away < 5;
            walker.Face(eyes);
            if (away > (resting ? 1.2f : 0.5f)) { if (resting || nextAct < now - 8) FightCry(coverCries, 0.8f); resting = false; Go(slot, Run, 0.3f); }
            else { resting = true; walker.Stop(); }
            Fidget(now, Gesture.Block, coverCries, 0.3f);
        }

        /// Nobody stands like a post: each does something of his own from time to time, and says what he sees.
        void Fidget(float now, Gesture own, string[] words, float says)
        {
            if (now < nextAct && nextAct < now + 12 || walker.Velocity.sqrMagnitude > 1) return;
            bool first = nextAct == 0;
            nextAct = now + Random.Range(2.2f, 5.5f) * (nerve == Nerve.Nervous ? 0.6f : 1);
            if (first && Random.value < 0.5f) return;
            glimpseUntil = now + Random.Range(0.6f, 1.2f);
            if (figure != null && !rides && landsAt <= 0 && Random.value < 0.75f) figure.Play(own);
            FightCry(words, says);
        }

        /// The one light at a fight.
        bool LightFight(King king)
        {
            Share(king);
            if (task != Task.Light || !Standing(quarry) || Life.Share < 0.3f) { minds = null; return false; }
            minds = quarry;
            Ring(quarry);
            return true;
        }

        // ---- Before anything has happened

        /// Something moves out there that nobody has really seen. One turns his head, his hand goes to the hilt, and he nudges the next one. The march goes on.
        static void Uneasy(King king)
        {
            float now = Time.time;
            if (now < nextUneasy && nextUneasy < now + 40) return;
            nextUneasy = now + Random.Range(1, 2f);
            int many = Threat.All.Count;
            if (many == 0 || king == null || Alarmed || Story.Plays) return;
            var t = Threat.All[Random.Range(0, many)];
            if (!t.Alive || !t.Hidden || !t.ScaresKing) return;
            Vector3 at = t.Position;
            bool moves = t == stirred && (at - stirredAt).sqrMagnitude > 0.4f;
            stirred = t;
            stirredAt = at;
            if ((at - king.Position).sqrMagnitude > 32 * 32 || Random.value > (moves ? 0.8f : 0.12f)) return;
            Guard one = null, next = null;
            float least = 26, less = 9;
            foreach (var g in All) { float d = (g.Position - at).magnitude * (g.duty == Duty.Hound || g.duty == Duty.Scout ? 0.7f : 1) + Random.Range(0f, 5f); if (d < least && g.opponent == null && !g.Floor && !g.crouched) { least = d; one = g; } }
            if (one == null) return;
            foreach (var g in All) { float d = (g.Position - one.Position).magnitude; if (g != one && d < less && g.opponent == null) { less = d; next = g; } }
            nextUneasy = now + Random.Range(9f, 22f);
            Vector3 way = Quaternion.Euler(0, Random.Range(-28f, 28f), 0) * Walker.Flat(at - one.Position);
            one.Peek(way, 0.05f, Random.Range(1.6f, 2.8f));
            one.waryUntil = now + Random.Range(2.5f, 5);
            if (next == null) return;
            float then = Random.Range(0.7f, 1.6f);
            next.Peek(Random.value < 0.4f ? one.Position - next.Position : way, then, Random.Range(1.2f, 2.4f));
            one.Sign(Random.value < 0.5f ? Gesture.Hush : Gesture.Nod, then * 0.7f);
            if (Random.value < 0.35f && Speech.Quiet) Speech.Say(one, Of(whispers), 0.3f);
        }
        static Threat stirred;
        static Vector3 stirredAt;
    }
}
