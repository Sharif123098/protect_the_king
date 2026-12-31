namespace ProtectTheKing
{
    /// Why somebody who rides along needs care: he works at his ropes, he gets bored and sings, or he is cold.
    public enum Trouble { Rope, Song, Cold }

    /// One reason for the king to travel: how he hears of it, by which roads he goes and comes home, and what is said on the way.
    /// The scenes are written as lines "Who: words". Between them stand signs for the stage: #gift (the queen hands him something), #captain (he turns to the commander),
    /// #take (he takes it out of the carriage), #give (he hands it over), #look (all look at the thing it is about), #deed (it is done: the bell rings, the beacon burns), #cheer.
    public sealed class Errand
    {
        public string Key, Title;
        public Road Out, Back;
        public Held Gift;
        /// What the informer calls out, what he tells, and what he says when nobody wants to hear it.
        public string Call, Reason, Refused;
        /// What is to be done, in one line; how the screen calls the place; and why the home leg is different.
        public string Task, Place, Turning, Won;
        public int Points = 500;
        public string[] Bye, There, Home, OnTheWay, OnTheWayHome;
        /// What else it asks for, in one line for the screen; the same for the way home; and what is said when it did not go well (null: the same words).
        public Rule Rule;
        public string How, Again, Else;
        public string[] ThereElse, HomeElse;
        /// Who receives the king and where, if it is not the usual one at the usual spot; what stands there tonight, with which light and under which sky.
        public string Host;
        public Activity At;
        public Prop[] Dress;
        public UnityEngine.Color Glow = new UnityEngine.Color(1, 0.66f, 0.34f);
        public NightMood? Sky;
        /// The bell rings, the beacon burns, the lanterns go on, as each place has it.
        public bool Works = true;
        /// How many things have to be found or kept whole, what they look like and are called, what one does with them, and what is said about each.
        public int Need;
        public Prop Thing;
        public string Needs, Doing, AllFound;
        public string[] Finds;
        /// Somebody who rides along: which body, his name, on which way, and what he says and does.
        public string Looks, Name, Cries, Warns, TooLate;
        public string[] Talks;
        public Trouble Trouble;
        public bool RidesHome;
        /// The name of the one that is hunted.
        public string Prey, PreyKind; // and what it is, a Kind
        /// The story of the sick girl has a scene of its own.
        public bool Fever => Key == "fever";
    }

    public static partial class Campaign
    {
        /// A saved game counts them: new ones are only added at the end.
        internal static readonly Errand[] Errands =
        {
            new Errand
            {
                Key = "fever", Title = "The Grey Fever", Out = Road.Forest, Back = Road.OldKing, Gift = Held.Bottle, Points = 500,
                Call = "Captain! A rider from the village! The child is dying!",
                Reason = "Little Elin has the grey fever and will not live to see the morning. Her mother once pulled the king out of a frozen river. The queen has brewed the only drink that helps, and the king wants to bring it himself.",
                Refused = "The child will not wait for ever, Captain.",
                Task = "Bring the king and the medicine to the village", Place = "the village", Turning = "The girl lives. But somebody asked in the village by which road the king would ride home. So he takes the other one: the old avenue of the kings, which nobody has used for a lifetime.", Won = "The girl lives",
                Home = new[] { "Queen: You smell of smoke and mud, my king.", "King: She laughed, my love. She asked me whether kings are allowed to cry.", "Queen: And what did you say?", "King: Only tonight, I said. Only tonight." },
                OnTheWay = new[] { "Her mother went out on the ice for me. I was nine, and nobody in particular.", "I have the flask here with me. It is warm. As if it knew.", "The queen brewed it three nights long. She burned both her hands, and said nothing.", "Do you have children, captain? No. Do not tell me. Walk." },
                OnTheWayHome = new[] { "She asked me whether kings are allowed to cry. What should I have said?", "They gave me a loaf for the road. The last flour in the village, captain.", "Strange. The way home is always the longer one." }
            },
            new Errand
            {
                Key = "bell", Dress = new[] { Prop.Lantern, Prop.Shrine, Prop.Lantern }, Title = "The Silent Bell", Out = Road.Abbey, Back = Road.Abbey, Gift = Held.Hammer, Points = 450,
                Call = "Captain! The abbey! The bell does not ring any more!",
                Reason = "For three hundred years the bell of the abbey has rung every night, and the dead stayed in their graves. Somebody has stolen its clapper. The smith has forged a new one, but only a king may hang it.",
                Refused = "Then listen tonight, Captain. You will hear what the bell used to drown.",
                Task = "Bring the king and the clapper to the abbey", Place = "the abbey", Turning = "The bell rings again. Below it, on the pilgrims' road, something has heard it and is angry.", Won = "The bell rings again",
                Bye = new[] { "Queen: It is only a bell, they say in the kitchen.", "King: My grandfather hung the first clapper. He never told us why he came home with white hair.", "#gift", "Queen: The smith says it hummed while he forged it. All night.", "#captain", "King: Uphill all the way, Captain. And quiet, if you can." },
                There = new[] { "Abbot: Sire. We have been awake for nine nights. We sing, so that they do not hear how afraid we are.", "#take", "King: Then sing one night less. Where is it?", "#look", "Abbot: Up there. It has not moved since they took its tongue.", "#give", "Abbot: Your hand on the rope, Sire. It has to be yours.", "#deed", "Abbot: Listen! They are lying down again. All of them.", "#cheer", "King: Who took the old one, father?", "Abbot: One who had a key, Sire. There are only two. The other hangs in your castle." },
                Home = new[] { "Queen: We heard it. Here, in the great hall. The dogs lay down.", "King: Then it reaches further than I thought.", "Queen: And your hair is still brown.", "King: Look again in the morning." },
                OnTheWay = new[] { "Do you hear nothing, captain? That is what frightens me.", "Pilgrims used to walk here by the hundred. Barefoot. In winter.", "The iron hums. Lay your hand on it. No, better not." },
                OnTheWayHome = new[] { "Two keys. One of them hangs in my own castle.", "I pulled the rope, and something pulled back. I did not tell the abbot.", "It rings. Good. Count the strokes, captain. I stopped at thirteen." }
            },
            new Errand
            {
                Key = "mine", Dress = new[] { Prop.Barrier, Prop.Lantern, Prop.Crate }, Title = "Under the Mountain", Out = Road.Mine, Back = Road.Mine, Gift = Held.Hammer, Points = 350,
                Call = "Captain! The mine has closed over eleven men!",
                Reason = "The great gate of the mine has fallen shut with eleven miners behind it. It opens only to the king's own hammer: his father had it made so. They have air until the morning.",
                Refused = "Eleven men, Captain. I will tell their wives.",
                Task = "Bring the king to the mine before the air runs out", Place = "the mine", Turning = "Eleven men have come up into the night. One of them says that there were twelve voices down there.", Won = "Eleven men see the sky again",
                Bye = new[] { "Queen: Why did your father build a gate that only a king can open?", "King: He said it was to keep the silver in. I never believed him.", "#gift", "Queen: Then strike quickly, and do not look inside for long.", "#captain", "King: It is the shortest of our roads, Captain. But the gorge is narrow, and they know it." },
                There = new[] { "Foreman: You came yourself, Sire? I sent for the hammer. I did not dare to ask for the arm.", "#look", "Foreman: They knocked until midnight. Since then nobody has knocked.", "#take", "King: Stand back. All of you.", "#deed", "Foreman: Light! There is light! Count them, somebody count them!", "#cheer", "Foreman: Eleven, Sire. All eleven.", "King: Shut it again before you sleep. And do not dig any deeper." },
                Home = new[] { "Queen: There is stone in your beard.", "King: Eleven, my love. All of them.", "Queen: And what did you see behind them?", "King: Something that did not want them to leave." },
                OnTheWay = new[] { "My father struck that gate shut with his own hands. He never said what for.", "Eleven names. I made them write them down for me. Read them, captain.", "This gorge eats the sound of the wheels. Do you notice?" },
                OnTheWayHome = new[] { "One of them kissed my boots. I have never been so ashamed.", "Twelve voices, he said. Eleven men. Do not think about it, captain.", "I heard it breathe. The mountain. Drive on." }
            },
            new Errand
            {
                Key = "beacon", Dress = new[] { Prop.Barrier, Prop.Bier, Prop.Embers, Prop.Barrier }, Title = "The Dark Beacon", Out = Road.Fort, Back = Road.Fort, Gift = Held.Lantern, Points = 500,
                Call = "Captain! No light from the border! Three nights now!",
                Reason = "The beacon of the border fort has been dark for three nights. Forty men sit there without oil and bread, and across the river the enemy counts the dark nights too. If the king himself lights it, everybody will see it.",
                Refused = "Then we will learn from the smoke what happened there.",
                Task = "Bring the king and the fire to the border fort", Place = "the border fort", Turning = "The beacon burns, and half the kingdom has seen it. So has everything that lives between here and home.", Won = "The beacon burns",
                Bye = new[] { "Queen: Send the marshal. It is his fort.", "King: The marshal says that everything is in order there. That is why I go.", "#gift", "Queen: This flame is from our own hearth. Do not let it go out.", "#captain", "King: The old war road, Captain. My men died on it once. Let us not join them." },
                There = new[] { "Castellan: Halt! Who... Sire? Forgive me. We have not seen a friend for a month.", "King: You wrote to the marshal?", "Castellan: Eleven letters, Sire. The last one with my own blood, for want of ink.", "#take", "King: He never said a word. Show me your beacon.", "#look", "Castellan: The oil is gone. We burned the tables, then the beds.", "#give", "#deed", "Castellan: They can see that from the sea!", "#cheer", "King: Eat first. Then write the twelfth letter. This one to me." },
                Home = new[] { "Queen: I stood on the wall. I saw it, small as a star.", "King: Then you know when I thought of you.", "Queen: The marshal has asked three times whether you are back.", "King: I am sure he has." },
                OnTheWay = new[] { "Here my first horse was shot under me. I was seventeen, and thought it was glorious.", "Keep the flame out of the wind, captain. She will ask me whether it went out.", "Forty men, and I learn it from a messenger who was not sent." },
                OnTheWayHome = new[] { "Look back once, captain. There. That is what a kingdom looks like.", "Eleven letters. Somebody read them, and burned them.", "They ate the bread without a word. I have never heard a better speech." }
            },
            new Errand
            {
                Key = "ship", Dress = new[] { Prop.Crate, Prop.Lantern, Prop.Crate }, Title = "The Ship Without a Shore", Out = Road.Harbour, Back = Road.Harbour, Gift = Held.Lantern, Points = 500,
                Call = "Captain! A ship is lost in the fog, with the winter grain!",
                Reason = "The harbour lantern has gone out, and somewhere on the water a ship with the grain for the whole winter goes round in circles. The lantern needs the old crystal from the king's treasury, and nobody but the king may carry it out of the castle.",
                Refused = "It will be a hungry winter, Captain. But a quiet one.",
                Task = "Bring the king and the crystal to the harbour", Place = "the harbour", Turning = "The ship has found the shore. The fishermen say that something else has followed the light.", Won = "The ship has found the shore",
                Bye = new[] { "Queen: My brother is on that ship.", "King: I know. I would go for the grain alone, but for him I hurry.", "#gift", "Queen: It has not left the treasury since the old war. It is heavier than it looks.", "#captain", "King: To the water, Captain. Keep to the planks where the reeds begin." },
                There = new[] { "Harbour mistress: Quiet, Sire. Listen. There. You can hear their bell.", "King: How long can they stay afloat?", "Harbour mistress: She has been going round since yesterday. Tonight she will find the rocks.", "#take", "#look", "Harbour mistress: Up there. My grandmother lit it, and her mother before her.", "#give", "#deed", "Harbour mistress: She turns! Look at her, she turns!", "#cheer", "Harbour mistress: Your brother-in-law waves, Sire. He is as green as the lake.", "King: Give him soup. And then let him carry sacks." },
                Home = new[] { "Queen: Is he alive?", "King: Alive, wet, and very sorry about your mother's trunk.", "Queen: I do not care about the trunk.", "King: Good. The fish have it." },
                OnTheWay = new[] { "My wife's brother cannot swim. He told me so after he had bought the ship.", "Do not follow the small lights over the reeds, captain. They are not ours.", "A crystal as old as the castle. It is warm on one side. Always the side of the water." },
                OnTheWayHome = new[] { "Bread for the whole winter. Remember this night when you eat it, captain.", "She has lit that lamp for fifty years. I have never asked for her name.", "Something swam beside the ship. They all saw it, and nobody spoke of it." }
            },
            new Errand
            {
                Key = "judge", Dress = new[] { Prop.Cage, Prop.Barrier, Prop.Lantern }, Title = "The Wrong Rope", Out = Road.OldKing, Back = Road.Forest, Gift = Held.None, Points = 450,
                Call = "Captain! They want to hang the miller before sunrise!",
                Reason = "The village well was poisoned, and the villagers have found somebody to blame: the miller. The rope hangs already. Only the king may judge over life and death, and only if he stands there himself.",
                Refused = "A rope is patient, Captain. The people are not.",
                Task = "Bring the king to the village before they hang the miller", Place = "the village", Turning = "The miller lives. Whoever really poisoned the well stood in the crowd, and has seen which way the king came.", Won = "Nobody was hanged",
                Bye = new[] { "Queen: And if he did do it?", "King: Then I will say so, and look at him while I say it.", "Queen: You are the only judge who throws up after every sentence.", "King: That is why they still send for me.", "#captain", "King: The old avenue, Captain. It is longer, but nobody will expect us there." },
                There = new[] { "Elder: Sire! We did not think... we would not have started without... well.", "King: Where is he?", "Elder: In the cellar. He says that he drank from the well himself.", "King: Did he?", "Elder: He is as ill as the others, Sire. We thought he was pretending.", "King: You found a man who was sick, and wanted to hang him for it.", "#look", "King: Take down the rope. Hang lanterns there instead.", "#deed", "#cheer", "Elder: And the poison, Sire?", "King: Came from the hills. So did I. Let us see who is still there." },
                Home = new[] { "Queen: You look well. Nobody was hanged?", "King: Nobody. They hung lanterns on the gallows.", "Queen: And the one who did it?", "King: Watched me the whole time. I felt it in my neck." },
                OnTheWay = new[] { "The kings of old had themselves carved in stone here. Look what the moss did to them.", "I once judged wrongly, captain. His name was Alan. I say it every evening.", "A whole village against one man. That is never justice. That is weather." },
                OnTheWayHome = new[] { "He kissed the miller's wife, and me too. In that order.", "Poison in a well. That is no farmer's work.", "Lanterns on a gallows. I should like to see that in every village." }
            },
            new Errand
            {
                Key = "oath", Dress = new[] { Prop.Stone, Prop.WayLamp, Prop.WayLamp, Prop.Mound }, Title = "The Oath at Midnight", Out = Road.Abbey, Back = Road.Abbey, Gift = Held.Lantern, Points = 450,
                Call = "Captain! The abbot sends for the king! It is the tenth year!",
                Reason = "Every ten years the king has to renew the oath at the grave of the first king. If nobody swears it, everything his sword has sent under the earth is free to go. It has to be done tonight, and somebody has torn the page from the calendar.",
                Refused = "The night has twelve hours, Captain. I only hope that they count like we do.",
                Task = "Bring the king to the abbey for the oath", Place = "the abbey", Turning = "The oath is sworn for ten more years. Those who had hoped for another end are still out there tonight.", Won = "The oath is renewed",
                Bye = new[] { "Queen: I counted the years. I hoped I was wrong.", "King: Last time I was young, and laughed at the words.", "#gift", "Queen: Light it at the grave. When it burns blue, do not turn round.", "#captain", "King: What walks beside us tonight has waited ten years, Captain. Do not let it be patient." },
                There = new[] { "Abbot: You have come late, Sire. The stone is already warm.", "King: Somebody hid the date from me.", "#take", "#look", "Abbot: Then they know what tonight is. Speak loudly. It is hard of hearing.", "King: What my fathers buried, I hold. What they promised, I pay. Ten years.", "#deed", "Abbot: It has heard you.", "#cheer", "King: It said something, father. What did it say?", "Abbot: It asked whether you have a son, Sire." },
                Home = new[] { "Queen: Did it burn blue?", "King: It did.", "Queen: And did you turn round?", "King: Only once, my love. Only to see whether the captain was still there." },
                OnTheWay = new[] { "I know the words. I have known them since I was six. My father woke me at night to ask for them.", "If I stumble over the oath, captain, run. Do not wait for me.", "The first king had no crown. He had a spade." },
                OnTheWayHome = new[] { "It asked whether I have a son. Drive faster.", "Ten years. Then somebody else will have to do it.", "Did you hear it too, captain? No? Good." }
            },
            new Errand
            {
                Key = "truce", Dress = new[] { Prop.Tent, Prop.Embers, Prop.Arch, Prop.Lantern }, Title = "The White Flag", Out = Road.Fort, Back = Road.Fort, Gift = Held.None, Points = 550,
                Call = "Captain! White flag at the border! He wants to speak to the king, tonight!",
                Reason = "The young king from across the river has sent a white flag to the border fort. He will wait one night, alone, and he wants peace. His own generals would kill him for it, and so would some of ours.",
                Refused = "He will not come a second time, Captain. They will see to that.",
                Task = "Bring the king to the border fort, to make peace", Place = "the border fort", Turning = "There is peace, and not everybody lives well in peace. Tonight the king is worth more dead than ever.", Won = "There is peace",
                Bye = new[] { "Queen: His father killed yours.", "King: And I killed his. Somebody has to stop counting.", "Queen: What if it is a trap?", "King: Then it is the best one I was ever offered.", "#captain", "King: Swords sheathed when we arrive, Captain. Until then: as you please." },
                There = new[] { "Castellan: He is gone, Sire. An hour ago. They had found out.", "King: Alive?", "Castellan: Alive. He left this with me, and a word: light the beacon if the king of the hills says yes.", "King: He signed it. Look at that. He writes like a schoolboy.", "#look", "King: So did I, when I was crowned. Give me the torch.", "#deed", "Castellan: There! Across the river! They have lit theirs!", "#cheer", "King: Thirty years of war, and it ends with two bonfires." },
                Home = new[] { "Queen: So quiet. What happened?", "King: Nothing. Nothing will happen now for a long time.", "Queen: Peace?", "King: I do not know yet how one lives in it. You will have to show me." },
                OnTheWay = new[] { "He is nineteen. When I was nineteen I burned down his mother's orchard.", "Some in my own castle would rather see me dead than at peace. War pays them well.", "If he offers his hand, captain, look at the other one." },
                OnTheWayHome = new[] { "Two fires. I shall have a painter paint that. Badly, probably.", "What will you do in peace, captain? Bees? I see you with bees.", "They know it by now. All who lose by it. Keep your eyes open." }
            },
            new Errand
            {
                Key = "debt", Dress = new[] { Prop.Shrine, Prop.WayLamp, Prop.Lantern }, Sky = NightMood.GreenHaze, Title = "What the Lake Lent", Out = Road.Harbour, Back = Road.Harbour, Gift = Held.Bottle, Points = 500,
                Call = "Captain! The lake has taken three boats! It wants something back!",
                Reason = "Three boats have not come home, and every net brings up the same thing: old crowns made of reed. The fishermen know what it means. The king's grandfather once took a green light out of the lake and promised to return it.",
                Refused = "The lake has time, Captain. The fishermen do not.",
                Task = "Bring the king and the green light to the harbour", Place = "the harbour", Turning = "The lake has got back what was its own. Everything that lived on that light in the marshes is hungry now.", Won = "An old debt is paid",
                Bye = new[] { "Queen: It stood beside your bed when you were a child.", "King: I could not sleep without it. Now I know why it never went out.", "#gift", "Queen: Give it back, and do not thank it for anything.", "#captain", "King: If you hear singing on the way, Captain, it is for me. Do not answer." },
                There = new[] { "Harbour mistress: You have it with you. I can tell. The boats all turned their bows to you.", "King: What do I have to do?", "Harbour mistress: What your grandfather did not. Say please, and let go.", "#take", "#look", "King: You have waited sixty years. Please. Take it, and give me my people.", "#give", "#deed", "Harbour mistress: Lights! On the water! One, two... three!", "#cheer", "Harbour mistress: All three boats, Sire. The men say they only slept.", "King: So did we all." },
                Home = new[] { "Queen: The bedroom will be dark tonight.", "King: I am sixty years old. It is time.", "Queen: I could leave a candle burning.", "King: ... One. A small one." },
                OnTheWay = new[] { "It grows brighter the nearer we come. As if it were glad.", "My grandfather never went near water again. We laughed about it.", "Do you hear that singing? No? Then I did not hear it either." },
                OnTheWayHome = new[] { "Three boats. It let them all go. It could have kept one.", "It feels lighter. I do not mean the carriage.", "Do not drink from the ponds tonight, captain." }
            },
            new Errand
            {
                Key = "song", Dress = new[] { Prop.Tent, Prop.Totem, Prop.Embers }, Title = "What the Mountain Hums", Out = Road.Mine, Back = Road.Mine, Gift = Held.Lantern, Points = 400,
                Call = "Captain! The miners have thrown down their picks! They say the mountain sings!",
                Reason = "Nobody will go into the mine any more, because something down there sings, and those who listen too long do not come up again. Without iron the castle gate will not hold another winter. If the king goes in first, they will follow him.",
                Refused = "As you wish, Captain. Then we mend the gate with wood and prayers.",
                Task = "Bring the king to the mine", Place = "the mine", Turning = "The mine works again. The song has moved. Now it is somewhere in the gorge.", Won = "The mine works again",
                Bye = new[] { "Queen: Promise me that you will not go in.", "King: Ten steps. They only have to see that I come out again.", "#gift", "Queen: Then take wax for your ears.", "#captain", "King: If I begin to hum, Captain, hit me. That is an order." },
                There = new[] { "Foreman: It began on Sunday. First Will heard it. Then all of us, in our sleep.", "King: And what does it sing?", "Foreman: That is the worst of it, Sire. It is a lullaby.", "#take", "#look", "King: Then somebody should tell it that the children have grown up. Open.", "#deed", "King: ... It has stopped.", "Foreman: He went in, and it stopped! Did you see that?", "#cheer", "King: It was not singing for you, foreman. It was looking for somebody. I said that he is not here." },
                Home = new[] { "Queen: You were humming when you came in.", "King: Was I? What?", "Queen: I do not know it. Something for children.", "King: Then sing me something else. Quickly." },
                OnTheWay = new[] { "My nurse used to sing something. I have been trying to remember it all night.", "Iron for the gate. One does not think of it, until somebody knocks.", "Talk to me, captain. About anything. Loudly." },
                OnTheWayHome = new[] { "It asked for me by the name my nurse gave me. Nobody alive knows it.", "Am I humming? Tell me if I am humming.", "Ten steps. They were the longest of my life." }
            },
            new Errand
            {
                Key = "bread", Dress = new[] { Prop.Crate, Prop.Embers, Prop.Crate, Prop.Tent }, Title = "The Last Flour", Out = Road.Forest, Back = Road.Forest, Gift = Held.Sack, Points = 450,
                Call = "Captain! The village store has burned down! They have nothing left!",
                Reason = "The corn loft of the village burned down to the ground. The castle has bread enough, but the last two carts with flour never arrived. The king says that nobody attacks a sack if a king sits on it.",
                Refused = "They have eaten their seed corn today, Captain. I thought you should know.",
                Task = "Bring the king and the flour to the village", Place = "the village", Turning = "The village has bread. Two carts of flour still stand somewhere in the forest, and whoever stopped them is not far from there.", Won = "The village has bread",
                Bye = new[] { "Queen: You want to sit on a sack of flour. In front of everybody.", "King: Two carts did not get through. This one will.", "#gift", "Queen: The cook has hidden honey cakes in it. For the children, she says.", "#captain", "King: Guard the sack, Captain. Me too, if there is time." },
                There = new[] { "Elder: Sire... we have nothing to offer you. Not even a chair.", "King: I have been sitting all night. On this.", "#take", "Elder: Flour. Is that all flour?", "#give", "King: And honey cakes, if the king has not found them all on the way.", "#look", "Elder: Light the lanterns! Wake the children! Light everything!", "#deed", "#cheer", "Elder: The fire in the loft, Sire. It was laid. We found the torch.", "King: Keep the torch. I collect such things now." },
                Home = new[] { "Queen: You are white from head to foot.", "King: The sack had a hole. We left a trail a child could follow.", "Queen: And did anybody follow it?", "King: Ask the captain. The captain looks tired." },
                OnTheWay = new[] { "A king on a flour sack. My tutor would weep.", "Smell that? Honey cakes. I did not take one. I took two.", "Two carts, four men, eight horses. Somebody here is eating well." },
                OnTheWayHome = new[] { "They baked at once. In the middle of the night, all of them together.", "A little boy gave me half of his cake back. Half, captain!", "Somebody burns bread. I want to look him in the eye once." }
            },
            Candle(), Letters(), Lamps(), Glass(), Whisper(), Irons(), Singer(), Child(), Prey(), Trap(), Herbs()
        };
    }
}
