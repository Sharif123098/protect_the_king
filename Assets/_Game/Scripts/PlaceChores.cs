using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What the commander can do where a road ends, once the king has done his errand there: the same kind of small favours as at home, but other ones at every place, and never all of them in one night.
    /// Nothing of this holds the king back: whoever speaks to him rides home.
    public sealed partial class CastleLife
    {
        static readonly (Job job, Goal place, Activity deed, string[] who)[] abroad =
        {
            (Job.Bell, Goal.Abbey, Activity.Bell, new[] { "Brother Till" }), (Job.Candles, Goal.Abbey, Activity.Candle, new[] { "Brother Anselm" }), (Job.Grave, Goal.Abbey, Activity.Grave, new[] { "Grave digger" }),
            (Job.Dress, Goal.Abbey, Activity.Dress, new[] { "Pilgrim" }),
            (Job.Vein, Goal.Mine, Activity.Vein, new[] { "Hewer" }), (Job.Rails, Goal.Mine, Activity.Rails, new[] { "Miner's boy", "Miner's wife" }), (Job.Wrestle, Goal.Mine, Activity.Table, new[] { "Miner" }), (Job.Dice, Goal.Mine, Activity.Table, new[] { "Old miner" }),
            (Job.Shoot, Goal.Fort, Activity.Straw, new[] { "Lookout" }), (Job.Wall, Goal.Fort, Activity.Gap, new[] { "Quartermaster" }), (Job.Dress, Goal.Fort, Activity.Dress, new[] { "Tired watchman" }), (Job.Dice, Goal.Fort, Activity.Table, new[] { "Old soldier" }),
            (Job.Wrestle, Goal.Fort, Activity.Table, new[] { "Groom" }),
            (Job.Fish, Goal.Harbour, Activity.Angle, new[] { "Skipper" }), (Job.Net, Goal.Harbour, Activity.Net, new[] { "Net maker" }), (Job.Boat, Goal.Harbour, Activity.Boat, new[] { "Boat builder" }), (Job.Catch, Goal.Harbour, Activity.Stock, new[] { "Fishwife", "Fisherman" }),
            (Job.Dance, Goal.Village, Activity.Dance, new[] { "Widow" }), (Job.Dice, Goal.Village, Activity.Table, new[] { "Innkeeper" }), (Job.Flour, Goal.Village, Activity.Stock, new[] { "Baker" }), (Job.Broth, Goal.Village, Activity.Pail, new[] { "Village cook" }),
            (Job.Wrestle, Goal.Village, Activity.Table, new[] { "Miller" }),
        };

        PlaceSpots here; // while the errand is done and nobody rides home yet
        bool away;
        float remindAt, strikeAt, gauge;
        int misses;
        float skill; // of what he does now, 0 to 1
        readonly List<GameObject> toys = new List<GameObject>(); // dice, lines: gone when the job is over

        /// The errand is done and they have not left yet.
        static bool Lingers => Campaign.Travels && Story.Healed && !Story.Plays && !Game.Homeward && !Journey.Over && !Curtain.Covers;

        void Away(float now)
        {
            if (!Lingers)
            {
                if (away) { away = false; EndRing(); DropChore(); offers.Clear(); here = null; }
                else Rests(now);
                return;
            }
            if (!away)
            {
                away = true;
                here = PlaceSpots.Of(Campaign.Goal);
                BeginChores();
                remindAt = now + 45;
            }
            if (here == null) return;
            Dancing(now);
            WithKing(now);
            Chores(now);
            if (chore != null || now < remindAt) return;
            remindAt = now + 40;
            var king = King.Instance;
            if ((king.Position - player.position).sqrMagnitude > 64) AdventureScreen.Aim("Speak to the king to ride home. He is " + Whither(king.Position));
        }

        /// Three of what there is to do at this place; the others wait for another night.
        void BagFor(Goal goal)
        {
            bag.Clear();
            var tables = 0;
            foreach (var one in abroad)
            {
                if (one.place != goal || !here.Has(one.deed)) continue;
                if (one.deed == Activity.Table && tables++ > 0 && Random.value < 0.5f) { bag.RemoveAll(j => j == Job.Dice || j == Job.Wrestle); tables = 1; } // one table: one of the two games
                else if (one.deed == Activity.Table && tables > 1) { tables = 1; continue; }
                bag.Insert(Random.Range(0, bag.Count + 1), one.job);
            }
        }

        static Goal Where => Instance.here != null ? Instance.here.Goal : (Goal)(-1);

        string[] AskersAbroad(Job job) { foreach (var one in abroad) if (one.job == job && one.place == Where) return one.who; return new string[0]; }

        static string AsksAbroad(Job job)
        {
            switch (job)
            {
                case Job.Bell: return Any("It wants to be rung by hand tonight, and my arms are done. Would you take the rope, Captain?", "Five good pulls, so that they hear it down in the valley. Will you?");
                case Job.Candles: return Any("Every light here stands for somebody. Would you light them with me, Captain? Slowly, the wind is greedy.", "The candles have waited as long as we have. Take the taper, and do not run.");
                case Job.Grave: return Any("This one should have been closed before dark. Help me, Captain, I do not like how it looks at me.", "Take the spade for a moment? The earth is heavy, and it has moved. Twice.");
                case Job.Dress: return Any("It is only a scratch, Captain. It only bleeds a lot. Could you?", "I cannot bind it with one hand. Would you help me?");
                case Job.Vein: return Any("There is silver behind this. Strike when the pick is high, not before, not after!", "Hold my pick for a moment, Captain, and see what we do all day.");
                case Job.Rails: return Any("The cart has to go up to the gate. It rolls back when you let go!", "Push the ore up for us, Captain? I am too small for it.");
                case Job.Wrestle: return Any("Eleven men have tried tonight. You are the twelfth. Your arm, Captain!", "They say you hold a gate alone. Then hold this arm.");
                case Job.Dice: return Any("One throw, Captain. Best of three. The bones have been kind to me all night.", "Sit down with an old man. Two dice each, and nobody tells the king.");
                case Job.Shoot: return Any("Three into the straw, from the line there. I have done it with one eye.", "Show the boys how one shoots, Captain. Three hits. From the line, not from the end of your nose.");
                case Job.Wall: return Any("There is a hole in my wall, and stones beside the stores. You see what I mean, Captain.", "Whatever comes tonight comes through that gap. Bring me stones?");
                case Job.Fish: return Any("They bite tonight, now that there is light. Take the rod, Captain. Patience, that is all of it.", "You look like somebody who has never caught a fish. Prove me wrong.");
                case Job.Net: return Any("The net is full and I am alone. Pull with the waves, Captain, not against them!", "Help me haul it in. When the water comes, we pull.");
                case Job.Boat: return Any("Five nails, and she floats again. I hold the plank, you strike.", "Take the hammer, Captain. My hands shake since that night.");
                case Job.Catch: return Any("Those fish will not walk to the barrels. A strong back, Captain?", "The box stands at the water, the salt stands up there. And I stand here.");
                case Job.Dance: return Any("You have two feet, Captain. The girl lives, and nobody sits tonight!", "Dance with us! Follow the drum. If you can hold a sword you can hold a step.");
                case Job.Flour: return Any("I bake for everybody tonight, but the sack weighs more than I do. Captain?", "Flour, Captain! It stands there, and the bread is here. In a manner of speaking.");
                default: return Any("Soup for a whole village, and no water! The well is there, Captain.", "A bucket of water, and you eat first. That is a promise.");
            }
        }

        PlaceSpots.Spot At_(Activity deed, int which = 0) { int i = here.Find(deed, which); return i >= 0 ? here[i] : here[here.Find(deed)]; }

        IEnumerator<bool> DoAbroad(Townsman who, Job job)
        {
            gauge = 0; misses = 0; skill = 0.7f; strikeAt = 0;
            switch (job)
            {
                case Job.Bell: return Bell(who, At_(Activity.Bell));
                case Job.Candles: return Votives(who);
                case Job.Grave: return Grave(who, At_(Activity.Grave));
                case Job.Dress: return Bind(who, At_(Activity.Dress));
                case Job.Vein: return Blows(who, At_(Activity.Vein), Cargo.Pick, 6, 1.5f, "Strike the vein, {0} more", "strike", Noise.SteelHit, new[] { "Too early! Let it come up first!", "That was the mountain, not the silver." }, Any("Look at that! It shines! Not much. But it shines.", "Good. If the king ever has no more use for you, we have."));
                case Job.Boat: return Blows(who, At_(Activity.Boat), Cargo.Hammer, 5, 1.25f, "Nail the plank, {0} nails left", "strike the nail", Noise.WoodHit, new[] { "That was my thumb. Nearly.", "It is crooked. Never mind. The next one." }, Any("She will carry us again. I will name a plank after you.", "Listen, that is how sound wood answers. Thank you, Captain."));
                case Job.Rails: return Rails(who, At_(Activity.Rails));
                case Job.Wrestle: return Wrestle(who, At_(Activity.Table));
                case Job.Dice: return Dice(who, At_(Activity.Table));
                case Job.Shoot: return Shoot(who, At_(Activity.Straw));
                case Job.Wall: return Bring(Cargo.Stones, At_(Activity.Stock).at, "take the stones", "The stones lie beside the stores", At_(Activity.Gap).at, "set them down", "To the gap in the wall", Any("One less hole for them. Thank you, Captain.", "That will hold longer than I will."));
                case Job.Catch: return Bring(Cargo.Fish, At_(Activity.Stock).at, "lift the box", "The box stands at the water", At_(Activity.Stock).aside, "set it down", "Bring the fish to the barrels", Any("Fresh as the morning, and heavier. Thank you, Captain.", "Salt on them, and we eat until spring."));
                case Job.Flour: return Bring(Cargo.Sack, At_(Activity.Stock).at, "lift the sack", "The sack stands there", At_(Activity.Stock).aside, "set it down", "Bring the flour to the baker", Any("Now it will be bread! The first loaf is for the little one, the second for you.", "You have flour in your beard, Captain. It suits you."));
                case Job.Broth: return Bring(Cargo.Bucket, At_(Activity.Pail).at, "fill the bucket", "To the well", At_(Activity.Pail).aside, "empty the bucket", "Bring the water to the pot", Any("Now it is soup again and not porridge. Sit, eat!", "Every drop. You could have been a decent cook, Captain."));
                case Job.Fish: return Fishing(who, At_(Activity.Angle));
                case Job.Net: return Haul(who, At_(Activity.Net));
                default: return Steps(who, At_(Activity.Dance));
            }
        }

        // ---- Tools for what needs a steady hand

        const float Good = 0.78f; // so full a gauge has to be

        /// Whoever looks the king in the face speaks to him; only then is what he does here less important.
        float Rank
        {
            get
            {
                var king = King.Instance;
                if (king == null) return 6;
                Vector3 to = Walker.Flat(king.Position - player.position);
                return to.sqrMagnitude < 14 && Vector3.Dot(to.normalized, Walker.Flat(player.forward).normalized) > 0.92f ? 2 : 6;
            }
        }

        /// A gauge that fills and empties. Pressed while it is nearly full it counts: 1, otherwise -1, and 0 while nothing has happened.
        int Gauge(string words, float seconds)
        {
            gauge += Time.deltaTime / seconds;
            float full = Mathf.PingPong(gauge, 1), now = Time.time;
            full = full * full * (3 - 2 * full);
            if (Burden.Now != null) Burden.Now.Lift = now < strikeAt ? 0 : full;
            bool on = Prompts.Offer(Tell(words), full, Rank);
            if (now < strikeAt || !(on && Controls.Down(Act.Use) || works && full > 0.96f)) return 0;
            strikeAt = now + 0.5f;
            gauge = 0;
            if (Burden.Now != null) Burden.Now.Strike();
            if (full >= Good) return 1;
            misses++;
            return -1;
        }

        /// Seconds in which nothing is asked of him.
        static IEnumerable<bool> Pause(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return false; }

        void Sparks(Vector3 at, int many, Color colour) { if (Volley.Instance != null) for (int i = 0; i < many; i++) Volley.Instance.Smoke(at, Random.insideUnitSphere * 1.5f + Vector3.up, 0.32f, 0.035f, colour); }

        /// Puts somebody beside the thing they work on, and lets him look at it.
        static void Beside(Townsman who, Vector3 at, Vector3 look, float right, float back)
        {
            Vector3 way = Walker.Flat(look - at).normalized, side = new Vector3(way.z, 0, -way.x);
            if (Creature.OnGround(at + side * right - way * back, 1.5f, out var place)) who.GoTo(place, 1.5f);
        }

        // ---- What there is to do

        IEnumerator<bool> Blows(Townsman who, PlaceSpots.Spot spot, Cargo tool, int many, float beat, string aim, string word, Noise noise, string[] missed, string thanks)
        {
            Burden.Take(tool);
            if (who != null) Beside(who, spot.at, spot.look, 1.5f, 0.3f);
            int left = many;
            while (left > 0)
            {
                if (!There(spot.at, aim, 2, left)) { yield return false; continue; }
                if (who != null && who.Arrived) who.Face(spot.look - who.Position);
                int hit = Gauge(word, beat * Mathf.Lerp(0.72f, 1, left / (float)many));
                if (hit != 0) foreach (bool one in Pause(0.09f)) yield return one;
                if (hit > 0)
                {
                    left--;
                    aimAt = 0;
                    Sounds.Play(noise, spot.look, 1);
                    Sparks(spot.look, 4, noise == Noise.SteelHit ? new Color(1, 0.75f, 0.4f, 0.9f) : new Color(0.6f, 0.5f, 0.35f, 0.6f));
                    if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(1.4f, 0, Random.Range(-0.4f, 0.4f)));
                }
                else if (hit < 0) { Sounds.Play(Noise.WoodHit, spot.look, 0.5f); if (misses < 3) Say(Any(missed), 0.6f); }
                yield return false;
            }
            skill = Mathf.Clamp01(1 - misses * 0.17f);
            if (who != null) { who.Play(skill > 0.8f ? Gesture.Clap : Gesture.Nod); Say(thanks); }
            foreach (bool one in Pause(0.6f)) yield return one;
            yield return true;
        }

        IEnumerator<bool> Bell(Townsman who, PlaceSpots.Spot spot)
        {
            Beside(who, spot.at, spot.look, 1.7f, 0.6f);
            while (!There(spot.at, "Take the rope of the bell", 1.8f) || !Press("take the rope")) yield return false;
            Burden.Take(Cargo.Rope);
            var tower = Destination.Of(Goal.Abbey) as DestinationWork;
            int left = 5;
            strikeAt = Time.time + 0.4f;
            while (left > 0)
            {
                if (!There(spot.at, "Ring the bell, {0} more", 2.2f, left)) { yield return false; continue; }
                int pull = Gauge("pull when it comes up", 1.7f);
                if (pull != 0) foreach (bool one in Pause(0.35f)) yield return one;
                if (pull > 0) { left--; aimAt = 0; if (tower != null) tower.Tug(1 - left / 6f); }
                else if (pull < 0) { Sounds.Play(Noise.Scrape, spot.look + Vector3.up * 3, 0.7f); if (misses < 3) Say(Any("Wait for it! She has to come back to you.", "Not against her. With her."), 0.6f); }
                yield return false;
            }
            skill = Mathf.Clamp01(1 - misses * 0.17f);
            who.Play(Gesture.Pray);
            Say(Any("Hear that? They hear it in the valley, and those below hear it too.", "That was for all who are still outside tonight. Thank you, Captain."));
            foreach (bool one in Pause(1)) yield return one;
            yield return true;
        }

        /// From candle to candle, slowly: whoever runs carries a dead wick.
        IEnumerator<bool> Votives(Townsman who)
        {
            var taper = Burden.Take(Cargo.Taper);
            int many = 0, lit = 0;
            for (int i = 0; here.Find(Activity.Candle, i) >= 0; i++) { many++; var fire = here[here.Find(Activity.Candle, i)].thing; if (fire != null) fire.gameObject.SetActive(false); }
            Vector3 was = player.position, source = who.Position;
            float pace = 0;
            for (int i = 0; i < many; i++)
            {
                var spot = At_(Activity.Candle, i);
                aimAt = held = 0;
                while (true)
                {
                    pace = Mathf.Lerp(pace, Walker.Flat(player.position - was).magnitude / Mathf.Max(0.001f, Time.deltaTime), 1 - Mathf.Exp(-5 * Time.deltaTime));
                    was = player.position;
                    if (works) pace = 0;
                    if (taper != null && taper.Burns && pace > 3.5f) { taper.Burns = false; misses++; aimAt = 0; Sounds.Play(Noise.LightsDie, 0.5f); if (misses < 3) Say(Any("The wind! Slowly, Captain, one step after the other.", "It has gone out. Come, take a light from here."), 0.7f); }
                    if (taper != null && !taper.Burns)
                    {
                        if (There(source, "Light the taper again", 2.4f) && Hold("light the taper", 0.8f)) { taper.Burns = true; aimAt = 0; Sounds.Play(Noise.FireUp, 0.3f); }
                    }
                    else if (There(spot.at, "Light the candles, {0} left. Do not run", 2.2f, many - i) && Hold("light the candle", 1.1f)) break;
                    yield return false;
                }
                if (spot.thing != null) spot.thing.gameObject.SetActive(true);
                Sounds.Play(Noise.Chime, spot.look, 0.35f);
                source = spot.at;
                lit++;
            }
            skill = Mathf.Clamp01(1 - misses * 0.25f);
            Speech.Say(who.Called, player.position, Any("Now none of them stands in the dark. Thank you, Captain.", "Look, how quiet they burn. That is a good sign. We do not have many."), 0.8f);
            Heal(0.12f);
            yield return true;
        }

        IEnumerator<bool> Grave(Townsman who, PlaceSpots.Spot spot)
        {
            Burden.Take(Cargo.Spade);
            Beside(who, spot.at, spot.look, 1.6f, 0.2f);
            int left = 5;
            bool moved = Random.value < 0.5f;
            while (left > 0)
            {
                if (!There(spot.at, "Fill the grave, {0} more", 2, left)) { yield return false; continue; }
                int dug = Gauge("throw the earth", 1.6f);
                if (dug != 0) foreach (bool one in Pause(0.1f)) yield return one;
                if (dug > 0)
                {
                    left--;
                    aimAt = 0;
                    Sounds.Play(Noise.Crunch, spot.look, 0.8f);
                    if (Volley.Instance != null) for (int i = 0; i < 4; i++) Volley.Instance.Smoke(spot.look + Random.insideUnitSphere * 0.3f, Vector3.up * 0.7f, 0.6f, 0.13f, new Color(0.2f, 0.16f, 0.11f, 0.5f));
                    if (spot.thing != null) spot.thing.localPosition += Vector3.up * 0.045f;
                    if (moved && left == 2)
                    {
                        moved = false;
                        foreach (bool one in Pause(0.8f)) yield return one;
                        Sounds.Play(Noise.Scrape, spot.look, 1.2f);
                        Sounds.Play(Noise.Heartbeat, 0.7f);
                        if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(-2, 0, 1));
                        Say(Any("There! There! It knocks! Quicker, Captain!", "Did you hear that? Do not answer it. Never answer."), 1);
                        foreach (bool one in Pause(1)) yield return one;
                    }
                }
                else if (dug < 0) Sounds.Play(Noise.Scrape, spot.look, 0.5f);
                yield return false;
            }
            skill = Mathf.Clamp01(1 - misses * 0.17f);
            Say(Any("That will hold until morning. More I never ask for.", "Sleep well down there. And thank you, Captain."));
            if (Random.value < 0.5f) { Arsenal.Instance?.Give(4, 2); CommandScreen.Say("In the earth lay a tin box: powder, still dry."); }
            foreach (bool one in Pause(0.6f)) yield return one;
            yield return true;
        }

        /// Winds the linen while he holds still, and lets go when he winces.
        IEnumerator<bool> Bind(Townsman who, PlaceSpots.Spot spot)
        {
            who.GoTo(spot.at, 1.2f);
            for (float late = 0; !who.Arrived && Walker.Flat(who.Position - spot.at).sqrMagnitude > 1 && late < 14; late += Time.deltaTime) { There(who.Position, "Come and bind the wound", 3); yield return false; }
            who.Stop();
            who.Face(player.position - who.Position);
            var linen = Burden.Take(Cargo.Bandage);
            float bound = 0, winceAt = Time.time + Random.Range(1.5f, 3f), hurts = 0;
            string calm = Tell("wind the bandage", true), stop = "Let go!";
            while (bound < 1)
            {
                float now = Time.time, dt = Time.deltaTime;
                bool near = There(who.Position, "Bind the wound. Let go when it hurts", 2.6f), pain = now > winceAt && now < winceAt + 1.1f;
                if (now > winceAt + 1.1f) { winceAt = now + Random.Range(1.4f, 3.2f); hurts = 0; }
                bool on = near && Prompts.Offer(pain ? stop : calm, bound, Rank), holds = on && (works ? !pain : Controls.Held(Act.Use));
                if (pain && hurts == 0) { hurts = 0.001f; who.Play(Gesture.Hit); Sounds.Play(Noise.Breath, who.Position + Vector3.up * 1.5f, 0.8f); }
                if (holds && !pain) { bound += dt / 5; if (linen != null) linen.Lift = Mathf.PingPong(now * 1.4f, 1); }
                else if (holds)
                {
                    hurts += dt;
                    if (hurts > 0.45f) { hurts = -9; misses++; bound = Mathf.Max(0, bound - 0.15f); Sounds.Play(Noise.ManHurt, who.Position + Vector3.up * 1.5f, 0.5f); if (misses < 3) Say(Any("Ah! Easy, easy!", "Not so tight, Captain, it is still my arm!"), 0.8f); }
                }
                yield return false;
            }
            skill = Mathf.Clamp01(1 - misses * 0.22f);
            who.Play(Gesture.Bow);
            Say(Any("I can move the fingers again. God bless you, Captain.", "The army has a good hand in you. In every sense."));
            Heal(0.18f);
            CommandScreen.Say("Your men have watched you. They bind their own scratches now, and feel better.");
            yield return true;
        }

        /// The cart goes up as long as he pushes, and rolls back when he does not.
        IEnumerator<bool> Rails(Townsman who, PlaceSpots.Spot spot)
        {
            var cart = spot.thing;
            if (cart == null) yield break;
            if (Sword.Instance != null) Sword.Instance.Drawn = false; // both hands on the cart
            Vector3 from = spot.at, to = spot.look, way = Walker.Flat(to - from).normalized; // the cart itself goes from at to look
            float length = Walker.Flat(to - from).magnitude, done = 0, creak = 0, speed = 0;
            who.GoTo(Creature.OnGround(from + new Vector3(way.z, 0, -way.x) * 2 + way * length * 0.6f, 2, out var side) ? side : from, 1.6f);
            while (done < length)
            {
                Vector3 at = from + way * done, behind = at - way * 1.55f, off = Walker.Flat(player.position - at);
                float back = -Vector3.Dot(off, way), beside = Mathf.Abs(Vector3.Dot(off, new Vector3(way.z, 0, -way.x)));
                bool near = back > 0.6f && back < 2.3f && beside < 0.9f && Vector3.Dot(player.forward, way) > 0.4f;
                if (works) near = There(behind, "Push the cart up to the gate", 3);
                else if (!near) There(behind, "Go behind the cart and push it up to the gate", 0.4f);
                else if (Time.time > aimAt) { aimAt = Time.time + 3; AdventureScreen.Aim("Push, and do not let go"); }
                bool push = near && Prompts.Offer(Tell("push", true), done / length, Rank) && (works || Controls.Held(Act.Use));
                speed = Mathf.MoveTowards(speed, push ? 1.05f - 0.25f * Mathf.PerlinNoise(done, 3) : done > 0 ? -0.5f : 0, Time.deltaTime * 1.4f);
                if (push) WorkHands.Against(at - way * 0.8f, -way, 0.8f, 1.2f);
                float before = done;
                done = Mathf.Clamp(done + speed * Time.deltaTime, 0, length);
                if (done != before) { cart.position += way * (done - before); if (speed < -0.4f && before > 0.5f && done <= 0.5f) misses++; }
                if (Mathf.Abs(speed) > 0.1f && Time.time > creak) { creak = Time.time + Random.Range(0.5f, 0.9f); Sounds.Play(Random.value < 0.4f ? Noise.Scrape : Noise.CartRoll, at, 0.6f); }
                yield return false;
            }
            Sounds.Play(Noise.WoodHit, to, 1.2f);
            Sparks(to + Vector3.up, 4, new Color(0.3f, 0.27f, 0.24f, 0.6f));
            skill = Mathf.Clamp01(1 - misses * 0.3f);
            who.Face(player.position - who.Position);
            who.Play(who.Child ? Gesture.Cheer : Gesture.Clap);
            Say(Any("Up! All the way up! I will tell everybody!", "Not once let go. The boys need three men for that."));
            foreach (bool one in Pause(0.8f)) yield return one;
            yield return true;
        }

        IEnumerator<bool> Wrestle(Townsman who, PlaceSpots.Spot spot)
        {
            Vector3 across = spot.look + Walker.Flat(spot.look - spot.at);
            who.GoTo(Creature.OnGround(new Vector3(across.x, spot.at.y, across.z), 1, out var place) ? place : across, 1.4f);
            while (!There(spot.at, "To the table", 1.5f) || !who.Arrived) yield return false;
            who.Face(spot.at - who.Position);
            var fist = Burden.Take(Cargo.Fist);
            who.Figure.Work(Gesture.CrossArms);
            float balance = 0, stormAt = Time.time + Random.Range(2.5f, 4), began = Time.time, slack = 0;
            bool told = false;
            foreach (bool one in Pause(0.7f)) yield return one;
            while (balance > -1 && balance < 1)
            {
                float now = Time.time;
                bool near = There(spot.at, "Press his arm down", 1.9f), storm = now > stormAt;
                if (now > stormAt + 1.3f) { stormAt = now + Random.Range(2.2f, 4.2f); told = false; }
                if (storm && !told) { told = true; Sounds.Play(Noise.ManTalk, who.Position + Vector3.up * 1.6f, 0.9f); if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(0, 0, -1.5f)); }
                bool on = near && Prompts.Offer(Tell(storm ? "hold against it! Press, press!" : "press, again and again"), (balance + 1) * 0.5f, Rank);
                slack += Time.deltaTime;
                if (on && Controls.Down(Act.Use) || works && slack > 0.19f) { slack = 0; balance += 0.085f; }
                balance -= Time.deltaTime * (storm ? 0.52f : 0.24f + Mathf.Min(0.1f, (now - began) * 0.004f));
                if (!near) balance -= Time.deltaTime * 0.4f;
                if (fist != null) { fist.Lean = -balance + Mathf.Sin(now * 21) * 0.02f; fist.Against(who.Figure.Eyes + Vector3.down * 0.26f + who.transform.right * 0.17f); }
                yield return false;
            }
            who.Figure.Rest();
            Sounds.Play(Noise.WoodHit, spot.look, 1);
            bool won = balance >= 1;
            skill = won ? 1 : 0.15f;
            who.Play(won ? Gesture.Clap : Gesture.Cheer);
            Say(won ? Any("By all... That was my good arm! Drinks for the captain!", "Down! Nobody has done that since my father.") : Any("Ha! The next, please! No hard feelings, Captain.", "A sword is lighter than I am, is it not? Well fought."));
            Burden.Take(Cargo.None);
            foreach (bool one in Pause(0.8f)) yield return one;
            yield return true;
        }

        /// Two dice each, best of three. Once in every round he may throw again.
        IEnumerator<bool> Dice(Townsman who, PlaceSpots.Spot spot)
        {
            Vector3 way = Walker.Flat(spot.look - spot.at).normalized, side = new Vector3(way.z, 0, -way.x), across = spot.look + way * Walker.Flat(spot.look - spot.at).magnitude;
            who.GoTo(Creature.OnGround(new Vector3(across.x, spot.at.y, across.z), 1, out var place) ? place : across, 1.4f);
            while (!There(spot.at, "To the table", 1.5f) || !who.Arrived) yield return false;
            who.Face(spot.at - who.Position);
            if (Sword.Instance != null) Sword.Instance.Drawn = false;
            var material = who.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
            var dice = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var die = new GameObject("Die");
                die.AddComponent<MeshFilter>().sharedMesh = LoadShape.Die;
                die.AddComponent<MeshRenderer>().sharedMaterial = material;
                toys.Add(die);
                dice[i] = die.transform;
                dice[i].position = spot.look + way * (i < 2 ? -0.17f : 0.17f) + side * (i % 2 * 0.1f - 0.05f) + Vector3.up * 0.032f;
            }
            int mine = 0, his = 0;
            for (int round = 0; round < 3 && mine < 2 && his < 2; round++)
            {
                int one = 0, two = 0;
                aimAt = 0;
                while (!There(spot.at, "Two dice each, best of three: " + mine + " to " + his, 1.9f) || !Press("throw the dice")) yield return false;
                foreach (bool step in Throw(dice, 0, player.position + way * 0.35f + Vector3.up * 0.35f, spot.look - way * 0.13f, side, v => { one = v; }, v => { two = v; })) yield return step;
                int sum = one + two;
                CommandScreen.Say("You have thrown " + one + " and " + two + ": " + sum + ".");
                // Again, or is that enough?
                bool again = false;
                strikeAt = Time.time + 0.4f;
                for (float t = 0; t < 3.4f && !again; t += Time.deltaTime)
                {
                    if (Prompts.Offer(Tell("throw again, or let them lie"), 1 - t / 3.4f, Rank) && Time.time > strikeAt && (Controls.Down(Act.Use) || works && sum < 7 && t > 1)) again = true;
                    yield return false;
                }
                if (again)
                {
                    foreach (bool step in Throw(dice, 0, player.position + way * 0.35f + Vector3.up * 0.35f, spot.look - way * 0.13f, side, v => { one = v; }, v => { two = v; })) yield return step;
                    sum = one + two;
                    CommandScreen.Say("Now it is " + one + " and " + two + ": " + sum + ".");
                }
                who.Play(Gesture.Give);
                foreach (bool step in Pause(0.7f)) yield return step;
                foreach (bool step in Throw(dice, 2, who.Position + Vector3.up * 1.2f - way * 0.4f, spot.look + way * 0.15f, side, v => { one = v; }, v => { two = v; })) yield return step;
                int other = one + two;
                if (sum > other) mine++; else if (sum < other) his++;
                Say(sum > other ? Any("Only " + other + ". The bones know a captain.", other + ". Bah! They were warm just now.") : sum < other ? Any(other + "! Look at that. " + other + "!", "And that is " + other + ". Do not cry, Captain.") : other + " too. Again!", 0.7f);
                if (sum == other) round--;
                foreach (bool step in Pause(1.4f)) yield return step;
            }
            bool won = mine > his;
            skill = won ? 1 : 0.2f;
            who.Play(won ? Gesture.Nod : Gesture.Cheer);
            Say(won ? Any("Enough! You take the shirt from my back.", "Well played. If one may say that of luck.") : Any("Lost. But you lose like a gentleman.", "Come back when they love you more."));
            foreach (bool step in Pause(0.6f)) yield return step;
            yield return true;
        }

        IEnumerable<bool> Throw(Transform[] dice, int first, Vector3 from, Vector3 to, Vector3 side, System.Action<int> one, System.Action<int> two)
        {
            const float Falls = 0.75f;
            int a = Random.Range(1, 7), b = Random.Range(1, 7);
            Vector3 way = Walker.Flat(to - from).normalized, endA = to + side * Random.Range(-0.15f, -0.06f) + way * Random.Range(-0.05f, 0.05f) + Vector3.up * 0.032f, endB = to + side * Random.Range(0.06f, 0.15f) + way * Random.Range(-0.05f, 0.05f) + Vector3.up * 0.032f;
            Quaternion liesA = Quaternion.Euler(0, Random.Range(0, 360f), 0) * LoadShape.DieTurn(a), liesB = Quaternion.Euler(0, Random.Range(0, 360f), 0) * LoadShape.DieTurn(b);
            Vector3 spin = Random.onUnitSphere;
            bool knocked = false;
            for (float t = 0; t < Falls; t += Time.deltaTime)
            {
                float k = t / Falls, hop = k < 0.55f ? Mathf.Sin(k / 0.55f * Mathf.PI) * 0.12f : Mathf.Abs(Mathf.Sin((k - 0.55f) / 0.45f * Mathf.PI * 2)) * 0.035f * (1 - k) * 2, turn = (1 - k) * (1 - k) * 900;
                float go = Mathf.Min(1, k / 0.62f);
                dice[first].SetPositionAndRotation(Vector3.Lerp(from, endA, go) + Vector3.up * hop, Quaternion.AngleAxis(turn, spin) * liesA);
                dice[first + 1].SetPositionAndRotation(Vector3.Lerp(from + side * 0.05f, endB, Mathf.Min(1, go * 1.06f)) + Vector3.up * hop * 0.9f, Quaternion.AngleAxis(-turn * 1.1f, spin) * liesB);
                if (!knocked && k > 0.55f) { knocked = true; Sounds.Play(Noise.WoodHit, to, 0.45f); }
                yield return false;
            }
            dice[first].SetPositionAndRotation(endA, liesA);
            dice[first + 1].SetPositionAndRotation(endB, liesB);
            Sounds.Play(Noise.WoodHit, to, 0.25f);
            one(a);
            two(b);
            foreach (bool step in Pause(0.35f)) yield return step;
        }

        /// Three hits on the straw men, from the line, with bow or gun.
        IEnumerator<bool> Shoot(Townsman who, PlaceSpots.Spot spot)
        {
            Beside(who, spot.at, spot.look, 1.8f, 1);
            var marks = new List<Threat>();
            foreach (var one in Threat.All) if (one.TryGetComponent<TrainingDummy>(out _) && (one.Position - spot.look).sqrMagnitude < 100) marks.Add(one);
            if (marks.Count == 0) yield break;
            var was = new float[marks.Count];
            for (int i = 0; i < was.Length; i++) was[i] = marks[i].Health;
            while (!There(spot.at, "To the line", 1.8f)) yield return false;
            var arms = Arsenal.Instance;
            arms.Give(6, 1);
            if (arms.Weapon == Weapon.Sword) { arms.Take(Weapon.Bow); CommandScreen.Say(Controls.Touch ? "Hold and let go to shoot. Aim a little high" : "Hold the left button and let go to shoot. Aim a little high"); }
            int hits = 0, before = arms.Arrows + arms.Shots, shots = 0;
            while (hits < 3)
            {
                bool there = There(spot.at, "Hit the straw men, {0} more", 2.6f, 3 - hits);
                int left = arms.Arrows + arms.Shots;
                if (left < before) { shots++; if (works) marks[hits % marks.Count].TakeHit(20, marks[0].Position, spot.look - spot.at, Weapon.Bow, true); }
                before = left;
                if (left < 2) { arms.Give(5, 0); before = arms.Arrows + arms.Shots; }
                for (int i = 0; i < was.Length; i++)
                {
                    if (marks[i].Health < was[i] - 0.1f)
                    {
                        if (there) { hits++; aimAt = 0; Sounds.Play(Noise.Chime, 0.3f); if (hits < 3) Say(hits == 1 ? Any("One! In the belly. It counts.", "Hit! The straw has not seen it coming.") : Any("Two! Now breathe out, and then.", "Again! Look, boys!"), 0.6f); }
                        else Say("From the line, Captain, from the line!", 0.7f);
                    }
                    was[i] = marks[i].Health;
                }
                if (works && Time.time > workAt - 1) { workAt = Time.time + 3; arms.Use(); }
                yield return false;
            }
            skill = Mathf.Clamp01(3f / Mathf.Max(3, shots));
            who.Play(Gesture.Clap);
            Say(skill > 0.7f ? Any("Three. Just like that. I will take the eye patch off and look again.", "I have seen worse. No. I have never seen better.") : Any("Three hits. And a few for the forest.", "In the end they all lie down. Well done, Captain."));
            arms.Give(4, 0);
            foreach (bool one in Pause(0.8f)) yield return one;
            arms.Take(Weapon.Sword);
            yield return true;
        }

        /// Waits for the bite, strikes, and brings the fish in without tearing the line.
        IEnumerator<bool> Fishing(Townsman who, PlaceSpots.Spot spot)
        {
            if (who != null) Beside(who, spot.at, spot.look, 0.95f, 1);
            while (!There(spot.at, "Take the rod at the end of the jetty", 1.8f)) yield return false;
            Burden.Take(Cargo.Rod);
            var material = King.Instance.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
            bool caught = false;
            for (int cast = 0; cast < 3 && !caught; cast++)
            {
                aimAt = 0;
                while (!There(spot.at, "Cast the line", 2.2f) || !Press("cast the line")) yield return false;
                if (Burden.Now != null) { Burden.Now.Lift = 1; }
                foreach (bool one in Pause(0.3f)) yield return one;
                if (Burden.Now != null) { Burden.Now.Lift = 0; }
                Vector3 way = Walker.Flat(spot.look - spot.at).normalized, water = spot.look + new Vector3(way.z, 0, -way.x) * Random.Range(-0.9f, 0.9f) + way * Random.Range(-0.6f, 1.2f);
                var line = FishingLine.Cast(() => Burden.Now != null ? Burden.Now.Tip : player.position, water, material);
                toys.Add(line.gameObject);
                Sounds.Play(Noise.Release, water, 0.5f);
                // Small tugs come before the real one. Whoever strikes at them has frightened it away.
                float bites = Time.time + Random.Range(4f, 9f), nibble = Time.time + Random.Range(1.5f, 3f);
                bool struck = false, early = false;
                strikeAt = Time.time + 0.6f;
                while (!struck && !early && Time.time < bites + 1)
                {
                    float now = Time.time;
                    bool bite = now > bites;
                    if (bite && line.Under < 0.5f) { Sounds.Play(Noise.Release, water, 0.9f); if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(0.8f, 0, 0)); }
                    if (!bite && now > nibble) { nibble = now + Random.Range(1.6f, 3.4f); line.Under = 0.35f; Sounds.Play(Noise.Rustle, water, 0.15f); }
                    line.Under = Mathf.MoveTowards(line.Under, bite ? 1 : 0, Time.deltaTime * (bite ? 9 : 1.6f));
                    There(spot.at, "Wait until the float goes under", 2.6f);
                    if (Prompts.Offer(Tell(bite ? "strike!" : "strike when it bites"), -1, Rank) && now > strikeAt && (Controls.Down(Act.Use) || works && bite && now > bites + 0.3f)) { if (bite) struck = true; else early = true; }
                    yield return false;
                }
                if (struck)
                {
                    // Pull, but let go before the line tears.
                    if (Burden.Now != null) Burden.Now.Strike();
                    float strain = 0.3f, left = Walker.Flat(water - spot.at).magnitude - 1.2f, rage = 0;
                    Vector3 to = Walker.Flat(spot.at - water).normalized;
                    aimAt = 0;
                    while (left > 0 && strain < 1)
                    {
                        float dt = Time.deltaTime;
                        if (Time.time > rage) rage = Time.time + Random.Range(1.4f, 3);
                        bool wild = rage - Time.time < 0.7f, on = Prompts.Offer(Tell("pull it in, but do not tear the line", true), strain, Rank), pull = on && (works ? strain < 0.7f : Controls.Held(Act.Use));
                        strain = Mathf.Max(0.05f, strain + dt * (pull ? wild ? 0.85f : 0.42f : -0.55f));
                        if (pull) left -= dt * 1.15f; else left += dt * 0.12f;
                        if (Burden.Now != null) Burden.Now.Lift = strain;
                        line.Water = spot.at + (water - spot.at) * 0 - to * (left + 1.2f) + Vector3.up * (water.y - spot.at.y) + new Vector3(to.z, 0, -to.x) * Mathf.Sin(Time.time * 1.3f) * 0.8f;
                        line.Under = 0.6f + 0.3f * Mathf.Sin(Time.time * 9);
                        There(spot.at, "Hold to pull, let go before the line tears", 3);
                        yield return false;
                    }
                    caught = strain < 1;
                }
                toys.Remove(line.gameObject);
                Destroy(line.gameObject);
                if (caught) break;
                misses++;
                Sounds.Play(struck ? Noise.BowShot : Noise.Rustle, 0.5f);
                string sorry = struck ? Any("Torn! It was as long as my arm. They always are.", "You have to give it line, not orders.") : early ? Any("Too early. That was only a kiss.", "Now it knows you. Try again.") : Any("It has eaten and said thank you. Again!", "Gone. You blinked, Captain.");
                if (who != null) Say(sorry, 0.7f); else KingSays(sorry);
                foreach (bool one in Pause(0.8f)) yield return one;
            }
            skill = caught ? Mathf.Clamp01(1 - misses * 0.25f) : 0.1f;
            if (caught) { Sounds.Play(Noise.Release, 0.6f); Sounds.Play(Noise.Chime, 0.4f); Heal(0.1f); }
            string words = caught ? Any("A pike! That feeds your whole escort. Well, a hungry one.", "Look at him! And he looks at you. A fine fish, Captain.") : Any("The lake keeps them tonight. It keeps many things.", "Nothing. That is fishing too.");
            if (who != null) { who.Play(caught ? Gesture.Clap : Gesture.Nod); Say(words); } else KingSays(words);
            if (caught) CommandScreen.Say("The fish is roasted at once, and everybody gets a bite.");
            foreach (bool one in Pause(0.6f)) yield return one;
            yield return true;
        }

        IEnumerator<bool> Haul(Townsman who, PlaceSpots.Spot spot)
        {
            Beside(who, spot.at, spot.look, 1.3f, 0.3f);
            while (!There(spot.at, "Take the rope of the net", 1.8f) || !Press("take the rope")) yield return false;
            var rope = Burden.Take(Cargo.Rope);
            Vector3 lay = spot.thing != null ? spot.thing.position : spot.look, shore = Vector3.Lerp(spot.look, spot.at, 0.62f);
            shore.y = spot.at.y;
            int left = 6;
            float drawn = 0;
            strikeAt = Time.time + 0.4f;
            while (left > 0 || drawn < 0.98f)
            {
                drawn = Mathf.MoveTowards(drawn, 1 - left / 6f, Time.deltaTime * 0.22f);
                if (spot.thing != null) spot.thing.position = Vector3.Lerp(lay, shore, drawn);
                if (left <= 0 || !There(spot.at, "Haul the net in, {0} more", 2.2f, left)) { yield return false; continue; }
                int pull = Gauge("pull with the wave", 1.9f);
                if (pull != 0) foreach (bool one in Pause(0.15f)) yield return one;
                if (pull > 0) { left--; aimAt = 0; Sounds.Play(Noise.Release, spot.look, 0.7f); Sounds.Play(Noise.Rustle, 0.4f); who.Play(Gesture.Take); }
                else if (pull < 0) { Sounds.Play(Noise.Scrape, spot.at, 0.5f); if (misses < 3) Say(Any("Against the wave you pull the whole lake!", "Wait... wait... now! Like that."), 0.6f); }
                yield return false;
            }
            skill = Mathf.Clamp01(1 - misses * 0.15f);
            who.Play(Gesture.Cheer);
            Say(Any("Full! Look at that, full! And something in it that is no fish.", "That is supper for the whole shore. God keep your back, Captain."));
            if (Random.value < 0.4f) { Arsenal.Instance?.Give(6, 1); CommandScreen.Say("Between the fish lies a drowned quiver. The arrows are still good."); }
            foreach (bool one in Pause(0.6f)) yield return one;
            yield return true;
        }

        /// In the ring around the fire, step by step after the drum.
        IEnumerator<bool> Steps(Townsman who, PlaceSpots.Spot spot)
        {
            BeginRing(spot.look, null);
            int steps = 0, drum = 0;
            while (steps < 8)
            {
                if (!There(spot.at, "Dance around the fire: step with the drum", 4.5f)) { yield return false; continue; }
                float before = gauge;
                int step = Gauge(steps % 2 == 0 ? "step to the left" : "step to the right", 0.85f);
                if ((int)((before + 1) / 2) > drum) { drum = (int)((before + 1) / 2); Sounds.Play(Noise.Drum, spot.look, 0.7f); }
                if (step != 0) drum = 0;
                if (step > 0) { steps++; Sounds.Play(Noise.Step, 0.8f); if (Sword.Instance != null) Sword.Instance.Kick(new Vector3(0.5f, steps % 2 * 2 - 1, (steps % 2 * 2 - 1) * 1.6f)); if (steps == 4) Say(Any("He can do it! Look at the captain!", "Yes! And turn!"), 0.7f); }
                else if (step < 0 && misses < 3) Say(Any("That was my foot, Captain.", "The other left!"), 0.7f);
                yield return false;
            }
            skill = Mathf.Clamp01(1 - misses * 0.13f);
            Say(Any("I have not laughed like this since my husband... Thank you, Captain.", "You dance better than you look! Come again!"));
            Heal(0.1f);
            yield return true;
        }

        /// Everybody who is hurt feels better by that share.
        static void Heal(float share) { foreach (var life in Life.All) if (life.Standing && life.Who != Who.King) life.Heal(life.Full * share); }

        void ClearToys() { foreach (var toy in toys) if (toy != null) Destroy(toy); toys.Clear(); }
    }
}
