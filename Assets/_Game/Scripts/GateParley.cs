using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Where a guard has his place: that decides what he talks about.
    enum Haunt { Outside, Winch, Inside, Tower }

    /// Whoever of the castle's guards one can talk to.
    interface IAnswers
    {
        string Title { get; }
        Vector3 Position { get; }
        Figure Figure { get; }
        Haunt Haunt { get; }
        /// He has nothing worse to do.
        bool Hears { get; }
        /// He turns to the commander and stays, or goes back to his watch.
        void Attend(bool on, Vector3 to);
    }

    /// What a guard asks of the commander.
    enum Plea { None, Torch, Watch, Look }

    /// The talks with the guards at the gate, on the watchtower and in the wards. Each is told once until all others have been told; and a guard remembers what was said to him.
    static class GateParley
    {
        internal sealed class Reply { public string card, answer, later; public Plea plea; public int trust; }
        internal sealed class Parley { public string where, says; public Reply[] replies; public bool told; }

        sealed class Memory { public string later; public float at; public int met; }
        static readonly Dictionary<string, Memory> known = new Dictionary<string, Memory>();
        static readonly List<Parley> all = new List<Parley>();
        static int rounds;

        /// How much the men at the gate think of the commander, -5 to 5.
        internal static int Trust;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NewGame() { known.Clear(); all.Clear(); Trust = rounds = 0; }

        /// where: letters of Haunt (O, W, I, T). Then each reply: the card, what he answers, and what he says when they meet again. "+" and "-" before the card: he likes it or not. "!Torch " before the card: he asks for something.
        static void T(string where, string says, params string[] cards)
        {
            var one = new Parley { where = where, says = says, replies = new Reply[cards.Length] };
            for (int i = 0; i < cards.Length; i++)
            {
                var part = cards[i].Split('|');
                var reply = new Reply { card = part[0], answer = part[1], later = part.Length > 2 ? part[2] : null };
                if (reply.card[0] == '!') { int gap = reply.card.IndexOf(' '); reply.plea = (Plea)System.Enum.Parse(typeof(Plea), reply.card.Substring(1, gap - 1)); reply.card = reply.card.Substring(gap + 1); reply.trust = 1; }
                else if (reply.card[0] == '+' || reply.card[0] == '-') { reply.trust = reply.card[0] == '+' ? 1 : -1; reply.card = reply.card.Substring(1); }
                one.replies[i] = reply;
            }
            all.Add(one);
        }

        /// What he still has to say about the last time, or null.
        internal static string Again(string name)
        {
            if (!known.TryGetValue(name, out var his) || his.later == null || Time.time < his.at + 70 && Time.time >= his.at) return null;
            string words = his.later;
            his.later = null;
            return words;
        }

        internal static bool Met(string name) => known.TryGetValue(name, out var his) && his.met > 0;

        internal static void Remember(string name, Reply reply)
        {
            if (!known.TryGetValue(name, out var his)) known[name] = his = new Memory();
            his.later = reply.later;
            his.at = Time.time;
            his.met++;
            Trust = Mathf.Clamp(Trust + reply.trust, -5, 5);
        }

        /// He thinks of something else than what he last heard.
        internal static void Later(string name, string words)
        {
            if (!known.TryGetValue(name, out var his)) known[name] = his = new Memory();
            his.later = words;
            his.at = Time.time;
        }

        /// A talk that suits his place and has not been told for the longest time.
        internal static Parley Next(Haunt haunt)
        {
            if (all.Count == 0) Write();
            char letter = "OWIT"[(int)haunt];
            for (int pass = 0; pass < 2; pass++)
            {
                Parley best = null;
                int many = 0;
                foreach (var one in all) if (!one.told && one.where.IndexOf(letter) >= 0 && Random.Range(0, ++many) == 0) best = one;
                if (best != null) { best.told = true; return best; }
                foreach (var one in all) if (one.where.IndexOf(letter) >= 0) one.told = false;
                rounds++;
            }
            return all[0];
        }

        static void Write()
        {
            // News from the road, and what is heard in the wood.
            T("O", "A carter came by before dark. He says that the bridge lamps burn blue now.", "Blue? Since when?|Since the miller's boy went missing, he says. I do not like blue.|I asked another carter about the bridge. Blue, he said, and drove on.", "Carters tell a lot.|That is true. This one was sober, though.", "+Tell me if you see one yourself.|I will, Captain. And then I will run.|No blue light so far. I keep looking.");
            T("O", "Do you hear that, Captain? No? It stops when I speak.", "+Then let us both be quiet.|...  There. Like somebody dragging a sack.|The sack has stopped. I hope it was a sack.", "It is the wind.|The wind does not breathe in, Captain.", "What do you think it is?|Something that listens to us as we listen to it.");
            T("O", "Something has scratched the outside of the gate. Down here. Five lines.", "Show me.|Look. I put my hand on it. My hand is too small.|I measured the scratches again. There is a sixth one now.", "-You did that with your spear.|I have carried this spear for nine years, Captain. It has one point.", "+We will put a lamp there.|A lamp. Yes. That would help more than you know.|Since you spoke of the lamp, nothing has scratched. Funny.");
            T("OT", "Count the lights on the road with me, Captain. I had seven. Now I have eight.", "I count seven.|Then one of us sees something the other does not.", "+Which one is the new one?|The one that does not flicker.|The eighth light has gone. It went out like an eye.", "Keep counting.|Eight. Eight. Seven. ... Eight.");
            T("O", "The birds left the big oak all at once, an hour ago. All of them. No sound.", "Did something climb it?|I did not go and look. Would you?", "+Stay close to the gate tonight.|Closer than this and I am the gate.|I stood close to the gate, as you said. Something walked round the oak all night.", "Birds do that.|Not at night, Captain. At night they hold on.");
            T("O", "An old woman went past, away from the castle. She had no feet under her skirt. Or it was the fog.", "It was the fog.|I tell myself the same. Every ten minutes.", "+Did she say something?|She said: he should not travel on a Thursday. Is it Thursday?|It is not Thursday. I asked the priest.", "-No more wine on your watch.|I had none, Captain. That is the sad part.");
            T("OT", "Do you know that wolves can count? They come when there are fewer of us than of them.", "How many are we?|Tonight? Too few to say it aloud.", "+Then I will send more men out.|If they see one helmet more, they stay away. I am sure of it.|No wolves since you said it. They have heard you.", "Who told you that?|My father. A wolf told him.");
            T("O", "The last messenger said that the abbey rings its bell at the wrong hours.", "Wrong in what way?|Thirteen strokes, he said. And nobody at the rope.", "The monks sleep badly.|So would I, there.", "+I will ask about it when we travel.|Ask loudly, and from outside.|Did you hear the abbey bell? No? Good.");
            T("OI", "They say the king will ride out again soon. Is it true?", "+Not tonight, if I can help it.|Then I will sleep. Standing, but I will.|You kept your word, Captain. He is still at home.", "He decides that himself.|And we walk where he decides.", "Who says so?|The cook. The cook always knows first.");

            // Requests.
            T("O", "My torch is nearly out, and the dark comes nearer when I turn my back.", "!Torch I will throw you one from the tower.|From up there? Aim beside me, Captain, not at me.", "Take one from the wall.|They hang too high. Whoever hung them was a giant.", "-You have eyes. Use them.|I have. They see the dark very well.|I kept my eyes open, Captain, as you said. I would rather have had a torch.");
            T("O", "My hands are so cold that I do not feel the spear. Could somebody stand here while I warm them?", "!Watch I will stand here for you.|You? Here? ... Thank you, Captain. I will be quick.", "Clap them together.|I have clapped for an hour. The wolves think that I like them.", "-We are all cold.|Yes, Captain.|My hands are better. No, no, I managed.");
            T("O", "There was a light beyond the big trees, and then it was gone. From the tower one would see it better.", "!Look I will go up and look.|Take the spyglass, it shows more than one wants. And tell me what it was!", "Lights come and go.|This one came. That is what I do not like.", "+Point me to it.|There. No, there. You see how it is.|I saw that light again. It had moved closer.");
            T("I", "I have a boy, he is six. He wants to know if the commander is afraid sometimes.", "+Tell him: every night.|He will like that. He is, too.|My boy sleeps without a light now. Because you are afraid as well.", "Tell him: never.|He will not believe it. But he will like it.", "What do you tell him?|That it is allowed until the horn sounds.");
            T("IW", "Could you put in a word with the cook, Captain? The night watch gets what is left. Mostly nothing is left.", "+You will have hot soup tonight.|Hot! You hear that, feet? Hot soup!|There was soup, Captain. With meat in it. We talked of nothing else.", "Eat before your watch.|I did. That was yesterday.", "-Soldiers do not complain.|No, Captain. They rumble.");

            // Jokes and small things.
            T("OIWT", "Why does the ghost never come through the gate?", "Why?|Because he has seen who guards the way out!", "+Because you smell of onions.|Ha! That is better than mine. I will tell it like that.|I told the men the one about the onions. They laughed at me, not at it.", "-Watch the road.|Watching, Captain. It is still a road.");
            T("OIW", "A recruit asked me where the enemy comes from. I said: from outside. He wrote it down.", "+Then he will go far.|As far as the gate, I hope, and back.|The recruit has learned to shut the gate. He wrote that down, too.", "What is his name?|Pip. With one P, he says. I have not asked further.", "Teach him properly.|I will. Tomorrow I will tell him where inside is.");
            T("OIW", "I have a riddle. It has a hundred teeth and bites nobody. What is it?", "A comb.|Too easy. The last captain needed a week.", "+The portcullis.|It bit a cart once. But I like your answer better.|I tell the riddle with the portcullis now. Everybody nods.", "The cook's bread.|Ha! No, that bites back.");
            T("IW", "I bet with Hartmut that you cannot whistle.", "+You have won.|I knew it! Two coppers! ... Do not whistle now.|I bought a pear with your two coppers.", "You have lost.|Then whistle when he is near, and later, when I have the money, not.", "-You bet on your watch?|Only small sums, Captain.");
            T("OI", "Do you know what I miss most out here? A chair.", "+I will see what can be done.|A chair before the gate! They will come from three kingdoms to see it.|No chair yet. But I stand better, now that I know it could come.", "You would fall asleep.|I would. In a chair. Like a king.", "Lean on the wall.|The wall leans on me, Captain. Look at it.");

            // Fear and hope.
            T("OT", "May I ask you something? When it comes to it, will the gate hold?", "+It will hold. I have seen it hold.|Then I do not need to ask again.|The gate holds, you said. I thought of that when the wood cracked.", "It holds as long as we do.|That is what I was afraid of.", "I do not know.|Thank you. The others lie to me.");
            T("OI", "My brother went out with you last time. He does not speak about it.", "He was brave.|He would say the same about you, if he said something.", "+Give him time. And bread.|Bread he takes. That is a beginning.|My brother spoke yesterday. One word. It was 'bread'.", "Some things are better not told.|Then we both know them now, a little.");
            T("OITW", "Do you dream of the road, Captain?", "+Every night.|I dream that I walk and the lamps go out behind me. Not before me. Behind me.|I dreamt again. This time you walked behind me, and the lamps stayed on.", "I do not sleep long enough.|Ha. Yes. That is also a way.", "Of my bed.|A captain with sense!");
            T("T", "From up here it looks as if the wood came closer every night. A few steps only.", "+Do you mark it?|With stones on the parapet. I have moved them twice this month.|I had to move a stone again. Only one. Half a stone.", "Trees do not walk.|No. But then the castle does.", "Then we will cut it down.|They tried that in my grandfather's time. The axes were found.");
            T("T", "They asked who wants to stand on the tower. I said yes because of the view. Look at it!", "Black with a little grey in it.|On good nights there is more grey.", "+The best place in the castle.|You mean it! Nobody ever means it.|I told the men what you said about my tower. Now all of them want it. I said no.", "Why did they ask?|Because of the one before me. He leaned out too far.");
            T("T", "When they come, they come from the left, along the ditch. The dead come straight up the road. They have no shame.", "+Good eye. I will remember that.|And blow the horn before I do, if you can. I am slow when I am scared.|Remember, Captain: from the left the quick ones, on the road the slow ones.", "And the ones that climb?|Those we see last. That is why I do not lean out.", "Then shoot when you see them.|I shoot when I am sure. Once I shot a bishop's hat.");
            T("T", "Do you want to try the glass? I look at the moon with it. When there is one.", "+What does one see there?|A man with a bundle, they say. I say he is on guard, too.|The man in the moon is still there. Nobody relieves him.", "Look at the road with it.|The road looks back, Captain. The moon does not.", "-It is not a toy.|No, Captain. It is a small telescope for big worries.");

            // The one at the winch.
            T("W", "Forty turns up, forty turns down. My left arm is twice as thick as the right one. Look!", "+Then change the side.|Then the gate opens the wrong way round. No. Wait. Would it?|I tried the other side. The gate opens the same. You are a clever man.", "Impressive.|My wife says so too. She holds the lamp when I open jars.", "Can the chain break?|Everything can break. It has broken twice. I was twice faster.");
            T("W", "I know them all by the way they knock. The king knocks twice. The priest knocks as if he were sorry.", "And I?|You do not knock, Captain. You shout. That is fine, too.", "+And those from the wood?|They do not knock. They try the wood with their fingers, very softly.|Somebody tried the wood with his fingers again. I did not open.", "And strangers?|Too friendly. If somebody knocks in a friendly way, I look twice.");
            T("W", "If you leave it open at night, Captain, please tell me. I sleep badly beside an open gate.", "+I will always tell you.|That is all I want.|You always tell me about the gate. The others forget it.", "It is shut faster than you think.|Nine breaths. They need seven from the trees. I have counted.", "You sleep on your watch?|With one eye. I change the eye.");
            T("W", "Before me my father turned this winch, and before him his father. My son wants to be a baker.", "+Then the castle will have good bread.|And who opens the gate? ... You are right. Bread first.|My son has baked a loaf in the shape of a gate. It did not open, either.", "He will come back to it.|To the winch? No. But he will bring me rolls.", "-The gate needs a strong man.|It does. So does the dough, he says.");
            T("OW", "Does the king know our names, Captain?", "+Every single one.|Even mine? He calls me Berthold. I am not Berthold. But he said it so kindly.|The king passed and nodded at me. He knows me. You were right.", "He knows what you do.|That is almost the same.", "Ask him.|Me? Him? I would rather ask the wolves.");
            T("OI", "Look, a coin. An old one. It lay before the gate, bright as if it were new.", "+Keep it. For luck.|Luck I can use.|I still have the coin. It is always warm. Is that good?", "Throw it back.|Back to whom, Captain? ... That is a bad question. I will throw it.|I threw the coin away, as you said. In the morning it lay on my pillow.", "Give it to the chapel.|The priest shook his head. He did not want to touch it.");
            T("OIT", "If you were not the commander, what would you be?", "+A gardener.|Things that grow and do not bite. Yes.|I thought about your garden, Captain. I would carry the water.", "A baker.|Warm hands all your life! Why did nobody tell me about this?", "Asleep.|Ha! Then I will be the same, in the next bed.");
        }
    }
}
