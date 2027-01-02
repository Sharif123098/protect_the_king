using UnityEngine;

namespace ProtectTheKing
{
    /// The men of the forest. They hide, one of them may beg at the roadside, then they come from several sides. Most keep the guards busy; one goes to the door of the carriage, pulls the king out and drags him away between the trees. Whoever strikes that one sets the king free.
    public sealed partial class Creature
    {
        const float Tow = 1.15f; // metres per second with the king at his wrist: slow enough to be caught

        static readonly string[] begging = { "Alms... a crust for a hungry man...", "Good sirs. I have not eaten for three days.", "Is that a carriage? A fine carriage. Who sits in it?", "Stay a moment. It is so cold here." },
            rushing = { "Now! Get him!", "The king! Take the king!", "Out of the way, tin men!", "Alive! We want him alive!", "Your king or your lives!", "Round the other side!" },
            grabbing = { "Out with you, Majesty!", "Open up! Your ransom is waiting!", "Come out, little king!" },
            towing = { "Walk, Majesty! Walk!", "Hold them off! I have him!", "He is worth his weight in gold!" },
            running = { "Run! They are too many!", "It is not worth it! Away!", "Leave him! Leave everything!", "Back into the wood!" };

        static float snatchAt; // when the next one may go for him
        Vector3 towed; // where he began to drag him
        float farthest, progressAt;
        int calledFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NobodyTaken() => snatchAt = 0;

        /// One of them says something, but not all at the same time.
        void Shouts(string[] lines, float urgency, float pause = 5)
        {
            float now = Time.time;
            if (band != null) { if (now < band.silent) return; band.silent = now + pause; }
            Speech.Say("Robber", body.Head + Vector3.up * 0.3f, lines[Random.Range(0, lines.Length)], urgency);
        }

        // ---- How they fight

        void Rob(King king, float now)
        {
            if (State == CreatureState.Hidden)
            {
                if (Discovered(5, 1.6f)) Reveal();
                else if (act == Act.Wait && band.sprung) Begin(Act.Rouse, Random.Range(0f, 0.9f) + Mathf.Max(0, 20 - Walker.Flat(king.Position - Position).magnitude) / Self.rush // those further away set out first
                    + (band.size > 3 && Random.value < 0.3f ? Random.Range(3f, 7f) : 0)); // some come later
                else if (act == Act.Rouse && now >= actUntil) { Rise(); if (Random.value < 0.7f) Shouts(rushing, 0.8f); }
                return;
            }
            int left = band.size - band.lost;
            if (!IsChampion && (band.size > 2 && band.lost >= band.size * nerve || band.lost > 0 && left == 1 && Threat.Health < full * 0.6f))
            {
                // They are men, and want to live.
                Shouts(running, 0.7f, 8);
                Flee();
                return;
            }
            if (Snatches(king, now)) return;
            if (act == Act.Strike)
            {
                if (bound && prey != quarry) prey = Choose(king); // he was only in the way
                if ((raging || --bites > 0) && prey != null && prey.Standing) { Begin(Act.Charge, 2.5f); return; }
                goal = Away(prey != null ? prey.Position : king.Position, Random.Range(4f, 7f), 60); // a step back, and round him
                Begin(Act.Scatter, Random.Range(1f, 2.2f) / wild);
                return;
            }
            Hunt(king, now, 5.4f);
        }

        /// Is this the moment, and is he the one? Never two at once, and not before the guards have something else to do.
        bool Snatches(King king, float now)
        {
            if (snatchAt > now + 60) snatchAt = 0; // of another world
            if (now < snatchAt || now < metAt + 11 || band.size < 2 || raids || IsChampion || Ambushes.Kidnapper != null || !Ambushes.MayTake(king) || Threat.Health < full * 0.45f || king.Rides && Cart.Instance.Watched || Engaged() < 2) return false;
            // One who gets near enough while others keep the guards busy.
            if (Walker.Flat(king.Position - Position).sqrMagnitude > 21 * 21) return false;
            snatchAt = now + 1.2f;
            if (Random.value > 0.4f) return false;
            snatchAt = now + 25;
            Ambushes.Kidnapper = this;
            Enter(Stage.Dart);
            landsAt = feignAt = 0;
            body.LookAt(king.Position + Vector3.up * 1.5f);
            return true;
        }

        /// How many of the others have a guard or the commander before them just now.
        int Engaged()
        {
            int many = 0;
            foreach (var other in All) if (other != this && other.band == band && other.State == CreatureState.Attacking && other.stage == Stage.None && other.prey != null && other.prey.Who != Who.King && Walker.Flat(other.prey.Position - other.Position).sqrMagnitude < 49) many++;
            return many;
        }

        /// To the door behind the carriage, or straight to him.
        void Darts(King king, float now)
        {
            var cart = Cart.Instance;
            bool rides = king.Rides;
            if (now > stageAt + 17 || !Ambushes.MayTake(king)) { LetKing(); stage = Stage.None; Begin(Act.Prowl, 1); return; }
            Vector3 door = rides ? Cart.Outside(cart.Steps, 0.35f) : king.Position, to = Walker.Flat(door - Position);
            body.LookAt(king.Position + Vector3.up * 1.5f);
            Threat.FromGuards = Ambushes.Thickness * 0.35f; // he dodges them and does not fight, and at the king's side they dare not strike freely: it is the commander who stops him
            walker.Face(Vector3.zero);
            walker.GoTo(door + king.Velocity * 0.4f, Rush * 1.05f, rides ? 0.3f : 0.9f);
            bool there = to.sqrMagnitude < (rides ? 3.2f : 2.2f);
            if (!there || rides && cart.Speed > 3) return;
            if (rides) { Board(); return; }
            Enter(Stage.Wrench);
            pain = 0;
            stampAt = now + Random.Range(2.4f, 3.2f);
            body.Behave(Manner.Threaten);
            band.silent = 0;
            Shouts(threatening, 0.95f);
            CommandScreen.Say("A robber holds his blade at the king's throat! Strike him!");
        }

        /// On foot: he stands before him with his weapon raised, and takes him by the wrist.
        void Wrenches(King king, float now)
        {
            Vector3 to = Walker.Flat(king.Position - Position);
            walker.Stop();
            walker.Face(to);
            body.LookAt(king.Position + Vector3.up * 1.5f);
            king.Fears(body.Head);
            if (!Ambushes.MayTake(king) || to.sqrMagnitude > 9) { LetKing(); stage = Stage.None; body.Behave(Manner.None); return; }
            if (now < stampAt) return;
            Vector3 beside = Position + to.normalized * 0.2f + transform.right * 0.7f;
            if (!OnGround(beside, 1.5f, out var place)) place = Position;
            Ambushes.Instance.Seize(king, place);
            Away(king, now);
        }

        /// He has him, and both stand on the ground: into the dark with him.
        void Away(King king, float now)
        {
            Enter(Stage.Drag);
            towed = Position;
            pain = farthest = 0;
            progressAt = now;
            calledFor = 0;
            soundAt = now + 3.5f;
            nextLine = now + 6;
            var path = RoyalPath.Instance;
            Vector3 off = Walker.Flat(Position - path[king.PathIndex]);
            goal = Dark(off.sqrMagnitude > 0.5f ? off.normalized : transform.forward);
            body.Behave(Manner.Tug);
            band.silent = 0;
            Shouts(towing, 0.9f);
            CommandScreen.Say("They have the king! After him! Strike the man who drags him!");
            AdventureScreen.Aim("Free the king before he is dragged into the dark");
            foreach (var other in All) if (other.band == band && other != this) { if (other.bound) other.quarry = null; if (other.prey != null && other.prey.Who == Who.King) other.prey = null; } // the others hold off his men
        }

        /// A place far from the road, roughly in a direction.
        Vector3 Dark(Vector3 way)
        {
            Vector3 best = Position + way * 14;
            float most = 0;
            for (int i = 0; i < 9; i++)
            {
                if (!OnGround(towed + Quaternion.Euler(0, Random.Range(-55f, 55f), 0) * way * (Ambushes.GoneAt + 6), 4, out var place)) continue;
                float far = Walker.Flat(place - towed).magnitude * Random.Range(0.8f, 1);
                if (far > most) { most = far; best = place; }
            }
            return best;
        }

        void Drags(King king, float now)
        {
            if (!Ambushes.KingTaken) { stage = Stage.None; body.Behave(Manner.None); return; }
            float far = Walker.Flat(Position - towed).magnitude;
            if (far > farthest + 0.6f) { farthest = far; progressAt = now; }
            body.LookAhead();
            walker.Face(Vector3.zero);
            float behind = Walker.Flat(king.Position - Position).magnitude;
            if (behind > 1.9f) walker.Stop(); else walker.GoTo(goal, Tow, 1);
            king.Follow(Position - transform.forward * 0.8f - transform.right * 0.25f, behind > 1.3f ? 1.9f : Tow + 0.15f);
            if (Blocked(now) || Walker.Flat(goal - Position).sqrMagnitude < 3) goal = Dark(Quaternion.Euler(0, Random.Range(-70f, 70f), 0) * Walker.Flat(Position - towed).normalized);
            if (now > progressAt + 14) { Robbed(true); return; } // he does not get on with him and gives up
            if (now > soundAt)
            {
                soundAt = now + Random.Range(4f, 6f);
                Sounds.Play(Noise.ManShout, king.Position + Vector3.up * 1.6f, 1.8f);
                Speech.Say("The king", king.Position + Vector3.up * 1.8f, calledFor > 1 ? "Captain! I can no longer see you!" : Random.value < 0.5f ? "Captain! Here! To me!" : "Let go of me! Guards!", 0.95f);
            }
            else if (now > nextLine) { nextLine = now + 9; Shouts(towing, 0.6f); }
            if (calledFor == 0 && far > Ambushes.GoneAt * 0.4f) { calledFor = 1; CommandScreen.Say("The king is dragged further and further away! Follow the arrow!"); }
            else if (calledFor == 1 && far > Ambushes.GoneAt * 0.7f) { calledFor = 2; CommandScreen.Say("In a moment the king is gone! Strike the robber, or shoot him!"); Sounds.Play(Noise.Horn, king.Position, 0.8f); }
            if (far > Ambushes.GoneAt && now > stageAt + Ambushes.GoneAt / Tow * 0.9f) Ambushes.Instance.Gone();
        }

        /// A blow meets one who begs, runs to the king or holds him. True when nothing else gives way to it.
        bool Robbed() => Robbed(hit.mine || pain > full * 0.4f);
        bool Robbed(bool lets)
        {
            if (stage == Stage.Beg) { stage = Stage.None; body.Behave(Manner.None); Spring(1); return false; }
            if (!lets) return true;
            bool had = stage == Stage.Drag, door = stage == Stage.Wrench;
            LetWheel();
            LetKing();
            stage = Stage.None;
            body.Behave(Manner.None);
            snatchAt = Time.time + Random.Range(9f, 15f);
            if (hit.mine && Time.time < hitAt + 0.2f) { if (had) Renown.Earn(15, "The king is free"); else if (door) Renown.Earn(6, "Away from the door"); }
            Begin(Act.Prowl, Random.Range(2f, 4f));
            return false;
        }

        /// Whatever happens to him, his hands are open now.
        void LetKing()
        {
            if (Ambushes.Kidnapper != this) return;
            bool had = Ambushes.KingTaken;
            Ambushes.Kidnapper = null;
            Threat.FromGuards = Ambushes.Thickness;
            if (had) Ambushes.Instance.Release();
        }

        // ---- One who sits there and holds out his hand

        /// Call right after Lurk in a camp.
        internal void Beg()
        {
            Enter(Stage.Beg);
            manner = Manner.Weep;
            body.Behave(Manner.Weep, true);
            body.Hide(false);
            body.Mood = CreatureMood.Lurk;
            nextLine = 0;
            besideFor = Random.Range(3.5f, 8f); // how near the king has to be
        }

        void Begs(King king, float now)
        {
            Vector3 off = Walker.Flat(king.Position - Position);
            var eye = Ambushes.Eye;
            float mine = eye != null ? Walker.Flat(eye.position - Position).magnitude : 99, away = off.magnitude;
            walker.Stop();
            if (away < 25 || mine < 15) walker.Face(mine < away ? eye.position - Position : off);
            if (mine < 15) body.LookAt(eye.position); else body.LookAhead();
            if (mine < 18 && now > nextLine) { nextLine = now + Random.Range(7f, 11f); Speech.Say("Beggar", Position + Vector3.up, begging[Random.Range(0, begging.Length)], 0.6f); }
            if (away > besideFor && !(Vector3.Dot(off, king.Heading) > 3 && away < 30) && !band.sprung) return;
            stage = Stage.None;
            body.Behave(Manner.None);
            Spring(1.6f);
            band.silent = 0;
            Shouts(rushing, 0.95f);
            Begin(Act.Advance, 6);
        }
    }
}
