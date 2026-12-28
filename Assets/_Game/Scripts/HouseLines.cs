namespace ProtectTheKing
{
    /// What the people in the walls say to the commander, by the place where they are.
    public sealed partial class HouseLife
    {
        static string NameOf(Role role) => role == Role.Child ? "Child" : role == Role.Guard ? "Guard" : role == Role.Elder ? "Old man" : role == Role.Healer ? "Healer" : role == Role.Lady ? "Lady" : role == Role.Worker ? "Craftsman" : role == Role.Peasant ? "Woman" : "Townsman";

        static readonly string[] childish = { "Captain, Captain! Is your sword heavy?", "I found a beetle as big as my thumb.", "You must not tell where I hid!", "When I am big I will walk beside the king, too.", "Last one is a frog!", "Do the wolves out there have names?" };

        static string[] LinesOf(HouseHaunt haunt)
        {
            switch (haunt)
            {
                case HouseHaunt.Mess: return mess; case HouseHaunt.Kitchen: return kitchen; case HouseHaunt.Bakery: return bakery; case HouseHaunt.Barracks: return barracks; case HouseHaunt.Armoury: return armoury;
                case HouseHaunt.Chapel: return chapel; case HouseHaunt.Dance: return dance; case HouseHaunt.Alchemist: return alchemist; case HouseHaunt.Nursery: return nursery; case HouseHaunt.Maps: return maps;
                case HouseHaunt.Treasury: return treasury; case HouseHaunt.Workshop: return workshop; case HouseHaunt.Cellar: return cellar; case HouseHaunt.Laundry: return laundry; case HouseHaunt.Library: return library;
                case HouseHaunt.Tavern: return tavern; case HouseHaunt.Weavers: return weavers; case HouseHaunt.Infirmary: return infirmary; case HouseHaunt.Guards: return guards; case HouseHaunt.Bedroom: return bedroom;
                case HouseHaunt.Council: return council; case HouseHaunt.Painter: return painter; case HouseHaunt.Barn: return barn; case HouseHaunt.Stairs: return stairs; case HouseHaunt.Roof: return roof;
                case HouseHaunt.Market: return market; case HouseHaunt.Garden: return garden; case HouseHaunt.Play: case HouseHaunt.Show: return play;
                default: return yard;
            }
        }

        static readonly string[] mess = { "Sit down, Captain, there is stew for two more!", "Pass the bread before Oswin eats all of it.", "Three bowls. I counted. He had three bowls!", "Who eats well fights well. I practise the first half.", "Ha! And then the goat ate his hat!" };
        static readonly string[] kitchen = { "Fingers off, Captain, that is for the king!", "More salt? Less salt? Nobody ever tells the cook.", "Mind the fire, it bites.", "Onions. I only weep because of the onions." };
        static readonly string[] bakery = { "Smell that? First loaves of the night.", "The dough must rest. I wish I could, too.", "Careful, hot tray!", "The king likes the dark crust. Don't tell anybody." };
        static readonly string[] barracks = { "Lights out, they say. Then come the snorers.", "My boots were here a moment ago.", "One more round, then I sleep. Honestly.", "The upper bunk is warmer. And further down." };
        static readonly string[] armoury = { "Every blade gets its oil, every evening.", "This helmet has saved three heads. None of them clever.", "Take care, that one is sharp.", "Bent, bent, straight, bent. You fight hard out there." };
        static readonly string[] chapel = { "Peace be with you, Captain.", "I light one for each man who is on the road.", "Speak softly, the candles are listening." };
        static readonly string[] dance = { "No boots on the good floor! Oh, never mind, dance!", "And one, and two, and turn!", "The walls are thick, we may be loud!", "You have a soldier's feet, Captain. We can mend that." };
        static readonly string[] alchemist = { "Do not breathe near the blue one.", "It is meant to smoke. I think.", "Red heals, green sleeps, and this one... we will see.", "Yesterday it was gold. For a moment." };
        static readonly string[] nursery = { "Shh, the little one has just fallen asleep.", "They built a castle, and now they besiege it.", "One story more, and then to bed. As every night." };
        static readonly string[] maps = { "Here the road bends, and here nobody came back.", "The fog moves the woods, I swear it. My maps are never right.", "Three days to the coast. Two, if something chases you." };
        static readonly string[] treasury = { "Nine hundred and one, nine hundred and... now I lost it.", "Look with your eyes, Captain, not with your hands.", "It shines, but one cannot eat it." };
        static readonly string[] workshop = { "Another wheel. That carriage eats wheels.", "Measure twice, curse once.", "Good oak, this. It will outlive us all.", "Mind the shavings, they burn quickly." };
        static readonly string[] cellar = { "This barrel is older than I am. And better.", "Only to check whether it is still good. Again.", "Cool, dark, and nobody shouts. I like it here." };
        static readonly string[] laundry = { "Blood, mud, moss. What do you do out there?", "Whose are these? They could be a sail.", "Hot water, coming through!" };
        static readonly string[] library = { "It says here that they fear fire. It does not say how much.", "Quiet, please. The books are asleep.", "Somebody has torn out the last page. It is a crime!" };
        static readonly string[] tavern = { "The first one is on the house, Captain!", "He says that he can drink more than the horse.", "Sing something! No, not that one.", "To those out on the road!", "You are winning? Then why is your purse empty?" };
        static readonly string[] weavers = { "Blue for the king, red for the guard, and the rest for us.", "Hold still, or the sleeve grows crooked.", "Seven ells since noon. My fingers are humming." };
        static readonly string[] infirmary = { "He will live. He already complains about the soup.", "Clean cloth, warm broth, and no heroes for a week.", "Tread softly, he sleeps at last." };
        static readonly string[] guards = { "All quiet, Captain. Too quiet, says Till. He always says that.", "I play a king. What do you mean, there are five of them?", "Off duty until the bell.", "Warm your hands, Captain, the wall is cold tonight." };
        static readonly string[] bedroom = { "Oh! One does knock, Captain.", "From my window I see the lanterns. Every one.", "I write to my sister. She thinks we live in a palace." };
        static readonly string[] council = { "We talk of bread, taxes and wolves. In this order.", "Two are for it, two against it, and he is asleep.", "The king will decide. He always does, after supper." };
        static readonly string[] painter = { "Don't move! That is the light I need!", "It is the queen. Seen from a distance. In fog.", "Red is so dear, I paint only sunsets now." };
        static readonly string[] barn = { "Fresh straw, warm backs. They live better than we do.", "Hay, hay, and once more hay.", "He sleeps in there every noon. We let him." };
        static readonly string[] stairs = { "Up there is the best view of the castle, Captain.", "Forty steps. My knees count every one.", "Watch your head. Everybody finds that beam once." };
        static readonly string[] roof = { "Look out there, Captain. Nothing but fog, and things in the fog.", "From here you see every lantern in the yard.", "Lean on it if you like, this wall holds.", "Something moved by the trees. Or a tree moved. Both are bad." };
        static readonly string[] market = { "Apples, Captain! Crisp as frost!", "Two for one, because it is you.", "Fresh today! Well, today or yesterday.", "Look, touch, buy! In any order!" };
        static readonly string[] garden = { "Cabbages grow in the fog as if they liked it.", "The snails and I have an agreement. They break it.", "Pumpkins this year, you could live in one." };
        static readonly string[] play = { "Bravo! Again!", "The dragon always loses. I feel for him.", "Hush, now comes the best part!", "I could do that, too. With one ball." };
        static readonly string[] yard = { "A fine evening, Captain, for our kind of evenings.", "Have you heard? They say the mill turns by itself.", "Long day. Good people. That is enough for me.", "We leave the lanterns burning until you are back.", "My wife says I talk too much. What do you say? No, wait, let me finish." };
    }
}
