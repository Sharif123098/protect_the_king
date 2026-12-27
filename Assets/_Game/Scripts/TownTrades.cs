using UnityEngine;

namespace ProtectTheKing
{
    /// The daily life of townspeople: work with pauses, courtesy towards the king, a word for the commander, and fear.
    public sealed partial class Townsman
    {
        internal float ThinkAt { get; private set; }

        int stage, spot, missed, heardStrokes;
        float busyUntil, nextKing, nextPlayer, lookUntil, calmAt, cheeredAt;
        bool scared, hidden;

        /// Stops where he is, for somebody who may want to talk to him.
        internal void Wait(float seconds) { Stop(); Figure.Rest(); busyUntil = Mathf.Max(busyUntil, Time.time + seconds); }
        void Forget(float pause) { stage = 0; busyUntil = Time.time + pause; scared = hidden = false; ThinkAt = Time.time + Mathf.Min(pause, 0.3f); }

        float Between(float from, float to) => Random.Range(from, to);

        internal void Think(float now)
        {
            ThinkAt = now + (trade == Trade.Play ? Between(0.16f, 0.3f) : Between(0.25f, 0.6f));
            if (acting || asleep) return;
            if (lookUntil > 0 && now > lookUntil) { lookUntil = 0; Figure.LookAhead(); }
            if (Fear(now) || Joy(now) || Homage(now) || Greeting(now)) return;
            if (now < busyUntil || going && trade != Trade.Play) return;
            if (Day(now)) return;
            if (trade != Trade.Play && (transform.position - stand).sqrMagnitude > 0.35f && push.sqrMagnitude < 0.01f) { Vector3 back = stand, way = facing; GoTo(stand, natural); if (!going) stand = transform.position; else { stand = back; facing = way; } return; }
            Routine(now);
        }

        // ---- What interrupts him

        /// Creatures are near: into the next doorway, or down with the arms over the head.
        bool Fear(float now)
        {
            if (Town.Danger(transform.position, scared ? 30 : 21))
            {
                calmAt = now + Between(3, 9);
                if (!scared)
                {
                    scared = true;
                    hidden = false;
                    Leave();
                    Drop();
                    float far = (refuge - transform.position).sqrMagnitude;
                    if (refuge != Vector3.zero && far > 1 && far < 900 && trade != Trade.Mother && trade != Trade.Queen) GoTo(refuge + Town.Some(0.8f), Between(2.7f, 3.5f)); else Stop();
                    if (Random.value < 0.3f) Say(Words.Fear, 0.5f);
                }
                if (!going && !hidden) { hidden = true; Face(transform.position - Guard.DangerPlace); Figure.Work(Gesture.Cower); }
                return true;
            }
            if (!scared) return false;
            if (now < calmAt) return true;
            scared = hidden = false;
            Figure.Rest();
            Figure.Play(Gesture.LookAround);
            busyUntil = now + Between(2.5f, 5);
            return true;
        }

        /// The girl lives: whoever is near comes to the bed, claps and cheers.
        bool Joy(float now)
        {
            if (castle || now > Town.CheerUntil) { if (cheeredAt > 0) { cheeredAt = 0; Figure.Rest(); Figure.LookAhead(); busyUntil = now + Between(0.5f, 3); } return false; }
            var bed = Sickbed.Instance;
            if (bed == null) return false;
            float away = (transform.position - bed.transform.position).sqrMagnitude;
            if (away > 50 * 50) return false;
            if (cheeredAt == 0)
            {
                cheeredAt = 0.01f;
                Drop();
                if (away > 49 && trade != Trade.Stall) GoTo(Town.Around(bed, away < 400 ? 4.5f : 6), child ? 3 : Between(1.6f, 2.6f)); else Stop();
            }
            if (going) return true;
            Face(bed.Head - transform.position);
            if (now < cheeredAt) return true;
            float r = Random.value;
            var how = child ? r < 0.5f ? Gesture.Cheer : r < 0.8f ? Gesture.Clap : Gesture.Wave : trade == Trade.Elder ? r < 0.5f ? Gesture.Pray : Gesture.Nod : r < 0.45f ? Gesture.Clap : r < 0.72f ? Gesture.Cheer : r < 0.86f ? Gesture.Wave : Gesture.Pray;
            Figure.LookAt(bed.Head);
            Figure.Play(how);
            cheeredAt = now + Figure.Length(how) + Between(0, 1.4f);
            if (r < 0.2f) Say(Words.Cheer, 0.35f);
            return true;
        }

        /// The king passes: everybody looks up, most show respect, each in his own way.
        bool Homage(float now)
        {
            var king = King.Instance;
            if (king == null) return false;
            float away = (king.Position - transform.position).sqrMagnitude;
            if (away > 15 * 15 || now < nextKing) return false;
            if (trade == Trade.Queen || trade == Trade.Lady || trade == Trade.Mother || trade == Trade.Healer) { nextKing = now + Between(5, 14); Watch(king.Position + Vector3.up * 2, now, Between(3, 7)); return false; }
            if (away > 10.5f * 10.5f)
            {
                nextKing = now + Between(1.5f, 4);
                if (!going && Random.value < 0.5f) Watch(king.Position + Vector3.up * 2, now, Between(1, 3));
                return false;
            }
            nextKing = now + Between(45, 110);
            if (trade == Trade.Play && Random.value < 0.4f) return false;
            Drop();
            Stop();
            Face(king.Position - transform.position);
            Watch(king.Position + Vector3.up * 1.7f, now, Between(4, 8));
            float r = Random.value;
            bool glad = Town.Cheerful(castle);
            var how = child ? r < 0.55f ? Gesture.Wave : r < 0.8f ? Gesture.Bow : Gesture.Cheer : glad && r < 0.45f ? r < 0.2f ? Gesture.Cheer : Gesture.Clap : r < 0.72f ? Gesture.Bow : r < 0.88f && trade != Trade.Elder && !woman ? Gesture.Homage : Gesture.Nod;
            Figure.Play(how);
            busyUntil = now + Figure.Length(how) + Between(0.5f, 2.5f);
            if (Random.value < 0.4f) Say(Words.King, 0.3f);
            return true;
        }

        /// The commander comes near: a look, a nod, now and then a word.
        bool Greeting(float now)
        {
            if (Town.Player == null || Story.Plays) return false;
            Vector3 eye = Town.PlayerAt;
            float away = (eye - transform.position).sqrMagnitude;
            if (away > 4.2f * 4.2f) return false;
            if (lookUntil == 0 && Random.value < 0.35f) Watch(eye, now, Between(1.2f, 3));
            if (now < nextPlayer || now < Town.GreetAt || Vector3.Dot(eye - transform.position, transform.forward) < -1.2f) return false;
            nextPlayer = now + Between(40, 100);
            Town.GreetAt = now + Between(5, 11);
            Watch(eye, now, Between(3, 5));
            bool busy = Figure.Holds != Held.None || going;
            if (!busy)
            {
                if (trade != Trade.Mother && trade != Trade.Pray) Face(eye - transform.position);
                float r = Random.value;
                Figure.Play(child ? r < 0.6f ? Gesture.Wave : Gesture.Bow : r < 0.5f ? Gesture.Nod : r < 0.75f ? Gesture.Bow : Gesture.Wave);
                busyUntil = Mathf.Max(busyUntil, now + Between(2, 4));
            }
            string mine = Name != null && CastleLife.Home && Random.value < 0.6f ? TownTalk.Own(title, SinceRaid) : null;
            if (mine != null) Speech.Say(Called, transform.position + Vector3.up * 1.5f, mine, 0.34f);
            else Say(trade == Trade.Mother ? Words.Mother : trade == Trade.Healer ? Words.Healer : trade == Trade.Elder ? Words.Elder : trade == Trade.Queen ? Words.Queen : child ? Words.Child : Words.Player, 0.34f);
            return !busy;
        }

        void Watch(Vector3 place, float now, float seconds) { Figure.LookAt(place); lookUntil = now + seconds; }

        void Say(Words moment, float urgency) => Speech.Say(Called, transform.position + Vector3.up * 1.5f, TownLines.Pick(moment, castle, woman), urgency);

        /// Lets the work be, but keeps the tool.
        void Drop() { Figure.Rest(); if (Figure.Holds == Held.Crate || Figure.Holds == Held.Axe || Figure.Holds == Held.Ladle) Figure.Hold(Held.None); if (trade != Trade.Carry) stage = 0; }

        // ---- His own life

        /// Works with his hands on the thing itself: what is hit, kneaded or pulled lies at this height over the ground. If it is not within his reach, he works on what is right before him.
        void Toil(Labour kind, Vector3 thing, float high, float now, float from, float to, float effort = 0.7f)
        {
            Vector3 here = transform.position, way = Walker.Flat(thing - here);
            float far = way.magnitude, room = Figure.Room(kind);
            way = far > 0.05f ? way / far : transform.forward;
            Vector3 at = here + way * (far < room * 1.7f ? Mathf.Clamp(far, room * 0.8f, room * 1.15f) : room), side = new Vector3(way.z, 0, -way.x);
            at.y = here.y + high;
            if (kind == Labour.Hammer) Figure.Work(kind, at - side * 0.16f, at, effort);
            else if (kind == Labour.Haul) Figure.Work(kind, at + Vector3.up * 0.45f, at, effort);
            else if (kind == Labour.Push) Figure.Work(kind, at - side * 0.13f, at + side * 0.13f, effort);
            else Figure.Work(kind, at, at, effort);
            busyUntil = now + Between(from, to);
        }

        void Do(Gesture gesture, float now, float from, float to) { Figure.Work(gesture); busyUntil = now + Between(from, to); }
        void Once(Gesture gesture, float now, float pause) { Figure.Rest(); Figure.Play(gesture); busyUntil = now + Figure.Length(gesture) + pause; }
        void Pause(float now, float from, float to) { Figure.Rest(); busyUntil = now + Between(from, to); }

        /// Is he at that place of his? Otherwise he sets out for it.
        bool At(int which, float some = 0)
        {
            which = Mathf.Clamp(which, 0, spots.Length - 1);
            if (spot == which && (transform.position - stand).sqrMagnitude < 0.36f && (transform.position - spots[which]).sqrMagnitude < 0.36f + some * some * 2) { missed = 0; Face(looks[which] - transform.position); return true; }
            if (spot == which && ++missed > 3) { missed = 0; stand = transform.position; Face(looks[which] - transform.position); return true; } // somebody stands there
            if (spot != which) missed = 0;
            Figure.Rest();
            spot = which;
            GoTo(some > 0 ? spots[which] + Town.Some(some) : spots[which], natural);
            if (!going) { stand = transform.position; Face(looks[which] - transform.position); return (transform.position - spots[which]).sqrMagnitude < 4; }
            return false;
        }

        void Routine(float now)
        {
            if (spots.Length == 0) return;
            float r = Random.value;
            bool glad = Town.Cheerful(castle);
            switch (trade)
            {
                case Trade.Smith:
                    if (stage == 0) { if (!At(0)) return; Figure.Hold(Held.Hammer); Toil(Labour.Hammer, looks[0], 0.88f, now, 7, 20); stage = spots.Length > 2 && r < 0.45f ? 3 : r < 0.7f ? 1 : 2; }
                    else if (stage == 3) // the iron goes into the water, then he looks along it
                    {
                        if (!At(2)) return;
                        Once(Gesture.Give, now, 0.8f);
                        if (Town.Heard(transform.position, 24)) { Sounds.Play(Noise.Release, looks[2] + Vector3.up * 0.6f, 0.5f); for (int i = 0; i < 3 && Volley.Instance != null; i++) Volley.Instance.Smoke(looks[2] + Vector3.up * (0.6f + i * 0.2f), Vector3.up * 0.7f + Random.insideUnitSphere * 0.2f, 1.8f, 0.3f, new Color(0.7f, 0.72f, 0.78f, 0.25f)); }
                        stage = 1;
                    }
                    else if (stage == 1) { if (r < 0.5f) Once(Gesture.LookAround, now, 0.5f); else Do(Gesture.CrossArms, now, 3, 8); stage = r < 0.6f ? 0 : 2; }
                    else if (stage == 2) { if (!At(1)) return; Made(); Figure.Hold(Held.None); Once(Gesture.Take, now, 0.5f); stage = 0; }
                    break;

                case Trade.Carry: // fetches something here, brings it there, and has a rest now and then
                    switch (stage)
                    {
                        case 0: if (!At(0)) return; Figure.Hold(Held.None); Once(Gesture.Take, now, Figure.ImpactTime(Gesture.Take) - Figure.Length(Gesture.Take)); stage = 1; break;
                        case 1: Figure.Hold(tool); busyUntil = now + 1.7f; stage = 2; break;
                        case 2: if (title == "Stable hand" && Thirsty()) { stage = 10; return; } if (!At(1)) return; Once(Gesture.Give, now, -1.2f); stage = 3; break;
                        case 10: case 11: case 12: Waters(now); break;
                        case 3: Made(); Figure.Hold(Held.None); if (r < 0.3f) Do(Gesture.CrossArms, now, 4, 10); else if (r < 0.5f) Once(Gesture.LookAround, now, 0.6f); else Pause(now, 1, 4); stage = spots.Length > 2 && Random.value < 0.35f ? 4 : 0; break;
                        default: if (!At(2)) return; Pause(now, 4, 12); stage = 0; break;
                    }
                    break;

                case Trade.Sweep:
                    Figure.Hold(Held.Broom);
                    if (stage == 0) { if (!At(Random.Range(0, spots.Length), 0.7f)) { stage = 1; return; } }
                    if (r < 0.75f) Do(Gesture.Sweep, now, 5, 14); else Pause(now, 2, 6);
                    stage = 0;
                    break;

                case Trade.Cook:
                    if (stage == 0) { if (!At(0)) return; Figure.Hold(Held.Ladle); Do(Gesture.Stir, now, 8, 22); Made(); stage = r < 0.5f ? 1 : 2; }
                    else if (stage == 1) { Once(r < 0.5f ? Gesture.LookAround : Gesture.Nod, now, 1); stage = 0; }
                    else { if (!At(1)) return; Figure.Hold(Held.None); Once(Gesture.Take, now, 0.4f); stage = 0; }
                    break;

                case Trade.Chop:
                    if (stage == 0) { if (!At(0)) return; Figure.Hold(Held.Axe); if (castle && Enough(Ware.Wood)) { Figure.Rest(); busyUntil = now + Between(5, 12); return; } Toil(Labour.Chop, looks[0], 0.7f, now, 9, 21); Made(); stage = r < 0.4f ? 1 : 2; }
                    else if (stage == 1) { Pause(now, 3, 7); stage = 0; }
                    else { Figure.Hold(Held.None); if (!At(1)) return; Once(Gesture.Take, now, 0.4f); stage = 0; }
                    break;

                case Trade.Fork:
                    Figure.Hold(Held.Pitchfork);
                    if (!At(r < 0.7f ? spot : Random.Range(0, spots.Length))) return;
                    if (r < 0.8f) Do(Gesture.Fork, now, 8, 18); else Pause(now, 3, 7);
                    break;

                case Trade.Feed:
                    if (stage == 0) { if (!At(Random.Range(0, spots.Length), 0.4f)) { stage = 1; return; } }
                    if (r < 0.6f) Do(Gesture.Sow, now, 5, 11); else Pause(now, 4, 10);
                    stage = 0;
                    break;

                case Trade.Bake: Bakes(now); break;
                case Trade.Wash: Washes(now); break;
                case Trade.Help: Helps(now); break;
                case Trade.Talk: Converse(now, glad); break;
                case Trade.Play: PlayTag(now); break;

                case Trade.Warm:
                    if (spots.Length > 1 && r < 0.08f) { At(1); return; }
                    if (!At(r > 0.95f ? spots.Length - 1 : 0)) return;
                    if (r < 0.62f) Do(Gesture.WarmHands, now, 8, 24); else if (r < 0.78f) Do(Gesture.CrossArms, now, 6, 14); else if (r < 0.9f) Do(Gesture.Talk, now, 4, 9); else Once(Gesture.LookAround, now, 1);
                    break;

                case Trade.Stall:
                    if (!At(r < 0.75f ? 0 : Random.Range(0, spots.Length))) return;
                    if (r < 0.25f) Once(Gesture.Take, now, 0.5f); else if (r < 0.5f) { Do(Gesture.Talk, now, 3, 6); if (Town.Heard(transform.position, 13) && Random.value < 0.25f) Say(Words.Stall, 0.25f); }
                    else if (r < 0.7f) Do(Gesture.CrossArms, now, 6, 15); else if (r < 0.8f) Once(Gesture.Wave, now, 1); else Pause(now, 4, 10);
                    break;

                case Trade.Pray:
                    if (!At(r < 0.85f ? 0 : spots.Length - 1)) return;
                    if (r < 0.6f) Do(Gesture.Pray, now, 10, 25); else if (r < 0.8f) Once(woman ? Gesture.Bow : Gesture.Homage, now, 1); else Pause(now, 4, 9);
                    break;

                case Trade.Stroll:
                    if (tool != Held.None) Figure.Hold(tool);
                    if (stage == 0) { stage = 1; if (!At((spot + Random.Range(1, Mathf.Max(2, spots.Length))) % spots.Length, 0.5f)) return; }
                    if (r < 0.35f) Once(Gesture.LookAround, now, 1); else Pause(now, 2, 11);
                    stage = 0;
                    break;

                case Trade.Queen: // worries about him, and does not show it to everybody
                    if (!At(0)) return;
                    if (r < 0.2f) Do(Gesture.Pray, now, 6, 12);
                    else if (r < 0.45f) { var lady = Find("Lady"); if (lady != null) Watch(lady.Position + Vector3.up * 1.5f, now, 4); Do(Gesture.Talk, now, 3, 6); }
                    else Pause(now, 5, 14);
                    break;

                case Trade.Lady:
                    if (!At(0)) return;
                    if (r < 0.3f) { var queen = Find("Queen"); if (queen != null) Watch(queen.Position + Vector3.up * 1.55f, now, 4); Once(Gesture.Nod, now, 3); }
                    else Pause(now, 5, 13);
                    break;

                case Trade.Mother:
                    if (!At(r < 0.8f ? 0 : spots.Length - 1)) return;
                    if (r < 0.5f) Do(Gesture.Tend, now, 9, 22);
                    else if (glad) { if (r < 0.7f) Once(Gesture.Clap, now, 2); else Do(Gesture.Talk, now, 4, 8); }
                    else if (r < 0.75f) Do(Gesture.Weep, now, 6, 14); else Do(Gesture.Pray, now, 6, 13);
                    break;

                case Trade.Healer:
                    if (!At(r < 0.6f ? 0 : Random.Range(0, spots.Length))) return;
                    if (r < 0.25f) Once(Gesture.Take, now, 1); else if (r < 0.5f) Do(glad ? Gesture.Talk : Gesture.Pray, now, 5, 11); else if (r < 0.65f) Do(Gesture.Tend, now, 6, 12); else Pause(now, 4, 10);
                    break;

                case Trade.Elder:
                    Figure.Hold(Held.Staff);
                    if (!At(r < 0.8f ? 0 : Random.Range(0, spots.Length))) return;
                    if (r < 0.3f) Do(Gesture.Talk, now, 4, 8); else if (r < 0.5f) Once(Gesture.LookAround, now, 2); else Pause(now, 5, 14);
                    break;

                default: // Watch: on the doorstep, at the gate
                    if (tool != Held.None) Figure.Hold(tool);
                    if (!At(r < 0.85f ? 0 : Random.Range(0, spots.Length))) return;
                    if (r < 0.4f) Do(Gesture.CrossArms, now, 7, 18); else if (r < 0.6f) Once(Gesture.LookAround, now, 2); else Pause(now, 5, 13);
                    break;
            }
        }

        /// Talks in twos and threes: one speaks, the others look at him, nod, and answer after a while.
        void Converse(float now, bool glad)
        {
            if (spots.Length > 1 && Random.value < 0.03f) { At(1); busyUntil = now + Between(8, 20); return; }
            if (!At(0)) return;
            var speaker = Town.Speaker(circle, now, this);
            if (speaker == null) { Pause(now, 3, 6); return; }
            if (speaker == this)
            {
                Do(Gesture.Talk, now, 2.5f, 4);
                if (!woman && !child && Town.Heard(transform.position, 12) && Random.value < 0.5f) Sounds.Play(Noise.ManTalk, transform.position + Vector3.up * 1.6f, 0.16f);
                return;
            }
            Watch(speaker.Position + Vector3.up * (speaker.child ? 1 : 1.55f), now, 4);
            float r = Random.value;
            if (r < 0.3f) Once(Gesture.Nod, now, Between(1, 3)); else if (r < 0.55f) Do(Gesture.CrossArms, now, 4, 10); else if (glad && r < 0.65f) Once(Gesture.Clap, now, 1); else if (r < 0.72f) Once(Gesture.LookAround, now, 1); else Pause(now, 2, 6);
        }

        /// Children play tag, and need a rest after a while.
        void PlayTag(float now)
        {
            var hunter = Town.Hunter(circle, now, out bool rests);
            if (rests || hunter == null)
            {
                if (going) return;
                float r = Random.value;
                if (r < 0.35f) Once(Gesture.Wave, now, 1); else if (r < 0.6f) Do(Gesture.Talk, now, 3, 6); else if (r < 0.75f) Do(Gesture.Clap, now, 2, 3); else Pause(now, 2, 5);
                return;
            }
            Figure.Rest();
            if (hunter == this)
            {
                var prey = Town.Prey(circle, this);
                if (prey == null) return;
                Vector3 to = prey.Position - transform.position;
                if (to.sqrMagnitude < 0.95f) { Town.Caught(circle, prey, now); Stop(); Face(to); Once(Gesture.Cheer, now, 0); prey.Tagged(now); return; }
                Chase(prey.Position + prey.heading * (prey.speed * 0.35f), Mathf.Min(3.1f, 2.2f + to.magnitude * 0.2f));
                return;
            }
            Vector3 from = transform.position - hunter.Position;
            if (from.sqrMagnitude > 30) { if (Random.value < 0.4f) { Stop(); Face(-from); Once(Random.value < 0.5f ? Gesture.Wave : Gesture.Cheer, now, -0.5f); } return; }
            if (going && now < keepUntil) return;
            // Away from him, to the place that is best to reach.
            int best = -1;
            float most = -99;
            for (int i = 0; i < spots.Length; i++)
            {
                float far = (spots[i] - hunter.Position).magnitude - 0.55f * (spots[i] - transform.position).magnitude + Random.Range(0f, 1.5f);
                if ((spots[i] - transform.position).sqrMagnitude > 2 && far > most) { most = far; best = i; }
            }
            if (best >= 0) Chase(spots[best], Between(2.5f, 3.05f));
        }

        void Chase(Vector3 place, float quick) { GoTo(place, quick); keepUntil = Time.time + Between(0.7f, 1.6f); }
        float keepUntil;

        void Tagged(float now) { Stop(); Once(Gesture.LookAround, now, -1.8f); }

        /// Blows of his tool that nobody has heard yet.
        internal bool Struck(out Noise noise, out float volume)
        {
            noise = trade == Trade.Smith ? Noise.SteelHit : trade == Trade.Chop ? Noise.WoodHit : Noise.Scrape;
            volume = trade == Trade.Smith ? 0.3f : trade == Trade.Chop ? 0.4f : 0.1f;
            int strokes = Figure.Strokes;
            if (strokes == heardStrokes) return false;
            heardStrokes = strokes;
            return trade == Trade.Smith || trade == Trade.Chop;
        }
    }
}
