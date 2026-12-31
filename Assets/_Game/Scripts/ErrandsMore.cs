using UnityEngine;

namespace ProtectTheKing
{
    /// The errands that ask for more than to arrive. What each of them asks is its Rule, see MissionRules. The signs #down (he who rode along gets down) and #horn belong to them.
    public static partial class Campaign
    {
        static Color warm => new Color(1, 0.66f, 0.34f);
        static Color pale => new Color(0.62f, 0.82f, 1);
        static Color green => new Color(0.62f, 0.95f, 0.7f);

        static Errand Candle() => new Errand
        {
            Key = "candle", Title = "As Long as It Burns", Out = Road.Fort, Back = Road.Fort, Gift = Held.Bottle, Points = 550, Rule = Rule.Candle, Works = false,
            Host = "Tired watchman", At = Activity.Warm, Dress = new[] { Prop.Bier, Prop.Tent, Prop.Lantern, Prop.Bier, Prop.Embers, Prop.Crate }, Glow = warm,
            How = "The candle burns while the wheels stand still. Keep the king moving.",
            Call = "Captain! The old marshal is dying at the border! He asks for the king!",
            Reason = "The old marshal taught the king to ride and to lose. Tonight he is dying at the border fort, and he has something to say that he will tell nobody else. The healer has lit a candle beside his bed. He says that the old man will last as long as it does.",
            Refused = "Then he will tell it to the wall, Captain.",
            Task = "Bring the king to the old marshal before the candle has burned down", Place = "the border fort", Won = "He came in time", Else = "He came too late",
            Turning = "The old man has spoken. What he said weighs more than he did, and there are people who would pay for it not to reach the castle.",
            Bye = new[] { "Queen: You were always afraid of him.", "King: I still am. That is why I must not be late.", "#gift", "Queen: For the pain. And tell him that I have forgiven him the dancing.", "#captain", "King: Do not stop for anything that can be left standing, Captain." },
            There = new[] { "Tired watchman: It still burns, Sire. A finger high. Come, quickly.", "#look", "King: Marshal. You are lying down. I have never seen that.", "#take", "#give", "Tired watchman: He wants you to bend down, Sire. He has no voice left.", "King: ... Say that again. ... My own brother?", "#deed", "Tired watchman: He is smiling. He has not done that since the war.", "King: He always smiled when somebody else had the problem." },
            ThereElse = new[] { "Tired watchman: Sire... it went out. Not long ago. He held on to the edge of the bed.", "#look", "King: Did he say anything?", "Tired watchman: Your name. And that you were always late for lessons.", "#take", "King: Then he will wait a little longer. Leave me alone with him.", "#deed", "Tired watchman: There was a letter under his pillow. It is for you.", "King: He knew that I would not make it. He knew me well." },
            Home = new[] { "Queen: Was he still...", "King: He was. He told me who sold our plans in the old war.", "Queen: Who?", "King: Shut the door first." },
            HomeElse = new[] { "Queen: I lit a candle here too. It went out at midnight.", "King: Ours did as well.", "Queen: And his secret?", "King: It is in this letter. I have not dared to open it." },
            OnTheWay = new[] { "He threw me into the river to teach me to swim. Then he jumped in after me. He could not swim.", "How high is the candle now, captain? No. Do not tell me.", "Every time we stand, I hear it drip." },
            OnTheWayHome = new[] { "He weighed nothing any more. A man who carried two of us out of the fire.", "I will need new locks, captain. And new friends.", "He said that I ride like a sack. His last word on that." }
        };

        static Errand Letters() => new Errand
        {
            Key = "letters", Title = "Five Letters", Out = Road.Forest, Back = Road.OldKing, Gift = Held.Basket, Points = 500, Rule = Rule.Gather, Works = false,
            Need = 5, Thing = Prop.Letter, Needs = "Letters", Doing = "pick up the letter", Host = "Miller", At = Activity.Eat, Dress = new[] { Prop.Arch, Prop.Lantern, Prop.Crate, Prop.Embers, Prop.Lantern }, Glow = warm,
            How = "Five letters lie scattered beside the road. Look for a faint light.",
            Finds = new[] { "\"To Marthe. I am alive. I have all my fingers but one.\"", "\"To my father. I was not brave. But I was not the first who ran.\"", "\"To Anna. If you have married the cooper by now, I understand it.\"", "\"To whoever finds my mother. Tell her that I ate well.\"" }, AllFound = "\"To Till, who is five. The knife is yours now.\" That was the last of the letters.",
            Call = "Captain! They have torn the post rider off his horse!",
            Reason = "The first letters from the army in two years, and the rider was robbed on the forest road. They took his boots and threw the letters away. In the village they stand at the gate every evening and wait for him. The king wants to pick them up and be the postman.",
            Refused = "I will tell them that there was no post, Captain. Again.",
            Task = "Find the lost letters on the way, and bring them to the village", Place = "the village", Won = "The letters have arrived", Else = "Some letters have arrived",
            Turning = "Everybody in the village has read aloud tonight. Now those who robbed the rider know what was in his bag, and who has it.",
            Bye = new[] { "Queen: A king who carries letters.", "King: They have carried my taxes for twenty years.", "#gift", "Queen: A basket, so that you do not lose them again.", "#captain", "King: White paper on black ground, Captain. You have the better eyes." },
            There = new[] { "Miller: The post? You, Sire? Is that a joke?", "King: Your handwriting is better than your road. Come here, all of you.", "#take", "#give", "Miller: Marthe! Marthe, he has all his fingers! No, wait. All but one.", "#look", "King: Read them slowly. They cost a pair of boots.", "#deed", "#cheer", "Miller: There is one for me. I did not think that there would be one for me." },
            ThereElse = new[] { "Miller: The post? You, Sire?", "King: What we have found of it. I am sorry.", "#take", "#give", "Miller: Not one for Marthe? Look again. Please.", "King: Tell her that no letter is not a bad letter. It is only a bad road.", "#look", "#deed", "Miller: I will tell her that you looked for it yourself. That is something." },
            Home = new[] { "Queen: Did they cry?", "King: All of them. Me too, and none were for me.", "Queen: Here is one for you. It lay on the threshold.", "King: No name on it. That is never good news." },
            HomeElse = new[] { "Queen: You have mud on your knees.", "King: I looked for paper. A woman there still waits.", "Queen: We will send people out by daylight.", "King: No. I will go myself again." },
            OnTheWay = new[] { "One must not read other people's letters. What does it say?", "Twenty years on the throne, and nobody has written to me who wanted nothing.", "They threw away the letters and kept the boots. I cannot even be angry." },
            OnTheWayHome = new[] { "She read it out three times. The third time she laughed.", "I should write to somebody. Whom does one write to as a king?", "The boy has the knife now. He cut himself at once, and was very proud." }
        };

        static Errand Lamps() => new Errand
        {
            Key = "lamps", Title = "The Pilgrims' Lights", Out = Road.Abbey, Back = Road.Abbey, Gift = Held.Lantern, Points = 500, Rule = Rule.Lamps, Works = false,
            Need = 5, Thing = Prop.WayLamp, Needs = "Lamps lit", Doing = "light the lamp", Host = "Pilgrim", At = Activity.Candle, Dress = new[] { Prop.WayLamp, Prop.Lantern, Prop.Shrine, Prop.WayLamp, Prop.Embers, Prop.Tent }, Glow = warm,
            How = "Five dead lamps stand along the road. Light them, so that others find the way.",
            Finds = new[] { "It takes the flame at once, as if it had only waited to be asked.", "Somebody has scratched a name into the post. A pilgrim, long ago.", "Far behind you the last one still burns. You can see it from here.", "The wick was dry. Your men warm their hands on it for a moment." }, AllFound = "The last lamp burns. From the hills it must look like a string of pearls.",
            Call = "Captain! Forty pilgrims are lost in the southern hills!",
            Reason = "Forty pilgrims were on their way to the abbey when the lamps on their road went out, one after the other. Now they stand somewhere in the dark and do not dare to take a step. The first king lit those lamps with his own hand. It would be fitting if the last one did it too.",
            Refused = "They sing, so that they do not lose each other. One hears fewer voices every hour.",
            Task = "Light the wayside lamps, and bring the king to the abbey", Place = "the abbey", Won = "The pilgrims have found the way", Else = "Some of them have found the way",
            Turning = "The lamps burn all the way down to the plain. Whoever loves the dark has every reason to be angry tonight.",
            Bye = new[] { "Queen: You could send lamplighters.", "King: They sent some. That is how the lamps went out.", "#gift", "Queen: From our kitchen fire. It has burned since we married.", "#captain", "King: I hold the flame, Captain, and you hold the rest away from me." },
            There = new[] { "Pilgrim: There was a light. And then another one. We only had to walk.", "King: How many are you?", "Pilgrim: Forty, Sire. We have counted three times, and it was forty every time.", "#take", "#look", "King: Then this one is the last. Here, light it. You have earned it.", "#give", "#deed", "Pilgrim: My grandmother told me that a king did this once. I thought that it was a story.", "#cheer" },
            ThereElse = new[] { "Pilgrim: We saw a light, Sire. And then none for a long time.", "King: How many are you?", "Pilgrim: Thirty-one. The others would not go on into the dark.", "#take", "#look", "King: Then we leave this one burning all night. They will see it when the fog lifts.", "#give", "#deed", "Pilgrim: I will sit beside it. Somebody has to put in wood." },
            Home = new[] { "Queen: One can see them from the tower. A whole row.", "King: Forty people, and not one asked what I wanted for it.", "Queen: What did you want for it?", "King: To see that row from the tower. Come." },
            HomeElse = new[] { "Queen: One can see lights from the tower. With gaps.", "King: Nine are still out there.", "Queen: The gate stays open tonight.", "King: And every candle in every window. All of them." },
            OnTheWay = new[] { "The first king lit them because he was afraid of the dark. That is not in the books.", "Every lamp has a number. I had not known how many there are.", "Look round, captain. It looks as if somebody lived here." },
            OnTheWayHome = new[] { "Do you see it? We need no map. We have left one.", "If one of them goes out, we stop. I mean it.", "An old man kissed the lamp post. Not me. The post. Quite right." }
        };

        static Errand Glass() => new Errand
        {
            Key = "glass", Title = "Eight Small Suns", Out = Road.Mine, Back = Road.Mine, Gift = Held.Crate, Points = 450, Rule = Rule.Cargo, Works = false,
            Need = 8, Needs = "Glasses", Host = "Old miner", At = Activity.Rails, Dress = new[] { Prop.Crate, Prop.Lantern, Prop.Crate, Prop.Lantern, Prop.Crate, Prop.Embers }, Glow = warm,
            How = "Hard blows against the carriage break the glass. Half of it must arrive.",
            Call = "Captain! The miners sit in the dark! Their lamps have burst!",
            Reason = "In the deepest shaft there is a breath that puts out every open flame. Only behind thick glass does a light live down there, and last night all the glasses burst at once. The castle has eight left. They ride on the king's knees, wrapped in his winter coat.",
            Refused = "Then they will dig by touch, Captain.",
            Task = "Bring the lamp glasses to the mine unbroken", Place = "the mine", Won = "There is light in the deep shaft", Else = "There is a little light in the shaft",
            Turning = "Deep down there is light again. What had burst the glasses did not wait for it. It has come up.",
            Bye = new[] { "Queen: That is your good coat.", "King: It is the only thing in this castle softer than the cook.", "#gift", "Queen: My grandmother drank from the ninth. That is why there are eight.", "#captain", "King: No stone, no root, no blow, Captain. I am a china cupboard tonight." },
            There = new[] { "Old miner: Do not rattle, Sire. I can hear it if one is cracked.", "#take", "King: Well?", "Old miner: Hush. ... That is a good sound. That is a very good sound.", "#give", "#look", "Old miner: Light one, boy. Slowly. Down you go.", "#deed", "Old miner: See that? It stands still. It does not even tremble. Eight small suns.", "King: Count them again before you thank me." },
            ThereElse = new[] { "Old miner: I heard you coming, Sire. I heard it in every bend.", "#take", "King: How many?", "Old miner: Three that are whole. One that I can mend, if my hand is steady.", "#give", "#look", "Old miner: Then we go down in turns. It is better than singing in the dark.", "#deed", "King: I will send you the windows of my bedroom, if I must." },
            Home = new[] { "Queen: And my coat?", "King: Your coat? You said that it was mine.", "Queen: It has a burn in the sleeve.", "King: That was the first of the suns. It wanted to see who I am." },
            HomeElse = new[] { "Queen: You are bleeding.", "King: Glass. I held on too tightly.", "Queen: To a lamp?", "King: To the five that I did not bring there." },
            OnTheWay = new[] { "If I hold my breath, they stop ringing. Then I need to breathe.", "I have carried a crown for thirty years. This is harder.", "Tell them out there that they may hit me. But not the coat." },
            OnTheWayHome = new[] { "He can hear a crack in a glass. I wish that I had such a man at court.", "It came up past us, captain. I felt it on my neck. Cold, and in no hurry.", "Now that nothing rings any more, I miss it." }
        };

        static Errand Whisper() => new Errand
        {
            Key = "whisper", Title = "Nobody Was Here", Out = Road.Harbour, Back = Road.Harbour, Gift = Held.Sack, Points = 600, Rule = Rule.Secret, Works = false,
            Host = "Skipper", At = Activity.Boat, Dress = new[] { Prop.Crate, Prop.Lantern, Prop.Crate, Prop.Barrier }, Glow = pale, Sky = NightMood.Overcast,
            How = "Covered lamps, soft steps. Every long fight is heard far away.",
            Call = "Captain. Not so loud. Come here. Closer.",
            Reason = "Across the water sits a princess who is to marry a man she fears. Tonight a boat has brought her as far as the harbour, and only the king can grant her shelter. If anybody learns that he was there, it means war. So he was never there. The lamps are covered, and nobody will blow a horn.",
            Refused = "I was not here, Captain. And you have heard nothing.",
            Task = "Bring the king to the harbour and home again, unnoticed", Place = "the harbour", Won = "Nobody was here", Else = "It will be known by the morning",
            Turning = "She is safe in a house without a number. Now the king has to get home as he came: dark, quiet, and never seen.",
            Bye = new[] { "Queen: Where are you going?", "King: Nowhere. I am in bed with a cold.", "#gift", "Queen: Then you will need my old travelling dress. Not for you.", "#captain", "King: Tonight we are a cart full of turnips, Captain. Turnips do not shout." },
            There = new[] { "Skipper: Turnips?", "King: Turnips.", "Skipper: Then come closer, Sire. She sits in the boat, under the sail. She has not said a word for two days.", "#look", "King: Child. In my house nobody marries whom he does not want. Here. It is warm, and it has pockets.", "#take", "#give", "#deed", "Skipper: She laughed. Did you hear it? Pockets, she said.", "King: I heard nothing, skipper. Nobody was here." },
            ThereElse = new[] { "Skipper: You bring half the forest with you, Sire! They know it already, over there!", "King: Is she here?", "Skipper: Under the sail. We have to bring her away at once, further than we wanted.", "#look", "King: Child, I had hoped to do this quietly. Now we do it quickly.", "#take", "#give", "#deed", "Skipper: By morning there will be a letter on your table. With a very big seal." },
            Home = new[] { "Queen: How is your cold?", "King: Much better. I slept the whole night.", "Queen: There are reeds in your hair.", "King: ... A very lively dream." },
            HomeElse = new[] { "Queen: The ambassador is waiting. He has not even taken off his gloves.", "King: So they know.", "Queen: What will you tell him?", "King: That I had a cold, and turnips. And then I will put my sword on the table." },
            OnTheWay = new[] { "Whisper, captain. I like this. I should have been a thief.", "A cart full of turnips, with twenty turnips walking beside it. Very natural.", "Her father was my friend. That makes it worse." },
            OnTheWayHome = new[] { "She asked whether she may grow beans at our place. I said that she may grow what she likes.", "Is anybody behind us? Do not turn round so clearly.", "If I sneeze now, there is war. Do you feel how it tickles?" }
        };

        static Errand Irons() => new Errand
        {
            Key = "irons", Title = "The Man Who Counts Knots", Out = Road.Fort, Back = Road.Fort, Gift = Held.None, Points = 550, Rule = Rule.Rider, Trouble = Trouble.Rope, Works = false,
            Looks = "Young Man", Name = "Prisoner", Needs = "The ropes hold", Cries = "He calls his friends", Doing = "tie the ropes tighter", Host = "Lookout", At = Activity.Talk,
            Dress = new[] { Prop.Cage, Prop.Barrier, Prop.Lantern, Prop.Cage, Prop.Barrier, Prop.Embers }, Glow = warm,
            How = "He works at his ropes whenever nobody looks. Go to him behind on the carriage.",
            Finds = new[] { "Not so tight. I have to play the lute with those.", "Ah. The good knot. Who taught you that one?", "You are quick. I like that. My friends are quicker.", "Forty-two. I count your knots, captain. It passes the time." },
            Talks = new[] { "Do you know what the king paid for you, captain? I know what somebody would pay for him.", "That lamp there. We put it out twice last week. You always light it again. It is touching.", "I had a farm once. Then a king rode over it. Not this one. One like him.", "They will not hang me at the fort. They will want to know who opened the gate to us.", "Your man on the left limps. I only say it. Others see it too." },
            Warns = "The prisoner is doing something behind his back", TooLate = "He had a hand free, and whistled. Somebody has whistled back.",
            Call = "Captain! We have caught the one who opens every lock!",
            Reason = "The man who opened the castle gate to the enemy has been caught, asleep in the king's own hay. He knows who paid him, and he will only say it to the garrison at the border, face to face with the man he names. He is polite, he is clever, and no lock has ever held him.",
            Refused = "Then I will sit on him tonight, Captain. That is the only thing that works.",
            Task = "Bring the prisoner to the border fort, and the king with him", Place = "the border fort", Won = "The prisoner has spoken", Else = "The prisoner has slipped away",
            Turning = "The prisoner has pointed at a man, and the man has run into the night. He has friends on this road, and he has a head start.",
            Bye = new[] { "Queen: He bowed to me. With his hands tied behind his back.", "King: He has better manners than most who are free.", "Queen: Count your rings when you are there.", "#captain", "King: Look at his hands, Captain, not at his face. The face is very pleasant." },
            There = new[] { "Lookout: Is that him? I thought that he would be bigger.", "#down", "King: Well? You wanted a wall full of soldiers. Here it is.", "Lookout: He is looking at somebody. Sire, he is looking at the quartermaster!", "#look", "King: Hold that man. Not this one. That one!", "#horn", "#deed", "Lookout: He runs! Over the wall! After him!", "King: Let him run. Now everybody knows his face. Untie the other one. He has kept his word." },
            ThereElse = new[] { "Lookout: Sire... there is only a rope on your carriage.", "#look", "King: Tied in a bow. How kind of him.", "Lookout: And a piece of paper. \"The one you want has a key to the bread store.\"", "King: The quartermaster. He told us after all.", "#horn", "#deed", "Lookout: The man is gone. An hour ago, with the cash box.", "King: Then we have lost two, and know both of them. I have had worse nights." },
            Home = new[] { "Queen: Are your rings all there?", "King: All ten.", "Queen: You left with nine.", "King: ... So I did. He must have liked me." },
            HomeElse = new[] { "Queen: How many rings?", "King: Seven.", "Queen: Seven?", "King: He left me the ugly ones. The man has taste." },
            OnTheWay = new[] { "He sings behind there. He knows all the verses that I have forgotten.", "Never play cards with him, captain. I speak from experience. Since noon.", "He asked me why nobody has oiled the back door. I had no answer." },
            OnTheWayHome = new[] { "The quartermaster has eaten at my table for eleven years.", "A thief kept his word tonight, and a man with a medal did not.", "It has become very quiet behind us. I miss him a little." }
        };

        static Errand Singer() => new Errand
        {
            Key = "singer", Title = "The Loudest Guest", Out = Road.OldKing, Back = Road.OldKing, Gift = Held.None, Points = 500, Rule = Rule.Rider, Trouble = Trouble.Song, Works = true,
            Looks = "Lute Player", Name = "Singer", Needs = "The singer is quiet", Cries = "The singer sings!", Doing = "listen to him for a moment", Host = "Widow", At = Activity.Ring,
            Dress = new[] { Prop.Arch, Prop.Lantern, Prop.Arch, Prop.Lantern, Prop.Embers, Prop.Crate }, Glow = new Color(1, 0.72f, 0.5f), Sky = NightMood.Starry,
            How = "When he is bored he sings, and everything hears him. Give him some company.",
            Finds = new[] { "An audience! Well. I can also hum.", "You understand me. Nobody out here understands me.", "Quietly? I do not know that word, but I will try it out.", "Very well. I save my voice for the bride." },
            Talks = new[] { "I once sang a bear to sleep. Or he was full. It was hard to tell.", "What rhymes with carriage? Marriage. You see? The work is nearly done.", "Your king taps with his foot. I can feel it through the wood.", "Why do they all hold spears? Nobody dances with a spear.", "I am not afraid of the dark. The dark is afraid of the third verse." },
            Warns = "The singer clears his throat", TooLate = "\"The knight he rode, the knight he fell...\" All the forest can hear it.",
            Call = "Captain! A wedding! And the only singer in the country is far too loud!",
            Reason = "For the first time in three years there is a wedding in the village. The bride has only one wish: the famous singer from the castle. He is willing, he is vain, and he cannot be quiet for longer than two minutes. The king was invited as well. He is afraid that he will have to dance.",
            Refused = "I will not be the one who tells the bride, Captain.",
            Task = "Bring the singer and the king to the wedding in the village", Place = "the village", Won = "The village has danced", Else = "The village has danced, a little hoarsely",
            Turning = "They will dance until the morning. The music carries far over the woods, and not everybody who hears it has been invited.",
            Bye = new[] { "Queen: You will have to dance.", "King: I am the king. I may refuse.", "Queen: The bride is eighty. Her husband came back from the war after forty years. You will dance.", "#captain", "King: Keep the singer alive, Captain. And if it can be done, quiet." },
            There = new[] { "Widow: You have come! Both of you! And he is not even hoarse!", "#down", "King: He is only beginning, I fear.", "Widow: We have waited forty years for this evening, Sire. We can wait for the second verse.", "#look", "King: Then light everything that burns. And somebody hold my crown.", "#deed", "#cheer", "Widow: Left foot, Sire! The other left foot!" },
            ThereElse = new[] { "Widow: You have come! But what is the matter with him?", "#down", "King: He sang. The whole way. Against my advice, and against wolves.", "Widow: He has no voice left? None at all?", "King: He can clap. And I know a song with forty verses. I know three of them.", "#look", "#deed", "#cheer", "Widow: It is the worst singing I have ever heard, Sire. Do not stop." },
            Home = new[] { "Queen: And? Did you dance?", "King: With the bride. She led.", "Queen: And your feet?", "King: She is eighty, my love, and wears wooden shoes." },
            HomeElse = new[] { "Queen: You are hoarse.", "King: I sang. At a wedding. In front of people.", "Queen: Did nobody stop you?", "King: They cried. I have decided that it was for joy." },
            OnTheWay = new[] { "If he starts the third verse again, captain, I walk.", "Forty years he was away. She laid a plate for him every evening. Every evening.", "What do wolves think of this music? We shall find out." },
            OnTheWayHome = new[] { "She led, captain. I have never been led so well.", "Now I have the song in my head. All of it. For ever.", "He has decided to stay there. The village does not know it yet." }
        };

        static Errand Child() => new Errand
        {
            Key = "child", Title = "The Boy Who Stopped Talking", Out = Road.Mine, Back = Road.Mine, Gift = Held.Bread, Points = 500, Rule = Rule.Rider, Trouble = Trouble.Cold, RidesHome = true, Works = false,
            Looks = "Listening Child 2", Name = "Tom", Needs = "Tom is warm", Cries = "Tom is freezing", Doing = "wrap the blanket round him", Host = "Miner's wife", At = Activity.Warm,
            Dress = new[] { Prop.Bier, Prop.Lantern, Prop.Embers, Prop.Shrine, Prop.Crate }, Glow = warm,
            How = "The boy behind on the carriage gets cold, and faster when he is afraid. Look after him.", Again = "",
            Finds = new[] { "He nods.", "He holds on to your sleeve for a moment.", "He points at the lamps, and counts them on his fingers.", "\"... Warm.\" It is the first word that you hear from him." },
            Talks = new[] { "He looks at your sword, and then quickly away.", "He has drawn something on the misty window. It has too many arms.", "He hums. Three notes, always the same three.", "He has fallen asleep sitting up. No. Not quite." },
            Warns = "Tom's lips are blue", TooLate = "Tom does not hold on to the rail any more. Hurry, he needs the blanket.",
            Call = "Captain! They have found a child in the closed shaft!",
            Reason = "Behind a wall that was bricked up a hundred years ago, the miners have found a living boy. He does not speak, he is as cold as a stone, and he draws the same thing on every wall. The healer cannot leave the castle. So the king goes and fetches the boy.",
            Refused = "He sits there and looks at the road, Captain. As if he knew that somebody would come.",
            Task = "Bring the king to the mine, and the boy home to the healer", Place = "the mine", Won = "The boy comes along", Else = "The boy comes along",
            Turning = "The boy sits wrapped up behind on the carriage. He has not looked back once. Something else does nothing but look after him.",
            Bye = new[] { "Queen: A hundred years behind a wall?", "King: So they say. He asked for bread with his hands. That is no ghost.", "#gift", "Queen: With honey. No child can stay silent for ever with honey on its fingers.", "#captain", "King: There empty, Captain, and home with a child. The second half is the important one." },
            There = new[] { "Miner's wife: He lets nobody near the fire, Sire. He sits before it and keeps guard.", "King: Good evening. I am the king. That is not as important as it sounds.", "#look", "Miner's wife: He looks at you! He has never looked at anybody!", "#take", "King: Bread. With honey. I had to promise not to eat it myself.", "#give", "#deed", "Miner's wife: He takes your hand. Go, Sire. Go quickly, before he thinks better of it.", "King: Come, Tom. I think that your name is Tom." },
            Home = new[] { "Queen: Is that him?", "King: He talked on the last mile. He said that we should drive faster.", "Queen: Why?", "King: He did not say. But I drove faster." },
            HomeElse = new[] { "Queen: Give him to me. He is as cold as ice!", "King: The healer. Quickly. He held out as long as he could.", "Queen: He breathes. He breathes, my love.", "King: I will never again be too proud to turn back for a blanket." },
            OnTheWay = new[] { "What does one talk about with a child who does not talk? I shall ask him about horses.", "I was lost in a cellar once. For an hour. I still hear the door.", "A hundred years. He will not know who my father was. How restful." },
            OnTheWayHome = new[] { "He drew it on my window. It has too many arms. Drive on.", "He holds the reins of the air. He wants to be a coachman, I think.", "He is counting something out there, captain. He counts the same ones again and again." }
        };

        static Errand Prey() => new Errand
        {
            Key = "prey", Title = "Mother Hollow", Out = Road.Abbey, Back = Road.Abbey, Gift = Held.Staff, Points = 600, Rule = Rule.Hunt, Works = false,
            Need = 3, Thing = Prop.Track, Needs = "Tracks", Prey = "Mother Hollow", PreyKind = "Stalker", Doing = "look at the track", Host = "Grave digger", At = Activity.Grave,
            Dress = new[] { Prop.Mound, Prop.Lantern, Prop.Stone, Prop.Mound, Prop.WayLamp, Prop.Stone }, Glow = pale,
            How = "Read three of her tracks: they tell where she is soft. Then she will come.", Again = "Mother Hollow still walks. She knows by which road you go home.",
            Finds = new[] { "Deep, and only on one side. She limps.", "A torn shawl, and drag marks. She carried something heavy and did not set it down." }, AllFound = "The third track is fresh. Now you know where she is soft. She is near.",
            Call = "Captain! She has been seen again! At the graves of the abbey!",
            Reason = "For seven winters something has come down from the hills and taken whoever walked alone on the pilgrims' road. They call it Mother Hollow. It limps, it hums, and it fears nobody. The king's nurse was the first. He has decided that there will not be an eighth winter.",
            Refused = "Then bolt the doors, Captain. She counts those too.",
            Task = "Find Mother Hollow on the pilgrims' road, and end it", Place = "the abbey", Won = "Mother Hollow is dead", Else = "Mother Hollow got away",
            Turning = "Seven names have been read aloud at the abbey. The road home is the same, but it is not the same any more.",
            Bye = new[] { "Queen: Hunters went out four times.", "King: Hunters want the skin. I want to have it over.", "#gift", "Queen: Your nurse's staff. You kept it all these years?", "#captain", "King: She does not hide from us, Captain. That is what we shall use." },
            There = new[] { "Grave digger: Is it true? I heard it scream, and then nothing any more.", "King: It is true. How many lie here because of her?", "Grave digger: Seven, Sire. I dug every one of them, and three are empty.", "#look", "#take", "King: Then plant this here. She would have liked to know that somebody came.", "#give", "#deed", "Grave digger: I had already begun the eighth. I will fill it in again. Gladly." },
            ThereElse = new[] { "Grave digger: She was here, Sire. Before you. She stood there and hummed.", "King: Where?", "Grave digger: At the open one. It is the eighth. I dig it every autumn, to be ready.", "#look", "#take", "King: Leave it open. Tonight it will be hers.", "#give", "#deed", "Grave digger: She went down to the road again. She goes where you go." },
            Home = new[] { "Queen: Is it over?", "King: It is over. The captain did it. I held the lantern, and was very brave.", "Queen: What was she?", "King: Old. And hungry. And at the end only tired." },
            HomeElse = new[] { "Queen: You did not find her.", "King: She found us. And then she went.", "Queen: Then there will be an eighth winter.", "King: Yes. And I will be there again." },
            OnTheWay = new[] { "My nurse went out for milk. It was snowing. One does not forget the snow.", "It limps, they say. An arrow of my father's. He aimed too low.", "If you hear humming, captain, it is not me this time." },
            OnTheWayHome = new[] { "Seven names. I have written them on my sleeve.", "I thought that I would feel something. I feel hungry.", "Listen how loud the owls are. They have not done that for years." }
        };

        static Errand Trap() => new Errand
        {
            Key = "trap", Title = "A Letter in a Fine Hand", Out = Road.Harbour, Back = Road.Harbour, Gift = Held.None, Points = 600, Rule = Rule.Trap, Works = false,
            Prey = "The Letter Writer", PreyKind = "Thief", Host = "Fishwife", At = Activity.Warm, Dress = new[] { Prop.Skeleton, Prop.Barrier, Prop.Totem, Prop.Barrier, Prop.Crate, Prop.Skeleton }, Glow = pale, Sky = NightMood.GreenHaze,
            How = "Nobody at the castle knows this handwriting. Be ready for anything there.", Again = "The Letter Writer waits on this road, and wants to see his work finished.",
            Call = "Captain! A letter from the harbour! They invite the king to a feast!",
            Reason = "The fishermen have had the best catch of their lives and invite the king to eat with them. The letter is friendly, the spelling is perfect, and it smells of roses. The king is pleased. The queen has turned it round three times and asks since when the harbour owns a pen.",
            Refused = "I will write that he is ill, Captain. If I find somebody who can write.",
            Task = "Bring the king to the feast at the harbour", Place = "the harbour", Won = "The trap was sprung", Else = "The trap was sprung",
            Turning = "There was no feast. Somebody wrote a letter, and paid for it, and waited. He is not far away: such people like to look at their work.",
            Bye = new[] { "Queen: Fishermen do not write \"most humbly\".", "King: Perhaps they had somebody help them.", "Queen: That is exactly what I am afraid of.", "#captain", "King: I know, Captain. I can smell the roses too. But whoever wrote that wants to see me. So do I want to see him." },
            There = new[] { "Fishwife: What do you want here? Who are you? Go away, go away from the light!", "King: You have invited me. To a feast.", "Fishwife: Feast? We have eaten nothing for two days. They sit in our houses, Sire! They told us to keep still!", "#look", "King: How many?", "Fishwife: All of them. All of them, Sire.", "#horn", "King: Captain! To me!" },
            Home = new[] { "Queen: How was the fish?", "King: There was none. But I met the author.", "Queen: And his handwriting?", "King: Very fine. It will not write again." },
            HomeElse = new[] { "Queen: How was the fish?", "King: You were right. About everything. Do not say it.", "Queen: Did you see who wrote it?", "King: Only his back. He has time, he thinks. So do I." },
            OnTheWay = new[] { "\"Most humbly.\" No fisherman has ever been humble towards me. I liked that.", "Roses, in this season. Somebody owns a glass house.", "I put on my good boots for it. So that they see that I believed it." },
            OnTheWayHome = new[] { "They had not eaten for two days, and she sent me away from the light. To save me.", "The next invitation I will let the cook taste.", "He dots his letters like a man with a teacher. I shall look at some old school books." }
        };

        static Errand Herbs() => new Errand
        {
            Key = "herbs", Title = "What Grows at Night", Out = Road.Forest, Back = Road.Forest, Gift = Held.Basket, Points = 500, Rule = Rule.Gather, Works = false,
            Need = 6, Thing = Prop.Herb, Needs = "Moonwort", Doing = "pick the moonwort", Host = "Healer", Dress = new[] { Prop.Bier, Prop.Lantern, Prop.Bier, Prop.Embers, Prop.Bier, Prop.Tent, Prop.Crate }, Glow = green,
            How = "Six bunches of moonwort grow beside the road. They shine a little in the dark.",
            Finds = new[] { "It smells of snow. The stalks are warm.", "It closes in your hand, as if it were tired.", "Something has bitten off half of it. Something with good teeth.", "The king holds out the basket through the window like a boy.", "It grows on a grave. You say thank you, just in case." }, AllFound = "The basket is full, and shines through the wicker. The whole cabin is green.",
            Call = "Captain! Half the village lies in bed, and nobody wakes up!",
            Reason = "In the village people fall asleep and do not wake up again. They smile, that is the worst of it. The healer knows a plant against it. It grows only on the forest road, only at night, and it wilts within hours. So somebody has to pick it on the way, and drive on at once.",
            Refused = "They sleep well, Captain. Better than you will.",
            Task = "Pick moonwort on the way, and bring it to the village", Place = "the village", Won = "The village has woken up", Else = "Some of them have woken up",
            Turning = "They are awake, and all of them dreamed the same: a tall man who closed one door after the other. He is said to have looked very much annoyed at the end.",
            Bye = new[] { "Queen: If you smell it for too long, you fall asleep yourself.", "King: Then talk to me the whole way.", "#gift", "Queen: I am not coming with you. Talk to the captain.", "#captain", "King: Little green lights, Captain. Not the ones that blink. The others." },
            There = new[] { "Healer: Do you have it? How much? Is it still shining?", "#take", "King: Six. One was half eaten.", "Healer: By whom? No, I do not want to know it. Give it to me.", "#give", "#look", "Healer: Under the tongue. Now we wait. Count with me, Sire.", "King: One. Two. Three. ... Captain, that man there has moved.", "#deed", "Healer: They are waking up! Open the windows! Make a noise, all of you!", "#cheer" },
            ThereElse = new[] { "Healer: Is that all?", "#take", "King: It is all that we have found.", "Healer: Then the children first. The others must sleep one more night.", "#give", "#look", "King: And if they do not want to wake up tomorrow?", "Healer: Then I will shout at them, Sire. I am good at that.", "#deed", "Healer: There. The little one opens her eyes. That is a beginning." },
            Home = new[] { "Queen: You are yawning.", "King: I held the basket. All the way.", "Queen: What did you dream of?", "King: Of a door. I was on the right side of it." },
            HomeElse = new[] { "Queen: You are yawning.", "King: Not all of them woke up. I should have looked better.", "Queen: The gardeners say that it also grows by our well.", "King: Then nobody sleeps tonight. Fetch a basket." },
            OnTheWay = new[] { "Talk to me, captain. About anything. My eyes are so...", "The basket hums. I hope that it is the basket.", "Green on black. My tailor would love it." },
            OnTheWayHome = new[] { "They all dreamed the same dream. I do not like it when people agree so well.", "He closed one door after the other. Which one was mine, I wonder?", "I am quite awake now. Far too much awake." }
        };
    }
}
