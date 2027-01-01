using UnityEngine;

namespace ProtectTheKing
{
    /// Its life in a lair while nobody disturbs it, and how it comes to notice that somebody does.
    public sealed partial class Creature
    {
        const float Suspects = 0.35f; // of 1, which is certainty

        Ambushes.Lair home, refuge; // refuge: where it runs to, to warn the others
        Life grudge; // who hurt it
        float wary, keen = 1, upAt, noiseAt;
        Vector3 noticed, station; // where it saw or heard something; its own place, from the middle of the lair
        Manner manner;
        Vector3 facing;

        /// 0: suspects nothing, 1: knows that somebody is there.
        public float Wary => wary;
        public bool Asleep => manner == Manner.Sleep && State == CreatureState.Hidden;
        /// The lair it belongs to, or null.
        public Ambushes.Lair Home => home;

        /// The first pose, before anybody can see it.
        void MoveIn()
        {
            State = CreatureState.Hidden;
            Threat.Open = true;
            keen = Random.Range(0.75f, 1.25f);
            station = Position - home.Place;
            noiseAt = Time.time + Random.Range(1f, 12f);
            Busy(true);
        }

        /// Something to do, by its kind and by what the lair is like.
        void Busy(bool atOnce)
        {
            manner = Fancy();
            facing = home.Scene == Ambushes.Scene.Mist || manner == Manner.Stand && Random.value < 0.6f ? Quaternion.Euler(0, Random.Range(0f, 360f), 0) * Vector3.forward : -station;
            if (manner == Manner.Lean || manner == Manner.Scratch && Kind != Kind.Thief) { if (!Trunk()) manner = Manner.Stand; }
            Begin(Act.Idle, manner == Manner.Sleep ? Random.Range(20f, 60f) : Random.Range(6f, 25f));
            if (atOnce && Walker.Flat(facing).sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(Walker.Flat(facing));
            body.Behave(manner, atOnce);
            body.SetEyes(manner != Manner.Sleep);
            if (manner != Manner.Stand) body.LookAhead();
        }

        Manner Fancy()
        {
            if (Kind == Kind.Wraith) return Random.value < 0.75f ? Manner.Weep : Manner.Stand;
            float dice = Random.value;
            switch (home.Scene)
            {
                case Ambushes.Scene.Fire: return dice < 0.62f ? Manner.Sit : dice < 0.75f ? Manner.Sleep : dice < 0.88f ? Manner.Stand : Manner.Scratch;
                case Ambushes.Scene.Feast: return dice < 0.66f ? Manner.Feed : dice < 0.78f ? Manner.Sit : dice < 0.9f ? Manner.Stand : Manner.Sleep;
                case Ambushes.Scene.Rest: return dice < 0.7f ? Manner.Sleep : dice < 0.85f ? Manner.Sit : Manner.Scratch;
                case Ambushes.Scene.Work: return dice < 0.65f ? Manner.Dig : dice < 0.8f ? Manner.Stand : Manner.Squat;
                default: return dice < 0.45f ? Manner.Stand : dice < 0.65f ? Manner.Lean : dice < 0.8f ? Manner.Scratch : dice < 0.92f ? Manner.Squat : Manner.Dig;
            }
        }

        /// A trunk near by to lean on or to claw at.
        bool Trunk()
        {
            float first = Random.Range(0f, 360f);
            for (int i = 0; i < 6; i++)
            {
                Vector3 way = Quaternion.Euler(0, first + i * 60, 0) * Vector3.forward;
                if (!Physics.Raycast(Position + Vector3.up * 1.1f, way, out var tree, 4, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || Mathf.Abs(tree.normal.y) > 0.4f || tree.collider is CharacterController || tree.collider.GetComponentInParent<Creature>() != null) continue;
                if (!OnGround(tree.point - way * (Kind == Kind.Stalker ? 0.75f : 0.45f) + Vector3.down, 0.6f, out var spot)) continue;
                station = spot - home.Place;
                facing = way;
                return true;
            }
            return false;
        }

        void Dwell(King king, float now)
        {
            Sense(now);
            if (wary >= 1) { Alarm(now); return; }
            if (act == Act.Rouse) { if (now >= actUntil) Rise(); return; }
            if (band.sprung) { GetUp(); Begin(Act.Rouse, Random.Range(0.4f, 1.4f) + (manner == Manner.Sleep ? 1.2f : 0) + (band.size > 3 ? Random.Range(0f, 2.5f) : 0)); return; }
            if (wary >= Suspects)
            {
                if (act != Act.Suspect)
                {
                    // Lifts its head, listens, stands up. Only then does it come to look.
                    upAt = now + Random.Range(0.9f, 1.8f) + (manner == Manner.Sleep ? 1.3f : 0);
                    GetUp();
                    Begin(Act.Suspect, Random.Range(6f, 10f));
                    if (Random.value < 0.7f) Cry(calls, 0.6f);
                }
                body.LookAt(noticed + Vector3.up * 1.3f);
                if (walker == null) return;
                walker.Face(noticed - Position);
                if (now > upAt && Walker.Flat(noticed - home.Place).sqrMagnitude < 196 && Walker.Flat(noticed - Position).sqrMagnitude > 6) walker.GoTo(noticed, Pace * 0.75f, 1.8f); else walker.Stop();
                return;
            }
            if (act == Act.Suspect) { if (now < actUntil) { if (walker != null) walker.Stop(); return; } body.LookAhead(); Begin(Act.Idle, 0); }
            Idle(king, now);
        }

        void GetUp()
        {
            body.Behave(Manner.None);
            body.SetEyes(true);
        }

        void Idle(King king, float now)
        {
            Mumble(now);
            Vector3 spot = home.Place + station;
            float far = Walker.Flat(spot - Position).sqrMagnitude;
            if (walker != null && far > (home.Moving ? 5 : 1.4f))
            {
                if (manner != Manner.None) { manner = Manner.None; GetUp(); body.LookAhead(); return; }
                if (OnGround(spot, 2.5f, out var ground)) walker.GoTo(ground, home.Moving ? Mathf.Max(0.9f, Pace * 0.8f) : 0.75f, 0.35f);
                if (Blocked(now)) station = Position - home.Place;
                return;
            }
            // Those who only watch look after the king when he goes by.
            if (home.Temper == Ambushes.Temper.Watch && Walker.Flat(king.Position - Position).sqrMagnitude < 900 && manner != Manner.Sleep)
            {
                if (manner != Manner.Stand) { manner = Manner.Stand; body.Behave(manner); }
                body.LookAt(king.Position + Vector3.up * 1.5f);
                if (walker != null) walker.Face(king.Position - Position);
                return;
            }
            if (walker != null) { walker.Stop(); walker.Face(facing); }
            if (now < actUntil && manner != Manner.None) return;
            if (Random.value < 0.4f && walker != null)
            {
                // Goes for a few steps, and then does something else.
                Vector2 off = Random.insideUnitCircle * home.Wide;
                if (OnGround(home.Place + new Vector3(off.x, 0, off.y), 1.5f, out var other)) station = other - home.Place;
                if (Walker.Flat(home.Place + station - Position).sqrMagnitude > 1.5f) return;
            }
            Busy(false);
        }

        /// One hears them before one sees them.
        void Mumble(float now)
        {
            if (now < noiseAt) return;
            noiseAt = now + Random.Range(5f, 16f);
            if (manner == Manner.Sleep) Sounds.Play(Noise.Snore, Position + Vector3.up * 0.3f, 1.1f);
            else if (manner == Manner.Feed) Sounds.Play(Noise.Gnaw, body.Head, 1.2f);
            else if (manner == Manner.Dig || manner == Manner.Scratch) Sounds.Play(Noise.Scrape, body.Head, 1.2f);
            else if (Random.value < 0.4f) Cry(calls, 0.5f);
        }

        /// It sets out, and knows for whom.
        public void Swear() { if (Lives && quarry == null && !IsChampion && King.Instance != null) Elect(King.Instance); }

        // ---- Senses

        static int looked = -1;
        static float seen, loud; // the commander: how far he can be seen and heard, just now

        static void Regard(Life commander)
        {
            if (looked == Time.frameCount) return;
            looked = Time.frameCount;
            var legs = commander.GetComponent<PlayerMovement>();
            bool low = legs != null && legs.Crouching, runs = legs != null && legs.Running;
            seen = low ? 0.45f : runs ? 1.3f : 1;
            loud = low ? 1.5f : runs ? 9 : 4.5f;
            foreach (var light in CarriedLight.All) if (light.Burn > 0.1f && (light.Place - commander.Position).sqrMagnitude < 9) { seen *= 1.3f; break; } // he stands in the light
        }

        /// Eyes and ears. What comes near makes it wary, the nearer the faster; quiet calms it again.
        void Sense(float now)
        {
            float sight = Mathf.Clamp(Ambushes.Sight * 0.42f, 9, 20) * keen * Brews.Hush, ears = keen * Brews.Hush, gain = 0;
            if (manner == Manner.Sleep) { sight *= 0.1f; ears *= 0.5f; }
            else if (manner == Manner.Feed || manner == Manner.Dig || manner == Manner.Weep) { sight *= 0.6f; ears *= 0.8f; }
            if (wary >= Suspects) sight *= 1.25f;
            bool watches = home.Temper == Ambushes.Temper.Watch;
            foreach (var life in Life.All)
            {
                if (!life.Standing || life.Who == Who.King && !Walled(life)) continue;
                Vector3 to = Walker.Flat(life.Position - Position);
                float away = to.sqrMagnitude;
                if (away > 500) continue;
                bool him = life.Who == Who.Commander;
                if (watches && !him && away > 36) continue;
                away = Mathf.Sqrt(away);
                float shows = 1, heard = 4.5f;
                if (him) { Regard(life); shows = seen; heard = (life.Position - lastSeen).sqrMagnitude > 0.01f ? loud : 0; lastSeen = life.Position; }
                else if (life.Who == Who.King) heard = Cart.Instance != null && Cart.Instance.Carries ? Cart.Instance.Loud : 14;
                float ahead = away > 0.1f ? Vector3.Dot(transform.forward, to) / away : 1, reach = sight * shows * (ahead > 0.35f ? 1 : ahead > -0.35f ? 0.45f : 0.07f), more = 0;
                if (away < reach && (away < 1.5f || !Physics.Linecast(Position + Vector3.up * 1.2f, life.Position + Vector3.up * 1.3f - to * (0.6f / Mathf.Max(away, 0.6f)), 1, QueryTriggerInteraction.Ignore))) more += (1 - away / reach) * 2.3f;
                if (away < heard * ears) more += (1 - away / (heard * ears)) * 1.1f;
                if (more <= 0) continue;
                if (more > gain) noticed = life.Position;
                gain = Mathf.Max(gain, more);
            }
            wary = gain > 0 ? Mathf.Min(1, wary + gain * Beat) : Mathf.Max(0, wary - 0.07f * Beat);
        }
        Vector3 lastSeen;

        /// Something is loud at a place: a shot, a blow. Whoever lives near by looks up, or knows enough.
        public static void Heard(Vector3 place, float loudness)
        {
            foreach (var one in All)
            {
                if (one.State != CreatureState.Hidden || one.home == null) continue;
                float away = Walker.Flat(place - one.Position).magnitude;
                if (away >= loudness) continue;
                one.wary = Mathf.Min(1, one.wary + (1 - away / loudness) * (one.manner == Manner.Sleep ? 0.65f : 1.1f) * (one.hiding == Hiding.Grave ? 0.3f : 1));
                one.noticed = place;
            }
        }

        /// It knows. Most go for whoever is there, some call the others or run to warn them, and some remember whom they came for.
        void Alarm(float now)
        {
            var by = Life.Nearest(noticed, 4);
            float dice = Random.value;
            GetUp();
            if (by != null && by.Who == Who.Commander)
            {
                grudge = by;
                if (dice < 0.16f && (Kind == Kind.Thief || Kind == Kind.Stalker) && Ambushes.Instance.Next(home, Position, 90, out refuge))
                {
                    Cry(calls, 1.4f);
                    State = CreatureState.Fleeing;
                    Threat.Hidden = false;
                    Met = true;
                    goneAt = now + 40;
                    return;
                }
                grudgeUntil = now + Random.Range(7f, 12f);
            }
            if (dice > 0.72f && dice < 0.9f) { Cry(calls, 2); Ambushes.Instance.Call(home, Position); }
            prey = by;
            Reveal();
        }

        /// On its way to the next lair. Who catches it keeps the others asleep.
        void Seek(float now)
        {
            if (refuge.Passed || refuge.Cleared || now > goneAt) { refuge = null; State = CreatureState.Attacking; Begin(Act.Advance, 6); return; }
            if (Walker.Flat(refuge.Place - Position).sqrMagnitude > 30) { walker.GoTo(refuge.Place, Rush * 0.95f, 2); if (Blocked(now) && stuck > 2) refuge = null; return; }
            Ambushes.Instance.Move(this, home, refuge);
            home = refuge;
            band = refuge.Band;
            band.size++;
            refuge = null;
            GoHome();
            wary = 0.6f;
            noticed = Position - transform.forward * 5;
            foreach (var other in All) if (other != this && other.home == home && other.State == CreatureState.Hidden) { other.wary = Mathf.Max(other.wary, 0.7f); other.noticed = noticed; }
        }

        /// Has lost them, and goes back to where it lived.
        void GoHome()
        {
            State = CreatureState.Hidden;
            hiding = Hiding.Camp;
            Threat.Hidden = Threat.Open = true;
            Met = false;
            prey = grudge = null;
            wary = 0.3f;
            landsAt = busyUntil = 0;
            band.sprung = false;
            body.Mood = CreatureMood.Lurk;
            Vector2 off = Random.insideUnitCircle * home.Wide;
            station = new Vector3(off.x, 0, off.y);
            manner = Manner.None;
            Begin(Act.Idle, 0);
        }
    }
}
