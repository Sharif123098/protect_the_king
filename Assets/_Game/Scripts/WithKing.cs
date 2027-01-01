using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The commander at the king's side: whatever the king does at a place or at home, he can join him in it. Also the ring dance, and the small things for which there is time when the carriage stands on the road.
    public sealed partial class CastleLife
    {
        bool joined; // the present job is one with the king
        readonly HashSet<int> shared = new HashSet<int>(); // so that the same thing does not count twice in one night

        /// What there is to do here, while they linger.
        internal static PlaceSpots Here => Instance != null && Instance.away ? Instance.here : null;

        static string Asks(Activity deed)
        {
            switch (deed)
            {
                case Activity.Pray: return "kneel beside the king";
                case Activity.Hammer: return "strike with the king";
                case Activity.Inspect: return "look it over with the king";
                case Activity.Fish: return "fish with the king";
                case Activity.Sea: return "look out with the king";
                case Activity.Ring: return "dance with the king";
                case Activity.Eat: return "eat with the king";
                case Activity.Warm: return "sit by the fire with the king";
                case Activity.Banner: return "raise the banner with the king";
                case Activity.Horses: return "feed the horses with the king";
                default: return null;
            }
        }

        /// He stands beside the king and looks at what the king works on, not into his face: then he may join in.
        void WithKing(float now)
        {
            var king = King.Instance;
            var deed = king.Busy;
            if (chore != null || deed == Activity.None || Raided || Guard.Alarmed || Campaign.Asking) return;
            string words = Asks(deed);
            if (words == null) return;
            Vector3 to = Walker.Flat(king.WorksOn - player.position), his = Walker.Flat(king.Position - player.position);
            float reach = deed == Activity.Ring ? 25 : 7;
            if (his.sqrMagnitude > reach || to.sqrMagnitude > 0.01f && Vector3.Dot(to.normalized, Walker.Flat(player.forward).normalized) < 0.75f) return;
            if (his.sqrMagnitude > 0.01f && Vector3.Dot(his.normalized, Walker.Flat(player.forward).normalized) > 0.92f) return; // he speaks to him
            if (!Prompts.Offer(Tell(words), -1, 6) || !(Controls.Down(Act.Use) || works)) return;
            joined = true;
            mine = null;
            held = aimAt = 0;
            gauge = misses = 0;
            skill = 0.8f;
            strikeAt = now + 0.5f;
            choreUntil = now + 100;
            chore = Together(deed);
        }

        void KingSays(string words) => Speech.Say("King", King.Instance.Position + Vector3.up * 1.7f, words, 0.8f);

        IEnumerator<bool> Together(Activity deed)
        {
            var king = King.Instance;
            king.Stay(30);
            Vector3 place = king.AsidePlace, look = king.WorksOn;
            if (Sword.Instance != null) Sword.Instance.Drawn = false; // nobody prays with a blade in his hand
            switch (deed)
            {
                case Activity.Pray:
                case Activity.Sea:
                case Activity.Warm:
                case Activity.Eat:
                {
                    // Nothing to do but to be there. Whoever walks away or looks about begins again.
                    float quiet = 0, lasts = deed == Activity.Eat ? 4.5f : 6.5f;
                    string words = deed == Activity.Pray ? "Be silent" : deed == Activity.Eat ? "Eat, and listen" : deed == Activity.Warm ? "Warm your hands" : "Stand still and look over the water";
                    if (deed == Activity.Eat) Burden.Take(Cargo.Bread);
                    Vector3 was = player.position;
                    float bite = 0, enough = Time.time + 16; // a guard who bumps into him does not keep him here for ever
                    while (quiet < lasts && Time.time < enough)
                    {
                        king.Stay(8);
                        There(place, words, 3.2f);
                        if ((player.position - king.Position).sqrMagnitude > 25) { yield return true; yield break; }
                        bool still = (player.position - was).magnitude < 0.8f * Time.deltaTime + 0.002f;
                        was = player.position;
                        quiet = Mathf.Max(0, quiet + (still || works ? Time.deltaTime : -Time.deltaTime * 0.6f));
                        Prompts.Offer(words, quiet / lasts, Rank);
                        if (Burden.Now != null) { Burden.Now.Lift = Mathf.Clamp01(Mathf.Sin(quiet * 2.4f)); if (Time.time > bite) { bite = Time.time + 2.6f; Sounds.Play(Noise.Crunch, 0.25f); } }
                        yield return false;
                    }
                    if (deed == Activity.Pray) { Heal(0.2f); Sounds.Play(Noise.Chime, 0.5f); KingSays(Any("Thank you. It is lighter when two carry it.", "Amen. Did you ask for something? Do not tell me.")); CommandScreen.Say("Your men have knelt too. They are calmer now, and their wounds hurt less."); }
                    else if (deed == Activity.Eat) { if (Commander.Instance.TryGetComponent<Life>(out var life)) life.Heal(life.Full); KingSays(Any("The crust is the best of it. Take mine, my teeth are not what they were.", "Now I am a rich man.")); }
                    else if (deed == Activity.Warm) { Heal(0.12f); KingSays(Any("When this is over, Captain, I will learn to do nothing.", "You know, they do not fear the dark here. They fear the winter.")); }
                    else { Heal(0.08f); KingSays(Any("My wife has never seen this. Remind me of it, when we are home.", "It is so wide that I become quite small. That is good for kings.")); }
                    break;
                }
                case Activity.Hammer:
                {
                    var blows = Blows(null, new PlaceSpots.Spot { at = place, look = look }, Cargo.Hammer, 6, 0.95f, "Strike by turns with the king, {0} more", "strike", Noise.SteelHit, new[] { "Hm!" }, "");
                    while (blows.MoveNext() && !blows.Current) { king.Stay(6); yield return false; }
                    KingSays(skill > 0.8f ? Any("Hear that? One beat, two hammers! I should have been a smith.", "Not one beside it! With such a captain I could move into the smithy.") : Any("I have struck the anvil, and you have struck the king. Nearly.", "It has become a nail. A royal nail."));
                    break;
                }
                case Activity.Inspect:
                {
                    // One stone sounds hollow. Behind it there is something, or a hole that has to be closed.
                    int hollow = Random.Range(2, 5);
                    for (int i = 0; i <= hollow; i++)
                    {
                        aimAt = 0;
                        while (!There(place, "Knock on the stones", 3) || !Prompts.Offer(Tell("knock"), -1, Rank) || !(Controls.Down(Act.Use) || works && Time.time > strikeAt)) { king.Stay(6); yield return false; }
                        strikeAt = Time.time + 0.6f;
                        Sounds.Play(i == hollow ? Noise.Drum : Noise.WoodHit, look, i == hollow ? 0.8f : 0.5f);
                        if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(0.4f, 0, 0));
                        if (i < hollow) king.Figure.Play(Gesture.Nod);
                        foreach (bool one in Pause(0.5f)) yield return one;
                    }
                    KingSays("There! Did you hear that?");
                    held = 0;
                    while (!There(place, "Take the loose stone out", 3) || !HoldFast("pull the stone out", 1.6f)) { king.Stay(6); yield return false; }
                    Sounds.Play(Noise.Scrape, look, 0.9f);
                    if (Random.value < 0.6f) { Sounds.Play(Noise.ChestOpen, look, 0.6f); Arsenal.Instance?.Give(6, 2); CommandScreen.Say("Behind it somebody has hidden arrows and powder."); KingSays(Any("My grandfather hid things everywhere. Mostly from my grandmother.", "Take it, Captain. It has waited long enough.")); }
                    else KingSays(Any("Empty. Have it filled with mortar, or something will move in.", "Nothing. But tonight nobody will come through here."));
                    break;
                }
                case Activity.Fish:
                {
                    Vector3 way = Walker.Flat(look - place).normalized;
                    var fish = Fishing(null, new PlaceSpots.Spot { at = place, look = look + new Vector3(way.z, 0, -way.x) * Mathf.Sign(Vector3.Dot(place - king.Position, new Vector3(way.z, 0, -way.x))) * 1.6f });
                    while (fish.MoveNext() && !fish.Current) { king.Stay(6); yield return false; }
                    break;
                }
                case Activity.Banner:
                {
                    Burden.Take(Cargo.Rope);
                    var banner = king.Moves;
                    int left = 5;
                    float up = 0;
                    Vector3 low = banner != null ? banner.localPosition : Vector3.zero;
                    bool raised = shared.Contains((int)Activity.Banner);
                    while (left > 0 || up < 0.99f)
                    {
                        king.Stay(6);
                        up = Mathf.MoveTowards(up, 1 - left / 5f, Time.deltaTime * 0.35f);
                        if (banner != null && !raised) banner.localPosition = low + Vector3.up * 3.3f * up;
                        if (left <= 0 || !There(place, "Raise the banner, {0} more", 2.6f, left)) { yield return false; continue; }
                        int pull = Gauge("pull together with the king", 1.3f);
                        if (pull != 0) king.Figure.Play(Gesture.Take);
                        if (pull != 0) foreach (bool one in Pause(0.12f)) yield return one;
                        if (pull > 0) { left--; aimAt = 0; Sounds.Play(Noise.Rustle, look + Vector3.up * 3, 0.9f); }
                        else if (pull < 0) Sounds.Play(Noise.Scrape, look, 0.5f);
                        yield return false;
                    }
                    skill = Mathf.Clamp01(1 - misses * 0.17f);
                    foreach (var guard in Guard.All) if (Random.value < 0.6f && guard.TryGetComponent<Figure>(out var man)) man.Play(Gesture.Cheer);
                    KingSays(Any("There it is. Whoever comes now knows whose hill this is.", "My father would have saluted. So do I."));
                    king.Figure.Play(Gesture.Salute);
                    Heal(0.12f);
                    break;
                }
                case Activity.Ring:
                {
                    var dance = Steps(null, new PlaceSpots.Spot { at = look + Walker.Flat(player.position - look).normalized * 3, look = look });
                    while (dance.MoveNext() && !dance.Current) { king.Stay(6); yield return false; }
                    break;
                }
                default: // Horses
                    while (!There(place, "Feed the horse with the king", 3) || !HoldFast("hold the apple out", 2.2f)) { king.Stay(6); yield return false; }
                    Sounds.Play(Noise.Crunch, look, 0.7f);
                    Sounds.Play(Noise.Breath, look, 0.6f);
                    KingSays(Any("He takes it so carefully. If only my council were like that.", "Good boy. You too, Captain."));
                    break;
            }
            foreach (bool one in Pause(1.2f)) yield return one;
            yield return true;
        }

        bool HoldFast(string words, float seconds)
        {
            bool on = Prompts.Offer(Tell(words, true), Mathf.Clamp01(held / seconds), Rank) && (works || Controls.Held(Act.Use));
            held = Mathf.Max(0, held + (on ? Time.deltaTime : -Time.deltaTime * 0.5f));
            if (held < seconds) return false;
            held = 0;
            return true;
        }

        // ---- The ring around the fire

        sealed class Dancer { public Townsman who; public King king; public float angle; }
        readonly List<Dancer> ring = new List<Dancer>();
        Vector3 fire;
        float ringAt, turnRing, drumAt, ringUntil;
        int around = 1;

        /// Those who stand near a fire take each other's hands and go round it. With the king, or without him.
        void BeginRing(Vector3 where, King king)
        {
            ringUntil = Time.time + 60;
            if (ring.Count > 0) return;
            fire = where;
            foreach (var one in Townsman.All)
                if (ring.Count < 5 && one.isActiveAndEnabled && !one.InCastle && !one.Acting && !one.Child && (mine == null || one != mine.who) && one.Does != Trade.Stall && one.Does != Trade.Mother && one.Does != Trade.Healer && one.Does != Trade.Elder && (one.Position - where).sqrMagnitude < 18 * 18 && !offers.Exists(o => o.who == one))
                    ring.Add(new Dancer { who = one });
            if (king != null) ring.Add(new Dancer { king = king });
            for (int i = 0; i < ring.Count; i++) { ring[i].angle = i * 360f / ring.Count; if (ring[i].who != null) ring[i].who.Acting = true; }
            ringAt = 0;
            turnRing = Time.time + 9;
        }

        void Dancing(float now)
        {
            var king = King.Instance;
            if (king.Busy == Activity.Ring && !Guard.Alarmed) BeginRing(king.WorksOn, king);
            if (ring.Count == 0) return;
            if (Guard.Alarmed || now > ringUntil || king.Busy != Activity.Ring && !(mine != null && mine.job == Job.Dance)) { EndRing(); return; }
            if (now > drumAt) { drumAt = now + 0.85f; Sounds.Play(Noise.Drum, fire, 0.5f); }
            if (now < ringAt) return;
            ringAt = now + 0.2f;
            if (now > turnRing) { turnRing = now + Random.Range(7f, 11f); around = -around; foreach (var one in ring) (one.who != null ? one.who.Figure : one.king.Figure).Play(Random.value < 0.6f ? Gesture.Clap : Gesture.Cheer); ringAt = now + 1.4f; }
            foreach (var one in ring)
            {
                one.angle += around * 0.2f * 27; // degrees; at three metres that is a brisk walk
                Vector3 goes = fire + Quaternion.Euler(0, one.angle + around * 26, 0) * Vector3.forward * 3.1f;
                if (!Creature.OnGround(goes, 1.2f, out var step)) continue;
                if (one.who != null) one.who.GoTo(step, 1.75f); else one.king.GoTo(step, 1.75f);
            }
        }

        void EndRing()
        {
            foreach (var one in ring) if (one.who != null) one.who.Acting = false;
            ring.Clear();
        }

        // ---- While the carriage stands on the road

        float stoodSince, breadAt;
        Vector3 fedAt = Vector3.one * 9999, halted;
        readonly HashSet<Guard> given = new HashSet<Guard>();
        readonly bool[] fed = new bool[2];

        /// An apple for the horses and a piece of bread for whoever is tired: only when the carriage stands and nothing is near.
        void Rests(float now)
        {
            var cart = Cart.Instance;
            var king = King.Instance;
            if (cart == null || !king.Rides || cart.Seated || Story.Plays || Guard.Alarmed || Ambushes.Instance != null && Ambushes.Instance.Fighting || Choice.Open) { stoodSince = now; return; }
            if ((cart.transform.position - halted).sqrMagnitude > 0.01f) { halted = cart.transform.position; stoodSince = now; return; }
            if (now < stoodSince + 2.5f) return;
            if ((halted - fedAt).sqrMagnitude > 3600) { fedAt = halted; given.Clear(); fed[0] = fed[1] = false; } // the next rest
            for (int i = 0; i < 2 && !cart.Steams; i++)
            {
                if (fed[i]) continue;
                var horse = cart.HorseOf(i);
                Vector3 head = horse.transform.position + horse.transform.forward * 1.5f, to = Walker.Flat(head - player.position);
                if (to.sqrMagnitude > 2.6f || Vector3.Dot(to.normalized, player.forward) < 0.3f || !Hold("give the horse an apple", 1.4f)) continue;
                fed[i] = true;
                Sounds.Play(Noise.Crunch, head + Vector3.up * 1.4f, 0.8f);
                Sounds.Play(Noise.Breath, head + Vector3.up * 1.4f, 0.6f);
                Score.Win(4, "The horses have eaten");
                return;
            }
            if (given.Count >= 3 || now < breadAt) return;
            foreach (var guard in Guard.All)
            {
                if (!guard.Life.Standing || guard.Life.Share > 0.85f || given.Contains(guard)) continue;
                Vector3 to = Walker.Flat(guard.Position - player.position);
                if (to.sqrMagnitude > 4.4f || Vector3.Dot(to.normalized, player.forward) < 0.6f) continue;
                if (!Hold("share your bread", 1.2f)) return;
                given.Add(guard);
                breadAt = now + 3;
                guard.Life.Heal(guard.Life.Full * 0.35f);
                if (guard.TryGetComponent<Figure>(out var man)) man.Play(Gesture.Nod);
                Speech.Say(guard, Any("From your own? Thank you, Captain.", "I have not eaten since the gate. Thank you.", "Bread! Now I can carry on again."), 0.7f);
                Renown.Earn(2, "Shared bread");
                return;
            }
        }
    }
}
