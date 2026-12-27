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

        static readonly int[] last = new int[32];

        public static string Pick(Words moment, bool castle, bool woman)
        {
            bool glad = Town.Cheerful(castle);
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
