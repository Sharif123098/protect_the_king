using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Where those walk who go with the commander: one before him, one at his flank, one behind, and they change about. They foresee where he goes, and never stand in his view or in his line of fire for long.
    public sealed partial class Guard
    {
        enum Part { Point, Flank, Abreast, Behind, Last }

        /// Right and ahead of the commander, for one on his right hand.
        static readonly Vector2[] PartPlaces = { new Vector2(1.8f, 4.4f), new Vector2(2.4f, 2.3f), new Vector2(2, 0.5f), new Vector2(2.2f, -1.5f), new Vector2(1, -3.3f) };

        static Vector3 course = Vector3.forward; // where he is going, foreseen
        static float courseOff, turnedRound = -9;
        static float lastStep = -9; // when he last walked: a short halt changes nothing
        static bool unknown, aims; // he leaves road and light; he takes aim
        static int playersRoad = -1;

        Part part;
        float partFrom = -99, partUntil;
        Vector2 withAt; // his place beside the commander, which glides from one part to the next

        /// Foresees his way from how he walks and looks. A sidestep changes nothing, but when he has really turned round, everybody takes the place that is nearest now.
        static void Foresee(float now)
        {
            Vector3 look = Walker.Flat(player.forward);
            if (look.sqrMagnitude < 0.01f) return;
            look.Normalize();
            if (playerVelocity.sqrMagnitude < 0.6f) { courseOff = now; if (Vector3.Angle(course, look) > 40) course = Walker.Turn(course, look, 0.05f); return; }
            Vector3 to = playerVelocity.normalized * 3 + look;
            if (Vector3.Angle(course, to) < 75) { courseOff = now; course = Walker.Turn(course, to, 0.3f); return; }
            if (now < courseOff + 0.35f) return;
            course = to.normalized;
            courseOff = turnedRound = now;
            Reshuffle();
        }

        /// Three times a second, once for all: does he go where nobody knows the way, and does he take aim?
        static void Sense(King king)
        {
            var arms = Arsenal.Instance;
            aims = arms != null && (arms.Weapon == Weapon.Bow ? arms.Drawn > 0.15f : arms.Weapon == Weapon.Gun && Controls.Held(Act.Guard)) || playersMark != null;
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 3) { unknown = false; return; }
            if (playersRoad < 0 || playersRoad >= path.Count || (path[playersRoad] - player.position).sqrMagnitude > 1600) playersRoad = -1;
            playersRoad = path.Nearest(player.position, playersRoad, 14);
            float off = Walker.Flat(path[playersRoad] - player.position).magnitude;
            unknown = !aboard && (off > 7 || apart && (FogWeather.VisibleDistance < 22 || Vector3.Dot(course, king.Position - player.position) < 0 && gap > 14));
        }

        /// For tests: what he who goes with the commander is about.
        internal string Tells => errand != Errand.With ? null : name + " " + part + " wants " + withAt + " is " + FromHim(PlayerFeet) + ", commander " + playerVelocity.magnitude.ToString("0.0") + " m/s, " + Doing + (resting ? ", rests" : "") + (aims ? ", aims" : "") + (apart ? ", apart" : "");

        /// His place as seen from the commander, right and ahead of him.
        Vector2 FromHim(Vector3 feet)
        {
            Vector3 off = Walker.Flat(Position - feet);
            return new Vector2(Vector3.Dot(off, new Vector3(course.z, 0, -course.x)), Vector3.Dot(off, course));
        }

        Vector2 PlaceOf(Part what, int hand)
        {
            Vector2 at = PartPlaces[(int)what];
            if (duty == Duty.Torch) at.x *= 0.85f;
            if (rides) at += new Vector2(1.6f, what == Part.Point ? 2 : what == Part.Last ? -2 : 0);
            return new Vector2(at.x * hand, at.y);
        }

        /// Which part suits him: where nobody else is, before him into the unknown, and after a sudden turn simply the nearest.
        void ChoosePart(King king, Vector2 here, bool quick)
        {
            float best = -1, now = Time.time;
            Vector3 right = new Vector3(course.z, 0, -course.x);
            int dark = Vector3.Dot(PlayerFeet - king.Position, right) < 0 ? -1 : 1; // the side away from the carriage
            Part was = part;
            int hand = withHand;
            for (int p = 0; p < 5; p++)
                for (int s = -1; s <= 1; s += 2)
                {
                    var what = (Part)p;
                    float worth = what == Part.Point ? runs ? 0.4f : unknown ? duty == Duty.Torch ? 5 : 3.4f : 2.8f : what == Part.Flank ? s == dark ? 2.5f : 1.8f : what == Part.Abreast ? 1.6f : what == Part.Behind ? 0.6f : unknown ? 0.8f : 0.4f;
                    foreach (var g in All)
                    {
                        if (g == this || g.errand != Errand.With) continue;
                        if (g.part == what) worth *= what == Part.Point || what == Part.Last ? 0.08f : g.withHand == s ? 0.08f : 0.5f;
                        else if (g.withHand == s) worth *= 0.6f;
                        if (what > Part.Abreast && g.part > Part.Abreast) worth *= 0.4f; // not all of them behind him
                    }
                    if (!quick && what == was && s == hand) worth *= 0.3f;
                    worth *= Random.Range(0.6f, 1.4f) / (1 + (PlaceOf(what, s) - here).magnitude * (quick ? 1.2f : 0.1f));
                    if (worth > best) { best = worth; part = what; withHand = s; }
                }
            partFrom = now;
            partUntil = now + (quick ? Random.Range(4f, 9f) : Random.Range(8f, 22f));
        }

        bool Led() { foreach (var g in All) if (g != this && g.errand == Errand.With && g.part == Part.Point) return true; return false; }

        /// From one place to the other around the commander, not through him.
        static Vector2 Glide(Vector2 from, Vector2 to, float step)
        {
            Vector2 at = Vector2.MoveTowards(from, to, step);
            if (at.sqrMagnitude >= 1.6f * 1.6f || to.sqrMagnitude < 1.7f * 1.7f) return at;
            if (Mathf.Abs(at.x) < 0.3f) at.x = to.x < 0 ? -0.3f : 0.3f;
            return at.normalized * 1.6f;
        }

        /// Out of the middle of what he sees, and well out of the line when he takes aim.
        static Vector3 OutOfView(Vector3 slot, Vector3 feet, float hand)
        {
            Vector3 off = slot - feet, right = new Vector3(playerLook.z, 0, -playerLook.x);
            float along = Vector3.Dot(off, playerLook), across = Vector3.Dot(off, right), need = aims ? 1.9f + along * 0.16f : along < 7 ? 1 + along * 0.13f : 0;
            if (along < 0.6f || Mathf.Abs(across) >= need) return slot;
            return slot + right * ((Mathf.Abs(across) < 0.2f ? hand : Mathf.Sign(across)) * need - across);
        }

        /// Goes with the commander, now before him, now at his side, with an eye on what he looks at. Not further than the king can spare him.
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
            if (playerVelocity.sqrMagnitude > 0.6f) lastStep = now; else if (lastStep > now) lastStep = -9;
            bool moves = now < lastStep + 1.4f, torch = duty == Duty.Torch, close = now < closeUntil, tense = Alarmed;
            if (HoldsBack()) return;
            bool homeward = apart && Vector3.Dot(off, king.Heading) < -6;
            Vector3 mine = Walker.Flat(Position - feet);
            float far = mine.magnitude, pace = playerVelocity.magnitude;
            if (homeward && !moves && !tense && gap > 12) { Lead(king, feet, far); return; }
            string words = torch ? "Lighting your way" : tense && Aware ? "Guarding you" : part == Part.Point && moves ? "Going before you" : "With you";
            if (withHand == 0) withHand = Vector3.Dot(mine, new Vector3(playerLook.z, 0, -playerLook.x)) < 0 ? -1 : 1;
            if (!moves)
            {
                // Beside one who stands he keeps his place, wherever that is, unless he stands before his eyes.
                bool seen = Vector3.Dot(playerLook, mine) > far * (aims ? 0.8f : far > 3.4f ? 0.92f : 0.84f);
                if (far > 7 || !seen) clearAt = now;
                bool lags = !tense && part <= Part.Abreast && FromHim(feet).y < -0.8f; // he belongs before him or beside him, and goes there now
                if (!lags && far > 1.5f && far < (apart || tense ? 5.2f : 6) && now < clearAt + (aims ? 0.3f : 1.2f) && !close && !CartBetween(Position, feet))
                {
                    crouched = crouches && !rides;
                    if (!resting) { resting = true; walker.Stop(); }
                    Say(words);
                    Idle(torch, false, Quaternion.Euler(0, Sway(0.06f, 3) * 80, 0) * mine);
                    withAt = FromHim(feet);
                    return;
                }
                if (seen && far > 1.5f && far < 7 && !close) // a few steps aside, no more
                {
                    resting = false;
                    Go(OutOfView(Position, feet, withHand) + (aims ? Vector3.zero : -playerLook * 0.4f), Pace.Walk, 0.3f);
                    Say(words);
                    return;
                }
            }
            Vector2 here = FromHim(feet);
            bool fresh = partFrom < errandFrom, quick = fresh || turnedRound > partFrom;
            if (quick || now >= partUntil || part == Part.Point && runs)
            {
                ChoosePart(king, here, quick && !(fresh && unknown));
                if (homeward && moves && !quick && !Led()) part = Part.Point; // on the way back to the others he goes before him
                if (quick) withAt = Vector2.ClampMagnitude(here, 5);
            }
            Vector2 to = close ? new Vector2(withHand * 1.25f, 0.85f) : PlaceOf(part, withHand) + new Vector2(Sway(0.07f, 0) * 0.5f, Sway(0.06f, 1) * 0.9f);
            withAt = Glide(withAt, to, Beat * (runs || tense ? 2.4f : 1.5f + 0.6f * press));
            int hand = withHand;
            Vector2 aim = withAt;
            if (moves && here.y < 1.2f && aim.y > here.y + 1) // past his shoulder, not through him: out to the side first, then forward
                aim = new Vector2((Mathf.Abs(here.x) > 0.4f ? Mathf.Sign(here.x) : withHand) * Mathf.Max(2.3f, Mathf.Abs(aim.x)), Mathf.Min(aim.y, here.y + 3.5f));
            Vector3 slot = Beside(feet, aim, course);
            if (hand != withHand) withAt.x = -withAt.x;
            if (!close) slot = OutOfView(slot, feet, withHand);
            Vector3 looks = close ? -mine : Quaternion.Euler(0, withHand * (part == Part.Last ? 150 : torch ? 8 : 38) + Sway(0.1f, 3) * 25, 0) * course;
            float away = Walker.Flat(slot - Position).magnitude;
            crouched = crouches && away < 7 && !rides;
            bool loose = !apart && !tense && !close;
            bool was = brisk;
            if (moves && Vector3.Dot(slot - Position, course) > 1.2f) brisk = true; // to get before him he has to be faster than he
            Keep(slot, course, moves ? Mathf.Max(pace, 0.6f) : 0, looks, crouched ? 1.9f : runs || tense ? Pace.Run : away > 8 ? Jog : Pace.Hurry + 0.4f, close ? 0.6f : loose ? 1.8f : 1.3f, words);
            brisk = was;
            if (away < 5) Idle(torch, moves, looks);
        }

        static readonly string[] besideCries = { "Behind me, Captain!", "I have your back, Captain!", "Say the word, Captain!" };

        /// What he does with eyes and hands while he is with him. Whoever goes before him looks back over his shoulder.
        void Idle(bool torch, bool moves, Vector3 looks)
        {
            float now = Time.time;
            if (now < nextTrick) return;
            if (Aware) // he does not leave the commander, but everybody sees that he is ready
            {
                nextTrick = now + Random.Range(1.8f, 4.5f);
                if (figure != null && !rides) figure.Play(torch ? Gesture.RaiseLight : nerve == Nerve.Bold ? Gesture.Taunt : Random.value < 0.5f ? Gesture.Block : Gesture.Feint);
                FightCry(besideCries, 0.15f);
                return;
            }
            bool leads = moves && part <= Part.Flank;
            nextTrick = now + (leads ? Random.Range(2.5f, 6) : Random.Range(3.5f, 9));
            if (Random.value < (leads ? 0.5f : 0.3f)) { Watch(player, leads ? 1.1f : 1.6f); if (Random.value < 0.35f) Sign(leads && unknown ? Gesture.Beckon : Gesture.Nod, 0.4f); return; }
            LookTo(Dark(looks, 10), 2);
            if (!moves && !rides) TurnTo(looks, 3);
            if (figure == null || rides || moves) return;
            if (torch) figure.Play(Gesture.RaiseLight); else if (Random.value < 0.4f) figure.Play(crouched || Random.value < 0.6f ? Gesture.LookAround : Gesture.Kneel);
        }

        // ---- The whole troop on the order to follow

        // Metres to the right and ahead of the commander: before him and at his flanks as well as behind him, but not in his line of sight.
        static readonly Vector2[] AroundPlayer =
        {
            new Vector2(-2.7f, 1.6f), new Vector2(2.8f, 1.1f), new Vector2(-2.2f, -2.2f), new Vector2(2.3f, -2.6f), new Vector2(-2.1f, 5.4f), new Vector2(4.4f, 3.4f),
            new Vector2(-4.7f, 3), new Vector2(0.6f, -4.3f), new Vector2(4.3f, -1), new Vector2(-4.5f, -0.8f), new Vector2(2.5f, 7.8f), new Vector2(-1.6f, -6),
            new Vector2(2.7f, -5.6f), new Vector2(5.8f, 6), new Vector2(-5.8f, 6.2f), new Vector2(-3.9f, -4.4f), new Vector2(6.8f, 1), new Vector2(-6.6f, 0.9f), new Vector2(0.4f, -8.2f)
        };

        void Follow()
        {
            if (player == null) { Rest("Waiting"); return; }
            Vector3 feet = PlayerFeet;
            Vector2 at = AroundPlayer[Mathf.Min(spot, AroundPlayer.Length - 1)] * (rides ? 1.4f : 1) + Stray(1.3f) + new Vector2(Sway(0.09f, 0), Sway(0.07f, 1)) * 0.5f;
            Vector3 slot = OutOfView(feet + Outward(at, course), feet, at.x < 0 ? -1 : 1);
            if (Engage(feet, 8, true, slot)) return;
            Keep(slot, course, playerVelocity.magnitude, slot - feet, Run, 2.2f, "Following");
        }

        /// He has turned round: nobody runs a circle about him, they deal out the places anew, to everybody the nearest.
        static void Reshuffle()
        {
            if (player == null) return;
            int free = 0;
            foreach (var g in All) if (g.Order == Order.FollowMe) { g.spot = -1; free++; }
            Vector3 feet = PlayerFeet;
            for (int s = 0; s < free; s++)
            {
                Guard best = null;
                float least = float.MaxValue;
                foreach (var g in All)
                {
                    if (g.Order != Order.FollowMe || g.spot >= 0) continue;
                    float d = (g.FromHim(feet) - AroundPlayer[Mathf.Min(s, AroundPlayer.Length - 1)]).sqrMagnitude;
                    if (d < least) { least = d; best = g; }
                }
                if (best != null) best.spot = s;
            }
        }
    }
}
