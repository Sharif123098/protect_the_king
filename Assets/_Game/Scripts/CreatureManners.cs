using UnityEngine;

namespace ProtectTheKing
{
    /// How each kind hunts.
    public sealed partial class Creature
    {
        enum Act { Wait, Rouse, Close, Strike, Scatter, Skulk, Watch, Slip, Back, Circle, Gone, Peek }

        Act act;
        float actUntil, hunted, gazed, cameAt;
        int side = 1, visits, bites; // bites: left before it scatters
        bool cried, raging;
        Vector3 drift, wish; // of the wraith
        float floor;

        void Begin(Act next, float seconds) { act = next; actUntil = Time.time + seconds; }

        /// How each kind waits before it comes.
        void Settle()
        {
            cried = raging = false;
            bites = Random.Range(2, 4);
            hunted = gazed = 0;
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
            if (Kind == Kind.Stalker) { Begin(Act.Close, 9); return; }
            body.Play(CreatureMove.Emerge);
            busyUntil = Time.time + body.Length(CreatureMove.Emerge) * (Kind == Kind.Wraith ? 0.4f : 0.7f);
            if (Kind != Kind.Crawler || Random.value < 0.4f) Cry(calls);
            Begin(Act.Close, 9);
        }

        /// What a blow does to it, besides the wound.
        void Suffer(Vector3 from)
        {
            switch (Kind)
            {
                case Kind.Crawler:
                    if (landsAt > 0 && Random.value < 0.6f) break; // bites all the same
                    Flinch(0.4f);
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
                    if (pain > 150 && landsAt == 0) Flinch(0.7f);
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
            if ((band.size > 2 && left * 3 <= band.size) || (band.lost > 0 && left == 1 && Threat.Health < full * 0.6f)) { Flee(); return; }

            switch (act)
            {
                case Act.Strike:
                    if (--bites > 0) { Begin(Act.Close, 3); return; }
                    goal = Away(king.Position, Random.Range(11f, 17f), 75);
                    Begin(Act.Scatter, Random.Range(2.2f, 3.6f));
                    break;
                case Act.Scatter:
                    walker.GoTo(goal, Self.rush * 1.1f, 0.8f);
                    if (now < actUntil && !walker.Arrived) return;
                    walker.Stop();
                    if (!Noticed()) { Threat.Hidden = true; body.SetEyes(Random.value < 0.5f); }
                    prey = Choose(king);
                    if (prey != null) { walker.Face(prey.Position - Position); body.LookAt(prey.Position + Vector3.up * 1.2f); }
                    side = -side;
                    Begin(Act.Skulk, Random.Range(0.4f, 2.8f));
                    break;
                case Act.Skulk:
                    if (now < actUntil) return;
                    if (Random.value < 0.3f) Sounds.Play(Noise.Rustle, Position);
                    bites = Random.Range(2, 4);
                    Begin(Act.Close, 9);
                    break;
                default:
                    Rush(king, now);
                    break;
            }
        }

        void Rush(King king, float now)
        {
            if (prey == null || !prey.Standing || now > actUntil) { prey = Choose(king); actUntil = now + 6; }
            if (prey == null) { Flee(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float away = to.magnitude;
            body.LookAt(prey.Position + Vector3.up * 1.2f);
            if (away < 2.9f && MayStrike()) { Strike(Random.value < 0.25f ? CreatureMove.Heavy : CreatureMove.Attack); return; }

            Vector3 back = -to / Mathf.Max(away, 0.1f), across = new Vector3(back.z, 0, -back.x) * side;
            bool shy = Guard.FireNear(prey.Position, 3.5f, out var fire) && Vector3.Dot(fire - prey.Position, back) > 0;
            if (away < 4 || (shy && away < 6)) goal = prey.Position + (back + across * 0.9f).normalized * 4.4f; // round him, looking for a gap
            else if (away > 7) goal = prey.Position + Quaternion.Euler(0, side * (25 + seed * 0.4f), 0) * back * 4; // from its own side
            else goal = prey.Position + across * (Mathf.Sin(now * 5 + seed) * 1.6f);
            walker.GoTo(goal, Self.rush * (0.88f + 0.24f * Mathf.PerlinNoise(now * 0.7f, seed)), 0.3f);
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
                    else Retreat(prey != null ? prey.Position : king.Position);
                    break;
                case Act.Back:
                    walker.GoTo(goal, Self.rush * 0.9f, 1);
                    if (now < actUntil && !walker.Arrived) return;
                    prey = Choose(king);
                    side = Random.value < 0.5f ? -1 : 1;
                    Begin(Act.Circle, Random.Range(1.5f, 4.5f));
                    break;
                case Act.Circle:
                    if (prey == null || !prey.Standing || now > actUntil) { prey = Choose(king); Begin(Act.Close, 7); return; }
                    Vector3 outward = Walker.Flat(Position - prey.Position).normalized;
                    goal = prey.Position + Quaternion.Euler(0, side * 35, 0) * outward * 9;
                    walker.GoTo(goal, Self.pace * 1.15f, 0.5f);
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
            if (away < 3.4f && MayStrike()) { Strike(Random.value < (raging ? 0.35f : 0.6f) ? CreatureMove.Heavy : CreatureMove.Attack); return; }
            if (now > actUntil) { prey = null; Begin(Act.Close, 7); return; }
            goal = prey.Position - to / Mathf.Max(away, 0.1f) * 1.4f;
            walker.GoTo(goal, Self.rush * (raging ? 1.2f : 1), 0.3f);
            Doubt(now);
        }

        void Retreat(Vector3 from)
        {
            goal = Away(from, Random.Range(10f, 14f), 50);
            Begin(Act.Back, Random.Range(1.4f, 2.4f));
        }

        void Follow(King king, float now)
        {
            hunted += Beat;
            if (hunted > band.patience || (band.sprung && hunted > 3))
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
            walker.GoTo(goal, Mathf.Max(Self.pace, king.Velocity.magnitude * 1.5f + 1), 0.8f);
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
            if (act == Act.Strike) { Begin(Act.Skulk, Random.Range(0.7f, 1.8f)); prey = Choose(king); }
            if (prey == null || !prey.Standing) prey = Choose(king);
            if (prey == null) { Flee(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float gap = to.magnitude;
            body.LookAt(prey.Position + Vector3.up * 1.4f);
            if (act == Act.Skulk && now < actUntil) { walker.Stop(); walker.Face(to); return; }
            if (gap < Self.reach * 0.9f)
            {
                walker.Stop();
                walker.Face(to);
                if (Vector3.Dot(transform.forward, to) > 0.75f * gap) Strike(Crowd() > 1 || Random.value < 0.4f ? CreatureMove.Attack : CreatureMove.Heavy);
                return;
            }
            goal = prey.Position - to / gap * 1.8f;
            walker.GoTo(goal, gap > 8 ? Self.rush : Self.pace, 0.4f);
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
            float away = to.magnitude;
            body.LookAt(prey.Position + Vector3.up * 1.5f);
            bool near = away < 1.7f; // her arms are no longer than that
            if (near && now - struckAt > 0.5f) { Strike(Random.value < 0.25f ? CreatureMove.Heavy : CreatureMove.Attack); wish = Vector3.zero; return; }
            wish = near ? Vector3.zero : to / away * (away > 6 ? Self.rush : Self.pace);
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
            if (hit.collider is CharacterController || hit.collider is TerrainCollider) return false;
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
            if (!OnGround(from + way * Random.Range(1.9f, 3.2f), 1.2f, out var place)) return false;

            prey = Life.Nearest(place, 5) ?? prey; // whoever is right there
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
