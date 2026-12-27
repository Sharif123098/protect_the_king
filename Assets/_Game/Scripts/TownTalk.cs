using System.Collections.Generic;
using UnityEngine;

namespace ProtectTheKing
{
    /// What the people of the castle say to each other when they meet, and what each of them alone has to say to the commander.
    static class TownTalk
    {
        // Each: he comes and says the first, she answers with the second, and now and then he has the last word.
        // Pairs whose story goes on from meeting to meeting. The one who is named first speaks first.
        static readonly Dictionary<string, string[][]> stories = new Dictionary<string, string[][]>
        {
            { "Woodcutter|Kitchen maid", new[] {
                new[] { "I have... wood. For the kitchen.", "You brought some an hour ago, Jorick.", "Yes. More wood." },
                new[] { "I carved you a spoon.", "It has a heart on it.", "That is a leaf. No. It is a heart." },
                new[] { "Lina, when the days are longer...", "Ask me now. The days are short.", "Then I ask you now!" },
                new[] { "I told my mother.", "And what did she say?", "That I talk too little and choose well." } } },
            { "Falconer|Lady-in-waiting", new[] {
                new[] { "My lady, a feather. She lost it over the lake.", "The countess is looking, Rafe.", "Then take it quickly." },
                new[] { "Did you read it?", "Twice. You cannot spell.", "I can fly a falcon." },
                new[] { "By the chapel, when the bell rings?", "I should say no.", "But you do not say it." } } },
            { "Porter|Maid", new[] {
                new[] { "Is that bucket heavy, Anni?", "It is empty, Bram.", "I could still carry it." },
                new[] { "I swept your step this morning.", "I saw you. You swept it four times." },
                new[] { "Dance with me at the harvest feast?", "You step on feet.", "Only on yours. I do not dance with others." } } },
            { "Lamplighter|Laundress", new[] {
                new[] { "I light your lamp first, every evening.", "I know. I leave the shutter open." },
                new[] { "Your hands are cold, Berta.", "That is the water. Yours are black.", "That is the oil. We fit together." } } },
            { "Baker|Cook", new[] {
                new[] { "Your soup has eaten all my firewood.", "Your bread is so hard, I use it as firewood." },
                new[] { "The king praised my bread.", "The king is polite.", "He asked for more!" },
                new[] { "One pinch of salt. Only one, Agnes.", "I salted soup when you still ate sand." },
                new[] { "All right. Your soup was good.", "Say that again. Slowly.", "No." } } },
            { "Mason|Wall mason", new[] {
                new[] { "That stone is not straight.", "The wall is not straight. The stone is honest." },
                new[] { "My tower has stood for twelve years.", "And it has leaned for eleven." },
                new[] { "If that gap is not closed by Sunday...", "Bring me stones, not Sundays." } } },
            { "Hen wife|Falconer", new[] {
                new[] { "Your bird has looked at my Bertha!", "She looks at everything.", "Not like that!" },
                new[] { "One hen is missing.", "My falcon was with me.", "That is what you said last time." },
                new[] { "I have found the hen. She sat in the wagon.", "So you wanted to say something?", "Good evening. That is all." } } },
            { "Old servant|Steward", new[] {
                new[] { "Forty years I have swept this yard.", "And you still forget that corner.", "I leave it for you to complain about." },
                new[] { "You have counted the candles again.", "Two are missing.", "One is in the chapel. One is in my room. I am old, I read." } } },
            { "Chancellor|Countess", new[] {
                new[] { "The king should not ride at night.", "Then ride for him, Severin.", "I have a bad knee." },
                new[] { "The border lords want an answer.", "They always want an answer. Send them a question." } } },
            { "Smith|Smith's boy", new[] {
                new[] { "Hot iron is...", "...not to be touched, Master Osric.", "And what do you have there?" },
                new[] { "Water, Tam. Not a puddle on the way. Water.", "The bucket has a hole!", "The bucket has a boy." },
                new[] { "You made this nail?", "Yes, master.", "Hm. It is a nail." },
                new[] { "Tomorrow you take the big hammer.", "Really? The big one?", "Do not grin. Fetch coal." } } },
            { "Cook|Scullion", new[] {
                new[] { "Where are the spoons, Finn?", "In the soup.", "Why are they in the soup?" },
                new[] { "Wash your neck. The king has eyes.", "He never looks at my neck." } } },
            { "Mason's wife|Jost", new[] {
                new[] { "Jost! Bed!", "The moon is not in bed either." },
                new[] { "What do you have in your pocket?", "Nothing.", "Your nothing is moving." } } },
            { "Hen wife|Wendel", new[] {
                new[] { "Did you shut the hens in?", "Almost all.", "Almost?" },
                new[] { "Put on your cap.", "Guards do not wear caps.", "Guards have mothers too." } } },
            { "Washerwoman|Lisbeth", new[] {
                new[] { "How did you get so dirty?", "I was a crawler.", "Then the crawler takes a bath." },
                new[] { "Stay where there is light, Lisbeth.", "I know, mother. I know, I know." } } },
            { "Mason|Mason's wife", new[] {
                new[] { "Is there anything to eat?", "If you wash your hands.", "This does not come off. It is the tower." },
                new[] { "You are cold, Hilda.", "You are late, Conrad.", "I am here." } } },
        };

        static readonly string[][] friends =
        {
            new[] { "How is your back?", "Older than I am." }, new[] { "Quiet night.", "Do not say that aloud." }, new[] { "You look tired.", "I have looked like this since Easter.", "Which Easter?" },
            new[] { "Did you hear the howling?", "I heard my stomach. It was louder." }, new[] { "Come by the fire later.", "If there is soup, I come sooner." }, new[] { "Keep an eye on my things?", "I keep both on them." },
            new[] { "They say he rides out again soon.", "He always rides out again soon." }, new[] { "I had a strange dream.", "Was I in it?", "You owed me money. So it was not strange." }
        };
        static readonly string[][] rivals =
        {
            new[] { "You stand in my way.", "The yard is wide. You are wide too." }, new[] { "I would have done that better.", "You would have talked about it better." }, new[] { "Still not finished?", "I work. You should try it." },
            new[] { "Somebody took my place at the fire.", "It was a warm place." }
        };
        static readonly string[][] sweethearts =
        {
            new[] { "I was just passing.", "For the third time.", "It is a small castle." }, new[] { "You have flour on your nose.", "Where?", "Leave it. It is pretty." }, new[] { "Are you afraid tonight?", "Not now." }
        };
        static readonly string[][] families = { new[] { "Did you eat?", "Yes. No. A little." }, new[] { "Do not go near the wall tonight.", "You say that every night.", "And you are here every night." } };
        static readonly string[][] masters = { new[] { "Slowly. Again.", "I did it slowly!", "Then do it slower." }, new[] { "Who taught you that?", "You did.", "Ah. Then it is right." } };
        static readonly string[][] neighbours =
        {
            new[] { "Cold.", "Very cold." }, new[] { "The fog is thick.", "It was thicker last year." }, new[] { "Have you seen the cat?", "She has seen you." }, new[] { "Is the bread ready?", "Follow your nose." },
            new[] { "Good evening.", "We will see." }, new[] { "What is new?", "My shoes. No, they are old too." }, new[] { "Did the king pass here?", "He asked for my name. I forgot it." }
        };
        static readonly string[][] afterRaid =
        {
            new[] { "Are you hurt?", "Only my trousers. I ran through the roses." }, new[] { "Did you see its eyes?", "I saw my own feet. They were fast." }, new[] { "They came to the gate. To our gate.", "And our guards stood there. Remember that too." },
            new[] { "I hid in the flour.", "One can see it." }
        };
        static readonly string[][] storm = { new[] { "That was close.", "Count. One, two... that was very close." }, new[] { "My roof leaks.", "Mine too. We could swap." } };
        static readonly string[][] blood = { new[] { "Look at the moon.", "I look at the ground. The ground is not red." }, new[] { "My grandmother locked the hens in on such a night.", "And?", "And herself with them." } };

        /// What two say to each other now. first: whether the one who comes is the one named first in their story.
        internal static string[] Exchange(int tie, Bond bond, bool first, float sinceRaid)
        {
            float r = Random.value;
            if (sinceRaid < 200 && r < 0.45f) return One(afterRaid);
            if (NightMoods.Now == NightMood.Thunderstorm && r < 0.35f) return One(storm);
            if (NightMoods.Now == NightMood.BloodMoon && r < 0.35f) return One(blood);
            if (tie >= 0 && first && stories.TryGetValue(Folk.Pair(tie), out var story)) { int step = Folk.Meets(tie); if (step < story.Length) return story[step]; if (r < 0.4f) return One(story); }
            switch (bond)
            {
                case Bond.Friend: return One(friends);
                case Bond.Rival: return One(rivals);
                case Bond.Sweetheart: return One(sweethearts);
                case Bond.Family: return One(families);
                case Bond.Master: return One(masters);
                default: return One(neighbours);
            }
        }

        static string[] recent;
        static string[] One(string[][] of) { var one = of[Random.Range(0, of.Length)]; if (one == recent) one = of[Random.Range(0, of.Length)]; return recent = one; }

        // ---- What each has to say to the commander

        static readonly Dictionary<string, string[]> own = new Dictionary<string, string[]>
        {
            { "Smith", new[] { "I hear it in the sound if iron is good. People too.", "Your sword wants the whetstone, Captain. I can see it from here.", "Shoes, nails, hinges. Nobody ever asks for something beautiful." } },
            { "Smith's boy", new[] { "I am allowed to blow the fire! Alone!", "Master Osric says I have good hands. He said it once.", "I dropped the bucket only twice today." } },
            { "Stablemaster", new[] { "A horse knows before you do. Watch the ears.", "The black one bites. The brown one only pretends." } },
            { "Stable boy", new[] { "I sleep above the horses. It is warm there.", "When you ride out, may I hold the reins? Only until the gate?" } },
            { "Groom", new[] { "Hay in the hair, hay in the soup. That is my life.", "They have all eaten. That is a good sign." } },
            { "Stable hand", new[] { "Eleven buckets so far. Horses drink like guards.", "Water up, water down. My arms are longer than last year." } },
            { "Porter", new[] { "Sixty steps with a sack. I count them.", "If you see Anni, I was not asking for her." } },
            { "Mason", new[] { "This tower stands. Mostly.", "Every stone has a good side. One must only find it." } },
            { "Wall mason", new[] { "I close one gap, and the frost opens two.", "Conrad brings me stones like old bread." } },
            { "Mason's wife", new[] { "Two masons under one roof would be too many. I have one, and it is enough.", "Jost has collected frogs again. If one jumps at you, it is ours." } },
            { "Gatekeeper", new[] { "I know the voice of every hinge here.", "Strangers always say that they are only passing through." } },
            { "Carter", new[] { "My wagon does not go out at night. I am a brave man, but the wagon is a coward.", "A wheel is like a friend. You hear it complain long before it breaks." } },
            { "Dyer", new[] { "My hands have been blue since spring.", "Red for the king, blue for the guards. For me, whatever is left." } },
            { "Lady-in-waiting", new[] { "The countess hears everything. Speak about the weather.", "The queen laughs again now and then. Quietly." } },
            { "Falconer", new[] { "She will not fly tonight. She is wiser than we are.", "A falcon always comes back, if one does not hold her too tightly." } },
            { "Maid", new[] { "I sweep, and the wind laughs.", "Your boots, Captain. I just did that step." } },
            { "Old servant", new[] { "I have served three kings. This one says thank you.", "I carried him on my shoulders when he was so small." } },
            { "Washerwoman", new[] { "You cannot wash out fog. I have tried.", "If you see Lisbeth, tell her that I am angry. A little." } },
            { "Rope maker", new[] { "My rope holds a horse. It has held two guards. Do not ask.", "Three strands. One alone is only string." } },
            { "Cook", new[] { "Do not ask what is in it. Eat.", "Oswin bakes stones. Good stones, but stones." } },
            { "Woodcutter", new[] { "The trees near the wall are listening. I only cut old wood.", "Captain, how does one... talk to somebody? No. Forget it." } },
            { "Chancellor", new[] { "I sleep badly. That is part of the office.", "Everything costs, Captain. Courage costs the most." } },
            { "Countess", new[] { "At my father's court we had walls without holes.", "You smell of horse, Captain. It suits you." } },
            { "Hen wife", new[] { "Bertha has laid two today. Two!", "Hens are like people. They all run after the loudest one." } },
            { "Priest", new[] { "I pray for the king. And for you, if you allow it.", "Fear is no sin, Captain. Leaving somebody alone with it is one." } },
            { "Baker", new[] { "The oven never sleeps, so I never sleep.", "Somebody takes my loaves. Somebody small." } },
            { "Kitchen maid", new[] { "Do you like carved spoons, Captain? I think I do.", "The hall is so big that the soup is cold at the other end." } },
            { "Scullion", new[] { "I have washed forty bowls. Forty!", "One day I will be a cook, and somebody else washes." } },
            { "Laundress", new[] { "White does not stay white here.", "Somebody waves to me with a lamp every evening. I have no idea who." } },
            { "Lamplighter", new[] { "Thirty lamps. I greet each of them.", "A lamp that flickers without wind: that one I do not like." } },
            { "Steward", new[] { "I count everything, Captain. Also you, when you come home.", "A castle is a list with walls around it." } }
        };

        /// What he alone would say to the commander now, or null: then he says what everybody says.
        internal static string Own(string title, float sinceRaid)
        {
            string need = Need(title);
            if (need != null && Random.value < 0.5f) return need;
            if (sinceRaid < 240 && Random.value < 0.5f) return Any("I am still shaking. Look at my hands.", "You stood at the gate. I saw it.", "Is it over? Is it really over?", "I have pushed the chest before my door. It stays there.");
            if (NightMoods.Now == NightMood.BloodMoon && Random.value < 0.3f) return Any("The moon is red. Stay near the lamps, Captain.", "On such a night my mother told no stories.");
            if (NightMoods.Now == NightMood.Thunderstorm && Random.value < 0.3f) return Any("Hear that? It comes nearer.", "In this weather even the wolves stay at home. I hope.");
            return own.TryGetValue(title, out var lines) && Random.value < 0.75f ? lines[Random.Range(0, lines.Length)] : null;
        }

        /// What is missing, or what there is enough of: one can see it lying there.
        static string Need(string title)
        {
            switch (title)
            {
                case "Baker": return TownStore.Has(Ware.Meal) == 0 ? "No flour, no dough. No dough, no bread." : TownStore.Has(Ware.Bread) > 6 ? "Look at that shelf! Take one along, Captain." : null;
                case "Cook": return TownStore.Has(Ware.Water) == 0 ? "The barrel is dry. Where is that boy?" : TownStore.Has(Ware.Fuel) == 0 ? "The fire is hungry. Jorick! Wood!" : null;
                case "Smith": return TownStore.Has(Ware.Shoes) > 5 ? "Six pairs hang there. The horses can come." : null;
                case "Stablemaster": return TownStore.Has(Ware.Shod) == 0 ? "Not one shoe left. Osric lets us wait again." : null;
                case "Wall mason": return TownStore.Has(Ware.Stone) == 0 ? "I would build. But with what?" : null;
                case "Woodcutter": return TownStore.Has(Ware.Wood) > 7 ? "The pile is as high as I am. Nearly." : null;
                case "Kitchen maid": return TownStore.Has(Ware.Table) == 0 ? "The king's table is empty, and the bread is not ready!" : null;
                default: return null;
            }
        }

        /// A word while he puts something down, or null.
        internal static string Brought(Ware what)
        {
            switch (what)
            {
                case Ware.Meal: return Any("There. That is for thirty loaves.", "Flour in the eyes again.");
                case Ware.Fuel: return Any("Wood! Mind your toes.", "Dry as a bone, this time.");
                case Ware.Water: return Any("Half of it is in my shoes.", "Water for the kitchen!");
                case Ware.Shod: return Any("New shoes for the horses!", "Still warm, from Master Osric.");
                case Ware.Table: return Any("For the king's table. Hands off.", "Eat while it is warm, Sire. He never does.");
                case Ware.Keep: return Any("Clean linen for the keep.");
                default: return null;
            }
        }

        static readonly string[] numbers = { "No", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve" };
        /// The steward counts.
        internal static string Counted(Ware what, int many)
        {
            string thing = what == Ware.Bread ? many == 1 ? "loaf" : "loaves" : what == Ware.Wood ? many == 1 ? "log" : "logs" : many == 1 ? "sack" : "sacks";
            return numbers[Mathf.Clamp(many, 0, 12)] + " " + thing + ". " + (many == 0 ? "I write it down. In red." : many < 4 ? "That will not do." : Any("I had one more in the book.", "Good. That agrees.", "Somebody here can count too."));
        }

        internal static string Bread(bool gives) => gives ? Any("Bread for the watch. It is still warm.", "Eat, before it is as cold as you are.", "From Oswin, with a greeting. He never says it himself.") : Any("Heaven bless the kitchen.", "Warm bread! Now they may come.", "You save my night.", "Is there soup too? No? Bread is good.");
        internal static string Blessing() => Any("Peace be with you tonight, my son.", "He who watches is not alone.", "May your arm be strong and your heart light.");
        internal static string Sky(NightMood mood)
        {
            switch (mood)
            {
                case NightMood.BloodMoon: return Any("The moon! Look at the moon!", "Red. Heaven help us, it is red.");
                case NightMood.Thunderstorm: return Any("A storm! Bring in the linen!", "Under a roof, all of you!");
                case NightMood.GreenHaze: return Any("The fog is green. That is not right.", "It smells like the lake.");
                case NightMood.Starry: return Any("Stars! When did we last see stars?", "Look up, for once it is worth it.");
                default: return null;
            }
        }
        internal static string Thief(string child) => Any("Hey! Put that back, " + child + "!", child + "! I have counted those!", "Stop! That loaf is for the guards!");
        internal static string Yawn() => Any("I cannot keep my eyes open. Good night.", "Enough for today. My bed calls me.", "Wake me when the bell rings. Or do not.");
        internal static string Awake() => Any("Who can sleep with this hammering?", "I dreamt of wolves. I would rather work.", "Is it morning? No. It is never morning.");

        static string Any(params string[] words) => words[Random.Range(0, words.Length)];
    }
}
