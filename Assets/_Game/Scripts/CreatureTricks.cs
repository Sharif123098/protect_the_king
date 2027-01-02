using UnityEngine;

namespace ProtectTheKing
{
    /// Those that do not simply come running. One lies on a bough and lets itself fall onto the carriage. And one carries a torch and walks among the men. The hanged and the thief are in CreatureThieves.cs.
    public sealed partial class Creature
    {
        /// Perch: on the bough. Leap: in the air. Roof: on the carriage. Fall: thrown off. Pose: stands there like one of the men. March: walks among them. Hang: on a rope. Dash: after a torch. Loot: away with it. Beg, Dart, Wrench, Drag: see CreatureKidnap.cs.
        enum Stage { None, Perch, Leap, Roof, Fall, Pose, March, Hang, Dash, Loot, Beg, Dart, Wrench, Drag, Climb, Break, Inside, Threaten, Lead, Flung }

        const float LeapTime = 0.62f; // seconds
        static float RoofTop => Cart.Instance.RoofHigh;

        Stage stage;
        float stageAt, clutch, stampAt, nextStamp, stillSince, soundAt, besideFor, gazedAt, nextLine;
        int stamps, mostStamps;
        bool stirred, aboardWas, gripsWheel, counted;
        Transform nest, hull; // where it hangs among the others; the carriage, while it jumps at it
        Vector3 leapFrom, leapTo, fallSpeed, roofGoal;
        Life victim;

        /// Off the roof, out of the coat, back among the others.
        void Unstage()
        {
            if (transform.parent != nest) transform.SetParent(nest, true);
            LetWheel();
            LetKing();
            stage = Stage.None;
            body.Carrier = null;
            victim = null;
            stampAt = 0;
            stirred = false;
            CutRope();
        }

        void Enter(Stage next) { stage = next; stageAt = Time.time; }

        /// From now on everybody knows of it.
        void Spring(float loud)
        {
            Threat.Hidden = false;
            Threat.Open = true;
            State = CreatureState.Attacking;
            if (!Met) metAt = Time.time;
            Met = true;
            if (band != null) band.sprung = true;
            if (home != null) home.Found = true;
            body.Mood = CreatureMood.Hunt;
            body.SetEyes(true);
            Cry(attacks, loud);
        }

        /// Five times a second instead of all else.
        void Perform(King king, float now)
        {
            switch (stage)
            {
                case Stage.Perch: Lurks(king, now); break;
                case Stage.Roof: Rages(king, now); break;
                case Stage.Pose: Poses(king, now); break;
                case Stage.March: Marches(king, now); break;
                case Stage.Hang: Dangles(king, now); break;
                case Stage.Dash: Dashes(king, now); break;
                case Stage.Loot: Loots(king, now); break;
                case Stage.Beg: Begs(king, now); break;
                case Stage.Dart: Darts(king, now); break;
                case Stage.Wrench: Wrenches(king, now); break;
                case Stage.Drag: Drags(king, now); break;
                case Stage.Climb: case Stage.Break: case Stage.Inside: case Stage.Threaten: if (!Ambushes.MayTake(king)) Abandon(); break;
                case Stage.Lead: if (!Ambushes.KingTaken) Abandon(); break;
            }
        }

        /// Every frame, for what moves without its feet.
        void Stunt(float now, float dt)
        {
            switch (stage)
            {
                case Stage.Leap: Flies(now); break;
                case Stage.Roof: Clings(now, dt); break;
                case Stage.Fall: Plunges(dt); break;
                case Stage.Hang: Swings(now); break;
                case Stage.Drag: if (Ambushes.KingTaken) King.Instance.Gripped(Position - transform.forward * 0.42f - transform.right * 0.2f); break;
                case Stage.Climb: case Stage.Break: case Stage.Inside: case Stage.Threaten: case Stage.Lead: case Stage.Flung: Robs(now, dt); break;
            }
        }

        // ---- On the bough

        /// Call right after Lurk.
        internal void Perch(Vector3 spot, Vector3 along)
        {
            Enter(Stage.Perch);
            walker.Lie(true);
            transform.SetPositionAndRotation(spot + Vector3.up * 0.07f, Quaternion.LookRotation(Walker.Flat(along)));
            State = CreatureState.Hidden;
            Threat.Hidden = Threat.Open = true;
            body.Dress(Costume.Moss);
            body.Hide(true);
            body.SetEyes(true); // whoever looks up sees them
            stirred = false;
            soundAt = 0;
            stillSince = Time.time;
        }

        void Lurks(King king, float now)
        {
            var cart = Cart.Instance;
            bool rides = cart != null && cart.Carries;
            Vector3 off = Walker.Flat((rides ? cart.transform.position : king.Position) - Position);
            float away = off.magnitude;
            var eye = Ambushes.Eye;
            bool heard = eye != null && Walker.Flat(eye.position - Position).sqrMagnitude < 400;
            var near = Life.Nearest(Position, 13);
            body.LookAt(near != null ? near.Position + Vector3.up : king.Position + Vector3.up * 2);
            if (now > soundAt && (heard || away < 24))
            {
                // Leaves come down, and wood creaks without any wind.
                soundAt = now + (away < 14 ? Random.Range(1.3f, 2.6f) : Random.Range(3f, 6f));
                TrickProps.Leaves(Position, away < 14 ? 7 : 4);
                Sounds.Play(Random.value < 0.6f ? Noise.TwigSnap : Noise.Rustle, Position, 1.4f);
            }
            if (away > 24) { stillSince = now; return; }
            if (quarry == null || !quarry.Standing) Elect(king);
            if (!stirred && away < 9.5f) { stirred = true; body.Hide(false, 0.9f); body.Flare(1.5f); Cry(calls, 0.6f); }
            if (king.Velocity.sqrMagnitude > 0.2f) stillSince = now;
            bool passed = Vector3.Dot(off, king.Heading) > 1.3f;
            if (!bound && !Aboard(quarry) && Walker.Flat(quarry.Position - Position).sqrMagnitude < 6.5f) { Jump(null, quarry.Position); return; }
            if (rides) { if (away < 1.4f || away < 6 && (passed && bound || now > stillSince + 3.5f) || passed && away > 3 && away < 7) Jump(cart, Vector3.zero); }
            else if (away < 3 || passed && away < 8) Jump(null, king.Position);
            else if (passed && away > 16) Jump(null, Position + king.Heading);
        }

        void Jump(Cart onto, Vector3 to)
        {
            Spring(1.8f);
            Enter(Stage.Leap);
            leapFrom = Position;
            hull = onto != null ? onto.Hull : null;
            leapTo = hull != null ? new Vector3(Random.Range(-0.12f, 0.12f), RoofTop, Random.value < 0.7f ? -0.6f : 0.55f) : to;
            body.Play(CreatureMove.Attack);
            TrickProps.Leaves(Position, 12);
            Sounds.Play(Noise.Rustle, Position, 2);
        }

        void Flies(float now)
        {
            float t = Mathf.Clamp01((now - stageAt) / LeapTime);
            Vector3 to = hull != null ? hull.TransformPoint(leapTo) : leapTo, way = Walker.Flat(to - leapFrom);
            transform.position = Vector3.Lerp(leapFrom, to, t) + Vector3.up * (t * (1 - t) * 1.6f);
            if (way.sqrMagnitude > 0.3f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(way), Time.deltaTime * 9);
            if (t < 1) return;
            if (hull == null) { Touchdown(false); prey = quarry; if (prey != null && prey.Standing && (prey.Position - Position).sqrMagnitude < 9) Strike(CreatureMove.Attack); return; }
            // On the roof. Everybody in the carriage and beside it knows.
            transform.SetParent(hull, true);
            body.Carrier = hull;
            Enter(Stage.Roof);
            roofGoal = leapTo;
            clutch = 1;
            stamps = 0;
            mostStamps = Random.Range(5, 9);
            nextStamp = now + Random.Range(1.1f, 1.8f);
            soundAt = now + 0.7f;
            aboardWas = Cart.Instance.Seated;
            Cart.Instance.Stamped(leapTo, 1.6f);
            Cart.Instance.Scare();
            Bursts.At(Position, Vector3.up, Bursts.Matter.Bark, 1.4f);
            Sounds.Play(Noise.HugeStep, Position, 1.4f);
            Rumble(0.6f);
        }

        // ---- On the roof

        void Rages(King king, float now)
        {
            var cart = Cart.Instance;
            if (cart == null || !cart.Carries || Journey.Over) { Throw(false); return; }
            if (soundAt > 0 && now > soundAt) { soundAt = 0; CommandScreen.Say(cart.Seated ? "One of them is on the roof, right above the king!" : "One of them is on the roof of the carriage! Shoot him down, or climb up to him!"); }
            var own = Commander.Instance != null ? Commander.Instance.GetComponent<Life>() : null;
            if (cart.Seated && !aboardWas) { clutch -= 0.2f; nextStamp = Mathf.Min(nextStamp, now + 0.7f); } // it has felt him climb up
            aboardWas = cart.Seated;
            bool him = cart.Seated && own != null && own.Standing && (own.Position - Position).sqrMagnitude < 9.6f;
            body.LookAt(him ? own.Position + Vector3.up * 1.5f : king.Position + Vector3.up * 1.6f);
            if (now < nextStamp || now < busyUntil) return;
            if (stamps >= mostStamps) { Throw(false); return; } // enough: it goes on from the ground
            stamps++;
            prey = him && Random.value < 0.55f ? own : king.GetComponent<Life>();
            var move = stamps % 3 == 0 ? CreatureMove.Heavy : CreatureMove.Attack;
            float slow = Random.Range(0, 0.35f);
            body.Play(move, slow);
            blow = move;
            stampAt = now + body.ImpactTime(move) + slow;
            busyUntil = now + body.Length(move) + slow;
            nextStamp = busyUntil + Random.Range(0.7f, 1.9f);
            Aims.Blows[(int)SortOf(prey)]++;
            Cry(attacks, 1.1f);
            if (prey == own) Threat.WindUp(own, stampAt - now);
            else if (Random.value < 0.6f) roofGoal = new Vector3(Random.Range(-0.2f, 0.2f), RoofTop, roofGoal.z > 0 || Random.value < 0.4f ? Random.Range(-0.7f, -0.5f) : Random.Range(0.45f, 0.7f));
        }

        void Clings(float now, float dt)
        {
            var cart = Cart.Instance;
            if (cart == null) { Throw(false); return; }
            Vector3 here = transform.localPosition, to = roofGoal - here;
            transform.localPosition = Vector3.MoveTowards(here, roofGoal, 0.8f * dt);
            Vector3 way = prey != null && prey.Who == Who.Commander ? hull.InverseTransformPoint(prey.Position) - here : to.sqrMagnitude > 0.02f ? to : new Vector3(-0.4f, 0, here.z > 0 ? -1 : 0.6f);
            way.y = 0;
            if (way.sqrMagnitude > 0.01f) transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.LookRotation(way), 1 - Mathf.Exp(-5 * dt));
            // Horses that run and wheels that jump shake it loose.
            clutch -= dt * (cart.Speed > 3.6f ? 0.42f : cart.Speed > 2.5f ? 0.2f : 0);
            if (stampAt > 0 && now >= stampAt) { stampAt = 0; Stamp(cart); }
            if (clutch <= 0) Throw(cart.Speed > 2.5f && cart.Seated);
        }

        /// The blow comes down: through the roof at the king, or at the commander on the balcony.
        void Stamp(Cart cart)
        {
            if (prey == null || !prey.Standing) return;
            bool heavy = blow == CreatureMove.Heavy;
            float harm = (heavy ? Self.heavy : Self.damage) * Ambushes.Fury;
            if (prey.Who == Who.Commander)
            {
                if (!cart.Seated || (prey.Position - Position).sqrMagnitude > 10) return;
                Hurts(prey, harm * 0.8f, Position);
                return;
            }
            Hurts(prey, harm * 0.85f, prey.Position + Vector3.up * 3); // no shield covers him from above
            cart.Stamped(transform.localPosition, heavy ? 1.2f : 0.7f);
            Bursts.At(Position + transform.forward * 0.35f, Vector3.up, Bursts.Matter.Bark, heavy ? 1.6f : 1);
            if (heavy) Sounds.Play(Noise.Crunch, Position, 1.3f);
        }

        void Hurts(Life who, float harm, Vector3 from)
        {
            Aims.Hits[(int)SortOf(who)]++;
            Aims.Harm[(int)SortOf(who)] += harm;
            who.TakeHit(harm, from);
        }

        /// What a blow does to its hold.
        void Jar(float loss)
        {
            clutch -= loss / Mathf.Max(1, full) * 0.8f + (hit.mine ? hit.weapon == Weapon.Gun ? 0.7f : hit.weapon == Weapon.Sword ? 0.45f : 0.3f : 0.05f);
            if (clutch <= 0 && Threat.Alive) Throw(hit.mine);
        }

        /// It loses its hold and goes over the side.
        void Throw(bool byHim)
        {
            var cart = Cart.Instance;
            float side = cart == null ? 1 : hit.mine && Time.time < struckBy + 0.5f ? Mathf.Sign(Vector3.Dot(hit.way, cart.transform.right)) : Random.value < 0.5f ? -1 : 1;
            Vector3 aside = cart != null ? cart.transform.right * side : transform.right;
            Drop(aside * Random.Range(3.4f, 4.2f) + Vector3.up * 2.2f + (cart != null ? cart.transform.forward * cart.Speed * 0.6f : Vector3.zero));
            Cry(wounds, 1.3f);
            if (byHim) Renown.Earn(10, "Thrown off the roof");
            if (Threat.Alive) CommandScreen.Say("He is off the roof! Finish him!");
        }
        float struckBy = -9;

        void Drop(Vector3 speed)
        {
            if (transform.parent != nest) transform.SetParent(nest, true);
            transform.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            body.Carrier = null;
            stampAt = 0;
            fallSpeed = speed;
            Enter(Stage.Fall);
        }

        void Plunges(float dt)
        {
            fallSpeed.y -= 11 * dt;
            Vector3 here = Position, step = fallSpeed * dt;
            // Not through the carriage, but down its side.
            if (Cart.Instance != null && here.y < Cart.Instance.transform.position.y + 3.1f) { Vector3 off = Walker.Flat(Cart.Outside(here, 0.45f) - here); step += Vector3.ClampMagnitude(off, 6 * dt); }
            bool down = Physics.Raycast(here + Vector3.up * 0.5f, Vector3.down, out var ground, 0.5f - Mathf.Min(0, step.y) + 0.05f, 1, QueryTriggerInteraction.Ignore) && !(ground.collider is CharacterController);
            if (down && fallSpeed.y < 0) { transform.position = ground.point; Touchdown(true); return; }
            transform.position = here + step;
            if (Time.time > stageAt + 4) Touchdown(true);
        }

        /// Its feet are on the ground again, or its back.
        void Touchdown(bool hard)
        {
            stage = Stage.None;
            if (hard) { Sounds.Play(Noise.ManFalls, Position, 1.2f); Bursts.At(Position + Vector3.up * 0.1f, Vector3.up, Bursts.Matter.Bark, 0.8f); }
            if (State == CreatureState.Dead) { if (falls) { falls = false; Collapse(fallSpeed); } return; }
            walker.Lie(false);
            busyUntil = 0;
            Begin(Act.Prowl, Random.Range(1.5f, 3));
            if (hard) Knock();
        }

        // ---- At the wheels

        void LetWheel()
        {
            if (!gripsWheel) return;
            gripsWheel = false;
            if (Cart.Instance != null) Cart.Instance.Ungrab();
        }

        // ---- Among the men

        static readonly string[] calling = { "Captain. All is quiet here.", "This way, Captain. The road is good.", "Here I am, Captain. Here I am.", "Captain. Is the king awake?" },
            walking = { "All is quiet. All is quiet.", "I carry the light, Captain. I always carry the light.", "It is not far now. Not far for him.", "How many are we, Captain?" },
            asking = { "Captain... whose torch is that?", "Captain, we are one too many.", "He there... I do not know his face.", "Who is that with the green light?" };

        /// Call right after Lurk in a camp.
        internal void Pretend()
        {
            Enter(Stage.Pose);
            manner = Manner.None;
            body.Behave(Manner.None, true);
            body.Hide(false);
            body.Dress(Costume.Man);
            body.SetEyes(false);
            body.Mood = CreatureMood.Lurk;
            sprint = 0;
            brisk = 1;
            besideFor = gazedAt = 0;
            counted = false;
            nextLine = 0;
        }

        void Poses(King king, float now)
        {
            Vector3 off = Walker.Flat(king.Position - Position);
            var eye = Ambushes.Eye;
            float mine = eye != null ? Walker.Flat(eye.position - Position).magnitude : 99, away = off.magnitude;
            walker.Stop();
            walker.Face(off);
            if (mine < 20) body.LookAt(eye.position); else body.LookAhead();
            if (mine < 24 && now > nextLine) { nextLine = now + Random.Range(7f, 11f); Speech.Say("Torchbearer", Position, calling[Random.Range(0, calling.Length)], 0.6f); }
            if (Stared(eye, mine, now)) return;
            if (away > 11 && Vector3.Dot(off, king.Heading) < 5) return;
            Enter(Stage.March);
            Elect(king);
            side = Vector3.Dot(-off, new Vector3(king.Heading.z, 0, -king.Heading.x)) > 0 ? 1 : -1;
            nextLine = now + Random.Range(2f, 4f);
        }

        void Marches(King king, float now)
        {
            var eye = Ambushes.Eye;
            float mine = eye != null ? Walker.Flat(eye.position - Position).magnitude : 99;
            bool his = bound || quarry == null || Aboard(quarry);
            Vector3 spot = his ? king.Beside(side * (king.Rides ? 2.15f : 1.5f), -0.5f) : quarry.Position - quarry.transform.forward * 1.5f, to = Walker.Flat(spot - Position);
            float away = to.magnitude;
            body.LookAt(his ? king.Position + Vector3.up * 1.9f : quarry.Position + Vector3.up * 1.5f);
            walker.Face(away < 0.8f ? king.Heading : Vector3.zero);
            walker.GoTo(spot + king.Velocity * 0.6f, Mathf.Clamp(king.Velocity.magnitude + away * 0.45f, 0.9f, 2.4f), 0.35f);
            if (away < 1.8f) besideFor += Beat;
            if (now > nextLine && mine < 14) { nextLine = now + Random.Range(5f, 8f); Speech.Say("Torchbearer", Position, walking[Random.Range(0, walking.Length)], 0.55f); }
            if (!counted && besideFor > 2.2f)
            {
                // Somebody can count.
                counted = true;
                Guard near = null;
                foreach (var g in Guard.All) if ((g.Position - Position).sqrMagnitude < 81 && (near == null || (g.Position - Position).sqrMagnitude < (near.Position - Position).sqrMagnitude)) near = g;
                if (near != null) { Speech.Say(near, asking[Random.Range(0, asking.Length)], 0.95f); near.Startled(Position, 2.5f); }
            }
            if (Stared(eye, mine, now)) return;
            if (besideFor > 5.5f + (seed % 1) * 3 || now > stageAt + 40) Unmask(now);
        }

        /// He stands before it and looks into its face for long enough.
        bool Stared(Transform eye, float away, float now)
        {
            if (away > 3.4f || !Ambushes.Looks(body.Head)) { gazedAt = 0; return false; }
            if (gazedAt == 0) gazedAt = now;
            if (now < gazedAt + 1.3f) return false;
            grudge = Commander.Instance.GetComponent<Life>();
            grudgeUntil = now + 8;
            Unmask(now);
            return true;
        }

        /// The torch goes out, and with it all the others.
        void Unmask(float now)
        {
            stage = Stage.None;
            Snuffs();
            Spring(1.7f);
            raging = true;
            brisk = Random.Range(1.9f, 2.2f);
            body.Play(CreatureMove.Scream);
            busyUntil = now + body.Length(CreatureMove.Scream) * 0.55f;
            prey = Wanted(King.Instance);
            Begin(Act.Close, 7);
            CommandScreen.Say("That is none of ours!");
        }

        void Snuffs()
        {
            if (!body.Torch) return;
            NightLights.Snuff(Position, 17, Random.Range(6f, 9f));
            Sounds.Play(Noise.LightsDie, Position, 2);
            body.Quench();
        }

        // ---- What a blow means to one of these

        /// True when the blow has been dealt with and nothing else gives way to it.
        bool Shaken(float loss)
        {
            struckBy = Time.time;
            switch (stage)
            {
                case Stage.Hang: Snap(); return true;
                case Stage.Dash: stage = Stage.None; Begin(Act.Prowl, 1); return false;
                case Stage.Loot: if (hit.mine || loss > full * 0.3f) { GiveBack(true); Knock(); } return true;
                case Stage.Perch:
                    Spring(1.2f);
                    Drop(Walker.Flat(hit.way) * 1.5f);
                    return true;
                case Stage.Leap: hull = null; Drop(Walker.Flat(hit.way) * 2); return true;
                case Stage.Roof: Jar(loss); return true;
                case Stage.Fall: case Stage.Flung: return true;
                case Stage.Climb: case Stage.Break: case Stage.Inside: case Stage.Threaten: case Stage.Lead: if (mortal || hit.mine || pain > full * 0.4f) Fling(); return true;
                case Stage.Beg: case Stage.Dart: case Stage.Wrench: case Stage.Drag: return Robbed();
                case Stage.Pose:
                case Stage.March:
                    stage = Stage.None;
                    Snuffs();
                    Spring(1);
                    raging = true;
                    brisk = Random.Range(1.7f, 2);
                    Begin(Act.Close, 7);
                    return false;
                default: return false;
            }
        }

        /// Called off in the middle of it.
        void Halt()
        {
            switch (stage)
            {
                case Stage.Roof: Throw(false); break;
                case Stage.Climb: case Stage.Break: case Stage.Inside: case Stage.Threaten: case Stage.Lead: Abandon(); Flee(); break;
                case Stage.Dart: case Stage.Wrench: case Stage.Drag: LetKing(); stage = Stage.None; Flee(); break;
                case Stage.Loot: GiveBack(false); Flee(); break;
                case Stage.Dash: stage = Stage.None; Flee(); break;
                case Stage.Pose: case Stage.March: case Stage.Hang: case Stage.Beg: if (!body.Seen) Sleep(); break;
            }
        }

        /// For tests: what it is up to.
        public string Trick => stage == Stage.None ? gripsWheel ? "Wheel" : null : stage.ToString();
        internal bool Perched => stage == Stage.Perch || stage == Stage.Hang;
        public float Room => Wide;
        public bool OffGround => Aloft;

        /// Killed in the middle of it.
        void Cease()
        {
            switch (stage)
            {
                case Stage.Perch: case Stage.Roof: case Stage.Leap: Drop(Walker.Flat(hit.way) * 2.4f + Vector3.up * 0.6f); break;
                case Stage.Dart: case Stage.Wrench: case Stage.Drag: LetKing(); stage = Stage.None; break;
                case Stage.Hang: CutRope(); Drop(Walker.Flat(hit.way)); break;
                case Stage.Loot: GiveBack(true); break;
                case Stage.Fall: break;
                case Stage.Climb: case Stage.Break: case Stage.Inside: case Stage.Threaten: case Stage.Lead: case Stage.Flung: Abandon(); break;
                default: stage = Stage.None; break;
            }
            LetWheel();
            Snuffs();
        }
    }
}
