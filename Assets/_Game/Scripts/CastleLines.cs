using UnityEngine;

namespace ProtectTheKing
{
    /// What is said in the castle in the evening: by the men off duty, by the guards on the walls, by the people, and when something comes in.
    static class CastleLines
    {
        const int Recent = 40;
        static readonly string[] used = new string[Recent];
        static int next;

        /// One of them that was not said a short while ago.
        internal static string Any(string[] from)
        {
            string words = from[0];
            for (int i = 0; i < 8; i++) { words = from[Random.Range(0, from.Length)]; if (System.Array.IndexOf(used, words) < 0) break; }
            used[next = (next + 1) % Recent] = words;
            return words;
        }

        static readonly string[] fire =
        {
            "Sit down, Captain. The fire does not ask for rank.", "I slept two hours. That is one more than last night.", "Is there news? No? Then I will have another bowl.", "He snores like a rootfiend. Listen to that.",
            "My boots are dry for the first time this week.", "We were just talking about you. Only good things.", "When this is over I will buy a mill. Far from any forest.", "Did you see the lights behind the wall, Captain? No? Then I did not either."
        };
        static readonly string[] idle =
        {
            "All quiet, Captain. I do not trust it.", "The wall is cold tonight.", "I have counted the towers again. Still the same number.", "My sword wants an edge. So do I.", "They sing less than yesterday, out there.",
            "A good evening, Captain. As far as evenings go here.", "If he wants to travel again, I am ready.", "The king passed by. He asked after my mother."
        };
        static readonly string[] archer = { "Fresh strings, Captain. Dry ones.", "I hit the bag from forty steps. The bag did not run, I know.", "Feathers from the hen wife. Do not tell her." };
        static readonly string[] gunner = { "Powder is dry. Everything else is wet.", "I keep the barrel clean and my nose black.", "They hate the noise. So does the cook." };
        static readonly string[] rider = { "My horse eats better than I do.", "He limps a little on the left. By tomorrow it is gone.", "Horses know things, Captain. Mine did not want to come out." };
        static readonly string[] sparred = { "Again tomorrow!", "You drop your left, always the left.", "Now I am warm.", "That would have been your ear.", "Best of three, then." };
        static readonly string[] fallIn = { "To the carriage! Move!", "Fall in! The king travels!", "Leave the soup! To your places!", "Torches! Bring the torches!" };
        static readonly string[] sentry =
        {
            "Nobody gets past me, Captain. Not even the cat.", "The gate is shut and barred.", "I walk this stretch four hundred times a night. I have counted.", "Something moved out there an hour ago. It has stopped. I do not like that it has stopped.",
            "Go to the fire, Captain. We keep the cold out for you.", "Your men travel, we stay. Somebody has to be here when you come back.", "All well on the wall!", "The fog has come up to the third stone. Yesterday it was the second.", "I hear you were out there again. Better you than me."
        };
        static readonly string[] change = { "Your watch. It is quiet, too quiet.", "My feet thank you.", "Anything?  -  Owls.  -  Good.", "Go and eat. There is some left.", "You are late. Again." };

        static readonly string[] gatePack = { "Movement at the outer gate!", "They are at the gate! Many, and fast!", "To the gate! To the gate! They are running!" };
        static readonly string[] gateDead = { "The dead! The dead are on the road!", "Something slow is coming up to the gate. A lot of it.", "Bar the gate! They come out of the fog, one behind the other!" };
        static readonly string[] climber = { "Something came over the wall! It is inside!", "The rope on the west wall moves! Something is in the ward!", "It climbed! I saw it! It climbed like a cat!" };
        static readonly string[] wraith = { "The torches go out in the yard! All by themselves!", "There is a cold one among us! Light! Bring light!" };
        static readonly string[] siege = { "They come in waves! Everybody to the gate!", "The whole forest is on its feet! Sound the horn again!" };
        static readonly string[] both = { "The gate! And behind us too! They have found the breach!", "That at the gate is only noise! They come over the wall!" };
        static readonly string[] nothing = { "Movement at the outer gate! To arms!", "Something big is at the gate! Quickly!" };
        static readonly string[] foolish = { "Hold! Hold! It is the miller's cow.", "Put it down! It is a bush. It was always a bush.", "It is only old Gregor with his cart. He says good evening.", "False alarm! That was the wind, and I will hear of it until spring." };
        static readonly string[] broken = { "The gate is down! They are in!", "It breaks! Back! Back to the inner ward!" };
        static readonly string[] won = { "They run! Look at them run!", "The castle holds!", "That was the last one!", "Not tonight! Not through this gate!", "Count your fingers, and then cheer!" };
        static readonly string[] burns = { "Fire! The stores are on fire!", "It burns! Water, quickly!" };

        internal static string Sparred => Any(sparred);
        internal static string FallIn => Any(fallIn);
        internal static string OfSentry => Any(sentry);
        internal static string Change => Any(change);
        internal static string Broken => Any(broken);
        internal static string Won => Any(won);
        internal static string Burns => Any(burns);
        internal static string Foolish => Any(foolish);
        internal static string OfGuard(Duty duty, bool atFire) => Any(Random.value < 0.4f && duty == Duty.Archer ? archer : Random.value < 0.4f && duty == Duty.Gunner ? gunner : Random.value < 0.5f && duty == Duty.Rider ? rider : atFire ? fire : idle);
        internal static string OfRaid(RaidSort sort) => Any(sort == RaidSort.Pack ? gatePack : sort == RaidSort.Dead ? gateDead : sort == RaidSort.Climber ? climber : sort == RaidSort.Wraith ? wraith : sort == RaidSort.Siege ? siege : sort == RaidSort.Both ? both : nothing);
    }
}
