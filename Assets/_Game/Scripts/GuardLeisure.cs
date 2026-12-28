using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The men while the king is at home. Nobody marches: they sit at fires, spar, whet their blades, walk the wards in twos, stand watch, see to their horses, and sleep. Two are always with the king.
    /// When something gets into the castle, some hold the way and some run to the king. And when the king sets out, everybody goes to his place at the carriage.
    public sealed partial class Guard
    {
        enum Ease { None, Fire, Seat, Spar, Dummy, Grind, Walk, Watch, Horse, Doze, Chat, Craft }


        Ease idle, idleLast;
        int nook = -1, idleStep;
        float idleUntil, idleBeat, spoke;
        Guard fellow; // with whom he spars, talks or walks
        bool seated, leads, dismounted, inPlace;
        Vector3 stall, stallWay; // where his horse waits
        float sunk; // how far he has sat down, 0 to 1

        /// He stands at the carriage, where the plan wants him.
        internal bool InPlace => inPlace;
        /// What he does there, for tests.
        internal string Leisure => idle + (seated ? " sits" : "") + (dismounted ? " on foot" : "");

        /// One thought of his at home, in place of everything that belongs to the road.
        void ThinkAtHome(King king)
        {
            float now = Time.time;
            WatchPlayer();
            LookForDanger();
            Unwind();
            Stride();
            KeepClear(king);
            if (seated || idle == Ease.Spar && idleStep > 0) walker.Drift(Vector3.zero);
            if (player != null && movement == null) { player.TryGetComponent(out movement); Speech.Ready(); }
            walker.Strafes = false;
            if (Covering()) { Rouse(); return; }
            if (!seated && sunk > 0.1f) { walker.Stop(); return; } // gets up first
            bool ready = Campaign.Preparing;
            if (opponent != null || Alarmed || CastleLife.Raided) { Rouse(); Defence(king, now); }
            else if (Bless() || Tend()) Rouse();
            else if (ready) { Rouse(); TakePlace(now); }
            else if (duty == Duty.Shield && place < 2 && king != null) { Rouse(); Attend(king, now); }
            else if (seated || !StepAside()) Pass(now);
            bool danger = opponent != null || Aware || CastleLife.Raided;
            Stand(danger ? Stance.Wary : Stance.Easy);
            if (danger) { Glance(king); return; }
            Hail(now);
        }

        /// The commander comes by: a look, a nod, now and then a word.
        void Hail(float now)
        {
            if (figure == null) return;
            if (spoke > 0 && now > spoke) { spoke = 0; figure.LookAhead(); }
            if (player == null || Story.Plays || now < greetAt || idle == Ease.Doze || idle == Ease.Spar && idleStep > 0 || (PlayerFeet - Position).sqrMagnitude > 14) return;
            greetAt = now + Random.Range(25f, 70f);
            spoke = now + Random.Range(1.8f, 3.6f);
            figure.LookAt(player.position + Vector3.up * 0.6f);
            if (!seated && Random.value < 0.6f) figure.Play(Random.value < 0.4f ? Gesture.Salute : Gesture.Nod);
            if (Random.value < 0.45f) Speech.Say(this, CastleLines.OfGuard(duty, idle == Ease.Fire || idle == Ease.Seat), 0.4f);
        }

        // ---- Leisure

        /// Ends what he does, at once.
        void Rouse()
        {
            seated = false;
            if (idle == Ease.None) return;
            figure.Rest();
            figure.LookAhead();
            CastleSpots.Instance?.Leave(nook, this);
            nook = -1;
            if (fellow != null) { var other = fellow; fellow = null; if (other.fellow == this) { other.fellow = null; other.idleUntil = 0; } }
            idleLast = idle;
            idle = Ease.None;
        }

        void Pass(float now)
        {
            if (idle == Ease.None || now >= idleUntil && idleStep > 0) { Rouse(); Choose(now); }
            if (idle == Ease.None) { walker.Stop(); Say("Off duty"); return; }
            var spots = CastleSpots.Instance;
            if (idle == Ease.Walk) { Round(spots, now); return; }
            if (idle == Ease.Chat) { Chat(now); return; }
            if (idle == Ease.Craft) { Ply(now); return; } // what only his kind does: Traits.cs
            var spot = spots[nook];
            if (idleStep == 0)
            {
                float away = Walker.Flat(spot.at - Position).magnitude;
                Say("Off duty");
                if (away > 0.45f && !(There && away < 1.4f))
                {
                    if (now > idleUntil) { Rouse(); return; } // he does not get there
                    walker.Face(Vector3.zero);
                    Go(spot.at, away > 40 ? 2.1f : 1.55f + 0.2f * Sway(0.05f, 3), 0.2f);
                    return;
                }
                walker.Stop();
                walker.Face(spots.Way(nook));
                if (Vector3.Dot(transform.forward, spots.Way(nook)) < 0.96f && now < idleUntil + 3) return;
                idleStep = 1;
                idleBeat = now + Random.Range(0.4f, 2);
                idleUntil = now + (idle == Ease.Doze ? Random.Range(60f, 150f) : idle == Ease.Watch ? Random.Range(40f, 100f) : idle == Ease.Spar ? Random.Range(25f, 50f) : Random.Range(28f, 80f));
                if (idle == Ease.Seat || idle == Ease.Doze) seated = true;
                return;
            }
            walker.Face(spots.Way(nook));
            if (now >= idleBeat) DoThere(spot, now);
        }

        /// What he takes up next: never the same twice, and what suits him.
        void Choose(float now)
        {
            var spots = CastleSpots.Instance;
            idleStep = 0;
            if (spots == null || Craft(now)) return;
            for (int tries = 0; tries < 7; tries++)
            {
                float r = Random.value;
                var next = r < 0.17f ? Ease.Fire : r < 0.36f ? Ease.Seat : r < 0.48f ? Ease.Spar : r < 0.58f ? Ease.Dummy : r < 0.67f ? Ease.Grind : r < 0.8f ? Ease.Walk : r < 0.89f ? Ease.Watch : r < 0.94f ? Ease.Chat : Ease.Doze;
                if (duty == Duty.Rider && Random.value < 0.4f) next = Ease.Horse;
                if (next == idleLast || next == Ease.Spar && (Marksman || duty == Duty.Torch || duty == Duty.Banner || duty == Duty.Monk || duty == Duty.Drummer)) continue;
                if (next == Ease.Doze && Temper == Temper.Stern) continue;
                if (next == Ease.Walk || next == Ease.Spar || next == Ease.Chat)
                {
                    fellow = Partner(next, now);
                    if (fellow == null && next != Ease.Walk) continue;
                }
                if (next == Ease.Chat) { Join(fellow, Ease.Chat, -1, now); idle = Ease.Chat; idleUntil = now + Random.Range(25f, 60f); leads = true; return; }
                var kind = next == Ease.Doze ? Nook.Seat : next == Ease.Fire ? Nook.Fire : next == Ease.Seat ? Nook.Seat : next == Ease.Spar ? Nook.Spar : next == Ease.Dummy ? Nook.Dummy : next == Ease.Grind ? Nook.Grind : next == Ease.Walk ? Nook.Walk : next == Ease.Horse ? Nook.Horse : Nook.Watch;
                int found = spots.Find(kind, Position, 75, next == Ease.Spar);
                if (found < 0) { fellow = null; continue; }
                nook = found;
                idle = next;
                idleUntil = now + 75;
                leads = true;
                if (next != Ease.Walk) spots.Claim(found, this); else idleUntil = now + Random.Range(80f, 170f);
                if (fellow != null) Join(fellow, next, next == Ease.Spar ? found + 1 : found, now);
                return;
            }
        }

        /// The other one comes along.
        void Join(Guard other, Ease what, int spot, float now)
        {
            other.Rouse();
            other.fellow = this;
            other.idle = what;
            other.idleStep = 0;
            other.idleUntil = idleUntil > now ? idleUntil : now + 75;
            other.leads = false;
            other.nook = spot;
            if (what == Ease.Spar) CastleSpots.Instance.Claim(spot, other);
        }

        Guard Partner(Ease what, float now)
        {
            Guard best = null;
            float least = 45;
            foreach (var g in All)
            {
                if (g == this || g.Order != Order.ProtectKing || g.down || now < g.upAt || g.fellow != null || g.duty == Duty.Shield && g.place < 2 || g.idle == Ease.Doze || what == Ease.Spar && (g.Marksman || g.duty == Duty.Torch || g.duty == Duty.Banner || g.duty == Duty.Monk || g.duty == Duty.Drummer)) continue;
                float away = Walker.Flat(g.Position - Position).magnitude + Random.Range(0f, 14f) + (g.idleStep > 0 ? 8 : 0);
                if (away < least) { least = away; best = g; }
            }
            return best;
        }

        void DoThere(CastleSpots.Spot spot, float now)
        {
            float r = Random.value;
            bool free = figure != null && !seated && duty != Duty.Shield && FigureBody.Sheathed(Role.Guard, duty);
            switch (idle)
            {
                case Ease.Fire:
                    Say("At the fire");
                    figure.LookAt(r < 0.3f ? spot.look + Vector3.up * 0.7f : Mate(spot.look, now));
                    if (free && r < 0.4f) figure.Work(Gesture.WarmHands); else if (r < 0.65f) figure.Work(Gesture.Talk); else { figure.Rest(); if (r < 0.75f) figure.Play(Gesture.Nod); }
                    if (r > 0.4f && r < 0.5f && Heard(16)) Sounds.Play(Noise.ManTalk, Position + Vector3.up * 1.6f, 0.2f);
                    idleBeat = now + Random.Range(4f, 11f);
                    break;
                case Ease.Seat:
                    Say("At rest");
                    figure.LookAt(r < 0.35f ? spot.look + Vector3.up * 0.4f : Mate(spot.look, now));
                    if (r < 0.5f) figure.Work(Gesture.Talk); else { figure.Rest(); if (r < 0.65f) figure.Play(Gesture.Nod); }
                    if (r < 0.12f && Heard(16)) Sounds.Play(Noise.ManTalk, Position + Vector3.up * 1.2f, 0.2f);
                    idleBeat = now + Random.Range(4f, 12f);
                    break;
                case Ease.Doze:
                    Say("Asleep");
                    figure.Rest();
                    figure.LookAt(Position + transform.forward * 0.8f + Vector3.up * 0.1f);
                    if (Heard(12)) Sounds.Play(Noise.Snore, Position + Vector3.up, 0.35f);
                    idleBeat = now + Random.Range(4.5f, 7f);
                    break;
                case Ease.Dummy:
                    Say("Training");
                    figure.LookAt(spot.look + Vector3.up * 1.2f);
                    if (r < 0.75f) { figure.Play(Gesture.Attack); knock = now + Figure.ImpactTime(Gesture.Attack); knockAt = spot.look; }
                    else figure.Play(r < 0.85f ? Gesture.Block : Gesture.LookAround);
                    idleBeat = now + Random.Range(1.3f, 3.4f);
                    break;
                case Ease.Grind: // the blade goes over the stone, then he looks along it
                    Say("Sharpening his blade");
                    if (r < 0.75f) { figure.Work(Gesture.Stir); if (Heard(18)) Sounds.Play(Noise.Scrape, Position + Vector3.up, 0.3f); idleBeat = now + Random.Range(1.6f, 2.8f); }
                    else { figure.Rest(); figure.Play(r < 0.88f ? Gesture.Salute : Gesture.Nod); idleBeat = now + 2.4f; }
                    break;
                case Ease.Horse:
                    Say("With his horse");
                    figure.LookAt(spot.look + Vector3.up * 1.5f);
                    if (r < 0.35f) figure.Play(Gesture.Give); else if (r < 0.7f) figure.Work(Gesture.Talk); else figure.Rest();
                    idleBeat = now + Random.Range(3f, 8f);
                    break;
                case Ease.Watch:
                    Say("On watch");
                    figure.LookAhead();
                    figure.Rest();
                    if (r < 0.45f) figure.Play(Gesture.LookAround);
                    idleBeat = now + Random.Range(5f, 13f);
                    break;
                case Ease.Spar: Spar(now); break;
            }
        }

        float knock;
        Vector3 knockAt;

        static bool Hears(Vector3 place, float reach) => player != null && (player.position - place).sqrMagnitude < reach * reach;
        bool Heard(float reach) => Hears(Position, reach);

        /// Who else is at this fire.
        Vector3 Mate(Vector3 middle, float now)
        {
            Guard best = null;
            float least = 20;
            foreach (var g in All)
            {
                float d = (g.Position - middle).sqrMagnitude + Random.Range(0f, 6f);
                if (g != this && d < least) { least = d; best = g; }
            }
            return best != null ? best.Position + Vector3.up * (best.seated ? 1.15f : 1.6f) : middle + Vector3.up * 0.6f;
        }

        /// They fence: one strikes, the other parries, and after a while they change.
        void Spar(float now)
        {
            if (fellow == null || fellow.idle != Ease.Spar) { idleUntil = 0; idleBeat = now + 1; return; }
            Say("Sparring");
            figure.LookAt(fellow.Position + Vector3.up * 1.4f);
            if (!leads) { idleBeat = now + 0.5f; return; }
            if (fellow.idleStep == 0) { figure.Rest(); idleBeat = now + 0.8f; idleUntil = Mathf.Max(idleUntil, now + 18); return; }
            if (idleStep == 1) { idleStep = 2; figure.Play(Gesture.Salute); fellow.figure.Play(Gesture.Salute); idleBeat = now + 2; return; }
            if (now > idleUntil - 4 && idleStep == 2)
            {
                idleStep = 3;
                var glad = Random.value < 0.5f ? this : fellow;
                glad.figure.Play(Gesture.Cheer);
                (glad == this ? fellow : this).figure.Play(Gesture.Nod);
                if (Heard(18)) Speech.Say(glad, CastleLines.Sparred, 0.35f);
                fellow.idleUntil = idleUntil;
                idleBeat = now + 5;
                return;
            }
            var hits = Random.value < 0.5f ? this : fellow;
            var parries = hits == this ? fellow : this;
            hits.figure.Play(Gesture.Attack);
            hits.knock = now + Figure.ImpactTime(Gesture.Attack);
            hits.knockAt = Vector3.zero;
            parries.parryAt = now + Figure.ImpactTime(Gesture.Attack) - Figure.ImpactTime(Gesture.Block);
            fellow.idleUntil = Mathf.Max(fellow.idleUntil, idleUntil);
            idleBeat = now + Random.Range(1.05f, 2.6f);
        }

        float parryAt;

        static readonly Vector3 onFeet = new Vector3(0, 0.9f, -0.02f), onLog = new Vector3(0, 0.44f, -0.6f);

        /// Between two thoughts: he sits down and gets up slowly, and blows land when they land.
        void Knocks(float now)
        {
            if (seated ? sunk < 1 : sunk > 0)
            {
                sunk = Mathf.MoveTowards(sunk, seated ? 1 : 0, Time.deltaTime * (seated ? 1.1f : 2.2f));
                if (sunk <= 0) figure.GetUp(); else figure.Sit(Vector3.Lerp(onFeet, onLog, Mathf.SmoothStep(0, 1, sunk)), false);
            }
            if (parryAt > 0 && now >= parryAt) { parryAt = 0; figure.Play(Gesture.Block); }
            if (knock <= 0 || now < knock) return;
            knock = 0;
            if (idle == Ease.Spar && Heard(32)) Sounds.Play(Random.value < 0.6f ? Noise.SteelHit : Noise.Parry, Position + transform.forward + Vector3.up * 1.2f, 0.45f);
            else if (idle == Ease.Dummy && Heard(28)) { Sounds.Play(Noise.WoodHit, knockAt + Vector3.up * 1.1f, 0.4f); }
        }

        /// Two men from one end of the wards to the other.
        void Round(CastleSpots spots, float now)
        {
            Say("Walking the wards");
            if (!leads)
            {
                if (fellow == null || fellow.idle != Ease.Walk) { idleUntil = 0; idleStep = 1; return; }
                idleStep = 1;
                Vector3 way = fellow.walker.Velocity.sqrMagnitude > 0.2f ? Walker.Flat(fellow.walker.Velocity).normalized : fellow.transform.forward, beside = fellow.Position + new Vector3(way.z, 0, -way.x) * 1.15f - way * 0.25f;
                float off = Walker.Flat(beside - Position).magnitude, pace = fellow.walker.Velocity.magnitude;
                if (pace < 0.3f && off < 1.4f) { walker.Stop(); walker.Face(fellow.transform.forward); return; }
                walker.Face(Vector3.zero);
                Go(beside + way * pace * 0.7f, Mathf.Clamp(pace + off * 0.5f, 0.8f, 2.8f), 0.3f);
                return;
            }
            idleStep = 1;
            if (now < idleBeat) return; // looks about
            var spot = spots[nook];
            if (Walker.Flat(spot.at - Position).sqrMagnitude < 3 || There && Walker.Flat(spot.at - Position).sqrMagnitude < 16)
            {
                int next = nook + 1;
                if (next >= spots.Count || spots[next].nook != Nook.Walk) next = spots.Nearest(Nook.Walk, Position) == nook ? FirstWalk(spots) : nook;
                nook = next;
                if (Random.value < 0.5f)
                {
                    idleBeat = now + Random.Range(3f, 9f);
                    walker.Stop();
                    TurnTo(spots.Way(Mathf.Max(0, nook - 1)), 3);
                    figure.Play(Gesture.LookAround);
                    return;
                }
            }
            walker.Face(Vector3.zero);
            // He waits for the one who walks with him.
            float slow = fellow != null && Walker.Flat(fellow.Position - Position).sqrMagnitude > 9 ? 0.7f : 1;
            Go(spots[nook].at, 1.5f * slow, 0.8f);
        }

        static int FirstWalk(CastleSpots spots) { for (int i = 0; i < spots.Count; i++) if (spots[i].nook == Nook.Walk) return i; return 0; }

        /// Two stand together and talk.
        void Chat(float now)
        {
            if (fellow == null || fellow.idle != Ease.Chat) { idleUntil = 0; idleStep = 1; return; }
            Vector3 to = Walker.Flat(fellow.Position - Position);
            Say("Off duty");
            if (to.sqrMagnitude > 1.7f * 1.7f) { if (leads) { walker.Face(Vector3.zero); Go(fellow.Position - to.normalized * 1.2f, 1.5f, 0.3f); } else { walker.Stop(); walker.Face(to); } idleStep = Mathf.Max(idleStep, leads ? 0 : 1); if (leads && now > idleUntil + 30) idleStep = 1; return; }
            idleStep = 1;
            walker.Stop();
            walker.Face(to);
            if (now < idleBeat) return;
            idleBeat = now + Random.Range(2.5f, 6f);
            bool mine = Mathf.FloorToInt(now / 5.3f + seed) % 2 == 0 == leads;
            figure.LookAt(fellow.Position + Vector3.up * 1.6f);
            if (mine) { figure.Work(Gesture.Talk); if (Heard(14) && Random.value < 0.4f) Sounds.Play(Noise.ManTalk, Position + Vector3.up * 1.6f, 0.2f); }
            else { figure.Rest(); if (Random.value < 0.4f) figure.Play(Gesture.Nod); }
        }

        // ---- Beside the king

        /// The first two shields never leave him: one a step behind, one at the side, and they stand when he stands.
        void Attend(King king, float now)
        {
            Vector3 way = king.Velocity.sqrMagnitude > 0.15f ? Walker.Flat(king.Velocity).normalized : king.transform.forward;
            Vector3 slot = king.Position + Outward(place == 0 ? new Vector2(1.7f + 0.3f * Sway(0.03f, 5), -1.7f) : new Vector2(-1.9f, -2.1f + 0.5f * Sway(0.03f, 6)), way);
            if (Creature.OnGround(slot, 1.5f, out var ground)) slot = ground;
            float pace = king.Velocity.magnitude, off = Walker.Flat(slot - Position).magnitude;
            Say("With the king");
            if (pace < 0.25f && off < (resting ? 2.2f : 0.7f)) { resting = true; walker.Stop(); if (now >= turnedUntil) { TurnTo(Quaternion.Euler(0, Random.Range(-80f, 80f) + (place == 0 ? 60 : -60), 0) * way, Random.Range(6f, 14f)); } return; }
            resting = false;
            walker.Face(Vector3.zero);
            Go(slot + way * pace * 0.8f, Mathf.Clamp(pace + (off - 0.5f) * 0.5f, 0.8f, off > 12 ? Run : 2.6f), 0.3f);
        }

        // ---- When something gets in

        /// Shields to the king. Of the others the nearer ones hold the place where it comes in, the rest stands before the king.
        void Defence(King king, float now)
        {
            if (king == null) { Rest("Waiting"); return; }
            if (duty == Duty.Shield && place < 2)
            {
                if (Ward(king)) return;
                Attend(king, now);
                return;
            }
            bool front = CastleLife.Raided && number % 5 != 4 && (Walker.Flat(CastleLife.Front - Position).sqrMagnitude < 95 * 95 || number % 2 == 0);
            if (Engage(Position, Marksman ? 26 : 15, true, Position)) return;
            if (Alarmed && Join(king)) return;
            Vector3 centre = front ? CastleLife.Front : king.Position;
            Vector3 middle = CastleLife.Raided ? Walker.Flat(CastleLife.From - centre) : Walker.Flat(DangerPlace - centre);
            middle = middle.sqrMagnitude > 1 ? middle.normalized : king.Heading;
            float row = Marksman ? 5.5f : number % 2 * 1.7f, across = ((number * 7 % 11) - 5) * (front ? 1.05f : 0.8f);
            Vector3 slot = centre + Outward(new Vector2(across, front ? -row - 1.5f : 3.4f - row * 0.5f), middle);
            if (Creature.OnGround(slot, 2.5f, out var ground)) slot = ground;
            float away = Walker.Flat(slot - Position).magnitude;
            Say(front ? CastleLife.Loud ? "Holding the gate" : "Searching the walls" : "Guarding the king");
            if (away < (resting ? 2 : 0.8f)) { resting = true; walker.Stop(); walker.Face(CastleLife.Raided ? CastleLife.From - Position : middle); return; }
            resting = false;
            walker.Face(Vector3.zero);
            Go(slot, away > 5 ? Run : Pace.Walk, 0.4f);
        }

        // ---- The king sets out

        static Vector3 PlaceAtCart(int number, out Vector3 way)
        {
            var path = RoyalPath.Instance;
            Vector2 home = ArmyPlan.Home(number);
            if (Mathf.Abs(home.y) > 14) home.y = Mathf.Sign(home.y) * (14 + (Mathf.Abs(home.y) - 14) * 0.15f); // whoever belongs far out gathers here too and goes to his post once they are under way
            int at = Cart.Instance != null ? Cart.Instance.FirstStop : Cart.VillageStop, index = Mathf.Clamp(at + Mathf.RoundToInt(home.y / 2), 0, path.Count - 1);
            way = path.Direction(index);
            Vector3 slot = WalkOut(path[index], new Vector3(way.z, 0, -way.x) * Mathf.Sign(home.x), Mathf.Abs(home.x), false);
            // The king and the queen take leave of each other there: nobody stands between them or on their feet.
            if (Cart.Instance == null) return slot;
            Vector3 middle = CastleLife.KingPlace(out var his) + his * 0.7f, off = Walker.Flat(slot - middle);
            float far = off.magnitude;
            if (far > 4.2f) return slot;
            Vector3 room = middle + (far > 0.1f ? off / far : -way) * (3 + far * 0.3f);
            return Creature.OnGround(room, 1, out var ground) ? ground : slot;
        }

        float startAt, heldUpAt;

        /// Runs or walks to his place around the carriage; a rider fetches his horse first. Each takes a moment before he goes.
        void TakePlace(float now)
        {
            if (startAt == 0) { startAt = now + Random.Range(0.3f, 6f) + (Temper == Temper.Stern ? 0 : Random.Range(0f, 3f)); figure.LookAt(Cart.Instance != null ? Cart.Instance.transform.position + Vector3.up * 2 : Position + transform.forward); }
            if (now < startAt) { walker.Stop(); Say("Off duty"); return; }
            if (dismounted) { FetchHorse(now); return; }
            Vector3 slot = Cart.Outside(PlaceAtCart(number, out var way), rides ? 1.2f : 0.7f);
            float away = Walker.Flat(slot - Position).magnitude;
            Say(away > 2 ? "Falling in" : "Ready");
            if (away > 3 || walker.Velocity.sqrMagnitude > 0.1f) heldUpAt = now;
            if (away < (inPlace ? 1.9f : 0.7f) || There && away < 1.6f || now > heldUpAt + 2.5f) // somebody stands there: here will do
            {
                if (!inPlace) { inPlace = true; figure.LookAhead(); if (Random.value < 0.4f) figure.Play(Gesture.Salute); }
                walker.Stop();
                walker.Face(way);
                return;
            }
            walker.Face(Vector3.zero);
            Go(slot, away > 30 ? 3.9f : away > 7 ? number % 3 == 0 ? 2.2f : 3.3f : 1.7f, 0.3f);
        }

        /// The horse stands at the rail. He goes to it and gets up.
        void FetchHorse(float now)
        {
            float away = Walker.Flat(stall - Position).magnitude;
            Say("Fetching his horse");
            if (away > 1.9f && now < startAt + 45) { walker.Face(Vector3.zero); Go(stall, away > 8 ? 3.6f : 1.8f, 1.6f); return; }
            Saddle();
        }

        /// Up on his horse, where it stands.
        void Saddle()
        {
            if (!dismounted || mount == null) return;
            dismounted = false;
            walker.Lie(true);
            transform.SetPositionAndRotation(mount.transform.position, mount.transform.rotation);
            mount.transform.SetParent(transform, false);
            mount.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            walker.Lie(false);
            Saddle(true);
            Sounds.Play(Noise.HorseCall, Position + Vector3.up * 2, 0.6f);
        }

        /// He walks about on foot while his horse stands somewhere.
        internal void Unsaddle(Vector3 where, Vector3 way)
        {
            if (mount == null || dismounted) return;
            dismounted = true;
            stall = where;
            stallWay = way;
            Saddle(false);
            mount.transform.SetParent(transform.parent, true);
            mount.transform.SetPositionAndRotation(where, Quaternion.LookRotation(way));
        }

        /// They have held the castle.
        internal void CheerAtHome() { if (figure != null && !down && opponent == null && Random.value < 0.7f) figure.Play(Gesture.Cheer); }
        internal bool DoesNow(string what) => (idle + "_") == what && idleStep > 0;
        /// He sits on his horse now.
        internal bool Mounted => mount != null && !dismounted;
        /// His horse, while it stands at the rail.
        internal Horse Waits => dismounted ? mount : null;
        internal bool HasHorse => mount != null;

        /// Somewhere in the castle, before he finds something to do.
        internal void Appear(Vector3 place) { Rouse(); PutAt(place, transform.forward); }

        /// It is evening again: he forgets the road, and is somewhere in the castle.
        internal void ComeHome()
        {
            Rouse();
            EndErrand();
            inPlace = false;
            startAt = 0;
            idleLast = Ease.None;
            greetAt = Time.time + Random.Range(3f, 25f);
            Choose(Time.time);
            if (idle == Ease.None || idle == Ease.Chat || nook < 0) return;
            var spots = CastleSpots.Instance;
            // He has been there for a while already.
            Vector3 at = spots[nook].at;
            if (idle == Ease.Walk && !leads) at += transform.right * 1.2f;
            PutAt(at, spots.Way(nook));
        }

        void PutAt(Vector3 at, Vector3 way)
        {
            bool stood = walker.enabled;
            if (stood) walker.Lie(true);
            transform.SetPositionAndRotation(at, Quaternion.LookRotation(way));
            if (stood) walker.Lie(false);
            walker.Face(way);
        }

        /// To his place at the carriage at once, in the saddle if he has one.
        internal void FallIn()
        {
            Rouse();
            if (down) return;
            Saddle();
            Vector3 slot = Cart.Outside(PlaceAtCart(number, out var way), rides ? 1.2f : 0.7f);
            PutAt(slot, way);
            inPlace = true;
        }

        /// The king has got in, and the road begins.
        internal void SetOff() { Rouse(); Saddle(); inPlace = false; startAt = 0; figure.LookAhead(); BeginDuty(); nextThink = 0; }
    }
}
