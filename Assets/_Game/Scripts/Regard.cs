using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The men keep an eye on their commander: somebody goes with him when he leaves the escort, waits for him when he falls behind, looks where he looks, and stands by him when he is hurt.
    public sealed partial class Guard
    {
        const float Apart = 9, FarOut = 30; // metres from the carriage: so far he is with them; so far they go with him

        static float regardAt, apartSince, apartDelay, nextCall, nextStare, stareSince, nextStartle, nextGather, praiseAt, nextLeave, lastLine, foeSince, rearLag, gap;
        static bool apart, aboard, inTrouble, crouches, runs;
        static int praised, lastWords = -1;
        static Vector3 playerLook = Vector3.forward, stareWay = Vector3.forward;
        static Threat playersFoe, playersMark;
        static PlayerMovement movement;
        static Life playersLife;
        static Guard lastPraise, lastStare;

        float lastWith = -99, peekAt, peekFor, gestureAt, waryUntil, greetedAt;
        Vector3 peekWay;
        bool peekPlayer;
        Gesture gesture;
        int withHand;

        /// The world is new.
        static void ForgetCommander()
        {
            regardAt = apartSince = nextCall = nextStare = stareSince = nextStartle = nextGather = praiseAt = nextLeave = foeSince = rearLag = gap = nextSearch = 0;
            lastLine = -99;
            apart = aboard = inTrouble = false;
            praised = Renown.Points;
            playersFoe = playersMark = null;
            movement = null;
            playersLife = null;
            lastPraise = lastStare = null;
            known.Clear();
        }

        static Vector3 PlayerFeet => player.position + Vector3.down;

        // ---- What he does, once for all

        static void MindCommander(King king)
        {
            float now = Time.time;
            if (now < regardAt || player == null || king == null) return;
            regardAt = now + 0.3f;
            if (movement == null) player.TryGetComponent(out movement);
            if (playersLife == null) player.TryGetComponent(out playersLife);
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
            if (aboard && !wasAboard) nextCall = now + Random.Range(1f, 3f);
            if (aboard) KeepBeside(now);
            else if (apart && now > apartSince + apartDelay) SendAfter(king, now, behind);
            if (!aboard && playerVelocity.sqrMagnitude < 0.16f && !Alarmed) Stare(king, now); else { stareSince = now; stareWay = playerLook; }
            if (runs && !Alarmed && !aboard && now >= nextStartle) Startle(now);
            Praise(now);
            if (playersLife != null && playersLife.Standing && !aboard && now < playersLife.HurtAt + 1 && now >= nextGather) GatherRound(king, now);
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
            inTrouble = many > 2 || playersLife != null && playersLife.Share < 0.45f;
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
                    + (g.duty == Duty.Torch ? light ? -12 : 1 : g.duty == Duty.Scout ? 1 : g.duty == Duty.Outer ? 0 : g.rides ? 4 : g.Marksman ? 4 : 3);
                if (worth < least) { least = worth; best = g; }
            }
            return best;
        }

        static int Count(Errand what) { int n = 0; foreach (var g in All) if (g.errand == what) n++; return n; }

        // ---- He goes his own way

        static readonly string[] Calls = { "Captain, wait, I'll bring a light", "Not alone, Captain", "I'm with you", "Slowly, Captain, I'm coming" };
        static readonly string[] Waits = { "Captain! This way!", "The captain falls behind", "Come on, Captain, it is not safe back there", "I'll wait for him" };
        static readonly string[] Backs = { "Good to have you back", "We were worried, Captain", "Stay close, Captain" };
        static readonly string[] Praises = { "Well struck!", "That was a blow!", "Did you see that?", "The captain has it!", "Ha! One less" };
        static readonly string[] Nothings = { "Nothing there, Captain", "Only the wind", "Just an old stump", "I could have sworn..." };

        /// Short words, and seldom.
        static bool Speak(Guard who, string[] words, float chance, float pause = 22)
        {
            if (Time.time < lastLine + pause || Random.value > chance) return false;
            int i = Random.Range(0, words.Length);
            if (i == lastWords) i = (i + 1) % words.Length;
            lastWords = i;
            lastLine = Time.time;
            CommandScreen.Say(who.title + ": " + words[i]);
            return true;
        }

        static void SendAfter(King king, float now, bool behind)
        {
            if (now < nextCall) return;
            nextCall = now + 1;
            int with = 0, between = 0, back = 0;
            Guard oldest = null;
            foreach (var g in All)
            {
                if (g.errand == Errand.With) { with++; if (oldest == null || g.errandFrom < oldest.errandFrom) oldest = g; }
                else if (g.errand == Errand.Between) between++;
                else if (g.errand == Errand.LookBack) back++;
            }
            bool fights = playersFoe != null;
            if (behind && back == 0 && with == 0 && now < apartSince + 12) // first somebody only turns round and waits for him
            {
                var looker = Choose(40, false);
                if (looker != null)
                {
                    looker.Begin(Errand.LookBack, Random.Range(0.1f, 0.6f), Random.Range(7f, 13f));
                    Speak(looker, Waits, 0.5f);
                    nextCall = now + Random.Range(2.5f, 5.5f);
                    return;
                }
            }
            int want = fights ? inTrouble ? 3 : 2 : gap > 13 || now > apartSince + 14 ? 2 : 1;
            if (with < want)
            {
                var g = Choose(fights ? 60 : 45, with == 0 || !AnyLight());
                if (g != null) { g.GoWith(fights ? Random.Range(0.1f, 0.5f) : Random.Range(0.4f, 1.5f), Random.Range(28f, 60f)); if (with == 0 && !behind) Speak(g, Calls, 0.45f); }
                nextCall = now + (fights ? 0.5f : Random.Range(3.5f, 8));
            }
            else if (gap > 19 && between == 0 && !fights)
            {
                var g = Choose(60, false);
                if (g != null) g.Begin(Errand.Between, Random.Range(0.3f, 2), Random.Range(20f, 45f));
                nextCall = now + Random.Range(3f, 6);
            }
            else if (oldest != null && now > oldest.errandFrom + 24 && !fights && Random.value < 0.12f) // somebody else's turn
            {
                var g = Choose(45, oldest.duty == Duty.Torch);
                if (g == null) return;
                g.GoWith(0.5f, Random.Range(28f, 60f));
                oldest.errandUntil = now + Random.Range(5f, 9);
            }
        }

        static bool AnyLight() { foreach (var g in All) if (g.errand == Errand.With && g.duty == Duty.Torch) return true; return false; }

        void GoWith(float after, float lasts)
        {
            int left = 0, right = 0;
            foreach (var g in All) if (g != this && g.errand == Errand.With) { if (g.withHand < 0) left++; else right++; }
            withHand = left == right ? Vector3.Dot(Position - player.position, new Vector3(playerLook.z, 0, -playerLook.x)) < 0 ? -1 : 1 : left < right ? -1 : 1;
            Begin(Errand.With, after, lasts);
            Peek(player.position - Position, 0, after + 0.6f, true);
            if (figure != null && !rides && opponent == null && Random.value < 0.5f) figure.Play(Random.value < 0.6f ? Gesture.Beckon : Gesture.Salute);
        }

        /// He is back: those who were with him go to their places again, one after the other, and somebody is glad.
        static void Welcome(float now, float gone)
        {
            foreach (var g in All) if (g.errand == Errand.With || g.errand == Errand.Between || g.errand == Errand.LookBack) g.errandUntil = Mathf.Min(g.errandUntil, now + Random.Range(0.6f, 5));
            if (gone < 9 || aboard || Alarmed) return;
            int greeted = 0;
            foreach (var g in All)
            {
                if (greeted > 1 || g.opponent != null || g.rides || now < g.greetedAt + 60 || (g.Position - player.position).sqrMagnitude > 144 || Random.value > 0.4f) continue;
                greeted++;
                g.greetedAt = now;
                g.Peek(player.position - g.Position, Random.Range(0.2f, 1.4f), 2, true);
                g.Sign(Random.value < 0.6f ? Gesture.Salute : Gesture.Beckon, Random.Range(0.4f, 1.8f));
                if (greeted == 1) Speak(g, Backs, 0.4f);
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
            nextStare = now + Random.Range(13f, 30f);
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
            int few = Random.Range(1, 4);
            foreach (var g in All)
            {
                if (few <= 0 || g.opponent != null || (g.Position - player.position).sqrMagnitude > 90 || Random.value > 0.55f) continue;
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
            if (now < praiseAt) return;
            praiseAt = now + Random.Range(5f, 12f);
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
                Speak(g, Praises, 0.3f, 14);
            }
        }

        /// He is hurt: the nearest stand around him with their backs to him.
        static void GatherRound(King king, float now)
        {
            if (playersLife.Share > 0.6f) { nextGather = now + 4; return; }
            nextGather = now + 14;
            int few = playersLife.Share < 0.35f ? 3 : 2, ring = 0;
            float start = Random.Range(0f, 360f);
            for (; ring < few; ring++)
            {
                var g = Choose(24, false);
                if (g == null) break;
                g.Begin(Errand.Gather, Random.Range(0f, 0.7f), Random.Range(8f, 14f));
                g.errandWay = Quaternion.Euler(0, start + ring * 360f / few, 0) * Vector3.forward;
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
                    if (walker.Velocity.sqrMagnitude < 0.3f) TurnTo(peekPlayer && player != null ? player.position - Position : peekWay, peekFor);
                }
            }
            if (gestureAt > 0 && now >= gestureAt) { gestureAt = 0; if (figure != null && opponent == null && landsAt <= 0) figure.Play(gesture); }
        }

        bool ForCommander => errand == Errand.With || errand == Errand.Gather;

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
                if (figure != null && !rides) figure.Play(Random.value < 0.6f ? Gesture.Beckon : duty == Duty.Torch ? Gesture.RaiseLight : Gesture.LookAround);
                return;
            }
            bool moves = playerVelocity.sqrMagnitude > 0.6f, torch = duty == Duty.Torch;
            Vector3 way = moves ? playerVelocity.normalized : playerLook;
            bool behind = Vector3.Dot(off, king.Heading) < -6; // on the way back to the others he goes before him
            Vector2 at = new Vector2(withHand * ((torch ? 1.8f : 2.4f) + (rides ? 1.6f : 0) + Sway(0.07f, 0) * 0.5f), (torch ? 0.5f : behind && moves ? 1.5f : -1.4f) + Sway(0.06f, 1) * 0.9f - (rides ? 1.5f : 0));
            Vector3 slot = feet + Outward(at, way), looks = Quaternion.Euler(0, withHand * (torch ? 8 : 38) + Sway(0.1f, 3) * 25, 0) * playerLook;
            float away = Walker.Flat(slot - Position).magnitude, pace = playerVelocity.magnitude;
            crouched = crouches && away < 7 && !rides;
            Keep(slot, way, pace, looks, crouched ? 1.9f : runs ? Pace.Run : away > 8 ? Jog : Pace.Hurry, 1.5f, torch ? "Lighting your way" : "With you");
            if (away > 5 || now < nextTrick) return;
            nextTrick = now + Random.Range(4f, 10f);
            if (Random.value < 0.25f) { Watch(player, 1.4f); return; }
            LookTo(Dark(looks, 10), 2);
            if (figure == null || rides || moves) return;
            if (torch) figure.Play(Gesture.RaiseLight); else if (Random.value < 0.4f) figure.Play(crouched ? Gesture.LookAround : Random.value < 0.5f ? Gesture.LookAround : Gesture.Kneel);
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
            if (figure != null && !rides && (errandStep == 0 || Random.value < 0.6f)) figure.Play(duty == Duty.Torch && Random.value < 0.5f ? Gesture.RaiseLight : Gesture.Beckon);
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
            if (spied == null) { Peek(player.position - Position, 0, 1.5f, true); Speak(this, Nothings, 0.4f, 12); }
            errandUntil = 0;
            return true;
        }

        void StandAround()
        {
            Vector3 slot = PlayerFeet + errandWay * (rides ? 3.2f : 1.7f);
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
            return true;
        }
    }
}
