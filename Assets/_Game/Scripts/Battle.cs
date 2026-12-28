using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// How the guards share a danger among them: a few go at each enemy from different sides, the others spread out, watch every direction and search the undergrowth.
    public sealed partial class Guard
    {
        /// Something he does for a while instead of his duty. The first ones belong to danger (here), the others to the commander (Regard.cs).
        enum Errand { None, Search, Mate, Check, Peer, LookBack, With, Between, Gather, Beside, Mend }

        /// Somebody has found an enemy who still lies in wait: who, and which.
        public static event Action<Guard, Threat> Spied;

        const int Sectors = 12;

        static readonly List<Threat> known = new List<Threat>(); // those in hiding that were reported already
        static float nextSearch;

        Errand errand;
        Guard partner;
        Vector3 errandAt, errandWay, watchOff;
        float errandFrom, errandUntil, afterUntil, nextSpy, spyUntil;
        int errandStep, sector = -1; // which twelfth of the circle around the king he watches
        Threat spied;
        bool shown;

        void EndErrand()
        {
            if (errand == Errand.None) return;
            if (errand == Errand.With || errand == Errand.Between) lastWith = Time.time;
            errand = Errand.None;
            partner = null;
            crouched = false;
            phase = Phase.None;
        }

        /// True while he has something else to do than his duty.
        bool Busy(King king)
        {
            if (errand == Errand.None) return false;
            float now = Time.time;
            if (now < errandFrom) return false; // has not made up his mind yet
            switch (errand)
            {
                case Errand.Search: return Search(king);
                case Errand.Mate: return Accompany(king);
                case Errand.Check: return Check(king);
                default: return Attend(king);
            }
        }

        // ---- A part of the dark for everyone

        /// Spreads out: goes to a place in his own direction, looks into the dark, moves on after a while.
        void WatchOut(King king, float least, float most)
        {
            float now = Time.time;
            bool travels = king.Velocity.sqrMagnitude > 0.6f;
            Vector3 post = Post;
            most = Mathf.Min(most, 4.5f);
            least = Mathf.Min(least, 1);
            if (sector < 0) phase = Phase.None;
            if (phase == Phase.Looking)
            {
                if (travels && Walker.Flat(post + watchOff - Position).sqrMagnitude > 16) { phase = Phase.Going; begunAt = now; giveUpAt = now + 9; }
                else if (now < until)
                {
                    Say(brisk ? "Watching the dark" : "Looking around");
                    if (now < nextStep) return;
                    nextStep = now + Random.Range(0.9f, 2.4f);
                    Vector3 there = Quaternion.Euler(0, Random.Range(-60f, 60f), 0) * Walker.Flat(Position - king.Position);
                    TurnTo(there, 3);
                    LookTo(Dark(there, 11), 1.6f);
                    if (figure != null && Random.value < 0.18f) figure.Play(Gesture.LookAround);
                    return;
                }
                else
                {
                    if (now >= nextSearch && StartSearch(king)) return;
                    if (Random.value < 0.3f) sector = -1;
                    phase = Phase.None;
                }
            }
            if (phase != Phase.Going)
            {
                if (sector < 0) sector = ChooseSector(king);
                Vector3 way = Quaternion.Euler(0, sector * 360f / Sectors + Random.Range(-14f, 14f), 0) * Vector3.forward, from = Cart.Outside(post, 0.8f);
                goal = WalkOut(from, way, Random.Range(least, most));
                watchOff = goal - post;
                phase = Phase.Going;
                begunAt = now;
                giveUpAt = now + 9;
                pace = brisk ? Random.Range(2.6f, 4.2f) : Random.Range(1.4f, 2.2f);
                crouched = brisk && Random.value < (duty == Duty.Scout ? 0.7f : duty == Duty.Outer ? 0.3f : 0.1f) && !rides;
            }
            Vector3 to = travels ? post + watchOff : goal;
            float away = Walker.Flat(to - Position).magnitude;
            if (away < 0.9f || (There && now > begunAt + 0.6f && !travels) || now > giveUpAt)
            {
                phase = Phase.Looking;
                until = now + Random.Range(2.5f, 7);
                nextStep = now;
                walker.Stop();
                return;
            }
            Go(to, travels ? Mathf.Clamp(king.Velocity.magnitude + away * 0.5f, 1.5f, Pace.Run) : Mathf.Min(pace, 1.3f + away * 0.5f), 0.6f);
            Say(brisk ? "Spreading out" : "Looking around");
        }

        /// The direction that suits him best: near to where he is, where nobody else watches, and rather at the flanks of the enemy than in the midst of the fight.
        int ChooseSector(King king)
        {
            float mine = Bearing(Position - king.Position), danger = Bearing(DangerPlace - king.Position), least = float.MaxValue;
            int best = 0;
            for (int s = 0; s < Sectors; s++)
            {
                float at = s * 360f / Sectors, off = Mathf.Abs(Mathf.DeltaAngle(at, danger)), worth = Mathf.Abs(Mathf.DeltaAngle(at, mine)) / 30 * 0.7f + Random.Range(0f, 1.6f);
                foreach (var g in All)
                {
                    if (g == this) continue;
                    if (g.sector >= 0 && g.errand == Errand.None) { int apart = Mathf.Abs(g.sector - s); apart = Mathf.Min(apart, Sectors - apart); worth += apart == 0 ? 3.2f : apart == 1 ? 1.1f : 0; }
                    else if (g.opponent != null && Mathf.Abs(Mathf.DeltaAngle(at, Bearing(g.Position - king.Position))) < 20) worth += 1;
                }
                if (Alarmed) worth += off < 25 ? 1 : off < 100 ? -0.8f : 0;
                if (worth < least) { least = worth; best = s; }
            }
            return best;
        }

        // ---- In pairs into the undergrowth

        bool StartSearch(King king)
        {
            if (rides || Marksman || Serves || Stands || duty == Duty.Shield || duty == Duty.Banner || king.Velocity.sqrMagnitude > 0.6f) return false;
            float now = Time.time;
            nextSearch = now + 3;
            Guard mate = null;
            float closest = 256;
            foreach (var g in All)
            {
                float d = (g.Position - Position).sqrMagnitude;
                if (g == this || g.rides || g.Marksman || g.Serves || g.Stands || g.duty == Duty.Shield || g.duty == Duty.Banner || g.errand != Errand.None || g.opponent != null || g.patient != null || g.Order != Order.ProtectKing || d > closest) continue;
                closest = d;
                mate = g;
            }
            if (mate == null) return false;
            Vector3 way = Quaternion.Euler(0, Random.Range(-35f, 35f), 0) * Walker.Flat(Position - king.Position).normalized, there = WalkOut(Position, way, Random.Range(5f, 9f));
            float gone = Walker.Flat(there - king.Position).magnitude;
            if (gone < 9 || gone > 23 || Threat.Nearest(there, 8, true) != null || !NavMesh.FindClosestEdge(there, out var edge, NavMesh.AllAreas) || edge.distance > 7) return false;
            errandWay = -Walker.Flat(edge.normal).normalized; // into the bush
            if (errandWay.sqrMagnitude < 0.5f) return false;
            nextSearch = now + Random.Range(6f, 15f);
            errandAt = edge.position - errandWay * 0.5f;
            Begin(Errand.Search, 0, 18, mate);
            mate.errandAt = errandAt - errandWay * 1.9f + new Vector3(errandWay.z, 0, -errandWay.x) * (Random.value < 0.5f ? 1.3f : -1.3f);
            mate.errandWay = errandWay;
            mate.Begin(Errand.Mate, Random.Range(0.3f, 1), 19, this);
            if (figure != null) figure.Play(Random.value < 0.6f ? Gesture.Beckon : Gesture.Point);
            mate.Watch(transform, 1);
            return true;
        }

        void Begin(Errand what, float after, float lasts, Guard with = null)
        {
            EndErrand();
            if (pastime != Pastime.None) EndPastime();
            errand = what;
            partner = with;
            errandStep = 0;
            errandFrom = Time.time + after;
            errandUntil = errandFrom + lasts;
        }

        bool Search(King king)
        {
            float now = Time.time, away = Walker.Flat(errandAt - Position).magnitude;
            if (now > errandUntil || Walker.Flat(king.Position - Position).sqrMagnitude > 26 * 26) { EndErrand(); return false; }
            Say("Searching");
            switch (errandStep)
            {
                case 0:
                    crouched = away < 4.5f;
                    Go(errandAt, away < 4.5f ? 1.3f : brisk ? Pace.Hurry : Pace.Walk * 1.2f, 0.4f);
                    if (away > 0.9f && !There) return true;
                    errandStep = 1;
                    until = now + Random.Range(1.8f, 4);
                    walker.Stop();
                    TurnTo(errandWay, 4);
                    LookTo(Position + errandWay * 2 + Vector3.up * 0.5f, 3);
                    if (figure != null) figure.Play(Random.value < 0.5f ? Gesture.Kneel : Gesture.LookAround);
                    Sounds.Play(Noise.Rustle, Position + errandWay, 0.5f);
                    return true;
                case 1:
                    if (now < until) return true;
                    foreach (var t in Threat.All) if (t.Alive && t.Hidden && t.ScaresKing && (t.Position - Position).sqrMagnitude < 64 && !known.Contains(t)) { Report(t, king); return true; }
                    errandStep = 2;
                    until = now + Random.Range(0.8f, 2.4f);
                    Vector3 aside = Quaternion.Euler(0, Random.Range(50f, 110f) * (Random.value < 0.5f ? -1 : 1), 0) * errandWay;
                    TurnTo(aside, 2.4f);
                    LookTo(Dark(aside, 8), 2);
                    return true;
                default:
                    if (now < until) return true;
                    crouched = false;
                    if (partner != null) { Watch(partner.transform, 1.2f); if (figure != null && Random.value < 0.6f) figure.Play(Random.value < 0.5f ? Gesture.Beckon : Gesture.Salute); }
                    EndErrand();
                    sector = -1;
                    return false;
            }
        }

        /// Covers the back of the one who searches.
        bool Accompany(King king)
        {
            float now = Time.time, away = Walker.Flat(errandAt - Position).magnitude;
            if (partner == null || partner.errand != Errand.Search || now > errandUntil) { EndErrand(); sector = -1; return false; }
            Say("Covering his back");
            if (away > 1 && !(There && away < 2.5f)) { Go(errandAt, brisk ? Pace.Hurry : Pace.Walk * 1.15f, 0.4f); return true; }
            walker.Stop();
            if (now < nextStep) return true;
            nextStep = now + Random.Range(0.8f, 1.8f);
            Vector3 there = Quaternion.Euler(0, Random.Range(40f, 150f) * (Random.value < 0.5f ? -1 : 1), 0) * errandWay;
            TurnTo(there, 2);
            LookTo(Dark(there, 9), 1.5f);
            return true;
        }

        /// After the fight: is it really dead?
        bool Check(King king)
        {
            float now = Time.time, away = Walker.Flat(errandAt - Position).magnitude;
            if (now > errandUntil || Alarmed || Walker.Flat(king.Position - Position).sqrMagnitude > 400) { EndErrand(); return false; }
            Say("Making sure");
            if (errandStep == 0)
            {
                Go(errandAt, Pace.Walk, 0.7f);
                if (away > 1.1f && !There) return true;
                errandStep = 1;
                until = now + Random.Range(2f, 4.5f);
                walker.Stop();
                TurnTo(errandAt - Position, 3);
                LookTo(errandAt + Vector3.up * 0.2f, 2.5f);
                if (figure != null) figure.Play(Random.value < 0.6f ? Gesture.Kneel : Gesture.LookAround);
            }
            if (now < until) return true;
            EndErrand();
            return false;
        }

        /// The danger is over: some look around for a while, one makes sure, and only little by little the march forms again.
        void Relax(King king)
        {
            float now = Time.time;
            bool near = duty == Duty.Shield || duty == Duty.Banner;
            afterUntil = now + (near ? Random.Range(0.5f, 2) : Random.Range(2f, 13f));
            sector = -1;
            if (near || rides || Marksman || Stands || errand != Errand.None || king == null || Walker.Flat(DangerPlace - king.Position).sqrMagnitude > 250) return;
            foreach (var g in All) if (g.errand == Errand.Check) return;
            if (Random.value > 0.35f) return;
            errandAt = DangerPlace;
            Begin(Errand.Check, Random.Range(0.4f, 1.8f), 14);
        }

        // ---- Finding those who lie in wait

        /// Every second: does he notice something that still hides? He tells the others, but it does not know yet that it was seen.
        void Spy(King king)
        {
            float now = Time.time;
            if (now < nextSpy) return;
            nextSpy = now + Random.Range(0.8f, 1.3f);
            if (king == null || opponent != null || (duty != Duty.Scout && duty != Duty.Outer && duty != Duty.Hound && errand != Errand.With)) return;
            float reach = Nose * (crouched ? 1.2f : 1);
            for (int i = known.Count - 1; i >= 0; i--) if (known[i] == null || !known[i].Alive || !known[i].Hidden) known.RemoveAt(i);
            foreach (var t in Threat.All)
            {
                if (!t.Alive || !t.Hidden || !t.ScaresKing || known.Contains(t)) continue;
                Vector3 off = Walker.Flat(t.Position - Position);
                if (off.sqrMagnitude > reach * reach || Random.value > (duty == Duty.Hound ? 0.35f : Vector3.Dot(off.normalized, transform.forward) > 0.2f ? 0.3f : 0.08f)) continue;
                if (t.TryGetComponent<Creature>(out var one) && one.Home != null && one.Home.Found) { known.Add(t); continue; } // everybody has heard of it
                if (one != null && one.Home != null && !one.Home.Roused && Random.value > (duty == Duty.Hound ? 0.5f : 0.2f)) continue; // seldom: lairs are for the commander to find
                Report(t, king);
                return;
            }
        }

        static readonly string[] Finds = { "Something moves", "I see something", "Something crouches there", "Eyes in the dark", "That is no shadow" };

        void Report(Threat t, King king)
        {
            float now = Time.time;
            foreach (var other in Threat.All) if (other.Hidden && (other.Position - t.Position).sqrMagnitude < 100 && !known.Contains(other)) known.Add(other); // one report for all of them
            if (t.TryGetComponent<Creature>(out var dweller) && dweller.Home != null) Ambushes.Report(dweller.Home);
            spied = t;
            shown = false;
            Suspect(t.Position);
            if (hound != null) hound.Smell(t);
            spyUntil = now + Random.Range(3.5f, 7);
            Vector3 off = Walker.Flat(t.Position - king.Position), way = king.Heading;
            float along = Vector3.Dot(off.normalized, way), aside = Vector3.Dot(off, new Vector3(way.z, 0, -way.x));
            string where = along > 0.8f ? "ahead of us" : along < -0.8f ? "behind us" : aside > 0 ? "on the right" : "on the left";
            Speech.Say(this, Of(hound != null ? scents : Finds) + " " + where + "!", 0.85f);
            Spied?.Invoke(this, t);
            int told = 0;
            foreach (var g in All) if (g != this && told < 4 && g.opponent == null && (g.Position - Position).sqrMagnitude < 196 && Random.value < 0.6f) { told++; g.Peek(t.Position - g.Position, Random.Range(0.4f, 1.8f), 2.5f); }
        }

        /// He keeps low, points there, and does not take his eyes off it.
        bool Spying()
        {
            if (spied == null) return false;
            if (Time.time > spyUntil || !spied.Alive || !spied.Hidden || opponent != null) { spied = null; crouched = false; errandUntil = 0; return false; }
            if (!shown) { shown = crouched = true; if (figure != null && !rides) figure.Play(Gesture.Point); }
            walker.Stop();
            walker.Face(spied.Position - Position);
            LookTo(spied.Position + Vector3.up * 0.6f, 0.5f);
            Say("Sees something");
            return true;
        }

        // ---- How many for one enemy

        /// The rest keeps its eyes open. What the commander has taken on is left to him, unless he is in trouble.
        static int Enough(Threat t)
        {
            int many = t.Full < 150 ? 2 : t.Full < 900 ? 4 : 5;
            if (t == playersFoe && !inTrouble) many = Time.time > foeSince + 9 || t.Full > 200 ? 2 : 1;
            else if (t == playersFoe) many++;
            else if (Pressing(t)) many++;
            else if (t == playersMark && !inTrouble) many = Mathf.Max(1, many - 1);
            if (Baneful(t)) many++;
            return many;
        }

        /// Of those who could fight man to man, some always keep watch.
        static bool Plenty()
        {
            int fighting = 0, enemies = 0;
            foreach (var g in All) if (g.opponent != null && g.duty != Duty.Shield) fighting++;
            foreach (var t in Threat.All) if (t.ScaresKing && !t.Hidden) enemies++;
            return fighting >= (All.Count - 2) * Mathf.Min(0.9f, 0.5f + enemies * 0.08f);
        }

        /// He is one too many on the commander's opponent: keeps a few steps off, ready to help.
        bool StandsBy()
        {
            if (opponent != playersFoe || inTrouble || darts || Baneful(opponent)) return false;
            int first = 0;
            foreach (var g in All) if (g != this && g.opponent == opponent && g.number < number) first++;
            return first >= Enough(opponent);
        }
    }
}
