using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// How the men guard their commander's life: they warn him, step into the blow, stand around him when he is hurt, bind his wounds, hold him back from a lair, and thank him when he has saved one of them.
    public sealed partial class Guard
    {
        const float Wounded = 0.72f, Weak = 0.42f; // shares of his health: somebody wants to bandage him; they close a ring around him
        const float BindTime = 3.2f, BindHeals = 0.4f, Blind = 52; // seconds, share of his health, degrees from where he looks

        static Threat bane, warnedOf, coverFrom; // who struck at him last
        static float baneAt = -99, nextWarn, warnedAt, nextShelter, nextMend, nextCallOut, hurtSeen, healthWas = -1, nextHurtCry, nextGather, nextDen, bound, offeredAt, denUntil;
        static Guard mender, holder;
        static bool binding;
        static string mendAsk, bindAsk;
        static Vector3 denWay;
        static Func<float, Vector3, float> catches, ownSoften;
        static readonly List<Ambushes.Lair> heldBack = new List<Ambushes.Lair>();
        /// For tests: blows taken for him, warnings, bandages.
        public static int Caught, Warned, Bound;

        float coverUntil;
        bool byCommander; // who helps him up

        /// Neither hurt nor hit a moment ago: the time for jokes and small talk.
        static bool Well(float now) => playersLife == null || playersLife.Share > Wounded && now > playersLife.HurtAt + 6;

        static void ForgetCare()
        {
            bane = warnedOf = coverFrom = null;
            baneAt = healthWas = -99;
            nextWarn = warnedAt = nextShelter = nextMend = nextCallOut = nextHurtCry = nextGather = nextDen = bound = offeredAt = denUntil = 0;
            hurtSeen = Time.time;
            mender = holder = null;
            binding = false;
            ownSoften = null;
            heldBack.Clear();
        }

        static bool Unseen(Threat t) => t != null && player != null && Vector3.Angle(playerLook, Walker.Flat(t.Position - player.position)) > Blind;
        /// It has just struck at him, and he does not see it or cannot bear much more.
        static bool Baneful(Threat t) => t != null && t == bane && Time.time < baneAt + 4 && Standing(t) && (inTrouble || Unseen(t) || playersLife != null && playersLife.Share < Wounded);

        static void Care(King king, float now, bool behind)
        {
            if (playersLife == null || !playersLife.Standing) return;
            Warn(now);
            if (playersLife.HurtAt > hurtSeen)
            {
                hurtSeen = playersLife.HurtAt;
                if (healthWas - playersLife.Health > playersLife.Full * 0.05f && now >= nextHurtCry)
                {
                    nextHurtCry = now + Random.Range(7f, 14f);
                    Speak(ClosestTo(player.position, 16), Cue.Hit, 0.85f, 0.85f);
                }
            }
            healthWas = playersLife.Health;
            if (!aboard && now < playersLife.HurtAt + 2 && playersLife.Share < Weak && now >= nextGather) GatherRound(now);
            if (!aboard) { TendWound(now); Den(now); }
            if (apart && behind && gap > 12 && now >= nextCallOut && !Alarmed) CallOut(now);
        }

        static Guard ClosestTo(Vector3 place, float reach)
        {
            Guard best = null;
            float least = reach * reach;
            foreach (var g in All) { float d = (g.Position - place).sqrMagnitude; if (d < least) { least = d; best = g; } }
            return best;
        }

        // ---- What he does not see

        /// Somebody calls out where it comes from, and points there.
        static void Warn(float now)
        {
            if (now < nextWarn || Threat.All.Count == 0) return;
            Threat worst = null;
            float most = 0, turn = 0;
            foreach (var t in Threat.All)
            {
                if (!Standing(t) || !t.ScaresKing) continue;
                Vector3 off = Walker.Flat(t.Position - player.position);
                float d = off.magnitude - t.Girth, angle = Vector3.SignedAngle(playerLook, off, Vector3.up);
                if (d > 9 || Mathf.Abs(angle) < Blind) continue;
                float worth = 10 - d + Mathf.Abs(angle) / 60 + (t == bane && now < baneAt + 3 ? 5 : 0) - (t == warnedOf && now < warnedAt + 14 ? 9 : 0);
                if (worth > most) { most = worth; worst = t; turn = angle; }
            }
            if (worst != null) Warn(worst, turn, now);
        }

        static void Warn(Threat t, float turn, float now)
        {
            // The best placed one: near to him and with free hands.
            Guard best = null;
            float least = 26;
            foreach (var g in All)
            {
                float d = (g.Position - player.position).magnitude + (g.opponent != null ? 7 : 0) + (g == Speech.Speaker ? 3 : 0);
                if (d < least) { least = d; best = g; }
            }
            if (best == null || !Speak(best, Mathf.Abs(turn) > 128 ? Cue.Rear : turn < 0 ? Cue.Left : Cue.Right, 1)) return;
            Warned++;
            warnedOf = t;
            warnedAt = now;
            nextWarn = now + Random.Range(3.5f, 7);
            if (best.opponent != null || best.landsAt > 0 || best.shotAt > 0) return;
            best.LookTo(t.Position + Vector3.up, 1.6f);
            if (!best.rides && best.walker.Velocity.sqrMagnitude < 1) best.TurnTo(t.Position - best.Position, 1.4f);
            best.Show(Gesture.Point);
        }

        // ---- Into the blow

        /// Something strikes at him: who can still get there in time puts himself in the way.
        static void Shelter(Threat t, float landsIn)
        {
            if (player == null || playersLife == null || aboard) return;
            float now = Time.time;
            bane = t;
            baneAt = now;
            bool unseen = Unseen(t), weak = playersLife.Share < 0.5f;
            if (now < nextShelter || Random.value > (weak ? 0.95f : unseen ? 0.85f : 0.3f)) return;
            Vector3 way = Walker.Flat(t.Position - player.position), spot = Cover(way, null);
            Guard best = null;
            float least = 1.3f + landsIn * 4.5f;
            foreach (var g in All)
            {
                if (g.rides || g.Marksman || now < g.upAt || now < g.winceAt - 0.5f || g.opponent != null && g.opponent != t && g.striking || g.Life != null && g.Life.Share < 0.3f) continue;
                float d = Walker.Flat(g.Position - spot).magnitude - (g.ForCommander ? 0.6f : 0) - (g.duty == Duty.Shield ? 0.5f : 0) - g.bond * 0.3f;
                if (d < least && !CartBetween(g.Position, spot)) { least = d; best = g; }
            }
            if (best == null) { if (unseen && now >= nextWarn - 2 && Speak(ClosestTo(player.position, 14), Cue.Duck, 1)) { Warned++; nextWarn = now + Random.Range(3f, 6f); } return; }
            nextShelter = now + (weak ? Random.Range(1.5f, 3.5f) : Random.Range(3.5f, 8));
            coverFrom = t;
            best.coverUntil = now + landsIn + 0.55f;
            best.landsAt = best.shotAt = 0;
            best.blocks = t;
            best.blockAt = now + Mathf.Max(0.01f, landsIn - 0.22f);
            best.walker.Shove(Vector3.ClampMagnitude(Walker.Flat(spot - best.Position) / Mathf.Max(0.2f, landsIn), 5));
            Speak(best, Cue.Cover, 0.9f, 0.6f);
        }

        /// Where to stand before him: in the way of the blow, but beside his own blade if he faces it himself.
        static Vector3 Cover(Vector3 way, Guard who)
        {
            way = way.sqrMagnitude > 0.04f ? way.normalized : playerLook;
            Vector3 right = new Vector3(way.z, 0, -way.x);
            float aside = Vector3.Angle(playerLook, way) < Blind ? who != null && Vector3.Dot(who.Position - player.position, right) < 0 ? -0.75f : 0.75f : 0;
            return PlayerFeet + way * 0.95f + right * aside;
        }

        /// True while he stands before the commander.
        bool Covering()
        {
            if (coverUntil <= 0) return false;
            if (Time.time > coverUntil || player == null || coverFrom == null) { coverUntil = 0; return false; }
            Vector3 way = Walker.Flat(coverFrom.Position - player.position);
            walker.Strafes = true;
            walker.GoTo(Cover(way, this), Pace.Run, 0.15f);
            walker.Face(way);
            crouched = false;
            Say("Shielding you");
            return true;
        }

        /// Blows against the commander go through this first: sword and shield of his own, then the body of a friend.
        static void KeepCatching()
        {
            if (playersLife == null) return;
            if (catches == null) catches = Catch;
            if (playersLife.Softens == catches) return;
            ownSoften = playersLife.Softens;
            playersLife.Softens = catches;
        }

        static float Catch(float hurt, Vector3 from)
        {
            float left = ownSoften != null ? ownSoften(hurt, from) : hurt, now = Time.time;
            if (left < hurt * 0.5f || player == null) return left; // he has managed it himself
            foreach (var g in All)
            {
                if (now > g.coverUntil || (g.Position - PlayerFeet).sqrMagnitude > 5) continue;
                Caught++;
                g.bond = Mathf.Min(3, g.bond + 0.15f);
                Sounds.Play(Noise.ShieldBlock, g.Position + Vector3.up);
                g.Life.TakeHit(hurt * 0.7f, from);
                g.nextBlow = Mathf.Min(g.nextBlow, now + 0.55f); // and pays it back
                return 0;
            }
            return left;
        }

        /// He can bear little more: they stand around him with their backs to him, and leave him the way he looks.
        static void GatherRound(float now)
        {
            nextGather = now + 12;
            int few = playersLife.Share < 0.25f ? 4 : 3, ring = 0;
            float each = 270f / (few - 1);
            Guard one = null;
            for (; ring < few; ring++)
            {
                Vector3 way = Quaternion.Euler(0, 45 + ring * each + Random.Range(-10f, 10f), 0) * playerLook, spot = PlayerFeet + way * 2;
                Guard g = null;
                float least = 14;
                foreach (var with in All) { float d = (with.Position - spot).magnitude; if (with.errand == Errand.With && !with.rides && d < least) { least = d; g = with; } }
                if (g == null) g = Choose(24, false);
                if (g == null) break;
                g.Begin(Errand.Gather, Random.Range(0f, 0.4f), Random.Range(8f, 13f));
                g.errandWay = way;
                one = g;
            }
            Speak(one, Cue.Ring, 0.9f);
        }

        // ---- Wounds

        /// Somebody comes to him with a bandage once it is quiet around him.
        static void TendWound(float now)
        {
            if (mender != null)
            {
                if (mender.errand == Errand.Mend && mender.opponent == null && (binding || playersLife.Share < 0.97f)) return;
                if (mender.errand == Errand.Mend) mender.EndErrand();
                mender = null;
                binding = false;
                nextMend = now + 12;
            }
            if (playersLife.Share > Wounded || now < nextMend || now < playersLife.HurtAt + 1.6f || Threat.Nearest(player.position, 12, true) != null) return;
            Guard best = null;
            float least = 26;
            foreach (var g in All)
            {
                if (g.rides || g.opponent != null || g.patient != null || now < g.upAt || g.Order != Order.ProtectKing && g.Order != Order.FollowMe || g.errand != Errand.None && !g.ForCommander && g.errand != Errand.Check) continue;
                float d = (g.Position - player.position).magnitude + (g.duty == Duty.Shield || g.duty == Duty.Banner ? 12 : g.duty == Duty.Outer || g.duty == Duty.Axeman ? 3 : 0) + (g.Temper == Temper.Warm ? -3 : 0) - g.bond;
                if (d < least) { least = d; best = g; }
            }
            if (best == null) { nextMend = now + 2; return; }
            mender = best;
            binding = false;
            bound = offeredAt = 0;
            mendAsk = Controls.Tell(Act.Use, "let " + best.title + " bind your wound");
            bindAsk = best.title + " binds your wound";
            if (best.withHand == 0) best.withHand = Random.value < 0.5f ? -1 : 1;
            best.Begin(Errand.Mend, 0.1f, 45);
            Speak(best, Cue.Bleeding, 0.65f);
        }

        /// Comes up to him and stays there until he is allowed to, or is sent off.
        void BindWound()
        {
            Vector3 feet = PlayerFeet;
            bool moves = playerVelocity.sqrMagnitude > 0.5f;
            Vector3 way = moves ? playerVelocity.normalized : playerLook, slot = Beside(feet, moves ? new Vector2(withHand * 1.05f, 0.35f) : new Vector2(withHand * 0.8f, 1.2f), way);
            crouched = false;
            walker.Strafes = true;
            Keep(slot, way, moves ? playerVelocity.magnitude : 0, feet - Position, Pace.Run, 0.5f, "Tending you");
            if (glancing && watched == player) glanceUntil = Time.time + 0.5f; else if ((feet - Position).sqrMagnitude < 25) Watch(player, 1);
        }

        /// Every frame, from Rescue: the offer, and the binding itself.
        public static void Bandage()
        {
            var g = mender;
            if (g == null || g.errand != Errand.Mend || player == null || playersLife == null || !playersLife.Standing || Journey.Over) return;
            float now = Time.time, away = (g.Position - PlayerFeet).sqrMagnitude;
            if (binding)
            {
                BindArm(g, away <= 11 && g.opponent == null && !aboard && bound < 0.97f); // see GuardWork
                if (away > 11 || g.opponent != null || aboard) { binding = false; mender = null; g.EndErrand(); nextMend = now + 8; return; }
                float step = Time.deltaTime / BindTime;
                bound += step;
                playersLife.Heal(playersLife.Full * BindHeals * step);
                Prompts.Offer(bindAsk, Mathf.Clamp01(bound), 4);
                if (bound < 1) return;
                Bound++;
                binding = false;
                mender = null;
                nextMend = now + Random.Range(30f, 50f);
                Speak(g, Cue.Mended, 0.6f);
                g.EndErrand();
                g.Sign(Gesture.Nod, 0.5f);
                if (!All.Contains(g)) return;
                g.GoWith(0, Random.Range(30f, 60f)); // and has an eye on him from now on
                return;
            }
            if (away > 5.8f || g.opponent != null) return;
            if (offeredAt <= 0) offeredAt = now;
            // Whoever is nearly dead is not asked for long.
            if (Prompts.Offer(mendAsk, -1, 4) && Controls.Down(Act.Use) || playersLife.Share < 0.3f && now > offeredAt + 2.5f && playerVelocity.sqrMagnitude < 0.3f)
            {
                binding = true;
                bound = 0;
                Sounds.Play(Noise.Rustle, g.Position + Vector3.up, 0.35f);
                Speak(g, Cue.Mend, 0.6f, 0.8f);
            }
            else if (now > offeredAt + 14)
            {
                mender = null;
                nextMend = now + Random.Range(30f, 45f);
                Speak(g, Cue.Refused, 0.5f);
                g.EndErrand();
            }
        }

        // ---- Lost in the fog

        /// They call for him, and wave a light.
        static void CallOut(float now)
        {
            nextCallOut = now + Random.Range(6f, 12f);
            Guard one = null;
            float least = 60;
            foreach (var g in All)
            {
                if (g.opponent != null || g.rides) continue;
                float d = (g.Position - player.position).magnitude;
                if (d < 7) return; // he is with him already
                d -= g.errand == Errand.LookBack ? 20 : g.errand == Errand.With ? 8 : g.duty == Duty.Torch ? 12 : 0;
                if (d < least) { least = d; one = g; }
            }
            if (one == null) return;
            one.Peek(player.position - one.Position, 0, 2.6f, true);
            one.Sign(Gesture.Wave, 0.1f);
            Speak(one, gap > 17 ? Cue.Lost : Cue.Behind, 0.65f);
        }

        // ---- He walks towards a lair they know of

        static void Den(float now)
        {
            if (now < nextDen || Alarmed || Ambushes.Instance == null || playerVelocity.sqrMagnitude < 0.2f) return;
            nextDen = now + 0.5f;
            var lairs = Ambushes.Instance.Lairs;
            for (int i = 0; i < lairs.Count; i++)
            {
                var one = lairs[i];
                if (!one.Found || one.Cleared || one.Passed || one.Roused || heldBack.Contains(one)) continue;
                Vector3 to = Walker.Flat(one.Place - player.position);
                float d = to.magnitude;
                if (d > one.Wide + 11 || d < one.Wide + 2 || Vector3.Dot(playerVelocity.normalized, to / d) < 0.6f) continue;
                Guard best = null;
                float least = 81;
                foreach (var g in All) { float off = (g.Position - player.position).sqrMagnitude - (g.errand == Errand.With ? 30 : 0); if (!g.rides && g.opponent == null && g.errand == Errand.With && off < least) { least = off; best = g; } }
                if (best == null) return;
                heldBack.Add(one);
                holder = best;
                denWay = to / d;
                denUntil = now + 4;
                best.Sign(Gesture.Halt, 0.35f);
                best.resting = false;
                Speak(best, Cue.Lair, 0.8f);
                int few = 3;
                foreach (var g in All) if (few > 0 && g != best && g.opponent == null && (g.Position - player.position).sqrMagnitude < 100) { few--; g.Peek(to, Random.Range(0.3f, 1.2f), 2.5f); }
                return;
            }
        }

        /// A hand before his chest, half beside him: not one step further. He may go on all the same.
        bool HoldsBack()
        {
            if (holder != this) return false;
            if (Time.time > denUntil || opponent != null) { holder = null; crouched = false; return false; }
            Vector3 slot = PlayerFeet + denWay * 1.35f + new Vector3(denWay.z, 0, -denWay.x) * (withHand * 0.95f);
            crouched = false;
            walker.Strafes = true;
            Go(slot, Pace.Hurry + 0.6f, 0.25f);
            walker.Face(player.position - Position);
            Say("Holding you back");
            return true;
        }

        // ---- Thanks

        /// Did his last deed save one of them? Then that man thanks him, and remembers it.
        static bool Saved(float now)
        {
            foreach (var g in All)
            {
                if (g.Life == null || g.Life.Share > 0.62f || now > g.Life.HurtAt + 3.5f || now < g.thankedAt + 30 || Standing(g.opponent) || (g.Position - player.position).sqrMagnitude > 110) continue;
                if (Alarmed && Threat.Nearest(g.Position, 3, true) != null) continue;
                g.Thank(Cue.Saved, 0.5f);
                return true;
            }
            return false;
        }

        float thankedAt = -99;

        void Thank(Cue how, float after)
        {
            thankedAt = Time.time;
            bond = Mathf.Min(3, bond + 1.2f);
            Peek(player != null ? player.position - Position : transform.forward, after, 3, true);
            Sign(Gesture.Salute, after + 0.5f);
            string words = Lines.Pick(how, Temper);
            if (words == null) return;
            Lines.Used(words);
            Speech.Then(this, words, after + 0.4f, 0.65f);
        }

        // ---- The end

        /// Commander or king has fallen. Journey is over then, but for a moment one still sees and hears them.
        static void Mourn(Life who)
        {
            bool his = who.Who == Who.Commander;
            Speech.Say(ClosestTo(who.Position, 40), Lines.Pick(his ? Cue.Fell : Cue.KingFell, Temper.Warm), 1);
            int few = 4;
            foreach (var g in All)
            {
                if (few <= 0 || g.rides || (g.Position - who.Position).sqrMagnitude > 200) continue;
                few--;
                g.EndFight();
                g.Watch(who.transform, 6);
                g.TurnTo(who.Position - g.Position, 6);
                if (g.figure != null) g.figure.Play(few % 2 == 0 ? Gesture.Kneel : Gesture.Hit);
            }
        }
    }
}
