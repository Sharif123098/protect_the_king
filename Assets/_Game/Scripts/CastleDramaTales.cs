using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The stories, first half: things that somebody does. Each is one long way of small steps. Whoever does not care lets the time pass, and then it ends without him.
    public sealed partial class CastleDrama
    {
        Tale[] AllTales() => new[]
        {
            new Tale { key = "Thief", ways = 4, play = Thief },
            new Tale { key = "Quarrel", ways = 5, play = Quarrel },
            new Tale { key = "Fire", ways = 4, big = true, play = Fire_ },
            new Tale { key = "Poison", ways = 4, big = true, from = 1, play = Poison },
            new Tale { key = "Deserter", ways = 3, play = Deserter },
            new Tale { key = "Ledge", ways = 3, play = Ledge },
            new Tale { key = "Spy", ways = 3, play = Spy },
            new Tale { key = "Duel", ways = 3, play = Duel },
            new Tale { key = "Wedding", ways = 4, big = true, play = Wedding },
            new Tale { key = "Funeral", ways = 3, big = true, from = 1, play = Funeral },
            new Tale { key = "Ghost", ways = 3, big = true, play = Ghost },
            new Tale { key = "Horse", ways = 3, play = Runaway },
            new Tale { key = "Debt", ways = 3, play = Debt },
            new Tale { key = "Prophecy", ways = 2, play = Prophecy },
            new Tale { key = "Sleeper", ways = 3, play = Sleeper },
            new Tale { key = "Beggar", ways = 3, from = 1, play = Beggar },
            new Tale { key = "Birth", ways = 3, big = true, play = Birth },
        };

        // ---- A thief in the storehouse
        // 0: a stranger, 1: a hungry child, 2: it is only the baker, 3: a stranger who has something better to offer

        IEnumerator Thief(int how)
        {
            Vector3 store = Site(Nook.Stall, 12, 70, out var look);
            Actor thief = how == 1 ? BorrowNear(store, true) : how == 2 ? Borrow("Baker", "Porter") : Stranger_(Random.value < 0.5f ? "Woodcutter" : "Groom", "Thief", store, store - look);
            if (thief == null) yield break;
            if (!thief.own) thief.Warp(store, store - look);
            thief.Hold(how == 1 ? Held.Bread : Held.Sack);
            var caller = Borrow("Steward", "Old servant", "Maid", "Cook");
            Sounds.Play(Noise.ManShout, store + Vector3.up * 1.6f, 1.6f);
            yield return Fetch(caller, One("Somebody is in the storehouse! I heard him between the sacks!", "A thief, Captain! The door of the stores is open!", "Our flour is walking away! Stop him!"));
            GiveBack(caller);

            float until = Time.time + 45;
            while (!Lead(store, "Somebody is at the stores", 10)) { if (Time.time > until) { Lost(how); yield break; } yield return null; }

            if (how == 2)
            {
                thief.Work(Gesture.Carry);
                while (!Close(thief.At, 3) || !Use("seize the thief")) { Hint("There he is. He has not seen you"); if (acting) Lead(thief.At, "There he is", 2.6f); if (Time.time > until + 20) yield break; yield return null; }
                thief.Rest();
                thief.Face(player.position - thief.At);
                thief.Play(Gesture.Halt);
                thief.name = thief.man.Title;
                Cry_(thief, One("Captain! It is me! Bread wants to be baked at night!", "Put that hand down! I have worked here for thirty years!"));
                yield return Rest(3);
                Cry_(thief, One("A thief, they said? I will have a word with them. After the bread.", "And who sweeps up the flour now? You?"));
                Good(6, "Nobody was robbed");
                yield return Rest(2.5f);
                yield break;
            }

            // He runs, and sometimes he stumbles.
            Cry_(thief, how == 1 ? One("Oh no. Oh no, oh no!", "I did not take anything!") : One("Out of my way!", "You did not see me!"));
            float turn = 0, slip = Time.time + 5, end = Time.time + 48;
            Vector3 to = store;
            while (true)
            {
                float now = Time.time;
                bool slips = now > slip && now < slip + 1.8f;
                if (now > slip + 1.8f) slip = now + Random.Range(5f, 10f);
                if (now > turn || thief.Arrived) { turn = now + Random.Range(3f, 6f); to = Escape(thief.At, 14, 45); }
                thief.GoTo(to, slips ? 1.1f : how == 1 ? 3.1f : 3.6f);
                Lead(thief.At, "Catch the thief", acting ? 1.9f : 2.3f);
                if (Close(thief.At, 2.4f) && Use("grab him")) break;
                if (now > end || now > end - 30 && !Close(thief.At, 34)) { Lost(how); yield break; }
                yield return null;
            }
            thief.Stop();
            Sounds.Play(Noise.Rustle, thief.At + Vector3.up, 1);
            thief.Hold(Held.None);
            thief.Face(player.position - thief.At);
            thief.Work(Gesture.Cower);
            yield return Rest(1);
            if (how == 1)
            {
                Cry_(thief, One("It is for my mother. She gives me hers and says that she has eaten.", "Only one loaf! There are so many of them!"));
                yield return Rest(2.5f);
                yield return Ask("A small thief", "One loaf of bread, and both hands around it.", "Let the child keep it", "Nobody has to know.", "Speak with the cook", "There is work in the kitchen, and a bowl with it.", "Take the bread back", "A rule is a rule.");
                thief.Rest();
                if (picked == 0) { thief.Hold(Held.Bread); thief.Play(Gesture.Bow); Cry_(thief, "I will never forget it. Never!"); Good(8, "A loaf of bread"); Chronicle.Later("bread"); }
                else if (picked == 1) { thief.Play(Gesture.Cheer); Cry_(thief, "In the kitchen? Where it is warm?"); Good(12, "A place in the kitchen"); Chronicle.Later("kitchen"); }
                else { thief.Work(Gesture.Weep); Cry_(thief, "Yes, sir."); yield return Rest(2); Bad(4, "A hungry child"); }
                yield return Rest(2.5f);
                yield break;
            }
            Cry_(thief, how == 3 ? "Wait! I know something. Something that is worth more than a sack of flour!" : One("All right, all right! You are faster than you look.", "I have three brothers, and winter is long."));
            yield return Rest(2.4f);
            yield return Ask("The thief", how == 3 ? "He says that he has seen how they get into the castle at night." : "A stranger, thin as a rake. The sack is heavier than he is.",
                "Lock him up", "He sits in the tower until the king has time for him.", how == 3 ? "Hear what he knows" : "Give him work", how == 3 ? "And then let him go." : "He can carry, that we have seen.", "Let him run", "Without the sack.");
            thief.Rest();
            if (picked == 0) { Cry_(thief, "Is there at least soup in the tower?"); Good(12, "The thief is caught"); }
            else if (picked == 1 && how == 3) { Cry_(thief, "They come over the broken piece of the wall. Put a man there, tonight."); Chronicle.Note("wary", 1); Good(14, "A warning for a sack of flour"); }
            else if (picked == 1) { Cry_(thief, "Work? Here? You are not joking. He is not joking!"); Chronicle.Later(Random.value < 0.65f ? "honest" : "robbed"); Good(8, "One hand more"); }
            else { Cry_(thief, "I was never here!"); if (Random.value < 0.6f) Chronicle.Later("robbed"); }
            yield return Rest(1.6f);
            thief.GoTo(Escape(thief.At, 14, 40), picked == 0 ? 1.2f : 3);
            yield return Rest(5);
        }

        void Lost(int how)
        {
            if (how == 2) { CommandScreen.Say("It was only the baker with his flour. Everybody laughs, but not about you."); return; }
            Bad(how == 1 ? 3 : 10, how == 1 ? "A loaf is missing" : "The thief got away");
            CommandScreen.Say(how == 1 ? "Whoever it was, a loaf is missing. Nothing more." : "The thief is gone, and so is the flour.");
            if (how != 1) Chronicle.Later("robbed");
        }

        /// A way out, away from the commander.
        Vector3 Escape(Vector3 from, float least, float most)
        {
            var spots = CastleSpots.Instance;
            Vector3 best = from;
            float worth = float.MinValue;
            for (int i = 0; i < 6; i++)
            {
                int at = spots.Some(i % 2 == 0 ? Nook.Walk : Nook.Hide, from, least, most);
                if (at < 0) continue;
                float value = Vector3.Dot(Walker.Flat(spots[at].at - from).normalized, Walker.Flat(from - player.position).normalized) + Random.Range(0f, 0.7f);
                if (value > worth) { worth = value; best = spots[at].at; }
            }
            return best;
        }

        // ---- A quarrel at the well. Whoever listens hears who is right.

        static readonly (string a, string b, string one, string two, string clue, int right, string first, string second)[] quarrels =
        {
            ("Washerwoman", "Dyer", "She has poured her blue water into my white linen!", "Your linen was grey before I ever came!", "The hem of the linen is as blue as the dyer's hands.", 0, "The linen is spoilt. The dyer washes it again.", "The linen was never white."),
            ("Carter", "Porter", "He has taken my rope! The good one!", "I found it! It lay there for a week!", "On the rope there is a tag of brass: Porter, stores.", 1, "The rope goes to the carter.", "The rope has always belonged to the stores."),
            ("Mason", "Falconer", "His bird has bitten my apprentice!", "Your apprentice has thrown stones at her!", "The boy hides one hand. The other one is full of pebbles.", 1, "The bird stays in its cage.", "The boy says that he is sorry, to the bird."),
            ("Cook", "Hen wife", "She sells me eggs, and half of them are old!", "He leaves them beside the stove for a week!", "The eggs smell of smoke, and all of them.", 1, "She gives him new ones.", "He keeps his eggs in the cellar from now on."),
            ("Rope maker", "Mason's wife", "She says that I snore. Before everybody!", "He says that I sing. Before everybody!", "Everybody around the well nods, about both of them.", 2, "He does not snore.", "She does not sing."),
        };

        IEnumerator Quarrel(int how)
        {
            var it = quarrels[how];
            Vector3 well = Site(Nook.Well, 0, 200, out var look), side = Vector3.Cross(Vector3.up, Walker.Flat(look - well).normalized);
            var one = Borrow(it.a);
            var two = Borrow(it.b);
            if (one == null || two == null) yield break;
            Vector3 here = Ground_(well + side * 0.9f), there = Ground_(well - side * 0.9f);
            one.GoTo(here, 2); two.GoTo(there, 2);
            float until = Time.time + 25;
            while (Time.time < until && !(one.Arrived && two.Arrived)) yield return null;
            if (!one.Arrived) one.Warp(here, two.At - here);
            if (!two.Arrived) two.Warp(there, one.At - there);
            one.Face(two.At - one.At); two.Face(one.At - two.At);
            Sounds.Play(Noise.ManShout, well + Vector3.up * 1.6f, 1.5f);
            // They shout until somebody comes, or until one of them raises his hand.
            float next = 0;
            int turn = 0;
            until = Time.time + 55;
            while (!Lead(well, "Two are shouting at each other at the well", 4))
            {
                if (Time.time > next) { next = Time.time + 3.4f; var who = turn++ % 2 == 0 ? one : two; who.Play(turn % 3 == 0 ? Gesture.Point : Gesture.Talk); Sounds.Play(Noise.ManTalk, who.Mouth, 1.3f); if (Close(well, 28) && turn < 4) who.Say(turn % 2 == 1 ? it.one : it.two, 0.6f); }
                if (Time.time > until)
                {
                    one.Play(Gesture.Attack);
                    yield return Rest(0.6f);
                    two.Play(Gesture.Hit);
                    Sounds.Play(Noise.FleshHit, two.At + Vector3.up, 1);
                    two.Work(Gesture.Weep);
                    if (Close(well, 40)) CommandScreen.Say("At the well one has struck the other. Nobody was there to come between them.");
                    Bad(6, "A quarrel nobody stopped");
                    Chronicle.Later("grudge");
                    yield return Rest(5);
                    yield break;
                }
                yield return null;
            }
            one.Play(Gesture.Point);
            Cry_(one, it.one);
            yield return Rest(4);
            two.Play(Gesture.CrossArms);
            Cry_(two, it.two);
            yield return Rest(4);
            CommandScreen.Say(it.clue);
            yield return Rest(3);
            yield return Ask("The quarrel at the well", it.clue, one.name + " is right", it.first, two.name + " is right", it.second, "Both are wrong", "Both draw water for the whole kitchen, side by side.");
            if (picked < 0) { Cry_(one, "He goes away! Well. Then we do it ourselves."); Bad(3, "A quarrel nobody stopped"); yield return Rest(3); yield break; }
            var glad = picked == 1 ? two : one;
            var sad = picked == 1 ? one : two;
            if (picked == it.right)
            {
                if (picked == 2) { one.Play(Gesture.Nod); two.Play(Gesture.Nod); Cry_(one, "Well... it is true that she does not sing badly."); }
                else { glad.Play(Gesture.Clap); sad.Play(Gesture.Nod); Cry_(sad, One("Yes, yes. I know it myself.", "I only wanted to hear it from somebody else.")); }
                Good(12, "A just word");
            }
            else if (picked == 2) { one.Play(Gesture.CrossArms); two.Play(Gesture.CrossArms); Cry_(glad, "Both of us? That is easy, Captain. But it is quiet now."); Good(5, "Quiet at the well"); }
            else { glad.Play(Gesture.Cheer); sad.Work(Gesture.Weep); Cry_(sad, One("That is not true, and you all know it!", "So that is how it is here.")); Bad(5, "A wrong word"); Chronicle.Later("grudge"); }
            yield return Rest(4);
        }

        // ---- Fire: a chain of buckets from the well. 0 horses, 1 baggage, 2 kitchen, 3 stores. Sometimes somebody has laid it.

        IEnumerator Fire_(int how)
        {
            Vector3 place = Site(how == 0 ? Nook.Horse : how == 1 ? Nook.Load : how == 2 ? Nook.Kitchen : Nook.Stall, 14, 90, out var look), well = Site(Nook.Well, 0, 200, out _);
            string where = how == 0 ? "stable" : how == 1 ? "baggage" : how == 2 ? "kitchen" : "stores";
            Vector3 seat = Vector3.Lerp(place, look, how == 0 ? -0.6f : 0.5f), way = Walker.Flat(well - seat).normalized;
            seat = Ground_(seat);
            var fire = Flames(seat, 8);
            stage.Add(fire);
            var glow = fire.GetComponent<Light>();
            float burns = 0.35f, puff = 0, cry = 0, began = Time.time, taken = 0, ready = 0;
            Sounds.Play(Noise.FireUp, seat, 2);
            var hands = new List<Actor>();
            for (int i = 0; i < 4; i++) { var one = BorrowNear(seat, false); if (one != null) hands.Add(one); }
            if (hands.Count > 0) { hands[0].Say(One("Fire! The " + where + "!", "It burns! Water! Bring water!"), 1); Sounds.Play(Noise.ManShout, seat + Vector3.up * 2, 2); }
            Sounds.Play(Noise.Bell, seat + Vector3.up * 12, 1.5f);
            var posts = new Vector3[hands.Count];
            for (int i = 0; i < hands.Count; i++) { posts[i] = Ground_(seat + way * (3.4f + i * 2.4f) + Vector3.Cross(Vector3.up, way) * (i % 2 * 0.7f)); hands[i].GoTo(posts[i], 3.3f); }
            CommandScreen.Say("Take the bucket from the last man of the chain, and throw it into the fire.");
            bool full = false, lost = false;
            float hands_ = 0;
            while (burns > 0.02f)
            {
                float now = Time.time, dt = Time.deltaTime;
                burns += dt * 0.0125f;
                float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(now * 5, 3);
                fire.transform.localScale = Vector3.one * (Mathf.Lerp(0.35f, 1.7f, burns) * (0.94f + 0.08f * flicker));
                glow.intensity = 14 * burns * flicker;
                glow.range = 10 + burns * 12;
                if (now > puff) { puff = now + 0.35f; Volley.Instance.Smoke(seat + Vector3.up * (1.4f + burns) + Town.Some(0.8f), new Vector3(0.3f, 1.6f, 0.1f), 3.2f, 0.9f + burns, new Color(0.13f, 0.12f, 0.12f, 0.5f)); }
                if (now > cry) { cry = now + Random.Range(6f, 10f); Sounds.Play(how == 0 ? Noise.HorseCall : Noise.ManShout, seat + Vector3.up * 2, 1.2f); if (hands.Count > 1) hands[Random.Range(0, hands.Count)].Say(One("More water!", "It jumps to the roof!", "Do not stop now!", "Faster! Hand it on!", "My eyes! I see nothing!"), 0.55f); }
                // The chain: from hand to hand, and what comes to its end is thrown by the last one if nobody takes it.
                bool stand = hands.Count == 0 || now > began + 7 && Near__(hands[0].At, posts[0]) || now > began + 16, again = now > hands_ + 6;
                if (again) hands_ = now;
                for (int i = 0; i < hands.Count; i++) if (again && !Near__(hands[i].At, posts[i])) hands[i].GoTo(posts[i], 3.3f);
                if (stand && now > ready && !full && now > taken + 2.6f) { full = true; ready = now + 7; if (hands.Count > 0) hands[0].Hold(Held.Bucket); for (int i = 1; i < hands.Count; i++) { hands[i].Face(hands[i - 1].At - hands[i].At); hands[i].Play(Gesture.Give); } if (hands.Count > 0) hands[0].Face(player.position - hands[0].At); }
                if (full && now > ready) { full = false; ready = now + 2.5f; if (hands.Count > 0) { hands[0].Face(seat - hands[0].At); hands[0].Play(Gesture.Throw); hands[0].Hold(Held.None); } burns -= 0.055f; Splash(seat); }
                if (Burden.Now != null)
                {
                    if (Lead(seat, "Throw the water into the fire", 4.2f) && Use("throw the water")) { Carry(Cargo.None); burns -= 0.2f; Splash(seat); taken = now; goalAt = 0; if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(-0.8f, 0, 0)); }
                }
                else if (hands.Count > 0 && Lead(hands[0].At, full ? "Take the bucket" : "The next bucket comes", 2.6f) && full && Use("take the bucket")) { full = false; ready = now + 2.8f; hands[0].Hold(Held.None); hands[0].Play(Gesture.Give); Carry(Cargo.Bucket); goalAt = 0; }
                if (burns > 1.25f || now > began + 130) { lost = burns > 0.6f; break; }
                yield return null;
            }
            if (carries) Carry(Cargo.None);
            foreach (var one in hands) { one.Hold(Held.None); one.Rest(); }
            if (lost)
            {
                CommandScreen.Say("The " + where + " has burnt down to the ground. What is left smokes until morning.");
                Bad(20, "The fire has won");
                Chronicle.Later("ashes");
                Destroy(fire);
                foreach (var one in hands) one.Work(Gesture.Weep);
                yield return Rest(5);
                yield break;
            }
            Destroy(fire);
            Sounds.Play(Noise.Release, seat, 1.2f);
            foreach (var one in hands) one.Play(Gesture.Cheer);
            Good(24, "The fire is out");
            if (hands.Count > 0) Cry_(hands[0], One("It is out! It is out! Look at us, black as moles!", "Out! Captain, you have no eyebrows any more!"));
            yield return Rest(3.5f);
            // Whose hand was it?
            float r = Random.value;
            if (r > 0.45f || hands.Count == 0) { if (hands.Count > 1) Cry_(hands[1], One("A spark from a torch. One spark!", "Somebody has forgotten his pipe. I will not say who. It was me.")); yield return Rest(3); yield break; }
            goalAt = gripped = 0;
            float until = Time.time + 25;
            Cry_(hands[0], "Captain... why does it smell of oil here?");
            while (!Lead(seat, "Look at the ashes", 3) || !Keep("search the ashes", 2, Labour.Lift, seat)) { if (Time.time > until) yield break; yield return null; }
            CommandScreen.Say("A broken jar, and a rag soaked in oil. This fire has been laid.");
            Chronicle.Note("wish.Spy");
            Good(6, "The jar in the ashes");
            yield return Rest(2);
        }

        static bool Near__(Vector3 a, Vector3 b) => Walker.Flat(a - b).sqrMagnitude < 4;

        static void Splash(Vector3 at)
        {
            Sounds.Play(Noise.Release, at + Vector3.up, 1.1f);
            for (int i = 0; i < 4; i++) Volley.Instance.Smoke(at + Vector3.up * 0.8f + Town.Some(0.6f), Vector3.up * 2 + Town.Some(0.6f), 1.8f, 0.8f, new Color(0.75f, 0.75f, 0.78f, 0.35f));
        }

        // ---- A poisoner at the king's table. 0 and 1: one of two, 2: the third way he thinks of too late, 3: only mushrooms

        IEnumerator Poison(int how)
        {
            var king = King.Instance;
            var caller = Borrow("Cook", "Countess", "Lady-in-waiting", "Chancellor");
            if (caller == null) yield break;
            float until = Time.time + 48;
            yield return Fetch(caller, One("The king's taster lies on the floor! The king has the same cup in his hand!", "Do not let him drink! The king! Something was in the wine!"), 12);
            GiveBack(caller);
            bool saved = false;
            while (Time.time < until)
            {
                king.Stay(20);
                if (Lead(king.Position, "Take the cup out of the king's hand", 2.8f) && Use("knock the cup away")) { saved = true; break; }
                yield return null;
            }
            if (saved)
            {
                Sounds.Play(Noise.SteelHit, king.Position + Vector3.up, 0.8f);
                king.Figure.Play(Gesture.Halt);
                KingSays(how == 3 ? "Captain! That was the good wine!" : "What in heaven's... Oh. Oh, I see. The poor taster.");
                Good(10, "The cup lies on the ground");
            }
            else if (how != 3 && king.TryGetComponent<Life>(out var life))
            {
                king.Figure.Play(Gesture.Hit);
                life.TakeHit(Mathf.Min(life.Full * 0.3f, life.Health * 0.6f), king.Position + king.transform.forward);
                KingSays("The wine is bitter tonight. My hand... I cannot feel my hand.");
                Bad(12, "The king has drunk of it");
            }
            else CommandScreen.Say("The king has emptied his cup and asks for another one. Nothing happens to him.");
            yield return Rest(4);

            // Two were near the cup. One of them knows more than anybody has told him.
            goalAt = 0;
            Vector3 table = Site(Nook.Kitchen, 0, 200, out var pot), across = Vector3.Cross(Vector3.up, Walker.Flat(pot - table).normalized);
            var one = Borrow("Steward", "Old servant", "Porter");
            var two = Borrow("Kitchen maid", "Maid", "Lady-in-waiting");
            if (one == null || two == null) yield break;
            one.GoTo(Ground_(table + across * 2.2f), 1.8f); two.GoTo(Ground_(table - across * 2.2f), 1.8f);
            CommandScreen.Say("Two people were near the cup. They wait at the kitchen. Hear them both.");
            var guilty = how == 0 || how == 2 && Random.value < 0.5f ? one : how == 3 ? null : two;
            until = Time.time + 100;
            bool heardOne = false, heardTwo = false;
            while (!(heardOne && heardTwo))
            {
                var next = !heardOne && (heardTwo || Walker.Flat(one.At - player.position).sqrMagnitude < Walker.Flat(two.At - player.position).sqrMagnitude) ? one : two;
                if (Lead(next.At, "Hear what the " + next.name.ToLower() + " says", 2.8f) && Use("question the " + next.name.ToLower()))
                {
                    next.Stop();
                    next.Face(player.position - next.At);
                    next.Play(Gesture.Talk);
                    if (next == guilty) Cry_(next, One("Me? I never touched the little green bottle!", "I was in the yard. How should I know that it was hemlock?", "A cup is quickly poisoned, five drops, and... that is what one hears."));
                    else if (how == 3) Cry_(next, One("We had mushrooms, all of us, and my belly hurts too.", "The taster found the mushrooms himself, in the graveyard."));
                    else Cry_(next, One("I filled the jug, and I drank from it myself. Look, I stand here.", "I only carried it. It was so heavy that I looked at nothing else.", "Poison? In our house? Who would do such a thing?"));
                    if (next == one) heardOne = true; else heardTwo = true;
                    goalAt = Time.time + 3;
                    yield return Rest(3.6f);
                }
                if (Time.time > until) { CommandScreen.Say("Nobody has asked them anything. They have gone home."); if (guilty != null) Chronicle.Later("poison"); yield break; }
                yield return null;
            }
            yield return Ask("Who was it?", "One of them may have said too much.", "The " + one.name.ToLower(), "He was near the cup.", "The " + two.name.ToLower(), "She was near the cup.", "Nobody", "It was the supper, and no crime.");
            var named = picked == 0 ? one : picked == 1 ? two : null;
            if (picked >= 0 && named == guilty)
            {
                if (named == null) { CommandScreen.Say("The taster sits up and asks for a bucket. It was the mushrooms."); Good(16, "No crime at all"); }
                else { named.Work(Gesture.Kneel); Cry_(named, One("They have my son! They said, the cup or the boy!", "He should have stayed at home, your king! Everybody would be better off!")); Good(24, "The poisoner is found"); }
            }
            else
            {
                if (named != null) { named.Work(Gesture.Weep); Cry_(named, "I have done nothing! Nothing!"); }
                if (guilty != null) { yield return Rest(2.5f); guilty.GoTo(Escape(guilty.At, 14, 50), 3); CommandScreen.Say("Later the " + guilty.name.ToLower() + " is seen with a small green bottle. Too late."); Chronicle.Later("poison"); }
                Bad(10, "The wrong one");
            }
            yield return Rest(5);
        }

        // ---- A deserter. 0 means it, 1 does not, 2 comes for somebody else

        IEnumerator Deserter(int how)
        {
            if (!Unseen(player.position, 14, 28, out var from)) yield break;
            var man = Soldier("Deserter", from, player.position - from, Random.Range(0, 4));
            if (man == null) yield break;
            yield return Fetch(man, how == 2 ? "Captain. You do not know me. My brother served under you, and he ran away." : One("Captain. I ran away in spring, at the bridge. I cannot run any more.", "Do not call them yet. I was one of yours. I left my post."), 18);
            if (!Close(man.At, 8)) { yield return Rest(2); if (!Close(man.At, 14)) yield break; }
            man.Work(Gesture.Kneel);
            yield return Rest(2.2f);
            Cry_(man, how == 0 ? One("Every night I hear them call, those who stayed.", "Give me the worst post you have. Only give me one.") : how == 1 ? One("I am a good man, really. Where do you keep the... where do the men sleep?", "I was afraid, that is all. Is the treasury still beside the hall?") : "He lies out there in the wood now. He has given me this for you. He was sorry.");
            yield return Rest(4);
            yield return Ask("The deserter", how == 2 ? "A soldier's belt, with the king's sign on it." : "He looks at the ground. Listen to what he said.",
                how == 2 ? "Take the belt" : "Take him back", how == 2 ? "It hangs on the wall with the others." : "Tonight he stands on the wall.", "Lock him up", "Whoever leaves his post answers for it.", "Send him away", "Out into the fog, where he came from.");
            man.Rest();
            if (picked == 0 && how == 2) { man.Play(Gesture.Salute); Cry_(man, "Then he is home. Thank you, Captain."); Good(12, "He is home"); }
            else if (picked == 0) { man.Play(Gesture.Salute); Cry_(man, how == 0 ? "This time I stay. Whatever comes." : "You will not regret it. Ha. No, you will not."); if (how == 0) { Chronicle.Note("wary"); Good(8, "A second chance"); Chronicle.Later("faithful"); } else Chronicle.Later("robbed"); }
            else if (picked == 1) { man.Play(Gesture.Nod); Cry_(man, how == 1 ? "What? You look into people's pockets here?" : "Yes. That is right. It is almost good to hear it."); if (how == 1) { CommandScreen.Say("In his coat they find picklocks and the key of the treasury."); Good(16, "The false deserter"); } else Bad(3, "He sits in the tower"); }
            else { Cry_(man, "Out there? Well. I have earned it."); if (how != 1) Chronicle.Later("lost"); }
            yield return Rest(1.5f);
            man.GoTo(Escape(man.At, 14, 40), 1.4f);
            float until = Time.time + 12;
            while (Time.time < until && (Close(man.At, 22) || Ambushes.InView(man.At, 1))) yield return null;
        }

        // ---- A child on the wall. 0 follows a light, 1 has bet that he dares it, 2 they play a trick on him

        IEnumerator Ledge(int how)
        {
            Vector3 place = Site(Nook.Breach, 14, 80, out var look);
            var child = BorrowNear(place, true);
            if (child == null) yield break;
            string name = child.man.Title;
            child.Warp(place, place - look);
            child.Work(Gesture.Cower);
            var mother = Borrow("Mason's wife", "Washerwoman", "Dyer");
            yield return Fetch(mother, One(name + " has climbed up at the broken wall! I cannot look!", "The child! Up there on the stones! Please, Captain, you are quick!"));
            if (mother != null) mother.GoTo(Ground_(place + Walker.Flat(look - place).normalized * 6), 2.8f);
            GameObject light = how == 0 ? Shine_(place - Walker.Flat(look - place).normalized * 9 + Vector3.up * 2, new Color(0.5f, 0.8f, 1, 0.35f), 1.1f, 7) : null;
            var other = how == 2 ? BorrowNear(place, true) : null;
            if (other != null) other.Warp(Ground_(place + Vector3.Cross(Vector3.up, look - place).normalized * 3.4f), look - place);
            float until = Time.time + 75, sob = 0, pace = 0, word = 0;
            int scares = 0;
            Vector3 was = player.position;
            while (true)
            {
                float now = Time.time;
                bool near = Lead(place, "Go to the child, slowly", 2.6f);
                pace = Mathf.Lerp(pace, Walker.Flat(player.position - was).magnitude / Mathf.Max(0.001f, Time.deltaTime), 1 - Mathf.Exp(-4 * Time.deltaTime));
                was = player.position;
                if (light != null) light.transform.position += new Vector3(Mathf.Sin(now * 0.7f), Mathf.Cos(now * 1.1f) * 0.5f, 0) * (0.4f * Time.deltaTime);
                if (now > sob) { sob = now + Random.Range(4f, 7f); if (how != 2) Sounds.Play(Noise.Sob, child.At + Vector3.up, 1.4f); }
                if (Close(place, 12) && pace > 4 && !acting && now > word) { word = now + 5; scares++; child.Say(One("Do not run! The stones move!", "Not so fast! It wobbles!"), 0.9f); Sounds.Play(Noise.Scrape, place, 1); child.Play(Gesture.Hit); gripped = 0; }
                if (scares > 2 || now > until)
                {
                    child.Lie();
                    Sounds.Play(Noise.ManFalls, place, 1);
                    yield return Rest(2);
                    child.Rise();
                    child.Work(Gesture.Weep);
                    CommandScreen.Say(name + " has slipped and fallen. A broken arm, and nothing worse. This time.");
                    Bad(10, "The child has fallen");
                    Chronicle.Later("arm");
                    yield return Rest(4);
                    yield break;
                }
                if (near && Keep("hold out your hand", 2.6f)) break;
                yield return null;
            }
            child.Rest();
            child.Face(player.position - child.At);
            if (how == 2)
            {
                child.Play(Gesture.Cheer);
                if (other != null) other.Play(Gesture.Clap);
                Sounds.Play(Noise.Chime, 0.3f);
                Cry_(child, One("He really came! You owe me your knife!", "We told you that he comes running! We told you!"));
                yield return Rest(2.5f);
                if (mother != null) { mother.Play(Gesture.Point); Cry_(mother, "Down! Both of you! At once! Captain, I am so sorry."); }
                Good(6, "A trick, nothing more");
            }
            else
            {
                Cry_(child, how == 0 ? One("It has waved to me. Look, now it goes away.", "It sang my name. Only my name.") : One("They said that I do not dare. I do dare. Now I want to go down.", "Do not tell them that I cried."));
                if (light != null) { yield return Rest(2); Sounds.Play(Noise.Whisper, light.transform.position, 1); Destroy(light); }
                Vector3 down = mother != null ? mother.At : Ground_(place + Walker.Flat(look - place).normalized * 6);
                yield return Go(child, down + Walker.Flat(place - down).normalized * 0.8f, 2, 9);
                if (mother != null) { mother.Play(Gesture.Take); Cry_(mother, One("You... you little... come here. Come here!", "Never again! Do you hear? Thank you, Captain. My knees shake.")); }
                Good(14, "The child is safe");
                if (how == 0) Chronicle.Note("wary");
            }
            yield return Rest(3.5f);
        }

        // ---- A light that gives signs from the wall. 0 a spy, 1 a sweetheart, 2 somebody who trades with those outside

        IEnumerator Spy(int how)
        {
            Vector3 place = Site(Random.value < 0.6f ? Nook.Breach : Nook.Hide, 20, 90, out var look);
            var man = how == 1 ? Borrow("Groom", "Falconer", "Stable hand") : Stranger_(how == 0 ? "Carter" : "Rope maker", how == 0 ? "Stranger" : "Hooded man", place, place - look);
            if (man == null) yield break;
            if (!man.own) man.Warp(place, place - look);
            var lamp = Shine_(place + Vector3.up * 1.7f + Walker.Flat(place - look).normalized * 0.4f, how == 1 ? new Color(1, 0.7f, 0.35f, 0.5f) : new Color(0.6f, 1, 0.5f, 0.5f), 1.3f, 11);
            Speech.Say("Tower guard", player.position, One("Captain! There is a light at the wall, and it is not one of ours!", "Somebody gives signs with a lamp! Short, long, short!"), 0.95f);
            Sounds.Play(Noise.Chime, place, 1);
            CommandScreen.Say("Somebody gives signs with a lantern: " + home.Whither(place) + " Go there quietly.");
            float until = Time.time + 80, blink = 0, step = 0, pace = 0;
            bool on = true, runs = false;
            Vector3 was = player.position;
            while (true)
            {
                float now = Time.time;
                if (lamp != null && now > blink) { blink = now + (on ? Random.Range(0.25f, 0.6f) : Random.value < 0.5f ? 0.3f : 1.2f); on = !on; lamp.SetActive(on); if (on) man.figure.Play(Gesture.RaiseLight); }
                Lead(man.At, runs ? "Stop him" : "Go to the light, quietly", 2);
                pace = Mathf.Lerp(pace, Walker.Flat(player.position - was).magnitude / Mathf.Max(0.001f, Time.deltaTime), 1 - Mathf.Exp(-4 * Time.deltaTime));
                was = player.position;
                if (!runs && !acting && Close(man.At, 13) && pace > 3.7f) { runs = true; if (lamp != null) Destroy(lamp); lamp = null; until = now + 26; if (how == 1) { man.Stop(); man.Work(Gesture.Cower); } else Cry_(man, "Curse it!"); }
                if (runs && how != 1 && (now > step || man.Arrived)) { step = now + 4; man.GoTo(Escape(man.At, 16, 50), 3.7f); }
                if (Close(man.At, 2.4f) && Use(how == 1 ? "take him by the collar" : "seize him")) break;
                if (now > until || runs && now > step - 3.5f && !Close(man.At, 40))
                {
                    if (how == 1) CommandScreen.Say("The light is gone. Somewhere a window closes softly.");
                    else { CommandScreen.Say("The light is gone. Whoever has seen it out there knows now what he wanted to know."); Bad(6, "The signs were read"); Chronicle.Note("spied"); home.RaidAt = Mathf.Min(home.RaidAt, now + 100); }
                    yield break;
                }
                yield return null;
            }
            if (lamp != null) Destroy(lamp);
            man.Stop();
            man.Face(player.position - man.At);
            Sounds.Play(Noise.Rustle, man.At, 1);
            yield return Rest(0.8f);
            if (how == 1)
            {
                man.Work(Gesture.Cower);
                Cry_(man, One("Not the tower, Captain! It is for Anna. She lives beyond the river, and she answers with a candle.", "It means good night. Only good night! Two short, one long."));
                yield return Rest(4.5f);
                yield return Ask("Two short, one long", "Far out in the fog there really is a candle.", "Let him say good night", "Once. And then no more light on the wall.", "Forbid it", "Not everybody out there is Anna.");
                man.Rest();
                if (picked == 0) { man.Play(Gesture.Bow); Cry_(man, "She will ask who the shadow beside me was!"); Good(10, "Good night, Anna"); Chronicle.Later("anna"); }
                else { man.Play(Gesture.Nod); Cry_(man, "Yes, Captain. She will think that I am dead."); }
                yield return Rest(3);
                yield break;
            }
            Cry_(man, how == 0 ? One("Too late. They have already seen it.", "You can keep the lamp. I do not need it any more.") : One("I only sell them bread! They pay well, and they do not bite!", "It is only a trade, Captain. A rope over the wall, a basket, that is all."));
            yield return Rest(3);
            yield return Ask(how == 0 ? "The man with the lantern" : "A trade over the wall", how == 0 ? "The lamp is still warm. Out there somebody waits for the last sign." : "Bread goes out, silver comes in. Nobody has ever asked where the silver comes from.",
                "Let him give a false sign", "All asleep, gate open. And we wait for them.", "Lock him up", "No light, no sign, no trade.", "Let him go", "And see where he runs to.");
            man.Rest();
            if (picked == 0) { Cry_(man, "They will kill me for that."); Chronicle.Note("trap"); home.RaidAt = Mathf.Min(home.RaidAt, Time.time + 90); Good(12, "The false sign"); CommandScreen.Say("They will come soon, and they will not expect you."); }
            else if (picked == 1) { Cry_(man, "Others will come after me."); home.RaidAt += 60; Good(14, "The light is out"); }
            else { Chronicle.Note("spied"); Cry_(man, "You are a strange captain."); }
            yield return Rest(1.5f);
            man.GoTo(Escape(man.At, 14, 40), picked == 2 ? 3.4f : 1.3f);
            yield return Rest(5);
        }

        // ---- Two guards with drawn swords. 0 about dice, 1 about a dead friend, 2 only practice

        IEnumerator Duel(int how)
        {
            Vector3 place = Site(Nook.Spar, 8, 90, out var look), middle = Vector3.Lerp(place, look, 0.5f), side = Walker.Flat(place - look).normalized;
            if (side == Vector3.zero) side = Vector3.right;
            var one = Soldier("Aldric", Ground_(middle + side * 0.95f), -side, 1);
            var two = Soldier("Berend", Ground_(middle - side * 0.95f), side, 3);
            if (one == null || two == null) yield break;
            one.figure.SetStance(Stance.Wary); two.figure.SetStance(Stance.Wary);
            Cry_(one, how == 0 ? "You have a third die in your sleeve! Draw!" : how == 1 ? "Say that again! Say that he ran away!" : "Now I show you what a sword is!");
            CommandScreen.Say("Two guards have drawn against each other: " + home.Whither(middle));
            float until = Time.time + 48, blow = 0, talk = Time.time + 6;
            int turn = Random.Range(0, 2);
            while (true)
            {
                float now = Time.time;
                if (now > blow)
                {
                    blow = now + Random.Range(1.5f, 2.4f);
                    var hits = turn++ % 2 == 0 ? one : two;
                    var wards = hits == one ? two : one;
                    hits.Face(wards.At - hits.At); wards.Face(hits.At - wards.At);
                    hits.Play(Gesture.Attack); wards.Play(Gesture.Block);
                    Sounds.Play(Noise.SteelHit, middle + Vector3.up * 1.2f, 1.3f);
                }
                if (now > talk) { talk = now + 8; two.Say(how == 0 ? One("I won it! Every penny!", "You cannot count, that is all!") : how == 1 ? One("I was there! You were not!", "He threw his shield away. I saw it.") : One("Slower! You will hurt somebody!", "Left foot, you ox!"), 0.6f); }
                if (Lead(middle, "Two guards fight each other", 2.7f) && Use("step between them")) break;
                if (now > until)
                {
                    if (how == 2) { CommandScreen.Say("They have stopped, and they laugh. It was only practice."); yield break; }
                    two.Lie();
                    Sounds.Play(Noise.ManFalls, two.At, 1.2f);
                    one.Work(Gesture.Kneel);
                    Cry_(one, "Berend? Berend! Get up. I did not want that!");
                    Bad(12, "Blood among friends");
                    Chronicle.Later("berend");
                    yield return Rest(7);
                    yield break;
                }
                yield return null;
            }
            Sounds.Play(Noise.Parry, middle + Vector3.up, 1);
            one.figure.SetStance(Stance.Easy); two.figure.SetStance(Stance.Easy);
            one.Face(player.position - one.At); two.Face(player.position - two.At);
            if (how == 2)
            {
                one.Play(Gesture.Salute); two.Play(Gesture.Salute);
                Cry_(one, One("Captain! We only practise! He drops his left.", "Did it look real? It did, yes? Tell him that it looked real!"));
                Good(5, "Only practice");
                yield return Rest(4);
                yield break;
            }
            Cry_(two, how == 0 ? "Search my sleeve! Go on! There is nothing in it but my arm!" : "He was my friend too. That is why I cannot lie about it.");
            yield return Rest(4);
            yield return Ask("Two swords", how == 0 ? "Between them lies a leather cup. It rattles when you touch it: three dice, and a fourth one, cut in half." : "They speak about Wulf, who did not come back from the bridge.",
                "Take both swords", "They get them back when they can laugh about it.", how == 0 ? "Break the dice" : "Drink to Wulf", how == 0 ? "Whoever has no dice loses nothing." : "All three, from one cup.", "Let them fight it out", "To the first drop, and then it is over.");
            float r = Random.value;
            if (picked == 1) { one.Play(Gesture.Nod); two.Play(Gesture.Nod); Cry_(one, how == 0 ? "My grandfather's dice... well. He was poor all his life." : "To Wulf. Whether he ran or not. I would have run too."); Good(16, "Two friends again"); Chronicle.Later("friends"); }
            else if (picked == 0) { one.Play(Gesture.CrossArms); two.Play(Gesture.CrossArms); Cry_(two, "And if they come tonight? Shall I throw stones?"); Good(8, "The swords are put away"); }
            else if (picked == 2 && r < 0.5f) { one.Play(Gesture.Attack); yield return Rest(0.7f); two.Play(Gesture.Hit); Sounds.Play(Noise.Slash, two.At + Vector3.up, 1); Cry_(two, "Only a scratch. Now it is good. Now it is good, Aldric."); Good(5, "It is over"); }
            else { one.Play(Gesture.Attack); yield return Rest(0.7f); two.Lie(); Sounds.Play(Noise.ManFalls, two.At, 1); Cry_(one, "The healer! Where is the healer?"); Bad(12, "Blood among friends"); Chronicle.Later("berend"); }
            yield return Rest(4.5f);
        }
    }
}
