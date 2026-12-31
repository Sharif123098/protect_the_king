using UnityEngine;

namespace ProtectTheKing
{
    /// How the dead go about it: they wait below or upon the ground, or walk out of the fog, never hurry, and hardly ever stop. Some of them run.
    public sealed partial class Creature
    {
        const int Bloated = 2, Halved = 4, Looks = 5; // variants of the body
        const float LeftBehind = 38; // metres from the king

        float sprint; // how fast it will run once it has made up its mind, as a part of its rush; 0: it never does

        int Look => body.Variant % Looks;

        /// How much more or less one bears than its kind.
        float Sturdy()
        {
            if (Kind != Kind.Zombie) return 1;
            return (Look == Bloated ? 2.1f : Look == Halved ? 0.7f : Look == 1 ? 1.35f : 1) * Random.Range(0.85f, 1.15f);
        }

        /// Into its grave, down on the ground, or onto its feet.
        void LieDown()
        {
            brisk = Random.Range(0.7f, 1.35f) * (Look == Bloated ? 0.75f : Look == Halved ? 0.8f : 1);
            sprint = Look != Bloated && Look != Halved && band != null && Random.value < band.runners ? Random.Range(1.8f, 2.25f) : 0;
            if (hiding == Hiding.Usual) hiding = Random.value < 0.65f ? Hiding.Grave : Hiding.Corpse;
            Threat.Open = hiding != Hiding.Grave;
            body.SetEyes(false);
            if (hiding == Hiding.Fog) { State = CreatureState.Attacking; Begin(Act.Close, 0); return; }
            if (hiding == Hiding.Trail) { State = CreatureState.Stalking; Begin(Act.Trail, 0); return; }
            body.Buried = hiding == Hiding.Grave;
            body.Hide(true);
        }

        /// What held it up lets go of it. Those whom nobody sees are simply not there any more.
        void Crumble()
        {
            if (body.Buried && State == CreatureState.Hidden || !body.Seen) { Sleep(); return; }
            if (State == CreatureState.Hidden && hiding == Hiding.Corpse)
            {
                // A dead man on the ground, and he stays one.
                State = CreatureState.Dead;
                goneAt = Time.time + 5;
                walker.Lie(true);
                return;
            }
            State = CreatureState.Fleeing;
            goneAt = Time.time + Random.Range(0.2f, 5f);
            landsAt = busyUntil = 0;
            body.LookAhead();
        }

        /// Not everyone stays dead who has just been killed again.
        bool Rises() => Kind == Kind.Zombie && !IsChampion && rises == 0 && !Journey.Over && Random.value < 0.22f;

        void Return()
        {
            riseAt = 0;
            if (Journey.Over) return;
            rises++;
            State = CreatureState.Attacking;
            walker.Lie(false);
            Threat.Setup(Self.title, full * 0.45f, true, Self.girth);
            before = Threat.Health;
            pain = landsAt = 0;
            if (body.Lies) transform.rotation = Quaternion.LookRotation(body.Upward);
            float seconds = body.Return();
            body.Mood = CreatureMood.Hunt;
            busyUntil = downUntil = Time.time + seconds * 0.92f;
            prey = null;
            Cry(calls);
            Begin(Act.Close, 0);
        }

        void Shamble(King king, float away, float now)
        {
            if (State == CreatureState.Hidden)
            {
                bool found = body.Buried ? Random.value < 0.15f && Discovered(2, 1.1f) : Discovered(3.5f, 1.5f);
                if (found && act == Act.Wait) { band.sprung = true; Begin(Act.Rouse, 0); }
                else if (act == Act.Wait && band.sprung) Begin(Act.Rouse, Random.value < 0.3f ? 0 : Random.Range(0.5f, 3.5f + band.size * 0.6f)); // one grave after the other
                else if (act == Act.Rouse && now >= actUntil) Rise();
                return;
            }
            if (now > groanAt) { groanAt = now + Random.Range(5f, 14f); Cry(calls, State == CreatureState.Stalking ? 1.3f : 0.9f); }
            if (State == CreatureState.Stalking) { Tag(king, away, now); return; }
            if (Life.Nearest(Position, Alone) == null && away > (Vector3.Dot(Position - king.Position, king.Heading) > 0 ? LeftBehind * 1.4f : LeftBehind) && !Ambushes.InView(Position, 1.5f)) { if (IsChampion) Flee(); else Sleep(); return; }

            if (act == Act.Strike) { if (prey != quarry && !IsChampion) prey = null; Begin(Act.Skulk, Random.Range(0.1f, 1.3f)); return; }
            if (prey == null || !prey.Standing || now > actUntil && act == Act.Close) { prey = Choose(king); actUntil = act == Act.Skulk ? actUntil : now + 7; }
            if (prey == null) { Flee(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            float far = to.magnitude, gap = Gap(prey, far);
            body.LookAt(prey.Position + Vector3.up * 1.45f);
            if (act == Act.Skulk)
            {
                walker.Stop();
                walker.Face(to);
                if (now < actUntil) return;
                Begin(Act.Close, 7);
            }
            if (sprint > 0 && !raging && (gap < (band.runners >= 1 ? 34 : 13) || pain > 0) && Random.value < 0.25f)
            {
                // It has remembered how one runs.
                raging = true;
                brisk = sprint;
                body.SetEyes(true);
                Cry(attacks, 1.4f);
            }
            if (gap < Reach)
            {
                walker.Face(to);
                walker.Stop();
                if (MayStrike()) Strike(Pick(gap));
                return;
            }
            // Somebody bars its way: he has to go first.
            if ((bound ? stuck > 2 || now > struckAt + 9 : now > struckAt + 2) && InTheWay(prey, Reach * 0.9f) is Life block && Random.value < 0.5f)
            {
                prey = block;
                walker.Stop();
                walker.Face(block.Position - Position);
                if (MayStrike()) Strike(Pick(1));
                return;
            }
            if (Look != Halved && !body.Crippled && !Walled(prey))
            {
                // A stone from further off, or it simply lets itself fall forward onto somebody.
                if (gap > 5 && gap < 13 && now > stoneAt) { stoneAt = now + Random.Range(9f, 26f); if (Random.value < 0.35f && MayStrike()) { Strike(CreatureMove.Hurl); return; } }
                if (gap > 2.3f && gap < 3.1f && Random.value < 0.12f && MayStrike()) { Strike(CreatureMove.Long); return; }
            }
            Vector3 way = to / Mathf.Max(far, 0.1f), across = new Vector3(way.z, 0, -way.x);
            goal = Before(prey, to, far, 1.2f) + (far > 4 ? across * (Mathf.Sin(now * 0.7f + seed) * Mathf.Min(2.5f, far * 0.2f)) : Vector3.zero);
            float unsteady = raging ? 1 : 0.65f + 0.7f * Mathf.PerlinNoise(now * 0.6f, seed);
            walker.GoTo(goal, (gap < 8 ? Rush : Mathf.Max(Pace, Rush * 0.8f)) * unsteady * (bound ? 1.2f : 1), 0.3f);
            Doubt(now);
        }

        /// Follows the column at the edge of the fog, for a long time. One hears it more than one sees it.
        void Tag(King king, float away, float now)
        {
            hunted += Beat;
            if (band.sprung) waited += Beat;
            if (hunted > band.patience || waited > band.later || Life.Nearest(Position, 5) != null)
            {
                State = CreatureState.Attacking;
                body.Mood = CreatureMood.Hunt;
                Begin(Act.Close, 0);
                return;
            }
            float behind = Ambushes.Ring * (1 + 0.3f * Mathf.Sin(seed));
            Vector3 wayBack = -king.Heading, across = new Vector3(wayBack.z, 0, -wayBack.x);
            goal = king.Position + wayBack * behind + across * (Mathf.Sin(seed * 3) * 5);
            if (away < behind * 0.8f) { walker.Stop(); walker.Face(king.Position - Position); return; }
            walker.GoTo(goal, Mathf.Max(Pace, king.Velocity.magnitude * (away > behind * 1.3f ? 1.4f : 1.05f)), 1.5f);
        }
    }
}
