using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The guards who do not fight man to man: archers and gunners, who shoot past their comrades, and riders, who charge through the enemy.
    public sealed partial class Guard
    {
        const float BowRange = 25, GunRange = 30, TooNear = 3, ArrowSpeed = 36, Gallop = 8.4f, LanceReach = 2.7f;

        Threat mark; // whom he shoots at or charges
        Horse mount;
        Vector3 pass; // where a charge leads to
        Vector2 patrol; // right and ahead of the king
        float shotAt, nextShot, reloadAt, chooseMarkAt, passUntil, remountAt, lanceAt;
        bool passing, rides;

        bool Marksman => duty == Duty.Archer || duty == Duty.Gunner;
        /// Sits on his horse.
        public bool Rides => rides;

        /// Fights in his own way what comes near a place.
        bool Engage(Vector3 centre, float reach, bool onlyScary, Vector3 stand)
        {
            if (Marksman) return Snipe(centre, reach + 8, onlyScary, stand);
            if (rides) return Charge(centre, reach + 7, onlyScary);
            return Defend(centre, reach, onlyScary);
        }

        // ---- Bow and gun

        /// Shoots from a safe place. Only what comes too near is met with the blade or the butt of the gun.
        bool Snipe(Vector3 centre, float reach, bool onlyScary, Vector3 stand)
        {
            if (Defend(Position, 0, true, TooNear)) { shotAt = 0; mark = null; return true; }
            float now = Time.time, range = duty == Duty.Archer ? BowRange : GunRange;
            if (!Standing(mark) || (shotAt <= 0 && now >= chooseMarkAt)) { chooseMarkAt = now + 1.6f; mark = FindMark(centre, reach, range, onlyScary); }
            if (mark == null) { shotAt = 0; return false; }
            Vector3 way = Walker.Flat(mark.Position - Position);
            Say(now < nextShot && duty == Duty.Gunner && shotAt <= 0 ? "Loading" : "Shooting");
            float away = Walker.Flat(stand - Position).magnitude;
            if (shotAt <= 0 && away > (resting ? 2.2f : 0.8f)) { resting = false; walker.GoTo(stand, Mathf.Clamp(1.5f + away, 2, Run), 0.5f); walker.Face(way); return true; }
            resting = true;
            walker.Stop();
            walker.Face(way);
            if (shotAt > 0 || now < nextShot || now < winceAt || walker.Velocity.sqrMagnitude > 0.5f || Vector3.Angle(transform.forward, way) > 28) return true;
            if (!Volley.Clear(Position, mark.Position, this)) // a comrade stands before him: a step to the side
            {
                nextShot = now + 0.5f;
                walker.GoTo(Position + new Vector3(way.z, 0, -way.x).normalized * (Random.value < 0.5f ? 1.3f : -1.3f), 2.5f, 0.2f);
                resting = true;
                return true;
            }
            shotAt = now + Figure.ImpactTime(Gesture.Shoot);
            nextShot = now + (duty == Duty.Archer ? Random.Range(2f, 3.8f) : Random.Range(5.4f, 7.6f));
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
                if (!Standing(t) || (onlyScary && !t.ScaresKing)) continue;
                float far = (t.Position - Position).magnitude, off = (t.Position - centre).magnitude;
                if (far > range || off > reach || far < 1.5f) continue;
                int others = 0;
                foreach (var g in All) if (g != this && g.mark == t) others++;
                float worth = off + others * 3 + Random.Range(0f, 4f) - (duty == Duty.Gunner ? Mathf.Min(8, t.Full * 0.015f) : 0); // the big ones are for the guns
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
            if (mark.TryGetComponent<Walker>(out var runs)) to += runs.Velocity * (duty == Duty.Archer ? far / ArrowSpeed : 0.03f);
            to += Random.insideUnitSphere * spread;
            if (duty == Duty.Archer) Volley.Instance.Shoot(from, Volley.Aim(from, to, ArrowSpeed), damage * Random.Range(1.3f, 1.8f));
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

        /// His place when there is danger: behind king and cart, with a free view past them.
        Vector3 ShootingPlace(King king)
        {
            float hand = (place + (duty == Duty.Gunner ? 1 : 0)) % 2 == 0 ? -1 : 1, row = place / 2;
            Vector3 way = ToDanger(king);
            return king.Position + Outward(king.Rides ? new Vector2(hand * (2.5f + row * 1.2f), duty == Duty.Gunner ? 0.4f : -1.3f) : new Vector2(hand * (1.5f + row), -1.6f - (duty == Duty.Archer ? 0.9f : 0)), way);
        }

        /// Beside and behind the king while nothing happens.
        void MarchArmed(King king)
        {
            float hand = (place + (duty == Duty.Gunner ? 1 : 0)) % 2 == 0 ? -1 : 1, row = place / 2;
            Stay(king, new Vector2(Fit(hand * (2 + Sway(0.1f, 0) * 0.7f)), (duty == Duty.Gunner ? 2.6f : -3.4f) - row * 2.2f + Sway(0.07f, 1) * 1.1f), king.Velocity.magnitude, 1.7f, "Watching");
        }

        /// Both hands against the back of the cart.
        void Push(King king)
        {
            Vector3 slot = king.Beside(place % 2 == 0 ? -0.5f : 0.5f, -1.75f);
            Keep(slot, slot, king.Heading, 0, king.Heading, Run, 0.3f, "Pushing the cart");
            if (figure == null || Walker.Flat(slot - Position).sqrMagnitude > 0.5f || Time.time < nextWord) return;
            nextWord = Time.time + Random.Range(1.5f, 2.6f);
            figure.Play(Gesture.Block);
        }

        /// The axeman walks where a breakthrough is likely: now behind the king, now at his flank.
        void MarchHeavy(King king)
        {
            float hand = Sway(0.03f, 6) < 0 ? -1 : 1, across = mates < 2 ? hand : place % 2 == 0 ? -1 : 1;
            Stay(king, new Vector2(Fit(across * (1.9f + Sway(0.09f, 0) * 0.4f)), -2.1f + Sway(0.05f, 1) * 2.4f), king.Velocity.magnitude, 1.7f, "Guarding");
        }

        // ---- On horseback

        void Mount()
        {
            mount = GetComponentInChildren<Horse>();
            Saddle(mount != null);
        }

        void Saddle(bool up)
        {
            rides = up;
            if (walker != null) { if (up) walker.Setup(0.6f, 2.4f, 8, 3); else walker.Setup(0.45f, 1.8f, 12, 6); }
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
                if (now < passUntil && !walker.Arrived) { walker.GoTo(pass, Gallop, 1); return true; }
                passing = false;
            }
            if (far < 4.5f) RideOn(far > 0.3f ? way : transform.forward); // too near for a charge: first some way off
            else { walker.Face(way); walker.GoTo(mark.Position + way.normalized * 1.5f, Gallop, 0.3f); }
            return true;
        }

        void RideOn(Vector3 way)
        {
            passing = true;
            passUntil = Time.time + Random.Range(1.5f, 2.4f);
            pass = WalkOut(Position, Quaternion.Euler(0, Random.Range(-28f, 28f), 0) * way.normalized, Random.Range(9f, 14f));
        }

        void Lance()
        {
            lanceAt = 0;
            if (!Standing(mark) || Walker.Flat(mark.Position - Position).magnitude > LanceReach + mark.Girth + 1) return;
            float pace = walker.Velocity.magnitude;
            Sounds.Play(Noise.FleshHit, mark.Position + Vector3.up, 0.9f);
            mark.TakeHit(damage * (1.4f + pace * 0.24f), Position);
            if (pace > 5) mark.Stagger(Position);
        }

        /// Rides ahead, waits, falls back behind the others, and comes up again at a trot: never long in one place.
        void Patrol(King king)
        {
            float now = Time.time, gone = Walker.Flat(king.Position - Position).magnitude, speed = king.Velocity.magnitude;
            Say("Riding");
            if (gone > 45) { phase = Phase.None; walker.GoTo(king.Beside(Fit(2.4f), -6), Gallop); return; }
            if (phase == Phase.Looking)
            {
                if (now < until && (speed < 0.5f || Along(king) > -9)) return;
                phase = Phase.None;
            }
            if (phase == Phase.Going)
            {
                Vector3 to = king.Beside(patrol.x, patrol.y);
                float away = Walker.Flat(to - Position).magnitude;
                if (away < 2.2f || now > giveUpAt || (walker.Arrived && now > begunAt + 1))
                {
                    if (speed > 0.5f && Random.value < 0.5f && now < giveUpAt) { giveUpAt = now + Random.Range(2f, 5f); begunAt = now; if (away > 1) walker.GoTo(to, speed + 1, 1); return; }
                    phase = Phase.Looking;
                    until = now + Random.Range(1.5f, speed > 0.5f ? 4f : 9f);
                    walker.Stop();
                    TurnTo(Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * king.Heading, 3);
                    if (figure != null && Random.value < 0.4f) figure.Play(Gesture.LookAround);
                    return;
                }
                walker.GoTo(to, Mathf.Clamp(speed + away * 0.45f, 1.6f, pace), 1);
                return;
            }
            // The two riders keep to different ends of the column.
            bool front = place % 2 == 0 ^ Sway(0.02f, 7) > 0.3f;
            hand = Random.value < 0.5f ? -1 : 1;
            patrol = new Vector2(Fit(hand * Random.Range(1.9f, 3.6f)), front ? Random.Range(9f, 19f) : Random.Range(-13f, -6f));
            pace = Random.Range(3.4f, 6.6f);
            phase = Phase.Going;
            begunAt = now;
            giveUpAt = now + 9;
        }
    }
}
