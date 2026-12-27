using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// What kind of man he is: how he greets, how much he talks, how easily he is startled.
    public enum Temper { Stern, Warm, Merry, Grim, Timid }

    /// On what occasion something is said.
    public enum Cue
    {
        Pass, Eye, EyeLong, Back, Ahead, Behind, Lost, Fetch, Praise, Streak, Nothing, Stare, Run, Sneak, Jump, Bow, Gun, Blade, Aimed, Swing, Still, Board, Alight,
        Left, Right, Rear, Duck, Cover, Hit, Bleeding, Mend, Mended, Refused, Ring, Lair, Saved, Lifted, Bonded, Relieve, Unhurt, Fell, KingFell, Night, Riding, Grief, Waits, Near, Weary
    }

    /// Everything the men can say, in short words that are read at a glance. Nobody says what was said a short while ago.
    static class Lines
    {
        const int Recent = 48;
        static readonly string[] used = new string[Recent];
        static int next;

        /// A line for the occasion, or null if all of them were heard just now. Half of the time one of his own kind, if there is any.
        public static string Pick(Cue cue, Temper temper)
        {
            var own = Own(cue, temper);
            for (int i = 0; i < 8; i++)
            {
                var from = own != null && i < 5 && Random.value < 0.55f ? own : All(cue);
                string words = from[Random.Range(0, from.Length)];
                if (!Heard(words)) return words;
            }
            return null;
        }

        public static void Used(string words) { used[next] = words; next = (next + 1) % Recent; }
        static bool Heard(string words) { foreach (string one in used) if (ReferenceEquals(one, words)) return true; return false; }

        /// Two or three lines between two comrades; the first one speaks first.
        public static string[] Talk()
        {
            for (int i = 0; i < 8; i++) { var one = talks[Random.Range(0, talks.Length)]; if (!Heard(one[0])) { Used(one[0]); return one; } }
            return null;
        }

        static string[] All(Cue cue)
        {
            switch (cue)
            {
                case Cue.Pass: return pass;
                case Cue.Eye: return eye;
                case Cue.EyeLong: return eyeLong;
                case Cue.Back: return back;
                case Cue.Ahead: return ahead;
                case Cue.Behind: return behind;
                case Cue.Lost: return lost;
                case Cue.Fetch: return fetch;
                case Cue.Praise: return praise;
                case Cue.Streak: return streak;
                case Cue.Nothing: return nothing;
                case Cue.Stare: return stare;
                case Cue.Run: return run;
                case Cue.Sneak: return sneak;
                case Cue.Jump: return jump;
                case Cue.Bow: return bow;
                case Cue.Gun: return gun;
                case Cue.Blade: return blade;
                case Cue.Aimed: return aimed;
                case Cue.Swing: return swing;
                case Cue.Still: return still;
                case Cue.Board: return board;
                case Cue.Alight: return alight;
                case Cue.Left: return left;
                case Cue.Right: return right;
                case Cue.Rear: return rear;
                case Cue.Duck: return duck;
                case Cue.Cover: return cover;
                case Cue.Hit: return hit;
                case Cue.Bleeding: return bleeding;
                case Cue.Mend: return mend;
                case Cue.Mended: return mended;
                case Cue.Refused: return refused;
                case Cue.Ring: return ring;
                case Cue.Lair: return lair;
                case Cue.Saved: return saved;
                case Cue.Lifted: return lifted;
                case Cue.Bonded: return bonded;
                case Cue.Relieve: return relieve;
                case Cue.Unhurt: return unhurt;
                case Cue.Fell: return fell;
                case Cue.KingFell: return kingFell;
                case Cue.Night: return night;
                case Cue.Riding: return riding;
                case Cue.Grief: return grief;
                case Cue.Waits: return waits;
                case Cue.Near: return near;
                default: return weary;
            }
        }

        static string[] Own(Cue cue, Temper temper)
        {
            switch (cue)
            {
                case Cue.Pass: return temper == Temper.Stern ? passStern : temper == Temper.Warm ? passWarm : temper == Temper.Merry ? passMerry : temper == Temper.Grim ? passGrim : passTimid;
                case Cue.EyeLong: return temper == Temper.Merry ? eyeMerry : temper == Temper.Grim ? eyeGrim : temper == Temper.Timid ? eyeTimid : null;
                case Cue.Back: return temper == Temper.Warm ? backWarm : temper == Temper.Merry ? backMerry : temper == Temper.Timid ? backTimid : null;
                case Cue.Praise: return temper == Temper.Merry ? praiseMerry : temper == Temper.Stern ? praiseStern : temper == Temper.Grim ? praiseGrim : null;
                case Cue.Night: return temper == Temper.Merry ? nightMerry : temper == Temper.Grim ? nightGrim : temper == Temper.Timid ? nightTimid : temper == Temper.Warm ? nightWarm : null;
                default: return null;
            }
        }

        // ---- He notices him
        static readonly string[] pass = { "Captain.", "At your side, Captain.", "All quiet here.", "Eyes open, Captain.", "Nothing on this side.", "We hold the line.", "Watch your step here." };
        static readonly string[] passStern = { "Captain. Ranks in order.", "Sir.", "The post is held.", "Nothing gets past me." };
        static readonly string[] passWarm = { "Good to see you, Captain.", "Keep warm, Captain.", "Have you eaten, Captain?", "We're glad you lead us." };
        static readonly string[] passMerry = { "Ah, Captain! Still in one piece?", "Fine night for a stroll, eh?", "Captain! Got any ale?", "My boots send their regards." };
        static readonly string[] passGrim = { "Still alive, Captain. Both of us.", "They are out there.", "I don't like this place." };
        static readonly string[] passTimid = { "Oh! It's only you, Captain.", "Did you hear that too?", "Better with you near, Captain." };
        static readonly string[] eye = { "Captain?", "Yes, Captain?", "Your orders?", "Ready, Captain." };
        static readonly string[] eyeLong = { "What is it, Captain?", "Something wrong?", "I'm fine, Captain. Truly.", "Say the word, Captain." };
        static readonly string[] eyeMerry = { "Something on my face?", "I know. Handsome, even by night.", "It wasn't me, Captain.", "Do I owe you money?" };
        static readonly string[] eyeGrim = { "Save your eyes for the woods.", "Hm.", "Look at the trees, not at me." };
        static readonly string[] eyeTimid = { "What? Is it behind me?", "Did I do something wrong?", "Please say it's not on my back." };
        static readonly string[] back = { "Good to have you back.", "There you are, Captain.", "Stay close, Captain.", "The captain is back!", "We kept your place." };
        static readonly string[] backWarm = { "We were worried, Captain.", "Thank heaven. You're whole.", "Don't frighten us like that." };
        static readonly string[] backMerry = { "Back already? Pity. I had your cloak.", "We'd nearly shared out your boots!" };
        static readonly string[] backTimid = { "I counted every step until you came.", "Please don't do that again." };
        static readonly string[] stare = { "What do you see, Captain?", "I'll have a look.", "Something there? Let me.", "Stay here. I'll check it." };
        static readonly string[] nothing = { "Nothing there, Captain.", "Only the wind.", "Just an old stump.", "I could have sworn...", "A fox. Only a fox." };
        static readonly string[] run = { "What is it, Captain?", "Trouble?", "Captain runs! Look sharp!", "Where's the fire?", "I'm right behind you!" };
        static readonly string[] sneak = { "Quiet now...", "Hush. Heads down.", "Not a sound.", "Softly, men.", "He's heard something. Get low." };
        static readonly string[] jump = { "Feeling lively, Captain?", "Save your legs, Captain.", "Mind your knees!", "What are you hopping at?", "Is the ground hot over there?" };
        static readonly string[] bow = { "A bow. Good. I'll keep out of the line.", "Good arrows, those.", "What are you aiming at, Captain?" };
        static readonly string[] gun = { "Powder dry, Captain?", "That'll wake the whole forest.", "Cover your ears, men." };
        static readonly string[] blade = { "Steel out? I'm with you.", "Is something near, Captain?", "Blades ready, men." };
        static readonly string[] aimed = { "Careful where you point that!", "Whoa! Friend, Captain! Friend!", "Not at me, please!", "Lower it, Captain!" };
        static readonly string[] swing = { "Mind the blade!", "Easy, Captain!", "I'd like to keep that ear.", "I'm on your side!" };
        static readonly string[] still = { "All well, Captain?", "Are you tired? Lean on me.", "Catch your breath. I'll watch.", "Take your time. I'm here.", "Thinking of home, Captain?" };
        static readonly string[] board = { "Mind the step, Captain.", "Up you go. I'll walk beside you.", "Rest your legs, Captain.", "Hold on tight up there." };
        static readonly string[] alight = { "Careful, it's slippery.", "Watch your footing, Captain.", "Good. The ground missed you.", "I've got you, Captain." };
        static readonly string[] waits = { "The king rests. I'll take this side.", "Good moment to breathe.", "Let's not stand here long.", "Stay in the light, Captain." };

        // ---- He goes his own way
        static readonly string[] ahead = { "Captain, wait. I'll bring a light.", "Not alone, Captain.", "I'm with you.", "Slowly, Captain. I'm coming.", "Where you go, I go.", "Let me go with you." };
        static readonly string[] behind = { "Captain! This way!", "The captain falls behind!", "Come, Captain. It's not safe there.", "Wait for the captain!", "Hold up! He's not with us!" };
        static readonly string[] lost = { "Captain! Over here!", "Follow my light, Captain!", "Captain! Where are you?", "Can you see the torch?", "Answer us, Captain!" };
        static readonly string[] fetch = { "There you are. This way, Captain.", "Found you! Stay close to me.", "The king is this way. Come.", "Take my light as your guide.", "Never go so far alone again." };
        static readonly string[] relieve = { "My turn beside you, Captain.", "I'll look after you for a while.", "I've got your back now.", "I'll walk with you, Captain." };
        static readonly string[] bonded = { "You saved me. I'm staying close.", "I owe you one. I'm with you.", "Whoever wants you must pass me." };

        // ---- Danger
        static readonly string[] left = { "On your left!", "Left, Captain! Left!", "Left side! Look out!", "Captain, to your left!" };
        static readonly string[] right = { "On your right!", "Right, Captain! Right!", "Right side! Look out!", "Captain, to your right!" };
        static readonly string[] rear = { "Behind you!", "Captain! Behind you!", "Turn around, Captain!", "At your back, Captain!", "Watch your back!" };
        static readonly string[] duck = { "Duck!", "Look out!", "Get down!", "Captain, move!" };
        static readonly string[] cover = { "Get behind me!", "Not him! Take me!", "I have it!", "Back, beast!", "You'll not touch him!", "My shield, Captain!" };
        static readonly string[] hit = { "The captain is hit!", "Captain! Are you hurt?", "Help the captain!", "Hold on, Captain!", "Leave him alone!" };
        static readonly string[] ring = { "Around the captain! Now!", "Stay behind us, Captain!", "Close the ring! Protect him!", "Back, Captain! We hold them!" };
        static readonly string[] lair = { "Hold, Captain. They sleep in there.", "Stop. Not one step further.", "Wait. That's their den.", "Easy. Go around, or go in quietly." };
        static readonly string[] fell = { "Captain! No!", "No! Not the captain!", "Captain! Stay with us!", "Get up, Captain! Please!" };
        static readonly string[] kingFell = { "The king! No!", "The king is down!", "We have failed him..." };

        // ---- Wounds and thanks
        static readonly string[] bleeding = { "You're bleeding, Captain. Hold still.", "Let me see that wound.", "That needs a bandage, Captain.", "Come here. I'll bind that up." };
        static readonly string[] mend = { "This will sting a little.", "Hold still... nearly done.", "Breathe, Captain.", "I've done worse on a horse." };
        static readonly string[] mended = { "There. Better?", "That will hold. Be careful now.", "Good as new. Nearly.", "Don't let it happen again." };
        static readonly string[] refused = { "As you wish. Call me if it gets worse.", "Stubborn as ever. I'll be near.", "Later, then. I keep the linen ready." };
        static readonly string[] unhurt = { "Is everyone whole? Captain?", "Are you hurt, Captain?", "That was close. You all right?", "Still standing, Captain? Good.", "Check your wounds, Captain." };
        static readonly string[] saved = { "You saved my life, Captain!", "Thank you! I was done for.", "I owe you, Captain.", "That one nearly had me. Thanks!" };
        static readonly string[] lifted = { "I won't forget this, Captain.", "You came back for me...", "I owe you my life.", "On my feet again, thanks to you." };
        static readonly string[] grief = { "We'll remember him.", "He was a good man.", "One less at the fire tonight.", "For his sake, we go on." };

        // ---- Praise
        static readonly string[] praise = { "Well struck, Captain!", "That was a blow!", "Did you see that?", "One less!", "The captain has it!", "Clean work!" };
        static readonly string[] praiseMerry = { "Ha! Leave some for us!", "Remind me never to anger you!", "I'll sing about that one!" };
        static readonly string[] praiseStern = { "Good form, Captain.", "Properly done.", "Take note, men. Like that." };
        static readonly string[] praiseGrim = { "Dead. Good.", "It won't get up. I hope." };
        static readonly string[] streak = { "He can't be stopped!", "With the captain! Forward!", "Look at him go!", "They fear you, Captain!" };

        // ---- Small talk with him
        static readonly string[] night = { "This fog gets into the bones.", "Listen. No birds at all.", "The road was shorter in my youth.", "How far is it still, you think?", "The king trusts you. So do we.", "Keep to the lamps, Captain.", "It smells of rain." };
        static readonly string[] nightMerry = { "When this is over, I buy the first round.", "My wife thinks I'm at the market.", "If I sing, will they run away?", "I've had worse nights. One, I think." };
        static readonly string[] nightGrim = { "The trees stand closer than before.", "Something has followed us for a mile.", "I've buried friends in this forest.", "Night's long. Blades are short." };
        static readonly string[] nightTimid = { "Was that a branch? Say it was a branch.", "I'm not afraid. Just cold.", "Can we walk a little faster?", "That shadow moved. Didn't it?" };
        static readonly string[] nightWarm = { "You look tired, Captain. We've got you.", "My daughter would like your sword.", "Home smells of bread at this hour.", "Whatever comes, we stand with you." };
        static readonly string[] riding = { "Comfortable up there, Captain?", "Good view?", "See anything from up there?", "Shall we swap? My feet hurt." };
        static readonly string[] near = { "I can almost smell the castle kitchens.", "Not far now, Captain.", "Keep your guard up. So near to home..." };
        static readonly string[] weary = { "My legs are lead.", "A short rest would be good.", "One foot, then the other." };

        // ---- Among themselves
        static readonly string[][] talks =
        {
            new[] { "Cold night.", "Colder for the dead.", "You're a joy, you know that?" },
            new[] { "Did you see its eyes?", "I saw its teeth. That was enough." },
            new[] { "What will you do when this is over?", "Sleep. For a week.", "Wake me when you're done." },
            new[] { "Is that your stomach?", "I hoped it was a wolf." },
            new[] { "The captain never seems afraid.", "He is. He goes on anyway." },
            new[] { "I'd follow him anywhere.", "We are following him anywhere." },
            new[] { "You snore, by the way.", "It keeps the beasts away." },
            new[] { "Does the king ever sleep?", "Would you, in there?" },
            new[] { "They say the forest listens.", "Then stop talking." },
            new[] { "Got any bread left?", "Half a crust.", "Half of half a crust?" },
            new[] { "Look after the captain, will you?", "What do you think I'm doing?" },
            new[] { "I counted every one of us.", "Keep counting. Every hour." },
            new[] { "My torch burns low.", "Then walk faster." },
            new[] { "Wasn't there a lamp here?", "Don't say such things." },
            new[] { "My father walked this road.", "And?", "He told me not to." },
            new[] { "If I fall, my axe is yours.", "Don't fall. It's too heavy." },
            new[] { "You smell that?", "Wet leaves.", "No. Under the leaves." },
            new[] { "Who takes the next watch?", "You do.", "I always do." }
        };
    }
}
