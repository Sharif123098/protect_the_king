using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The guards who do not fight man to man: archers and gunners, who shoot past their comrades, and riders, who charge through the enemy.
    public sealed partial class Guard
    {
        const float BowRange = 25, GunRange = 30, TooNear = 3, ArrowSpeed = 36, Gallop = 7.2f, LanceReach = 2.7f;

        Threat mark; // whom he shoots at or charges
        Horse mount;
        Vector3 pass; // where a charge leads to
        Vector2 patrol; // right and ahead of the king
        Vector3 vantage, aimedAt; // from where he shoots, and at what place when he chose it
        float vantageUntil, holdFireUntil;
        int blocked;
        float shotAt, nextShot, reloadAt, chooseMarkAt, passUntil, remountAt, lanceAt;
        bool passing, rides;

        bool Marksman => duty == Duty.Archer || duty == Duty.Gunner || duty == Duty.Crossbow || duty == Duty.Alchemist;
        /// Sits on his horse.
        public bool Rides => rides;

        /// Fights in his own way what comes near a place.
        bool Engage(Vector3 centre, float reach, bool onlyScary, Vector3 stand)
        {
            if (Marksman) return Snipe(centre, reach + 8, onlyScary, stand);
            if (rides) return Charge(centre, reach + 7, onlyScary);
            if (Serves) return Defend(Position, 0, true, 2.8f);
            if (duty == Duty.Torch) return Guarded() && !Plain ? Defend(Position, 0, true, 2.4f) : Defend(centre, Mathf.Min(reach, 6), onlyScary, 3.5f);
            return Defend(centre, reach, onlyScary);
        }

        // ---- Bow and gun

        /// Shoots from a safe place. Only what comes too near is met with the blade or the butt of the gun.
        bool Snipe(Vector3 centre, float reach, bool onlyScary, Vector3 stand)
        {
            if (duty == Duty.Alchemist) return ThrowFire(centre, reach, onlyScary, stand);
            if (Defend(Position, 0, true, TooNear)) { shotAt = 0; mark = null; return true; }
            float now = Time.time, range = duty == Duty.Archer ? BowRange : duty == Duty.Crossbow ? BoltRange : GunRange;
            if (!Standing(mark) || (shotAt <= 0 && now >= chooseMarkAt)) { chooseMarkAt = now + 1.6f; mark = FindMark(centre, reach, range, onlyScary); }
            if (mark == null) { shotAt = 0; return false; }
            Vector3 way = Walker.Flat(mark.Position - Position);
            if (holdFireUntil < alarmBegan) holdFireUntil = alarmBegan + Random.Range(2.5f, 6.5f); // aims with care, and leaves the first blow to the commander
            Say(now < nextShot && duty != Duty.Archer && shotAt <= 0 ? "Loading" : "Shooting");
            if ((duty == Duty.Gunner || duty == Duty.Crossbow) && shotAt <= 0 && now < nextShot - 0.7f) { lowFrom = now; lowUntil = now + 0.3f; } // loads on his knee, behind the others
            float away = Walker.Flat(stand - Position).magnitude;
            if (shotAt <= 0 && away > (resting ? 2.2f : 0.8f)) { resting = false; walker.Strafes = away < 4; Go(stand, Mathf.Clamp(1.5f + away * 0.5f, 1.8f, Run), 0.5f); walker.Face(way); return true; }
            resting = true;
            walker.Stop();
            walker.Face(way);
            if (now < holdFireUntil && !Pressing(mark) && !inTrouble && !Baneful(mark)) { Say("Taking aim"); return true; }
            if (shotAt > 0 || now < nextShot || now < winceAt || walker.Velocity.sqrMagnitude > 0.5f || Vector3.Angle(transform.forward, way) > 28) return true;
            if (CartBetween(Position, mark.Position)) { nextShot = now + 0.6f; vantageUntil = 0; return true; }
            if (!Volley.Clear(Position, mark.Position, this)) // a comrade stands before him: a step to the side
            {
                nextShot = now + 0.6f;
                if (++blocked > 2) { blocked = 0; vantageUntil = 0; return true; } // that does not help: another place
                Go(Position + new Vector3(way.z, 0, -way.x).normalized * (Random.value < 0.5f ? 1.3f : -1.3f), 2.5f, 0.2f);
                resting = true;
                return true;
            }
            shotAt = now + Figure.ImpactTime(Gesture.Shoot);
            nextShot = now + (duty == Duty.Archer ? Random.Range(2.8f, 5.2f) : duty == Duty.Crossbow ? Random.Range(5.2f, 7.5f) : Random.Range(6.5f, 10)) * Courage(Position);
            if (figure != null) { figure.LookAt(mark.Position + Vector3.up); figure.Play(Gesture.Shoot); }
            if (duty == Duty.Archer) Sounds.Play(Noise.BowDraw, Position + Vector3.up * 1.4f, 0.5f);
            return true;
        }

        Threat FindMark(Vector3 centre, float reach, float range, bool onlyScary)
        {
            Threat best = null;
            float least = float.MaxValue;
            foreach (var t in Threat.All)
            {
                if (!Standing(t) || (onlyScary && !t.ScaresKing) || (t == playersFoe && !inTrouble && !Baneful(t))) continue;
                float far = (t.Position - Position).magnitude, off = (t.Position - centre).magnitude;
                if (far > range || off > reach && !Baneful(t) || far < 1.5f) continue;
                int others = 0;
                foreach (var g in All) if (g != this && g.mark == t) others++;
                float worth = off + others * 3 + Random.Range(0f, 4f) + (t == playersMark && !inTrouble ? 9 : 0) - (Baneful(t) ? 12 : 0) - (duty == Duty.Gunner || duty == Duty.Crossbow ? Mathf.Min(8, t.Full * 0.015f) : 0); // the big ones are for the guns
                if (worth < least) { least = worth; best = t; }
            }
            return best;
        }

        /// The arrow leaves the string, the ball the barrel.
        void Loose()
        {
            shotAt = 0;
            if (!Standing(mark) || Volley.Instance == null) return;
            Vector3 from = Position + Vector3.up * 1.52f + transform.forward * 0.55f, to = mark.Position + Vector3.up * Mathf.Clamp(mark.Girth * 1.6f, 0.45f, 1.5f);
            float far = Vector3.Distance(from, to), spread = 0.05f + far * 0.022f;
            if (mark.TryGetComponent<Walker>(out var runs)) to += runs.Velocity * (duty == Duty.Archer ? far / ArrowSpeed : duty == Duty.Crossbow ? far / BoltSpeed : 0.03f);
            to += Random.insideUnitSphere * spread;
            if (duty == Duty.Archer) Volley.Instance.Shoot(from, Volley.Aim(from, to, ArrowSpeed), damage * Random.Range(1.3f, 1.8f));
            else if (duty == Duty.Crossbow)
            {
                bolts++;
                Volley.Instance.Bolt(from, Volley.Aim(from, to, BoltSpeed), damage * Random.Range(2.7f, 3.5f));
                reloadAt = Time.time + 0.7f;
            }
            else
            {
                Volley.Instance.Fire(from + transform.forward * 0.6f, to - from, damage * Random.Range(3.4f, 4.6f));
                reloadAt = Time.time + 0.75f;
            }
        }

        void Reload()
        {
            reloadAt = 0;
            if (figure != null && opponent == null) figure.Play(Gesture.Reload);
            Sounds.Play(Noise.GunLoad, Position + Vector3.up, 0.5f);
        }

        /// His place when there is danger: with a free view past carriage and comrades, and not where another marksman stands. Another one after a while.
        Vector3 Vantage(King king)
        {
            float now = Time.time;
            Vector3 post = Post;
            bool far = Outpost, keeps = now < vantageUntil && (aimedAt - DangerPlace).sqrMagnitude < 80 && Walker.Flat(vantage - post).sqrMagnitude < 100;
            if (keeps) return vantage;
            Vector3 way = ToDanger(king), best = Position;
            float least = float.MaxValue;
            for (int i = 0; i < 6; i++)
            {
                Vector3 there = Quaternion.Euler(0, Random.Range(-125f, 125f), 0) * way, at = Cart.Outside(far ? WalkOut(post, there, Random.Range(0.3f, 4), false) : WalkOut(AtHull(king, there, 0.8f), there, Random.Range(0.3f, 5.5f), false), 0.8f);
                float worth = Walker.Flat(at - Position).magnitude * 0.3f + Mathf.Abs(Walker.Flat(at - DangerPlace).magnitude - 12) * 0.25f + (Volley.Clear(at, DangerPlace, this) ? 0 : 3) + (CartBetween(at, DangerPlace) ? 6 : 0) + Mathf.Max(0, Walker.Flat(at - post).magnitude - 4) * 1.2f // not far from his post
                    - Mathf.Clamp(at.y - king.Position.y, -1, 2) * 1.6f; // rather from above
                foreach (var g in All) if (!g.Marksman && !g.Serves && g.opponent != null && Walker.Flat(at - DangerPlace).sqrMagnitude < Walker.Flat(g.Position - DangerPlace).sqrMagnitude) { worth += 2; break; } // and behind those who fight
                foreach (var g in All) if (g != this && g.Marksman) worth += Mathf.Max(0, 4.5f - Walker.Flat((now < g.vantageUntil ? g.vantage : g.Position) - at).magnitude) * 1.5f;
                if (worth < least) { least = worth; best = at; }
            }
            vantage = best;
            aimedAt = DangerPlace;
            vantageUntil = now + Random.Range(7f, 18f);
            return vantage;
        }

        /// At his home while nothing happens, his weapon at hand.
        void MarchArmed(King king) => Stay(king, Placed(king, 2.3f), king.Velocity.magnitude, 1.7f, "Watching");

        /// The axemen push a cart that is stuck, or whoever else is strong enough if there are none.
        bool Pushes => Cart.Instance.PlaceOf(this) >= 0;
        void Push(King king) => Heave(Cart.Instance); // see GuardWork

        /// The axeman walks heavily, and wanders more than others about his home.
        void MarchHeavy(King king) => Stay(king, Placed(king, 2.1f), king.Velocity.magnitude, 1.7f, "Guarding");

        // ---- On horseback

        void Mount()
        {
            mount = GetComponentInChildren<Horse>();
            Saddle(mount != null);
        }

        void Saddle(bool up)
        {
            rides = up;
            if (walker != null) Shoes();
            if (up || figure == null) return;
            figure.GetUp();
        }

        /// Every frame: he goes up and down with the back of his horse.
        void InSaddle() { if (figure != null) figure.Sit(mount.Seat, true); }

        void Unhorsed(Vector3 from)
        {
            if (!rides) return;
            Saddle(false);
            mount.Flee(from);
            remountAt = Time.time + 40;
        }

        /// The horse has found its way back.
        void MountAgain()
        {
            if (mount == null || rides || !mount.Away || Alarmed || opponent != null || Time.time < remountAt) return;
            bool watched = player != null && (player.position - Position).sqrMagnitude < 400 && Vector3.Dot(player.forward, Position - player.position) > 0;
            if (watched && Time.time < remountAt + 40) return; // not before the commander's eyes, if it can be helped
            mount.Return();
            Saddle(true);
            Sounds.Play(Noise.HorseCall, Position + Vector3.up * 2);
        }

        /// Rides past the enemy with the lance down, on into the dark, turns, and comes again.
        bool Charge(Vector3 centre, float reach, bool onlyScary)
        {
            float now = Time.time;
            if (!Standing(mark) || (!passing && now >= chooseMarkAt)) { chooseMarkAt = now + 2; mark = FindMark(centre, reach, 60, onlyScary) ?? FindMark(Position, 7, 7, true); passing &= mark != null; }
            if (mark == null) return false;
            Vector3 way = Walker.Flat(mark.Position - Position);
            float far = way.magnitude;
            Say("Charging");
            if (far < LanceReach + mark.Girth && now >= nextBlow && Vector3.Dot(way.normalized, transform.forward) > -0.1f)
            {
                nextBlow = now + 1.5f;
                lanceAt = now + 0.24f;
                if (figure != null) { figure.LookAt(mark.Position + Vector3.up * 0.8f); figure.Play(Gesture.Attack); }
                Sounds.Play(Noise.Swing, Position + Vector3.up * 2, 0.7f);
                if (!passing) RideOn(way);
            }
            if (passing)
            {
                if (now < passUntil && !There) { Go(pass, Gallop, 1); return true; }
                passing = false;
            }
            if (far < 4.5f) RideOn(far > 0.3f ? way : transform.forward); // too near for a charge: first some way off
            else { walker.Face(way); Go(mark.Position + way.normalized * 1.5f, Gallop, 0.3f); }
            return true;
        }

        void RideOn(Vector3 way)
        {
            passing = true;
            passUntil = Time.time + Random.Range(1.5f, 2.4f);
            float least = float.MaxValue;
            for (int i = 0; i < 4; i++) // where he rides down nobody
            {
                Vector3 to = WalkOut(Position, Quaternion.Euler(0, Random.Range(-45f, 45f), 0) * way.normalized, Random.Range(8f, 13f)), line = Walker.Flat(to - Position);
                float far = Mathf.Max(1, line.magnitude), worth = (CartBetween(Position, to) ? 4 : 0) - far * 0.1f;
                line /= far;
                foreach (var g in All)
                {
                    Vector3 off = Walker.Flat(g.Position - Position);
                    float along = Vector3.Dot(off, line);
                    if (g != this && along > 0 && along < far && (off - line * along).sqrMagnitude < 2) worth++;
                }
                if (worth < least) { least = worth; pass = to; }
            }
        }

        void Lance()
        {
            lanceAt = 0;
            if (!Standing(mark) || Walker.Flat(mark.Position - Position).magnitude > LanceReach + mark.Girth + 1) return;
            float pace = walker.Velocity.magnitude;
            Sounds.Play(Noise.FleshHit, mark.Position + Vector3.up, 0.9f);
            mark.TakeHit(damage * (1.4f + pace * 0.24f), Position);
            if (pace > 4.5f) mark.Stagger(Position);
        }

        /// Rides about his home: ahead of it, back behind the others, up again at a trot, and never long in one place.
        void Patrol(King king)
        {
            Vector2 home = HomeNow(king);
            float now = Time.time, gone = Walker.Flat(king.Position - Position).magnitude, speed = king.Velocity.magnitude, front = CartFront(king) + 2.6f, rear = -CartRear(king) - 2.8f;
            Say("Riding");
            if (phase == Phase.Looking)
            {
                if (now < until && (speed < 0.5f || Along(king) > home.y - 5)) return;
                phase = Phase.None;
            }
            if (phase == Phase.Going)
            {
                Vector3 to = king.Beside(patrol.x, patrol.y);
                float away = Walker.Flat(to - Position).magnitude;
                if (away < 2.2f || now > giveUpAt || (There && now > begunAt + 1))
                {
                    bool leads = Along(king) > home.y; // only who is ahead of his place may stop
                    if (speed > 0.5f && now < giveUpAt && (!leads || Random.value < 0.6f)) { giveUpAt = Mathf.Min(giveUpAt, now + Random.Range(2f, 6f)); begunAt = now; if (away > 1) Go(to, speed + 0.6f, 1); return; }
                    if (speed > 0.5f && !leads) { phase = Phase.None; return; }
                    phase = Phase.Looking;
                    until = now + Random.Range(1.5f, speed > 0.5f ? 4f : 9f);
                    walker.Stop();
                    TurnTo(Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * king.Heading, 3);
                    if (figure != null && Random.value < 0.4f) figure.Play(Gesture.LookAround);
                    return;
                }
                Go(to, Mathf.Clamp(speed + away * 0.35f, 1.2f, Mathf.Max(pace, speed * 1.3f)), 1);
                return;
            }
            float reach = 4.5f * roves * Mathf.Lerp(0.4f, 1.3f, free), along = home.y + Random.Range(-reach, reach), side = CartSide(king) + 1.5f, across = home.x + Random.Range(-1.6f, 1.6f);
            if (home.y > front - 2) along = Mathf.Max(front, along);
            else if (home.y < rear + 2) along = Mathf.Min(rear, along);
            else if (RoomAt(king, 0, home.x) < side) along = home.y > 0 ? Mathf.Max(front, along) : Mathf.Min(rear, along);
            else { along = Mathf.Clamp(along, rear, front); across = home.x < 0 ? Mathf.Min(across, -side) : Mathf.Max(across, side); }
            bool canters = speed > 0.5f && free > 0.4f && Random.value < 0.25f; // a short canter ahead, and back again
            if (canters) { along = home.y > front - 2 ? Mathf.Max(along, home.y) + Random.Range(3f, 6f) : along; habits[(int)duty]++; }
            patrol = new Vector2(Fit(king, across, along), along);
            pace = canters ? Random.Range(4.8f, 5.6f) : Random.Range(2.6f, 4.6f);
            phase = Phase.Going;
            begunAt = now;
            giveUpAt = now + 14;
        }
    }
}
