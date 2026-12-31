using UnityEngine;

namespace ProtectTheKing
{
    /// How each kind hunts.
    public sealed partial class Creature
    {
        enum Act { Wait, Rouse, Close, Strike, Scatter, Skulk, Watch, Slip, Gone, Peek, Lure, Trail, Idle, Suspect, Advance, Prowl, Ready, Charge }
        /// Whom it likes best.
        enum Taste { Anyone, King, Commander, Fire, Lonely, Weak }
        /// How a wraith comes this time.
        enum Visit { Beside, Afar, Around, Mock }

        Act act;
        float actUntil, hunted, waited, gazed, cameAt; // hunted: since it lies in wait; waited: since the others sprang
        int side = 1, visits, bites; // bites: left before it scatters
        float wild = 1; // how eager it is, see Nature.fury
        bool cried, raging;
        Hiding hiding;
        Taste taste;
        Visit visit;
        float brisk = 1, nerve, riseAt, groanAt; // brisk: its own speed; nerve: the part of the pack that must fall before it runs
        int blows, rises;

        float Rush => Mathf.Min(5, Self.rush * brisk * (raging ? 1.2f : 1)); // never faster than an eye and a gun can follow
        float Pace => Self.pace * brisk;
        Vector3 drift, wish; // of the wraith
        float floor;

        void Begin(Act next, float seconds) { act = next; actUntil = Time.time + seconds; }

        /// How each kind waits before it comes.
        void Settle()
        {
            cried = raging = false;
            wild = Self.fury * Random.Range(0.8f, 1.25f); // no two are the same
            bites = Random.Range(1, 4) + (wild > 1.4f ? 1 : 0);
            blows = rises = 0;
            riseAt = 0;
            brisk = Random.Range(0.9f, 1.1f);
            nerve = Random.Range(0.45f, 0.85f);
            taste = (Taste)Random.Range(0, 6);
            groanAt = Time.time + Random.Range(2f, 9f);
            hunted = waited = gazed = 0;
            side = Random.value < 0.5f ? -1 : 1;
            drift = wish = Vector3.zero;
            floor = Position.y;
            pauseAt = Time.time + Random.Range(1f, 3f);
            pause = 0;
            sector = Random.Range(-65f, 65f);
            Threat.Open = Kind != Kind.Wraith;
            Begin(Act.Wait, 0);
            if (hiding == Hiding.Camp) { visits = Random.Range(3, 6); if (Kind == Kind.Zombie) { LieDown(); body.Hide(false); } MoveIn(); return; }
            if (Kind == Kind.Stalker)
            {
                State = CreatureState.Stalking;
                body.SetEyes(false);
                Begin(Act.Slip, Random.Range(1f, 4f));
                return;
            }
            if (Kind == Kind.Zombie) { LieDown(); return; }
            body.Hide(true);
            body.SetEyes(false);
            if (Kind != Kind.Wraith) return;
            State = CreatureState.Stalking;
            visits = Random.Range(3, 6);
            Begin(Act.Gone, Random.Range(2f, 5f));
        }

        /// Comes out of its hiding place.
        void Rise()
        {
            State = CreatureState.Attacking;
            Threat.Open = true;
            body.Mood = CreatureMood.Hunt;
            body.SetEyes(true);
            body.Flare(1.4f);
            if (IsChampion)
            {
                Begin(Kind == Kind.Rootfiend || Kind == Kind.Zombie || Kind == Kind.Wraith ? Act.Close : Act.Advance, 9);
                cameAt = Time.time; floor = Position.y; visit = Visit.Afar;
                if (Kind == Kind.Rootfiend) { body.Play(CreatureMove.Emerge); busyUntil = Time.time + body.Length(CreatureMove.Emerge) * 0.7f; }
                Roar();
                return;
            }
            if (Kind == Kind.Stalker || Kind != Kind.Rootfiend && (hiding == Hiding.Fog || hiding == Hiding.Trail || hiding == Hiding.Camp)) // a tree always has to wake up first
            {
                // On its feet already.
                body.Behave(Manner.None);
                manner = Manner.None;
                if (Kind == Kind.Wraith) { cameAt = Time.time; visit = Visit.Afar; floor = Position.y; drift = wish = Vector3.zero; Begin(Act.Close, 12); }
                else Begin(Kind == Kind.Zombie ? Act.Close : Act.Advance, 9);
                if (Random.value < 0.6f) Cry(calls, 1.3f);
                return;
            }
            body.Play(CreatureMove.Emerge);
            busyUntil = Time.time + body.Length(CreatureMove.Emerge) * (Kind == Kind.Wraith ? 0.4f : 0.7f);
            if (Kind != Kind.Crawler || Random.value < 0.4f) Cry(calls);
            if (Kind == Kind.Zombie && body.Buried) GraveEarth.Burst(Position, body);
            Begin(Kind == Kind.Crawler ? Act.Advance : Act.Close, 9);
            if (Kind == Kind.Crawler && band != null && band.size > 2 && band.lure == null && Random.value < 0.6f) { band.lure = this; Begin(Act.Lure, Random.Range(5f, 9f)); }
        }

        /// What a blow does to it, besides the wound.
        void Suffer(Vector3 from)
        {
            if (Shrugs()) return;
            switch (Kind)
            {
                case var _ when IsChampion:
                    if (pain < full * 0.1f || landsAt > 0 || Time.time < openUntil) break;
                    Flinch(0.8f);
                    break;
                case Kind.Crawler:
                    if (landsAt > 0 && Random.value < 0.6f) break; // bites all the same
                    if (!raging && nerve < 0.6f && Threat.Health < full * 0.5f) { raging = true; Cry(attacks, 1.3f); if (!bound) prey = Life.Nearest(from, 4) ?? prey; Begin(Act.Ready, 0.5f); break; } // goes for whoever did that
                    if (bound && !hit.mine && Random.value < 0.6f) break; // on through the guards
                    Flinch(0.4f);
                    if (raging) break;
                    if (act == Act.Charge && Random.value < 0.5f) break;
                    goal = Away(from, Random.Range(6f, 9f), 60);
                    Begin(Act.Scatter, Random.Range(1.2f, 2.2f));
                    break;
                case Kind.Stalker:
                    if (!raging && Threat.Health < full * 0.35f)
                    {
                        raging = true;
                        landsAt = 0;
                        body.Play(CreatureMove.Scream);
                        busyUntil = Time.time + body.Length(CreatureMove.Scream) * 0.8f;
                        Cry(calls, 1.5f);
                        Begin(Act.Ready, 1);
                    }
                    else if (pain > (raging ? 130 : 70)) { Flinch(0.6f); if (!raging) Retreat(from); }
                    break;
                case Kind.Rootfiend:
                    if (!raging && Threat.Health < full * 0.4f) { raging = true; body.Play(CreatureMove.Scream); busyUntil = Time.time + body.Length(CreatureMove.Scream) * 0.8f; landsAt = 0; Cry(calls, 1.5f); }
                    else if (pain > 150 && landsAt == 0) { LetWheel(); Flinch(0.7f); }
                    break;
                case Kind.Zombie:
                    if (pain > full * (body.Variant % 5 == 2 ? 0.45f : 0.25f) * (hit.mine ? 1 : bound ? 3 : 1.7f) && // who has sworn to get the king walks on through the guards
                         (landsAt == 0 || Random.value < 0.4f)) Flinch(0.8f);
                    break;
                default:
                    // Finishes its blow first, and does not go before it has struck, unless it is hurt badly.
                    if (landsAt == 0 && pain > full * (struckAt > cameAt ? 0.25f : 0.55f)) Fade(Random.Range(2f, 4.5f));
                    break;
            }
        }

        // ---- Crawler: low and fast from several sides, a bite, back into the dark, and again

        void Crawl(King king, float now)
        {
            if (State == CreatureState.Hidden)
            {
                if (Discovered(5, 1.6f)) Reveal();
                else if (act == Act.Wait && band.sprung) Begin(Act.Rouse, Random.Range(0f, 0.7f) + Mathf.Max(0, 20 - Walker.Flat(king.Position - Position).magnitude) / Self.rush // those further away set out first
                    + (band.size > 4 && Random.value < 0.35f ? Random.Range(4f, 8f) : 0)); // some come later
                else if (act == Act.Rouse && now >= actUntil) Rise();
                return;
            }
            int left = band.size - band.lost;
            if (!raging && !IsChampion && ((band.size > 2 && band.lost >= band.size * nerve) || (band.lost > 0 && left == 1 && Threat.Health < full * 0.6f))) { Flee(); return; }

            switch (act)
            {
                case Act.Strike:
                    if (bound && prey != quarry) prey = Choose(king); // he was only in the way
                    if ((raging || --bites > 0) && prey != null && prey.Standing) { Begin(Act.Charge, 2.5f); return; }
                    if (bound && prey == quarry && Random.value < 0.6f) { Begin(Act.Charge, 2.5f); return; } // at the carriage it does not let go so soon
                    Vector3 from = prey != null ? prey.Position : king.Position;
                    goal = Away(from, Random.Range(6.5f, 9f), 55);
                    Begin(Act.Scatter, Random.Range(1.8f, 3f) / wild);
                    break;
                case Act.Lure:
                    Tease(king, now);
                    break;
                default:
                    Hunt(king, now, 6.8f);
                    break;
            }
        }

        /// Shows itself on one side, hisses, runs to and fro, and never comes near enough. All look at it, and the others come from behind them.
        void Tease(King king, float now)
        {
            var eye = Ambushes.Eye;
            Vector3 watched = eye != null ? eye.position : king.Position;
            if (now > actUntil || band.size - band.lost < 2 || Life.Nearest(Position, 3) != null) { Begin(Act.Prowl, 1); return; }
            body.LookAt(watched);
            if (now > groanAt) { groanAt = now + Random.Range(1.6f, 3.2f); Cry(calls, 1.2f); if (Random.value < 0.5f) { walker.Stop(); body.Play(CreatureMove.Scream); busyUntil = now + body.Length(CreatureMove.Scream) * 0.7f; side = -side; return; } }
            Vector3 outward = Walker.Flat(Position - watched).normalized;
            goal = watched + Quaternion.Euler(0, side * 28, 0) * outward * 9;
            walker.GoTo(goal, Rush * 0.55f, 0.5f);
            if (Blocked(now)) side = -side;
        }

        // ---- How beasts come: out of the dark at a walk, stopping and swaying, then round their victim, and one after the other a cry and a charge

        float pauseAt, pause, sector; // sector: from which side of its victim it likes to come, so that they spread
        bool feint;

        void Hunt(King king, float now, float ring)
        {
            // It does not play with them for ever, and is not lured away from him.
            float bold = Mathf.Clamp01((now - metAt - 8) / 18);
            if (!bound && !raids && bold > 0 && prey != null && prey.Who == Who.Guard && Walker.Flat(king.Position - Position).sqrMagnitude > 24 * 24) { quarry = king.GetComponent<Life>(); aim = Quarry.King; prey = null; }
            if (act == Act.Scatter)
            {
                walker.GoTo(goal, Rush * 0.8f, 0.8f);
                if (now < actUntil && !walker.Arrived) return;
                side = -side;
                if (Random.value < 0.35f) taste = (Taste)Random.Range(0, 6);
                prey = Choose(king);
                bites = Random.Range(1, 3);
                Begin(Act.Prowl, Random.Range(1.5f, raging ? 2.5f : 5) * (1 - 0.7f * bold) / wild);
            }
            if (prey == null || !prey.Standing || act == Act.Advance && now > actUntil) { prey = Choose(king); if (act == Act.Advance) actUntil = now + 5; }
            if (prey == null) { Flee(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float away = Mathf.Max(0.1f, to.magnitude), gap = Gap(prey, away), breast = Kind == Kind.Stalker ? 1.4f : 1.2f;
            Vector3 back = -to / away;
            body.LookAt(prey.Position + Vector3.up * breast);
            if (act != Act.Charge && act != Act.Ready && now > struckAt + (bound ? 7.5f : 1.5f))
            {
                // Whoever comes to it gets what he came for. One that wants the king only strikes who stands in its way.
                var close = bound ? InTheWay(prey, Reach * 1.05f) : Life.Nearest(Position, Reach * 1.05f);
                if (close != null) { var before = prey; prey = close; if (MayStrike()) { Strike(Pick(0)); return; } prey = before; }
            }
            switch (act)
            {
                case Act.Prowl:
                    if (gap > ring * 1.9f) { Begin(Act.Advance, 5); break; }
                    if (now >= actUntil)
                    {
                        if (MayCharge(king))
                        {
                            feint = !raging && Random.value < 0.18f;
                            float cry = body.Length(CreatureMove.Scream);
                            Begin(Act.Ready, Mathf.Min(cry * 0.8f, raging ? 0.6f : Random.Range(0.7f, 1.15f)));
                            body.Play(CreatureMove.Scream);
                            Cry(attacks, 1.4f);
                            walker.Stop();
                            break;
                        }
                        Begin(Act.Prowl, Random.Range(0.6f, 2));
                        if (Random.value < 0.4f) side = -side;
                        if (Random.value < 0.35f) Cry(calls);
                    }
                    if (now < pauseAt + pause && now > pauseAt) { walker.Stop(); walker.Face(to); return; }
                    if (now > pauseAt + pause) { pauseAt = now + Random.Range(1.5f, 4); pause = Random.Range(0.4f, 1.1f); }
                    goal = prey.Position + Quaternion.Euler(0, side * 32, 0) * back * (ring + (away - gap));
                    walker.GoTo(goal, Pace * 1.15f, 0.5f);
                    if (Blocked(now)) side = -side;
                    break;
                case Act.Ready:
                    walker.Stop();
                    walker.Face(to);
                    if (now >= actUntil) Begin(Act.Charge, 4);
                    break;
                case Act.Charge:
                    // A charge that is none: it breaks off before them, and everybody has already struck or ducked.
                    if (feint && gap < 4) { feint = false; goal = Away(prey.Position, Random.Range(7f, 9f), 40); Begin(Act.Scatter, Random.Range(1.2f, 2f)); break; }
                    float leaps = Kind == Kind.Stalker ? 5.2f : 4.2f;
                    if (gap > leaps - 1.2f && gap < leaps && Random.value < 0.22f && MayStrike()) { Strike(CreatureMove.Long); break; }
                    if (gap < Reach + 0.9f && Climbs()) { Jump(Cart.Instance, Vector3.zero); break; }
                    if (gap < Reach + 0.6f && MayStrike()) { Strike(Pick(gap)); break; }
                    if (now > actUntil) { goal = Away(prey.Position, ring, 50); Begin(Act.Scatter, 2); break; }
                    walker.GoTo(Before(prey, to, away, 1.2f), Rush, 0.3f);
                    Doubt(now);
                    break;
                default:
                    if (gap < ring) { Begin(Act.Prowl, Random.Range(1.2f, 4) * (bound ? 0.25f : 1)); if (Random.value < 0.6f) Cry(calls, 1.2f); break; }
                    bool far = away > Ambushes.Ring * 1.35f;
                    if (!far && now > pauseAt)
                    {
                        if (now < pauseAt + pause) { walker.Stop(); walker.Face(to); return; }
                        pauseAt = now + Random.Range(1.8f, 4.5f);
                        pause = Random.Range(0.4f, 1.3f);
                        if (Random.value < 0.35f) Cry(calls, 1.1f);
                    }
                    goal = prey.Position + Quaternion.Euler(0, sector * Mathf.Clamp01(away / 20), 0) * back * (ring * 0.85f + (away - gap));
                    walker.GoTo(goal, far ? Rush * 0.8f : Pace, 0.5f);
                    Doubt(now);
                    break;
            }
        }

        /// Two at once, three towards the end of the way. The others wait for their turn, and that is what makes them frightening.
        bool MayCharge(King king)
        {
            int busy = 0;
            foreach (var other in All)
                if (other != this && other.State == CreatureState.Attacking && (other.Kind == Kind.Crawler || other.Kind == Kind.Stalker) && (other.act == Act.Ready || other.act == Act.Charge || other.act == Act.Strike)) busy++;
            return busy < (king.Progress > 0.6f || bound ? 3 : 2);
        }

        // ---- Stalker: eyes at the edge of the fog, gone when somebody looks, then it charges

        void Stalk(King king, float now)
        {
            if (State == CreatureState.Stalking) { Follow(king, now); return; }
            if (act == Act.Strike)
            {
                if (bound && prey != quarry) prey = Choose(king);
                if ((raging || bound) && Random.value < 0.5f && prey != null) { Begin(Act.Charge, 3); return; }
                Retreat(prey != null ? prey.Position : king.Position);
                if (!raging && !IsChampion && home == null && Random.value < 0.15f) Vanish(king);
                return;
            }
            Hunt(king, now, 8.2f);
        }

        void Retreat(Vector3 from)
        {
            goal = Away(from, Random.Range(8f, 11f), 50);
            Begin(Act.Scatter, Random.Range(1.8f, 3));
        }

        /// Back into the fog, as if it had never been there. It takes its time before it comes again.
        void Vanish(King king)
        {
            Vector3 from = Ambushes.Eye != null ? Ambushes.Eye.position : king.Position;
            goal = Away(from, Ambushes.Ring * 1.3f, 40);
            State = CreatureState.Stalking;
            Threat.Hidden = true;
            cried = false;
            hunted = 0;
            waited = 0;
            band.patience = Random.Range(7f, 15f);
            band.later = Mathf.Max(band.later, Random.Range(6f, 12f));
            body.Mood = CreatureMood.Lurk;
            body.SetEyes(false);
            Begin(Act.Slip, Random.Range(3f, 5f));
        }

        void Follow(King king, float now)
        {
            hunted += Beat;
            if (band.sprung) waited += Beat;
            if (hunted > band.patience || waited > band.later)
            {
                prey = Choose(king);
                Rise();
                return;
            }
            var eye = Ambushes.Eye;
            Vector3 watched = eye != null ? eye.position : king.Position;
            if (act == Act.Watch)
            {
                body.LookAt(watched);
                walker.Face(watched - Position);
                bool looked = Ambushes.Looks(Position + Vector3.up * 2);
                gazed = Mathf.Max(0, gazed + (looked ? Beat : -Beat));
                if (gazed > 0.7f || Life.Nearest(Position, 9) != null)
                {
                    // Gone. Nobody will believe that there was something, and it comes sooner.
                    gazed = 0;
                    band.patience -= 4;
                    body.SetEyes(false);
                    side = -side;
                    goal = Away(watched, Ambushes.Ring * 1.4f, 35);
                    Begin(Act.Slip, Random.Range(3f, 6f));
                }
                else if (now > actUntil || (Position - watched).magnitude > Ambushes.Ring * 1.5f)
                {
                    goal = Vantage(king, watched);
                    body.SetEyes(Random.value < 0.4f);
                    if (Random.value < 0.25f) Sounds.Play(Noise.TwigSnap, Position);
                    Begin(Act.Slip, 9);
                }
                return;
            }
            // On its way from one place to the next. Where nobody sees it, it is simply there.
            bool seen = Ambushes.InView(Position, 1.5f);
            if (!seen) body.SetEyes(false);
            if (!seen && now > actUntil - 5 && !Ambushes.InView(goal, 1.5f) && (goal - Position).sqrMagnitude > 100) Lift(goal);
            walker.GoTo(goal, Mathf.Max(Pace, king.Velocity.magnitude * 1.5f + 1), 0.8f);
            if (!walker.Arrived && now < actUntil && !Blocked(now)) return;
            if ((Position - watched).magnitude > Ambushes.Ring * 1.4f) { goal = Vantage(king, watched); Begin(Act.Slip, 7); return; }
            walker.Stop();
            body.SetEyes(true);
            Begin(Act.Watch, Random.Range(2.5f, 7f));
        }

        void Lift(Vector3 to)
        {
            walker.Lie(true);
            transform.position = to;
            walker.Lie(false);
        }

        /// A place at the edge of the fog, more in the corner of the commander's eye than before it, best beside a trunk or a rock.
        Vector3 Vantage(King king, Vector3 watched)
        {
            Vector3 way = Ambushes.Eye != null ? Walker.Flat(Ambushes.Eye.forward).normalized : king.Heading, best = Position, centre = watched + king.Velocity * 4;
            float most = float.MinValue;
            for (int i = 0; i < 6; i++)
            {
                float angle = side * Random.Range(22f, 85f) * (Random.value < 0.25f ? -1 : 1);
                if (!OnGround(centre + Quaternion.Euler(0, angle, 0) * way * (Ambushes.Ring * Random.Range(0.85f, 1.15f)), 3, out var place)) continue;
                if (Life.Nearest(place, 10) != null) continue;
                float open = UnityEngine.AI.NavMesh.FindClosestEdge(place, out var edge, UnityEngine.AI.NavMesh.AllAreas) ? edge.distance : 3, worth = Random.value - Mathf.Min(open, 3);
                if (worth > most) { most = worth; best = place; }
            }
            return best;
        }

        // ---- Rootfiend: a dead tree, until the king has nearly passed

        void Root(King king, float away, float now)
        {
            if (State == CreatureState.Hidden)
            {
                if (home != null && !band.sprung && now > noiseAt) { noiseAt = now + Random.Range(12f, 30f); Sounds.Play(Noise.TwigSnap, body.Head, 0.6f); } // dead wood that creaks without wind
                float passed = Vector3.Dot(king.Position - Position, king.Heading);
                if (act == Act.Wait)
                {
                    if (away < 14 && passed > seed * 0.07f - 2) Begin(Act.Rouse, 0); // some of them only behind his back
                    else if (band.sprung && (away < 15 || Life.Nearest(Position, 13) != null)) Begin(Act.Rouse, Random.Range(0.5f, 5f));
                    else if (Random.value < 0.06f && Life.Nearest(Position, 2) != null) Begin(Act.Rouse, 0);
                }
                else if (now >= actUntil) { prey = Choose(king); band.sprung = true; Rise(); }
                return;
            }
            if (away > 40 && Life.Nearest(Position, 20) == null) { Flee(); return; }
            if (act == Act.Strike)
            {
                prey = Choose(king);
                if (!raging && blows > 1 && Random.value < 0.18f) { Begin(Act.Watch, Random.Range(2.5f, 5f)); body.SetEyes(false); body.LookAhead(); }
                else Begin(Act.Skulk, raging ? Random.Range(0.1f, 0.6f) : Random.Range(0.7f, 1.8f) / wild);
            }
            if (act == Act.Watch)
            {
                // Stands as if it were only a tree after all.
                walker.Stop();
                if (now < actUntil && (pain < 40 || now < struckAt + 2.5f)) return;
                body.SetEyes(true);
                Cry(calls);
                Begin(Act.Close, 9);
            }
            if (prey == null || !prey.Standing) prey = Choose(king);
            if (prey == null) { Flee(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float gap = to.magnitude;
            body.LookAt(prey.Position + Vector3.up * 1.4f);
            if (act == Act.Skulk && now < actUntil) { walker.Stop(); walker.Face(to); return; }
            if (Gap(prey, gap) >= Reach * 0.9f && now > struckAt + 3 && InTheWay(prey, Reach * 0.8f) is Life block) { prey = block; to = Walker.Flat(prey.Position - Position); gap = to.magnitude; }
            if (Gap(prey, gap) < Reach * 0.9f)
            {
                walker.Stop();
                walker.Face(to);
                if (Vector3.Dot(transform.forward, to) > 0.75f * gap) Strike(Pick(gap));
                return;
            }
            // Too slow for those who keep away from it: then earth and stones fly.
            if (gap > 5.5f && gap < 15 && now > stoneAt && !Walled(prey) && MayStrike()) { stoneAt = now + Random.Range(7f, 15f); Strike(CreatureMove.Hurl); return; }
            goal = Before(prey, to, gap, 1.8f);
            walker.GoTo(goal, gap > 12 || raging ? Rush : Pace, 0.4f);
            Doubt(now);
        }

        int Crowd()
        {
            int near = 0;
            foreach (var life in Life.All) if (life.Standing && (life.Position - Position).sqrMagnitude < Reach * Reach) near++;
            return near;
        }

        // ---- Wraith: the lights die, and it is there

        void Haunt(King king, float now)
        {
            if (act == Act.Gone)
            {
                if (now < actUntil) return;
                prey = Choose(king);
                if (prey == null || !Appear(king)) Begin(Act.Gone, 1.5f);
                return;
            }
            if (prey == null || !prey.Standing) prey = Choose(king);
            if (prey == null || now > actUntil) { Fade(Random.Range(2.5f, 7f)); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float away = Mathf.Max(to.magnitude, 0.01f);
            body.LookAt(prey.Position + Vector3.up * 1.5f);
            if (visit == Visit.Mock && now > cameAt + 1.6f) { Fade(Random.Range(1f, 2.5f)); return; } // only to be seen
            bool near = Gap(prey, away) < 1.7f; // her arms are no longer than that
            if (visit == Visit.Around && now < cameAt + 3.2f && landsAt == 0)
            {
                wish = Quaternion.Euler(0, side * 78, 0) * to / away * (Self.rush * 0.9f) + to / away * ((away - 3.2f) * 1.4f);
                if (OnGround(Position, 1.5f, out var below)) floor = below.y;
                return;
            }
            if (near && now - struckAt > (raging ? 0.5f : 1.1f / wild)) { Strike(Pick(away)); wish = Vector3.zero; return; }
            wish = near ? Vector3.zero : to / away * (away > 11 || away < 4 ? Rush : Pace);
            if (OnGround(Position, 1.5f, out var ground)) floor = ground.y;
            // It passes over logs and between trunks, but not through houses and rocks.
            if (wish != Vector3.zero && Physics.Raycast(Position + Vector3.up * 1.2f, wish, out var hit, 2, ~0, QueryTriggerInteraction.Ignore) && Solid(hit))
            {
                wish = Vector3.ProjectOnPlane(wish, Walker.Flat(hit.normal).normalized);
                if (wish.sqrMagnitude < 1) Fade(Random.Range(1f, 2.5f));
            }
        }

        static bool Solid(RaycastHit hit)
        {
            if (hit.collider is CharacterController || hit.collider is TerrainCollider || hit.collider.GetComponentInParent<Life>() != null) return false;
            var size = hit.collider.bounds.extents;
            return Mathf.Min(size.x, size.z) > 1;
        }

        /// Behind the commander, among the guards beside the king, or beside someone who is alone.
        bool Appear(King king)
        {
            var eye = Ambushes.Eye;
            Vector3 from = prey.Position, way = -prey.transform.forward;
            float chance = Random.value;
            if (chance < 0.4f && eye != null) { from = eye.position + Vector3.down * 1.7f; way = -eye.forward; }
            else if (chance < 0.7f) { from = king.Position; way = Quaternion.Euler(0, Random.Range(-80f, 80f), 0) * -king.Heading; }
            way = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * Walker.Flat(way).normalized;
            float dice = Random.value;
            visit = dice < 0.12f ? Visit.Beside : dice < 0.6f ? Visit.Afar : dice < 0.86f || visits < 2 ? Visit.Around : Visit.Mock;
            if (visit != Visit.Beside) way = Quaternion.Euler(0, Random.Range(-65f, 65f), 0) * -way; // before their eyes, and it comes slowly
            if (!OnGround(from + way * (visit == Visit.Afar ? Random.Range(8f, 11.5f) : visit == Visit.Beside ? Random.Range(3.4f, 4.6f) : Random.Range(5.5f, 8f)), 2.8f, out var place)) return false; // on slopes too

            if (visit == Visit.Beside && !bound) prey = Life.Nearest(place, 5) ?? prey; // whoever is right there
            transform.SetPositionAndRotation(place, Quaternion.LookRotation(Walker.Flat(prey.Position - place) + Vector3.forward * 0.01f));
            floor = place.y;
            drift = wish = Vector3.zero;
            pain = 0;
            cameAt = Time.time;
            float stays = Random.Range(10f, 15f);
            NightLights.Snuff(place, 14, stays + 1);
            Sounds.Play(Noise.LightsDie, place);
            band.sprung = true;
            Rise();
            Begin(Act.Close, stays);
            return true;
        }

        /// Thins out, and comes again from somewhere else, unless it has had enough.
        void Fade(float seconds)
        {
            landsAt = busyUntil = pain = feignAt = 0;
            wish = Vector3.zero;
            Threat.Hidden = true;
            Threat.Open = false;
            body.SetEyes(false);
            if (--visits <= 0) { Flee(); return; }
            State = CreatureState.Stalking;
            body.Hide(true, 0.9f);
            if (Random.value < 0.6f) Sounds.Play(Noise.Whisper, Ambushes.Eye != null ? Ambushes.Eye.position - Ambushes.Eye.forward * 2 : Position);
            Begin(Act.Gone, seconds + 0.6f);
        }

        void Glide(float dt)
        {
            if (State != CreatureState.Attacking && State != CreatureState.Fleeing) return;
            drift = Vector3.MoveTowards(drift, wish, Self.acceleration * dt);
            Vector3 place = Position + (drift + elbow) * dt;
            place.y = Mathf.Lerp(place.y, floor, 1 - Mathf.Exp(-3 * dt));
            transform.position = place;
            if (prey == null) return;
            Vector3 way = Walker.Flat(prey.Position - place);
            if (way.sqrMagnitude > 0.01f && !(committed && landsAt > 0) && Time.time > openUntil) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-Self.turning * dt));
        }
    }
}
