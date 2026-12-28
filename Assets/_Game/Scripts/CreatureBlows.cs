using UnityEngine;

namespace ProtectTheKing
{
    /// Its blows: which one it chooses, how long it winds up, where the claw really goes, and what it costs to miss.
    public sealed partial class Creature
    {
        /// How one move hurts. more: metres further than its arms; arc: how far beside its way it still meets somebody, as a cosine, -1: all round; stride: how fast it goes into the blow; late: seconds before it lands that it can no longer turn.
        readonly struct Swing
        {
            public readonly float harm, more, arc, stride, late;
            public readonly bool heavy, sweeps;
            public Swing(float harm, float more, float arc, float stride, float late, bool heavy = false, bool sweeps = false) { this.harm = harm; this.more = more; this.arc = arc; this.stride = stride; this.late = late; this.heavy = heavy; this.sweeps = sweeps; }
        }

        static readonly Swing plain = new Swing(1, 0, 0.7f, 3.4f, 0.17f), weighty = new Swing(1, 0.1f, 0.82f, 3, 0.26f, true), low = new Swing(0.85f, 0.1f, 0.3f, 2.6f, 0.2f, false, true), far = new Swing(1.1f, 0.2f, 0.85f, 7, 0.3f, true),
            hold = new Swing(0.35f, 0, 0.78f, 3.6f, 0.24f), hurl = new Swing(0.7f, 0, 1, 0, 0.12f), shriek = new Swing(0.5f, 1.3f, -1, 0, 0.3f, false, true), great = new Swing(1.15f, 0.9f, -1, 1.5f, 0.4f, true, true), doom = new Swing(1.35f, 1.6f, -1, 6, 0.35f, true, true);

        static ref readonly Swing Of(CreatureMove move)
        {
            switch (move)
            {
                case CreatureMove.Heavy: return ref weighty;
                case CreatureMove.Low: return ref low;
                case CreatureMove.Long: return ref far;
                case CreatureMove.Hold: return ref hold;
                case CreatureMove.Hurl: return ref hurl;
                case CreatureMove.Scream: return ref shriek;
                case CreatureMove.Great: return ref great;
                case CreatureMove.Doom: return ref doom;
                default: return ref plain;
            }
        }

        /// A blow lands right now that no blade can hold up: one has to be somewhere else.
        public static bool Crushing { get; private set; }

        float commitAt, openUntil, feignAt, stoneAt;
        bool committed;
        Vector3 aimed;

        /// Metres that its claws reach.
        float Reach => Self.reach * (IsChampion ? 1.3f : 1);

        /// Something else than the last time, and what fits the distance.
        CreatureMove Pick(float gap)
        {
            for (int i = 0; ; i++)
            {
                var one = Draw(gap);
                if (one != blow || i > 2) return one;
            }
        }

        CreatureMove Draw(float gap)
        {
            float dice = Random.value;
            bool grabs = prey != null && prey.Who == Who.Commander && Time.time > heldLast + 14 && !Aboard(prey);
            switch (Kind)
            {
                case Kind.Crawler: return dice < 0.42f ? CreatureMove.Attack : dice < (raging ? 0.62f : 0.72f) ? CreatureMove.Low : CreatureMove.Heavy;
                case Kind.Stalker: return dice < 0.36f ? CreatureMove.Attack : dice < 0.6f ? CreatureMove.Low : grabs && dice < 0.76f ? CreatureMove.Hold : CreatureMove.Heavy;
                case Kind.Rootfiend: return Crowd() > 1 ? dice < 0.55f ? CreatureMove.Attack : CreatureMove.Low : dice < 0.35f ? CreatureMove.Attack : dice < 0.6f ? CreatureMove.Low : CreatureMove.Heavy;
                case Kind.Zombie:
                    if (Look == Bloated) return dice < 0.5f ? CreatureMove.Heavy : dice < 0.75f ? CreatureMove.Attack : CreatureMove.Low;
                    if (Look == Halved || body.Crippled) return dice < 0.7f ? CreatureMove.Attack : CreatureMove.Heavy;
                    return dice < 0.46f ? CreatureMove.Attack : grabs && dice < 0.64f ? CreatureMove.Hold : dice < 0.78f ? CreatureMove.Low : CreatureMove.Heavy;
                default: return dice < 0.4f ? CreatureMove.Attack : dice < 0.65f ? CreatureMove.Low : dice < 0.82f ? CreatureMove.Heavy : CreatureMove.Scream;
            }
        }

        /// Winds up. The time it takes is never the same, and now and then it was only a threat.
        void Strike(CreatureMove move)
        {
            float now = Time.time;
            ref readonly var swing = ref Of(move);
            float slow = Random.value < 0.25f ? 0 : Random.Range(0.05f, swing.heavy ? 0.5f : 0.32f), lands = body.ImpactTime(move) + slow;
            blow = move;
            struckAt = now;
            stuck = 0;
            blows++;
            if (prey != null) { Aims.Blows[(int)Counted(prey)]++; if (bound && prey.Who != Who.King) Aims.Strayed++; }
            landsAt = now + lands;
            commitAt = landsAt - swing.late;
            committed = false;
            feignAt = !IsChampion && blows > 1 && (Kind == Kind.Crawler || Kind == Kind.Stalker) && prey != null && prey.Who == Who.Commander && (move == CreatureMove.Attack || move == CreatureMove.Low) && Random.value < 0.14f ? now + lands * 0.62f : 0;
            busyUntil = now + body.Length(move) + slow;
            Reveal();
            body.Play(move, slow);
            if (swing.heavy) body.Flare(lands);
            Cry(attacks, swing.heavy ? 1.5f : 1);
            if (move == CreatureMove.Great || move == CreatureMove.Doom) { Menace.Warn(this, Reach + swing.more, lands); warned = true; } else warned = false;
            if (move == CreatureMove.Hurl) Menace.Lift(this, body.Hand, lands);
            Threat.WindUp(prey, lands);
            Begin(Act.Strike, 0);
            StayAt();
        }
        bool warned;
        /// Still on its way with a blow, or it has just come down.
        internal bool Threatening => Lives && (landsAt > 0 || Time.time < openUntil);

        /// For tests: this move against whoever is nearest.
        public void Practise(CreatureMove move) { if (State == CreatureState.Hidden) Reveal(); prey = Life.Nearest(Position, 20); busyUntil = 0; if (prey != null) Strike(move); }

        /// Follows its victim while it winds up; once it has thrown itself into the blow it goes where it was going.
        void StayAt()
        {
            if (walker == null) return;
            if (prey == null || committed || landsAt <= 0) { if (!committed || landsAt <= 0) walker.Stop(); return; }
            Vector3 to = Walker.Flat(prey.Position - Position);
            walker.Face(to);
            if (Kind != Kind.Rootfiend && Of(blow).stride > 0 && blow != CreatureMove.Long && blow != CreatureMove.Doom && Gap(prey, to.magnitude) > Reach) walker.GoTo(Before(prey, to, to.magnitude, Reach * 0.7f), Pace * 1.2f, 0.2f);
            else walker.Stop();
        }

        /// Every frame while a blow is on its way.
        void Swinging(float now)
        {
            if (feignAt > 0 && now >= feignAt)
            {
                // It wanted to see what he does. The real one follows at once.
                feignAt = landsAt = 0;
                body.Break();
                busyUntil = now + Random.Range(0.15f, 0.4f);
                Begin(Act.Charge, 2);
                blow = CreatureMove.Scream;
                return;
            }
            if (!committed && now >= commitAt)
            {
                committed = true;
                Vector3 to = prey != null ? Walker.Flat(prey.Position - Position) : transform.forward;
                float away = to.magnitude;
                aimed = Vector3.RotateTowards(transform.forward, away > 0.1f ? to / away : transform.forward, 0.9f, 0);
                ref readonly var swing = ref Of(blow);
                if (walker != null)
                {
                    walker.Face(aimed);
                    float step = prey == null ? 0 : Mathf.Clamp(Gap(prey, away) - Reach * 0.6f, 0, swing.stride * (swing.late + 0.12f));
                    if (step > 0.1f && swing.stride > 0 && Kind != Kind.Rootfiend) { walker.GoTo(Position + aimed * step, swing.stride, 0.05f); walker.Shove(aimed * (swing.stride * 0.55f)); } else walker.Stop();
                }
                else wish = aimed * (swing.stride * 0.8f);
            }
            if (now < landsAt) return;
            landsAt = 0;
            Land();
        }

        /// Its claws meet whoever is where they go.
        void Land()
        {
            ref readonly var swing = ref Of(blow);
            if (walker == null) wish = Vector3.zero; else walker.Stop();
            if (blow == CreatureMove.Hurl) { Menace.Throw(this, prey, Self.damage * swing.harm * Ambushes.Fury); return; }
            float reach = Reach + swing.more + 0.3f;
            bool any = false, slams = blow == CreatureMove.Doom || blow == CreatureMove.Heavy && (Kind == Kind.Rootfiend || Kind == Kind.Stalker);
            for (int i = Life.All.Count - 1; i >= 0; i--)
            {
                var life = Life.All[i];
                if (!life.Standing || !swing.sweeps && life != prey && life.Who != Who.Commander) continue;
                Vector3 to = life.Position - Position;
                if (Mathf.Abs(to.y) > 3) continue; // up in the cart too
                to.y = 0;
                float away = to.magnitude, ahead = Vector3.Dot(aimed, to), beside = Mathf.Abs(aimed.x * to.z - aimed.z * to.x);
                bool walled = Walled(life);
                if (Gap(life, away) > reach) continue;
                if (swing.arc > -1 && !walled && !Aboard(life) && ahead < swing.arc * away && (ahead < 0 || beside > 0.45f)) continue;
                if (blow == CreatureMove.Low && life.Who == Who.Commander && Leaps(life)) continue; // over it
                any = true;
                if (blow == CreatureMove.Hold && life.Who == Who.Commander && Seize(life)) continue;
                float damage = (swing.heavy ? Self.heavy : Self.damage) * (blow == CreatureMove.Hold && life.Who != Who.Commander ? 1.1f : swing.harm) * Ambushes.Fury * (IsChampion ? 1.15f : 1);
                if (life.Who == Who.Commander && !Company(life)) damage *= Ambushes.Mercy;
                bool horses = Harries(life);
                if (walled) Cart.Instance.Struck(Position, horses ? 0.4f : swing.heavy ? 1 : 0.65f);
                if (horses) Cart.Instance.Torment();
                else Habit(life, walled);
                Crushing = swing.heavy;
                if (horses) damage *= 0.25f; // at the king in the cabin it goes into the walls, see King and CartWounds
                Aims.Hits[(int)Counted(life)]++;
                Aims.Harm[(int)Counted(life)] += damage;
                life.TakeHit(damage, Position);
                Crushing = false;
                if (!walled && life.Standing && life.TryGetComponent<Walker>(out var victim)) victim.Shove(to.normalized * (Self.shove * (swing.heavy ? 1.3f : 0.8f)));
            }
            if (slams) { Menace.Quake(Position + aimed * (blow == CreatureMove.Doom ? 0.3f : Reach * 0.7f), blow == CreatureMove.Doom ? 1.6f : 0.8f); Rumble(blow == CreatureMove.Doom ? 0.5f : 0.22f); }
            if (warned) { warned = false; Bare(Glows); }
            else if (!any && State == CreatureState.Attacking && prey != null && prey.Who == Who.Commander)
            {
                // Through the air: it stumbles after its own weight and is open for a moment.
                Expose(swing.heavy ? 1.1f : 0.65f);
                body.Give(BodyPart.Belly, Position + Vector3.up * 1.1f, aimed, swing.heavy ? 0.9f : 0.6f, Weapon.Sword, false);
            }
        }

        void Rumble(float strong)
        {
            var eye = Ambushes.Eye;
            if (eye != null) Feel.Shake(strong * Mathf.Clamp01(1 - (eye.position - Position).magnitude / 11));
        }

        static CharacterController legs;
        static bool Leaps(Life commander) => (legs != null || commander.TryGetComponent(out legs)) && !legs.isGrounded && !Aboard(commander);

        /// Open for a counter stroke.
        void Expose(float seconds)
        {
            openUntil = Mathf.Max(openUntil, Time.time + seconds);
            busyUntil = Mathf.Max(busyUntil, openUntil);
        }

        /// The commander has caught its claws with his blade: it loses its balance.
        void Parried()
        {
            pain = landsAt = feignAt = 0;
            Letgo();
            body.Play(CreatureMove.Daze);
            Expose(Mathf.Max(1.5f, body.Length(CreatureMove.Daze) * 0.9f));
            if (IsChampion) Bare(1.9f);
            if (walker != null) { walker.Stop(); walker.Shove(-transform.forward * 3.2f); } else drift = -transform.forward * 2.5f;
            wish = Vector3.zero;
            Cry(wounds, 1.2f);
            Feel.Stop(0.07f);
            Feel.Shake(0.2f);
        }

        // ---- A grip that he has to fight his way out of

        const float Grip = 1.3f; // seconds
        const int Struggles = 3;

        static Creature Holder;
        static float heldUntil, heldLast = -99;
        static int fought;
        static string free;

        static bool Held => Holder != null && Holder.State == CreatureState.Attacking && Time.time < heldUntil;
        /// How much of his pace is left to the commander.
        public static float Drag => Held ? 0.1f : 1;

        bool Seize(Life who)
        {
            if (Held || Sword.Instance != null && Sword.Instance.Blocking && Vector3.Dot(who.transform.forward, Position - who.Position) > 0) return false;
            Holder = this;
            heldLast = Time.time;
            heldUntil = Time.time + Grip;
            fought = 0;
            busyUntil = heldUntil + 0.5f;
            free ??= Controls.Tell(ProtectTheKing.Act.Strike, "break free");
            Feel.Shake(0.45f);
            Cry(attacks, 1.2f);
            return true;
        }

        void Letgo() { if (Holder == this) { Holder = null; heldLast = Time.time; } }

        void Holding(float now)
        {
            if (State != CreatureState.Attacking || prey == null || !prey.Standing) { Letgo(); return; }
            Prompts.Offer(free, fought / (float)Struggles, 9);
            if (Controls.Down(ProtectTheKing.Act.Strike)) { fought++; Feel.Shake(0.15f); }
            if (fought >= Struggles) { Parried(); return; }
            if (now < heldUntil) return;
            Letgo();
            prey.TakeHit(Self.damage * 0.8f * Ambushes.Fury * (Company(prey) ? 1 : Ambushes.Mercy), Position);
        }

        // ---- A champion's own two

        /// Its heart lies open.
        void Bare(float seconds)
        {
            glowUntil = Time.time + seconds;
            Expose(seconds * 0.85f);
        }

        /// True when it does one of the great ones now, or calls for help.
        bool Tower(float now)
        {
            body.Heart = Exposed ? 1 : 0;
            if (State != CreatureState.Attacking) return false;
            if (!called && Threat.Health < full * 0.5f)
            {
                called = raging = true;
                if (Kind != Kind.Rootfiend && walker != null) walker.Stop();
                body.Play(CreatureMove.Scream);
                busyUntil = now + body.Length(CreatureMove.Scream) * 0.9f;
                Cry(calls, 3);
                Rumble(0.5f);
                Ambushes.Instance.Help(this);
                return true;
            }
            if (now < greatAt || prey == null || !prey.Standing) return false;
            float gap = Gap(prey, Walker.Flat(prey.Position - Position).magnitude);
            if (gap > (Kind == Kind.Rootfiend ? 4.4f : 6.5f)) return false;
            greatAt = now + Random.Range(7f, 12f) * (raging ? 0.75f : 1);
            Strike(gap < Reach + 0.6f && Random.value < 0.6f ? CreatureMove.Great : CreatureMove.Doom);
            return true;
        }

        // ---- What it notices of them

        float shyUntil, dodgeAt, startledAt;

        /// Ducks and leaps aside from a weapon that points at it, and does not like fire. True when it is busy with that.
        bool Wits(float now)
        {
            if (Kind != Kind.Crawler && Kind != Kind.Stalker || State != CreatureState.Attacking || act == Act.Charge || act == Act.Ready || act == Act.Strike) { body.Duck = 0; return false; }
            bool aimedAt = Arsenal.Instance != null && Arsenal.Instance.Threatens && Ambushes.Looks(body.Head);
            body.Duck = aimedAt || now < dodgeAt - 1.5f ? 1 : 0;
            if (now < shyUntil) { walker.GoTo(goal, Rush, 0.4f); return true; }
            if (aimedAt && now > dodgeAt && !IsChampion)
            {
                dodgeAt = now + Random.Range(2.2f, 4.5f); // he always has a moment for his shot
                shyUntil = now + Random.Range(0.35f, 0.6f);
                side = -side;
                Vector3 across = Vector3.Cross(Vector3.up, Walker.Flat(Ambushes.Eye.position - Position).normalized) * (side * Random.Range(2f, 3.2f));
                if (OnGround(Position + across, 1.5f, out var place)) goal = place;
                if (Random.value < 0.4f) Cry(calls);
                return false;
            }
            if (raging || IsChampion || now < startledAt || !Guard.FireNear(Position, 3.4f, out var fire)) return false;
            startledAt = now + Random.Range(6f, 11f);
            shyUntil = now + Random.Range(0.6f, 1);
            goal = Away(fire, 7, 40);
            Cry(wounds, 0.8f);
            return false;
        }

        /// The roll of a drum close by: crawlers and stalkers shrink back from it once.
        internal void Startle(Vector3 from)
        {
            float now = Time.time;
            if (Kind != Kind.Crawler && Kind != Kind.Stalker || State != CreatureState.Attacking || raging || IsChampion || now < startledAt || act == Act.Strike) return;
            startledAt = now + Random.Range(6f, 11f);
            shyUntil = now + Random.Range(0.6f, 1);
            goal = Away(from, 7, 40);
            Cry(wounds, 0.8f);
        }

        /// One of them has fallen: some shrink back, some lose their heads.
        static void Mourn(Creature dead)
        {
            foreach (var other in All)
            {
                if (other == dead || other.band != dead.band || other.State != CreatureState.Attacking || other.IsChampion || other.landsAt > 0 || other.Kind != Kind.Crawler && other.Kind != Kind.Stalker || (other.Position - dead.Position).sqrMagnitude > 144) continue;
                float dice = Random.value;
                if (dice < 0.3f && Time.time > other.busyUntil)
                {
                    other.goal = other.Away(dead.Position, Random.Range(7f, 10f), 50);
                    other.Begin(Act.Scatter, Random.Range(1.2f, 2.4f));
                    other.Cry(calls, 1.1f);
                }
                else if (dice < 0.42f) { other.raging = true; other.Cry(attacks, 1.4f); }
            }
        }
    }
}
