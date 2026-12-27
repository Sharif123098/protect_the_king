using UnityEngine;

namespace ProtectTheKing
{
    /// The hanged, who dangle from a bough beside the road until the carriage is past, and the thief, who wants nothing but a torch. And what each kind does at the carriage that no other does.
    public sealed partial class Creature
    {
        const float Rope = 1.05f, Neck = 1.55f; // metres

        GameObject rope;
        Vector3 knot; // where it is tied
        float snapAt, twist;
        CarriedLight stolen;

        // ---- On a rope

        /// Call right after Lurk in a camp. from: the place on the bough.
        internal void Dangle(Vector3 from)
        {
            Enter(Stage.Hang);
            walker.Lie(true);
            knot = from;
            twist = Random.Range(0f, 360f);
            snapAt = 0;
            State = CreatureState.Hidden;
            Threat.Hidden = Threat.Open = true;
            manner = Manner.None;
            sprint = 0;
            body.Behave(Manner.Stand, true);
            body.Hide(false);
            body.SetEyes(false);
            stirred = false;
            soundAt = 0;
            rope = TrickProps.Noose();
            Swings(Time.time);
            body.Carrier = rope.transform; // it swings, it does not walk
        }

        void CutRope() { if (rope != null) { body.Carrier = null; TrickProps.PutNoose(ref rope); } }

        void Swings(float now)
        {
            float wide = stirred ? 7 : 3.5f;
            var way = Quaternion.Euler(wide * Mathf.Sin(now * 1.25f + seed), 0, wide * 0.7f * Mathf.Sin(now * 1.02f + seed * 2));
            rope.transform.SetPositionAndRotation(knot, way);
            transform.SetPositionAndRotation(knot + way * Vector3.down * (Rope + Neck * body.Tall), way * Quaternion.Euler(0, twist + 38 * Mathf.Sin(now * 0.23f + seed), 0));
        }

        void Dangles(King king, float now)
        {
            Vector3 off = Walker.Flat(king.Position - Position);
            float away = off.magnitude;
            if (away > 26) return;
            if (now > soundAt) { soundAt = now + Random.Range(2.2f, 4.5f); Sounds.Play(Noise.CartRoll, knot, 0.7f); } // the rope creaks
            if (!stirred && away < 11)
            {
                // The dead do not open their eyes.
                stirred = true;
                body.SetEyes(true);
                Cry(calls, 0.5f);
            }
            if (stirred) body.LookAt(king.Position + Vector3.up * 1.6f);
            if (snapAt > 0) { if (now >= snapAt) Snap(); return; }
            float past = Vector3.Dot(off, king.Heading);
            if (past > 2 || band != null && band.sprung) snapAt = now + Random.Range(0.1f, 1.6f); // behind his back
            else if (away < 7 && king.Velocity.sqrMagnitude < 0.1f && Random.value < 0.03f) snapAt = now;
        }

        void Snap()
        {
            CutRope();
            Sounds.Play(Noise.TwigSnap, knot, 2);
            Spring(1.2f);
            Drop(Walker.Flat(hit.mine && Time.time < struckBy + 0.2f ? hit.way : Vector3.zero));
        }

        // ---- The thief

        /// Call right after Lurk in the bushes.
        internal void Covet() { Enter(Stage.Dash); stirred = false; body.Hide(true); body.SetEyes(false); }

        void Dashes(King king, float now)
        {
            if (!stirred)
            {
                if (Walker.Flat(king.Position - Position).sqrMagnitude > 24 * 24) return;
                var man = Man(Duty.Torch);
                if (man == null || Walker.Flat(man.Position - Position).sqrMagnitude > 17 * 17)
                {
                    if (Vector3.Dot(king.Position - Position, king.Heading) > 4) { stage = Stage.None; Reveal(); } // no light here: then blood
                    return;
                }
                stirred = true;
                victim = quarry = man;
                aim = Quarry.Torch;
                Aims.Drawn[(int)aim]++;
                Spring(1.5f);
                body.Hide(false, 0.5f);
                stageAt = now;
            }
            if (victim == null || !victim.Standing || now > stageAt + 9) { victim = null; stage = Stage.None; Begin(Act.Prowl, 1); return; }
            Vector3 to = Walker.Flat(victim.Position - Position);
            body.LookAt(victim.Position + Vector3.up * 1.6f);
            walker.GoTo(victim.Position, to.sqrMagnitude > 16 ? 5 : 3.4f, 1.25f);
            if (to.sqrMagnitude > 2.6f) return;
            // It leaps at his hand and has it.
            if (!victim.TryGetComponent(out stolen) || stolen.Burn < 0.5f) { stolen = null; stage = Stage.None; return; }
            Ambushes.Darken(stolen, 45);
            Aims.Blows[(int)aim]++;
            Aims.Hits[(int)aim]++;
            body.Play(CreatureMove.Attack);
            body.Dress(Costume.Thief);
            victim.TakeHit(6, Position);
            Cry(calls, 1.8f);
            Enter(Stage.Loot);
            goal = Away(king.Position, 46, 40);
            CommandScreen.Say("It has stolen a torch! Shoot at the light!");
            if (victim.TryGetComponent<Guard>(out var robbed)) Speech.Say(robbed, Random.value < 0.5f ? "My torch! It took my torch!" : "I cannot see! Captain!", 1);
        }

        void Loots(King king, float now)
        {
            body.LookAhead();
            walker.Face(Vector3.zero);
            walker.GoTo(goal, 3.9f, 1.5f); // slowly enough for one good shot, or two
            if (Blocked(now)) goal = Away(king.Position, 46, 70);
            if (now > soundAt) { soundAt = now + Random.Range(1.5f, 2.6f); Cry(calls, 1.3f); }
            if (now < stageAt + 15 && Walker.Flat(goal - Position).sqrMagnitude > 6) return;
            // Gone with it.
            GiveBack(false);
            State = CreatureState.Fleeing;
            goneAt = now;
            body.SetEyes(false);
        }

        /// The torch falls. home: he gets it back, otherwise he has to light another.
        void GiveBack(bool home)
        {
            stage = Stage.None;
            victim = null;
            body.Quench();
            if (stolen == null) return;
            Ambushes.Darken(stolen, home ? 1.5f : 12);
            stolen = null;
            if (!home) return;
            CommandScreen.Say("The torch is ours again.");
            if (hit.mine) Renown.Earn(12, "Light brought back");
        }

        // ---- At the carriage and among the men every kind has its own way

        static float rockSaid = -99;

        /// What a blow of this kind does besides the wound. Crawlers climb, see Climbs; stalkers strike and are gone.
        void Habit(Life who, bool walled)
        {
            switch (Kind)
            {
                case Kind.Rootfiend:
                    // Its roots grow into the wheels.
                    if (!walled || gripsWheel || IsChampion || Random.value > 0.6f) break;
                    gripsWheel = Cart.Instance.Grab();
                    if (gripsWheel) CommandScreen.Say("Its roots are in the wheels! Cut it down!");
                    break;
                case Kind.Zombie:
                    // Many hands: they rock it.
                    if (!walled) break;
                    int many = 0;
                    foreach (var other in All) if (other.Kind == Kind.Zombie && other.State == CreatureState.Attacking && !other.Aloft && Cart.Gap(other.Position) < 2) many++;
                    if (many < 3) break;
                    Cart.Instance.Struck(Position, 1.3f);
                    if (Time.time < rockSaid + 60 && Time.time > rockSaid) break;
                    rockSaid = Time.time;
                    CommandScreen.Say("They are rocking the carriage! Get them off it!");
                    break;
                case Kind.Wraith:
                    // Where she touches somebody, it becomes dark.
                    NightLights.Snuff(who.Position, 8, 4);
                    Sounds.Play(Noise.LightsDie, who.Position, 0.8f);
                    break;
            }
        }
    }
}
