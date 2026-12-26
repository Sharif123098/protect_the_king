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
        public static Vector3 DangerPlace { get; private set; }
        /// Who saw the danger first.
        public static Guard Spotter { get; private set; }

        static float alarmUntil, alarmBegan, lastGlance, roomAt, roomLeft = 2, roomRight = 2;
        static Threat danger;

        Phase phase;
        Threat sees;
        Vector3 goal, via, facing;
        float pace, until, begunAt, giveUpAt, nextStep, nextTrick, noticeAt;
        int postIndex, step, hand = 1; // hand: which side of the path, 1 is right
        bool bending, crouched, warned, pointed;

        Transform watched;
        bool glancing;
        float nextGlance, glanceUntil, turnedUntil, greetAt;

        void BeginDuty()
        {
            phase = Phase.None;
            sector = -1;
            crouched = false;
            nextTrick = Time.time + Random.Range(3f, 14f);
        }

        void DoDuty(King king)
        {
            MeasureRoom(king);
            if (Busy(king)) return;
            bool aware = Aware;
            if (!Alarmed)
            {
                bool lingers = Time.time < afterUntil && !rides && !Marksman && duty != Duty.Shield && duty != Duty.Banner && king.Velocity.sqrMagnitude < 6 && Walker.Flat(king.Position - Position).sqrMagnitude < 324;
                if (lingers) { WatchOut(king, 3, 10); return; }
                if (sector >= 0) BeginDuty();
                if (Amuse(king)) return;
            }
            switch (duty)
            {
                case Duty.Shield: Shield(king); break;
                case Duty.Banner: CarryBanner(king); break;
                case Duty.Torch: LightWay(king); break;
                case Duty.Outer: Roam(king); break;
                case Duty.Scout: GoAhead(king); break;
                case Duty.Archer:
                case Duty.Gunner: if (aware) Ready(king); else MarchArmed(king); break;
                case Duty.Axeman: if (!Alarmed && Cart.Instance != null && Cart.Instance.Stuck) Push(king); else if (aware) WatchOut(king, 2, 6); else MarchHeavy(king); break;
                case Duty.Rider: if (!rides) Roam(king); else if (aware) WatchOut(king, 5, 11); else Patrol(king); break;
            }
        }

        // ---- Danger

        void LookForDanger()
        {
            float now = Time.time, sight = duty == Duty.Scout || Order == Order.Scout ? 21 : 18;
            sees = Threat.Nearest(Position, sees != null ? sight + 3 : sight, true);
            if (sees != null)
            {
                bool news = !Alarmed;
                if (news || !Standing(danger)) danger = sees;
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
            noticeAt = now + (first ? Random.Range(0, 0.4f) : Random.Range(0.3f, 2.4f)); // some are slow to grasp it
            nextTrick = noticeAt + Random.Range(0.2f, 1.5f);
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
            float speed = king.Velocity.magnitude, across = mates < 2 ? 0.7f : place % 2 == 0 ? -1 : 1;
            if (Aware || king.State == KingState.Afraid)
            {
                Vector3 way = ToDanger(king);
                if (king.Rides) // one where the danger is, the other at the doors in the back
                {
                    if (place % 2 == 1) way = Vector3.Dot(way, king.Heading) > -0.4f ? -king.Heading : Quaternion.Euler(0, 65, 0) * way;
                    Keep(AtHull(king, way, 0.85f), king.Heading, speed, way, Run, 0.7f, "Shielding");
                }
                else Keep(king.Position + Outward(new Vector2(across * 0.75f, 1.8f), way), king.Heading, speed, way, Run, 0.7f, "Shielding");
                return;
            }
            Stay(king, new Vector2(across * (CartSide(king) + 0.8f + Sway(0.05f, 0) * 0.25f), 1.1f + Sway(0.03f, 1) * 1.3f), speed, 1.5f, "Guarding");
        }

        void CarryBanner(King king)
        {
            float speed = king.Velocity.magnitude;
            if (Aware || king.State == KingState.Afraid)
            {
                Vector3 way = ToDanger(king), behind = AtHull(king, Quaternion.Euler(0, 150, 0) * way, 1);
                Keep(behind, king.Heading, speed, way, Run, 0.8f, "Guarding");
                return;
            }
            Stay(king, new Vector2(Sway(0.04f, 0) * 0.8f, CartFront(king) + 1.7f + Sway(0.03f, 1) * 0.8f), speed, 1.8f, "Guarding");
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
            float now = Time.time, speed = king.Velocity.magnitude, ahead = Along(king);
            bool front = place % 2 == 0;
            if (Aware)
            {
                phase = Phase.None;
                Vector3 way = Quaternion.Euler(0, (front ? -30 : 125) + Sway(0.05f, 2) * 20, 0) * ToDanger(king); // one lights the enemy, the other the flank
                Keep(AtHull(king, way, front ? 3.2f : 2.4f), king.Heading, speed, way, Run, 1, "Lighting");
                if (now >= nextTrick && walker.Velocity.sqrMagnitude < 1) { nextTrick = now + Random.Range(3.5f, 7); if (figure != null) figure.Play(Gesture.RaiseLight); }
                return;
            }
            if (phase == Phase.Looking)
            {
                if (now < until && (speed < 0.5f || ahead > (front ? CartFront(king) + 0.5f : -CartRear(king) - 7))) return;
                phase = Phase.None;
                nextTrick = now + Random.Range(8f, 18f);
            }

            Vector2 at;
            if (phase == Phase.Going)
            {
                at = new Vector2(hand * Mathf.Min(3.4f, (hand > 0 ? roomRight : roomLeft) - 0.2f), front ? CartFront(king) + 3.6f : -CartRear(king) - 1.5f);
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
                at = new Vector2(Sway(0.07f, 0) * 2.4f, (front ? CartFront(king) + 3.4f : -CartRear(king) - 1.7f) + Sway(0.05f, 1));
                if (now >= nextTrick)
                {
                    hand = Random.value < 0.5f ? -1 : 1;
                    if ((hand > 0 ? roomRight : roomLeft) > 2.3f) { phase = Phase.Going; until = now + 5; }
                    else nextTrick = now + 2;
                }
            }
            Stay(king, at, speed, 1.3f, "Lighting the way");
        }

        // ---- Scattered in the forest

        void Roam(King king)
        {
            if (Aware) { WatchOut(king, 4, 11); return; }
            float now = Time.time, gone = Walker.Flat(king.Position - Position).magnitude, ahead = Along(king);
            bool walking = king.State == KingState.Walking;
            Say(gone > (Doing == "Catching up" ? 15 : 20) ? "Catching up" : "On watch");
            if (gone > 45) { phase = Phase.None; Go(king.Beside(place % 2 == 0 ? 2 : -2, -CartRear(king) - 3), Run); return; }

            if (phase == Phase.Looking)
            {
                bool left = walking && (gone > 16 || (gone > 12 && ahead < 0));
                if (now < until && !left) { LookFurther(king); return; }
            }
            if (phase == Phase.Going)
            {
                float away = Walker.Flat(goal - Position).magnitude;
                if (away < 0.8f || (!bending && There && now > begunAt + 0.5f)) { Pause(king, walking); return; }
                if (gone > 13 && ahead < 0) pace = Mathf.Max(pace, gone > 18 ? Jog : Pace.Hurry);
                if (now > giveUpAt || (gone > 17 && now > begunAt + 1.5f)) phase = Phase.None;
            }
            else phase = Phase.None;
            if (phase == Phase.None) ChooseSpot(king, walking, gone > 16);
            crouched = false;
            WalkOn();
        }

        /// A new place in his own part of the forest around the king, where he can walk without a long way round.
        void ChooseSpot(King king, bool walking, bool hurry)
        {
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 2) { goal = king.Beside(place % 2 == 0 ? 3 : -3, 2 - place); pace = Pace.Walk; return; }
            float speed = walking ? Mathf.Max(1.4f, king.Velocity.magnitude) : 0, time = hurry ? 3.5f : Random.Range(3.5f, walking ? 6.5f : 9), sector = 360f / Mathf.Max(1, mates), most = float.MinValue;
            Vector3 drift = king.Heading * (speed * time);
            Vector3 best = goal;
            int side = Mathf.Sin((place + 0.5f) * sector * Mathf.Deg2Rad) < 0 ? -1 : 1;
            for (int attempt = 0; attempt < 3; attempt++) // the one with the most room of three
            {
                float angle = ((place + 0.5f) * sector + Random.Range(-0.34f, 0.34f) * Mathf.Min(sector, 100)) * Mathf.Deg2Rad, ahead = Mathf.Cos(angle) * (Random.Range(4f, 8.5f) + (Mathf.Cos(angle) > 0 ? CartFront(king) : CartRear(king))) * SpreadAlong;
                float aside = Random.value < 0.12f ? Random.Range(CartSide(king) + 0.9f, 4) : Random.Range(3.5f, Mathf.Sqrt(Mathf.Max(24, 156 - ahead * ahead)) + 0.5f) * SpreadAside;
                hand = side;
                Vector3 at = OffPath(path, king.PathIndex + Mathf.RoundToInt((ahead + speed * (time + 2.2f)) / 2), aside, out float room);
                if (room < Mathf.Min(aside, 3.5f) - 0.4f) // no room beside the path: some way before or behind the others instead
                    at = OffPath(path, king.PathIndex + Mathf.RoundToInt((Mathf.Sign(ahead) * (Random.Range(3f, 8) + (ahead > 0 ? CartFront(king) : CartRear(king))) + speed * (time + 2.2f)) / 2), Random.Range(0.3f, 1.8f), out room);
                float space = 9;
                foreach (var g in All)
                    if (g != this && g.duty == Duty.Outer) space = Mathf.Min(space, Walker.Flat((g.phase == Phase.Going ? g.goal : g.Position + drift) - at).magnitude);
                float worth = space + Mathf.Min(room, 7);
                if (worth > most) { most = worth; best = at; }
            }
            goal = best;
            float away = Walker.Flat(goal - Position).magnitude;
            pace = Mathf.Clamp(away * 1.15f / time, 1.2f, hurry ? Mathf.Max(Jog, Mathf.Min(Run, speed * 1.25f)) : 2.9f);
            begunAt = Time.time;
            giveUpAt = begunAt + away / pace * 1.5f + 2.5f;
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
            until = Time.time + (walking ? Random.Range(2.2f, 4.4f) : Random.Range(4f, 10f));
            nextStep = Time.time + Random.Range(1.1f, 2.4f);
            walker.Stop();
            facing = Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * Walker.Flat(Position - king.Position);
            if (Random.value < 0.35f && NavMesh.FindClosestEdge(Position, out var bush, NavMesh.AllAreas) && bush.distance < 3) { facing = -Walker.Flat(bush.normal); crouched = Random.value < 0.5f; } // what is behind this one?
            TurnTo(facing, until - Time.time);
            LookTo(Dark(facing, 8), 1.5f);
            if (figure != null && Random.value < 0.45f) figure.Play(Gesture.LookAround);
        }

        void LookFurther(King king)
        {
            float now = Time.time;
            if (now < nextStep) return;
            nextStep = now + Random.Range(1.1f, 2.6f);
            float chance = Random.value;
            if (chance < 0.2f) { Watch(king.transform, 1.3f); return; }
            if (chance > 0.92f && king.State != KingState.Walking && figure != null) { figure.Play(Gesture.Kneel); return; }
            facing = Quaternion.Euler(0, Random.Range(35f, 110f) * (Random.value < 0.5f ? -1 : 1), 0) * facing;
            TurnTo(facing, until - now);
            LookTo(Dark(facing, 7), 1.4f);
        }

        // ---- Ahead of the king

        /// The two scouts pass each other in turn: one checks a place while the other goes on to the next.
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
            if (gone > 45) { crouched = false; phase = Phase.None; Go(king.Beside(place % 2 == 0 ? -1.8f : 1.8f, 14), Run); return; }

            if (phase == Phase.Looking)
            {
                if (walking && gone < 15.5f && !end) phase = Phase.None;
                else if (now < nextStep) return;
                else if (step < 4 || end || !MayGoOn(king, path, gone, walking)) { CheckPlace(king, path, gone, walking); return; }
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
                if (walking && !end && postIndex - king.PathIndex < 7) phase = Phase.None;
            }
            if (phase == Phase.None) ChoosePost(king, path, walking);
            crouched = false;
            WalkOn();
        }

        bool MayGoOn(King king, RoyalPath path, float gone, bool walking)
        {
            var other = OtherScout();
            if (!walking) return Time.time >= until;
            if (other == null || gone < 21) return gone < 25;
            return other.postIndex >= postIndex && other.phase == Phase.Looking && other.postIndex + 4 <= king.PathIndex + 18;
        }

        Guard OtherScout()
        {
            foreach (var g in All) if (g != this && g.duty == Duty.Scout && !g.rides && g.OnDuty && g.opponent == null) return g;
            return null;
        }

        void ChoosePost(King king, RoyalPath path, bool walking)
        {
            var other = OtherScout();
            int index = king.PathIndex + Random.Range(11, 16), top = king.PathIndex + (walking ? 24 : 18);
            if (other != null && other.phase != Phase.None)
            {
                if (walking) index = Mathf.Max(index, other.postIndex + Random.Range(7, 12));
                hand = -other.hand;
            }
            else hand = Random.value < 0.5f ? -1 : 1;
            postIndex = Mathf.Min(index, Mathf.Min(top, path.Count - 4));
            if (other != null && other.phase != Phase.None && Mathf.Abs(other.postIndex - postIndex) < 2) postIndex = Mathf.Max(king.PathIndex + 8, other.postIndex - 4);
            goal = OffPath(path, postIndex, Random.value < 0.4f ? Random.Range(4f, 8f) : Random.Range(0.8f, 2.2f), out _);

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
            if (Alarmed && now >= noticeAt)
            {
                figure.LookAt((opponent != null ? opponent.Position : DangerPlace) + Vector3.up * 1.4f);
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
            float friend = player != null ? Walker.Flat(player.position - Position).sqrMagnitude : float.MaxValue;
            if (friend < 9 && now >= greetAt) { greetAt = now + Random.Range(15f, 30f); Watch(player, Random.Range(1.2f, 2.2f)); return; }
            if (now < nextGlance) return;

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
        }

        void TurnTo(Vector3 way, float seconds)
        {
            walker.Face(way);
            turnedUntil = Time.time + seconds;
        }

        Vector3 Dark(Vector3 way, float distance) => Position + way.normalized * distance + Vector3.up * Random.Range(0.4f, 2.4f);

        float Along(King king) => Vector3.Dot(Walker.Flat(Position - king.Position), king.Heading);

        // ---- The ground

        /// How much room there is to the left and right of the king, twice a second for all.
        static void MeasureRoom(King king)
        {
            float now = Time.time;
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 2 || (now < roomAt && now > roomAt - 1)) return;
            roomAt = now + 0.5f;
            int index = Mathf.Min(king.PathIndex + 2, path.Count - 1);
            Vector3 way = path.Direction(index), right = new Vector3(way.z, 0, -way.x);
            roomRight = Mathf.Lerp(roomRight, Middle(right), 0.6f);
            roomLeft = Mathf.Lerp(roomLeft, Middle(-right), 0.6f);

            // Beside the king, a little before and a little behind him: the middle one of the three, for a single trunk is no narrow road.
            float Middle(Vector3 side)
            {
                float a = Free(king.Position, side), b = Free(path[king.PathIndex + 2], side), c = Free(king.Position - way * 2.5f, side);
                return Mathf.Max(0.8f, Mathf.Max(Mathf.Min(a, b), Mathf.Min(Mathf.Max(a, b), c)));
            }
            float Free(Vector3 from, Vector3 side) => NavMesh.SamplePosition(from, out var at, 2, NavMesh.AllAreas) ? NavMesh.Raycast(at.position, at.position + side * 5, out var end, NavMesh.AllAreas) ? end.distance : 5 : 0;
        }

        static float Fit(float right) => Mathf.Clamp(right, -roomLeft, roomRight);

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
