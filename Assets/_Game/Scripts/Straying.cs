using System;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Why no two men go alike, and no two minutes: everybody has his own way of keeping up, his home from the player's plan, and his whims.
    /// The country, the light, the fog and what has happened draw them together or let them scatter.
    public sealed partial class Guard
    {
        // ---- What draws them together, once for all

        /// 0: they huddle around the king. 1: scattered wide and at their ease.
        public static float Looseness { get; private set; } = 0.5f;
        static float weighAt, lamplight = 1, climb; // climb: how steep the road is where the king goes, uphill above 0
        static bool narrow;
        /// Nobody gets past the carriage here.
        internal static bool Narrow => narrow;
        static Life kingsLife;

        static void ForgetMarch()
        {
            Looseness = 0.5f;
            lamplight = 1;
            climb = weighAt = roomAt = changeAt = paceAt = lastPastime = alarmBegan = 0;
            narrow = false;
            Marching = Formation.Loose;
            kingsLife = null;
            wideLeft = wideRight = null;
            course = Vector3.forward;
            courseOff = 0;
            turnedRound = -9;
            ForgetTraits();
            unknown = aims = false;
        }

        /// Road, forest, fog, lamps, and the danger behind them: together they say how far one dares to go from the king.
        static void WeighUp(King king)
        {
            float now = Time.time;
            var path = RoyalPath.Instance;
            if (king == null || path == null || path.Count < 3 || now < weighAt && weighAt < now + 2) return;
            weighAt = now + 0.6f;
            int i = king.PathIndex;
            narrow = roomLeft + roomRight < 3.8f;
            WatchRoad(king, path);
            lamplight = Mathf.MoveTowards(lamplight, NightLights.Beside(king.Position, 14) ? 1 : 0, 0.07f);
            float wide = Mathf.InverseLerp(3.5f, 8.5f, roomLeft + roomRight), good = Mathf.InverseLerp(0.78f, 1.02f, (path.Going(i) + path.Going(i + 4) + path.Going(i + 8)) / 3), clear = Mathf.InverseLerp(14, 42, FogWeather.VisibleDistance);
            float to = wide * 0.28f + good * 0.24f + clear * 0.28f + lamplight * 0.2f;
            if (alarmBegan > 0) to *= Mathf.Lerp(0.3f, 1, Mathf.InverseLerp(12, 80, now - alarmUntil)); // it stays in their bones for a while
            if (kingsLife == null) king.TryGetComponent(out kingsLife);
            if (kingsLife != null && kingsLife.Share < 0.6f) to *= 0.6f;
            if (crouches && !aboard) to *= 0.7f;
            if (king.State == KingState.Afraid) to = 0;
            Looseness = Mathf.MoveTowards(Looseness, to, to < Looseness ? 0.045f : 0.02f); // quickly together, slowly apart
            Vector3 up = path[i + 4] - path[i - 2];
            climb = Mathf.Lerp(climb, Mathf.Clamp(up.y / Mathf.Max(3, new Vector2(up.x, up.z).magnitude), -0.4f, 0.4f), 0.3f);
        }

        // ---- What kind of walker he is

        float own = 1, press = 0.6f, dawdle = 0.35f, roves = 1, curious = 1, steady = 0.5f, hills, free = 0.5f; // press, dawdle: how quickly he gains and loses ground; hills: falls behind uphill
        int drawnFor = -1;

        /// Drawn anew in every game, from his temper and his gear.
        void DrawCharacter()
        {
            if (drawnFor == number) return;
            drawnFor = number;
            var temper = Temper;
            bool heavy = duty == Duty.Shield || duty == Duty.Axeman || duty == Duty.Gunner || duty == Duty.Halberd || duty == Duty.Drummer, light = duty == Duty.Scout || duty == Duty.Archer || duty == Duty.Hound;
            own = Random.Range(0.9f, 1.12f);
            steady = Mathf.Clamp01(Random.value * 0.7f + (temper == Temper.Stern ? 0.3f : temper == Temper.Grim ? 0.18f : temper == Temper.Merry ? -0.15f : 0.05f));
            roves = Random.Range(0.75f, 1.3f) * Mathf.Lerp(1.25f, 0.75f, steady) * (temper == Temper.Timid ? 0.75f : 1);
            curious = Random.Range(0.7f, 1.35f) * (temper == Temper.Merry ? 1.3f : temper == Temper.Stern ? 0.65f : temper == Temper.Timid ? 0.8f : 1);
            press = Mathf.Lerp(1.15f, 0.35f, steady) * Random.Range(0.85f, 1.15f);
            dawdle = Mathf.Lerp(0.65f, 0.2f, steady) * Random.Range(0.85f, 1.15f);
            hills = Random.Range(-0.6f, 0.6f) + (heavy ? 0.35f : light ? -0.35f : 0);
        }

        /// Every beat: how far from the others he feels safe just now. His mood drifts over minutes.
        void Unwind() => free = Mathf.MoveTowards(free, Mathf.Clamp01(Looseness * Mathf.Lerp(1.25f, 0.9f, steady) + Sway(0.007f, 11) * 0.22f), Beat * 0.08f);

        // ---- His home

        Guard stands; // the comrade with whom he has changed places
        float standsUntil, crossedUntil;
        bool crossed; // walks on the other side of the road for a while

        /// Too far from the road to keep in step: he goes from place to place around his home.
        bool Ranges => Mathf.Abs(ArmyPlan.Home(number).x) > (duty == Duty.Outer ? 3.6f : 4.8f);

        /// Where he belongs, right and ahead of the king: his home from the plan, nearer when they huddle, further off when they stroll.
        Vector2 HomeNow(King king)
        {
            if (stands != null && (Time.time > standsUntil || stands.down || stands.stands != this)) stands = null;
            Vector2 at = Within(king, ArmyPlan.Home(stands != null ? stands.number : number));
            if (crossed) at.x = -at.x;
            if (!king.Rides) at.y = at.y > 2.2f ? Mathf.Max(2.2f, at.y - 4.1f) : at.y < -1 ? Mathf.Min(-1, at.y + 2) : at.y; // without the carriage they close up
            float side = CartSide(king) + 0.8f, front = CartFront(king) + 0.7f, rear = CartRear(king) + 0.7f, over = Mathf.Abs(at.x) - side;
            if (over > 0) at.x = Mathf.Sign(at.x) * (side + over * Drawn(over));
            float hill = Mathf.Clamp(climb * hills * 14, -3, 3);
            if (at.y > front) at.y = Mathf.Max(front, front + (at.y - front) * Drawn(at.y - front) - hill);
            else if (at.y < -rear) at.y = Mathf.Min(-rear, -rear + (at.y + rear) * Drawn(-rear - at.y) - hill);
            else at.y -= hill * 0.5f;
            if (Story.Plays && at.sqrMagnitude < 18) at = at.normalized * 4.25f; // they give the king room while he speaks
            return at;
        }

        /// The share of the way from the carriage to his home. It is the player's wish: a step nearer when they are afraid, a step further when they stroll, no more.
        float Drawn(float over) => 1 + Mathf.Lerp(-1.5f, 1, free) / Mathf.Max(6, over);

        Vector2 stray, strayTo;
        float strayRate, strayUntil, slip; // slip: what he always loses to roots and comrades, and makes up for

        /// How far he is from his home: to and fro without end. Some gain ground with a few long steps and then dawdle, others hardly change their step.
        Vector2 Stray(float reach)
        {
            float now = Time.time;
            if (now >= strayUntil || strayUntil > now + 90)
            {
                reach *= roves * Mathf.Lerp(0.35f, 1.15f, free);
                bool lights = duty == Duty.Torch; // ahead of his post or outside of it, hardly ever behind
                float along = Random.Range(lights ? -0.1f * reach : -reach, reach), side = Own.x < 0 ? -1 : 1;
                if (Mathf.Abs(along - stray.y) < reach * 0.35f) along = lights ? reach * 0.9f - along : -along;
                strayTo = new Vector2(lights ? Random.Range(-0.1f, 0.7f) * side * reach : Random.Range(-0.45f, 0.45f) * reach, along);
                strayRate = (strayTo.y > stray.y ? press : dawdle) * Random.Range(0.6f, 1.3f);
                strayUntil = now + Mathf.Min(24, (strayTo - stray).magnitude / strayRate) + Random.Range(0.5f, Mathf.Lerp(3, 9, steady));
            }
            stray = Vector2.MoveTowards(stray, strayTo, strayRate * Beat);
            return stray;
        }

        /// His place in the march at this moment. He stays on his own side and at his own end of the carriage.
        Vector2 Placed(King king, float reach)
        {
            Vector2 home = HomeNow(king), at = home + Stray(reach);
            float front = CartFront(king) + 0.7f, rear = CartRear(king) + 0.7f, side = CartSide(king) + 0.7f;
            if (home.y >= front) at.y = Mathf.Max(at.y, front + 0.2f);
            else if (home.y <= -rear) at.y = Mathf.Min(at.y, -rear - 0.2f);
            else
            {
                at.x = home.x < 0 ? Mathf.Min(at.x, -side) : Mathf.Max(at.x, side);
                at.y = Mathf.Clamp(at.y, -rear + 0.2f, front - 0.2f);
            }
            return at;
        }

        // ---- The room on the road, measured once at every point

        static float[] wideLeft, wideRight; // 0: not measured yet

        /// How much room there is to the left and right of the king and some way before and behind him, twice a second for all.
        static void MeasureRoom(King king)
        {
            float now = Time.time;
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 2 || (now < roomAt && now > roomAt - 1)) return;
            roomAt = now + 0.5f;
            if (wideLeft == null || wideLeft.Length != path.Count) { wideLeft = new float[path.Count]; wideRight = new float[path.Count]; }
            int at = Mathf.Clamp(king.PathIndex, 0, path.Count - 1), few = 3;
            for (int k = 0; k <= 16 && few > 0; k++) // the nearest ones first
            {
                if (Measure(path, at + k)) few--;
                if (k > 0 && k < 7 && Measure(path, at - k)) few--;
            }
            Vector3 way = path.Direction(at);
            float aside = Vector3.Dot(king.Aside(at), new Vector3(way.z, 0, -way.x)); // the commander may drive beside the middle
            roomRight = Mathf.Lerp(roomRight, Mathf.Max(0.8f, Room(wideRight, at + 1) - aside), 0.6f);
            roomLeft = Mathf.Lerp(roomLeft, Mathf.Max(0.8f, Room(wideLeft, at + 1) + aside), 0.6f);
        }

        static bool Measure(RoyalPath path, int i)
        {
            if (i < 0 || i >= path.Count || wideLeft[i] > 0) return false;
            Vector3 way = path.Direction(i), right = new Vector3(way.z, 0, -way.x);
            bool found = NavMesh.SamplePosition(path[i], out var at, 2, NavMesh.AllAreas);
            wideRight[i] = found ? Free(right) : 0.8f;
            wideLeft[i] = found ? Free(-right) : 0.8f;
            return true;

            float Free(Vector3 side) => Mathf.Max(0.8f, NavMesh.Raycast(at.position, at.position + side * 5, out var end, NavMesh.AllAreas) ? end.distance : 5);
        }

        /// The middle one of three neighbours, for a single trunk is no narrow road.
        static float Room(float[] wide, int i)
        {
            float a = wide[Mathf.Clamp(i - 1, 0, wide.Length - 1)], b = wide[Mathf.Clamp(i, 0, wide.Length - 1)], c = wide[Mathf.Clamp(i + 1, 0, wide.Length - 1)];
            return a <= 0 || c <= 0 ? b : Mathf.Max(Mathf.Min(a, b), Mathf.Min(Mathf.Max(a, b), c));
        }

        /// Metres from the middle of the road to its edge on one side, so far ahead of the king.
        static float RoomAt(King king, float ahead, float hand)
        {
            if (Mathf.Abs(ahead) >= 4 && wideLeft != null) { float there = Room(hand > 0 ? wideRight : wideLeft, king.PathIndex + Mathf.RoundToInt(ahead * 0.5f)); if (there > 0) return there; }
            return hand > 0 ? roomRight : roomLeft;
        }

        static float Fit(King king, float right, float ahead) => Mathf.Clamp(right, -RoomAt(king, ahead, -1), RoomAt(king, ahead, 1));

        // ---- Whims

        Vector3 whimWay;
        float passTo;

        /// He leaves his place for them.
        bool Absent => pastime == Pastime.RunAhead || pastime == Pastime.Probe || pastime == Pastime.Cross || pastime == Pastime.Warm || pastime == Pastime.LetPass;
        static bool TooManyAbsent() { int n = 0; foreach (var g in All) if (g.Absent || g.errand != Errand.None) n++; return n >= Mathf.Min(All.Count / 3, 2 + Mathf.RoundToInt(3 * Looseness)); }

        /// Into the thicket beside the road: is somebody behind that trunk?
        bool PlanProbe(King king, bool walking)
        {
            var path = RoyalPath.Instance;
            if (path == null || path.Count < 3) return false;
            Vector3 right = new Vector3(king.Heading.z, 0, -king.Heading.x);
            hand = Vector3.Dot(Position - king.Position, right) < 0 ? -1 : 1;
            Vector3 at = OffPath(path, king.PathIndex + Mathf.RoundToInt((Along(king) + (walking ? Random.Range(5f, 9f) : Random.Range(-3f, 3f))) / 2), Random.Range(2.6f, 6.5f), out _);
            if (!NavMesh.FindClosestEdge(at, out var edge, NavMesh.AllAreas) || edge.distance > 4) return false;
            whimWay = -Walker.Flat(edge.normal).normalized;
            if (whimWay.sqrMagnitude < 0.5f || Walker.Flat(edge.position - king.Position).sqrMagnitude > 484) return false;
            goal = edge.position - whimWay * 0.75f;
            return true;
        }

        bool Probe(King king)
        {
            float now = Time.time;
            if (!begun)
            {
                Say("Checking a trunk");
                Go(goal, Pace.Walk * 1.35f, 0.4f);
                if (Walker.Flat(goal - Position).sqrMagnitude > 0.8f && !(There && now > begunAt + 0.5f)) return true;
                begun = true;
                pastimeUntil = now + Random.Range(1.6f, 3.8f);
                walker.Stop();
                TurnTo(whimWay, 3);
                LookTo(Position + whimWay * 2 + Vector3.up * Random.Range(0.2f, 1.6f), 2.4f);
                float r = Random.value;
                if (figure != null) figure.Play(r < (duty == Duty.Outer ? 0.55f : 0.25f) ? Gesture.Attack : r < 0.75f ? duty == Duty.Torch ? Gesture.RaiseLight : Gesture.LookAround : Gesture.Kneel);
                Sounds.Play(Noise.Rustle, Position + whimWay, 0.45f);
            }
            return true;
        }

        /// Over to the other side of the road, before the horses or behind the carriage, and there he stays for a while.
        bool Cross(King king)
        {
            Say("Changing sides");
            Vector2 home = ArmyPlan.Home(number);
            float side = crossed ? -Mathf.Sign(home.x) : Mathf.Sign(home.x), speed = king.Velocity.magnitude;
            Vector3 slot = OnRoad(king, -side * 1.4f, home.y < -2 ? -CartRear(king) - 2.4f : CartFront(king) + 3.4f, out Vector3 way);
            float away = Walker.Flat(slot - Position).magnitude;
            Go(slot + way * speed, Mathf.Clamp(speed + away * 0.5f, 1.2f, Pace.Hurry + 0.5f));
            if (away > 1.6f) return true;
            crossed = !crossed;
            crossedUntil = Time.time + Random.Range(25f, 60f);
            EndPastime();
            return false;
        }

        /// A moment at the fire of a lamp.
        bool WarmUp(King king)
        {
            float now = Time.time;
            if (!begun)
            {
                Say("Going to the light");
                Go(goal, Pace.Walk * 1.3f, 0.4f);
                if (Walker.Flat(goal - Position).sqrMagnitude > 1 && !(There && now > begunAt + 0.5f)) return true;
                begun = true;
                pastimeUntil = now + Random.Range(3f, 6.5f);
                walker.Stop();
                TurnTo(whimWay - Position, 7);
                LookTo(whimWay, Random.Range(1.5f, 4));
            }
            if (king.Velocity.sqrMagnitude > 0.4f && Along(king) < HomeNow(king).y - 10) pastimeUntil = 0;
            Say("Warming his hands");
            return true;
        }

        /// Steps to the edge of the road, lets them all go by, and closes up from behind.
        bool LetPass(King king)
        {
            float now = Time.time;
            if (!begun)
            {
                Go(goal, Pace.Walk, 0.4f);
                if (Walker.Flat(goal - Position).sqrMagnitude > 0.8f && !(There && now > begunAt + 0.5f)) return true;
                begun = true;
                walker.Stop();
                nextWord = 0;
            }
            Say("Watching the rear");
            if (Along(king) < passTo || king.Velocity.sqrMagnitude < 0.3f) { pastimeUntil = 0; return true; }
            if (now < nextWord) return true;
            nextWord = now + Random.Range(1.3f, 3);
            Vector3 there = Random.value < 0.4f ? king.Position - Position : Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * -king.Heading;
            TurnTo(there, 3);
            LookTo(Dark(there, 10), 1.8f);
            return true;
        }

        /// Two of a kind change places for a minute or so.
        bool ChangePlaces()
        {
            if (stands != null || crossed) return false;
            foreach (var g in All)
            {
                if (g == this || g.duty != duty || g.stands != null || g.crossed || !g.OnDuty || g.errand != Errand.None || g.pastime != Pastime.None || g.opponent != null) continue;
                Vector2 mine = ArmyPlan.Home(number), his = ArmyPlan.Home(g.number);
                if ((mine - his).sqrMagnitude > 6 * 6) continue;
                stands = g;
                g.stands = this;
                standsUntil = g.standsUntil = Time.time + Random.Range(35f, 90f);
                Sign(Gesture.Beckon, 0.2f);
                g.Sign(Gesture.Nod, 1);
                g.Watch(transform, 1.6f);
                g.phase = phase = Phase.None;
                return true;
            }
            return false;
        }
    }
}
