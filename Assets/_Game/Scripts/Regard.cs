using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The men keep an eye on their commander: they greet him, answer his look, talk with him, look where he looks. One is always at his side, waits for him when he falls behind, and brings him back. How they guard his life is in Care.cs.
    public sealed partial class Guard
    {
        const float Apart = 9, FarOut = 42; // metres from the carriage: so far he is with them; so far they go with him

        static float regardAt, apartSince, apartDelay, nextCall, nextStare, stareSince, nextStartle, praiseAt, nextLeave, lastLine, foeSince, rearLag, gap, stillSince, nextStill, sneakSince, nextPass, nextHeed, nextTalk, eyedSince, nextArms, nextAimed, nextSwing, jumpedAt, jumpsFrom, nextJump, afterAt, grieveAt;
        static bool apart, aboard, inTrouble, crouches, runs, hushed, wasAlarmed;
        static int praised, jumps, eyeStep;
        static Vector3 playerLook = Vector3.forward, stareWay = Vector3.forward;
        static Threat playersFoe, playersMark;
        static PlayerMovement movement;
        static Life playersLife;
        static Guard lastPraise, lastStare, eyed;
        static Weapon armsWere;

        float lastWith = -99, peekAt, peekFor, gestureAt, waryUntil, greetedAt, answeredAt, heededAt = -99, lowFrom, lowUntil, closeUntil, clearAt, bond; // bond: what he owes the commander
        Vector3 peekWay;
        bool peekPlayer, near;
        Gesture gesture;
        int withHand;

        static readonly Temper[] tempers =
        {
            Temper.Stern, Temper.Warm, Temper.Stern, Temper.Timid, Temper.Merry, Temper.Grim, Temper.Merry, Temper.Stern, Temper.Warm, Temper.Timid,
            Temper.Grim, Temper.Merry, Temper.Warm, Temper.Grim, Temper.Timid, Temper.Merry, Temper.Grim, Temper.Stern, Temper.Warm
        };
        /// What kind of man he is.
        public Temper Temper => tempers[number % tempers.Length];
        float Talks => Temper == Temper.Merry ? 1.5f : Temper == Temper.Warm ? 1.25f : Temper == Temper.Timid ? 1 : Temper == Temper.Stern ? 0.6f : 0.5f;

        /// The world is new.
        static void ForgetCommander()
        {
            regardAt = apartSince = nextCall = nextStare = stareSince = nextStartle = praiseAt = nextLeave = foeSince = rearLag = gap = nextSearch = 0;
            nextStill = nextPass = nextHeed = nextArms = nextAimed = nextSwing = jumpedAt = jumpsFrom = nextJump = afterAt = grieveAt = 0;
            stillSince = sneakSince = Time.time;
            nextTalk = Time.time + Random.Range(6f, 14f);
            apart = aboard = inTrouble = hushed = wasAlarmed = false;
            jumps = eyeStep = 0;
            praised = Renown.Points;
            playersFoe = playersMark = null;
            movement = null;
            playersLife = null;
            lastPraise = lastStare = eyed = null;
            armsWere = Weapon.Sword;
            known.Clear();
            ForgetCare();
        }

        static Vector3 PlayerFeet => player.position + Vector3.down;

        // ---- What he does, once for all

        static void MindCommander(King king)
        {
            float now = Time.time;
            if (now < regardAt || player == null || king == null) return;
            regardAt = now + 0.3f;
            if (movement == null) { player.TryGetComponent(out movement); Speech.Ready(); }
            if (playersLife == null) player.TryGetComponent(out playersLife);
            if (Journey.Over) return;
            KeepCatching();
            crouches = movement != null && movement.Crouching;
            runs = playerVelocity.sqrMagnitude > 3.4f * 3.4f;
            bool wasAboard = aboard;
            aboard = Cart.Instance != null && Cart.Instance.Seated;
            Vector3 look = Walker.Flat(player.forward);
            if (look.sqrMagnitude > 0.01f) playerLook = look.normalized;

            Foes(now);
            Vector3 off = Walker.Flat(PlayerFeet - king.Position);
            float far = off.magnitude, ahead = Vector3.Dot(off, king.Heading);
            gap = far < 0.5f ? 0 : far - Walker.Flat(AtHull(king, off / far, 0) - king.Position).magnitude;
            bool was = apart;
            apart = !aboard && gap > (apart ? Apart - 2.5f : Apart);
            if (apart && !was) { apartSince = now; apartDelay = Random.Range(0.8f, 2.4f); nextCall = 0; }
            bool behind = ahead < -0.55f * far;
            rearLag = Mathf.MoveTowards(rearLag, apart && behind ? Mathf.Min(4.5f, gap * 0.28f) : 0, 0.25f);

            if (was && !apart) Welcome(now, now - apartSince);
            if (aboard != wasAboard) Boards(aboard, now);
            if (aboard) KeepBeside(now); else SendAfter(king, now, behind);
            if (aboard || playerVelocity.sqrMagnitude > 0.16f) stillSince = now;
            if (!aboard && playerVelocity.sqrMagnitude < 0.16f && !Alarmed && Well(now)) Stare(king, now); else { stareSince = now; stareWay = playerLook; }
            if (runs && !Alarmed && !aboard && now >= nextStartle) Startle(now);
            Praise(now);
            Care(king, now, behind);
            if (Alarmed) { wasAlarmed = true; sneakSince = now; return; }
            if (wasAlarmed) { wasAlarmed = false; afterAt = now + Random.Range(1.4f, 3.5f); nextTalk = now + Random.Range(9f, 20f); }
            Notice(king, now);
        }

        /// Whom he fights, and whether he can manage it alone.
        static void Foes(float now)
        {
            Threat near = null;
            float closest = 5 * 5;
            int many = 0;
            foreach (var t in Threat.All)
            {
                if (!Standing(t) || !t.ScaresKing) continue;
                Vector3 off = Walker.Flat(t.Position - player.position);
                float d = off.sqrMagnitude;
                if (d < 36) many++;
                if (d < closest && (t == playersFoe || Vector3.Dot(off, playerLook) > 0)) { closest = d; near = t; }
            }
            if (near != playersFoe) { playersFoe = near; foeSince = now; }
            inTrouble = many > 2 || many > 1 && Unseen(bane) && now < baneAt + 3 || playersLife != null && playersLife.Share < 0.45f;
            var aimed = Commander.Instance != null && Arsenal.Instance != null && Arsenal.Instance.Weapon != Weapon.Sword ? Commander.Instance.Aimed : null;
            playersMark = aimed != null && (aimed.Position - player.position).sqrMagnitude < 900 ? aimed : null;
        }

        /// Free to leave the king for a while. The king always keeps enough of them.
        static Guard Choose(float reach, bool light, Guard except = null)
        {
            int home = 0, torches = 0;
            foreach (var g in All)
            {
                bool gone = g.errand >= Errand.Peer && g.errand != Errand.Beside;
                if (!gone) home++;
                if (!gone && g.duty == Duty.Torch) torches++;
            }
            if (home <= Mathf.Max(3, All.Count * 0.55f)) return null;
            Guard best = null;
            float least = float.MaxValue, now = Time.time;
            foreach (var g in All)
            {
                if (g == except || g.duty == Duty.Shield || g.duty == Duty.Banner || g.Order != Order.ProtectKing || g.opponent != null || g.patient != null || g.spied != null || now < g.upAt || g.errand != Errand.None && g.errand != Errand.Check) continue;
                if (g.duty == Duty.Torch && torches < 2) continue; // the king is not left in the dark
                float away = Walker.Flat(g.Position - player.position).magnitude;
                if (away > reach) continue;
                float worth = away * 0.35f + Random.Range(0f, 5f) + (now < g.lastWith + 90 ? 7 : 0) + (g.Life != null ? (1 - g.Life.Share) * 6 : 0)
                    - g.bond * 3 + (g.duty == Duty.Torch ? light ? -12 : 4 : g.duty == Duty.Scout ? 1 : g.duty == Duty.Outer ? 0 : g.rides ? 4 : g.Marksman ? 4 : 3);
                if (worth < least) { least = worth; best = g; }
            }
            return best;
        }

        static int Count(Errand what) { int n = 0; foreach (var g in All) if (g.errand == what) n++; return n; }

        // ---- They notice him

        /// While it is calm: greetings, answers, small talk.
        static void Notice(King king, float now)
        {
            if (!crouches || aboard) { sneakSince = now; hushed = false; } else if (now > sneakSince + 0.6f) LieLow(king, now);
            Eyes(now);
            if (!aboard) { Passing(now); Arms(now); Hops(now); }
            if (afterAt > 0 && now >= afterAt)
            {
                afterAt = 0;
                var g = Nearest(14);
                if (g != null && (playersLife == null || playersLife.Share > Wounded) && Speak(g, Cue.Unhurt, 0.5f, 0.8f)) g.Sign(Gesture.Nod, 0.6f);
            }
            if (grieveAt > 0 && now >= grieveAt) { grieveAt = 0; Speak(Nearest(20), Cue.Grief, 0.55f); }
            if (now > stillSince + 13 && now >= nextStill && !apart)
            {
                nextStill = now + Random.Range(28f, 60f);
                var g = Nearest(11, false);
                if (Speak(g, king.Velocity.sqrMagnitude < 0.1f && Random.value < 0.5f ? Cue.Waits : Cue.Still, 0.45f)) { g.closeUntil = now + 8; g.Sign(Gesture.Nod, 0.7f); }
            }
            Heed(now);
            Chatter(king, now);
        }

        /// He sneaks: those near him duck too and are quiet.
        static void LieLow(King king, float now)
        {
            bool marches = king.Velocity.sqrMagnitude > 0.4f;
            int few = marches ? 4 : 7;
            foreach (var g in All)
            {
                if (few <= 0 || g.rides || g.opponent != null || marches && (g.duty == Duty.Shield || g.duty == Duty.Banner) || (g.Position - player.position).sqrMagnitude > 90) continue;
                few--;
                if (now > g.lowUntil) { g.lowFrom = now + Random.Range(0.1f, 1.3f); if (g.pastime != Pastime.None) g.EndPastime(); }
                g.lowUntil = now + 0.9f;
            }
            if (hushed) return;
            hushed = true;
            var one = Nearest(8, false);
            if (one == null) return;
            one.Peek(player.position - one.Position, 0.3f, 2, true);
            one.Sign(Gesture.Hush, 0.6f);
            Speak(one, Cue.Sneak, 0.5f, 0.6f);
        }

        /// Whom he looks at looks back, and after a while asks what he wants.
        static void Eyes(float now)
        {
            var eye = Ambushes.Eye;
            Guard seen = null;
            if (eye != null && Mathf.Abs(eye.forward.y) < 0.5f)
            {
                float least = 1;
                foreach (var g in All)
                {
                    Vector3 off = Walker.Flat(g.Position - player.position);
                    float d = off.magnitude;
                    if (d < 0.7f || d > 14) continue;
                    float share = Vector3.Angle(playerLook, off) / Mathf.Max(3.5f, Mathf.Atan(0.45f / d) * Mathf.Rad2Deg);
                    if (share < least) { least = share; seen = g; }
                }
            }
            if (seen != eyed) { eyed = seen; eyedSince = now; eyeStep = 0; return; }
            if (seen == null || seen.opponent != null) return;
            float held = now - eyedSince;
            bool walks = seen.walker.Velocity.sqrMagnitude > 0.3f;
            if (eyeStep > 0 && held < (walks ? 2.5f : 7) && seen.watched == player) seen.glanceUntil = now + 0.8f;
            if (eyeStep == 0 && held > 0.5f)
            {
                eyeStep = 1;
                seen.Peek(player.position - seen.Position, 0, walks ? 1.3f : 2.4f, true);
                if (now < seen.answeredAt) return;
                seen.answeredAt = now + Random.Range(9f, 18f);
                if (Random.value < 0.8f) seen.Sign(Random.value < (seen.Temper == Temper.Stern ? 0.5f : 0.15f) ? Gesture.Salute : Gesture.Nod, 0.35f);
                Speak(seen, Cue.Eye, 0.35f, 0.15f);
            }
            else if (eyeStep == 1 && held > (walks ? 5 : 2.7f))
            {
                eyeStep = 2;
                if (Well(now)) Speak(seen, Cue.EyeLong, 0.5f, walks ? 0.3f : 0.75f);
            }
        }

        /// He comes past somebody.
        static void Passing(float now)
        {
            foreach (var g in All)
            {
                float d = (g.Position - player.position).sqrMagnitude;
                if (d > 36) g.near = false;
                if (g.near || d > 19) continue;
                g.near = true;
                if (now < g.greetAt || now < nextPass || g.opponent != null) continue;
                nextPass = now + Random.Range(0.4f, 1.3f);
                g.Greet(now, 0.3f * g.Talks);
            }
        }

        void Greet(float now, float talk)
        {
            greetAt = now + Random.Range(14f, 32f);
            heededAt = now;
            Peek(player.position - Position, Random.Range(0f, 0.4f), Random.Range(1.6f, 2.8f), true);
            float r = Random.value, salutes = Temper == Temper.Stern ? 0.45f : 0.14f;
            if (r < salutes + 0.5f) Sign(r < salutes ? Gesture.Salute : Gesture.Nod, Random.Range(0.4f, 0.9f));
            Speak(this, Cue.Pass, 0.35f, talk);
        }

        /// Weapons: drawn, aimed at a friend, or swung too near to one.
        static void Arms(float now)
        {
            var arms = Arsenal.Instance;
            if (arms == null) return;
            if (arms.Weapon != armsWere)
            {
                armsWere = arms.Weapon;
                if (now < nextArms) return;
                nextArms = now + Random.Range(9f, 22f);
                int few = Random.Range(1, 4);
                foreach (var g in All)
                {
                    if (few <= 0 || g.opponent != null || (g.Position - player.position).sqrMagnitude > 90 || Random.value > 0.7f) continue;
                    few--;
                    g.Peek(player.position - g.Position, Random.Range(0.1f, 0.8f), Random.Range(1.2f, 2.2f), true);
                    g.waryUntil = now + Random.Range(1.5f, 3.5f);
                }
                Speak(Nearest(9), armsWere == Weapon.Bow ? Cue.Bow : armsWere == Weapon.Gun ? Cue.Gun : Cue.Blade, 0.5f, 0.5f);
                return;
            }
            bool aims = arms.Weapon == Weapon.Bow ? arms.Drawn > 0.4f : arms.Weapon == Weapon.Gun && Controls.Held(Act.Guard);
            if (aims && eyed != null && now > eyedSince + 0.3f && now >= nextAimed && (eyed.Position - player.position).sqrMagnitude < 130)
            {
                nextAimed = now + Random.Range(6f, 11f);
                eyed.Cower(Gesture.Halt);
                Speak(eyed, Cue.Aimed, 0.7f, 0.85f);
            }
            if (arms.Weapon != Weapon.Sword || now < nextSwing || Sword.Instance == null || !Sword.Instance.Striking || playersFoe != null) return;
            foreach (var g in All)
            {
                Vector3 off = Walker.Flat(g.Position - player.position);
                if (g.opponent != null || off.sqrMagnitude > 6.5f || Vector3.Angle(playerLook, off) > 50) continue;
                nextSwing = now + Random.Range(8f, 18f);
                g.Cower(Gesture.Block);
                Speak(g, Cue.Swing, 0.6f, 0.75f);
                return;
            }
        }

        /// Out of the way of a friend's weapon.
        void Cower(Gesture how)
        {
            Vector3 off = Walker.Flat(Position - player.position), side = new Vector3(playerLook.z, 0, -playerLook.x);
            Peek(-off, 0, 2, true);
            Show(how);
            if (rides) return;
            Vector3 step = side * (Vector3.Dot(off, side) < 0 ? -1.5f : 1.5f) + (off.sqrMagnitude < 9 ? off.normalized : Vector3.zero);
            walker.GoTo(Cart.Outside(Position + step, 0.65f), Pace.Hurry, 0.1f);
            asideUntil = Time.time + 0.7f;
            resting = false;
        }

        /// He jumps about.
        static void Hops(float now)
        {
            if (jumps == 0) return;
            if (now > jumpsFrom + 6) { jumps = 0; return; }
            if (jumps < 3 || now < nextJump) return;
            jumps = 0;
            nextJump = now + Random.Range(25f, 50f);
            var one = Nearest(10);
            if (Speak(one, Cue.Jump, 0.55f) && !one.rides && Random.value < 0.4f) one.Sign(Gesture.Cheer, 0.5f);
            int few = 2;
            foreach (var g in All) if (few > 0 && g != one && g.opponent == null && (g.Position - player.position).sqrMagnitude < 80) { few--; g.Peek(player.position - g.Position, Random.Range(0.1f, 0.8f), 1.8f, true); }
        }

        /// All the time somebody has an eye on him: rather one he can see, and not always the same.
        static void Heed(float now)
        {
            if (now < nextHeed) return;
            nextHeed = now + Random.Range(1.5f, 4);
            Guard one = null;
            float least = float.MaxValue;
            foreach (var g in All)
            {
                Vector3 off = Walker.Flat(g.Position - player.position);
                float d = off.magnitude;
                if (d > 18 || g.opponent != null || g.watched == player || g.peekAt > 0) continue;
                float worth = d * 0.35f + Random.Range(0f, 4f) + (now < g.heededAt + 11 ? 7 : 0) + (Vector3.Dot(off, playerLook) > d * 0.6f ? 0 : 10) + (g.pastime == Pastime.Chat ? 3 : 0);
                if (worth < least) { least = worth; one = g; }
            }
            if (one == null) return;
            one.heededAt = now;
            one.Peek(player.position - one.Position, 0, Random.Range(1.3f, 2.7f), true);
            float r = Random.value;
            if (r < 0.42f) one.Sign(Gesture.Nod, Random.Range(0.35f, 0.7f));
            else if (r < 0.5f) one.Sign(one.Temper == Temper.Stern ? Gesture.Salute : one.duty == Duty.Torch && !one.rides ? Gesture.RaiseLight : Gesture.Beckon, 0.5f);
        }

        /// A word to him, or among two comrades so that he hears it.
        static void Chatter(King king, float now)
        {
            if (now < nextTalk) return;
            nextTalk = now + 2;
            if (crouches || apart || !Speech.Quiet || !Well(now)) return;
            Guard one = null;
            float least = float.MaxValue;
            foreach (var g in All)
            {
                float d = (g.Position - player.position).magnitude, worth = d - g.Talks * Random.Range(1f, 7f);
                if (d < 12 && g.opponent == null && worth < least) { least = worth; one = g; }
            }
            if (one == null) return;
            nextTalk = now + Random.Range(15f, 34f);
            if (Random.value < 0.45f)
            {
                Guard other = null;
                float closest = 36;
                foreach (var g in All) { float d = (g.Position - one.Position).sqrMagnitude; if (g != one && g.opponent == null && d < closest) { closest = d; other = g; } }
                if (other != null && Lines.Talk() is string[] talk && Speech.Say(one, talk[0], 0.35f))
                {
                    one.Watch(other.transform, 2.4f);
                    one.Sign(Random.value < 0.5f ? Gesture.Nod : Gesture.Beckon, 0.4f);
                    float at = 2 + talk[0].Length * 0.055f;
                    Speech.Then(other, talk[1], at);
                    if (talk.Length > 2) Speech.Then(one, talk[2], at + 2.1f + talk[1].Length * 0.055f);
                    other.Watch(one.transform, at + 1.5f);
                    return;
                }
            }
            float life = Random.value;
            if (Speak(one, aboard && life < 0.6f ? Cue.Riding : king.Progress > 0.85f && life < 0.5f ? Cue.Near : life > 0.93f ? Cue.Weary : Cue.Night, 0.35f) && Random.value < 0.4f) one.Sign(Gesture.Beckon, 0.6f);
        }

        /// He climbs onto the carriage, or down from it.
        static void Boards(bool on, float now)
        {
            nextCall = now + Random.Range(1f, 3f);
            var one = Nearest(9, false);
            if (one == null || Alarmed) return;
            one.Peek(player.position - one.Position, 0, 2.6f, true);
            one.Sign(on ? Gesture.Beckon : Gesture.Nod, 0.3f);
            Speak(one, on ? Cue.Board : Cue.Alight, 0.5f, 0.7f);
        }


        // ---- He goes his own way

        /// He says something that suits the occasion and himself, and looks at the commander while he does. urgency as in Speech.
        static bool Speak(Guard who, Cue cue, float urgency, float chance = 1)
        {
            if (who == null || Random.value > chance || urgency < 0.5f && !Speech.Quiet) return false;
            string words = Lines.Pick(cue, who.Temper);
            if (words == null || !Speech.Say(who, words, urgency)) return false;
            Lines.Used(words);
            if (who.opponent == null && who.peekAt <= 0 && (cue < Cue.Left || cue > Cue.Rear)) who.Peek(player.position - who.Position, 0, 1.8f, true);
            return true;
        }

        /// The nearest to the commander who has his hands free.
        static Guard Nearest(float reach, bool rider = true)
        {
            Guard best = null;
            float least = reach * reach;
            foreach (var g in All)
            {
                if (g.opponent != null || !rider && g.rides || g.landsAt > 0) continue;
                float d = Walker.Flat(g.Position - player.position).sqrMagnitude;
                if (d < least) { least = d; best = g; }
            }
            return best;
        }

        /// One man is always his own bodyguard, more when he goes off or when there is danger. They take turns.
        static void SendAfter(King king, float now, bool behind)
        {
            if (now < nextCall) return;
            nextCall = now + 1;
            int with = 0, between = 0, back = 0;
            Guard oldest = null;
            foreach (var g in All)
            {
                if (g.errand == Errand.With) { with++; if (oldest == null || g.errandFrom < oldest.errandFrom) oldest = g; }
                else if (g.errand == Errand.Gather || g.errand == Errand.Mend) with++;
                else if (g.errand == Errand.Between) between++;
                else if (g.errand == Errand.LookBack) back++;
            }
            bool fights = playersFoe != null || Baneful(bane), lonely = apart && now > apartSince + apartDelay, dark = lonely && !AnyLight();
            if (lonely && behind && back == 0 && now < apartSince + 9 && gap < 24) // somebody turns round and waits for him
            {
                var looker = Choose(40, false);
                if (looker != null)
                {
                    looker.Begin(Errand.LookBack, Random.Range(0.1f, 0.6f), Random.Range(7f, 13f));
                    Speak(looker, Cue.Behind, 0.6f, 0.75f);
                    nextCall = now + Random.Range(1.5f, 3.5f);
                    return;
                }
            }
            int want = fights ? inTrouble ? 3 : 2 : lonely ? gap > 13 || dark || now > apartSince + 12 ? 2 : 1 : 1;
            if (with < want)
            {
                var g = Choose(fights ? 60 : lonely ? 48 : 22, dark);
                if (g != null)
                {
                    g.GoWith(fights ? Random.Range(0.05f, 0.35f) : lonely ? Random.Range(0.3f, 1) : Random.Range(0.4f, 2.5f), Random.Range(40f, 90f));
                    if (!fights) Speak(g, g.bond > 1 && Random.value < 0.6f ? Cue.Bonded : lonely && !behind ? Cue.Ahead : Cue.Relieve, lonely ? 0.6f : 0.4f, lonely ? 0.7f : 0.45f);
                }
                nextCall = now + (fights ? 0.5f : lonely ? Random.Range(2f, 5f) : Random.Range(1.5f, 4));
            }
            else if (lonely && gap > 19 && between == 0 && !fights)
            {
                var g = Choose(60, false);
                if (g != null) g.Begin(Errand.Between, Random.Range(0.3f, 2), Random.Range(20f, 45f));
                nextCall = now + Random.Range(3f, 6);
            }
            else if (with > want && !Alarmed && oldest != null) { oldest.errandUntil = Mathf.Min(oldest.errandUntil, now + Random.Range(1f, 6)); nextCall = now + 6; }
        }

        static bool AnyLight() { foreach (var g in All) if (g.errand == Errand.With && g.duty == Duty.Torch) return true; return false; }

        void GoWith(float after, float lasts)
        {
            int left = 0, right = 0;
            foreach (var g in All) if (g != this && g.errand == Errand.With) { if (g.withHand < 0) left++; else right++; }
            withHand = left == right ? Vector3.Dot(Position - player.position, new Vector3(playerLook.z, 0, -playerLook.x)) < 0 ? -1 : 1 : left < right ? -1 : 1;
            Begin(Errand.With, after, lasts);
            Peek(player.position - Position, 0, after + 0.6f, true);
            if (apart || Random.value < 0.6f) Sign(apart && Random.value < 0.5f ? Gesture.Beckon : Random.value < 0.7f ? Gesture.Nod : Gesture.Salute, after + 0.5f);
        }

        /// He is back: all but one of those who were with him go to their places again, one after the other, and somebody is glad.
        static void Welcome(float now, float gone)
        {
            Guard stays = null;
            foreach (var g in All) if (g.errand == Errand.With && (stays == null || g.errandFrom > stays.errandFrom)) stays = g;
            foreach (var g in All) if (g != stays && (g.errand == Errand.With || g.errand == Errand.Between || g.errand == Errand.LookBack)) g.errandUntil = Mathf.Min(g.errandUntil, now + Random.Range(0.6f, 5));
            if (gone < 7 || aboard || Alarmed) return;
            int greeted = 0;
            foreach (var g in All)
            {
                if (greeted > 2 || g.opponent != null || now < g.greetedAt + 35 || (g.Position - player.position).sqrMagnitude > 196 || Random.value > 0.6f) continue;
                greeted++;
                g.greetedAt = now;
                g.greetAt = now + Random.Range(14f, 30f);
                g.Peek(player.position - g.Position, Random.Range(0.1f, 1.4f), 2.4f, true);
                float r = Random.value;
                g.Sign(r < 0.35f ? Gesture.Salute : r < 0.75f ? Gesture.Nod : gone > 25 ? Gesture.Cheer : Gesture.Beckon, Random.Range(0.4f, 1.8f));
                if (greeted == 1) Speak(g, Cue.Back, 0.6f, 0.85f);
            }
        }

        /// While he is on the carriage one man walks beside him.
        static void KeepBeside(float now)
        {
            foreach (var g in All) if (g.errand == Errand.With || g.errand == Errand.Between || g.errand == Errand.LookBack) g.errandUntil = Mathf.Min(g.errandUntil, now + Random.Range(1f, 5));
            if (now < nextCall || Alarmed) return;
            nextCall = now + 2;
            if (Count(Errand.Beside) > 0) return;
            var one = Choose(14, false);
            if (one != null) one.Begin(Errand.Beside, Random.Range(0.3f, 2), Random.Range(25f, 70f));
        }

        // ---- He stands and stares

        static void Stare(King king, float now)
        {
            if (Vector3.Angle(playerLook, stareWay) > 13) { stareWay = playerLook; stareSince = now; return; }
            if (now < stareSince + 3 || now < nextStare) return;
            nextStare = now + Random.Range(10f, 24f);
            int most = Random.Range(2, 5), looks = 0;
            Guard goes = null;
            float least = float.MaxValue;
            foreach (var g in All)
            {
                float d = (g.Position - player.position).magnitude;
                if (d > 14 || g.opponent != null || g.patient != null) continue;
                if (looks < most && Random.value < 0.7f) { looks++; g.Peek(playerLook, Random.Range(0.2f, 2.2f), Random.Range(2f, 4)); }
                if (g.rides || g.duty == Duty.Shield || g.duty == Duty.Banner || g.Order != Order.ProtectKing || g.errand != Errand.None && g.errand != Errand.With) continue;
                d += Random.Range(0f, 4f) + (g.duty == Duty.Torch ? -5 : 0) + (g == lastStare ? 9 : 0);
                if (d < least) { least = d; goes = g; }
            }
            if (goes == null || Random.value < 0.15f) return;
            lastStare = goes;
            Speak(goes, Cue.Stare, 0.5f, 0.45f);
            bool with = goes.errand == Errand.With;
            float stays = goes.errandUntil - now;
            goes.errandWay = playerLook;
            goes.errandAt = WalkOut(PlayerFeet, Quaternion.Euler(0, Random.Range(-16f, 16f), 0) * playerLook, Random.Range(4f, 7.5f), false);
            goes.Begin(Errand.Peer, Random.Range(0.6f, 1.8f), 14);
            goes.after = with ? Mathf.Max(6, stays) : 0;
        }

        float after; // so long he goes on walking with the commander when he has looked

        /// He runs: is something wrong?
        static void Startle(float now)
        {
            nextStartle = now + Random.Range(7f, 16f);
            int few = Random.Range(2, 5);
            Speak(Nearest(12), Cue.Run, 0.5f, 0.5f);
            foreach (var g in All)
            {
                if (few <= 0 || g.opponent != null || (g.Position - player.position).sqrMagnitude > 90 || Random.value > (g.Temper == Temper.Timid ? 0.9f : 0.6f)) continue;
                few--;
                g.Peek(player.position - g.Position, Random.Range(0f, 0.6f), Random.Range(1.2f, 2.4f), true);
                g.waryUntil = now + Random.Range(2f, 4);
            }
        }

        /// He has done something worth a word.
        static void Praise(float now)
        {
            if (Renown.Points == praised) return;
            praised = Renown.Points;
            if (Saved(now) || now < praiseAt) return;
            praiseAt = now + Random.Range(4f, 10f);
            int few = Random.value < 0.35f ? 2 : 1;
            float start = Random.value;
            for (int i = 0; i < All.Count && few > 0; i++)
            {
                var g = All[(i + Mathf.FloorToInt(start * All.Count)) % All.Count];
                if (g == lastPraise || (g.opponent != null && g.landsAt > 0) || (g.Position - player.position).sqrMagnitude > 324) continue;
                few--;
                lastPraise = g;
                float wait = Random.Range(0.4f, 1.5f);
                g.Peek(player.position - g.Position, wait - 0.3f, 1.8f, true);
                float r = Random.value;
                if (g.opponent == null && !g.rides) g.Sign(r < 0.45f ? Gesture.Cheer : r < 0.75f ? Gesture.Salute : Gesture.Beckon, wait);
                if (few == 0) Speak(g, Renown.Streak > 2 && Random.value < 0.6f ? Cue.Streak : Cue.Praise, 0.55f, 0.6f);
            }
        }

        // ---- What one of them does

        /// He will look there in a moment.
        void Peek(Vector3 way, float after, float lasts, bool atPlayer = false)
        {
            if (opponent != null) return;
            peekWay = way;
            peekAt = Time.time + after;
            peekFor = lasts;
            peekPlayer = atPlayer;
        }

        /// For tests: looks and signs meant for the commander that he could see.
        public static int Looks, Signs;
        void Counted(ref int what)
        {
            Vector3 off = Position - player.position;
            if (off.sqrMagnitude < 256 && Vector3.Angle(Walker.Flat(player.forward), Walker.Flat(off)) < 52) what++;
        }

        /// A sign meant for the commander.
        void Show(Gesture what) { if (figure == null) return; figure.Play(what); Counted(ref Signs); }

        void Sign(Gesture what, float after) { gesture = what; gestureAt = Time.time + after; }

        /// Every beat: looks and signs that were due.
        void React()
        {
            float now = Time.time;
            if (peekAt > 0 && now >= peekAt)
            {
                peekAt = 0;
                if (opponent == null)
                {
                    if (peekPlayer && player != null) Watch(player, peekFor); else LookTo(Dark(Walker.Flat(peekWay), 12), peekFor);
                    if (!rides && walker.Velocity.sqrMagnitude < 0.3f) TurnTo(peekPlayer && player != null ? player.position - Position : peekWay, peekFor);
                }
            }
            if (gestureAt > 0 && now >= gestureAt) { gestureAt = 0; if (figure != null && opponent == null && landsAt <= 0) { Show(gesture); } }
        }

        bool ForCommander => errand == Errand.With || errand == Errand.Gather || errand == Errand.Mend;

        /// Around whom he fights: the king, or the commander while he is with him.
        Vector3 Stead(King king, out float reach)
        {
            reach = 9;
            return ForCommander && player != null && Time.time >= errandFrom ? PlayerFeet : king.Position;
        }

        bool Attend(King king)
        {
            float now = Time.time;
            if (player == null || now > errandUntil) { bool goesOn = errand == Errand.Peer && after > 0 && apart; float more = after; EndErrand(); after = 0; if (goesOn) GoWith(0, more); return errand != Errand.None; }
            switch (errand)
            {
                case Errand.With: WalkWith(king); return true;
                case Errand.Between: StandBetween(king); return true;
                case Errand.LookBack: return LookBack(king);
                case Errand.Peer: return Peer(king);
                case Errand.Gather: StandAround(); return true;
                case Errand.Mend: BindWound(); return true;
                default: return WalkBeside(king);
            }
        }

        /// A few steps beside and behind him, with an eye on what he looks at. Not further than the king can spare him.
        void WalkWith(King king)
        {
            float now = Time.time;
            Vector3 feet = PlayerFeet, off = Walker.Flat(feet - king.Position);
            if (off.sqrMagnitude > FarOut * FarOut) // he stops at the edge and looks after him
            {
                crouched = false;
                Vector3 edge = king.Position + off.normalized * (FarOut - 3 - (withHand > 0 ? 2.5f : 0));
                float left = Walker.Flat(edge - Position).magnitude;
                Say("Looking after you");
                if (left > (resting ? 5 : 1.5f)) { resting = false; Go(edge, Mathf.Clamp(1 + left * 0.4f, 1.2f, Jog)); return; }
                if (!resting) { resting = true; walker.Stop(); }
                walker.Face(feet - Position);
                if (now < nextLeave) return;
                nextLeave = now + Random.Range(5f, 11);
                Watch(player, 2.5f);
                if (figure != null && !rides) Show(Random.value < 0.6f ? Gesture.Beckon : Gesture.Wave);
                return;
            }
            bool moves = playerVelocity.sqrMagnitude > 0.6f, torch = duty == Duty.Torch, close = now < closeUntil, tense = Alarmed;
            if (HoldsBack()) return;
            bool behind = apart && Vector3.Dot(off, king.Heading) < -6; // on the way back to the others he goes before him
            Vector3 mine = Walker.Flat(Position - feet), way = moves ? playerVelocity.normalized : playerLook;
            float far = mine.magnitude, pace = playerVelocity.magnitude;
            if (behind && !moves && !tense && gap > 12) { Lead(king, feet, far); return; }
            if (!moves)
            {
                // Beside one who stands he keeps his place, wherever that is, unless he stands before his eyes.
                if (far > 5 || Vector3.Dot(playerLook, mine) < far * 0.84f) clearAt = now;
                if (far > 1.5f && far < (apart || tense ? 3.8f : 5) && now < clearAt + 1.2f && !close && !CartBetween(Position, feet))
                {
                    crouched = crouches && !rides;
                    if (!resting) { resting = true; walker.Stop(); }
                    Say(torch ? "Lighting your way" : "With you");
                    Idle(torch, false, Quaternion.Euler(0, Sway(0.06f, 3) * 80, 0) * mine);
                    return;
                }
                if (now >= clearAt + 1.2f) resting = false;
            }
            bool loose = !apart && !tense && !close;
            Vector2 at = new Vector2(withHand * ((torch ? 1.8f : 2.4f) + (loose ? 0.6f : 0) + (rides ? 1.6f : 0) + Sway(0.07f, 0) * 0.5f), (torch ? 0.5f : behind && moves ? 1.5f : -1.4f) + Sway(0.06f, 1) * 0.9f - (rides ? 1.5f : 0));
            if (close) at = new Vector2(withHand * 1.25f, 0.85f);
            Vector3 slot = Beside(feet, at, way), looks = close ? -mine : Quaternion.Euler(0, withHand * (torch ? 8 : 38) + Sway(0.1f, 3) * 25, 0) * playerLook;
            float away = Walker.Flat(slot - Position).magnitude;
            crouched = crouches && away < 7 && !rides;
            Keep(slot, way, pace, looks, crouched ? 1.9f : runs || tense ? Pace.Run : away > 8 ? Jog : Pace.Hurry, close ? 0.6f : loose ? 2 : 1.5f, torch ? "Lighting your way" : "With you");
            if (away < 5) Idle(torch, moves, looks);
        }

        /// What he does with eyes and hands while he is with him.
        void Idle(bool torch, bool moves, Vector3 looks)
        {
            float now = Time.time;
            if (now < nextTrick) return;
            nextTrick = now + Random.Range(3.5f, 9);
            if (Random.value < 0.3f) { Watch(player, 1.6f); if (Random.value < 0.4f) Sign(Gesture.Nod, 0.4f); return; }
            LookTo(Dark(looks, 10), 2);
            if (!moves && !rides) TurnTo(looks, 3);
            if (figure == null || rides || moves) return;
            if (torch) figure.Play(Gesture.RaiseLight); else if (Random.value < 0.4f) figure.Play(crouched || Random.value < 0.6f ? Gesture.LookAround : Gesture.Kneel);
        }

        /// A place beside the commander that is not in the carriage, nor on its other side.
        Vector3 Beside(Vector3 feet, Vector2 at, Vector3 way)
        {
            float room = rides ? 1.1f : 0.65f;
            for (int turn = 0; turn < 2; turn++)
            {
                Vector3 slot = feet + Outward(at, way);
                if (!CartBetween(feet, slot) && (Cart.Outside(slot, room) - slot).sqrMagnitude < 0.2f) return slot;
                withHand = -withHand;
                at.x = -at.x;
            }
            return Cart.Outside(feet - way * 2.4f, room);
        }

        /// He has fallen behind and stands about: somebody has come for him and shows him the way.
        void Lead(King king, Vector3 feet, float far)
        {
            Vector3 way = Walker.Flat(king.Position - feet).normalized, slot = feet + way * 2.7f + new Vector3(way.z, 0, -way.x) * (withHand * 0.9f);
            crouched = false;
            Keep(slot, way, 0, PlayerFeet - Position, Pace.Run, 1, "Showing you the way");
            if (far > 5 || Time.time < nextTrick) return;
            nextTrick = Time.time + Random.Range(2.8f, 5.5f);
            Watch(player, 2.2f);
            if (errandStep == 0) { errandStep = 1; Speak(this, Cue.Fetch, 0.65f); }
            Sign(Random.value < 0.75f ? Gesture.Beckon : Gesture.Point, 0.2f);
        }

        /// Keeps the way open between king and commander.
        void StandBetween(King king)
        {
            float now = Time.time;
            if (gap < 13) errandUntil = Mathf.Min(errandUntil, now + 1.5f);
            Vector3 off = Walker.Flat(PlayerFeet - king.Position), way = off.normalized, at = king.Position + off * 0.5f;
            if (off.sqrMagnitude > 1600) at = king.Position + way * 18;
            at += new Vector3(way.z, 0, -way.x) * (number % 2 == 0 ? 2.2f : -2.2f);
            float away = Walker.Flat(at - Position).magnitude;
            Say("Keeping watch");
            if (away > (resting ? 5 : 1.2f)) { resting = false; Go(at, Mathf.Clamp(1 + away * 0.4f, 1.2f, Jog)); return; }
            if (!resting) { resting = true; walker.Stop(); }
            if (now < nextTrick) return;
            nextTrick = now + Random.Range(1.8f, 4);
            float r = Random.value;
            Vector3 there = r < 0.35f ? PlayerFeet - Position : r < 0.5f ? king.Position - Position : Quaternion.Euler(0, Random.Range(50f, 130f) * (Random.value < 0.5f ? -1 : 1), 0) * way;
            TurnTo(there, 3);
            LookTo(Dark(there, 12), 2);
        }

        /// Stops, turns round, waves to him, and waits a while.
        bool LookBack(King king)
        {
            float now = Time.time;
            if (!apart || Walker.Flat(king.Position - Position).sqrMagnitude > 20 * 20 || Walker.Flat(PlayerFeet - Position).sqrMagnitude < 16) { EndErrand(); return false; }
            Say("Waiting for you");
            walker.Stop();
            walker.Face(PlayerFeet - Position);
            if (now < nextTrick && errandStep > 0) return true;
            Watch(player, 2.2f);
            if (!rides && (errandStep == 0 || Random.value < 0.7f)) Show(duty == Duty.Torch || gap > 14 || Random.value < 0.4f ? Gesture.Wave : Gesture.Beckon);
            errandStep++;
            nextTrick = now + Random.Range(2.4f, 5);
            return true;
        }

        /// Goes a few steps to where the commander has been staring at.
        bool Peer(King king)
        {
            float now = Time.time, away = Walker.Flat(errandAt - Position).magnitude;
            Say("Looking there");
            if (errandStep == 0)
            {
                Go(errandAt, Pace.Walk * 1.1f, 0.5f);
                if (away > 0.9f && !There) return true;
                errandStep = 1;
                walker.Stop();
                TurnTo(errandWay, 5);
                LookTo(Dark(errandWay, 12), 3);
                if (figure != null) figure.Play(duty == Duty.Torch ? Gesture.RaiseLight : Gesture.LookAround);
                until = now + Random.Range(2.5f, 4.5f);
                foreach (var t in Threat.All)
                    if (t.Alive && t.Hidden && t.ScaresKing && !known.Contains(t) && (t.Position - Position).sqrMagnitude < 400 && Vector3.Angle(Walker.Flat(t.Position - Position), errandWay) < 28 && Random.value < 0.7f) { Report(t, king); break; }
                return true;
            }
            if (now < until) return true;
            if (spied == null) { Peek(player.position - Position, 0, 1.5f, true); Speak(this, Cue.Nothing, 0.5f, 0.6f); }
            errandUntil = 0;
            return true;
        }

        void StandAround()
        {
            Vector3 slot = Cart.Outside(PlayerFeet + errandWay * (rides ? 3.4f : 2.1f), 0.65f);
            Keep(slot, playerWay, playerVelocity.magnitude, errandWay, Pace.Run, 0.8f, "At your side");
        }

        /// Beside the carriage, on the commander's side of it.
        bool WalkBeside(King king)
        {
            var cart = Cart.Instance;
            if (!aboard || cart == null || Alarmed) { EndErrand(); return false; }
            Vector3 seat = cart.transform.InverseTransformPoint(player.position);
            if (withHand == 0 || errandStep == 0) { errandStep = 1; withHand = Mathf.Abs(seat.x) > 0.25f ? (int)Mathf.Sign(seat.x) : Random.value < 0.5f ? -1 : 1; if ((withHand > 0 ? roomRight : roomLeft) < CartBody.Side + 0.7f) withHand = -withHand; }
            Stay(king, new Vector2(withHand * (CartBody.Side + 0.95f), Mathf.Clamp(seat.z, CartBody.Tail - 1, CartBody.Nose) + Sway(0.06f, 1) * 0.6f), king.Velocity.magnitude, 1.4f, "Beside you");
            if (Time.time < nextTrick) return true;
            nextTrick = Time.time + Random.Range(7f, 18f);
            Watch(player, Random.Range(1.2f, 2.6f));
            if (Random.value < 0.4f) Sign(Gesture.Nod, 0.5f);
            return true;
        }
    }
}
