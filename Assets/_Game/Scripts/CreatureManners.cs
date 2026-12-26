using UnityEngine;

namespace ProtectTheKing
{
    /// How each kind hunts.
    public sealed partial class Creature
    {
        enum Act { Wait, Rouse, Close, Strike, Scatter, Skulk, Watch, Slip, Back, Circle, Gone, Peek, Feint, Lure, Pass, Trail }
        /// Whom it likes best.
        enum Taste { Anyone, King, Commander, Fire, Lonely, Weak }
        /// How a wraith comes this time.
        enum Visit { Beside, Afar, Around, Mock }

        Act act;
        float actUntil, hunted, waited, gazed, cameAt; // hunted: since it lies in wait; waited: since the others sprang
        int side = 1, visits, bites; // bites: left before it scatters
        bool cried, raging;
        Lair lair;
        Taste taste;
        Visit visit;
        float brisk = 1, nerve, lunge, riseAt, groanAt; // brisk: its own speed; nerve: the part of the pack that must fall before it runs; lunge: speed of the leap it is in
        int blows, rises;

        float Rush => Self.rush * brisk * (raging ? 1.2f : 1);
        float Pace => Self.pace * brisk;
        Vector3 drift, wish; // of the wraith
        float floor;

        void Begin(Act next, float seconds) { act = next; actUntil = Time.time + seconds; }

        /// How each kind waits before it comes.
        void Settle()
        {
            cried = raging = false;
            bites = Random.Range(1, 4);
            blows = rises = 0;
            lunge = riseAt = 0;
            brisk = Random.Range(0.9f, 1.1f);
            nerve = Random.Range(0.45f, 0.85f);
            taste = (Taste)Random.Range(0, 6);
            groanAt = Time.time + Random.Range(2f, 9f);
            hunted = waited = gazed = 0;
            side = Random.value < 0.5f ? -1 : 1;
            drift = wish = Vector3.zero;
            floor = Position.y;
            Begin(Act.Wait, 0);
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
            body.Mood = CreatureMood.Hunt;
            body.SetEyes(true);
            if (Kind == Kind.Stalker || Kind == Kind.Zombie && (lair == Lair.Fog || lair == Lair.Trail)) { Begin(Act.Close, 9); return; } // on its feet already
            body.Play(CreatureMove.Emerge);
            busyUntil = Time.time + body.Length(CreatureMove.Emerge) * (Kind == Kind.Wraith ? 0.4f : 0.7f);
            if (Kind != Kind.Crawler || Random.value < 0.4f) Cry(calls);
            if (Kind == Kind.Zombie && body.Buried) GraveEarth.Burst(Position, body);
            Begin(Act.Close, 9);
            if (Kind == Kind.Crawler && band != null && band.size > 2 && band.lure == null && Random.value < 0.6f) { band.lure = this; Begin(Act.Lure, Random.Range(5f, 9f)); }
        }

        /// What a blow does to it, besides the wound.
        void Suffer(Vector3 from)
        {
            switch (Kind)
            {
                case Kind.Crawler:
                    if (landsAt > 0 && Random.value < 0.6f) break; // bites all the same
                    if (!raging && nerve < 0.6f && Threat.Health < full * 0.5f) { raging = true; Cry(attacks, 1.3f); prey = Life.Nearest(from, 4) ?? prey; Begin(Act.Close, 6); break; } // goes for whoever did that
                    Flinch(0.4f);
                    if (raging) break;
                    if (bites > 0 && Random.value < 0.4f) break;
                    goal = Away(from, Random.Range(8f, 14f), 80);
                    Begin(Act.Scatter, Random.Range(1.2f, 2.6f));
                    break;
                case Kind.Stalker:
                    if (!raging && Threat.Health < full * 0.35f)
                    {
                        raging = true;
                        landsAt = 0;
                        body.Play(CreatureMove.Scream);
                        busyUntil = Time.time + body.Length(CreatureMove.Scream) * 0.8f;
                        Cry(calls, 1.5f);
                        Begin(Act.Close, 9);
                    }
                    else if (pain > (raging ? 130 : 70)) { Flinch(0.6f); if (!raging) Retreat(from); }
                    break;
                case Kind.Rootfiend:
                    if (!raging && Threat.Health < full * 0.4f) { raging = true; body.Play(CreatureMove.Scream); busyUntil = Time.time + body.Length(CreatureMove.Scream) * 0.8f; landsAt = 0; Cry(calls, 1.5f); }
                    else if (pain > 150 && landsAt == 0) Flinch(0.7f);
                    break;
                case Kind.Zombie:
                    if (pain > full * (body.Variant % 5 == 2 ? 0.45f : 0.25f) && (landsAt == 0 || Random.value < 0.4f)) Flinch(0.8f);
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
            if (!raging && ((band.size > 2 && band.lost >= band.size * nerve) || (band.lost > 0 && left == 1 && Threat.Health < full * 0.6f))) { Flee(); return; }

            switch (act)
            {
                case Act.Strike:
                    if (raging || --bites > 0) { Begin(Act.Close, 3); return; }
                    goal = Away(king.Position, Random.Range(11f, 17f), 75);
                    Begin(Act.Scatter, Random.Range(2.2f, 3.6f));
                    break;
                case Act.Scatter:
                    walker.GoTo(goal, Rush * 1.1f, 0.8f);
                    if (now < actUntil && !walker.Arrived) return;
                    walker.Stop();
                    if (!Noticed()) { Threat.Hidden = true; body.SetEyes(Random.value < 0.5f); }
                    prey = Choose(king);
                    if (prey != null) { walker.Face(prey.Position - Position); body.LookAt(prey.Position + Vector3.up * 1.2f); }
                    side = -side;
                    Begin(Act.Skulk, Random.value < 0.3f ? Random.Range(3.5f, 7f) : Random.Range(0.3f, 2.5f)); // now and then one waits so long that they forget it
                    break;
                case Act.Lure:
                    Tease(king, now);
                    break;
                case Act.Feint:
                    // It hissed and jumped, and was gone before the blow came.
                    goal = Away(prey != null ? prey.Position : king.Position, Random.Range(7f, 11f), 100);
                    Begin(Act.Scatter, Random.Range(0.8f, 1.8f));
                    break;
                case Act.Skulk:
                    if (now < actUntil) return;
                    if (Random.value < 0.3f) Sounds.Play(Noise.Rustle, Position);
                    bites = Random.Range(1, 4);
                    if (Random.value < 0.35f) taste = (Taste)Random.Range(0, 6);
                    Begin(Act.Close, 9);
                    break;
                default:
                    Race(king, now);
                    break;
            }
        }

        /// Shows itself on one side, hisses, runs to and fro, and never comes near enough. All look at it, and the others come from behind them.
        void Tease(King king, float now)
        {
            var eye = Ambushes.Eye;
            Vector3 watched = eye != null ? eye.position : king.Position;
            if (now > actUntil || band.size - band.lost < 2 || Life.Nearest(Position, 3) != null) { Begin(Act.Close, 9); return; }
            body.LookAt(watched);
            if (now > groanAt) { groanAt = now + Random.Range(1.6f, 3.2f); Cry(calls, 1.2f); if (Random.value < 0.5f) { walker.Stop(); body.Play(CreatureMove.Scream); busyUntil = now + body.Length(CreatureMove.Scream) * 0.7f; side = -side; return; } }
            Vector3 outward = Walker.Flat(Position - watched).normalized;
            goal = watched + Quaternion.Euler(0, side * 28, 0) * outward * 9;
            walker.GoTo(goal, Rush * 0.7f, 0.5f);
            if (Blocked(now)) side = -side;
        }

        /// Where the others should come from: away from the one that all look at.
        Vector3 Flank(Vector3 back)
        {
            var lure = band.lure;
            if (lure == null || lure == this || lure.act != Act.Lure || !lure.Lives) return Quaternion.Euler(0, side * (25 + seed * 0.4f), 0) * back;
            return Quaternion.Euler(0, side * seed * 0.5f, 0) * Walker.Flat(prey.Position - lure.Position).normalized;
        }

        void Race(King king, float now)
        {
            if (prey == null || !prey.Standing || now > actUntil) { prey = Choose(king); actUntil = now + 6; }
            if (prey == null) { Flee(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float away = to.magnitude;
            body.LookAt(prey.Position + Vector3.up * 1.2f);
            float gap = Gap(prey, away);
            if (gap < 2.9f && MayStrike())
            {
                if (blows < 6 && !raging && Random.value < 0.16f) { body.Play(CreatureMove.Scream); busyUntil = now + 0.55f; Cry(calls); Begin(Act.Feint, 0); return; }
                Strike(Random.value < (raging ? 0.5f : 0.25f) ? CreatureMove.Heavy : CreatureMove.Attack);
                return;
            }
            // From further off it leaps, and best of all from the side.
            if (gap > 3.6f && gap < 5.4f && Random.value < (Vector3.Dot(prey.transform.forward, -to) < 0.4f * away ? 0.13f : 0.03f) && MayStrike()) { lunge = 9.5f; Strike(CreatureMove.Heavy); return; }

            Vector3 back = -to / Mathf.Max(away, 0.1f), across = new Vector3(back.z, 0, -back.x) * side;
            bool shy = Guard.FireNear(prey.Position, 3.5f, out var fire) && Vector3.Dot(fire - prey.Position, back) > 0;
            if (away < 4 || (shy && away < 6 && !raging && taste != Taste.Fire)) goal = prey.Position + (back + across * 0.9f).normalized * 4.4f; // round him, looking for a gap
            else if (away > 7) goal = prey.Position + Flank(back) * 4; // from its own side
            else goal = prey.Position + across * (Mathf.Sin(now * 5 + seed) * 1.6f);
            walker.GoTo(goal, Rush * (0.88f + 0.24f * Mathf.PerlinNoise(now * 0.7f, seed)), 0.3f);
            Doubt(now);
        }

        // ---- Stalker: eyes at the edge of the fog, gone when somebody looks, then it charges

        void Stalk(King king, float now)
        {
            if (State == CreatureState.Stalking) { Follow(king, now); return; }
            switch (act)
            {
                case Act.Strike:
                    if (raging && Random.value < 0.7f) Begin(Act.Close, 6);
                    else if (Random.value < 0.35f) PassThrough(king);
                    else Retreat(prey != null ? prey.Position : king.Position);
                    break;
                case Act.Pass:
                    walker.GoTo(goal, Rush, 1);
                    if (now < actUntil && !walker.Arrived) return;
                    prey = Choose(king);
                    if (Random.value < 0.5f) Begin(Act.Close, 7); else Begin(Act.Circle, Random.Range(1f, 3f));
                    break;
                case Act.Back:
                    walker.GoTo(goal, Rush * 0.9f, 1);
                    if (now < actUntil && !walker.Arrived) return;
                    prey = Choose(king);
                    side = Random.value < 0.5f ? -1 : 1;
                    if (!raging && Random.value < 0.22f) { Vanish(king); return; }
                    Begin(Act.Circle, Random.Range(1.5f, 4.5f));
                    break;
                case Act.Circle:
                    if (prey == null || !prey.Standing || now > actUntil)
                    {
                        prey = Choose(king);
                        feints = !raging && Random.value < 0.3f;
                        cried &= Random.value < 0.6f;
                        Begin(Act.Close, 7);
                        return;
                    }
                    Vector3 outward = Walker.Flat(Position - prey.Position).normalized;
                    goal = prey.Position + Quaternion.Euler(0, side * 35, 0) * outward * 9;
                    walker.GoTo(goal, Pace * 1.15f, 0.5f);
                    body.LookAt(prey.Position + Vector3.up * 1.4f);
                    if (Blocked(now)) { side = -side; Begin(Act.Close, 7); }
                    break;
                default:
                    Charge(king, now);
                    break;
            }
        }

        void Charge(King king, float now)
        {
            if (prey == null || !prey.Standing) prey = Choose(king);
            if (prey == null) { Flee(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float away = to.magnitude;
            body.LookAt(prey.Position + Vector3.up * 1.4f);
            if (!cried && away < 9) { cried = true; Cry(calls, 1.4f); }
            // A charge that is none: it breaks off before them, and everybody has already struck or ducked.
            if (feints && away < 6) { feints = false; PassThrough(king); return; }
            float gap = Gap(prey, away);
            if (gap > 4.5f && gap < 6.5f && Random.value < 0.12f && MayStrike()) { lunge = 11; Strike(CreatureMove.Heavy); return; }
            if (gap < 3.4f && MayStrike()) { Strike(Random.value < (raging ? 0.35f : 0.6f) ? CreatureMove.Heavy : CreatureMove.Attack); return; }
            if (now > actUntil) { prey = null; Begin(Act.Close, 7); return; }
            goal = prey.Position - to / Mathf.Max(away, 0.1f) * 1.4f;
            walker.GoTo(goal, Rush, 0.3f);
            Doubt(now);
        }

        void Retreat(Vector3 from)
        {
            goal = Away(from, Random.Range(10f, 14f), 50);
            Begin(Act.Back, Random.Range(1.4f, 2.4f));
        }

        bool feints;

        /// Runs on through them and out on the other side.
        void PassThrough(King king)
        {
            Vector3 middle = prey != null ? prey.Position : king.Position, way = Walker.Flat(middle - Position).normalized;
            if (!OnGround(middle + Quaternion.Euler(0, side * Random.Range(12f, 40f), 0) * way * Random.Range(8f, 12f), 3, out goal)) { Retreat(middle); return; }
            Begin(Act.Pass, Random.Range(1.6f, 2.6f));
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
                float passed = Vector3.Dot(king.Position - Position, king.Heading);
                if (act == Act.Wait)
                {
                    if (away < 14 && passed > seed * 0.07f - 2) Begin(Act.Rouse, 0); // some of them only behind his back
                    else if (band.sprung && away < 15) Begin(Act.Rouse, Random.Range(0.5f, 5f));
                    else if (Random.value < 0.06f && Life.Nearest(Position, 2) != null) Begin(Act.Rouse, 0);
                }
                else if (now >= actUntil) { prey = Choose(king); band.sprung = true; Rise(); }
                return;
            }
            if (away > 32) { Flee(); return; }
            if (act == Act.Strike)
            {
                prey = Choose(king);
                if (!raging && blows > 1 && Random.value < 0.18f) { Begin(Act.Watch, Random.Range(2.5f, 5f)); body.SetEyes(false); body.LookAhead(); }
                else Begin(Act.Skulk, raging ? Random.Range(0.1f, 0.6f) : Random.Range(0.7f, 1.8f));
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
            if (Gap(prey, gap) < Self.reach * 0.9f)
            {
                walker.Stop();
                walker.Face(to);
                if (Vector3.Dot(transform.forward, to) > 0.75f * gap) Strike(Crowd() > 1 || Random.value < 0.4f ? CreatureMove.Attack : CreatureMove.Heavy);
                return;
            }
            goal = prey.Position - to / gap * 1.8f;
            walker.GoTo(goal, gap > 8 || raging ? Rush : Pace, 0.4f);
            Doubt(now);
        }

        int Crowd()
        {
            int near = 0;
            foreach (var life in Life.All) if (life.Standing && (life.Position - Position).sqrMagnitude < Self.reach * Self.reach) near++;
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
                wish = Quaternion.Euler(0, side * 78, 0) * to / away * (Self.rush * 0.8f) + to / away * ((away - 3.2f) * 1.4f);
                if (OnGround(Position, 1.5f, out var below)) floor = below.y;
                return;
            }
            if (near && now - struckAt > 0.5f) { Strike(Random.value < 0.25f ? CreatureMove.Heavy : CreatureMove.Attack); wish = Vector3.zero; return; }
            wish = near ? Vector3.zero : to / away * (away > 6 ? Rush : Pace);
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
            visit = dice < 0.5f ? Visit.Beside : dice < 0.68f ? Visit.Afar : dice < 0.86f || visits < 2 ? Visit.Around : Visit.Mock;
            if (visit == Visit.Afar) way = Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * -way; // before their eyes, and it comes slowly
            if (!OnGround(from + way * (visit == Visit.Afar ? Random.Range(6.5f, 9f) : Random.Range(1.9f, 3.2f)), 1.2f, out var place)) return false;

            if (visit != Visit.Afar) prey = Life.Nearest(place, 5) ?? prey; // whoever is right there
            transform.SetPositionAndRotation(place, Quaternion.LookRotation(Walker.Flat(prey.Position - place) + Vector3.forward * 0.01f));
            floor = place.y;
            drift = wish = Vector3.zero;
            pain = 0;
            cameAt = Time.time;
            float stays = Random.Range(7f, 12f);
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
            landsAt = busyUntil = pain = 0;
            wish = Vector3.zero;
            Threat.Hidden = true;
            body.SetEyes(false);
            if (--visits <= 0) { Flee(); return; }
            State = CreatureState.Stalking;
            body.Hide(true, 0.6f);
            if (Random.value < 0.6f) Sounds.Play(Noise.Whisper, Ambushes.Eye != null ? Ambushes.Eye.position - Ambushes.Eye.forward * 2 : Position);
            Begin(Act.Gone, seconds + 0.6f);
        }

        void Glide(float dt)
        {
            if (State != CreatureState.Attacking && State != CreatureState.Fleeing) return;
            drift = Vector3.MoveTowards(drift, wish, Self.acceleration * dt);
            Vector3 place = Position + drift * dt;
            place.y = Mathf.Lerp(place.y, floor, 1 - Mathf.Exp(-3 * dt));
            transform.position = place;
            if (prey == null) return;
            Vector3 way = Walker.Flat(prey.Position - place);
            if (way.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-Self.turning * dt));
        }
    }
}
