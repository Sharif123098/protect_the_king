using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What makes each kind of man known from afar: how he takes a noise in the dark, his small habits on the way, and how he spends a halt.
    /// All of it happens around the post the player gave him. The duties themselves are in Duties.cs, DutiesMore.cs and Marksmen.cs.
    public sealed partial class Guard
    {
        static readonly string[] calls = { "Who goes there?", "Show yourself!", "Did you hear that?", "Quiet! Listen.", "Something is out there." };
        static readonly string[] calm = { "Nothing. Only the wind.", "It is gone, whatever it was.", "Just an animal.", "All quiet again." };
        static readonly string[] watchwords = { "All quiet here!", "Nothing moves on this side.", "My side is clear.", "Post held. All is well!" };
        static readonly string[] rallying = { "To the banner!", "For the king! Stand fast!", "Look to the colours, men!", "The banner still flies!" };

        internal static bool Plain; // TEMPORARY, for comparing

        // ---- Something is heard

        static Vector3 noiseAt;
        static float noiseUntil, nextNoiseCall;
        static int noises;
        int noiseHeard;
        bool heeds;
        float heedFrom, heedUntil;
        int heedStep;
        Vector3 heedOff;

        /// Someone has heard or seen something out there that may be nothing. Every kind takes it in his own way.
        internal static void Suspect(Vector3 place)
        {
            float now = Time.time;
            if (Alarmed || Story.Plays || CastleLife.Home || now < noiseUntil && noiseUntil < now + 20) return;
            noiseAt = place;
            noiseUntil = now + 6.5f;
            noises++;
        }

        static void ForgetTraits()
        {
            noiseUntil = nextNoiseCall = badUntil = badFrom = badAgain = rallyUntil = 0;
            pathLight = null;
        }

        /// So far towards the noise he steps from where he is, in metres. Below 0: away from it.
        float Forward()
        {
            switch (duty)
            {
                case Duty.Torch: return 2;
                case Duty.Scout: return 2.2f;
                case Duty.Rider: return 3.5f;
                case Duty.Axeman: case Duty.Halberd: return 1.7f;
                case Duty.Outer: case Duty.Hound: return 1.2f;
                case Duty.Archer: case Duty.Crossbow: case Duty.Gunner: case Duty.Alchemist: case Duty.Monk: return -0.5f;
                default: return 0;
            }
        }

        string Heeding()
        {
            switch (duty)
            {
                case Duty.Torch: return "Lighting the dark";
                case Duty.Shield: return "Shield up";
                case Duty.Scout: return "Creeping closer";
                case Duty.Rider: return "Riding closer";
                case Duty.Axeman: return "Axe ready";
                case Duty.Halberd: return "Barring the way";
                case Duty.Banner: return "By the king";
                case Duty.Hound: return "Holding the hound";
                case Duty.Archer: case Duty.Crossbow: return "An arrow ready";
                case Duty.Gunner: return "Gun ready";
                case Duty.Alchemist: return "A flask ready";
                case Duty.Monk: return "Praying";
                case Duty.Drummer: return "Sticks ready";
                default: return "Listening";
            }
        }

        /// True while he minds a noise. He keeps to his post, only his front turns to it.
        bool Heeds(King king)
        {
            float now = Time.time;
            if (noiseHeard != noises)
            {
                noiseHeard = noises;
                Vector3 off = Walker.Flat(noiseAt - Position);
                heeds = now < noiseUntil && noiseUntil < now + 20 && off.sqrMagnitude < 26 * 26 && !crossed && Doing != "Catching up" && Random.value < (duty == Duty.Shield || duty == Duty.Torch ? 0.95f : duty == Duty.Outer ? 0.6f : 0.75f);
                heedFrom = now + Random.Range(0.15f, 1.3f);
                heedUntil = heedFrom + Random.Range(3f, 4.8f);
                heedStep = 0;
            }
            if (!heeds || now < heedFrom) return false;
            Vector3 way = Walker.Flat(noiseAt - Position);
            way = way.sqrMagnitude > 0.5f ? way.normalized : king.Heading;
            if (now > heedUntil)
            {
                heeds = false;
                if (duty == Duty.Outer && place == 0 && Random.value < 0.35f) Speech.Say(this, Of(calm), 0.4f);
                BeginDuty();
                return false;
            }
            if (heedStep == 0)
            {
                heedStep = 1;
                if (pastime != Pastime.None) EndPastime();
                habit = false;
                heedOff = Vector3.ClampMagnitude(Walker.Flat(Position - Post), 3.5f);
                waryUntil = heedUntil;
                LookTo(noiseAt + Vector3.up, heedUntil - now);
                Heed();
            }
            float speed = king.Velocity.magnitude;
            Vector3 slot = Post + heedOff + way * Forward();
            if (duty == Duty.Shield && king.Rides && !Outpost) // before the wall of the carriage on his own side, as far towards the noise as he can without going round it
            {
                Vector3 mine = Walker.Flat(Post - king.Position).normalized;
                slot = AtHull(king, Vector3.RotateTowards(mine, Walker.Flat(noiseAt - king.Position).normalized, 0.6f, 0), 0.8f);
            }
            if (speed < 0.5f && (duty == Duty.Scout || duty == Duty.Gunner || duty == Duty.Crossbow)) { lowFrom = now; lowUntil = now + 0.5f; }
            Keep(slot, king.Heading, speed, way, Pace.Hurry, 0.8f, Heeding());
            return true;
        }

        /// The sign he gives at once.
        void Heed()
        {
            float now = Time.time;
            if (duty == Duty.Outer && now >= nextNoiseCall) { nextNoiseCall = now + Random.Range(25f, 60f); Speech.Say(this, Of(calls), 0.55f); }
            if (figure == null) return;
            switch (duty)
            {
                case Duty.Torch: figure.Play(Gesture.RaiseLight); break;
                case Duty.Shield: case Duty.Halberd: case Duty.Axeman: if (!rides) figure.Play(Gesture.Block); break;
                case Duty.Outer: figure.Play(Random.value < 0.5f ? Gesture.LookAround : Gesture.Point); break;
                case Duty.Scout: figure.Play(Gesture.Hush); break;
                case Duty.Hound: figure.Play(Gesture.Halt); Sound(Noise.Bark, 0.4f, 0.6f); break;
                case Duty.Gunner: case Duty.Crossbow: Sound(Noise.GunLoad, 0.3f, 0.35f); break;
                case Duty.Archer: Sound(Noise.BowDraw, 0.3f, 0.4f); break;
                case Duty.Alchemist: figure.Play(Gesture.Take); break;
                case Duty.Monk: figure.Play(Gesture.Pray); break;
                case Duty.Drummer: Tap(0.35f); break;
            }
        }

        // ---- A sound that belongs to a movement

        Noise soundIs;
        float soundAt, soundLoud;

        void Sound(Noise what, float after, float loud) { soundIs = what; soundAt = Time.time + after; soundLoud = loud; }
        void Ring() { soundAt = 0; Sounds.Play(soundIs, Position + Vector3.up * 1.2f + transform.forward * 0.4f, soundLoud); }
        void Tap(float loud) { if (figure == null) return; figure.Beat(); Sound(Noise.Drum, Figure.Upbeat, loud); }

        // ---- Small habits

        bool habit;
        float habitUntil, nextHabit, nextTap;
        string habitIs = "";

        /// How often each kind has shown what only it does, for tests.
        static readonly int[] habits = new int[ArmyPlan.Kinds];
        internal static string Habits { get { string words = ""; for (int i = 0; i < habits.Length; i++) words += (i > 0 ? ", " : "") + (Duty)i + " " + habits[i]; return words; } }

        /// Now and then, while all is quiet: something that only his kind does. He stops for it only where he is not behind his place. True while he stands.
        bool Habit(King king)
        {
            float now = Time.time;
            bool still = king.Velocity.sqrMagnitude < 0.2f;
            if (habit)
            {
                if (now < habitUntil && (still || Along(king) > HomeNow(king).y - 3.5f))
                {
                    walker.Stop();
                    Say(habitIs);
                    if (duty == Duty.Drummer && now >= nextTap) { nextTap = now + 0.62f; Tap(0.22f); }
                    return true;
                }
                habit = false;
                BeginDuty();
                return false;
            }
            if (nextHabit <= 0 || nextHabit > now + 90) nextHabit = now + Random.Range(5f, 28f);
            if (now < nextHabit || rides || duty == Duty.Scout || Story.Plays || figure == null || pastime != Pastime.None || Doing == "Catching up" || Ranges && phase == Phase.Going && !still) return false;
            nextHabit = now + Random.Range(14f, 36f) * (still ? 0.6f : 1);
            habits[(int)duty]++;
            return Begins(king, still, still || Along(king) > HomeNow(king).y - 0.4f);
        }

        /// may: he can stop for a moment without falling behind.
        bool Begins(King king, bool still, bool may)
        {
            Vector3 outward = Walker.Flat(Position - king.Position);
            switch (duty)
            {
                case Duty.Torch:
                    figure.Play(Gesture.RaiseLight);
                    if (still) TurnTo(outward, 3);
                    LookTo(Dark(outward, 9), 2.4f);
                    return false;
                case Duty.Outer:
                    if (Random.value < 0.14f) Speech.Say(this, Of(watchwords), 0.3f);
                    LookTo(Dark(outward, 11), 2.2f);
                    if (!may) return false;
                    TurnTo(outward, 3);
                    return HoldsStill("Listening", Random.value < 0.6f ? Gesture.LookAround : Gesture.Point, 2.4f);
                case Duty.Shield: // a look through the window: is he well?
                    Watch(king.transform, 1.8f);
                    if (still) figure.Play(Random.value < 0.5f ? Gesture.Nod : Gesture.Block);
                    return false;
                case Duty.Banner:
                    figure.Play(still ? Gesture.Salute : Gesture.RaiseLight);
                    return false;
                case Duty.Archer:
                    return may && HoldsStill("Counting arrows", Gesture.Take, 3);
                case Duty.Crossbow:
                case Duty.Gunner:
                    if (!may) return false;
                    Sound(Noise.GunLoad, 0.9f, 0.3f);
                    return HoldsStill(duty == Duty.Gunner ? "Checking the powder" : "Testing the string", Gesture.Reload, 2.6f);
                case Duty.Axeman: // a branch hangs into the road
                    if (!may || !UnityEngine.AI.NavMesh.FindClosestEdge(Position, out var edge, UnityEngine.AI.NavMesh.AllAreas) || edge.distance > 2.6f) return false;
                    TurnTo(-edge.normal, 2.4f);
                    Sound(Noise.WoodHit, Figure.ImpactTime(Gesture.Attack), 0.55f);
                    return HoldsStill("Clearing the way", Gesture.Attack, 1.7f);
                case Duty.Halberd:
                    if (still) TurnTo(outward, 4);
                    figure.Play(still ? Gesture.Salute : Gesture.LookAround);
                    return false;
                case Duty.Hound:
                    if (!may) { figure.Play(Gesture.Beckon); return false; }
                    if (Random.value < 0.5f) Sound(Noise.Bark, 1.4f, 0.35f);
                    return HoldsStill("Praising the hound", Gesture.Kneel, 3);
                case Duty.Monk:
                    figure.Play(Gesture.Pray);
                    return false;
                case Duty.Drummer:
                    return still && HoldsStill("Tapping the drum", Gesture.Nod, Random.Range(3f, 6f));
                case Duty.Alchemist:
                    Brew();
                    return still && HoldsStill("Mixing", Gesture.Stir, 4);
                default: return false;
            }
        }

        bool HoldsStill(string doing, Gesture how, float lasts)
        {
            habit = true;
            habitIs = doing;
            habitUntil = Time.time + lasts;
            figure.Play(how);
            walker.Stop();
            Say(doing);
            return true;
        }

        /// A coloured spark over his flask.
        void Brew()
        {
            float r = Random.value;
            Wonders.Pulse(Position + transform.forward * 0.35f + Vector3.up * 1.15f, 0.45f, r < 0.34f ? new Color(0.4f, 1, 0.5f, 0.5f) : r < 0.67f ? new Color(0.5f, 0.6f, 1, 0.5f) : new Color(1, 0.6f, 0.25f, 0.5f), 0.9f, 1.4f);
        }

        // ---- The torchbearer

        static float badUntil, badFrom, badAgain;
        static Guard pathLight; // who lights the way before the horses where it is bad

        float burnFrom, flareUntil, darkSince;

        /// Some see to it that he is not needed with the sword.
        bool Guarded()
        {
            foreach (var g in All) if (g != this && !g.down && !g.Serves && g.duty != Duty.Torch && g.duty != Duty.Banner && (g.Position - Position).sqrMagnitude < 15 * 15) return true;
            return false;
        }

        /// Every 0.6 s, once for all: is there a bad piece of road before the horses?
        static void WatchRoad(King king, RoyalPath path)
        {
            float now = Time.time;
            int i = king.PathIndex;
            bool bad = king.Rides && now >= badAgain && (Cart.Instance != null && Cart.Instance.Stuck || king.State == KingState.Walking && (narrow || path.Going(i + 4) < 0.8f || path.Going(i + 7) < 0.8f || Vector3.Angle(path.Direction(i + 3), path.Direction(i + 9)) > 30));
            if (bad)
            {
                if (pathLight == null || now >= badUntil) { badFrom = now; pathLight = NearestLight(king); }
                badUntil = now + 6;
                if (now > badFrom + 26) { badUntil = 0; badAgain = now + 20; pathLight = null; } // not without end
            }
            else if (now >= badUntil || badUntil > now + 30) pathLight = null;
        }

        static Guard NearestLight(King king)
        {
            Guard best = null;
            float least = 6.5f;
            Vector2 there = new Vector2(0, CartFront(king) + 3.2f);
            foreach (var g in All)
            {
                if (g.duty != Duty.Torch || g.Outpost || g.Ranges || g.down || g.opponent != null || g.errand != Errand.None) continue;
                float away = (g.Own - there).magnitude;
                if (away < least) { least = away; best = g; }
            }
            return best;
        }

        /// Before the horses, at the edge of the bad place, the light low over the ground.
        bool LightRoad(King king)
        {
            if (pathLight != this || Time.time >= badUntil) return false;
            float now = Time.time;
            phase = Phase.None;
            Stay(king, new Vector2(Own.x < 0 ? -1.5f : 1.5f, CartFront(king) + 3.2f), king.Velocity.magnitude, 1.2f, "Lighting the road");
            if (now < nextTrick) return true;
            nextTrick = now + Random.Range(4f, 7.5f);
            LookTo(Position + king.Heading * 3, 2);
            if (figure != null) figure.Play(Random.value < 0.7f ? Gesture.RaiseLight : Gesture.Beckon);
            return true;
        }

        /// His torch burns down, and he brings it up again. What the night has blown out he lights anew.
        void MindFlame(float now)
        {
            if (carried == null || down) return;
            if (NightLights.Left(Position) < 0.3f) { if (darkSince == 0) darkSince = now; } else darkSince = 0;
            if (darkSince > 0 && now > darkSince + 6 && Threat.Nearest(Position, 16, true) == null)
            {
                darkSince = now;
                NightLights.Relight(Position, 14);
                Rekindle(now);
                return;
            }
            if (flareUntil > 0) { if (now < flareUntil) return; flareUntil = 0; carried.Burn = 1; }
            if (burnFrom <= 0 || burnFrom > now + 200) burnFrom = now + Random.Range(25f, 130f);
            if (now < burnFrom || Alarmed) return;
            carried.Burn = Mathf.MoveTowards(carried.Burn, 0.38f, Beat / 9);
            if (carried.Burn <= 0.4f && opponent == null && !habit) Rekindle(now);
        }

        void Rekindle(float now)
        {
            burnFrom = now + Random.Range(80f, 170f);
            flareUntil = now + 2.2f;
            carried.Burn = 1.3f;
            habits[(int)duty]++;
            Sound(Noise.FireUp, 0.2f, 0.35f);
            if (figure != null) figure.Play(Gesture.RaiseLight);
        }

        // ---- At a halt

        Vector3 beatPost, beatA, beatB, raised, raisedFor;
        float beatSeen, raisedUntil;

        /// The carriage stands. True when he has something of his own to do then.
        bool Station(King king)
        {
            if (king.State == KingState.Walking || king.State == KingState.Afraid || king.Velocity.sqrMagnitude > 0.25f || Story.Plays) return false;
            switch (duty)
            {
                case Duty.Outer: WalkBeat(king); return true;
                case Duty.Archer: case Duty.Crossbow: case Duty.Gunner: return Raised(king);
                case Duty.Halberd: // across the road, before the horses or behind the carriage
                    Vector2 at = new Vector2(place % 2 == 0 ? -0.9f : 0.9f, Own.y > 0 ? CartFront(king) + 1.6f : -CartRear(king) - 1.6f);
                    if ((at - Own).sqrMagnitude > 30) return false;
                    Stay(king, at, 0, 1.2f, "Barring the road");
                    return true;
                default: return false;
            }
        }

        /// The outer guard walks to and fro across the way out into the dark, stops at each end and listens.
        void WalkBeat(King king)
        {
            float now = Time.time;
            Vector3 post = Post, outward = Walker.Flat(post - king.Position).normalized;
            if (now > beatSeen + 1 || beatSeen > now || phase == Phase.None || (post - beatPost).sqrMagnitude > 9)
            {
                Vector3 across = new Vector3(outward.z, 0, -outward.x) * (Random.value < 0.5f ? -1 : 1);
                beatPost = post;
                beatA = WalkOut(post, across, Random.Range(1.6f, 3.2f), false);
                beatB = WalkOut(post, -across, Random.Range(1.6f, 3.2f), false);
                goal = beatA;
                phase = Phase.Going;
                begunAt = now;
                pace = Pace.Walk * Random.Range(0.55f, 0.75f);
            }
            beatSeen = now;
            crouched = false;
            if (phase == Phase.Going)
            {
                Say("Walking his beat");
                if (Walker.Flat(goal - Position).sqrMagnitude > 0.4f && !(There && now > begunAt + 0.6f) && now < begunAt + 10) { walker.Face(outward); Go(goal, pace, 0.3f); return; }
                phase = Phase.Looking;
                until = now + Random.Range(3f, 8.5f);
                nextStep = now;
                walker.Stop();
            }
            if (now >= until)
            {
                goal = (goal - beatA).sqrMagnitude < (goal - beatB).sqrMagnitude ? beatB : beatA;
                phase = Phase.Going;
                begunAt = now;
                return;
            }
            Say("On watch");
            if (now < nextStep) return;
            nextStep = now + Random.Range(1.5f, 3.2f);
            Vector3 there = Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * outward;
            TurnTo(there, 3.5f);
            LookTo(Dark(there, 11), 1.6f);
            if (figure != null && Random.value < 0.22f) figure.Play(Gesture.LookAround);
            if (Random.value < 0.03f) Speech.Say(this, Of(watchwords), 0.3f);
        }

        /// Marksmen look for a spot near by from which they see over the others.
        bool Raised(King king)
        {
            float now = Time.time;
            Vector3 post = Post;
            if (now >= raisedUntil || raisedUntil > now + 60 || (post - raisedFor).sqrMagnitude > 4)
            {
                raisedFor = raised = post;
                raisedUntil = now + Random.Range(25f, 50f);
                float high = post.y + 0.35f;
                for (int i = 0; i < 7; i++)
                {
                    Vector3 at = WalkOut(post, Quaternion.Euler(0, i * 51 + Random.Range(-20f, 20f), 0) * Vector3.forward, Random.Range(1.8f, 4.5f), false);
                    if (at.y > high && Cart.Gap(at) > 1.2f) { high = at.y; raised = at; }
                }
            }
            if ((raised - post).sqrMagnitude < 0.5f) return false;
            Keep(raised, king.Heading, 0, Walker.Flat(raised - king.Position), Pace.Hurry, 0.8f, "Watching from above");
            return true;
        }

        // ---- The banner, and those who only help

        /// At the carriage on his own side of it, turned a little away from the danger. Nobody runs round the carriage for it.
        Vector3 Sheltered(King king, float off)
        {
            Vector3 mine = Walker.Flat(Post - king.Position).normalized, danger = ToDanger(king);
            if (Vector3.Dot(mine, danger) > 0.2f) mine = Vector3.RotateTowards(mine, Vector3.Dot(new Vector3(danger.z, 0, -danger.x), mine) < 0 ? new Vector3(-danger.z, 0, danger.x) : new Vector3(danger.z, 0, -danger.x), 0.8f, 0);
            return AtHull(king, mine, off);
        }

        static float rallyUntil;
        static float nextRally;

        /// He lifts the colours, and those near him take heart.
        void Rally(float now)
        {
            if (now < nextRally && nextRally < now + 60) return;
            nextRally = now + Random.Range(11f, 18f);
            rallyUntil = now + 6;
            habits[(int)duty]++;
            if (figure != null) figure.Play(Gesture.RaiseLight);
            Speech.Say(this, Of(rallying), 0.6f);
        }

        /// How long the men near the colours need for a blow, as a share of the usual.
        static float Colours(Vector3 at)
        {
            if (Plain || many[(int)Duty.Banner] == 0) return 1;
            foreach (var g in All) if (g.duty == Duty.Banner && !g.down && (g.Position - at).sqrMagnitude < 81) return Time.time < rallyUntil ? 0.8f : 0.9f;
            return 1;
        }

        // ---- At home

        Vector3 craftLook;
        int craftStroke;

        /// His own trade, for a while. False if there is no room for it just now. Hooked into GuardLeisure: Choose and Pass.
        bool Craft(float now)
        {
            var spots = CastleSpots.Instance;
            if (spots == null || figure == null || duty == Duty.Rider || idleLast == Ease.Craft || Random.value > 0.42f) return false;
            Vector3 at;
            int found = -1;
            if (duty == Duty.Torch) // from lamp to lamp
            {
                if (!NightLights.Nearest(Position + Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward * Random.Range(6f, 24f), 16, out craftLook)) return false;
                Vector3 off = Walker.Flat(Position - craftLook);
                at = craftLook + (off.sqrMagnitude > 0.1f ? off.normalized : Vector3.forward) * 1.3f;
                at.y = Position.y;
                if (!Creature.OnGround(at, 2.5f, out at)) return false;
            }
            else
            {
                var kind = duty == Duty.Axeman ? Nook.Wood : duty == Duty.Halberd ? Nook.Front : duty == Duty.Monk || duty == Duty.Drummer || duty == Duty.Hound ? Nook.Fire : duty == Duty.Alchemist ? Nook.Kitchen
                    : duty == Duty.Archer || duty == Duty.Gunner || duty == Duty.Crossbow ? Nook.Load : duty == Duty.Shield ? Nook.Dummy : Nook.Watch;
                found = spots.Find(kind, Position, 90);
                if (found < 0) return false;
                at = spots[found].at;
                craftLook = spots[found].look;
                if (duty == Duty.Halberd) // beside the way through, not in it
                {
                    Vector3 way = spots.Way(found);
                    if (Creature.OnGround(at + new Vector3(way.z, 0, -way.x) * (number % 2 == 0 ? 1.8f : -1.8f), 1.2f, out var aside)) at = aside;
                }
            }
            foreach (var g in All) if (g != this && g.idle == Ease.Craft && (g.goal - at).sqrMagnitude < 2) return false;
            if (player != null && (player.position - at).sqrMagnitude < 6) return false;
            nook = found;
            if (found >= 0) spots.Claim(found, this);
            goal = at;
            idle = Ease.Craft;
            idleStep = 0;
            idleUntil = now + 75;
            return true;
        }

        void Ply(float now)
        {
            if (idleStep == 0)
            {
                float away = Walker.Flat(goal - Position).magnitude;
                Say("Off duty");
                if (away > 0.45f && !(There && away < 1.6f))
                {
                    if (now > idleUntil) { Rouse(); return; }
                    walker.Face(Vector3.zero);
                    Go(goal, away > 40 ? 2.1f : 1.6f, 0.2f);
                    return;
                }
                idleStep = 1;
                idleBeat = now + Random.Range(0.4f, 1.4f);
                idleUntil = now + (duty == Duty.Torch ? Random.Range(7f, 11f) : Random.Range(24f, 60f));
                craftStroke = figure.Strokes;
            }
            walker.Stop();
            walker.Face(craftLook - Position);
            if (player != null && (duty == Duty.Axeman || Marksman) && (player.position - Position).sqrMagnitude < 5) idleUntil = Mathf.Min(idleUntil, now + 1.5f); // the commander needs the place
            if (duty == Duty.Axeman && figure.Strokes != craftStroke) { craftStroke = figure.Strokes; if (Heard(28)) Sounds.Play(Noise.WoodHit, craftLook + Vector3.up * 0.6f, 0.4f); }
            if (duty == Duty.Drummer && now < nextRoll) { if (now >= nextTap) { nextTap = now + march[beat++ % march.Length]; if (Heard(30)) Tap(0.4f); } return; }
            if (now < idleBeat) return;
            PlyOnce(now);
        }

        void PlyOnce(float now)
        {
            float r = Random.value;
            idleBeat = now + Random.Range(3.5f, 7f);
            switch (duty)
            {
                case Duty.Torch:
                    Say("Tending the lamps");
                    figure.LookAt(craftLook + Vector3.up * 2);
                    figure.Play(Gesture.RaiseLight);
                    NightLights.Relight(craftLook, 4);
                    if (Heard(20)) Sound(Noise.FireUp, 1.2f, 0.25f);
                    break;
                case Duty.Axeman:
                    Say("Chopping wood");
                    if (r < 0.8f) figure.Work(Gesture.Chop); else figure.Rest();
                    break;
                case Duty.Halberd: Say("Guarding the gate"); figure.LookAhead(); figure.Play(r < 0.6f ? Gesture.LookAround : Gesture.Salute); break;
                case Duty.Monk: Say("Praying"); figure.Work(Gesture.Pray); if (r < 0.2f && Heard(20)) Sound(Noise.Chime, 0.2f, 0.2f); break;
                case Duty.Drummer: Say("Drumming by the fire"); beat = 0; nextRoll = now + Random.Range(6f, 12f); idleBeat = nextRoll + Random.Range(3f, 8f); break;
                case Duty.Hound: Say("With his hound"); if (r < 0.6f) figure.Play(Gesture.Kneel); else figure.Play(Gesture.Beckon); if (r < 0.3f && Heard(25)) Sound(Noise.Bark, 1, 0.35f); break;
                case Duty.Alchemist: Say("Brewing"); figure.Work(Gesture.Stir); if (r < 0.6f) Brew(); break;
                case Duty.Shield: Say("Shield drill"); figure.Play(Gesture.Block); idleBeat = now + Random.Range(1.4f, 3); if (Heard(20)) Sound(Noise.ShieldBlock, 0.15f, 0.25f); break;
                case Duty.Archer: Say("Counting arrows"); figure.Play(Gesture.Take); break;
                case Duty.Gunner: case Duty.Crossbow: Say(duty == Duty.Gunner ? "Cleaning his gun" : "Greasing his crossbow"); figure.Play(Gesture.Reload); if (Heard(16)) Sound(Noise.GunLoad, 0.8f, 0.25f); break;
                case Duty.Banner: Say("Airing the colours"); figure.LookAhead(); figure.Play(r < 0.6f ? Gesture.RaiseLight : Gesture.Salute); break;
                default: // outer guards and scouts keep their eyes open here too
                    Say("On watch");
                    figure.LookAhead();
                    figure.Play(duty == Duty.Scout && r < 0.4f ? Gesture.Point : Gesture.LookAround);
                    if (r > 0.85f) Speech.Say(this, Of(watchwords), 0.3f);
                    break;
            }
        }
    }
}
