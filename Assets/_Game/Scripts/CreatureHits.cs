using UnityEngine;
using UnityEngine.AI;

namespace ProtectTheKing
{
    /// What blows do to it: which part they strike, how it is thrown, how it falls, and what the commander feels and earns.
    public sealed partial class Creature
    {
        const float Unguarded = 2.2f, Skull = 1.8f, Brain = 2.6f; // how much more a blow does to one that suspects nothing, to its head, and a shot that goes right into the skull

        static readonly int[] worths = { 7, 14, 18, 12, 4 };
        static readonly string[] names = { "Robber", "Stalker", "Rootfiend", "Wraith", "Walking dead" };
        static readonly float[] sways = { 1.05f, 0.8f, 0.75f, 0.9f, 1 }; // how much each kind is thrown

        Blow hit;
        Vector3 hitPlace, slide;
        BodyPart part;
        bool caught, maimed; // caught: it suspected nothing
        float downUntil, spun; // spun: degrees per second that its body still turns

        bool warded; // the blow that lands right now meets his own weapon

        /// How much more or less a blow does, before it does it.
        float Weigh(Blow blow)
        {
            float more = Weighs(blow);
            warded = !blow.mine && Wards(blow);
            if (warded) more *= 0.12f;
            // On the carriage nobody dies: he is thrown out first, see Fling.
            if (OnBoard && blow.damage * more >= Threat.Health - 1) { mortal = true; more = Mathf.Max(0, Threat.Health - 1) / Mathf.Max(0.1f, blow.damage); }
            return more;
        }

        /// A man with a weapon in his hand does not simply let himself be struck by the guards: what he sees coming he often turns aside.
        bool Wards(Blow blow) =>
            Kind == Kind.Thief && State == CreatureState.Attacking && stage == Stage.None && blow.weapon == Weapon.Sword && landsAt <= 0 && Time.time > downUntil && Time.time > busyUntil && Vector3.Dot(transform.forward, blow.way) < -0.35f && Random.value < 0.34f;

        /// His weapon rings, his arm is thrown aside, and he stands.
        void Ward()
        {
            warded = false;
            body.Give(BodyPart.ArmR, hitPlace, hit.way, 0.8f, hit.weapon, false);
            Sounds.Play(Noise.SteelHit, hitPlace, 0.8f);
        }

        float Weighs(Blow blow)
        {
            hit = blow;
            hitAt = Time.time;
            hitPlace = blow.place;
            going = stage == Stage.Fall ? fallSpeed : walker != null ? walker.Velocity : Vector3.zero; // before the blow changes it
            bool blunt = !blow.mine && blow.weapon == Weapon.Sword;
            if (blunt && !Threat.Aimed) hitPlace += Vector3.up * Random.Range(-0.8f, 0.55f); // the guards strike where they can
            part = body.PartAt(ref hitPlace, blow.way, blow.weapon != Weapon.Sword, out _);
            caught = Threat.Hidden && State == CreatureState.Hidden && wary < 1;
            if (!blow.mine) return caught ? 1.6f : 1;
            // Nothing but a shot into the skull fells a fresh one at once, and only the smaller kinds: otherwise nobody would need an escort.
            float more = part == BodyPart.Head ? IsChampion || Clean(blow) ? Brain : Skull : part >= BodyPart.ArmL ? 0.85f : 1;
            if (caught) more *= Unguarded;
            else if (Exposed) more = part == heart ? 3 : 2;
            else if (Time.time < openUntil) more *= 1.6f; // he has made it open himself
            else if (Time.time < downUntil) more *= 1.35f;
            return more;
        }

        float Hard => (hit.weapon == Weapon.Gun ? 1.8f : hit.weapon == Weapon.Bow ? 0.45f + hit.damage * 0.009f : hit.mine ? Mathf.Clamp(hit.damage / 36, 0.8f, 1.7f) : Mathf.Clamp(hit.damage / 26, 0.55f, 1.5f)) * (hit.mine ? 1 : 0.8f);

        Bursts.Matter Matter => Kind == Kind.Rootfiend ? Bursts.Matter.Bark : Kind == Kind.Wraith ? Bursts.Matter.Ghost : Bursts.Matter.Flesh;

        void React(float loss)
        {
            float hard = Hard, share = loss / Mathf.Max(1, full);
            bool counter = Time.time < openUntil || Exposed, point = hit.weapon == Weapon.Gun && hit.mine && Ambushes.Eye != null && (Ambushes.Eye.position - Position).sqrMagnitude < 30;
            body.Give(part, hitPlace, hit.way, hard * sways[(int)Kind], hit.weapon, share > 0.13f);
            body.Push(hitPlace, hit.way, Kick * 0.6f);
            if (hit.mine || Random.value < 0.4f) Bursts.At(hitPlace, hit.way, Matter, hit.mine ? 0.6f + hard * 0.5f : 0.4f);
            Scar(hard);
            Shout(false);
            if (!hit.mine)
            {
                // The men throw it about as well: a step back for every blow, and now and then off its feet.
                if (stage != Stage.None || State == CreatureState.Hidden) return;
                if (walker != null) walker.Shove(Walker.Flat(hit.way) * (hard * (Kind == Kind.Rootfiend ? 0.15f : Kind == Kind.Stalker ? 0.7f : 1.7f)));
                if (IsChampion || Time.time < downUntil || State != CreatureState.Attacking || Kind == Kind.Rootfiend) return;
                bool quick = Walker.Flat(going).magnitude > (Kind == Kind.Zombie ? 1.1f : 1.8f);
                if (Feels && share > 0.14f && Random.value < 0.45f && (quick ? Tripped(share) : Hurts(share))) return;
                if (Random.value < (Kind == Kind.Stalker ? share > 0.1f ? 0.12f : 0 : share > 0.3f ? 0.3f : share > 0.16f && part >= BodyPart.LegL ? 0.18f : 0)) Knock();
                return;
            }
            HitMark.Show(part == BodyPart.Head || caught || counter ? HitMark.Of.Head : HitMark.Of.Body, hard);
            Feel.Stop(part == BodyPart.Head || caught || counter ? 0.055f : 0.022f + 0.015f * hard);
            Feel.Shake(0.07f + 0.07f * hard);
            if (stage != Stage.None) return; // up there other things happen to it
            if (walker != null && State != CreatureState.Hidden) walker.Shove(Walker.Flat(hit.way) * (hard * (Kind == Kind.Rootfiend ? 0.3f : Kind == Kind.Stalker ? 1 : 2.2f)));
            if (IsChampion)
            {
                // It stays on its feet, but its skull rings.
                if (part == BodyPart.Head && State == CreatureState.Attacking && Time.time > reelAt) { reelAt = Time.time + 4; Flinch(1.5f); Rumble(0.15f); }
                return;
            }
            bool leg = part >= BodyPart.LegL, runs = Walker.Flat(going).magnitude > (Kind == Kind.Zombie ? 1.1f : 1.8f);
            if (leg && Kind != Kind.Rootfiend && Kind != Kind.Wraith && share > 0.1f) Lame();
            if (Kind == Kind.Zombie && State == CreatureState.Attacking && share > 0.2f) Break();
            if (Time.time < downUntil || State != CreatureState.Attacking) return;
            if (point && Kind != Kind.Rootfiend)
            {
                // From near by: it is lifted off its feet and slides away.
                if (walker != null) walker.Shove(Walker.Flat(hit.way).normalized * (Kind == Kind.Stalker ? 4 : 7));
                Knock();
                return;
            }
            // The leg it was running on is gone, but all the rest of it still goes on.
            if (leg && runs && Topples && !Feels) { Knock(); return; }
            if (Feels && (runs && Tripped(share) || Hurts(share))) return;
            // Off its feet: a ball from near by, the last stroke of a row, a leg that gives way.
            float chance = share < 0.14f ? 0 : (hard - 0.9f) * 0.6f + (part >= BodyPart.LegL ? 0.22f : 0) + (part == BodyPart.Head ? 0.12f : 0);
            if (Kind == Kind.Stalker || Kind == Kind.Rootfiend) chance = share > 0.24f ? 0.5f : share > 0.16f ? 0.12f : 0;
            if (counter && share > 0.1f) chance += 0.3f;
            if (Random.value < chance) Knock();
        }

        /// What is left to see of the blow, on its skin and on the ground.
        void Scar(float hard)
        {
            if (hit.weapon != Weapon.Bow)
            {
                Vector3 along = hit.mine && hit.weapon == Weapon.Sword ? Vector3.ProjectOnPlane(hit.way, Ambushes.Eye != null ? Ambushes.Eye.forward : transform.forward) : Random.onUnitSphere;
                body.Gash(hitPlace, hit.mine && Ambushes.Eye != null ? Ambushes.Eye.forward : hit.way, along, hit.weapon == Weapon.Gun, 0.7f + 0.4f * hard);
            }
            if (Matter == Bursts.Matter.Flesh && stage == Stage.None && Random.value < (hit.mine ? 0.85f : 0.35f)) Gashes.Drip(hitPlace, hit.way, Random.Range(0.06f, 0.13f) * (0.7f + 0.6f * hard));
        }

        /// The dead lose an arm and come on all the same.
        void Break()
        {
            if (part != BodyPart.ArmL && part != BodyPart.ArmR || maimed || !(hit.weapon == Weapon.Gun || hit.weapon == Weapon.Sword && hit.damage > 42) || Random.value >= 0.35f || !body.Lose(part, out var off)) return;
            maimed = true;
            Bursts.At(off, hit.way, Bursts.Matter.Bone, 1.3f);
            Sounds.Play(Noise.Crunch, off);
        }

        /// Down, and up again after a moment.
        void Knock()
        {
            pain = landsAt = feignAt = 0;
            Letgo();
            bool fresh = Time.time - hitAt < 0.1f, leg = part >= BodyPart.LegL;
            if (body.Topple(going, fresh ? hitPlace : body.Spot(BodyPart.Belly), hit.way, fresh ? Kick : 0, false, fresh && leg ? part - BodyPart.LegL : -1, leg ? 0.35f : 0.15f))
            {
                standAt = Time.time + Random.Range(1.2f, 1.9f);
                downUntil = busyUntil = Time.time + 1;
                if (walker != null) walker.Freeze();
            }
            else
            {
                body.Play(CreatureMove.Down);
                downUntil = busyUntil = Time.time + body.Length(CreatureMove.Down) * 0.94f;
                if (walker != null) walker.Stop();
            }
            wish = Vector3.zero;
            if (act != Act.Prowl && (Kind == Kind.Thief || Kind == Kind.Stalker)) Begin(Act.Prowl, Random.Range(3f, 5f));
        }

        void Shout(bool dies)
        {
            Noise noise = Kind == Kind.Rootfiend ? Noise.WoodHit : Kind == Kind.Wraith ? Noise.LightsDie : part == BodyPart.Head && (hit.mine || dies) ? Noise.Crunch : hit.mine && hit.weapon == Weapon.Sword && (dies || hit.damage > 48) ? Noise.Slash : Noise.FleshHit;
            Sounds.Play(noise, hitPlace, hit.mine ? 1 : 0.7f);
        }

        /// Its last blow: thrown back, spun round, down on its knees or in pieces, as it was struck.
        void Death(bool silent)
        {
            float hard = Hard * (hit.mine ? 1.15f : 1);
            body.Give(part, hitPlace, hit.way, hard * sways[(int)Kind], hit.weapon, false);
            Bursts.At(hitPlace, hit.way, Matter, 0.7f + hard * 0.7f);
            Scar(hard);
            Shout(true);
            if (hit.mine && home != null && Threat.Nearest(Position, 30, true) == null) Feel.Slow(0.55f); // the last one: one sees it fall
            if (Kind == Kind.Zombie && hit.mine && Random.value < (hit.weapon == Weapon.Gun ? 0.6f : hit.weapon == Weapon.Sword && hit.damage > 45 ? 0.5f : 0.08f) && body.Lose(part, out var off))
            {
                maimed = true;
                Bursts.At(off, hit.way, Bursts.Matter.Bone, 1.6f);
                Sounds.Play(Noise.Crunch, off);
            }
            downUntil = 0;
            if (home != null && hit.mine) home.ByCommander++;
            if (!hit.mine) return;
            HitMark.Show(HitMark.Of.Kill, hard);
            Feel.Stop(0.05f + 0.02f * hard);
            Feel.Shake(0.16f + 0.1f * hard);
            Praise(silent);
        }

        void Praise(bool silent)
        {
            int worth = worths[(int)Kind];
            bool strikes = landsAt > 0 && prey != null && prey.Standing;
            var king = King.Instance;
            if (silent) Renown.Earn(worth + 9, "Silent kill");
            else if (strikes && prey.Who == Who.King) Renown.Earn(worth + 14, "Saved the king");
            else if (strikes && prey.Who == Who.Guard && prey.Share < 0.45f) Renown.Earn(worth + 8, "Saved one of your men");
            else if (part == BodyPart.Head) Renown.Earn(worth + 5, hit.weapon == Weapon.Sword ? "Clean cut" : "Clean shot");
            else if (king != null && Walker.Flat(king.Position - Position).sqrMagnitude < 25) Renown.Earn(worth + 4, "At the last moment");
            else Renown.Earn(worth, names[(int)Kind] + " slain");
        }

        /// The dead body still goes on for a little, but not through walls.
        void Slide(float dt)
        {
            if (spun != 0) { transform.Rotate(0, spun * dt, 0); spun = Mathf.Abs(spun) < 8 ? 0 : spun * Mathf.Exp(-3.2f * dt); }
            if (slide == Vector3.zero) return;
            Vector3 step = slide * dt;
            slide *= Mathf.Exp(-5 * dt);
            if (slide.sqrMagnitude < 0.04f) slide = Vector3.zero;
            if (NavMesh.Raycast(Position, Position + step, out _, NavMesh.AllAreas)) { slide = Vector3.zero; return; }
            if (OnGround(Position + step, 0.6f, out var place)) transform.position = place;
        }
    }
}
