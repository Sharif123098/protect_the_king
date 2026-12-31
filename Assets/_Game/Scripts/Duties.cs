using System;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What each guard does around the king when nobody told him anything else, and what he looks at.
    public sealed partial class Guard
    {
        enum Phase { None, Going, Looking }

        /// Someone has seen a danger that was not known before. The argument is who saw it.
        public static event Action<Guard> Alarm;
        /// The escort knows of a danger nearby.
        public static bool Alarmed => Time.time < alarmUntil;
        /// What happens so far away is not his affair.
        const float Earshot = 40;
        public static Vector3 DangerPlace { get; private set; }
        /// Who saw the danger first.
        public static Guard Spotter { get; private set; }

        static float alarmUntil, alarmBegan, lastGlance, roomAt, roomLeft = 2, roomRight = 2;
        static Threat danger;

        Phase phase;
        Threat sees;
        Vector3 goal, via, facing;
        float pace, until, begunAt, giveUpAt, nextStep, nextTrick, noticeAt, stirsAt, pauseFor;
        int postIndex, step, hand = 1; // hand: which side of the path, 1 is right
        bool bending, crouched, warned, pointed;

        Transform watched;
        bool glancing;
        float nextGlance, glanceUntil, turnedUntil, greetAt;

        void BeginDuty()
        {
            phase = Phase.None;
            if (figure != null && figure.Labour != Labour.None) LetGo(); // no hands on the wheel in a fight
            sector = -1;
            crouched = false;
            nextTrick = Time.time + Random.Range(3f, 14f);
        }

        void DoDuty(King king)
        {
            MeasureRoom(king);
            if (Busy(king)) return;
            if (Return(king)) return;
            bool aware = Aware;
            if (duty == Duty.Torch) MindFlame(Time.time);
            if (!Alarmed)
            {
                if (Heeds(king)) return;
                bool lingers = Time.time < afterUntil && !rides && !Marksman && !Stands && duty != Duty.Shield && duty != Duty.Banner && king.Velocity.sqrMagnitude < 6 && Walker.Flat(king.Position - Position).sqrMagnitude < 324;
                if (lingers) { WatchOut(king, 3, 10); return; }
                if (sector >= 0) BeginDuty();
                if (Cart.Instance != null && Cart.Instance.Stuck && Pushes) { if (pastime != Pastime.None) EndPastime(); Push(king); return; }
                if (AtJob()) return; // see GuardWork
                if (!habit && Amuse(king)) return;
                if (Habit(king) || Station(king)) return;
            }
            else habit = false;
            if (aware && !rides && king.Velocity.sqrMagnitude < 0.3f && (Time.time < settleUntil || !Marksman && duty != Duty.Shield && duty != Duty.Banner && CartBetween(Position, Post) && Walker.Flat(Post - Position).sqrMagnitude < 196)) { KeepHere(); return; }
            if (aware && (Stands || duty == Duty.Outer)) { HoldPost(king, duty == Duty.Torch ? "Lighting" : "At his post"); return; }
            if (!aware && duty != Duty.Scout && Ranges && (king.State != KingState.Afraid || duty == Duty.Outer || rides)) { Roam(king); return; }
            switch (duty)
            {
                case Duty.Shield: Shield(king); break;
                case Duty.Banner: CarryBanner(king); break;
                case Duty.Torch: LightWay(king); break;
                case Duty.Outer: Stay(king, Placed(king, 1.8f), king.Velocity.magnitude, 1.7f, "On watch"); break;
                case Duty.Scout: GoAhead(king); break;
                case Duty.Archer:
                case Duty.Crossbow:
                case Duty.Alchemist:
                case Duty.Gunner: if (aware) Ready(king); else MarchArmed(king); break;
                case Duty.Axeman: if (aware) WatchOut(king, 2, 6); else MarchHeavy(king); break;
                case Duty.Halberd: if (aware) Keep(InLine(king), king.Heading, king.Velocity.magnitude, DangerPlace - Position, Run, 0.7f, "Holding the line"); else MarchHeavy(king); break;
                case Duty.Monk:
                case Duty.Drummer: if (aware) Keep(Sheltered(king, 1.3f), king.Heading, king.Velocity.magnitude, DangerPlace - Position, Run, 1.2f, duty == Duty.Monk ? "Praying" : "Drumming"); else MarchArmed(king); break;
                case Duty.Hound: if (aware) WatchOut(king, 3, 8); else MarchArmed(king); break;
                case Duty.Rider: if (!rides) Roam(king); else if (aware) WatchOut(king, 5, 11); else Patrol(king); break;
            }
        }

        // ---- Danger

        void LookForDanger()
        {
            float now = Time.time, sight = duty == Duty.Hound ? 24 : duty == Duty.Scout || Order == Order.Scout ? 21 : 18;
            sees = Threat.Nearest(Position, sees != null ? sight + 3 : sight, true);
            if (sees != null)
            {
                bool news = !Alarmed;
                if (news || !Standing(danger) || King.Instance != null && Walker.Flat(sees.Position - King.Instance.Position).magnitude < Walker.Flat(danger.Position - King.Instance.Position).magnitude - 12) danger = sees; // what is nearer to the king counts more
                alarmUntil = now + 4;
                if (news)
                {
                    alarmBegan = now;
                    DangerPlace = danger.Position;
                    Spotter = this;
                    Alarm?.Invoke(this);
                }
                if (!pointed && opponent == null && (news || duty == Duty.Scout))
                {
                    pointed = true;
                    if (figure != null) figure.Play(Gesture.Point);
                }
            }
            if (!Alarmed) { if (warned) Relax(King.Instance); warned = pointed = false; return; }
            if (Standing(danger)) DangerPlace = danger.Position;
            else alarmUntil = Mathf.Min(alarmUntil, now + 1);
            if (warned) return;
            warned = true;
            bool first = Spotter == this || (sees != null && (sees.Position - Position).sqrMagnitude < 64);
            noticeAt = now + (first ? Random.Range(0, 0.4f) : Random.Range(0.15f, duty == Duty.Scout || duty == Duty.Hound ? 0.6f : 1.1f)); // some are slow to grasp it, but not those whose ears are their trade
            stirsAt = Mathf.Lerp(now, noticeAt, Random.Range(0.1f, 0.5f)); // his head is round before he knows what he will do
            nextTrick = noticeAt + Random.Range(0.2f, 1.5f);
            Steel();
        }

        static Vector3 ToDanger(King king)
        {
            Vector3 way = Alarmed ? Walker.Flat(DangerPlace - king.Position) : king.Heading;
            return way.sqrMagnitude > 0.5f ? way.normalized : king.Heading;
        }

        /// Weapons up, eyes into the dark, each from another place.
        void Ready(King king) => Keep(Vantage(king), king.Heading, king.Velocity.magnitude, DangerPlace - Position, Run, 1, "Taking aim");

        // ---- Close to the king

        void Shield(King king)
        {
            float speed = king.Velocity.magnitude;
            if (Aware || king.State == KingState.Afraid)
            {
                Vector3 way = ToDanger(king);
                if (king.Rides) // one where the danger is, another at the doors in the back, the others between them
                {
                    if (place > 1) way = Quaternion.Euler(0, place == 2 ? -70 : 120, 0) * way;
                    else if (place == 1) way = Vector3.Dot(way, king.Heading) > -0.4f ? -king.Heading : Quaternion.Euler(0, 65, 0) * way;
                    Keep(AtHull(king, way, 0.85f), king.Heading, speed, way, Run, 0.7f, "Shielding");
                }
                else Keep(king.Position + Outward(new Vector2(mates < 2 ? 0.5f : (place - (mates - 1) * 0.5f) * 1.4f, 1.8f), way), king.Heading, speed, way, Run, 0.7f, "Shielding");
                return;
            }
            Stay(king, Placed(king, 1), speed, 1.5f, "Guarding");
        }

        void CarryBanner(King king)
        {
            float speed = king.Velocity.magnitude;
            if (Aware || king.State == KingState.Afraid)
            {
                Vector3 way = ToDanger(king), behind = Sheltered(king, 1);
                Keep(behind, king.Heading, speed, way, Run, 0.8f, "Holding the colours");
                Rally(Time.time);
                return;
            }
            Stay(king, Placed(king, 1.1f), speed, 1.8f, "Guarding");
        }

        /// Walks at his place, right and ahead of the king, as the road and the formation allow.
        void Stay(King king, Vector2 at, float speed, float loose, string doing)
        {
            if (speed < 0.5f) // shifts about a little while they wait
            {
                at += new Vector2(Sway(0.09f, 4) * 0.9f, Sway(0.1f, 5) * 1.4f);
                loose = 0.8f;
            }
            if (at.y < -CartRear(king)) at.y -= rearLag;
            at = Spaced(Fitted(Formed(at, king), king));
            Vector3 slot = OnRoad(king, at.x, at.y, out Vector3 way);
            float late = Vector3.Dot(slot - Position, way);
            slip = speed > 0.8f && Mathf.Abs(late) < 3.5f ? Mathf.Clamp(slip + late * 0.012f, -0.8f, 2.2f) : Mathf.MoveTowards(slip, 0, 0.04f);
            slot += way * slip;
            Keep(slot, way, speed, Outward(at, way), Pace.Hurry, loose, doing);
        }

        /// A place before or behind the king along the bends of the road, and beside its middle.
        static Vector3 OnRoad(King king, float right, float ahead, out Vector3 way)
        {
            var path = RoyalPath.Instance;
            way = king.Heading;
            if (path == null || path.Count < 3 || Mathf.Abs(ahead) < 4) return king.Beside(right, ahead);
            int i = king.PathIndex;
            float at = i + Mathf.Clamp(Vector3.Dot(king.Position - path[i], path.Direction(i)) * 0.5f, -1, 1) + ahead * 0.5f;
            int k = Mathf.FloorToInt(at);
            way = path.Direction(k);
            return Vector3.Lerp(path[k], path[k + 1], at - k) + new Vector3(way.z, 0, -way.x) * right;
        }

        /// Drifts from one side of the path to the other, and now and then holds his light into the dark beside it.
        void LightWay(King king)
        {
            float now = Time.time, speed = king.Velocity.magnitude;
            if (Aware)
            {
                phase = Phase.None;
                Vector3 way = Quaternion.Euler(0, (place == 0 ? -30 : place == 1 ? 125 : place == 2 ? 55 : -110) + Sway(0.05f, 2) * 20, 0) * ToDanger(king); // one lights the enemy, the others the flanks
                Keep(AtHull(king, way, place == 0 ? 3.2f : 2.4f), king.Heading, speed, way, Run, 1, "Lighting");
                if (now >= nextTrick && walker.Velocity.sqrMagnitude < 1) { nextTrick = now + Random.Range(3.5f, 7); if (figure != null) figure.Play(Gesture.RaiseLight); }
                return;
            }
            if (LightRoad(king)) return;
            Vector2 home = HomeNow(king);
            if (phase == Phase.Looking)
            {
                if (now < until && (speed < 0.5f || Along(king) > home.y - 4.5f)) return;
                phase = Phase.None;
                nextTrick = now + Random.Range(8f, 18f);
            }

            Vector2 at;
            if (phase == Phase.Going)
            {
                at = new Vector2(hand * Mathf.Min(Mathf.Abs(home.x) + 2, RoomAt(king, home.y, hand) - 0.2f), home.y + (home.y > 0 ? 1.5f : 0));
                if (now >= until || Walker.Flat(king.Beside(at.x, at.y) - Position).sqrMagnitude < 1.4f)
                {
                    phase = Phase.Looking;
                    until = now + (speed > 0.5f ? Random.Range(1.6f, 2.8f) : Random.Range(3f, 6f));
                    walker.Stop();
                    Vector3 way = king.Heading, dark = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * new Vector3(way.z, 0, -way.x) * hand;
                    TurnTo(dark, until - now);
                    LookTo(Dark(dark, 8), until - now);
                    if (figure != null) figure.Play(Gesture.RaiseLight);
                    return;
                }
            }
            else
            {
                at = Placed(king, 1.4f);
                if (now >= nextTrick)
                {
                    hand = Mathf.Abs(home.x) > 1.6f ? home.x < 0 ? -1 : 1 : Random.value < 0.5f ? -1 : 1;
                    if (RoomAt(king, home.y, hand) > 2.3f) { phase = Phase.Going; until = now + 5; }
                    else nextTrick = now + 2;
                }
            }
            Stay(king, at, speed, 1.3f, "Lighting the way");
        }

        // ---- Scattered in the forest

        /// From place to place around his home, some legs quicker and some slower. He only stops where he is ahead of it, and lets the others come up meanwhile.
        void Roam(King king)
        {
            if (Aware) { WatchOut(king, 4, 11); return; }
            Vector2 home = HomeNow(king);
            float now = Time.time, gone = Walker.Flat(king.Position - Position).magnitude, late = home.y - Along(king);
            bool walking = king.State == KingState.Walking;
            Say(late > (Doing == "Catching up" ? 5 : 9) || gone > home.magnitude + 20 ? "Catching up" : duty == Duty.Torch ? "Lighting the forest" : "On watch");
            if (phase == Phase.Looking)
            {
                bool left = walking && late > pauseFor + 2.5f || gone > home.magnitude + 12;
                if (now < until && !left) { LookFurther(king); return; }
                phase = Phase.None;
            }
            if (phase == Phase.Going)
            {
                float away = Walker.Flat(goal - Position).magnitude;
                if (away < (pauseFor > 0 ? 0.8f : 1.8f) || (!bending && There && now > begunAt + 0.5f))
                {
                    if (pauseFor > 0 && (late < 3 || !walking)) { Pause(king, walking); return; }
                    phase = Phase.None; // without a stop on to the next
                }
                if (walking && late > 5) pace = Mathf.Max(pace, late > 10 ? Jog : Pace.Hurry);
                if (now > giveUpAt || (late > 9 && now > begunAt + 1.5f)) phase = Phase.None;
            }
            if (phase == Phase.None) ChooseSpot(king, home, walking, late);
            crouched = false;
            WalkOn();
        }

        /// A new place in his own part of the forest, where he can walk without a long way round.
        void ChooseSpot(King king, Vector2 home, bool walking, float late)
        {
            var path = RoyalPath.Instance;
            pauseFor = 0;
            if (path == null || path.Count < 2) { goal = king.Beside(home.x, home.y); pace = Pace.Walk; return; }
            float speed = walking ? Mathf.Max(1.2f, king.Velocity.magnitude) : 0, reach = (rides ? 5 : duty == Duty.Outer ? 3.6f : 2) * roves * Mathf.Lerp(0.4f, 1.15f, free), most = float.MinValue, time = 4;
            float front = CartFront(king) + 1, rear = -CartRear(king) - 1, side = CartSide(king) + 1.1f;
            pauseFor = !walking ? Random.Range(4f, 10f) : late < 4 && Random.value < 0.4f * curious ? Random.Range(1.5f, 4.2f) : 0;
            Vector3 best = goal;
            for (int attempt = 0; attempt < 2; attempt++) // the one with more room of two
            {
                Vector2 want = home + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(duty == Duty.Torch ? -0.1f : -1f, 1)) * reach; // a light is of no use behind
                want.y += speed * pauseFor * 0.5f; // so far ahead that he is as much before as behind when he has stopped
                hand = home.x < 0 ? -1 : 1;
                float aside = Mathf.Max(0.6f, want.x * hand), gains = want.y - home.y + late, legs = walking ? Mathf.Clamp(Mathf.Abs(gains) / (gains > 0 ? press : dawdle * 1.4f), 3, 7.5f) : Random.Range(3f, 8);
                if (want.y < front && want.y > rear) aside = Mathf.Max(aside, side);
                Vector3 at = OffPath(path, king.PathIndex + Mathf.RoundToInt((want.y + speed * legs) / 2), aside, out float room);
                if (room < Mathf.Min(aside, 3.5f) - 0.4f) // no room beside the path: some way before or behind the others instead
                {
                    if (want.y < front && want.y > rear) want.y = home.y > 0 ? front + Random.Range(0.5f, 4) : rear - Random.Range(0.5f, 4);
                    at = OffPath(path, king.PathIndex + Mathf.RoundToInt((want.y + speed * legs) / 2), Random.Range(0.3f, 1.8f), out room);
                }
                float space = 7;
                foreach (var g in All)
                    if (g != this && g.Ranges) space = Mathf.Min(space, Walker.Flat((g.phase == Phase.Going ? g.goal : g.Position + king.Heading * (speed * legs)) - at).magnitude);
                float worth = space + Mathf.Min(room, 7);
                if (worth > most) { most = worth; best = at; time = legs; }
            }
            goal = best;
            float away = Walker.Flat(goal - Position).magnitude;
            pace = Mathf.Clamp(away * 1.06f / time, 0.9f, late > 6 ? Jog : rides ? 4 : 2.9f) / Mathf.Clamp(ground * stride, 0.6f, 1.2f);
            begunAt = Time.time;
            giveUpAt = begunAt + away / pace * 1.6f + 2.5f;
            phase = Phase.Going;
            Bend(away);
        }

        /// Not straight to the goal but in a loose bow.
        void Bend(float away)
        {
            bending = false;
            if (away < 7) return;
            Vector3 way = Quaternion.Euler(0, Random.Range(12f, 32f) * (Random.value < 0.5f ? -1 : 1), 0) * Walker.Flat(goal - Position).normalized;
            via = WalkOut(Position, way, away * Random.Range(0.35f, 0.6f), false);
            bending = Walker.Flat(via - Position).magnitude > away * 0.3f;
        }

        void WalkOn()
        {
            if (bending && Walker.Flat(via - Position).sqrMagnitude < 6) bending = false;
            Go(bending ? via : goal, pace * (1 + 0.15f * Sway(0.4f, 3)));
        }

        /// The place beside a point of the path, on the side of his hand. room: how far from the path it really is.
        Vector3 OffPath(RoyalPath path, int index, float aside, out float room)
        {
            index = Mathf.Clamp(index, 0, path.Count - 1);
            Vector3 way = path.Direction(index), right = new Vector3(way.z, 0, -way.x) * hand, from = path[index], at = WalkOut(from, right, aside);
            if (Mathf.Abs(at.y - from.y) > 5) at = WalkOut(from, right, 3.2f, false);
            room = Walker.Flat(at - from).magnitude;
            return at;
        }

        void Pause(King king, bool walking)
        {
            phase = Phase.Looking;
            until = Time.time + (walking ? pauseFor : Random.Range(4f, 10f));
            nextStep = Time.time + Random.Range(1.1f, 2.4f);
            walker.Stop();
            facing = Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * Walker.Flat(Position - king.Position);
            if (!rides && Random.value < 0.35f && NavMesh.FindClosestEdge(Position, out var bush, NavMesh.AllAreas) && bush.distance < 3) { facing = -Walker.Flat(bush.normal); crouched = Random.value < 0.5f; } // what is behind this one?
            TurnTo(facing, until - Time.time);
            LookTo(Dark(facing, 8), 1.5f);
            if (figure != null && Random.value < 0.45f) figure.Play(duty == Duty.Torch ? Gesture.RaiseLight : Gesture.LookAround);
        }

        void LookFurther(King king)
        {
            float now = Time.time;
            if (now < nextStep) return;
            nextStep = now + Random.Range(1.1f, 2.6f);
            float chance = Random.value;
            if (chance < 0.2f) { Watch(king.transform, 1.3f); return; }
            if (chance > 0.92f && king.State != KingState.Walking && figure != null && !rides) { figure.Play(Gesture.Kneel); return; }
            facing = Quaternion.Euler(0, Random.Range(35f, 110f) * (Random.value < 0.5f ? -1 : 1), 0) * facing;
            TurnTo(facing, until - now);
            LookTo(Dark(facing, 7), 1.4f);
        }

        // ---- Ahead of the king

        /// The scouts work about their homes, mostly far ahead, and pass each other in turn: one checks a place while the other goes on to the next.
        void GoAhead(King king)
        {
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 2) { Rest("Waiting"); return; }
            float now = Time.time, gone = Walker.Flat(king.Position - Position).magnitude;
            if (sees != null && now >= noticeAt && now < noticeAt + 2 && gone > 7) // a moment to look, then back to the king
            {
                phase = Phase.None;
                crouched = true;
                walker.Stop();
                walker.Face(sees.Position - Position);
                Say("Sees danger");
                return;
            }
            if (Aware) { WatchOut(king, 7, 14); return; }

            Say("Scouting");
            bool walking = king.State == KingState.Walking, end = postIndex >= path.Count - 6;
            Vector2 home = HomeNow(king);
            int far = Mathf.RoundToInt(home.y / 2), lead = postIndex - king.PathIndex; // in points of the path
            if (phase == Phase.Looking)
            {
                if (walking && lead < far - 3 && !end) phase = Phase.None;
                else if (now < nextStep) return;
                else if (step < 4 || end || !MayGoOn(lead, far, walking)) { CheckPlace(king, path, gone, walking); return; }
                else phase = Phase.None;
            }
            else if (phase == Phase.Going)
            {
                if ((!bending && There && now > begunAt + 0.5f) || now > giveUpAt || Walker.Flat(goal - Position).sqrMagnitude < 0.8f)
                {
                    phase = Phase.Looking;
                    step = 0;
                    walker.Stop();
                    CheckPlace(king, path, gone, walking);
                    return;
                }
                if (walking && !end && lead < far - 5) phase = Phase.None;
            }
            if (phase == Phase.None) ChoosePost(king, path, home, far, walking);
            crouched = false;
            WalkOn();
        }

        bool MayGoOn(int lead, int far, bool walking)
        {
            if (!walking) return Time.time >= until;
            if (lead < far) return true;
            foreach (var g in All) if (Mate(g) && g.phase == Phase.Looking && g.postIndex >= postIndex && lead < far + 3) return true; // he is the last one: on past the others
            return false;
        }

        bool Mate(Guard g) => g != this && g.duty == Duty.Scout && !g.rides && g.OnDuty && g.opponent == null && g.phase != Phase.None;

        void ChoosePost(King king, RoyalPath path, Vector2 home, int far, bool walking)
        {
            hand = Mathf.Abs(home.x) > 3 || Random.value < 0.7f ? home.x < 0 ? -1 : 1 : home.x < 0 ? 1 : -1;
            int index = king.PathIndex + far + (walking ? Random.Range(2, 5) : Random.Range(-1, 3));
            foreach (var g in All) if (Mate(g) && Mathf.Abs(g.postIndex - index) < 2) { index += 3; hand = -g.hand; }
            postIndex = Mathf.Clamp(index, 0, path.Count - 4);
            float aside = Mathf.Max(0.8f, Mathf.Abs(home.x) + Random.Range(-1.2f, Random.value < 0.3f ? 3.5f : 1.2f)), ahead = (postIndex - king.PathIndex) * 2;
            if (ahead < CartFront(king) + 1 && ahead > -CartRear(king) - 1) aside = Mathf.Max(aside, CartSide(king) + 1.1f);
            goal = OffPath(path, postIndex, aside, out _);

            float away = Walker.Flat(goal - Position).magnitude;
            pace = Mathf.Max(walking ? Random.Range(2.3f, 3.3f) : Random.Range(1.5f, 2.3f), Mathf.Min(Run, king.Velocity.magnitude * 1.3f));
            begunAt = Time.time;
            giveUpAt = begunAt + away / pace * 1.6f + 2;
            phase = Phase.Going;
            Bend(away);
        }

        /// One step after the other: low and still, to the left, to the right, a sign to the others, then on watch.
        void CheckPlace(King king, RoyalPath path, float gone, bool walking)
        {
            float now = Time.time, slow = walking ? 1 : 1.5f;
            Vector3 way = path.Direction(postIndex);
            switch (step)
            {
                case 0:
                    crouched = true;
                    TurnTo(way, 1.2f);
                    if (figure != null) figure.Play(Random.value < 0.35f ? Gesture.Kneel : Gesture.LookAround);
                    nextStep = now + Random.Range(1.2f, 1.9f) * slow;
                    break;
                case 1:
                case 2:
                    Vector3 side = Quaternion.Euler(0, Random.Range(45f, 110f) * (step == 1 ? hand : -hand), 0) * way;
                    TurnTo(side, 2.5f);
                    LookTo(Dark(side, 9), 1.2f * slow);
                    nextStep = now + Random.Range(0.8f, 1.3f) * slow;
                    break;
                case 3:
                    crouched = false;
                    TurnTo(king.Position - Position, 1.6f);
                    if (gone < 38 && Random.value < 0.7f)
                    {
                        Watch(king.transform, 1.3f);
                        if (figure != null) figure.Play(Gesture.Beckon);
                    }
                    until = now + Random.Range(4f, 10f);
                    nextStep = now + Random.Range(0.9f, 1.4f);
                    break;
                default:
                    Vector3 there = Quaternion.Euler(0, Random.Range(-100f, 100f), 0) * way;
                    TurnTo(there, 3);
                    LookTo(Dark(there, 10), 1.6f);
                    nextStep = now + Random.Range(1.2f, 2.6f) * slow;
                    break;
            }
            step = Mathf.Min(step + 1, 4);
        }

        // ---- Where he looks

        /// Now and then something catches his eye. Never two of them in the same moment.
        void Glance(King king)
        {
            float now = Time.time;
            if (figure == null) return;
            if (Alarmed && Stirred)
            {
                figure.LookAt((opponent != null ? opponent.Position : (task == Task.Watch || task == Task.Close) && now > glimpseUntil ? Position + eyes.normalized * 9 : DangerPlace) + Vector3.up * 1.4f);
                watched = null;
                glancing = true;
                glanceUntil = now + 0.5f;
                return;
            }
            if (glancing)
            {
                if (now < glanceUntil) { if (watched != null) figure.LookAt(watched.position + Vector3.up * (watched == player ? 0.7f : 1.5f)); return; }
                glancing = false;
                watched = null;
                figure.LookAhead();
                nextGlance = now + Random.Range(4f, 13f);
                return;
            }
            if (now < lastGlance + 0.35f) return;
            if (now < nextGlance) return;
            float friend = player != null ? Walker.Flat(player.position - Position).sqrMagnitude : float.MaxValue;

            float chance = Random.value;
            Threat dummy = null;
            if (chance < 0.2f && friend < 100) Watch(player, Random.Range(1f, 2f));
            else if (chance < 0.4f && king != null) Watch(king.transform, Random.Range(0.9f, 1.8f));
            else if (chance < 0.6f && (dummy = Threat.Nearest(Position, 16)) != null) Watch(dummy.transform, Random.Range(1.2f, 2.4f));
            else
            {
                Vector3 there = Quaternion.Euler(0, Random.Range(30f, 100f) * (Random.value < 0.5f ? -1 : 1), 0) * Walker.Flat(transform.forward);
                float time = Random.Range(1f, 2.4f);
                LookTo(Dark(there, 9), time);
                if (phase == Phase.Looking || opponent != null || walker.Velocity.sqrMagnitude > 0.2f) return;
                if (Random.value < 0.4f) figure.Play(Gesture.LookAround);
                else TurnTo(there, time);
            }
        }

        void LookTo(Vector3 where, float seconds)
        {
            watched = null;
            glancing = true;
            lastGlance = Time.time;
            glanceUntil = Time.time + seconds;
            if (figure != null) figure.LookAt(where);
        }

        void Watch(Transform who, float seconds)
        {
            LookTo(who.position + Vector3.up * (who == player ? 0.7f : 1.5f), seconds);
            watched = who;
            if (who == player) Counted(ref Looks);
        }

        void TurnTo(Vector3 way, float seconds)
        {
            walker.Face(way);
            turnedUntil = Time.time + seconds;
        }

        Vector3 Dark(Vector3 way, float distance) => Position + way.normalized * distance + Vector3.up * Random.Range(0.4f, 2.4f);

        float Along(King king) => Vector3.Dot(Walker.Flat(Position - king.Position), king.Heading);

        // ---- The ground

        /// As far as he can walk from a place in one direction, with a turn or two around what stands in the way.
        internal static Vector3 WalkOut(Vector3 from, Vector3 way, float distance, bool turns = true)
        {
            Vector3 at = from;
            for (int leg = 0; leg < 3; leg++)
            {
                bool blocked = NavMesh.Raycast(at, at + way * distance, out var hit, NavMesh.AllAreas);
                if (float.IsInfinity(hit.position.x)) break;
                distance -= Walker.Flat(hit.position - at).magnitude;
                at = blocked ? Vector3.MoveTowards(hit.position, at, 0.4f) : hit.position;
                if (!blocked || !turns || distance < 1.5f) break;
                way = Quaternion.Euler(0, Random.Range(25f, 60f) * (Random.value < 0.5f ? -1 : 1), 0) * way;
            }
            return NavMesh.SamplePosition(at, out var near, 2, NavMesh.AllAreas) ? near.position : from;
        }
    }
}
