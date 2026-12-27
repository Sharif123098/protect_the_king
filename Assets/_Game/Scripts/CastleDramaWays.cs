using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    public sealed partial class Ambushes
    {
        /// One that gets in by a way of its own: out of the earth, out of the water, over the wall. Null when there are enough of them already.
        internal Creature Intruder(Kind kind, Vector3 place, Vector3 towards, Band band, Hiding how)
        {
            var creature = Take(kind);
            if (creature == null) return null;
            foreach (var other in lairs) other.dwellers.Remove(creature);
            creature.Lurk(place, towards - place, band, how);
            creature.Raid();
            creature.SetOut();
            return creature;
        }
    }

    public sealed partial class Creature
    {
        /// It has crept about long enough: now it goes for the king, wherever he is.
        internal void Press(King king)
        {
            if (!Raids || king == null || !king.TryGetComponent<Life>(out var life) || !life.Standing) return;
            quarry = life;
            aim = Quarry.King;
            if (State == CreatureState.Attacking) return;
            prey = life;
            Rise();
        }
    }

    /// How they come: first there are only signs, then they are outside before the gate, and whoever is not killed there finds another way in. And tricks, a leader, and a king who does not always run.
    public sealed partial class CastleLife
    {
        enum Way { Gate, Wall, Earth, Drain }
        enum Trick { None, Dark, Feint, Return, Leader }

        sealed class Mole { public Vector3 at; public GameObject mound; public float pressed; }

        bool warned;
        static void Good_(int points, string why) { Score.Win(points, why); Renown.Earn(4, why); }

        /// The signs are there, but they are not.
        public static bool Coming => Instance != null && Instance.comesAt > 0;

        readonly List<Mole> moles = new List<Mole>();
        RaidSort omen;
        RaidSort? fated;
        float comesAt, signAt, sneakAt, digUntil, kingAt, guestAt, returnAt;
        int signs, stamped;
        Way wayIn;
        Trick trick;
        Creature leader;
        bool bold, sly, heard; // the king draws his sword; they still have to find a way in; the men stood ready
        Vector3 unmasked;

        readonly HashSet<Creature> pressing = new HashSet<Creature>();
        float pressAt;
        /// This one is done with creeping about in the fog.
        internal static bool Presses(Creature one) => Instance != null && Instance.pressing.Contains(one);

        /// Whoever is inside and not stopped goes for the king after a while, and does not forget it again.
        void Press(float now)
        {
            if (now < pressAt || now < raidBegan + 30) return;
            pressAt = now + 3;
            foreach (var one in raiders)
            {
                if (!one.Raids || CastleGate.Shut && Vector3.Dot(one.Position - CastleGate.Place, CastleGate.Inward) < 4) continue;
                pressing.Add(one);
                one.Press(King.Instance);
            }
        }

        // ---- Signs

        /// They are on their way: dogs, a call in the wood, something at the edge of the light. Whoever looks out now knows it before they are here.
        void Portend(RaidSort which)
        {
            float now = Time.time, long_ = Random.Range(24f, 38f);
            heard = Chronicle.Has("wary");
            bool spied = Chronicle.Has("spied");
            if (heard) long_ += 14;
            if (spied) long_ -= 10;
            omen = which;
            comesAt = now + long_;
            signAt = now + Random.Range(1f, 3f);
            signs = 0;
            warned = false;
            DropChore();
            var spots = CastleSpots.Instance;
            int out_ = spots != null ? spots.Some(Nook.Outside, CastleGate.Place, 0, 90) : -1;
            Draws(out_ >= 0 ? spots[out_].at : CastleGate.Place - CastleGate.Inward * 30, 5, long_);
        }

        void Portending(float now)
        {
            if (Campaign.Phase != Phase.Castle || Journey.Over || Story.Plays) { comesAt = 0; raidAt = now + 60; return; }
            if (now > signAt)
            {
                signAt = now + Random.Range(5f, 9f);
                Vector3 outside = CastleGate.Place - CastleGate.Inward * Random.Range(18f, 34f) + Town.Some(9);
                switch (signs++)
                {
                    case 0: Sounds.Play(Noise.Bark, CastleGate.Place + CastleGate.Inward * 22 + Vector3.up, 2.4f); Sounds.Play(Noise.FarCall, outside + Vector3.up * 2, 2.2f); break;
                    case 1:
                        Sounds.Play(Noise.Bark, player.position + Town.Some(14), 1.6f);
                        CommandScreen.Say(heard ? "Your men stand ready. Something is moving out there." : "The dogs bark at the gate.");
                        AdventureScreen.Aim("Something is outside: look from the tower, or stand by the gate");
                        Speech.Say("Tower guard", player.position, Line("Movement at the edge of the wood!", "Something is out there, Captain! It stands, and it looks at us!", "Quiet, all of you! Did you hear that? At the gate!"), 0.9f);
                        break;
                    default: Sounds.Play(signs % 2 == 0 ? Noise.TwigSnap : omen == RaidSort.Dead ? Noise.ZombieCall : omen == RaidSort.Wraith ? Noise.Whisper : Noise.CrawlerCall, outside + Vector3.up, 2); if (signs % 2 == 1) Sounds.Play(Noise.Bark, CastleGate.Place + CastleGate.Inward * 20, 2); break;
                }
            }
            // The horn was blown in time: they hear it too, and take longer.
            if (Gatehouse.Warned && !warned) { warned = true; heard = true; comesAt += Random.Range(12f, 18f); Good_(12, "Warned in time"); AdventureScreen.Aim("The men are at the gate. Now they may come"); }
            if (now < comesAt) return;
            comesAt = 0;
            StartRaid(omen);
        }

        static string Line(params string[] words) => CastleLines.Any(words);

        /// For a prophecy: what will come next, or something that will not.
        internal string Foretold(bool true_, out RaidSort which)
        {
            which = Pick();
            if (true_) fated = which;
            return which == RaidSort.Pack ? "I see many, and they run on their hands. The wood does not hold them any longer."
                : which == RaidSort.Dead ? "Those come who have been under the earth. They are not in a hurry."
                : which == RaidSort.Climber ? "One will come who needs no door. Look up, soldier, look up!"
                : which == RaidSort.Wraith ? "When the lamps go out one after the other, do not call for your mother."
                : which == RaidSort.Diggers ? "The ground under your feet has teeth. Listen to the ground!"
                : which == RaidSort.Drain ? "Do not drink from the well tonight. Somebody else is drinking there already."
                : which == RaidSort.Siege ? "The wood itself gets up. One wave, and one more, and one more."
                : which == RaidSort.Guest ? "It is not the wall that fails you. It is a hand, from the inside."
                : "They knock in front, and they come from behind.";
        }

        // ---- The way in

        /// Set after the kinds are known. The first of them always test the gate.
        void Plot(RaidSort which)
        {
            int done = Campaign.Done;
            leader = null;
            trick = Trick.None;
            bold = Random.value < 0.55f;
            sneakAt = digUntil = returnAt = 0;
            stamped = 0;
            wayIn = which == RaidSort.Diggers ? Way.Earth : which == RaidSort.Drain ? Way.Drain : which == RaidSort.Climber || which == RaidSort.Wraith || which == RaidSort.Both ? Way.Wall : Way.Gate;
            sly = which == RaidSort.Diggers || which == RaidSort.Drain || which == RaidSort.Climber || which == RaidSort.Wraith;
            if (sly) sneakAt = Time.time + Random.Range(18f, 28f);
            if (done > 0 && Random.value < 0.35f + Hard * 0.4f)
            {
                var may = which == RaidSort.Pack ? new[] { Trick.Dark, Trick.Return, Trick.Leader, Trick.Feint } : which == RaidSort.Dead ? new[] { Trick.Feint, Trick.Leader, Trick.Dark } : which == RaidSort.Siege ? new[] { Trick.Leader, Trick.Dark } : new[] { Trick.Dark };
                trick = may[Random.Range(0, may.Length)];
            }
            if (trick == Trick.Feint && !sly) { sly = true; wayIn = (Way)Random.Range(1, 4); sneakAt = Time.time + Random.Range(14f, 24f); }
        }

        /// The lead one is there, the lamps go out, or they turn back and are not gone.
        void Tricks(float now)
        {
            if (trick == Trick.Dark && now > raidBegan + 9) { trick = Trick.None; NightLights.Snuff(CastleGate.Place + CastleGate.Inward * 8, 26, 70); Sounds.Play(Noise.LightsDie, CastleGate.Place + Vector3.up * 2, 1.6f); Speech.Say("Gate guard", CastleGate.Place + CastleGate.Inward * 4, "The lamps! They have put out the lamps!", 1); }
            if (trick == Trick.Leader && leader == null && now > raidBegan + 5)
            {
                int before = raiders.Count;
                Send(Kind.Stalker, 1, false);
                if (raiders.Count == before) { trick = Trick.None; return; }
                leader = raiders[raiders.Count - 1];
                Sounds.Play(Noise.StalkerCall, leader.Position + Vector3.up * 2, 2.4f);
                CommandScreen.Say("One of them leads the others. Without him they lose heart.");
            }
            if (trick == Trick.Leader && leader != null && !leader.Raids && !leader.Stirs)
            {
                trick = Trick.None;
                waves = 0;
                foreach (var one in raiders) if (one.Lives && Random.value < 0.8f) one.Flee();
                Score.Win(10, "Their leader is dead");
            }
            if (trick == Trick.Return && returnAt == 0 && now > raidBegan + 16) { returnAt = now + Random.Range(16f, 24f); waves++; nextWave = returnAt; foreach (var one in raiders) if (one.Lives) one.Flee(); Speech.Say("Gate guard", CastleGate.Place + CastleGate.Inward * 4, Line("They run! They run already? That was easy.", "They are gone. Why are they gone?"), 0.9f); }
        }

        /// Whoever is still alive out there gives up the gate, and is somewhere else a little later.
        void Sneak(float now)
        {
            if (!sly || sneakAt == 0) return;
            var spots = CastleSpots.Instance;
            if (digUntil == 0)
            {
                if (now < sneakAt) return;
                int left = 0;
                foreach (var one in raiders) if (one.Raids && Vector3.Dot(one.Position - CastleGate.Place, CastleGate.Inward) < 4) left++;
                if (left == 0) { sly = false; return; } // killed out there
                hidden.Clear();
                foreach (var one in raiders)
                {
                    if (!one.Raids || Vector3.Dot(one.Position - CastleGate.Place, CastleGate.Inward) >= 4) continue;
                    if (trick == Trick.Feint && hidden.Count >= (left + 1) / 2) break; // the others go on beating
                    hidden.Add(one.Kind);
                    if (Ambushes.InView(one.Position, 1)) one.Flee(); else one.Sleep();
                }
                sneakAt = now;
                digUntil = now + (wayIn == Way.Wall ? Random.Range(7f, 11f) : Random.Range(13f, 18f));
                Vector3 king = King.Instance.Position;
                int at = wayIn == Way.Drain ? spots.Nearest(Nook.Well, king) : spots.Some(wayIn == Way.Wall ? Nook.Breach : Nook.Hide, king, 16, 75);
                if (at < 0) at = spots.Some(Nook.Breach, king, 0, 200);
                if (at < 0) { sly = false; return; }
                hole = spots[at].at;
                if (trick != Trick.Feint) loud = false;
                if (trick != Trick.Feint) Front = From = hole;
                if (!CastleGate.Broken && trick != Trick.Feint) Speech.Say("Gate guard", CastleGate.Place + CastleGate.Inward * 4 + Vector3.up * 2, Line("They have let go of the gate. I do not like this.", "It is quiet. Why is it quiet?"), 1);
                if (wayIn == Way.Earth)
                    for (int i = 0; i < Mathf.Clamp(hidden.Count, 1, 3); i++)
                    {
                        if (!Creature.OnGround(hole + Quaternion.Euler(0, i * 120 + 30, 0) * Vector3.forward * (i == 0 ? 0 : 2.6f), 2, out var ground)) continue;
                        var mound = TrickProps.Mound();
                        mound.transform.SetPositionAndRotation(ground, Quaternion.Euler(0, Random.Range(0f, 360f), 0));
                        moles.Add(new Mole { at = ground, mound = mound });
                    }
                AdventureScreen.Aim((wayIn == Way.Earth ? "The ground moves. Stamp it down" : wayIn == Way.Drain ? "Something is in the well" : "Something climbs the wall") + ": " + Whither(hole));
                CommandScreen.Say(wayIn == Way.Earth ? "They dig! The earth rises inside the walls." : wayIn == Way.Drain ? "The water in the well has begun to boil, and it is cold." : "Stones fall from the broken wall.");
                return;
            }
            float part = Mathf.InverseLerp(sneakAt, digUntil, now);
            if (now > signAt) { signAt = now + Random.Range(1.6f, 3); Sounds.Play(wayIn == Way.Drain ? Noise.Gnaw : Noise.Scrape, hole + Vector3.up * 0.3f, 1.7f); if (wayIn == Way.Drain) Splash_(hole); }
            foreach (var one in moles)
            {
                one.mound.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1.7f, part * (1 - one.pressed)) * (1 + 0.04f * Mathf.Sin(now * 23));
                if (one.pressed >= 1 || Walker.Flat(player.position - one.at).sqrMagnitude > 4.4f) continue;
                if (Prompts.Offer(Tell("stamp the earth down", true), one.pressed, 4) && Controls.Held(Act.Use)) { one.pressed += Time.deltaTime / 2.2f; if (one.pressed >= 1) { stamped++; Sounds.Play(Noise.ManFalls, one.at, 1); } }
                break;
            }
            if (now < digUntil) return;
            sneakAt = 0;
            sly = false;
            int come = moles.Count > 0 ? Mathf.CeilToInt(hidden.Count * (1 - stamped / (float)moles.Count)) : hidden.Count;
            for (int i = 0; i < come; i++)
            {
                Vector3 place = wayIn == Way.Earth && moles.Count > 0 ? moles[i % moles.Count].at + Town.Some(0.6f) : hole + Town.Some(1.6f);
                if (!Creature.OnGround(place, 2.5f, out place)) place = hole;
                var kind = hidden[i];
                var one = Ambushes.Instance.Intruder(kind, place, King.Instance.Position, raidBand, wayIn != Way.Wall && kind == Kind.Zombie ? Hiding.Grave : Hiding.Usual);
                if (one != null) raiders.Add(one);
            }
            ClearMoles();
            if (come == 0) { CommandScreen.Say("The earth lies still. They have turned back."); return; }
            Sounds.Play(Noise.Horn, hole + Vector3.up * 3, 2);
            Speech.Say("Guard", hole + Vector3.up * 1.6f, wayIn == Way.Earth ? "They come out of the ground! Inside! They are inside!" : wayIn == Way.Drain ? "The well! They crawl out of the well!" : CastleLines.OfRaid(RaidSort.Climber), 1);
            AdventureScreen.Aim("They are inside. Protect the king: " + Whither(King.Instance.Position));
        }

        readonly List<Kind> hidden = new List<Kind>();
        Vector3 hole;

        static void Splash_(Vector3 at) { if (Volley.Instance != null) for (int i = 0; i < 3; i++) Volley.Instance.Smoke(at + Vector3.up * 0.9f + Town.Some(0.5f), Vector3.up * 1.4f + Town.Some(0.5f), 1.4f, 0.4f, new Color(0.6f, 0.7f, 0.72f, 0.35f)); }

        void ClearMoles() { foreach (var one in moles) { one.mound.transform.localScale = Vector3.one; TrickProps.Away(ref one.mound, false); } moles.Clear(); }

        /// Some nights the king has had enough of running. He strikes what comes too close to him.
        void KingFights(float now)
        {
            if (now < kingAt) return;
            kingAt = now + 0.3f;
            var king = King.Instance;
            if (!bold || king == null || king.Rides || !king.TryGetComponent<Life>(out var life) || life.Share < 0.35f) return;
            var foe = Threat.Nearest(king.Position, 2.5f, true);
            if (foe == null) return;
            kingAt = now + Random.Range(1.6f, 2.4f);
            king.transform.rotation = Quaternion.LookRotation(Walker.Flat(foe.Position - king.Position));
            king.Figure.Play(Gesture.Attack);
            StartCoroutine(Lands(foe, king));
            if (!said) { said = true; Speech.Say("King", king.Position + Vector3.up * 1.7f, Line("In my own house? In my own house!", "I have been running for years. Not today!", "Come here! I was a soldier before I was a king!"), 0.95f); }
        }
        bool said;

        static IEnumerator Lands(Threat foe, King king)
        {
            yield return new WaitForSeconds(Figure.ImpactTime(Gesture.Attack));
            if (foe == null || !foe.Alive || king == null || (foe.Position - king.Position).sqrMagnitude > 11) yield break;
            foe.TakeHit(Random.Range(20f, 30f), king.Position);
            Sounds.Play(Noise.SteelHit, foe.Position + Vector3.up, 0.9f);
        }

        // ---- What the stories need from the castle

        internal float RaidAt { get => raidAt; set => raidAt = value; }
        internal Sentry[] Garrison => garrison;
        /// He is in the middle of a job.
        internal bool Busy => chore != null;
        internal string Foresee(bool true_, out string verse) { verse = Foretold(true_, out var which); return which.ToString(); }

        /// The beggar throws off his rags: from here it goes for the king.
        internal void Unmask(Vector3 place) { unmasked = place; StartRaid(RaidSort.Beggar); }

        /// He looked like a guest. Some time later the gate stands open, and nobody has opened it.
        internal void Betray(float after) { if (guestAt == 0) guestAt = Time.time + after; }

        // ---- The tower and the gate (Gatehouse, Tower)

        /// The commander is up on the tower: nothing may begin that needs him down here.
        internal static bool Aloft => Tower.Up;
        static void Draws(Vector3 from, int many, float arrives) => Gatehouse.Approach(from, many, arrives);

        void Tie()
        {
            Untie();
            Gatehouse.StrangerLetIn += OnLetIn;
            Gatehouse.LeftOpen += OnLeftOpen;
        }
        void Untie() { Gatehouse.StrangerLetIn -= OnLetIn; Gatehouse.LeftOpen -= OnLeftOpen; }

        /// Whoever is not what he says shows it later: he steals, or he draws the bar for his friends.
        void OnLetIn(string who, bool honest)
        {
            if (honest) return;
            if (Campaign.Done > 0 && Random.value < 0.5f) Betray(Random.Range(90f, 200f)); else Chronicle.Note("wish.Thief");
        }

        /// An open gate at night is an invitation.
        void OnLeftOpen() { if (!Raided && comesAt == 0 && Random.value < 0.4f) raidAt = Mathf.Min(raidAt, Time.time + 5); }
    }

    /// The beggar at the fire: mostly he is one.
    public sealed partial class CastleDrama
    {
        // 0 a beggar, 1 and 2 not a beggar
        IEnumerator Beggar(int how)
        {
            Vector3 place = Site(Nook.Fire, 8, 70, out var fire);
            var man = Stranger_("Old servant", "Beggar", place, player.position - place);
            if (man == null) yield break;
            man.Work(Gesture.WarmHands);
            bool false_ = how > 0;
            CommandScreen.Say("An old beggar sits at the fire. Nobody remembers who has let him in.");
            float until = Time.time + 70, breath = 0;
            bool looked = false;
            while (true)
            {
                if (Time.time > breath) { breath = Time.time + 3; if (!false_) Sounds.Play(Noise.Breath, man.Mouth, 0.5f); }
                bool near = Lead(man.At, looked ? "Speak with the beggar" : "Look at the beggar", 2.8f);
                if (near && !looked && Keep("look closely at him", 1.8f)) { looked = true; goalAt = 0; CommandScreen.Say(false_ ? One("His breath makes no cloud in the cold.", "He holds his hands into the fire. Not over it: into it.", "He has no shadow on the side of the fire.") : One("His hands are cracked from the cold, and he has given half his bread to the dog.", "He hums a song that your mother used to sing.")); yield return Rest(3); continue; }
                if (near && looked && Use("speak with him")) break;
                if (Time.time > until) { if (false_) { yield return Turn(man, false); yield break; } CommandScreen.Say("The old man has warmed himself, and is gone. On the log lies a carved horse."); yield break; }
                yield return null;
            }
            man.Rest();
            man.Face(player.position - man.At);
            Cry_(man, false_ ? "Is it true that the king sleeps near here? Such a good king. I would like to see him. From close by." : "Only a little warmth, Captain. I go before it gets light.");
            yield return Rest(3.6f);
            yield return Ask("The beggar", "What have you seen, when you looked at him?", "Give him bread", "And a place at the fire.", "Bring him to the gate", "Politely, but at once.", "Draw your sword", "Beggars are not the only ones who wear rags.");
            if (!false_)
            {
                if (picked == 0) { man.Play(Gesture.Bow); Cry_(man, "Then I tell you something for it: at the broken wall the stones are loose."); Chronicle.Note("wary"); Good(12, "Bread for a beggar"); }
                else if (picked == 1) { Cry_(man, "Yes, yes. It is always the same gate."); man.GoTo(Escape(man.At, 14, 40), 1.1f); Bad(3, "Out into the cold"); }
                else if (picked == 2) { man.Work(Gesture.Cower); Cry_(man, "An old man! With a sword! Your mother should see this!"); Bad(8, "Steel against rags"); }
                yield return Rest(5);
                yield break;
            }
            yield return Turn(man, picked == 2);
        }

        /// It stands up, and it does not stop standing up.
        IEnumerator Turn(Actor man, bool ready)
        {
            Cry_(man, ready ? "Clever. So clever. It will not help you." : "Thank you. Now I know the way to him.");
            Sounds.Play(Noise.LightsDie, man.At, 1.4f);
            NightLights.Snuff(man.At, 16, 45);
            man.Play(Gesture.LookAround);
            yield return Rest(1.6f);
            for (int i = 0; i < 7; i++) Volley.Instance.Smoke(man.At + Vector3.up * (0.3f + i * 0.25f) + Town.Some(0.3f), Town.Some(0.8f) + Vector3.up * 0.4f, 2, 1.1f, new Color(0.05f, 0.06f, 0.06f, 0.75f));
            if (ready) Good(10, "Unmasked");
            Vector3 at = man.At;
            GiveBack(man);
            home.Unmask(at); // this ends the story
            yield return null;
        }
    }
}
