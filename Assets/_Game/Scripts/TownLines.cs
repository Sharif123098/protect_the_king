using UnityEngine;

namespace ProtectTheKing
{
    enum Words { Player, King, Fear, Cheer, Stall, Child, Mother, Healer, Elder, Queen }

    /// What the people say to the commander, to the king and to each other. Worried on the way out, glad on the way home.
    static class TownLines
    {
        static readonly string[] castleOut =
        {
            "Bring him back, Captain.", "All that way for one sick child. That is our king.", "I greased the axles myself. They will hold.", "Do not leave the road tonight.",
            "My brother went into that forest in spring. We still set a plate for him.", "The dogs have been restless since dusk.", "The horses would not eat. They smell something.",
            "Keep the torches close to the king.", "I have never seen the fog this thick.", "We will keep the fire going for you.", "They say she has till morning. Hurry.",
            "The wheels are sound, the men are fed. The rest is yours.", "The gate opens only for you tonight.", "Mind the bridge, Captain. The planks are old.",
            "If you hear a woman singing out there, do not answer.", "The queen has not slept for two nights."
        };
        static readonly string[] castleHome =
        {
            "You are back! And he is back!", "Is it true? The girl lives?", "We saw your lights from the wall.", "I never doubted it. Well. Once or twice.", "Look at the mud on you! Come to the fire.",
            "There is hot soup in the kitchen.", "The bell will ring at sunrise, for all of you.", "You brought them home, Captain.", "I kept count of the torches. I hardly dared to look.",
            "The queen stands at the throne. She has been there for hours.", "What did you meet out there? No. Do not tell me."
        };
        static readonly string[] villageOut =
        {
            "Is that truly the king?", "The fever took the miller last week.", "She is so small, and she does not cry any more.", "We have boiled every herb there is.", "You came through the forest? At night?",
            "Please. She lies under the awning, by the lanterns.", "Nobody has slept here since it began.", "We hang lamps so that the dead stay in the wood.", "Keep your distance, Captain. The fever does not care who you are.",
            "We thought that nobody would come.", "My boy asks for her every morning.", "The well is clean. We drew it twice.", "They howl at the palisade when the lamps burn low.", "Her mother has not eaten since Sunday."
        };
        static readonly string[] villageGlad =
        {
            "She laughed! Did you hear it?", "Tonight nobody sleeps, Captain, and for a good reason.", "My house is yours, whenever you ride by.", "Three drops! Only three drops!", "I will name my first son after the king.",
            "Take some bread for the road.", "I have not danced in years. Tomorrow I will.", "You brought the light with you.", "Ride carefully. The forest does not like it when we are happy.", "Elin wants to see your horse.",
            "Tell the queen that we will not forget her."
        };
        static readonly string[] kingOut = { "Long live the king!", "God keep you, Sire.", "Safe roads, Sire!", "He goes himself... he really goes himself.", "Make way for the king!", "Come home whole, Sire." };
        static readonly string[] kingHome = { "The king is home!", "Welcome home, Sire!", "He did it. He really did it.", "Long live the king!", "Light every lamp! The king is back!" };
        static readonly string[] kingVillage = { "It is the king!", "Sire, thank heaven.", "He came. He came himself.", "Make room for the king!", "This way, Sire. Quickly." };
        static readonly string[] kingGlad = { "Long live the king!", "Bless you, Sire!", "Our king!", "Three cheers for the king!", "We will never forget this night, Sire." };
        static readonly string[] fear = { "They are here! Inside!", "Run!", "Bar the door!", "Help! Guards!", "Heaven help us!", "Not the children!" };
        static readonly string[] cheer = { "She lives!", "Elin! Elin!", "The fever is gone!", "Look, she smiles!", "Ring the bell!", "A miracle!" };
        static readonly string[] stall = { "Bread from this morning! Nearly from this morning.", "Candles, long ones! They last until sunrise.", "Apples! The last before the frost!", "Garlic, Captain? It can do no harm out there.", "Warm socks! Your feet will thank you." };
        static readonly string[] stallGlad = { "Tonight everything is half the price!", "Take an apple, Captain. No, put your purse away.", "Honey cake for everybody!", "Ribbons for the feast!" };
        static readonly string[] childOut = { "Is that a real sword?", "I am not afraid of the dark. Only a little.", "Can I pet the horses?", "My grandmother says there are eyes in the forest.", "When I am big I will be a guard.", "Do you know Elin? She is my friend.", "How many monsters have you beaten?" };
        static readonly string[] childCastle = { "Is that a real sword?", "I am not afraid of the dark. Only a little.", "The brown horse likes me best.", "When I am big I will be a guard.", "How many monsters have you beaten?", "Bring me something from the forest!", "Cook gave me an apple for the king's horse." };
        static readonly string[] childGlad = { "Elin woke up! She woke up!", "You are the bravest of all!", "Did the king cry? I saw it!", "Can I have a torch too?", "Tomorrow we play with Elin again!", "Tell me about the monsters! All of them!" };
        static readonly string[] mother = { "Please, let him hurry.", "She was singing only three days ago.", "I would go through that forest for her a hundred times.", "She is so hot. Feel her hand." };
        static readonly string[] motherGlad = { "She asked for soup. Soup, Captain!", "How can I ever thank you?", "I will sit here until the sun is up, and look at her.", "You all came. For my girl." };
        static readonly string[] healer = { "The grey fever. I have seen only one drink that breaks it.", "Her breath grows shorter every hour.", "Do not touch the blanket, Captain.", "I have done what I can. It was not enough." };
        static readonly string[] healerGlad = { "In a week she will climb trees again.", "I must have the queen's recipe. I will write to her.", "Let her sleep now, all of you.", "Rest your men, Captain. I have salve for the wounds." };
        static readonly string[] elder = { "I was here when the forest was only a forest.", "Trust the lamps, Captain, not your ears.", "His grandfather had the road built. It was wider then.", "I am old. Why did it not take me?" };
        static readonly string[] elderGlad = { "I shall tell this story until I die. And that is not today.", "Somebody asked for your road, Captain. I did not like his eyes.", "Go home the way you came: together.", "The night is long yet. Keep your blade loose." };
        static readonly string[] queen = { "He never says that he is afraid. Look at his hands.", "Bring him back to me, Captain.", "I brewed it with my own hands.", "The child must live. And so must he." };
        static readonly string[] queenHome = { "You kept your word, Captain.", "I watched the road all night.", "Thank you for bringing him home." };

        // An evening at home, when nobody travels.
        static readonly string[] evening =
        {
            "Good evening, Captain. Mind the bucket.", "The fog sits on the wall again. It listens, I tell you.", "The bread is late, the smith is loud. Everything as always.", "I have shut all the windows. Twice.",
            "They say something scratched at the gate last night.", "My feet are cold, my soup is hot. It could be worse.", "Do you never sleep, Captain?", "The king asked how my mother is. The king!", "When the bell rings, I run. I am not ashamed of it.",
            "If you have a free hand, somebody here always needs one.", "The horses are quiet tonight. That is good. I think that is good.", "Another candle down to the end. Another evening over.", "You should eat something. You look like the wall.",
            "I heard hooves on the road. Perhaps somebody brings news.", "There were more stars when I was young. Or less fog.", "The gate is shut. I went and looked. Then I went and looked again."
        };
        static readonly string[] setsOut =
        {
            "Bring him back, Captain.", "I greased the axles myself. They will hold.", "Do not leave the road tonight.", "My brother went into that forest in spring. We still set a plate for him.", "The horses would not eat. They smell something.",
            "Keep the torches close to the king.", "We will keep the fire going for you.", "The wheels are sound, the men are fed. The rest is yours.", "The gate opens only for you tonight.", "If you hear a woman singing out there, do not answer.",
            "He goes himself, again. Other kings send a letter.", "I have put bread under the seat. Do not tell the coachman."
        };
        static readonly string[] comesHome =
        {
            "You are back! And he is back!", "We saw your lights from the wall.", "I never doubted it. Well. Once or twice.", "Look at the mud on you! Come to the fire.", "There is hot soup in the kitchen.", "You brought them home, Captain.",
            "I kept count of the torches. I hardly dared to look.", "What did you meet out there? No. Do not tell me.", "Shut the gate behind them, quickly!", "All of them? All of them! Heaven be thanked."
        };
        static readonly string[] villageCalm =
        {
            "Is that truly the king?", "You came through the forest? At night?", "Nobody has slept here since it began.", "We hang lamps so that the dead stay in the wood.", "We thought that nobody would come.", "The well is clean. We drew it twice.",
            "They howl at the palisade when the lamps burn low.", "I have seen him only on a coin before.", "Quick, before it is too late."
        };
        static readonly string[] villageHappy =
        {
            "Tonight nobody sleeps, Captain, and for a good reason.", "My house is yours, whenever you ride by.", "I will name my first son after the king.", "Take something along for the road.", "I have not danced in years. Tomorrow I will.",
            "You brought the light with you.", "Ride carefully. The forest does not like it when we are happy."
        };
        static readonly string[] cheerKing = { "Long live the king!", "He has done it!", "Three cheers for the king!", "Ring the bell!", "And three for the captain!" };
        static readonly string[] kingEvening = { "Good evening, Sire.", "Long live the king!", "God bless you, Sire.", "He looks tired, the king.", "Sire! Mind the step.", "Good night, Sire. Sleep a little, for once." };
        static readonly string[] childNight = { "Is that a real sword?", "I am not afraid of the dark. Only a little.", "Can I pet the horses?", "My grandmother says there are eyes in the forest.", "When I am big I will be a guard.", "How many monsters have you beaten?", "You cannot catch me!", "I am the king and you are a crawler!" };
        static readonly string[] queenEvening = { "He walks up and down again. He does that when he waits for news.", "Sit with him a while, Captain. He talks to you.", "A quiet evening. I had forgotten what that is like.", "I still hear every cart on the road.", "Look after your men too, not only after him." };
        static readonly string[] eldest = { "I was here when the forest was only a forest.", "Trust the lamps, Captain, not your ears.", "His grandfather had the road built. It was wider then.", "Keep your blade loose, Captain. Tonight of all nights." };

        static readonly string[] motherWell = { "She has grown a whole finger since then. Look at her!", "We think of your queen every evening, Captain.", "She asks when the king will come and play." };

        /// What people still say about the last errand.
        static string About(string key)
        {
            switch (key)
            {
                case "fever": return Two("The girl in the village climbs trees again. Did you hear?", "One small bottle, and a whole village lives.");
                case "bell": return Two("With the wind from the east one hears the abbey bell. Listen.", "The monks ring again. I sleep better since then.");
                case "mine": return Two("Eleven miners came home. My cousin is one of them.", "He dug with his own hands, they say. The king!");
                case "beacon": return Two("One can see the beacon from the tower again. Like a small star.", "The border fort answers our fires again.");
                case "ship": return Two("The ship brought salt and oranges. Oranges, Captain!", "The lamp in the harbour burns. My uncle has written.");
                case "judge": return Two("The miller sent two sacks of flour. For his neck, he writes.", "A rope is quickly tied. Good that he rode so fast.");
                case "oath": return Two("Ten years more, sworn at midnight. That is long enough for me.", "They say the candles burned blue when he swore.");
                case "truce": return Two("Peace! My son comes home from the border.", "I do not trust them yet. But I sleep.");
                case "debt": return Two("He gave it back to the lake, whatever it was.", "Since the lake has its light again, the nets are full.");
                case "song": return Two("Do you hear humming? No? Then the mountain is really quiet.", "My brother works in the mine again. He sings now, not the mountain.");
                case "bread": return Two("The village has bread, and we have a little less. It is all right.", "Whoever rode with you for that flour: God bless him.");
                default: return null;
            }
        }
        static string Two(string one, string other) => Random.value < 0.5f ? one : other;

        static readonly int[] last = new int[48];

        public static string Pick(Words moment, bool castle, bool woman)
        {
            bool glad = Town.Cheerful(castle), fever = Campaign.Now.Fever;
            if (castle && CastleLife.Home) // an evening at home
                switch (moment)
                {
                    case Words.King: return One(kingEvening, 24);
                    case Words.Child: return One(childNight, 25);
                    case Words.Queen: return One(queenEvening, 26);
                    case Words.Fear: return One(fear, 4);
                    default: return Campaign.Preparing ? One(setsOut, 27) : Campaign.Done > 0 && Random.value < 0.25f && About(Campaign.Last) is string words ? words : One(evening, 28);
                }
            if (!fever) // the girl and her fever are another story
                switch (moment)
                {
                    case Words.Cheer: return One(cheerKing, 29);
                    case Words.Child: return One(childNight, 25);
                    case Words.Queen: if (glad) break; return One(queenEvening, 26);
                    case Words.Mother: case Words.Healer: return Campaign.Knows("fever") ? One(motherWell, 33) : One(villageCalm, 30);
                    case Words.Elder: if (castle) return One(glad ? comesHome : setsOut, glad ? 31 : 27); return One(eldest, 34);
                    case Words.Player: return castle ? One(glad ? comesHome : setsOut, glad ? 31 : 27) : One(glad ? villageHappy : villageCalm, glad ? 32 : 30);
                }
            switch (moment)
            {
                case Words.King: return castle ? glad ? One(kingHome, 0) : One(kingOut, 1) : glad ? One(kingGlad, 2) : One(kingVillage, 3);
                case Words.Fear: return One(fear, 4);
                case Words.Cheer: return One(cheer, 5);
                case Words.Stall: return glad ? One(stallGlad, 6) : One(stall, 7);
                case Words.Child: return glad ? One(castle ? castleHome : childGlad, castle ? 8 : 9) : castle ? One(childCastle, 10) : One(childOut, 11);
                case Words.Mother: return glad ? One(motherGlad, 12) : One(mother, 13);
                case Words.Healer: return glad ? One(healerGlad, 14) : One(healer, 15);
                case Words.Elder: return castle ? glad ? One(castleHome, 8) : One(castleOut, 22) : glad ? One(elderGlad, 16) : One(elder, 17);
                case Words.Queen: return glad ? One(queenHome, 18) : One(queen, 19);
                default: return castle ? glad ? One(castleHome, 8) : One(castleOut, 22) : glad ? One(villageGlad, 20) : One(villageOut, 21);
            }
        }

        /// Any of them, but not the same as before.
        static string One(string[] lines, int list)
        {
            int which = Random.Range(0, lines.Length);
            if (which == last[list]) which = (which + 1 + Random.Range(0, lines.Length - 1)) % lines.Length;
            last[list] = which;
            return lines[which];
        }
    }
}
