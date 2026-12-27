using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// The evening of somebody in the castle beside his trade: he fetches what he needs and brings what others wait for, meets his friend or his rival, eats, prays, and goes to bed.
    /// Everything happens in small steps, each time Town lets him think. Whoever is needed elsewhere (Acting) leaves it at once, and what he carried is back where it came from.
    public sealed partial class Townsman
    {
        enum Plan { None, Haul, Meet, Eat, Pray, Sleep, Watch, Shoe, Count, Steal, Shelter, Water }

        readonly struct Way_ { public readonly string Who; public readonly Ware From, To; public readonly Held Load; public Way_(string who, Ware from, Ware to, Held load) { Who = who; From = from; To = to; Load = load; } }
        static readonly Way_[] ways =
        {
            new Way_("Baker", Ware.Flour, Ware.Meal, Held.Sack), new Way_("Scullion", Ware.Wood, Ware.Fuel, Held.Basket), new Way_("Scullion", Ware.Well, Ware.Water, Held.Bucket),
            new Way_("Woodcutter", Ware.Wood, Ware.Fuel, Held.Basket), new Way_("Stable boy", Ware.Shoes, Ware.Shod, Held.Basket), new Way_("Kitchen maid", Ware.Bread, Ware.Table, Held.Basket),
            new Way_("Kitchen maid", Ware.Soup, Ware.Table, Held.Basket), new Way_("Maid", Ware.Linen, Ware.Keep, Held.Basket), new Way_("Kitchen maid", Ware.Well, Ware.Water, Held.Bucket)
        };

        internal const Gesture Eating = Gesture.Eat;
        static float raidAt = -999, countAt; // when creatures were last in the castle
        static int eating, sleeping;
        internal static float SinceRaid => Time.time - raidAt;

        Plan plan;
        int leg, walked;
        TownStore from, to;
        Held load;
        int carries, nook = -1, tie;
        Bond bond;
        string[] talk;
        Townsman mate, host; // whom he goes to, and who comes to him
        Sentry sentry;
        Vector3 aim, beside;
        float dayAt, hungryAt, tiredAt, hostUntil, sleepUntil;
        bool attends, asleep, rose;
        NightMood sky;

        /// His own name, "Osric", or null for those who have none.
        public string Name => castle ? Folk.Name(title) : null;
        string called;
        /// How he is called on the screen when he speaks: "Osric, the smith".
        public string Called => called ??= Name == null ? title : Name + ", the " + title.ToLowerInvariant();
        /// He lies in his bed behind a door, and nobody sees him.
        public bool Asleep => asleep;
        /// What he is about to do, for checks.
        internal string Today => asleep ? "sleeps" : plan == Plan.None ? host != null ? "is visited" : "works" : plan + " " + leg + (from != null ? " " + from.Is : "") + (to != null ? ">" + to.Is : "") + (mate != null ? " " + mate.title : "");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void NewDay() { raidAt = -999; countAt = 0; eating = sleeping = 0; }

        /// Called once at the beginning of a night.
        void Dawn()
        {
            plan = Plan.None; mate = host = null; from = to = null; asleep = attends = false; nook = -1; carries = 0;
            float now = Time.time;
            dayAt = now + Between(3, 30);
            hungryAt = now + Between(30, 260);
            tiredAt = now + Between(200, 900);
            sky = NightMoods.Now;
        }

        /// He may leave his work for a while.
        bool Free_ => castle && !acting && !planted && !asleep && !scared && plan == Plan.None && host == null && trade != Trade.Queen && title != "Rider" && isActiveAndEnabled;

        /// Drops what he was about to do. What he carried is back in its place.
        internal void Leave()
        {
            if (host != null) { host = null; attends = false; }
            if (plan == Plan.None) return;
            if (carries > 0 && from != null) from.Put(carries);
            carries = 0;
            End(0);
        }

        /// He walks out of sight. A load arrives all the same, and after a while he comes back to his work, when nobody looks.
        internal void Vanish()
        {
            if (plan == Plan.Haul && from != null && to != null)
            {
                if (carries == 0) carries = from.Take(1);
                to.Put(carries);
                carries = 0;
            }
            Leave();
            if (!castle || !CastleLife.Home || acting || spots.Length == 0 || (transform.position - spots[0]).sqrMagnitude < 20 * 20) return;
            going = false;
            speed = 0;
            transform.position = stand = goal = spots[0];
            asleep = true;
            sleeping++;
            sleepUntil = Time.time + Between(20, 45);
        }

        void End(float pause)
        {
            if (from != null) from.Leave(this);
            if (to != null) to.Leave(this);
            if (mate != null && mate.host == this) { mate.host = null; mate.attends = false; mate.Figure.LookAhead(); }
            if (nook >= 0 && CastleSpots.Instance != null) CastleSpots.Instance.Leave(nook, this);
            if (plan == Plan.Eat) eating = Mathf.Max(0, eating - 1);
            if (plan == Plan.Haul || plan == Plan.Eat || plan == Plan.Watch || plan == Plan.Steal || plan == Plan.Shoe || plan == Plan.Water) Figure.Hold(Held.None);
            Figure.Rest();
            Figure.LookAhead();
            plan = Plan.None;
            nook = -1; leg = walked = 0; from = to = null; mate = null; sentry = null; talk = null;
            dayAt = Time.time + pause;
            stage = 0;
        }

        /// 1 he is there, 0 he goes, -1 he cannot come there.
        int Reach(Vector3 place, float near = 0.55f, float quick = 0)
        {
            Vector3 way = place - transform.position;
            if (Walker.Flat(way).sqrMagnitude < near * near && Mathf.Abs(way.y) < 1.5f) { walked = 0; stand = transform.position; return 1; }
            if (++walked > 5) { walked = 0; return -1; }
            Figure.Rest();
            GoTo(place, quick > 0 ? quick : natural);
            return going ? 0 : walked > 2 ? -1 : 0;
        }

        /// To the next step, after this time.
        void Next(float now, float pause) { leg++; busyUntil = now + pause; }
        void Tell(string words, float urgency = 0.22f) { if (words != null && !Story.Plays && Town.Heard(transform.position, 12)) Speech.Say(Called, transform.position + Vector3.up * 1.5f, words, urgency); }

        /// His evening beside his trade. True: he is busy with that, and his trade waits.
        bool Day(float now)
        {
            if (!castle) return false;
            if (!CastleLife.Home || trade == Trade.Queen || title == "Rider") { Leave(); return false; }
            if (CastleLife.Raided) raidAt = now;
            if (host != null)
            {
                if (now > hostUntil || host.mate != this) { host = null; attends = false; Figure.LookAhead(); }
                else if (attends) { Face(host.Position - transform.position); Figure.LookAt(host.Position + Vector3.up * (host.child ? 1 : 1.55f)); return true; }
                else return false; // he only comes yet
            }
            if (going) return plan != Plan.None; // children run while they think
            if (sky != NightMoods.Now && Weather(now)) return true;
            if (plan == Plan.None)
            {
                if (CastleLife.Drama && trade != Trade.Play && Gapes(now)) return true;
                if (now < dayAt) return false;
                if (!Decide(now)) { dayAt = now + Between(5, 13); return false; }
            }
            Step(now);
            return true;
        }

        /// Something is going on over there: whoever is free and near stops and looks.
        bool Gapes(float now)
        {
            Vector3 way = Walker.Flat(CastleLife.DramaAt - transform.position);
            float far = way.sqrMagnitude;
            if (far > 15 * 15 || far < 2.5f * 2.5f || Random.value > 0.7f) return false;
            Drop();
            Stop();
            Face(way);
            Watch(CastleLife.DramaAt + Vector3.up * 1.5f, now, 5);
            float r = Random.value;
            if (r < 0.35f) Do(Gesture.CrossArms, now, 3, 6); else if (r < 0.5f) Once(Gesture.Point, now, 1); else if (r < 0.6f) Once(Gesture.Nod, now, 1.5f); else Pause(now, 2, 5);
            return true;
        }

        // ---- What next

        bool Decide(float now)
        {
            if (trade == Trade.Play) return Random.value < 0.12f && Steals();
            if (Random.value < 0.85f && Hauls()) return true;
            if (title == "Stable boy" && now > waterAt && Thirsty()) { from = TownStore.Of(Ware.Well); if (from != null && from.Free(this)) { from.User = this; waterAt = now + Between(70, 150); plan = Plan.Water; return true; } from = null; }
            if (title == "Groom" && Random.value < 0.5f && Has(Ware.Shod, 1, out from)) { from.User = this; plan = Plan.Shoe; return true; }
            if (title == "Steward" && now > countAt && Random.value < 0.4f)
            {
                from = TownStore.Of(Random.value < 0.4f ? Ware.Bread : Random.value < 0.5f ? Ware.Wood : Ware.Flour);
                if (from != null && from.Free(this)) { countAt = now + 90; from.User = this; plan = Plan.Count; return true; }
                from = null;
            }
            if (now > tiredAt && sleeping < 4 && refuge != Vector3.zero && !child && !CastleLife.Raided && MaySleep()) { sleeping++; plan = Plan.Sleep; return true; }
            if (now > hungryAt && eating < 3)
            {
                hungryAt = now + Between(180, 420);
                bool noble = trade == Trade.Lady || title == "Chancellor" || title == "Countess" || title == "Steward" || title == "Lady-in-waiting";
                if (Has(noble ? Ware.Table : Ware.Bread, 1, out from)) { from.User = this; eating++; plan = Plan.Eat; return true; }
            }
            if ((title == "Baker" || title == "Kitchen maid") && Random.value < 0.4f && Has(Ware.Bread, 3, out from) && Hungry(out sentry)) { from.User = this; load = Held.Basket; plan = Plan.Watch; return true; }
            if (title == "Priest" && Random.value < 0.35f && Hungry(out sentry)) { plan = Plan.Watch; leg = 3; load = Held.None; return true; }
            if (trade != Trade.Lady && Random.value < 0.13f && Has(Ware.Chapel, 1, out from)) { from.User = this; plan = Plan.Pray; return true; }
            return Random.value < 0.6f && Visits();
        }

        /// For test plays: this comes next, if it is possible now.
        internal bool Order(string what)
        {
            for (int i = 0; i < 300; i++)
            {
                Leave();
                if (what == "Eat") hungryAt = 0; else hungryAt = Mathf.Max(hungryAt, Time.time + 60);
                if (what == "Sleep") tiredAt = 0;
                Decide(Time.time);
                if (plan.ToString() == what) return true;
            }
            Leave();
            return false;
        }

        bool Has(Ware what, int many, out TownStore store) { store = TownStore.Of(what); if (store != null && store.Count >= many && store.Free(this)) return true; store = null; return false; }

        /// What he is waited for with: rather there where the least is left.
        bool Hauls()
        {
            float least = 0.8f;
            int best = -1;
            for (int i = 0; i < ways.Length; i++)
            {
                if (ways[i].Who != title) continue;
                TownStore a = TownStore.Of(ways[i].From), b = TownStore.Of(ways[i].To);
                if (a == null || b == null || a.Count == 0 || b.Full || !a.Free(this) || !b.Free(this) || b.Endless && !a.Endless && a.Filled < 0.6f) continue;
                float need = b.Filled + Random.Range(0f, 0.2f);
                if (need < least) { least = need; best = i; }
            }
            if (best < 0) return false;
            from = TownStore.Of(ways[best].From);
            to = TownStore.Of(ways[best].To);
            from.User = to.User = this;
            load = ways[best].Load;
            plan = Plan.Haul;
            return true;
        }

        /// One of the men on watch, not too far away, who stands still.
        bool Hungry(out Sentry one)
        {
            one = null;
            int many = 0;
            foreach (var man in Sentry.All) if (!man.Down && !man.Rounds && !man.Outside && !man.Fights && (man.Position - transform.position).sqrMagnitude < 90 * 90 && Random.Range(0, ++many) == 0) one = man;
            return one != null;
        }

        bool Visits()
        {
            string whom = Folk.With(title, Random.Range(0, Folk.Count), out bond, out tie);
            Townsman one = whom != null && Random.value < 0.85f ? InTown(whom) : null;
            if (one == null || !one.Free_ || one.going || (one.Position - transform.position).sqrMagnitude > 60 * 60)
            {
                // Whoever is near: a neighbour.
                one = null;
                tie = -1;
                foreach (var other in Town.Present) if (other != this && other.Free_ && !other.going && !other.child && (other.Position - transform.position).sqrMagnitude < 14 * 14 && other.trade != Trade.Talk && (one == null || Random.value < 0.4f)) one = other;
                if (one == null) return false;
                bond = Folk.Tie(title, one.title);
            }
            mate = one;
            one.host = this;
            one.attends = false;
            one.hostUntil = Time.time + 70;
            plan = Plan.Meet;
            return true;
        }

        static Townsman InTown(string title) { foreach (var one in All) if (one.castle && one.title == title) return one; return null; }

        bool Steals()
        {
            if (title == "Lisbeth" || !Has(Ware.Bread, 3, out from) || (from.At - transform.position).sqrMagnitude > 45 * 45) { from = null; return false; }
            from.User = this;
            plan = Plan.Steal;
            return true;
        }

        /// The commander asks for these at their work, so they stay awake.
        bool MaySleep() => title == "Old servant" || title == "Dyer" || title == "Mason's wife" || title == "Washerwoman" || title == "Porter" || title == "Mason" || title == "Carter" || title == "Falconer" || title == "Rope maker" || title == "Laundress";

        /// The sky has changed: some look up, some say it, some go under a roof.
        bool Weather(float now)
        {
            sky = NightMoods.Now;
            if (plan != Plan.None || trade == Trade.Play || Random.value > 0.6f) return false;
            Figure.LookAt(transform.position + transform.forward * 6 + Vector3.up * 9);
            lookUntil = now + 4;
            Once(sky == NightMood.BloodMoon ? Gesture.Pray : sky == NightMood.Starry ? Gesture.Point : Gesture.LookAround, now, 1);
            if (Random.value < 0.4f) Tell(TownTalk.Sky(sky), 0.3f);
            if (sky == NightMood.Thunderstorm && refuge != Vector3.zero && Random.value < 0.4f) plan = Plan.Shelter;
            return true;
        }

        // ---- One step of it

        void Step(float now)
        {
            int there;
            switch (plan)
            {
                case Plan.Haul:
                    switch (leg)
                    {
                        case 0: there = Reach(from.At); if (there < 0) { End(20); return; } if (there > 0) Next(now, 0); break;
                        case 1:
                            Face(from.Look - transform.position);
                            carries = from.Take(from.Is == Ware.Soup || from.Is == Ware.Flour || from.Is == Ware.Well || from.Is == Ware.Linen && from.Count < 2 ? 1 : 2);
                            if (carries == 0) { End(10); return; }
                            if (from.Is == Ware.Well) { Toil(Labour.Haul, from.Look, 1.05f, now, 0, 0); Next(now, 6); break; } // the bucket comes up on its rope
                            Figure.Play(Gesture.Take);
                            Next(now, Figure.ImpactTime(Gesture.Take));
                            break;
                        case 2: Figure.Rest(); Figure.Hold(load); from.Leave(this); Next(now, 0.9f); break;
                        case 3: Figure.Hold(load); there = Reach(to.At); if (there < 0) { Leave(); return; } if (there > 0) Next(now, 0); break;
                        case 4: Face(to.Look - transform.position); Figure.Play(Gesture.Give); Next(now, Figure.ImpactTime(Gesture.Give)); break;
                        case 5: to.Put(carries); carries = 0; Figure.Hold(Held.None); if (Town.Heard(transform.position, 25)) Sounds.Play(Noise.WoodHit, transform.position + Vector3.up * 0.5f, 0.12f); if (Random.value < 0.5f) Tell(TownTalk.Brought(to.Is)); Next(now, 2); break;
                        default: End(Between(6, 22)); break;
                    }
                    break;

                case Plan.Water: // from the well to the horses at the rail, see TownStable
                    if (leg == 0) { Figure.Hold(Held.None); there = Reach(from.At); if (there < 0) { End(20); return; } if (there > 0) Next(now, 0); }
                    else if (leg == 1) { Face(from.Look - transform.position); Toil(Labour.Haul, from.Look, 1.05f, now, 0, 0); Next(now, 5); }
                    else if (leg == 2) { Figure.Rest(); Figure.Hold(Held.Bucket); from.Leave(this); stage = 10; Next(now, 0.7f); }
                    else if (stage >= 10) Waters(now);
                    else End(Between(5, 15));
                    break;

                case Plan.Shoe: // a shoe is nailed on
                    if (leg == 0) { there = Reach(from.At); if (there < 0) { End(20); return; } if (there > 0) Next(now, 0); }
                    else if (leg == 1) { Face(from.Look - transform.position); from.Take(1); Figure.Play(Gesture.Take); Next(now, 1.4f); }
                    else if (leg == 2) { Figure.Hold(Held.Hammer); Toil(Labour.Hammer, from.Look, 0.7f, now, 0, 0); Next(now, Between(7, 13)); }
                    else End(Between(20, 50));
                    break;

                case Plan.Count:
                    if (leg == 0) { there = Reach(from.At, 0.8f); if (there < 0) { End(20); return; } if (there > 0) Next(now, 0); }
                    else if (leg == 1) { Face(from.Look - transform.position); Figure.Play(Gesture.Point); Next(now, 2.6f); }
                    else if (leg == 2) { Tell(TownTalk.Counted(from.Is, from.Count), 0.3f); Figure.Play(from.Count < 4 ? Gesture.LookAround : Gesture.Nod); Next(now, 3.5f); }
                    else End(Between(20, 60));
                    break;

                case Plan.Eat: Eats(now); break;

                case Plan.Pray:
                    if (leg == 0) { there = Reach(from.At); if (there < 0) { End(40); return; } if (there > 0) Next(now, 0); }
                    else if (leg == 1) { Face(from.Look - transform.position); Figure.Work(Gesture.Pray); Next(now, Between(9, 20)); }
                    else End(Between(30, 80));
                    break;

                case Plan.Meet: Meets(now); break;
                case Plan.Watch: Brings(now); break;

                case Plan.Shelter:
                    if (leg == 0) { if (aim == Vector3.zero) aim = refuge + Town.Some(1.2f); there = Reach(aim, 0.6f, 2.2f); if (there != 0) Next(now, 0); }
                    else if (leg == 1) { aim = Vector3.zero; Figure.Work(Gesture.CrossArms); Next(now, Between(9, 26)); }
                    else End(Between(5, 20));
                    break;

                case Plan.Steal:
                    if (leg == 0) { there = Reach(from.At, 0.6f, 2.5f); if (there < 0) { End(60); return; } if (there > 0) Next(now, Between(0.2f, 0.8f)); }
                    else if (leg == 1) { Face(from.Look - transform.position); carries = from.Take(1); from.Leave(this); Figure.Play(Gesture.Take); Next(now, Figure.ImpactTime(Gesture.Take)); }
                    else if (leg == 2)
                    {
                        Figure.Hold(Held.Bread);
                        carries = 0;
                        var baker = InTown("Baker");
                        if (baker != null && !baker.acting && baker.isActiveAndEnabled && (baker.Position - transform.position).sqrMagnitude < 14 * 14)
                        {
                            baker.Face(transform.position - baker.Position);
                            if (baker.plan == Plan.None) baker.Play(Gesture.Point);
                            baker.Tell(TownTalk.Thief(title), 0.45f);
                        }
                        aim = spots[Random.Range(0, spots.Length)];
                        Next(now, 0.1f);
                    }
                    else if (leg == 3) { there = Reach(aim, 0.8f, 3.1f); if (there != 0) Next(now, 0.5f); }
                    else if (leg < 7) { Figure.Play(leg == 4 ? Gesture.LookAround : Eating); Next(now, 3.2f); }
                    else End(Between(90, 200));
                    break;

                case Plan.Sleep: Sleeps(now); break;
            }
        }

        /// A piece of bread, eaten at a fire or at the king's table, with a look around.
        void Eats(float now)
        {
            int there;
            switch (leg)
            {
                case 0: there = Reach(from.At); if (there < 0) { End(30); return; } if (there > 0) Next(now, 0); break;
                case 1: Face(from.Look - transform.position); if (from.Take(1) == 0) { End(20); return; } Figure.Play(Gesture.Take); Next(now, Figure.ImpactTime(Gesture.Take)); break;
                case 2:
                    Figure.Hold(Held.Bread);
                    var spots = CastleSpots.Instance;
                    nook = from.Is == Ware.Table || spots == null ? -1 : spots.Find(Nook.Fire, transform.position, 45);
                    if (nook >= 0) spots.Claim(nook, this);
                    if (from.Is != Ware.Table) from.Leave(this);
                    Next(now, 1);
                    break;
                case 3:
                    if (nook < 0) { Next(now, 0); break; }
                    there = Reach(CastleSpots.Instance[nook].at, 0.5f);
                    if (there != 0) { Face(CastleSpots.Instance[nook].look - transform.position); Next(now, 0.6f); }
                    break;
                case 4: case 6: case 7: Figure.Hold(Held.Bread); Figure.Play(Eating); Next(now, Between(3.4f, 5)); break;
                case 5: Figure.Play(Random.value < 0.5f ? Gesture.LookAround : Gesture.Nod); Next(now, Between(2, 4)); break;
                case 8: Figure.Hold(Held.None); if (nook >= 0) Figure.Work(Gesture.WarmHands); Next(now, Between(4, 12)); break;
                default: End(Between(15, 40)); break;
            }
        }

        /// Goes to somebody, and they talk: he, the other, he.
        void Meets(float now)
        {
            if (mate == null || mate.host != this || mate.acting || mate.scared || mate.asleep || !mate.isActiveAndEnabled) { End(Between(8, 20)); return; }
            Vector3 to = Walker.Flat(mate.Position - transform.position);
            switch (leg)
            {
                case 0:
                    if (to.sqrMagnitude < 1.5f * 1.5f && !mate.going) { walked = 0; Stop(); Next(now, 0.2f); break; }
                    aim = Town.Clear(mate.Position, mate.Position - to.normalized * 1.1f, this);
                    if (Reach(aim, 0.3f, child ? 0 : bond == Bond.Sweetheart ? natural * 1.12f : natural) < 0) { if (to.sqrMagnitude < 2.6f * 2.6f) Next(now, 0); else End(20); }
                    break;
                case 1:
                    mate.Drop();
                    mate.Stop();
                    mate.attends = true;
                    mate.hostUntil = now + 30;
                    mate.Face(-to);
                    Face(to);
                    talk = TownTalk.Exchange(tie, bond, tie < 0 || Folk.First(tie, title), SinceRaid);
                    Greets(bond);
                    Next(now, 1.6f);
                    break;
                case 2: Speaks(this, mate, 0, now); break;
                case 3: Speaks(mate, this, 1, now); break;
                case 4: if (talk.Length > 2) Speaks(this, mate, 2, now); else Next(now, 0.5f); break;
                case 5:
                    float r = Random.value;
                    Figure.Play(bond == Bond.Rival ? Gesture.CrossArms : bond == Bond.Sweetheart ? Gesture.Bow : r < 0.5f ? Gesture.Nod : Gesture.Wave);
                    mate.Figure.Play(bond == Bond.Rival ? Gesture.LookAround : bond == Bond.Sweetheart ? Gesture.Nod : bond == Bond.Master ? Gesture.Bow : Gesture.Nod);
                    Next(now, 2.2f);
                    break;
                default: hungryAt -= 10; End(Between(25, 80)); break;
            }
        }

        void Greets(Bond bond)
        {
            Figure.Play(bond == Bond.Sweetheart ? Gesture.Give : bond == Bond.Rival ? Gesture.Point : bond == Bond.Master ? Gesture.Point : Gesture.Wave);
            mate.Figure.Play(bond == Bond.Rival ? Gesture.CrossArms : bond == Bond.Sweetheart ? Gesture.Take : Gesture.Nod);
        }

        static void Speaks(Townsman who, Townsman listens, int which, float now)
        {
            who.Figure.Work(Gesture.Talk);
            listens.Figure.Rest();
            string words = which < listens_(who, listens).Length ? listens_(who, listens)[which] : null;
            who.Tell(words, 0.26f);
            var leads = who.plan == Plan.Meet ? who : listens;
            leads.Next(now, 1.9f + (words == null ? 0 : words.Length * 0.045f));
        }
        static string[] listens_(Townsman one, Townsman other) => (one.plan == Plan.Meet && one.talk != null ? one.talk : other.talk) ?? System.Array.Empty<string>();

        /// Bread for one on watch, or a blessing.
        void Brings(float now)
        {
            if (sentry == null || sentry.Down || sentry.Fights) { Leave(); return; }
            int there;
            switch (leg)
            {
                case 0: there = Reach(from.At); if (there < 0) { End(30); return; } if (there > 0) Next(now, 0); break;
                case 1: Face(from.Look - transform.position); carries = from.Take(2); if (carries == 0) { End(10); return; } Figure.Play(Gesture.Take); Next(now, Figure.ImpactTime(Gesture.Take)); break;
                case 2: Figure.Hold(load); from.Leave(this); Next(now, 0.8f); break;
                case 3:
                    if (load != Held.None) Figure.Hold(load);
                    Vector3 to = Walker.Flat(sentry.Position - transform.position);
                    if (to.sqrMagnitude < 1.6f * 1.6f) { walked = 0; Stop(); Next(now, 0.3f); break; }
                    if (Reach(Town.Clear(sentry.Position, sentry.Position - to.normalized * 1.2f, this), 0.3f) < 0) Leave();
                    break;
                case 4:
                    Face(sentry.Position - transform.position);
                    Figure.Play(load == Held.None ? Gesture.Bless : Gesture.Give);
                    Tell(load == Held.None ? TownTalk.Blessing() : TownTalk.Bread(true), 0.3f);
                    Next(now, 1.1f);
                    break;
                case 5:
                    carries = 0;
                    if (sentry.Figure != null) { sentry.Figure.LookAt(transform.position + Vector3.up * 1.5f); sentry.Figure.Play(load == Held.None ? Gesture.Nod : Gesture.Take); }
                    Next(now, 2.4f);
                    break;
                case 6:
                    if (load != Held.None && Town.Heard(sentry.Position, 12)) Speech.Say(sentry.Title, sentry.Position + Vector3.up * 1.6f, TownTalk.Bread(false), 0.26f);
                    if (sentry.Figure != null) sentry.Figure.LookAhead();
                    Next(now, 2.6f);
                    break;
                default: End(Between(30, 80)); break;
            }
        }

        /// To his door, and away, when nobody looks. After a while he comes out again.
        void Sleeps(float now)
        {
            if (leg == 0)
            {
                if (aim == Vector3.zero) { aim = refuge + Town.Some(0.5f); Tell(TownTalk.Yawn()); }
                int there = Reach(aim, 0.7f);
                if (there < 0) { aim = Vector3.zero; sleeping--; tiredAt = now + 200; End(20); return; }
                if (there > 0) { aim = Vector3.zero; Next(now, 0.5f); }
                return;
            }
            if (CastleLife.Raided || leg > 30) { sleeping--; tiredAt = now + 150; End(3); return; }
            if (Seen(transform.position)) { leg++; if (leg == 2) Figure.Play(Gesture.Wave); busyUntil = now + 1.5f; return; }
            End(0);
            asleep = true;
            sleepUntil = now + Between(80, 260);
            gameObject.SetActive(false);
        }

        /// The commander could see it happen there.
        static bool Seen(Vector3 place)
        {
            var eye = Ambushes.Eye;
            if (eye == null) return false;
            Vector3 way = place + Vector3.up - eye.position;
            float far = way.magnitude;
            return far < 34 && (far < 5 || Vector3.Dot(way / far, eye.forward) > 0.35f);
        }

        /// Town asks for this while he sleeps.
        internal bool Rises(float now)
        {
            if (!asleep || now < sleepUntil && CastleLife.Home || Seen(transform.position)) return false;
            GetsUp();
            return true;
        }

        void GetsUp()
        {
            if (!asleep) return;
            asleep = false;
            rose = true;
            sleeping = Mathf.Max(0, sleeping - 1);
            tiredAt = Time.time + Between(300, 700);
            dayAt = Time.time + Between(4, 12);
        }

        // ---- What his trade makes and needs

        /// He has finished a piece of work at his place.
        void Made()
        {
            if (!castle) return;
            TownStore store;
            switch (title)
            {
                case "Smith": store = TownStore.Of(Ware.Shoes) ?? TownStore.Of(Ware.Shod); // without a board of his own they go straight to the stable
                    if (store != null) store.Put(1); break;
                case "Woodcutter": store = TownStore.Of(Ware.Wood); if (store != null) store.Put(1); break;
                case "Wall mason": store = TownStore.Of(Ware.Stone); if (store != null) store.Take(1); break;
                case "Porter": store = TownStore.Of(Ware.Flour); if (store != null) store.Put(1); break;
                case "Mason": store = TownStore.Of(Ware.Stone); if (store != null) store.Put(1); break;
                case "Laundress": store = TownStore.Of(Ware.Linen); if (store != null) store.Put(1); break;
                case "Cook": if (Uses(Ware.Fuel) && Uses(Ware.Water)) { store = TownStore.Of(Ware.Soup); if (store != null) store.Put(2); } break;
            }
        }

        static bool Uses(Ware what) { var store = TownStore.Of(what); return store == null || store.Take(1) > 0; }
        /// Nobody needs more of it now.
        static bool Enough(Ware what) { var store = TownStore.Of(what); return store != null && store.Full; }

        /// Dough on the table, into the oven, out of the oven, onto the shelf.
        void Bakes(float now)
        {
            float r = Random.value;
            switch (stage)
            {
                case 0:
                    if (!At(0)) return;
                    Figure.Hold(Held.None);
                    if (TownStore.Has(Ware.Meal) == 0 || TownStore.Has(Ware.Fuel) == 0 || Enough(Ware.Bread)) { if (r < 0.5f) Do(Gesture.CrossArms, now, 4, 9); else Once(Gesture.LookAround, now, 2); return; }
                    Uses(Ware.Meal);
                    Toil(Labour.Push, looks[0], 0.88f, now, 9, 16, 0.3f); // kneads
                    stage = 1;
                    break;
                case 1: if (!At(1)) return; Uses(Ware.Fuel); Once(Gesture.Give, now, 0.6f); stage = 2; break;
                case 2: Do(r < 0.6f ? Gesture.WarmHands : Gesture.CrossArms, now, 8, 15); stage = 3; break;
                case 3: Once(Gesture.Take, now, 0.3f); stage = 4; break;
                default:
                    var shelf = TownStore.Of(Ware.Bread);
                    if (shelf != null) { shelf.Put(3); Face(shelf.transform.position - transform.position); }
                    Once(Gesture.Give, now, 1);
                    if (r < 0.4f) Tell("Fresh bread! It is still singing. Listen.", 0.25f);
                    stage = 0;
                    break;
            }
        }

        /// Rubs it in the tub, and hangs it on the line.
        void Washes(float now)
        {
            if (stage == 0) { if (!At(0)) return; Figure.Hold(Held.None); if (Enough(Ware.Linen)) { Pause(now, 5, 12); return; } Toil(Labour.Push, looks[0], 0.62f, now, 9, 20, 0.35f); stage = 1; }
            else if (stage == 1) { if (!At(1)) return; Once(Gesture.Give, now, 0); stage = 2; }
            else { Made(); Pause(now, 1, 4); stage = 0; }
        }

        /// Has an eye on the kitchen between two ways.
        void Helps(float now)
        {
            if (!At(Random.value < 0.75f ? 0 : spots.Length - 1)) return;
            float r = Random.value;
            if (r < 0.25f) Do(Gesture.WarmHands, now, 4, 9); else if (r < 0.6f) Once(Gesture.Take, now, 1); else if (r < 0.75f) Once(Gesture.LookAround, now, 1); else Pause(now, 3, 7);
        }
    }
}
