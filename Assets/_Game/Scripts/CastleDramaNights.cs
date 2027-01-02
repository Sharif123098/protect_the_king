using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ProtectTheKing
{
    /// The stories, second half: feasts and farewells, what walks at night, and what comes of all this on a later evening.
    public sealed partial class CastleDrama
    {
        // ---- A wedding. 0 all goes well, 1 the ring is lost, 2 somebody speaks up, 3 he has cold feet

        IEnumerator Wedding(int how)
        {
            var priest = Borrow("Priest");
            if (priest == null) yield break;
            Vector3 altar = priest.man.Home, way = Walker.Flat(player.position - altar);
            if (Summons.Path(altar, player.position + Vector3.down) <= 0) altar = Site(Nook.Pit, 0, 200, out _) + Vector3.right * 2.5f;
            altar = Ground_(altar);
            way = Walker.Flat(player.position - altar).normalized;
            if (way == Vector3.zero) way = Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, way), stand = altar + way * 1.6f;
            priest.GoTo(altar, 1.5f);
            var groom = Stranger_("Falconer", "Tristan", Ground_(stand + side * 0.55f + way * 5), -way);
            var bride = Stranger_("Lady-in-waiting", "Isolde", Ground_(stand - side * 0.55f + way * 7), -way);
            var guests = new List<Actor>();
            for (int i = 0; i < 4; i++) { var one = BorrowNear(altar, i == 3); if (one == null) break; guests.Add(one); one.GoTo(Ground_(altar + way * (4.2f + i % 2 * 1.2f) + side * (i < 2 ? 2.4f : -2.4f)), 2); }
            Sounds.Play(Noise.Bell, altar + Vector3.up * 14, 2);
            CommandScreen.Say("The bell of the chapel rings. Two of your people are getting married, and they still need a witness.");
            float until = Time.time + 70;
            groom.GoTo(Ground_(stand + side * 0.55f), 1.2f);
            if (how != 3) bride.GoTo(Ground_(stand - side * 0.55f), 1.1f);
            while (!Lead(stand + way * 1.8f, "Be their witness", 3.6f))
            {
                if (Time.time > until) { CommandScreen.Say("They have married without a witness. The priest has closed one eye."); foreach (var one in guests) one.Play(Gesture.Clap); Sounds.Play(Noise.Choir, altar, 1); yield return Rest(3); yield break; }
                yield return null;
            }
            foreach (var one in guests) one.Face(stand - one.At);
            priest.Face(way);
            groom.Face(-way); bride.Face(-way);
            Cry_(priest, One("We have come together in a dark time, and we light a candle in it.", "Quietly now. God has good ears, but the wall is thick."));
            priest.Work(Gesture.Pray);
            yield return Rest(4);
            if (how == 1)
            {
                groom.Play(Gesture.LookAround);
                Cry_(groom, "The ring. The ring! It was in this pocket!");
                yield return Rest(3);
                Vector3 lies = Ground_(altar + way * Random.Range(7f, 11f) + side * Random.Range(-6f, 6f));
                Shine_(lies + Vector3.up * 0.12f, new Color(1, 0.85f, 0.4f, 0.8f), 0.25f, 2.5f);
                gripped = 0;
                until = Time.time + 50;
                bool found = false;
                while (!found && Time.time < until) { found = Lead(lies, "Something glitters in the grass", 2.4f) && Keep("search the grass", 1.8f, Labour.Lift, lies); yield return null; }
                if (!found) { groom.Play(Gesture.Nod); Cry_(bride, "Then we take a ring of straw. It is you that I marry, not the gold."); yield return Rest(4); }
                else { Sounds.Play(Noise.Chime, 0.7f); while (!Lead(groom.At, "Bring him the ring", 2.8f) || !Use("give him the ring")) { if (Time.time > until + 30) yield break; yield return null; } groom.Play(Gesture.Take); Cry_(groom, "Captain! From today you may ask me for anything. Anything!"); Good(8, "The ring"); yield return Rest(2.5f); }
            }
            else if (how == 2 && guests.Count > 0)
            {
                var rival = guests[0];
                rival.GoTo(Ground_(stand + way * 1.4f + side * 0.6f), 2.2f);
                Cry_(rival, One("Stop! She has promised herself to me, in spring, under the lime tree!", "I have something to say, and I will say it now!"));
                yield return Rest(4);
                bride.Play(Gesture.Weep);
                yield return Ask("Somebody speaks up", "The bride is as white as her veil. The priest looks at you, of all people.", "Ask the bride", "It is her life, and nobody else's.", "Lead him out", "Quietly, and with a hand on his shoulder.", "Let them fight for her", "As in the old songs.");
                bride.Rest();
                if (picked == 0) { bride.Face(rival.At - bride.At); bride.Play(Gesture.Point); Cry_(bride, "In spring you have promised it to three of us. Sit down, and eat with us."); rival.Play(Gesture.Nod); Good(14, "She has spoken"); }
                else if (picked == 1) { Cry_(rival, "Yes. Yes, I go. Be good to her."); rival.GoTo(Escape(rival.At, 14, 40), 1.4f); Good(8, "A hand on his shoulder"); }
                else { rival.Play(Gesture.Attack); yield return Rest(0.7f); groom.Play(Gesture.Hit); Sounds.Play(Noise.FleshHit, groom.At + Vector3.up, 1); Cry_(bride, "Are you all mad? With a black eye! Now he has a black eye!"); Bad(6, "A black eye at the altar"); }
                yield return Rest(4);
            }
            else if (how == 3)
            {
                Cry_(groom, "She is not here. She has thought about it. I would have thought about it too.");
                yield return Rest(2.6f);
                until = Time.time + 50;
                bool spoken = false;
                bride.Work(Gesture.Weep);
                while (Time.time < until) { if (Lead(bride.At, "Look for the bride", 2.8f) && Use("speak with her")) { spoken = true; break; } yield return null; }
                if (!spoken) { Cry_(groom, "Then not today."); Bad(4, "No wedding"); yield return Rest(3); yield break; }
                bride.Rest();
                bride.Face(player.position - bride.At);
                Cry_(bride, "If he goes with you on the next journey, I shall be a widow in spring. Tell me that he comes back.");
                yield return Rest(3.6f);
                yield return Ask("The bride", "She holds on to your sleeve.", "Promise it", "He comes back. You will see to it.", "Tell her the truth", "Nobody can promise that. But he is never alone out there.");
                Cry_(bride, picked == 0 ? "I will remind you of it, Captain." : picked == 1 ? "At least one who does not lie. Come. He is waiting." : "Yes. I know. Come, he is waiting.");
                Good(picked == 1 ? 14 : 8, "She has made up her mind");
                yield return Go(bride, Ground_(stand - side * 0.55f), 1.9f, 14);
                bride.Face(-way);
            }
            // Yes, and yes.
            Lead(stand + way * 1.8f, "Be their witness", 30);
            groom.Face(bride.At - groom.At); bride.Face(groom.At - bride.At);
            priest.Rest();
            priest.Play(Gesture.Bless);
            Cry_(priest, "Then be one, in good nights and in bad ones.");
            yield return Rest(2.5f);
            Sounds.Play(Noise.Bell, altar + Vector3.up * 14, 2);
            Sounds.Play(Noise.Song, altar + Vector3.up, 1.2f);
            for (int i = 0; i < 3; i++) { foreach (var one in guests) if (one.There) one.Play(Random.value < 0.5f ? Gesture.Clap : Gesture.Cheer); groom.Play(Gesture.Wave); bride.Play(i == 0 ? Gesture.Bow : Gesture.Wave); yield return Rest(2.4f); }
            foreach (var guard in Guard.All) if (guard.Life.Standing) guard.Life.Heal(guard.Life.Full * 0.3f);
            CommandScreen.Say("There is music, and a cup for everybody. Your men are rested as after a long sleep.");
            Good(15, "A wedding in the castle");
            Chronicle.Later("wedding");
            yield return Rest(3);
        }

        // ---- A funeral. 0 in silence, 1 he is not dead, 2 he does not stay dead

        IEnumerator Funeral(int how)
        {
            Vector3 grave = Site(Nook.Hide, 14, 60, out var look), way = Walker.Flat(look - grave).normalized, side = Vector3.Cross(Vector3.up, way);
            var dead = Soldier("Old Konrad", grave, way, 2);
            if (dead == null) yield break;
            dead.Lie();
            var priest = Borrow("Priest");
            var mourners = new List<Actor>();
            if (priest != null) { priest.Warp(Ground_(grave + way * 2.2f), -way); priest.Work(Gesture.Pray); }
            for (int i = 0; i < 3; i++) { var one = BorrowNear(grave, false); if (one == null) break; one.Warp(Ground_(grave + way * (1.2f + i * 0.7f) + side * (i % 2 == 0 ? 1.9f : -1.9f)), grave - one.At); one.Hold(Held.Lantern); one.Face(grave - one.At); mourners.Add(one); }
            Sounds.Play(Noise.Bell, grave + Vector3.up * 14, 1.6f);
            CommandScreen.Say("One slow bell. They bury old Konrad, who has kept the gate for forty years.");
            float until = Time.time + 60, still = 0, sob = 0;
            Vector3 was = player.position;
            Vector3 place = Ground_(grave + way * 2.6f + side * 0.9f);
            while (still < 6)
            {
                bool there = Lead(place, "Stand at his grave for a moment", 3.4f);
                bool quiet = (player.position - was).magnitude < 0.8f * Time.deltaTime + 0.002f;
                was = player.position;
                if (there) { Prompts.Offer("Be silent", still / 6, 5); still = Mathf.Max(0, still + (quiet || acting ? Time.deltaTime : -Time.deltaTime)); }
                if (Time.time > sob) { sob = Time.time + Random.Range(4f, 7f); Sounds.Play(Noise.Sob, grave + way * 1.5f + Vector3.up, 0.9f); if (mourners.Count > 0) mourners[Random.Range(0, mourners.Count)].Play(Gesture.Weep); }
                if (Time.time > until) { CommandScreen.Say("They have buried Konrad. Somebody has asked where you were."); Bad(4, "An empty place at the grave"); if (how == 2) Chronicle.Later("konrad"); yield break; }
                yield return null;
            }
            if (how == 0)
            {
                if (priest != null) { priest.Rest(); priest.Play(Gesture.Bless); Cry_(priest, One("He has opened to everybody who was cold. Now open to him.", "Forty years at the gate. Now he has it behind him.")); }
                Sounds.Play(Noise.Choir, grave + Vector3.up * 2, 1);
                Good(12, "Farewell to Konrad");
                yield return Rest(4);
                if (mourners.Count > 0) { mourners[0].Play(Gesture.Give); Cry_(mourners[0], "He wanted you to have this. He said that powder does not keep in the earth."); Arsenal.Instance?.Give(6, 3); }
                yield return Rest(3);
                yield break;
            }
            Sounds.Play(Noise.Scrape, dead.At, 0.9f);
            yield return Rest(1.4f);
            foreach (var one in mourners) one.Play(Gesture.LookAround);
            if (mourners.Count > 0) Cry_(mourners[0], "Did you hear that? He has moved. He has moved!");
            yield return Rest(2);
            if (how == 1)
            {
                dead.Rise();
                yield return Rest(1.6f);
                dead.Play(Gesture.LookAround);
                Cry_(dead, One("Why is it so cold? And why do you all look like that?", "Who has taken my boots? I only wanted to lie down for a moment!"));
                foreach (var one in mourners) one.Play(Random.value < 0.5f ? Gesture.Cheer : Gesture.Cower);
                yield return Rest(3.4f);
                Cry_(dead, "Buried! With my good belt! Let me go back to my gate, before somebody else sits there.");
                Good(14, "Konrad has slept well");
                Chronicle.Later("gatekeeper");
                dead.GoTo(Escape(dead.At, 14, 40), 1.3f);
                yield return Rest(6);
                yield break;
            }
            // Something looks out of his eyes that was never Konrad.
            foreach (var one in mourners) { one.Hold(Held.None); one.GoTo(Escape(one.At, 12, 35), 3.4f); }
            Vector3 at = dead.At;
            var band = new Band { sprung = true, patience = 2, later = 1 };
            fights = true;
            var risen = Ambushes.Instance != null ? Ambushes.Instance.Raider(Kind.Zombie, at, player.position, band) : null;
            GiveBack(dead);
            if (risen == null) yield break;
            Sounds.Play(Noise.ZombieCall, at + Vector3.up, 1.6f);
            CommandScreen.Say("That is not Konrad any more.");
            until = Time.time + 80;
            while ((risen.Raids || risen.Stirs) && Time.time < until) { Lead(risen.Position, "Give him his rest", 3); yield return null; }
            yield return Rest(1.5f);
            if (priest != null) { priest.Rest(); Cry_(priest, "From now on we burn them. God forgive us, from now on we burn them."); }
            Good(18, "Konrad has his rest");
            yield return Rest(3);
        }

        // ---- What walks at night. 0 it is really there, 1 she walks in her sleep, 2 children

        IEnumerator Ghost(int how)
        {
            Vector3 place = Site(how == 1 ? Nook.Breach : Nook.Hide, 16, 75, out var look);
            var witness = Borrow("Kitchen maid", "Laundress", "Lamplighter", "Old servant");
            Sounds.Play(Noise.Whisper, place + Vector3.up, 1.6f);
            yield return Fetch(witness, One("There is a white woman, down there where it is dark! She has no feet!", "I am not going back there. It walks, and it makes no sound!"));
            GiveBack(witness);
            if (how == 2)
            {
                var kid = BorrowNear(place, true);
                var friend = BorrowNear(place, true);
                if (kid == null) yield break;
                kid.Warp(place, look - place);
                if (friend != null) friend.Warp(Ground_(place + Vector3.right * 0.9f), look - place);
                kid.Work(Gesture.Cower);
                var sheet = Shine_(place + Vector3.up * 1.1f, new Color(0.9f, 0.95f, 1, 0.4f), 1.8f, 7);
                float end = Time.time + 60, moan = 0;
                while (!Lead(place, "Look for the white woman", 3.4f) || !Use("pull the sheet away")) { if (Time.time > moan) { moan = Time.time + 4; Sounds.Play(Noise.WraithCall, place, 0.7f); } if (Time.time > end) { CommandScreen.Say("The white woman giggles, and is gone."); yield break; } yield return null; }
                Destroy(sheet);
                Sounds.Play(Noise.Rustle, place + Vector3.up, 1);
                kid.Rest();
                kid.Play(Gesture.Cheer);
                if (friend != null) friend.Play(Gesture.Clap);
                Cry_(kid, One("You were frightened! A little! I have seen it!", "Do not tell the maid! She has given us honey so that the ghost goes away!"));
                Good(7, "A ghost with dirty feet");
                yield return Rest(4);
                yield break;
            }
            var pale = Stranger_(how == 1 ? "Countess" : "Lady-in-waiting", how == 1 ? "Countess" : "White woman", place, look - place);
            if (pale == null) yield break;
            if (how == 0)
            {
                var skin = pale.body.GetComponentInChildren<SkinnedMeshRenderer>();
                if (skin != null) { var many = skin.sharedMaterials; for (int i = 0; i < many.Length; i++) many[i] = Glow_(new Color(0.7f, 0.86f, 1, 0.34f)); skin.sharedMaterials = many; skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                NightLights.Snuff(place, 14, 40);
            }
            var shine = Shine_(place + Vector3.up * 1.2f, how == 0 ? new Color(0.6f, 0.8f, 1, 0.22f) : new Color(1, 0.8f, 0.5f, 0.3f), how == 0 ? 2.6f : 1, 8);
            float until = Time.time + 95, song = 0;
            if (how == 1)
            {
                // With open eyes, along the edge. Whoever wakes her loses her.
                Vector3 goes = Site(Nook.Breach, 0, 120, out _), bed = Site(Nook.Pit, 0, 100, out _);
                bool led = false;
                float pace = 0;
                Vector3 was = player.position;
                CommandScreen.Say("It is the countess. She sleeps, and she walks. Do not run, and do not wake her.");
                pale.GoTo(goes, 0.7f);
                while (Time.time < until)
                {
                    shine.transform.position = pale.At + Vector3.up * 1.2f;
                    pace = Mathf.Lerp(pace, Walker.Flat(player.position - was).magnitude / Mathf.Max(0.001f, Time.deltaTime), 1 - Mathf.Exp(-4 * Time.deltaTime));
                    was = player.position;
                    if (!acting && Close(pale.At, 7) && pace > 4) { pale.Stop(); pale.Play(Gesture.Hit); Cry_(pale, "Where... who... my feet! Why am I here? Do not touch me!"); Bad(5, "She has woken up"); yield return Rest(4); yield break; }
                    if (!led && Lead(pale.At, "Go to her, slowly", 2.5f) && Keep("take her arm gently", 2.2f)) { led = true; pale.GoTo(bed, 1.2f); goalAt = 0; }
                    if (led) { Lead(pale.At, "Stay beside her", 5); if (pale.Arrived || Close(bed, 4)) break; }
                    yield return null;
                }
                if (!led) { CommandScreen.Say("In the morning she sits on the wall, blue with cold. She remembers nothing."); Bad(5, "Nobody has seen her"); yield break; }
                pale.Stop();
                Cry_(pale, One("He stands at the gate... he has such a kind voice... open, he says...", "Do not let them ring... if they ring, he hears us..."));
                Good(12, "The countess sleeps");
                Chronicle.Note("wary");
                yield return Rest(5);
                yield break;
            }
            // She waits, and she goes on when he comes near, until she is where she wants to have him.
            int walks = 0;
            Vector3 there = place;
            while (true)
            {
                float now = Time.time, rise = 0.12f * Mathf.Sin(now * 1.3f);
                shine.transform.position = pale.At + Vector3.up * (1.2f + rise);
                if (now > song) { song = now + Random.Range(5f, 9f); Sounds.Play(Random.value < 0.5f ? Noise.Choir : Noise.Whisper, pale.At + Vector3.up, 1.2f); }
                bool near = Lead(pale.At, "Follow the white woman", 5.5f);
                if (near && pale.Arrived) { if (walks++ >= 2) break; there = Site(Nook.Hide, 10, 45, out _); pale.GoTo(there, 2.4f); }
                if (now > until) { CommandScreen.Say("She has waited for you. Then she was not there any more."); Chronicle.Later("ghost"); yield break; }
                yield return null;
            }
            pale.Stop();
            pale.Face(player.position - pale.At);
            pale.Play(Gesture.Point);
            Cry_(pale, One("Here he has laid it. For whoever comes after him.", "He said that he would come back for it. I have waited so long."));
            yield return Rest(3);
            Vector3 hole = Ground_(pale.At + pale.Ahead * 0.9f);
            until = Time.time + 40;
            while (!Lead(hole, "Dig where she points", 2.8f) || !Keep("dig", 3, Labour.Dig, hole)) { shine.transform.position = pale.At + Vector3.up * 1.2f; if (Time.time > until) yield break; yield return null; }
            Sounds.Play(Noise.ChestOpen, hole, 1);
            Arsenal.Instance?.Give(10, 5);
            CommandScreen.Say("A small chest: powder, arrows, and a dried rose.");
            yield return Ask("The dried rose", "She looks at it, not at you.", "Give it to her", "It belongs to nobody else.", "Keep it", "It may bring luck.");
            if (picked == 1) { Sounds.Play(Noise.LightsDie, hole, 1); NightLights.Snuff(player.position, 22, 25); Cry_(pale, "He has always taken everything too."); Good(6, "The white woman's chest"); Chronicle.Later("ghost"); }
            else { pale.Play(Gesture.Bow); Cry_(pale, "Now I know the way."); Sounds.Play(Noise.Choir, hole + Vector3.up * 2, 1.4f); Good(20, "She has found her way"); Mend_(); }
            Vector3 up = pale.At;
            for (float t = 0; t < 2.6f; t += Time.deltaTime) { shine.transform.localScale = Vector3.one * (1 - t / 2.6f); shine.transform.position = up + Vector3.up * (1.2f + t); if (t > 1.2f && pale.body.activeSelf) pale.body.SetActive(false); yield return null; }
        }

        // ---- A horse has broken loose. 0 the fog has frightened it, 1 the boy has left the gate open, 2 it runs from something

        int loose = -1;
        Vector3 stallAt;
        Quaternion stallTurn;

        void PutHorseBack()
        {
            if (loose < 0) return;
            if (Cart.Instance != null && Cart.Instance.Loose(loose)) Cart.Instance.HorseAt(loose, stallAt, stallTurn);
            loose = -1;
        }

        readonly Vector3[] track = new Vector3[64];

        IEnumerator Runaway(int how)
        {
            var cart = Cart.Instance;
            int which = Random.Range(0, 2);
            if (cart == null || !cart.Loose(which)) yield break;
            var horse = cart.HorseOf(which);
            var beast = horse.transform;
            stallAt = beast.position; stallTurn = beast.rotation;
            loose = which;
            var boy = Borrow("Stable boy", "Stablemaster", "Groom");
            Sounds.Play(Noise.HorseCall, beast.position + Vector3.up * 2, 2.4f);
            Vector3 to = Escape(beast.position, 14, 40);
            int many = Town.Path(beast.position, to, track), corner = 1;
            float speed = 0, until = Time.time + 95, next = 0, hoof = 0, turnAt = 0;
            CommandScreen.Say("One of the king's horses has broken loose: " + home.Whither(beast.position));
            if (boy != null) { boy.GoTo(Ground_(beast.position), 3.4f); boy.Say(how == 1 ? "It was me! I have not tied him properly! Captain, help me!" : "Hold him! Somebody hold him!", 0.9f); }
            bool held = false;
            while (true)
            {
                float now = Time.time, dt = Mathf.Min(Time.deltaTime, 0.05f), away = Walker.Flat(player.position - beast.position).magnitude;
                if (!held)
                {
                    // It runs, stands and snorts, and runs again when somebody hurries towards it.
                    bool hurried = away < 9 && !acting && PaceOf() > 4;
                    if (corner >= many && now > next || hurried && now > turnAt) { turnAt = now + 3; next = now + Random.Range(3.5f, 7f); to = Escape(beast.position, 12, 38); many = Town.Path(beast.position, to, track); corner = 1; if (Random.value < 0.6f) { Sounds.Play(Noise.HorseCall, beast.position + Vector3.up * 2, 1.5f); horse.Scare(2); } }
                    if (corner < many) next = Mathf.Max(next, now + Random.Range(3.5f, 6f));
                    if (Lead(beast.position + beast.forward * 0.8f, corner < many ? "Follow the horse" : "Go to the horse slowly", 2.7f) && corner >= many && Keep("take hold of the halter", 1.5f)) { held = true; goalAt = 0; Sounds.Play(Noise.Breath, beast.position + Vector3.up * 1.6f, 0.8f); }
                    if (now > until) { CommandScreen.Say("The horse has run until it could run no more. Now it stands at the rail again and limps."); Bad(8, "The horse has run itself lame"); PutHorseBack(); yield break; }
                }
                else
                {
                    Vector3 off = Walker.Flat(player.position - beast.position);
                    if (off.sqrMagnitude > 5) { if (now > turnAt) { turnAt = now + 0.4f; many = Town.Path(beast.position, player.position + Vector3.down, track); corner = 1; } } else many = 0;
                    if (off.magnitude > 14) { held = false; many = 0; next = now + 2; }
                    if (Lead(stallAt + stallTurn * Vector3.forward * 1.5f, "Lead the horse back to its place", 4) && Walker.Flat(beast.position - stallAt).sqrMagnitude < 36) break;
                }
                float want = corner < many ? held ? 2.3f : 5.2f : 0;
                if (corner < many)
                {
                    Vector3 step = Walker.Flat(track[corner] - beast.position);
                    if (step.magnitude < (corner == many - 1 ? 1.6f : 1)) corner++;
                    else
                    {
                        var turn = Quaternion.RotateTowards(beast.rotation, Quaternion.LookRotation(step), Horse.MostTurn(speed) * 1.5f * dt);
                        float straight = Mathf.Clamp01(Vector3.Dot(turn * Vector3.forward, step.normalized) * 1.3f);
                        Vector3 place = beast.position + turn * Vector3.forward * (speed * Mathf.Max(0.15f, straight) * dt);
                        if (UnityEngine.AI.NavMesh.SamplePosition(place, out var hit, 1.2f, UnityEngine.AI.NavMesh.AllAreas)) { place.x = hit.position.x; place.z = hit.position.z; place.y = Mathf.Lerp(place.y, hit.position.y, 1 - Mathf.Exp(-8 * dt)); }
                        cart.HorseAt(which, place, turn);
                    }
                }
                speed = Mathf.MoveTowards(speed, want, dt * 3);
                if (speed > 1.5f && now > hoof) { hoof = now + 1.1f / speed; Sounds.Play(Noise.Hoof, beast.position, 0.9f); }
                if (boy != null && now > next - 1 && !Near__(boy.At, beast.position)) boy.GoTo(Ground_(beast.position - Walker.Flat(beast.position - boy.At).normalized * 3.5f), held ? 1.6f : 3);
                yield return null;
            }
            PutHorseBack();
            Good(14, "The horse is back");
            if (boy != null) { boy.Face(beast.position - boy.At); boy.Play(Gesture.Bow); Cry_(boy, how == 1 ? "I will never sleep in the hay again! Please, do not tell the stablemaster!" : how == 2 ? "Look at his flank, Captain. Those are claws. Something has been in the stable." : One("He has only heard the wind. And I have heard my heart.", "Good boy. Good boy. The captain too.")); }
            if (how == 2) Chronicle.Note("wary");
            yield return Rest(4);
        }

        Vector3 pacedAt;
        float paced;
        int pacedOn;
        /// How fast he goes just now.
        float PaceOf()
        {
            if (pacedOn != Time.frameCount) { float d = Walker.Flat(player.position - pacedAt).magnitude; paced = pacedOn == Time.frameCount - 1 ? Mathf.Lerp(paced, d / Mathf.Max(0.001f, Time.deltaTime), 1 - Mathf.Exp(-5 * Time.deltaTime)) : 0; pacedAt = player.position; pacedOn = Time.frameCount; }
            return paced;
        }

        // ---- A gambler's debt. 0 he owes it, 1 they have cheated him, 2 he owes it to somebody whom he fears

        IEnumerator Debt(int how)
        {
            Vector3 place = Site(Nook.Fire, 6, 80, out var fire), way = Walker.Flat(place - fire).normalized;
            var poor = Borrow("Groom", "Porter", "Stable hand", "Carter");
            var one = Soldier("Veit", Ground_(place + way * 3 + Vector3.Cross(Vector3.up, way)), -way, 2);
            var two = Soldier("Lenz", Ground_(place + way * 3 - Vector3.Cross(Vector3.up, way)), -way, 4);
            if (poor == null || one == null || two == null) yield break;
            poor.Warp(Ground_(place + way * 1.4f), way);
            poor.Work(Gesture.Cower);
            one.Face(poor.At - one.At); two.Face(poor.At - two.At);
            Sounds.Play(Noise.ManShout, place + Vector3.up * 1.6f, 1.4f);
            CommandScreen.Say("At one of the fires two guards have got hold of somebody: " + home.Whither(place));
            float until = Time.time + 55, next = 0;
            int turn = 0;
            while (!Lead(place + way * 2, "Two guards press somebody for money", 4.4f))
            {
                if (Time.time > next) { next = Time.time + 4; var who = turn++ % 2 == 0 ? one : two; who.Play(turn % 3 == 0 ? Gesture.Attack : Gesture.Point); if (turn % 3 == 0) { poor.Play(Gesture.Hit); Sounds.Play(Noise.FleshHit, poor.At + Vector3.up, 0.8f); } if (Close(place, 26)) who.Say(One("Tonight, we said!", "Turn out your pockets!", "And the boots! The boots are worth something!"), 0.6f); }
                if (Time.time > until) { CommandScreen.Say("They have taken his boots and his coat. He says that he has fallen."); Bad(6, "Boots and coat"); Chronicle.Later("boots"); yield break; }
                yield return null;
            }
            Cry_(one, "He owes us forty pennies, Captain. Dice are dice.");
            yield return Rest(3);
            Cry_(poor, how == 1 ? "Six and six, seven times one after the other! Is that luck? Is it?" : how == 2 ? "Not to them! They only fetch it. For him in the tower, the one with the grey eyes." : "I had a good hand all evening. All evening, until the last throw.");
            yield return Rest(3.4f);
            yield return Ask("Forty pennies", how == 1 ? "The dice lie between them on a drum. They lie very quietly." : "His hands shake. His wife does not know anything of it.",
                "Pay for him", "Your own purse becomes lighter by it.", "Throw for it", "You against them. All or nothing.", how == 1 ? "Look at the dice" : "Forbid the game", how == 1 ? "One of them feels heavy." : "No more dice behind these walls.");
            if (picked == 0) { Bad(10, "Forty pennies"); poor.Rest(); poor.Play(Gesture.Homage); Cry_(poor, "You will get it back. Every penny, and one more."); Renown.Earn(8, "Forty pennies"); Chronicle.Later(Random.value < 0.6f ? "penny" : "dice"); }
            else if (picked == 1)
            {
                int mine = 0, theirs = 0;
                until = Time.time + 30;
                gripped = 0;
                while (!Lead(place + way * 2, "Throw the dice", 4.4f) || !Keep("shake the dice", 1)) { if (Time.time > until) yield break; yield return null; }
                do { mine = Random.Range(1, 7) + Random.Range(1, 7); theirs = how == 1 && Random.value < 0.5f ? 12 : Random.Range(1, 7) + Random.Range(1, 7); } while (mine == theirs);
                Sounds.Play(Noise.WoodHit, place, 0.8f);
                CommandScreen.Say("You throw " + mine + ".");
                yield return Rest(2.4f);
                Sounds.Play(Noise.WoodHit, place, 0.8f);
                CommandScreen.Say("Veit throws " + theirs + ".");
                yield return Rest(2);
                poor.Rest();
                if (mine > theirs) { poor.Play(Gesture.Cheer); one.Play(Gesture.CrossArms); Cry_(two, "The captain has luck. We had better believe that it is luck."); Good(18, "All or nothing"); }
                else { one.Play(Gesture.Cheer); Cry_(one, "Thank you, Captain! Come again tomorrow!"); Bad(16, "All or nothing"); }
            }
            else if (picked == 2 && how == 1) { one.Play(Gesture.LookAround); two.Work(Gesture.Cower); Cry_(two, "Lead? In our dice? Who puts lead into... Veit!"); poor.Rest(); poor.Play(Gesture.Clap); Good(18, "Lead in the dice"); }
            else if (picked == 2) { poor.Rest(); one.Play(Gesture.Salute); Cry_(one, how == 2 ? "We forbid it to ourselves, Captain. But tell it to him in the tower." : "As you say. And what do we do all night? Talk to each other?"); Good(8, "No more dice"); if (how == 2) Chronicle.Note("wish.Spy"); }
            else { one.Play(Gesture.Nod); Cry_(one, "The captain has not seen anything. Good."); Bad(4, "Seen, and gone on"); Chronicle.Later("boots"); }
            yield return Rest(4);
        }

        // ---- A prophecy. 0 it is true, 1 it is not

        IEnumerator Prophecy(int how)
        {
            if (!Unseen(player.position, 12, 24, out var from)) yield break;
            var crone = Stranger_("Hen wife", "Old woman", from, player.position - from);
            if (crone == null) yield break;
            crone.Hold(Held.Staff);
            float until = Time.time + 30, step = 0;
            while (!Close(crone.At, 2.8f)) { if (Time.time > step) { step = Time.time + 0.4f; crone.GoTo(Ground_(player.position + Vector3.down + Walker.Flat(crone.At - player.position).normalized * 1.4f), 1.6f); } if (Time.time > until) yield break; yield return null; }
            crone.Stop();
            crone.Face(player.position - crone.At);
            crone.figure.LookAt(player.position + Vector3.up * 0.6f);
            Sounds.Play(Noise.Whisper, crone.Mouth, 0.8f);
            var comes = home.Foresee(how == 0, out string verse);
            Cry_(crone, "You there. With the sword. Give me your hand, no, the other one.");
            yield return Rest(3.4f);
            crone.Play(Gesture.Talk);
            Cry_(crone, verse);
            yield return Rest(4.6f);
            yield return Ask("The old woman", verse, "Warn the men", "Better cold feet than cold hearts.", "Ask what helps", "She wants something for it.", "Laugh about it", "They always say something of this kind.");
            if (picked == 0) { Chronicle.Note("wary"); crone.Play(Gesture.Nod); Cry_(crone, "He listens. That is new."); if (how == 1) Chronicle.Later("crone"); else Good(5, "Forewarned"); }
            else if (picked == 1) { Bad(5, "A coin for the old woman"); Chronicle.Note("charm"); crone.Play(Gesture.Bless); Cry_(crone, "Salt on the threshold, iron in the hand. And do not open to anybody who does not blink."); Mend_(); }
            else { crone.Play(Gesture.Point); Cry_(crone, "Laugh, laugh. She laughed too, the one before you."); }
            yield return Rest(2.6f);
            crone.GoTo(Escape(crone.At, 14, 40), 1.3f);
            until = Time.time + 14;
            while (Time.time < until && (Close(crone.At, 16) || Ambushes.InView(crone.At, 1))) yield return null;
        }

        // ---- A guard asleep at his post. 0 tired, 1 somebody has given him something, 2 he has not slept for three nights, and for a reason

        IEnumerator Sleeper(int how)
        {
            Vector3 place = Site(Nook.Watch, 12, 80, out var look);
            var man = Soldier("Ruprecht", place, look - place, 1);
            if (man == null) yield break;
            man.Lie();
            float until = Time.time + 80, snore = 0;
            CommandScreen.Say("One of the posts does not answer: " + home.Whither(place));
            while (!Lead(place, "Look after the silent post", 2.8f) || !Use("shake him by the shoulder"))
            {
                if (Time.time > snore) { snore = Time.time + 4.4f; Sounds.Play(Noise.Snore, man.At + Vector3.up * 0.3f, 1.2f); }
                if (Time.time > until) { CommandScreen.Say("Nobody has looked after the silent post."); if (how == 1) { Chronicle.Note("spied"); home.RaidAt = Mathf.Min(home.RaidAt, Time.time + 80); } yield break; }
                yield return null;
            }
            if (how == 1)
            {
                CommandScreen.Say("He does not wake up. Beside him lies a cup, and it smells of poppies.");
                goalAt = 0;
                gripped = 0;
                until = Time.time + 30;
                while (!Lead(place, "Wake him, whatever it takes", 2.8f) || !Keep("rub his face with cold water", 3, Labour.Bandage, man.At + Vector3.up * 0.3f)) { if (Time.time > until) yield break; yield return null; }
                man.Rise();
                yield return Rest(1.5f);
                man.Play(Gesture.LookAround);
                Cry_(man, "She was so friendly... a jug of warm wine, she said, for the poor man in the cold. Captain, she asked when the watch changes!");
                Chronicle.Note("wary");
                Good(15, "The sleeping post");
                yield return Rest(5);
                yield break;
            }
            man.Rise();
            yield return Rest(1.4f);
            man.Play(Gesture.Salute);
            Cry_(man, how == 2 ? "My daughter has a fever. I hold her by night, and by day I stand... by night I stand too." : One("I was not asleep! I have listened with closed eyes!", "Captain! I... the stars... there are no stars."));
            yield return Rest(3.6f);
            yield return Ask("Asleep on watch", how == 2 ? "He sways on his feet." : "There is straw in his hair.", "Take his watch", "Half an hour. Nobody has to know.", "Send him home", "Somebody else will stand here.", "Report him", "Ten strokes, and an example.");
            if (picked == 0)
            {
                man.Play(Gesture.Nod);
                float stood = 0;
                until = Time.time + 60;
                while (stood < 14 && Time.time < until) { if (Lead(place, "Stand in his place", 4)) stood += Time.deltaTime; Prompts.Offer("On watch", stood / 14, 1); yield return null; }
                if (stood < 14) { Cry_(man, "It is all right, Captain. I stand again."); yield return Rest(3); yield break; }
                Cry_(man, One("That was the best sleep of my life. I owe you one, Captain.", "I have dreamt of bread. Thank you."));
                Good(12, "You have kept his watch");
                Chronicle.Later("watch");
            }
            else if (picked == 1) { man.Play(Gesture.Bow); Cry_(man, how == 2 ? "Home... Thank you. I will tell her that the captain has sent me." : "Home? And no report? You are ill, Captain. Ill, or a saint."); Good(how == 2 ? 14 : 5, "Sent home"); if (how == 2) Chronicle.Later("fever"); man.GoTo(Escape(man.At, 14, 40), 1.5f); }
            else { man.Play(Gesture.Salute); Cry_(man, "Yes, Captain."); if (how == 2) { Bad(8, "He has said nothing more"); Chronicle.Later("grudge"); } else Good(4, "Order on the wall"); }
            yield return Rest(5);
        }

        // ---- A child is born. 0 a girl, 1 twins, 2 it takes its time

        IEnumerator Birth(int how)
        {
            Vector3 door = Site(Nook.Hide, 12, 60, out var look), well = Site(Nook.Well, 0, 200, out _);
            var maid = Borrow("Maid", "Laundress", "Kitchen maid");
            if (maid == null) yield break;
            yield return Fetch(maid, One("The mason's wife! It begins! We need water, and somebody who does not faint!", "The child is coming! Now! Water, Captain, water from the well!"));
            maid.GoTo(Ground_(door + Walker.Flat(look - door).normalized * 1.2f), 3);
            var father = Borrow("Mason", "Wall mason", "Smith");
            if (father != null) father.GoTo(Ground_(door + Walker.Flat(look - door).normalized * 3), 2.6f);
            float until = Time.time + 110, moan = 0, walk = 0;
            bool full = false;
            while (true)
            {
                float now = Time.time;
                if (now > moan) { moan = now + Random.Range(6f, 10f); Sounds.Play(Noise.Breath, door + Vector3.up, 1.6f); if (Random.value < 0.4f) Sounds.Play(Noise.Sob, door + Vector3.up, 1); }
                if (father != null && now > walk && Close(door, 40)) { walk = now + 3.5f; father.GoTo(Ground_(door + Walker.Flat(look - door).normalized * 3 + Town.Some(2.4f)), 1.7f); }
                if (!full) { if (Lead(well, "Water from the well", 2.8f) && Use("fill the bucket")) { full = true; Carry(Cargo.Bucket); Sounds.Play(Noise.Release, well, 0.7f); goalAt = 0; } }
                else if (Lead(maid.At, "Bring the water to the maid", 3) && Use("give her the water")) break;
                if (now > until) { Carry(Cargo.None); CommandScreen.Say("Somebody else has brought the water. It is a boy, they say. He is loud."); yield break; }
                yield return null;
            }
            Burden.Give(maid.figure, Held.Bucket);
            carries = false;
            Cry_(maid, how == 2 ? "Warm it! Tear the linen! And you, stay with the father, before he falls over." : "Good. Now wait here. And keep the father away from the door!");
            yield return Rest(how == 2 ? 6 : 3);
            if (father != null)
            {
                father.Work(Gesture.Weep);
                Cry_(father, One("She screams. Why does she scream so? I have built walls, I can do nothing here.", "If it is a boy he gets my hammer. If it is a girl she gets it too."));
                yield return Rest(3);
                until = Time.time + 25;
                gripped = 0;
                while (Time.time < until) { if (Lead(father.At, "Stay with the father", 2.8f) && Keep("put a hand on his shoulder", 2.5f)) break; yield return null; }
                father.Rest();
            }
            Sounds.Play(Noise.Sob, door + Vector3.up, 2);
            yield return Rest(1.2f);
            Sounds.Play(Noise.Bell, door + Vector3.up * 14, 1.4f);
            maid.Play(Gesture.Cheer);
            Cry_(maid, how == 1 ? "Two! There are two of them! Both have your nose, mason!" : how == 0 ? "A girl! And what a voice! They will hear her as far as the village!" : "It is there. It has taken its time, but it is there, and it breathes.");
            if (father != null) father.Play(how == 1 ? Gesture.Cower : Gesture.Cheer);
            yield return Rest(3.6f);
            yield return Ask("A name", "The mother lets you ask what you would call the child. She will think about it.", "After the king", "He will pretend not to be touched.", "After you", "One captain more in this castle.", "Hope", "It is short, and everybody can use it.");
            if (picked >= 0) { Chronicle.Note("child", picked + 1); Cry_(maid, picked == 0 ? "After the king! He will cry. He always cries." : picked == 1 ? "Ha! She says: only if you teach the child how to run away in time." : "Hope. Yes. She says that this is good, this is very good."); }
            Good(18, "A child is born");
            Chronicle.Later("child");
            yield return Rest(4);
        }

        // ---- What comes of it, some time later

        /// Something that he did or did not do comes back to him. Null when nothing is waiting.
        IEnumerator Echo()
        {
            var all = new[]
            {
                "bread", "kitchen", "honest", "robbed", "grudge", "ashes", "poison", "faithful", "lost", "arm", "anna", "friends", "berend", "wedding", "konrad", "gatekeeper", "ghost", "penny", "dice", "boots", "crone", "watch", "fever", "child"
            };
            string which = null;
            int many = 0;
            foreach (string key in all) if (Chronicle.Waits(key, out int since) && Campaign.Done > since && Random.Range(0, ++many) == 0) which = key;
            if (which == null) return null;
            Chronicle.Over(which);
            return After(which);
        }

        internal string TestEcho(string key) { End(); Play(new Tale { key = "Echo" }, 0, After(key)); return "later: " + key; }

        IEnumerator After(string key)
        {
            (string who, string words, int points, string why) it = default;
            bool child = false;
            switch (key)
            {
                case "bread": child = true; it = ("", "My mother is on her feet again! This is for you. It is only an apple, but it is red.", 10, "An apple for a loaf"); break;
                case "kitchen": child = true; it = ("", "I am allowed to stir the soup now! With both hands! The cook says that I am better than the last one.", 8, "The new kitchen hand"); break;
                case "honest": it = ("Porter", "The one you did not lock up, Captain: he carries for two, and he has not taken a crumb. He has told me who has.", 14, "An honest man"); break;
                case "robbed": it = ("Steward", "Captain, the silver spoons are gone. And your friend with the thin face is gone too.", -12, "The silver spoons"); break;
                case "grudge": it = ("Cook", "They do not speak with each other any more, since the matter with you. Somebody has spat into the soup. I do not know whose soup.", -4, "Bad blood"); break;
                case "ashes": it = ("Mason", "We have built it up again, but the stones are still black. The king has paid for it out of the money for the feast.", -5, "Black stones"); break;
                case "poison": it = ("Countess", "The king's dog is dead, Captain. He ate what the king had left on his plate. Whoever it was, he is still here.", -8, "The king's dog"); Chronicle.Note("wish.Poison"); break;
                case "faithful": it = ("Gatekeeper", "The one you took back has stood on the wall every night. Last night he heard them before the dogs did. Tell him something kind.", 14, "He has stayed"); Chronicle.Note("wary"); break;
                case "lost": it = ("Carter", "I have found a man on the road, frozen, not far from the gate. He had a belt like yours. He sat there as if he were waiting.", -6, "Not far from the gate"); break;
                case "arm": child = true; it = ("", "Look, I can move my fingers again! You did come. The others only shouted.", 5, "An arm in a sling"); break;
                case "anna": it = ("Falconer", "A letter has come over the river. She says yes! She says that the captain has to come to the feast!", 10, "A letter from Anna"); Chronicle.Note("wish.Wedding"); break;
                case "friends": it = ("Armourer", "Aldric and Berend have shared a watch, a cup and a blanket. I hear them laugh as far as the forge. It is unbearable.", 8, "Two friends"); break;
                case "berend": it = ("Healer", "Berend will keep the arm, but he will not lift a sword again before summer. Aldric carries his soup to him, every day.", -5, "Before summer"); break;
                case "wedding": it = ("Lady-in-waiting", "They still dance, those two, even when there is no music. She has baked this for you. Eat it while it is warm.", 8, "Wedding cake"); Mend_(); break;
                case "konrad": it = ("Priest", "The grave of old Konrad is open, Captain. From the inside. I have told nobody else.", 0, null); Chronicle.Note("spied"); break;
                case "gatekeeper": it = ("Gatekeeper", "Old Konrad sits at the gate again and tells everybody how it is over there. He says that the soup is better.", 8, "Better soup"); break;
                case "ghost": it = ("Laundress", "She stands beside my bed, the white one. She does nothing. She only looks as if you owed her something.", -3, "Somebody waits"); Chronicle.Note("wish.Ghost"); break;
                case "penny": it = ("Groom", "Forty pennies, Captain. And one. I have not touched a die since. Well, once. But I have won.", 20, "Forty-one pennies"); break;
                case "dice": it = ("Groom", "Captain... it is eighty now. I had such a good hand!", -4, "Eighty pennies"); Chronicle.Note("wish.Debt"); break;
                case "boots": it = ("Smith", "One of our boys goes barefoot, in this cold. He says that he has given his boots away. To whom, he does not say.", -4, "Barefoot"); break;
                case "crone": it = ("Gatekeeper", "The men have stood on the wall all night because of the old woman. Nothing came. They have found a few words for her, and for you.", -4, "Cold feet for nothing"); break;
                case "watch": it = ("Porter", "Ruprecht has asked me to give you this. Arrows, good ones. He says: for half an hour.", 6, "For half an hour"); Arsenal.Instance?.Give(8, 0); break;
                case "fever": child = true; it = ("", "Are you the captain who sent my father home? I am well again. He has slept for two days!", 14, "She is well again"); break;
                default:
                    int name = Chronicle.Of("child");
                    it = ("Mason", "Do you hear that? That is " + (name == 1 ? "the little king" : name == 2 ? "your namesake" : "our Hope") + "! She has thrown a spoon at the priest. She will be a great one.", 10, "The youngest one"); break;
            }
            var who = child ? BorrowNear(player.position, true) : Borrow(it.who);
            if (who == null) yield break;
            yield return Fetch(who, it.words, 22);
            who.Play(it.points > 0 ? Gesture.Bow : Gesture.Nod);
            if (it.points > 0) Good(it.points, it.why); else if (it.points < 0) Bad(-it.points, it.why);
            yield return Rest(4);
        }
    }
}
