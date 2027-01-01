using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// Strangers who knock at night. Each may be what he says, or not; the commander lets him in or turns him away, and hears of it later.
    public sealed partial class GateLife
    {
        sealed class Visitor
        {
            public int figure;
            public string name, says, proof, slip, good, bad, thanks, harm, lost, right;
        }

        /// proof and slip: what he says when he does not know the word and is honest, or is not. good and bad: what the guard finds on him. thanks, harm: what comes of letting him in. lost, right: of turning him away.
        static Visitor V(int figure, string name, string says, string proof, string slip, string good, string bad, string thanks, string harm, string lost, string right) =>
            new Visitor { figure = figure, name = name, says = says, proof = proof, slip = slip, good = good, bad = bad, thanks = thanks, harm = harm, lost = lost, right = right };

        static readonly Visitor[] visitors =
        {
            V(0, "Carter", "My cart has lost a wheel, a mile down. Let me sleep by your fire, and I go at dawn.", "A word? I am a carter, not a soldier! Look at my hands, they are all grease.", "The word... the old one or the new one? I only want the fire.", "Grease up to his elbows, and a linchpin in his pocket. He is a carter.", "Clean hands, Captain. And a short knife in the boot.",
                "The carter has mended two of our wheels before he left. He would not take a coin.", "The carter is gone, and a sack of flour with him.", "They found the carter's horse this morning. Only the horse.", "Two men with ropes waited in the ditch behind that carter."),
            V(1, "Peddler", "Needles, ribbons, arrowheads! Cheap, because it is late and I am afraid.", "I never know the word, sir. But your cook knows me. Ask her about the blue ribbon!", "Of course I know it. I sell words, too. What would you pay for it?", "Ribbons, needles, a blue one with the cook's name on it.", "Under the ribbons there is a rope with a hook, Captain.",
                "The peddler left a bundle of arrows for the commander. For the warm place, he says.", "The peddler's pack was empty when he came. It was full when he left.", "The cook does not speak to anybody. She had waited for that peddler.", "A hook and a rope lay below the wall. The peddler has not come back for them."),
            V(2, "Young woman", "My mother has the fever. The healer in your castle knows me. Please, she must come!", "I do not know any word. She has the fever, do you understand? The fever!", "The word? He said nobody would ask me... nobody. I am alone.", "A cup, a wet cloth, and her mother's ring. She cried the whole time.", "There is a whistle on a string round her neck. Who whistles for a healer?",
                "The healer is back. The mother will live, and there are eggs for the men at the gate.", "The young woman unlocked the small door by the kitchen. We found it open.", "A woman was buried in the hamlet today. The daughter did not look at the castle.", "Somebody whistled in the wood after she had left. Three answered."),
            V(3, "Old woman", "I have walked from the lake. My feet do not want any more. One night, sir. Only one.", "My husband had that watch, forty years ago. The word was Barley then.", "I am too old for words. You are so tall. Come closer, so that I can see you.", "Bread crusts, and a soldier's button from forty years ago.", "Her shoes are dry, Captain. And it is raining at the lake.",
                "The old woman mended eleven coats in one night. She was gone before anybody could thank her.", "The torches in the lower ward went out, one after the other, wherever the old woman had walked.", "The old woman sat at the mile stone until morning. She did not get up again.", "Where the old woman stood, the grass is grey this morning."),
            V(4, "Pilgrim", "Peace to this house. I am on my way to the abbey, and the wood sings tonight.", "I carry no word but a prayer. You may have it, it is short.", "The abbot will hear of this. What was his name again...", "A staff, a shell, and a prayer for the king, by name.", "His book is hollow. There is lamp oil in it.",
                "The pilgrim has blessed the gate. The men laugh at it, but all of them touch the place.", "There was a fire behind the stores. Small. Somebody had poured oil.", "The abbey asks if we have seen their pilgrim.", "The abbey does not know any pilgrim. It has sent none for a month."),
            V(5, "Herb woman", "I bring moonwort for your healer. It has to be dry before the day comes.", "She did not tell me any word. She told me to bring it fresh, and to keep it from the light.", "Moonwort, I said. Nightshade? No, no. Moonwort. It looks alike.", "Moonwort, wrapped in a wet cloth. Our healer nodded when she saw it.", "The healer says that this is nightshade. Enough for a whole table.",
                "The healer has made a salve from the moonwort. Everybody at the gate has a pot of it.", "Three men are sick from the soup. The herb woman was in the kitchen.", "The healer had waited for that moonwort. She has said so four times.", "A dead fox lies where the herb woman emptied her basket."),
            V(0, "Messenger", "A letter for the king! From the mine. I may give it to nobody else.", "They gave me a letter and a horse, and no word. The horse is dead.", "The seal is broken? That was the rain. Nobody has read it. I have not read it.", "The seal is whole, and he has the mine's stamp on his hand.", "The letter is empty, Captain. There is nothing on the paper at all.",
                "The letter was from the mine. The king has read it twice, and he smiled the second time.", "Somebody has counted our guards. There were chalk marks behind the stable.", "A letter was found in the ditch. The rain has read it before us.", "The mine has sent no messenger. They thought that WE had."),
            V(1, "Old soldier", "I was with the old king at the ford. I need a corner and a door between me and the night.", "At the ford the word was Heron. That is the last one that I was told.", "I was at... the bridge. The ford. One of the two. It was wet.", "A scar from the ford, and the old king's ring on a string.", "That is one of our own coats, Captain. From the man we lost in autumn.",
                "The old soldier has shown the young ones how to hold a shield. They stand differently since then.", "One of our spears is missing, and the old soldier as well.", "The old soldier slept before the gate. He said it was enough to hear the watch.", "The coat of our lost man hung in the oak this morning. Empty."),
            V(3, "Midwife", "They called me to the castle! A child is coming, and children do not wait for soldiers.", "The word is hurry! Hot water is the next one!", "A child, yes. Whose? ... The queen's?", "Clean cloths and a small red cap. She hit me when I looked.", "The queen has no child coming, Captain. I would know. The cook would know.",
                "A boy! He is loud, and he is called after the commander. The father is a baker.", "One of the cradles in the lower ward was found out in the yard. Empty, thank God, it always was.", "The child came without the midwife. Both are well, but the father does not greet us any more.", "Something sang a lullaby in the ditch until morning."),
            V(0, "Woodcutter", "There are six of us in the wood, and I am the only one who ran. Let me in, quickly, quickly!", "The word? They are behind me and you ask for a word?", "Behind me, yes. No need to look. Just open it. Wide.", "His axe is broken and his back is full of thorns. He ran, that is true.", "Not one thorn on him, and his axe has never seen a tree.",
                "The woodcutter told us where they gather. The men on the tower look that way now.", "The woodcutter kept asking when the watch changes.", "We found six axes in the wood. One was lying very near.", "There were eyes behind him all the time. They went when he went.")
        };
        /// What the guard asks, and what one has to answer.
        static readonly string[] words = { "Raven|Winter", "Candle|Water", "Harvest|Iron", "Swallow|Chimney", "Well|Silver", "Hammer|Feather", "Lantern|Sunday", "Apple|King" };
        static readonly int[] order = new int[10];
        static int nextVisitor = -1;
        static string word;

        enum Comes { Nobody, Walks, Waits, Enters, Leaves }
        Comes comes;
        Visitor guest;
        Figure guestBody;
        Walker guestWalks;
        bool honest, asked, keeperOpened;
        float guestAt, guestCalls, laterAt;
        string later;
        int laterPoints;
        readonly NightLights.FarGlow guestGlow = new NightLights.FarGlow { radius = 3.2f, bright = 0.3f, colour = new Color(1, 0.45f, 0.14f) };

        /// He stands before the gate and wants to come in.
        internal static bool Visited => Instance != null && Instance.comes == Comes.Waits;
        internal static bool OnTheRoad(out Vector3 place) { place = Instance != null && Instance.guestBody != null ? Instance.guestBody.transform.position : default; return Instance != null && Instance.comes == Comes.Walks; }

        void BeginVisits(float now)
        {
            EndVisit();
            if (nextVisitor < 0)
            {
                nextVisitor = 0;
                for (int i = 0; i < order.Length; i++) order[i] = i;
                for (int i = order.Length - 1; i > 0; i--) { int k = Random.Range(0, i + 1); (order[i], order[k]) = (order[k], order[i]); }
            }
            word = words[Random.Range(0, words.Length)];
            guestAt = now + Random.Range(55f, 110f);
            foreach (var one in strangers) one.gameObject.SetActive(false);
        }

        /// For tests, too.
        internal bool Come(float now, bool atOnce = false)
        {
            if (strangers.Length == 0 || road.Length < 10) return false;
            guest = visitors[order[nextVisitor % order.Length]];
            nextVisitor++;
            honest = Random.value < 0.52f;
            asked = false;
            guestBody = strangers[Mathf.Min(guest.figure, strangers.Length - 1)];
            int from = atOnce ? 7 : Mathf.Min(road.Length - 1, Tower.Up ? 40 : 26);
            if (!atOnce) while (from < road.Length - 1 && Ambushes.InView(road[from], 1.4f) && !Tower.Up) from++;
            if (!Creature.OnGround(road[from], 4, out var place)) return false;
            guestBody.transform.SetPositionAndRotation(place, Quaternion.LookRotation(Walker.Flat(road[from - 2] - place)));
            guestBody.gameObject.SetActive(true);
            guestWalks = guestBody.GetComponent<Walker>();
            guestWalks.Setup(0.38f, 1.75f, 4, 4);
            guestBody.Hold(Held.Lantern);
            comes = Comes.Walks;
            guestAt = now;
            NightLights.Far.Add(guestGlow);
            return true;
        }

        void EndVisit()
        {
            NightLights.Far.Remove(guestGlow);
            if (guestBody != null) guestBody.gameObject.SetActive(false);
            if (lantern != null) lantern.enabled = false;
            guestBody = null;
            if (comes != Comes.Nobody) guestAt = Time.time + Random.Range(110f, 210f);
            comes = Comes.Nobody;
        }

        Vector3 GuestPlace => Out(0.5f, 11.2f);

        /// A few times a second.
        void Visits(float now)
        {
            if (later != null && now > laterAt && Campaign.AtCastle && !CastleLife.Raided && !Choice.Open && !Story.Plays && !Campaign.Asking)
            {
                AdventureScreen.Tell(later);
                if (laterPoints != 0) Score.Win(laterPoints < 0 ? -Mathf.Min(Score.Points, -laterPoints) : laterPoints, laterPoints > 0 ? "Good judgement" : "You let in the wrong one");
                later = null;
            }
            if (comes == Comes.Nobody)
            {
                if (now > guestAt && Campaign.AtCastle && !Gatehouse.Danger && !Campaign.Asking && !Story.Plays && !Choice.Open && later == null) Come(now);
                return;
            }
            if (Gatehouse.Danger || !Campaign.AtCastle)
            {
                if (comes == Comes.Walks || comes == Comes.Waits) { guestWalks.GoTo(road[road.Length - 1], 3.4f); comes = Comes.Leaves; guestAt = now; }
                if (CastleLife.Raided && !Ambushes.InView(guestBody.transform.position, 1.2f)) { EndVisit(); return; }
            }
            Vector3 at = guestBody.transform.position;
            float off = (at - player.position).magnitude;
            switch (comes)
            {
                case Comes.Walks:
                    guestWalks.GoTo(GuestPlace, 1.25f, 0.5f);
                    if (Walker.Flat(at - GuestPlace).sqrMagnitude > 1.7f && now < guestAt + 100) break;
                    comes = Comes.Waits;
                    guestAt = now;
                    guestCalls = now + 9;
                    guestWalks.Stop();
                    guestWalks.Face(CastleGate.Inward);
                    Speech.Say(Doorman(), at + Vector3.up * 1.6f, "Halt! Who goes there?", 0.6f);
                    CommandScreen.Say("A stranger is at the outer gate");
                    CastleWays.Send(CastleGate.Place + CastleGate.Inward * 3, "The gate", 40);
                    AdventureScreen.Aim("Somebody knocks at the outer gate. The word tonight is " + word.Split('|')[0] + ", the answer is " + word.Split('|')[1]);
                    break;
                case Comes.Waits:
                    guestWalks.Face(off < 14 ? player.position - at : CastleGate.Inward);
                    if (off < 14) guestBody.LookAt(player.position + Vector3.up * 0.6f); else guestBody.LookAhead();
                    if (now > guestCalls)
                    {
                        guestCalls = now + Random.Range(11f, 19f);
                        guestBody.Play(off < 14 ? Gesture.Talk : Gesture.Wave);
                        Sounds.Play(Noise.WoodHit, CastleGate.Place + Vector3.up * 1.4f, 0.6f);
                        if (off < 30) Speech.Say(guest.name, at + Vector3.up * 1.5f, Random.value < 0.5f ? "Is there nobody? It is cold out here!" : "Please! I can hear something behind me!", 0.45f);
                    }
                    if (now > guestAt + 100) { Speech.Say(guest.name, at + Vector3.up * 1.5f, "Then keep your gate!", 0.5f); TurnAway(false); }
                    break;
                case Comes.Enters:
                    if (CastleGate.Wide < 0.75f) { guestWalks.Stop(); if (now > guestAt + 45) Gatehouse.SetOpen(true); break; }
                    guestWalks.GoTo(In(2.4f, 34), 1.35f, 1);
                    if (keeperOpened && Side(at) > 6 && !CastleGate.Shut) { keeperOpened = false; Gatehouse.SetOpen(false, "keeper"); }
                    if ((Side(at) > 24 || now > guestAt + 60) && !Ambushes.InView(at, 1.2f)) EndVisit();
                    break;
                case Comes.Leaves:
                    if ((off > 36 || now > guestAt + 30) && !Ambushes.InView(at, 1.2f) || now > guestAt + 80) EndVisit();
                    break;
            }
        }

        /// The lantern in his hand gives light when somebody is near, and glows for whoever looks from afar.
        void Shine()
        {
            if (guestBody == null) return;
            Vector3 at = guestBody.Hand(true) + Vector3.down * 0.15f + guestBody.transform.forward * 0.15f;
            guestGlow.place = at;
            if (lantern == null) return;
            lantern.transform.position = at;
            lantern.enabled = (at - player.position).sqrMagnitude < 45 * 45;
            lantern.intensity = 3 + 0.5f * Mathf.PerlinNoise(Time.time * 4, 7);
        }

        string Doorman() { foreach (var one in Sentry.All) if (one.Outside && !one.Rounds && !one.Down) return one.Title; return "Gate guard"; }

        /// Outside before him, inside through the hatch, or down from the tower.
        bool OffersGuest(Vector3 feet)
        {
            if (comes != Comes.Waits || CastleGate.Moving) return false;
            Vector3 at = guestBody.transform.position;
            float side = Side(feet);
            bool near = (feet - at).sqrMagnitude < 9, hatch = CastleGate.Shut && Level(feet) && side > 0.5f && side < 4.4f && Mathf.Abs(Aside(feet)) < 2.2f && Vector3.Dot(player.forward, CastleGate.Inward) < -0.2f, above = Tower.AtFront;
            if (!near && !hatch && !above) return false;
            if (!Prompts.Offer(near ? speak : hatch ? hatchWords : callDown, -1, 2.5f) || !Controls.Down(Act.Use)) return true;
            if (hatch) Sounds.Play(Noise.ChestOpen, CastleGate.Place + Vector3.up * 1.5f, 0.4f);
            AskGuest();
            return true;
        }

        void AskGuest()
        {
            guestBody.Play(Gesture.Talk);
            Choice.Ask(guest.name, "\"" + guest.says + "\"", true, card =>
            {
                if (guest == null || comes != Comes.Waits) return;
                if (card == 0) LetIn(); else if (card == 1) AskWord(); else if (card == 2) TurnAway(true);
            }, "Let him in".Replace("him", Him), "Open the gate for " + Him + ".", "Ask for the word", "\"" + word.Split('|')[0] + "?\"", "Send " + Him + " away", "Nobody comes in at night.");
        }

        string Him => guest.figure == 2 || guest.figure == 3 || guest.figure == 5 ? "her" : "him";
        string He => Him == "her" ? "She" : "He";

        void AskWord()
        {
            string right = word.Split('|')[1], wrong;
            do wrong = words[Random.Range(0, words.Length)].Split('|')[1]; while (wrong == right);
            float dice = Random.value;
            // The honest may have forgotten it, and the others may have listened in the dark.
            string answer = honest ? dice < 0.55f ? right + "." : guest.proof : dice < 0.28f ? right + "." : dice < 0.6f ? wrong + "!" : guest.slip;
            string words3 = "\"" + word.Split('|')[0] + "?\"\n\"" + answer + "\"";
            StartCoroutine(Soon(() => Choice.Ask(guest.name, words3, true, card =>
            {
                if (guest == null || comes != Comes.Waits) return;
                if (card == 0) LetIn(); else if (card == 1) Search(); else if (card == 2) TurnAway(true);
            }, "Let " + Him + " in", "That is good enough.", "Have " + Him + " searched", "The guards look into the bag.", "Send " + Him + " away", "Not tonight.")));
        }

        void Search()
        {
            if (asked) return;
            asked = true;
            guestBody.Play(Gesture.Halt);
            string found = honest ? guest.good : Random.value < 0.8f ? guest.bad : guest.good;
            StartCoroutine(Soon(() => Choice.Ask(Doorman(), "\"" + found + "\"", true, card =>
            {
                if (guest == null || comes != Comes.Waits) return;
                if (card == 0) LetIn(); else if (card == 1) TurnAway(true);
            }, "Let " + Him + " in", "Open the gate.", "Send " + Him + " away", "The road is that way.")));
        }

        static System.Collections.IEnumerator Soon(System.Action what) { yield return new WaitForSeconds(0.7f); what(); }

        void LetIn()
        {
            comes = Comes.Enters;
            guestAt = Time.time;
            keeperOpened = CastleGate.Shut;
            if (keeperOpened) { Gatehouse.SetOpen(true, "stranger"); Speech.Say(keeper != null ? keeper.Title : "Gate guard", CastleGate.Place + CastleGate.Inward * 4 + Vector3.up * 1.6f, "Open the gate! One comes in!", 0.7f); }
            guestBody.Play(Gesture.Bow);
            Speech.Say(guest.name, guestBody.transform.position + Vector3.up * 1.5f, Random.value < 0.5f ? "God bless you, Captain!" : "Thank you. Thank you. I will not forget it.", 0.75f);
            bool taken = Gatehouse.LetIn(guest.name, honest) && !honest;
            if (taken) return; // somebody else makes trouble of it
            Tell(honest ? guest.thanks : guest.harm, honest ? 20 : -15);
            if (honest && guest.name == "Peddler" && Arsenal.Instance != null) Arsenal.Instance.Give(10, 3);
        }

        void TurnAway(bool byHim)
        {
            comes = Comes.Leaves;
            guestAt = Time.time;
            guestWalks.Face(Vector3.zero);
            guestWalks.GoTo(road[road.Length - 1], honest ? 1 : 1.6f);
            guestBody.LookAhead();
            if (byHim) Speech.Say(guest.name, guestBody.transform.position + Vector3.up * 1.5f, honest ? Random.value < 0.5f ? "Then God help me. And you." : "I see. ... I see." : Random.value < 0.5f ? "You will be sorry for this." : "As you like. There are other ways in.", 0.75f);
            if (honest) GateParley.Trust = Mathf.Max(-5, GateParley.Trust - 1);
            Tell(honest ? guest.lost : guest.right, honest ? 0 : 15);
        }

        void Tell(string words, int points) { later = words; laterPoints = points; laterAt = Time.time + Random.Range(55f, 120f); }
    }
}
