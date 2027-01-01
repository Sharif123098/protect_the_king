using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// How a guard fights at arm's length: he watches the distance, steps in for a blow and out again, picks the spot he wants to hit, never strikes in the same moment as his neighbour, and falls the way he is struck.
    public sealed partial class Guard
    {
        BodyPart markPart;
        Vector3 mark3, sparring, struckFrom;
        float plane, swungAt = -9, winded, lungeFrom, lunge, struckBy, brokeOff;
        bool stabs, wards;

        /// His arms get heavy in a long fight.
        float Heavy => 1 + 0.35f * winded;

        /// Where the part he aims at is just now.
        Vector3 Mark(Threat t) => t.Body != null ? t.Body.Spot(markPart) : t.Position + Vector3.up * 1.1f;

        void BeginBlow(float now)
        {
            float distance = Walker.Flat(opponent.Position - Position).magnitude;
            if (distance > Arm + 0.5f) { nextBlow = now + 0.1f; return; }
            float lands = duty == Duty.Axeman ? Random.Range(0.5f, 0.68f) : duty == Duty.Halberd ? Random.Range(0.4f, 0.56f) : duty == Duty.Scout ? Random.Range(0.21f, 0.31f) : duty == Duty.Shield ? Random.Range(0.33f, 0.46f) : Random.Range(0.28f, 0.44f);
            lands *= (now < swungAt + 0.9f ? 0.82f : 1) * (1 + 0.3f * winded);
            // Two blades in one moment look like a drill, and get in each other's way.
            foreach (var g in All)
                if (g != this && g.opponent == opponent && g.landsAt > 0 && Mathf.Abs(g.landsAt - now - lands) < 0.16f) { nextBlow = now + Random.Range(0.12f, 0.32f); return; }
            nextBlow = now + BlowEvery * Random.Range(0.9f, 1.8f) * Slowness * Heavy * (Pressing(opponent) ? 0.75f : 1);
            Sounds.Play(Noise.Swing, Position + Vector3.up, 0.5f);
            if (rides || figure == null) { landsAt = now + Figure.ImpactTime(Gesture.Attack); if (figure != null) figure.Play(Gesture.Attack); return; }
            landsAt = now + lands;
            PickBlow(now);
            figure.Strike(mark3, plane, stabs, lands, Mathf.Clamp(damage * Skill / 17, 0.6f, 2));
            // So far he has to go in for his blade to reach it.
            float reach = opponent.Girth * 0.6f + (duty == Duty.Halberd ? 2.4f : duty == Duty.Outer ? 1.85f : duty == Duty.Axeman ? 1.15f : duty == Duty.Scout ? 1 : 1.2f);
            lunge = Mathf.Clamp(distance - reach, -0.2f, 1) / (lands * 0.7f);
            lungeFrom = now + lands * 0.3f;
            winded = Mathf.Min(1, winded + (duty == Duty.Axeman ? 0.11f : 0.06f));
        }

        /// What he goes for and from which side: what is open, and rather from where his blade is after the last blow.
        void PickBlow(float now)
        {
            float r = Random.value;
            markPart = r < 0.2f ? BodyPart.Head : r < 0.58f ? BodyPart.Chest : r < 0.76f ? BodyPart.Belly : r < 0.88f ? (Random.value < 0.5f ? BodyPart.ArmL : BodyPart.ArmR) : Random.value < 0.5f ? BodyPart.LegL : BodyPart.LegR;
            mark3 = Mark(opponent);
            float high = mark3.y - Position.y;
            if (high > 2.1f) { markPart = BodyPart.Belly; mark3 = Mark(opponent); high = mark3.y - Position.y; }
            bool pole = duty == Duty.Outer || duty == Duty.Halberd;
            stabs = Random.value < (duty == Duty.Outer ? 0.7f : duty == Duty.Halberd ? 0.35f : duty == Duty.Axeman ? 0 : duty == Duty.Scout ? 0.45f : 0.15f);
            float last = plane;
            if (stabs) plane = Mathf.Clamp01(high < 0.7f ? Random.Range(0.6f, 1) : Random.value);
            else if (pole) plane = Random.value < 0.5f ? Random.Range(-8f, 30f) : Random.Range(65f, 98f);
            else if (duty == Duty.Axeman) plane = Random.Range(-35f, 75f);
            else plane = now < swungAt + 1.5f ? last > 0 ? Random.Range(-95f, -30f) : Random.Range(25f, 115f) : Random.Range(-95f, 140f);
            if (!stabs && !pole)
            {
                if (high < 0.7f) plane = Mathf.Clamp(plane, -65, 78); // down at what creeps on the ground
                else if (high > 1.5f) plane = Mathf.Min(plane, 100);
                if (Mathf.Abs(plane - last) < 18) plane += plane > 0 ? -45 : 45;
            }
            swungAt = now;
        }

        /// While the blade is on its way: his eyes stay on the mark, and his feet carry him in.
        void Striking(float now)
        {
            if (rides || !Standing(opponent) || figure == null) return;
            mark3 = Mark(opponent);
            figure.Aim(mark3);
            if (now < lungeFrom) return;
            Vector3 to = Walker.Flat(opponent.Position - Position);
            if (lunge > 0 && to.magnitude < opponent.Girth + 0.8f) return;
            Dash(to.normalized * (lunge * Time.deltaTime));
        }

        /// A quick step in a fight, but never into the carriage or what pulls it.
        void Dash(Vector3 step)
        {
            float gap = Cart.Gap(Position + step);
            if (gap < 0.3f && gap <= Cart.Gap(Position)) return;
            walker.Nudge(step);
        }

        /// The blade is there. False: only air.
        void Strikes(float harm)
        {
            Vector3 to = Walker.Flat(opponent.Position - Position).normalized, way = to;
            if (!rides && !stabs) { float a = plane * Mathf.Deg2Rad; way = (to * 0.75f - new Vector3(to.z, 0, -to.x) * Mathf.Sin(a) - Vector3.up * Mathf.Cos(a) * 0.8f).normalized; }
            Threat.Aimed = !rides;
            opponent.TakeHit(harm * (1 - 0.2f * winded), rides ? opponent.Position + Vector3.up * 1.1f - to * (opponent.Girth * 0.7f) : mark3 - to * 0.08f, way, Weapon.Sword, false);
            Threat.Aimed = false;
            if (opponent.Alive && opponent.TryGetComponent<Creature>(out var beast)) beast.TurnOn(Life);
        }

        /// Between two blows: just out of reach, swaying round his side of it, in again when his moment comes. Set in every beat, walked in every frame.
        void Spar(Vector3 from, float distance, float bearing, float now)
        {
            walker.Stop();
            walker.Face(-from);
            sparring = Vector3.zero;
            if (landsAt > 0 || now < blockUntil || Floor) return;
            float wait = nextBlow - now;
            bool in_ = wait < 0.4f;
            float want = Arm + (in_ ? -0.1f : 0.28f + 0.3f * winded + 0.16f * Sway(0.35f, 5)), angle = (side >= 0 ? side * 60 + Mathf.Clamp(Mathf.DeltaAngle(side * 60, bearing), -24, 24) * 0.4f + 20 * Sway(0.2f, 6) : bearing) * Mathf.Deg2Rad;
            Vector3 off = Walker.Flat(opponent.Position + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * want - Position);
            float far = off.magnitude;
            if (far > (resting ? 0.35f : 0.12f)) { resting = false; sparring = off / far * Mathf.Min(far * 2.4f, in_ ? 2.2f : 1.3f); } else resting = true;
            if (figure != null && !rides && wait > 0.8f && now > brokeOff && Random.value < 0.05f)
            {
                // Only to see what it does.
                brokeOff = now + Random.Range(3f, 7f);
                PickBlow(now);
                figure.Strike(mark3, plane, stabs, 0.36f, 1, true);
                Sounds.Play(Noise.Swing, Position + Vector3.up, 0.25f);
            }
        }
        Vector3 sparPace;

        void Sparring()
        {
            if (opponent == null || !striking) sparring = Vector3.zero;
            if (sparring == Vector3.zero && sparPace == Vector3.zero) return;
            sparPace = Vector3.Lerp(sparPace, sparring, 1 - Mathf.Exp(-8 * Time.deltaTime));
            if (sparring == Vector3.zero && sparPace.sqrMagnitude < 0.0025f) { sparPace = Vector3.zero; return; }
            Dash(sparPace * Time.deltaTime);
        }

        void CatchBreath()
        {
            if (winded > 0) winded = Mathf.Max(0, winded - Beat * (opponent == null ? 0.06f : 0.012f));
            if (figure != null) figure.Tired = winded * 0.8f;
        }

        /// The claw that comes for him.
        Vector3 Claw(Threat t)
        {
            if (t.Body == null) return t.Position + Vector3.up * 1.4f;
            var hand = t.Body.Hand;
            return hand != null ? hand.position : t.Body.Head;
        }

        /// It has struck his shield: he feels how strong it is.
        void Holds(float hurt, Vector3 from)
        {
            float strong = Mathf.Clamp(hurt / 26, 0.4f, 1.9f) * (duty == Duty.Shield ? 0.75f : 1);
            if (figure != null) figure.Meet(strong);
            if (!rides) walker.Shove(Walker.Flat(Position - from).normalized * (1.3f * strong));
            winded = Mathf.Min(1, winded + 0.05f * strong);
        }

        // ---- Falling

        /// Throws him down with the speed he has, pushed from where he was struck.
        void Topples(bool lives)
        {
            Vector3 way = Walker.Flat(Position - struckFrom);
            way = way.sqrMagnitude > 0.01f ? way.normalized : -transform.forward;
            float hard = Mathf.Clamp(1.2f + struckBy * 0.075f, 1.4f, 5);
            figure.Topple(walker.Velocity, Position + Vector3.up * Random.Range(0.75f, 1.55f) - way * 0.15f + transform.right * Random.Range(-0.2f, 0.2f), way + Vector3.up * 0.12f, hard, lives);
        }

        /// He has come to rest somewhere: from now on that is where he is.
        void ComeToRest()
        {
            if (figure == null || !figure.Landed(out var feet, out var ahead)) return;
            if (down) { if (NavMesh.SamplePosition(feet, out var ground, 1.5f, NavMesh.AllAreas)) transform.position = ground.position; }
            else walker.Nudge(Walker.Flat(feet - Position));
            transform.rotation = Quaternion.LookRotation(ahead);
            walker.Face(ahead);
            figure.Laid();
        }
    }
}
