using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Small things with which the commander can lend a hand in the evening. Somebody waves and asks when he comes near; nobody is offended when he walks on. Each evening others, in another order.
    public sealed partial class CastleLife
    {
        enum Job { Sack, Hen, Iron, Recruits, Lamps, Child, Wood, Horse, Noise, Letter, Soup, Water, Watch, Stone, Tale,
            Bell, Candles, Grave, Dress, Vein, Rails, Wrestle, Dice, Shoot, Wall, Fish, Net, Boat, Catch, Dance, Flour, Broth } // from Bell on: at the ends of the roads, see PlaceChores
        const int Jobs = 15, OpenAtOnce = 3;

        sealed class Offer { public Job job; public Townsman who; public string asks; public float callAt; public bool greeted; }

        readonly List<Offer> offers = new List<Offer>();
        readonly List<Job> bag = new List<Job>(); // what has not come yet
        IEnumerator<bool> chore; // what he does now; ends with true when it is done
        Offer mine;
        float offerAt, aimAt, choreUntil, held;
        Animal caught;
        int helped;

        void BeginChores()
        {
            DropChore();
            offers.Clear();
            if (away) { if (here != null) BagFor(here.Goal); }
            else
            {
                bag.RemoveAll(job => job >= Job.Bell);
                if (bag.Count < 5) for (int i = 0; i < Jobs; i++) if (!bag.Contains((Job)i)) bag.Insert(Random.Range(0, bag.Count + 1), (Job)i);
            }
            offerAt = Time.time + (away ? 2 : Random.Range(6f, 14f));
            shared.Clear();
            helped = 0;
        }

        void Chores(float now)
        {
            if (works) Work(now);
            if (Campaign.Phase != Phase.Castle && !away) { if (chore != null) DropChore(); return; }
            if (chore != null)
            {
                Dangle();
                if (now > choreUntil) { AdventureScreen.Aim(""); if (mine != null) Say("Never mind, Captain. I have asked somebody else.", 0.4f); DropChore(); return; }
                if (Guard.Alarmed && (away || joined)) { if (Burden.Now == null && caught == null && Sword.Instance != null && !Sword.Instance.Drawn && Arsenal.Instance?.Weapon == Weapon.Sword) Sword.Instance.Drawn = true; choreUntil += Time.deltaTime; return; } // first the sword
                bool goes = chore.MoveNext();
                if (chore != null && (!goes || chore.Current)) Thank(goes);
                return;
            }
            if (Raided || Story.Plays) return;
            if (now > offerAt && offers.Count < OpenAtOnce) { offerAt = now + (away ? Random.Range(2f, 6f) : Random.Range(10f, 35f)); Invent(now); }
            for (int i = offers.Count - 1; i >= 0; i--) Call(offers[i], now);
        }

        /// Somebody who fits, near enough to be met and not in the middle of something.
        void Invent(float now)
        {
            if (bag.Count == 0) return;
            int next = !away && !works && Random.value < 0.6f ? bag.FindIndex(Missing) : -1; // what they are out of comes first
            next = Mathf.Max(0, next);
            var job = bag[next];
            bag.RemoveAt(next);
            var (names, asks) = Asked(job);
            Townsman who = null;
            foreach (string name in names)
            {
                foreach (var one in Townsman.All) if (Belongs(one) && one.Title == name && (!one.Acting || ring.Exists(d => d.who == one)) && !offers.Exists(o => o.who == one)) who = one;
                if (who != null) break;
            }
            if (who == null || !away && !Possible(job)) { bag.Add(job); offerAt = now + 2; return; }
            offers.Add(new Offer { job = job, who = who, asks = asks });
        }

        /// Is that what the bakery, the yard or the wall waits for?
        static bool Missing(Job job) => job == Job.Sack ? Out(Ware.Meal) : job == Job.Wood ? Out(Ware.Wood) : job == Job.Stone && Out(Ware.Stone);
        static bool Out(Ware what) { var store = TownStore.Of(what); return store != null && store.Count == 0; }
        /// What the commander has carried lies there from now on.
        static void Deliver(Job job)
        {
            var store = TownStore.Of(job == Job.Sack ? Ware.Meal : job == Job.Wood ? Ware.Wood : job == Job.Stone ? Ware.Stone : Ware.None);
            if (store != null) store.Put(job == Job.Wood ? 4 : 2);
        }

        /// One of those who live here: in the castle, or where the king has done his errand.
        bool Belongs(Townsman one) => away ? !one.InCastle && (one.Position - King.Instance.Position).sqrMagnitude < 90 * 90 : one.InCastle;

        static bool Possible(Job job)
        {
            var spots = CastleSpots.Instance;
            if (spots == null) return false;
            switch (job)
            {
                case Job.Sack: return Nth(Nook.Load, 0) >= 0 && Nth(Nook.Kitchen, 0) >= 0;
                case Job.Hen: foreach (var one in FindObjectsByType<Animal>(FindObjectsSortMode.None)) if (one.Kind == Beast.Hen && (one.transform.position - Instance.player.position).sqrMagnitude < 90 * 90) return true; return false;
                case Job.Iron: return Nth(Nook.Forge, 0) >= 0;
                case Job.Recruits: return Straw() != null;
                case Job.Child: return Lost() != null && Nth(Nook.Hide, 0) >= 0;
                case Job.Wood: return Nth(Nook.Wood, 0) >= 0;
                case Job.Water: return Nth(Nook.Well, 0) >= 0 && Nth(Nook.Forge, 0) >= 0;
                case Job.Watch: return Nth(Nook.Watch, 0) >= 0;
                case Job.Stone: return Nth(Nook.Load, 0) >= 0 && Nth(Nook.Mend, 0) >= 0;
                case Job.Noise: return Nth(Nook.Hide, 0) >= 0;
                default: return true;
            }
        }

        /// Who asks, and how.
        static (string[], string) Asked(Job job)
        {
            if (job >= Job.Bell) return (Instance.AskersAbroad(job), AsksAbroad(job));
            switch (job)
            {
                case Job.Sack: return (new[] { "Baker", "Cook" }, Any("The flour stands before the stores, and my back is broken. Would you, Captain?", "No flour, no bread, no soldiers. It is over there, before the stores."));
                case Job.Hen: return (new[] { "Hen wife" }, Any("Bertha is out again! The fat one. Captain, you have long arms!", "One of my hens has seen the fog and lost her mind. Help me catch her!"));
                case Job.Iron: return (new[] { "Smith" }, Any("My boy has burnt his hand. Hold the iron for me, it takes ten blows.", "Two hands are not enough for this one. Hold the tongs, Captain?"));
                case Job.Recruits: return (new[] { "Gatekeeper", "Carter", "Falconer" }, Any("The new boys have never seen a proper blow. Show them, on the straw man!", "They hold a sword like a spoon. Would you strike the straw man for them?"));
                case Job.Lamps: return (new[] { "Lamplighter", "Steward", "Old servant" }, Any("The wind has eaten three lamps. I do not like the dark places, not this night.", "Three lamps are out, Captain. My eyes are too old to go there alone."));
                case Job.Child: return (new[] { "Washerwoman", "Mason's wife", "Dyer" }, Any("Have you seen my little one? She hides, and she does not answer!", "One of the children is missing. Please, Captain, look behind the houses."));
                case Job.Wood: return (new[] { "Woodcutter" }, Any("Six logs, Captain, then I believe all the stories about you.", "My arms are dead. Six logs, and the kitchen is warm tonight."));
                case Job.Horse: return (new[] { "Stablemaster", "Stable boy", "Groom" }, Any("One of them is shaking all over. He knows you. Go slowly, and stroke him.", "The brown one has heard something. He lets nobody near. Perhaps you?"));
                case Job.Noise: return (new[] { "Laundress", "Maid", "Kitchen maid", "Rope maker" }, Any("There is something behind the houses. It scratches. I am not going there!", "I heard it breathe, Captain. Down there, where it is dark. Would you look?"));
                case Job.Letter: return (new[] { "Priest", "Steward", "Chancellor" }, Any("A letter that must not go through many hands. Yours will do.", "Would you take this along on your way? It is only a few words."));
                case Job.Soup: return (new[] { "Cook" }, Any("Captain! Taste this, and be honest. Not too honest.", "Something is missing in it, and I do not know what. Here, try."));
                case Job.Water: return (new[] { "Smith's boy", "Smith" }, Any("The trough is empty, and the iron is hot. A bucket from the well, quickly!", "I need water for the forge. The well is not far."));
                case Job.Watch: return (new[] { "Gatekeeper", "Carter", "Porter" }, Any("The man on watch has not eaten since noon. Would you stand there for a moment?", "Take his place for a little while, Captain. The soup is getting cold."));
                case Job.Stone: return (new[] { "Wall mason", "Mason" }, Any("One more stone for the wall before midnight. They lie beside the baggage.", "The gap in the wall lets the fog in, and not only the fog. Bring me a stone?"));
                default: return (new[] { "Lisbeth", "Wendel", "Jost" }, Any("Tell us about the monsters! Only a small one!", "Is it true that you have cut one in half? Tell us!"));
            }
        }

        static string Any(params string[] words) => words[Random.Range(0, words.Length)];

        /// He sees the commander, waves, and asks.
        void Call(Offer offer, float now)
        {
            var who = offer.who;
            if (who == null) { offers.Remove(offer); return; }
            if (who.Acting) return;
            if (!who.isActiveAndEnabled) return;
            Vector3 to = Walker.Flat(player.position - who.Position);
            float away = to.magnitude;
            if (away < 9 && now > offer.callAt)
            {
                offer.callAt = now + Random.Range(14f, 24f);
                who.Figure.LookAt(player.position + Vector3.up * 0.6f);
                who.Wait(9);
                if (who.Arrived) { who.Face(to); if (who.Figure.Holds == Held.None) who.Play(Random.value < 0.6f ? Gesture.Wave : Gesture.Beckon); }
                Speech.Say(who.Called, who.Position + Vector3.up * 1.6f, offer.greeted ? "Captain?" : offer.asks, 0.6f);
                offer.greeted = true;
            }
            if (away < 3.5f && !who.Arrived) { who.Wait(4); who.Face(to); }
            if (away > 3.2f || Vector3.Dot(player.forward, -to) < 0.3f * away) return;
            if (!Prompts.Offer(Tell(Words(offer.job)), -1, 1.5f) || !Controls.Down(Act.Use)) return;
            offers.Remove(offer);
            mine = offer;
            joined = false;
            held = 0;
            aimAt = 0;
            choreUntil = now + (this.away ? 130 : 170);
            skill = 0.7f;
            who.Acting = true;
            who.Face(to);
            who.Play(Gesture.Nod);
            chore = Do(offer);
        }

        static readonly string[] asked = { "fetch the flour", "catch the hen", "hold the iron", "show the recruits a blow", "light the lamps again", "look for the child", "chop the wood", "calm the horse", "see what is there", "take the letter", "taste the soup", "fetch water", "take over the watch", "fetch a stone", "tell them a story", "ring the bell", "light the candles", "fill the grave", "bind the wound", "swing the pick", "push the ore cart", "try his arm", "play dice", "shoot at the straw men", "carry the stones", "take the rod", "haul the net", "nail the boat", "carry the fish", "dance", "carry the flour", "fetch the water" };
        static string Words(Job job) => asked[(int)job];

        static readonly Dictionary<string, string> told = new Dictionary<string, string>();
        static bool toldTouch;
        /// The words for the use button, made only once.
        static string Tell(string words, bool hold = false)
        {
            if (toldTouch != Controls.Touch) { toldTouch = Controls.Touch; told.Clear(); }
            if (!told.TryGetValue(words, out string all)) told[words] = all = hold ? Controls.TellHold(Act.Use, words) : Controls.Tell(Act.Use, words);
            return all;
        }

        void Thank(bool well)
        {
            var one = mine;
            float now = Time.time;
            bool good = chore != null && chore.Current;
            bool his = joined;
            var deed = King.Instance != null ? King.Instance.Busy : Activity.None;
            DropChore();
            AdventureScreen.Aim("");
            if (!good) return;
            if (his)
            {
                if (!shared.Add((int)deed)) return; // once a night
                Score.Win(10 + Mathf.RoundToInt(10 * skill), "At the king's side");
                Renown.Earn(4, "At the king's side");
                return;
            }
            if (one == null) return;
            helped++;
            Deliver(one.job);
            if (one.job >= Job.Bell)
            {
                Score.Win(8 + Mathf.RoundToInt(16 * skill), skill > 0.9f ? "A master hand" : "A helping hand");
                Renown.Earn(skill > 0.9f ? 5 : 3, skill > 0.9f ? "A master hand" : "A helping hand");
                offerAt = now + Random.Range(3f, 8f);
                remindAt = now + 6;
                return;
            }
            Score.Win(6 + Random.Range(0, 5) + Mathf.Min(6, helped * 2), "A helping hand");
            Renown.Earn(3, "A helping hand");
            offerAt = now + Random.Range(15f, 40f);
            if (Random.value > 0.3f) return;
            if (Random.value < 0.5f) { Arsenal.Instance?.Give(5, 1); CommandScreen.Say("A small gift: five arrows and a charge of powder."); }
            else { if (Commander.Instance.TryGetComponent<Life>(out var life)) life.Heal(40); CommandScreen.Say("A cup of something hot. You feel better."); }
            Sounds.Play(Noise.Chime, 0.4f);
        }

        void DropChore()
        {
            if (mine != null && mine.who != null) mine.who.Acting = false;
            if (lost != null) { lost.Acting = false; lost = null; }
            if (caught != null) { caught.Carried = false; caught = null; }
            ClearToys();
            if (Burden.Now != null) Burden.Take(Cargo.None);
            else if (chore != null && Sword.Instance != null) Sword.Instance.Drawn = true;
            chore = null;
            mine = null;
            joined = false;
        }

        // ---- Tools for the jobs

        /// The hen he has caught hangs before his eye. Everything else is held by Burden.
        void Dangle()
        {
            var eye = Ambushes.Eye;
            if (eye == null || caught == null) return;
            Vector3 at = eye.position + eye.forward * 0.62f - eye.up * (0.46f + Mathf.Sin(Time.time * 5.5f) * 0.012f) + eye.right * 0.06f;
            caught.transform.SetPositionAndRotation(at, Quaternion.Euler(0, eye.eulerAngles.y + 70, 0));
        }

        /// Where he should go now. True when he is there.
        bool There(Vector3 place, string what, float near = 2.6f, int left = -1)
        {
            float now = Time.time;
            aimed = place;
            bool there = Walker.Flat(player.position - place).sqrMagnitude < near * near;
            if (now > aimAt) { aimAt = now + 3; if (left >= 0) what = string.Format(what, left); step = what; AdventureScreen.Aim(there ? what : what + ": " + Whither(place)); }
            return there;
        }

        static bool Press(string words) => Prompts.Offer(Tell(words), -1, 2) && (Controls.Down(Act.Use) || Instance.Alone && Time.time > Instance.strikeAt);
        /// In a test play he does the jobs at the ends of the roads without anybody at the keys.
        bool Alone => works && (joined || mine != null && mine.job >= Job.Bell);
        /// Holds the button. True when it has been held long enough.
        bool Hold(string words, float seconds)
        {
            bool on = Prompts.Offer(Tell(words, true), Mathf.Clamp01(held / seconds), 2) && (Controls.Held(Act.Use) || Alone);
            held = Mathf.Max(0, held + (on ? Time.deltaTime : -Time.deltaTime * 0.5f));
            if (held < seconds) return false;
            held = 0;
            return true;
        }

        void Say(string words, float urgency = 0.7f) { if (mine == null) KingSays(words); else Speech.Say(mine.who.Called, mine.who.Position + Vector3.up * 1.6f, words, urgency); }
        static Vector3 Spot(Nook nook) => CastleSpots.Instance[CastleSpots.Instance.Nearest(nook, Instance.player.position)].at;
        static Vector3 SpotLook(Nook nook) => CastleSpots.Instance[CastleSpots.Instance.Nearest(nook, Instance.player.position)].look;
        static Threat Straw() { Threat best = null; float least = 150; foreach (var t in Threat.All) if (t.TryGetComponent<TrainingDummy>(out _)) { float d = (t.Position - Instance.player.position).magnitude; if (d < least) { least = d; best = t; } } return best; }
        static Townsman Lost() { Townsman best = null; foreach (var one in Townsman.All) if (one.InCastle && one.Child && !one.Acting && one.Does == Trade.Play && (best == null || Random.value < 0.4f)) best = one; return best; }

        Townsman lost;

        // ---- The jobs. Each is one long way of small steps; it yields true when it is done.

        static Vector3 Heap(Ware what, Nook otherwise) { var store = TownStore.Of(what); return store != null ? store.At : Spot(otherwise); }

        IEnumerator<bool> Do(Offer offer)
        {
            var who = offer.who;
            if (offer.job >= Job.Bell) return DoAbroad(who, offer.job);
            switch (offer.job)
            {
                case Job.Sack: return Bring(Cargo.Sack, Heap(Ware.Flour, Nook.Load), "pick up the flour", "To the flour", Heap(Ware.Meal, Nook.Kitchen), "put it down", "Bring it to the bakery", Any("Flour! Real flour. Tomorrow there is bread with a crust.", "You carry like a baker, Captain. That is praise."));
                case Job.Water: return Bring(Cargo.Bucket, Spot(Nook.Well), "fill the bucket", "To the well", Spot(Nook.Forge), "empty the bucket", "Bring the water to the smithy", Any("Hear it hiss! That is a good sound.", "Half of it is on your boots, but half is enough."));
                case Job.Stone: return Bring(Cargo.Stones, Spot(Nook.Load), "take the stones", "The stones lie beside the baggage", Heap(Ware.Stone, Nook.Mend), "set them down", "To the gap in the wall", Any("That one fits as if it had been waiting for it.", "Another hand's breadth higher. They will have to jump now."));
                case Job.Letter: return Letter(who);
                case Job.Hen: return Hen(who);
                case Job.Iron: return Iron(who);
                case Job.Recruits: return Recruits(who);
                case Job.Lamps: return Lamps(who);
                case Job.Child: return Child(who);
                case Job.Wood: return Wood(who);
                case Job.Horse: return Calm(who);
                case Job.Noise: return Scratching(who);
                case Job.Watch: return Watch(who);
                case Job.Soup: return Soup(who);
                default: return Tale(who);
            }
        }

        IEnumerator<bool> Bring(Cargo what, Vector3 from, string take, string first, Vector3 to, string give, string second, string thanks)
        {
            Vector3 place = mine.who.Position;
            while (!There(from, first) || !Press(take)) yield return false;
            Burden.Take(what);
            aimAt = 0;
            mine.who.GoTo(to + Walker.Flat(place - to).normalized * 1.6f, 1.6f); // he comes along and waits there
            while (!There(to, second) || !Press(give)) yield return false;
            Burden.Take(Cargo.None); // he puts it down at its place
            Sounds.Play(what == Cargo.Bucket ? Noise.Release : Noise.WoodHit, to, 0.7f);
            mine.who.Face(player.position - mine.who.Position);
            mine.who.Play(what == Cargo.Sack ? Gesture.Clap : Gesture.Nod);
            Say(thanks);
            yield return true;
        }

        IEnumerator<bool> Letter(Townsman from)
        {
            Townsman to = null;
            int many = 0;
            foreach (var one in Townsman.All) if (one.InCastle && one != from && !one.Child && !one.Asleep && !one.Acting && one.Title != "Rider" && (one.Position - from.Position).sqrMagnitude > 400 && Random.Range(0, ++many) == 0) to = one;
            if (to == null) yield break;
            from.Play(Gesture.Give);
            Burden.Take(Cargo.Letter);
            Say("It is for the " + to.Title.ToLower() + ".");
            string name = "Bring the letter to the " + to.Title.ToLower();
            while (!There(to.Position, name, 3) || !Press("hand over the letter")) yield return false;
            to.Face(player.position - to.Position);
            Burden.Give(to.Figure, Held.None);
            Sounds.Play(Noise.Rustle, to.Position + Vector3.up, 0.5f);
            Speech.Say(to.Called, to.Position + Vector3.up * 1.6f, Any("From him? After all these years... Thank you, Captain.", "Ah. So it is true. No, no answer. Not yet.", "He writes that I should buy candles. For this he sends the captain!", "It is a poem. A bad one. Do not tell anybody.", "My sister is alive! She is alive, Captain!"), 0.8f);
            float until = Time.time + 2;
            while (Time.time < until) yield return false;
            yield return true;
        }

        IEnumerator<bool> Hen(Townsman who)
        {
            Animal hen = null;
            float least = 1e9f;
            foreach (var one in FindObjectsByType<Animal>(FindObjectsSortMode.None)) if (one.Kind == Beast.Hen) { float d = (one.transform.position - player.position).sqrMagnitude; if (d < least) { least = d; hen = one; } }
            if (hen == null) yield break;
            int tries = 0;
            hen.Bolt(who.Position, 11);
            while (true)
            {
                Vector3 to = Walker.Flat(hen.transform.position - player.position);
                There(hen.transform.position, "Catch the hen", 1);
                if (to.sqrMagnitude < 2.1f * 2.1f && Vector3.Dot(to, player.forward) > 0 && Press("grab her"))
                {
                    if (to.sqrMagnitude < 1.75f * 1.75f && Random.value < 0.35f + tries * 0.2f) break;
                    tries++;
                    Sounds.Play(Noise.Rustle, hen.transform.position, 1);
                    hen.Bolt(player.position, 7);
                    if (tries == 1) Say(Any("Oh! Almost!", "From the side, Captain, from the side!"));
                }
                yield return false;
            }
            caught = hen;
            hen.Carried = true;
            if (Sword.Instance != null) Sword.Instance.Drawn = false;
            Sounds.Play(Noise.Rustle, 1);
            aimAt = 0;
            while (!There(who.Position, "Bring her back to the hen wife", 3) || !Press("give her back")) yield return false;
            Vector3 down = who.Position + Walker.Flat(player.position - who.Position).normalized * 0.8f;
            hen.transform.position = Creature.OnGround(down, 2, out var ground) ? ground : down;
            hen.Carried = false;
            caught = null;
            who.Play(Gesture.Clap);
            Say(Any("Bertha! You bad, bad girl. An egg for you, Captain. For you, not for her.", "She likes you. She pecks only those whom she likes."));
            yield return true;
        }

        IEnumerator<bool> Iron(Townsman smith)
        {
            Vector3 place = Spot(Nook.Forge), anvil = SpotLook(Nook.Forge);
            smith.GoTo(anvil + Walker.Flat(anvil - place).normalized * 0.85f, 1.4f);
            while (!There(place, "Hold the iron on the anvil", 2)) yield return false;
            smith.Face(anvil - smith.Position);
            smith.Hold(Held.Hammer);
            Burden.Take(Cargo.Tongs);
            int blows = 0;
            float next = 0;
            bool told = false;
            while (blows < 10)
            {
                bool on = Prompts.Offer(Tell("hold the iron still", true), blows / 10f, 2) && Controls.Held(Act.Use) && There(place, "Hold the iron on the anvil", 2);
                if (!on) { if (blows > 0 && !told) { told = true; Say(Any("Still! Hold it still!", "Do not let go now, it is getting cold!")); } next = Mathf.Max(next, Time.time + 0.5f); if (blows > 0) smith.Figure.Rest(); yield return false; continue; }
                if (next == 0) next = Time.time + 0.6f;
                if (Time.time >= next)
                {
                    smith.Play(Gesture.Hammer);
                    next = Time.time + Random.Range(0.95f, 1.25f);
                    blows++;
                    Sounds.Play(Noise.SteelHit, anvil + Vector3.up * 0.8f, 0.9f);
                    if (Volley.Instance != null) for (int i = 0; i < 3; i++) Volley.Instance.Smoke(anvil + Vector3.up * 0.95f, Random.insideUnitSphere * 1.6f + Vector3.up, 0.3f, 0.035f, new Color(1, 0.6f, 0.2f, 0.9f));
                    if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(0.5f, 0, 0));
                }
                yield return false;
            }
            smith.Hold(Held.None);
            Say(Any("That is a blade. And you still have both eyebrows!", "Good hands. If the king ever throws you out, come to me."));
            yield return true;
        }

        IEnumerator<bool> Recruits(Townsman who)
        {
            var straw = Straw();
            if (straw == null) yield break;
            Vector3 beside = straw.Position + Vector3.Cross(Vector3.up, Walker.Flat(straw.Position - who.Position).normalized) * 3;
            if (Creature.OnGround(beside, 3, out var ground)) who.GoTo(ground, 2);
            int hits = 0;
            float before = straw.Health;
            var words = new[] { "See the feet? The feet!", "From the shoulder, not from the wrist!", "Now you know why he is the captain." };
            while (hits < 3) // he falls after a few
            {
                There(straw.Position, "Strike the straw man, {0} more", 4, 3 - hits);
                if (straw.Health < before - 0.1f) { hits++; aimAt = 0; Say(words[hits - 1], 0.5f); if (who.Arrived) who.Face(straw.Position - who.Position); }
                before = straw.Health;
                yield return false;
            }
            who.Play(Gesture.Clap);
            Say(Any("Did you watch, boys? Tomorrow each of you does that a hundred times.", "And the straw man has not even been rude to you."));
            yield return true;
        }

        IEnumerator<bool> Lamps(Townsman who)
        {
            var places = new List<Vector3>();
            var spots = CastleSpots.Instance;
            for (int i = 0; i < 60 && places.Count < 3; i++)
            {
                int walk = spots.Some(Nook.Walk, player.position, 8, 75);
                if (walk < 0 || !NightLights.Nearest(spots[walk].at, 14, out var lamp) || !Creature.OnGround(new Vector3(lamp.x, spots[walk].at.y, lamp.z), 3, out var foot) || places.Exists(p => (p - foot).sqrMagnitude < 144)) continue;
                places.Add(foot);
                NightLights.Snuff(lamp, 7, 170);
            }
            if (places.Count == 0) yield break;
            int lit = 0;
            foreach (var place in places)
            {
                aimAt = 0;
                held = 0;
                while (!There(place, "Light the lamp, {0} left", 3.2f, places.Count - lit) || !Hold("light the lamp", 2)) yield return false;
                NightLights.Relight(place, 9);
                Sounds.Play(Noise.FireUp, place + Vector3.up * 2, 0.8f);
                lit++;
                if (lit == 2 && Random.value < 0.4f) Sounds.Play(Noise.Whisper, player.position - player.forward * 6, 0.6f);
            }
            Speech.Say(who.Called, player.position, Any("All three burn again. I can breathe.", "Light! Now the shadows are where they belong."), 0.7f);
            yield return true;
        }

        IEnumerator<bool> Child(Townsman mother)
        {
            lost = Lost();
            var spots = CastleSpots.Instance;
            int hide = spots.Some(Nook.Hide, player.position, 22, 85);
            if (hide < 0) hide = spots.Some(Nook.Hide, player.position, 5, 200);
            if (lost == null || hide < 0) { lost = null; yield break; }
            var child = lost;
            child.Acting = true;
            child.Warp(spots[hide].at, spots.Way(hide));
            child.Figure.Work(Gesture.Cower);
            Say("She likes to hide behind the houses. " + (child.Woman ? "" : "Or he, I mean. ") + child.Title + "! " + child.Title + "!");
            float sob = 0;
            aimAt = Time.time + 3;
            while (true)
            {
                Vector3 at = aimed = child.Position;
                float away = Walker.Flat(at - player.position).magnitude;
                if (Time.time > sob) { sob = Time.time + Random.Range(3.5f, 7f); Sounds.Play(Noise.Sob, at + Vector3.up * 0.7f, 1.3f); }
                if (Time.time > aimAt) { aimAt = Time.time + 6; AdventureScreen.Aim(away > 30 ? "Look for the child: " + Whither(at) : "Somebody is crying near here"); }
                if (away < 2.6f && Press("take the child by the hand")) break;
                yield return false;
            }
            child.Figure.Rest();
            Speech.Say(child.Called, child.Position + Vector3.up, Any("I only wanted to see the light in the fog. It was so pretty.", "I was not afraid! Only a little.", "It called me, Captain. It knew my name."), 0.8f);
            aimAt = Time.time + 2;
            float follow = 0;
            while (!There(mother.Position, "Bring the child back", 4) || (child.Position - mother.Position).sqrMagnitude > 49)
            {
                if (Time.time > follow)
                {
                    follow = Time.time + 0.3f;
                    Vector3 to = Walker.Flat(player.position - child.Position);
                    if (to.sqrMagnitude > 3) { if (Creature.OnGround(player.position + Vector3.down - to.normalized * 1.1f, 2, out var near)) child.GoTo(near, Mathf.Clamp(to.magnitude * 0.9f, 1.4f, 3.4f)); }
                    else if (child.Arrived) child.Face(to);
                }
                yield return false;
            }
            child.GoTo(mother.Position + Walker.Flat(child.Position - mother.Position).normalized * 0.7f, 2.8f);
            mother.Face(child.Position - mother.Position);
            mother.Play(Gesture.Take);
            Say(Any("There you are! Never, never do that again! Thank you, Captain. Thank you.", "Oh, you little... Come here. God bless you, Captain."), 0.9f);
            float until = Time.time + 2.5f;
            while (Time.time < until) yield return false;
            yield return true;
        }

        IEnumerator<bool> Wood(Townsman who)
        {
            Vector3 place = Spot(Nook.Wood), block = SpotLook(Nook.Wood);
            who.GoTo(place + Vector3.Cross(Vector3.up, Walker.Flat(place - block).normalized) * 1.6f, 1.4f);
            return Blows(who, new PlaceSpots.Spot { at = place, look = block + Vector3.up * 0.6f }, Cargo.Axe, 6, 1.3f, "Split the wood, {0} logs", "strike when the axe is up", Noise.WoodHit, new[] { "It is stuck. Again!", "That one has a knot. Wait until the axe is up!" }, Any("Clean as cheese! I believe the stories now.", "Six logs. And your thumbs are all there. Well done."));
        }

        IEnumerator<bool> Calm(Townsman who)
        {
            Horse horse = null;
            float least = 1e9f;
            foreach (var one in FindObjectsByType<Horse>(FindObjectsSortMode.None)) { float d = (one.transform.position - who.Position).sqrMagnitude; if (d < least && one.GetComponentInParent<Guard>() == null) { least = d; horse = one; } }
            if (horse == null) yield break;
            var at = horse.transform.position;
            float neigh = 0;
            Vector3 was = player.position;
            float pace = 0;
            while (true)
            {
                bool near = There(at, "Go slowly to the horse", 2.3f);
                pace = Mathf.Lerp(pace, Walker.Flat(player.position - was).magnitude / Mathf.Max(0.001f, Time.deltaTime), 1 - Mathf.Exp(-4 * Time.deltaTime));
                was = player.position;
                bool wild = pace > 3.6f && (player.position - at).sqrMagnitude < 64;
                if (Time.time > neigh) { neigh = Time.time + Random.Range(3f, 6f) * (held > 0 ? 3 : 1); horse.Scare(held > 1 ? 0.3f : 2); if (held < 1) Sounds.Play(Noise.HorseCall, at + Vector3.up * 1.8f, 0.7f); }
                if (wild) { horse.Scare(4); held = 0; if (Time.time > aimAt - 2) { aimAt = Time.time + 4; Say(Any("Slowly! Slowly, Captain!", "Not so fast, he is afraid of your boots!"), 0.6f); } }
                if (near && Hold("stroke the horse", 4.5f)) break;
                yield return false;
            }
            Sounds.Play(Noise.Breath, at + Vector3.up * 1.6f, 0.7f);
            who.Play(Gesture.Nod);
            Say(Any("Look, he leans on you. He does that with nobody.", "There. Whatever he has heard, it is gone now. I hope."));
            yield return true;
        }

        /// Something scratches in the dark. Mostly it is nothing.
        IEnumerator<bool> Scratching(Townsman who)
        {
            var spots = CastleSpots.Instance;
            int hide = spots.Some(Nook.Hide, who.Position, 10, 70);
            if (hide < 0) yield break;
            Vector3 place = spots[hide].at;
            float r = Random.value, next = 0;
            while (!There(place, "Something scratches in the dark", 5.5f)) { if (Time.time > next) { next = Time.time + Random.Range(2.5f, 5f); Sounds.Play(Random.value < 0.5f ? Noise.Scrape : Noise.Rustle, place + Vector3.up * 0.4f, 1.1f); } yield return false; }
            if (r < 0.34f + Hard * 0.25f && !Raided)
            {
                var band = new Band { sprung = true, patience = 3, later = 1 };
                var one = Ambushes.Instance.Raider(Kind.Thief, place, player.position, band);
                if (one == null) { yield return true; yield break; }
                Sounds.Play(Noise.ThiefCall, place, 1.4f);
                AdventureScreen.Aim("It was not the cat");
                while (one.Raids) yield return false;
                Speech.Say(who.Called, player.position, "So it was there! And I have slept behind that wall for a week!", 0.8f);
            }
            else if (r < 0.7f)
            {
                while (!There(place, "Look behind it", 2.4f) || !Hold("look closely", 1.6f)) yield return false;
                Speech.Say(who.Called, player.position, Any("A cat? All this for a cat?", "Only the shutter? Do not tell anybody that I screamed.", "A hedgehog. I have been afraid of a hedgehog."), 0.7f);
            }
            else
            {
                while (!There(place, "Something glitters there", 2.4f) || !Hold("dig it out", 2.4f)) yield return false;
                Sounds.Play(Noise.ChestOpen, place, 0.8f);
                Arsenal.Instance?.Give(8, 2);
                CommandScreen.Say("A forgotten box: arrows and powder, still dry.");
            }
            yield return true;
        }

        IEnumerator<bool> Watch(Townsman who)
        {
            var spots = CastleSpots.Instance;
            int post = spots.Some(Nook.Watch, player.position, 6, 80);
            if (post < 0) yield break;
            Vector3 place = spots[post].at;
            while (!There(place, "Take over the watch", 2.2f)) yield return false;
            float stood = 0, sound = 8;
            AdventureScreen.Aim("Keep watch here for a while");
            while (stood < 25)
            {
                bool there = Walker.Flat(player.position - place).sqrMagnitude < 9;
                if (there) stood += Time.deltaTime; else There(place, "Go back to the post", 3);
                Prompts.Offer("On watch", stood / 25, 0.5f);
                if (stood > sound) { sound += Random.Range(5f, 9f); float r = Random.value; Sounds.Play(r < 0.3f ? Noise.Owl : r < 0.55f ? Noise.FarCall : r < 0.8f ? Noise.TwigSnap : Noise.Whisper, place + spots.Way(post) * 25 + Vector3.up * 2, 1); }
                yield return false;
            }
            Speech.Say("Gate guard", place + Vector3.up, Any("I am back, Captain. There was even meat in it. Anything out there?", "Thank you, Captain. Now I can feel my toes again."), 0.8f);
            yield return true;
        }

        IEnumerator<bool> Soup(Townsman cook)
        {
            cook.Play(Gesture.Give);
            Sounds.Play(Noise.Breath, 0.4f);
            float until = Time.time + 1.6f;
            while (Time.time < until) yield return false;
            if (Commander.Instance.TryGetComponent<Life>(out var life)) life.Heal(life.Full);
            CommandScreen.Say(Any("Turnip, smoke, and something that you do not want to know.", "Too much salt. It is wonderful.", "It tastes like home, a long time ago."));
            until = Time.time + 2.4f;
            while (Time.time < until) yield return false;
            Say(Any("I see it in your face. More garlic!", "You have finished the ladle! That is an answer.", "Good? Then the men get it too."));
            yield return true;
        }

        IEnumerator<bool> Tale(Townsman child)
        {
            var words = Random.value < 0.5f ? new[] { "It had arms as long as this gate, and it stood behind a tree and pretended to be one.", "And then somebody's horse sneezed.", "It was more afraid of us than we of it. Well. Nearly." }
                : new[] { "There was a light in the fog, and it wanted us to follow it.", "But the king said: my lamp burns warm, and yours burns cold.", "So we stayed on the road, and that is why I can tell you this." };
            foreach (string line in words)
            {
                CommandScreen.Say(line);
                float until = Time.time + 4.2f;
                while (Time.time < until)
                {
                    if ((player.position - child.Position).sqrMagnitude > 60) yield break;
                    child.Face(player.position - child.Position);
                    yield return false;
                }
                child.Play(Random.value < 0.5f ? Gesture.Clap : Gesture.Cower);
            }
            child.Play(Gesture.Cheer);
            Say(Any("Again! Again!", "I will not sleep at all tonight! Thank you!"));
            yield return true;
        }
    }
}
