using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Plays the game by itself: starts it, does what Temp/ptk_play.txt says, and writes down what happens, every error and pictures.
    /// One step in a line: the second, what to do, and with what. Play mode is left at "end".
    [InitializeOnLoad]
    static class PlayTest
    {
        const string Plan = "Temp/ptk_play.txt", Log = "Temp/ptk_play_log.txt", Running = "ptk_play_running";

        static readonly StringBuilder log = new StringBuilder();
        static readonly Dictionary<string, int> errors = new Dictionary<string, int>();
        static List<(float at, string what, string with)> steps;
        static float began, nextNote, slowest, sum;
        static int frames, shots, done;
        static Vector3 kingWas;

        static double waited;
        static bool locked;

        static PlayTest() { EditorApplication.update += Tick; }

        [BridgeCommand("play")]
        public static string Play()
        {
            if (EditorApplication.isPlaying) return "ERROR already playing";
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty) return "ERROR unsaved changes in the scene";
            if (!Early && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "World") EditorSceneManager.OpenScene("Assets/_Game/Scenes/World.unity");
            Keep();
            File.Delete(Log);
            SessionState.SetBool(Running, true);
            EditorApplication.isPlaying = true;
            return "started";
        }

        /// What the player had before the first test play. Kept in the project's Library, so that a restart of Unity does not lose it.
        const string Kept = "Library/ptk_kept.txt", KeptPurse = "Library/ptk_kept_purse.txt";
        static void Keep()
        {
            if (!File.Exists(KeptPurse)) File.WriteAllText(KeptPurse, PlayerPrefs.GetString("ptk.purse", ""));
            if (!File.Exists(Kept)) File.WriteAllText(Kept, PlayerPrefs.GetInt("ptk.bestscore", 0) + "\n" + PlayerPrefs.GetString("ptk.save", ""));
        }

        /// Puts the best score and the saved journey back as they were before the test plays.
        [BridgeCommand("cleartests")]
        static string ClearTests()
        {
            string had = "best score " + PlayerPrefs.GetInt("ptk.bestscore", 0) + ", saved journey " + PlayerPrefs.HasKey("ptk.save") + ", touch " + SessionState.GetBool("ptk.touch", false);
            if (!File.Exists(Kept)) return "nothing kept, nothing changed: " + had;
            var kept = File.ReadAllText(Kept).Split(new[] { '\n' }, 2);
            if (int.Parse(kept[0]) > 0) PlayerPrefs.SetInt("ptk.bestscore", int.Parse(kept[0])); else PlayerPrefs.DeleteKey("ptk.bestscore");
            if (kept[1].Length > 0) PlayerPrefs.SetString("ptk.save", kept[1]); else PlayerPrefs.DeleteKey("ptk.save");
            if (File.Exists(KeptPurse))
            {
                string purse = File.ReadAllText(KeptPurse);
                if (purse.Length > 0) PlayerPrefs.SetString("ptk.purse", purse); else PlayerPrefs.DeleteKey("ptk.purse");
                Purse.Again();
                File.Delete(KeptPurse);
            }
            PlayerPrefs.DeleteKey("ptk.advice");
            PlayerPrefs.Save();
            SessionState.SetBool("ptk.touch", false);
            File.Delete(Kept);
            return "was: " + had + "; now: best score " + PlayerPrefs.GetInt("ptk.bestscore", 0) + ", saved journey " + PlayerPrefs.HasKey("ptk.save");
        }

        /// One errand after the other, as a new reign would bring them. Afterwards everything is as it was.
        static string Picks(int many)
        {
            string was = Campaign.Write(false);
            var phase = Campaign.Phase;
            var words = new System.Text.StringBuilder("roads:");
            foreach (Road road in Enum.GetValues(typeof(Road))) words.Append(' ').Append(road).Append(' ').Append(RoyalPath.PointsOf(road));
            Campaign.Begin();
            words.Append("\norder:");
            var seen = new HashSet<string>();
            int wrong = 0, repeats = 0;
            for (int i = 0; i < many; i++)
            {
                var it = Campaign.Now;
                if (!seen.Add(it.Key) && i < Campaign.Errands.Length * 2 / 3) repeats++;
                words.Append(' ').Append(it.Key).Append('(').Append(Campaign.Goal).Append(' ').Append(it.Rule).Append(')');
                var goal = Campaign.Goal;
                Campaign.Finish();
                if (Campaign.Goal == goal || Campaign.Now.Rule == it.Rule) wrong++;
            }
            words.Append("\nsame place or kind twice in a row: ").Append(wrong).Append(", early repeats: ").Append(repeats).Append(", different: ").Append(seen.Count);
            Campaign.Read(was, false);
            Campaign.Settle(phase);
            return words.ToString();
        }

        /// The whole game from its first scene, as the player gets it.
        [BridgeCommand("playstart")]
        public static string PlayStart()
        {
            if (EditorApplication.isPlaying) return "ERROR already playing";
            for (int i = 0; i < EditorSceneManager.sceneCount; i++) if (EditorSceneManager.GetSceneAt(i).isDirty) return "ERROR unsaved changes in the scene";
            EditorSceneManager.OpenScene("Assets/_Game/Scenes/Start.unity");
            SessionState.SetBool(FromStart, true);
            return Play();
        }
        const string FromStart = "ptk_play_from_start";
        static bool Early => SessionState.GetBool(FromStart, false);

        static void Tick()
        {
            if (!SessionState.GetBool(Running, false)) return;
            if (!EditorApplication.isPlaying) { if (steps != null) Finish(); else if (waited > 0) { waited = 0; SessionState.SetBool(Running, false); } return; }
            Application.runInBackground = true; // else it stands still while another window is in front
            // Nobody waits longer than this: a play that hangs is ended, so that the next one can begin.
            if (waited == 0) waited = EditorApplication.timeSinceStartup;
            if (EditorApplication.timeSinceStartup - waited > (steps == null ? 45 : 50 + 1.6f * (steps.Count > 0 ? steps[steps.Count - 1].at : 30))) { Note("TEST FAILED, ended by the clock"); Finish(); return; }
            if (steps == null && !Early && (King.Instance == null || Time.timeSinceLevelLoad < 0.3f)) return;
            if (steps == null) Begin();
            try { Go(); } catch (Exception e) { Note("TEST FAILED " + e); Finish(); }
        }

        static float nextHand;
        static int handShots;
        /// Something changes hands: a picture of it four times a second, and how near the hands were.
        static void Hands()
        {
            if (HandOver.Gap >= 0) { Note("HAND " + (HandOver.Gap * 100).ToString("0") + " cm from the thing when it changed hands, the king looks along " + King.Instance.transform.eulerAngles.y.ToString("0")); HandOver.Gap = -1; }
            if (!HandOver.Runs || Time.unscaledTime < nextHand) return;
            nextHand = Time.unscaledTime + 0.25f;
            ScreenCapture.CaptureScreenshot("Temp/ptk_hand_" + (handShots++ % 20).ToString("00") + ".png");
        }

        static void Begin()
        {
            Application.runInBackground = true;
            Application.logMessageReceived += OnLog;
            log.Clear(); errors.Clear();
            steps = File.ReadAllLines(Plan).Where(l => l.Trim().Length > 0).Select(l => l.Trim().Split(' ')).Select(p => (float.Parse(p[0], CultureInfo.InvariantCulture), p[1], p.Length > 2 ? p[2] : "")).ToList();
            // Scripts saved meanwhile are taken in afterwards. Taking them in now would tear the game apart.
            if (!locked) { locked = true; EditorApplication.LockReloadAssemblies(); }
            began = Time.time;
            nextNote = done = shots = frames = 0;
            sum = slowest = 0;
        }

        static void OnLog(string words, string where, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning) return;
            string key = words + "\n" + string.Join("\n", where.Split('\n').Take(4));
            errors[key] = errors.TryGetValue(key, out int n) ? n + 1 : 1;
        }

        static void Note(string words) => log.AppendLine((Time.time - began).ToString("0.0", CultureInfo.InvariantCulture) + "  " + words);

        static int lastFrame;
        static float rate = 1, atMost; // a pause of the game sets its speed back to 1: not in a test. Real seconds after which it ends in any case

        static void Go()
        {
            if (Time.frameCount == lastFrame) return;
            lastFrame = Time.frameCount;
            if (!Early && (King.Instance == null || Camera.main == null)) return; // the world is being loaded
            if (Time.timeScale < 0.2f) began -= Mathf.Min(Time.unscaledDeltaTime, 0.1f) - Time.deltaTime; // the plan goes on while the game pauses
            float now = Time.time - began, ms = Time.unscaledDeltaTime * 1000;
            if (rate != 1 && Time.timeScale == 1) Time.timeScale = rate;
            if (!Choice.Open) askedAt = Time.unscaledTime;
            else if (answers && Time.unscaledTime > askedAt + 1.5f) { Note("picks card " + picked % 2 + " of a choice"); Choice.Choose(picked++ % 2); }
            if (atMost > 0 && Time.realtimeSinceStartup > atMost) { atMost = 0; Note("time is up"); Finish(); return; }
            frames++; sum += ms; slowest = Mathf.Max(slowest, ms);
            if (ms > 100) Note("HITCH " + ms.ToString("0") + " ms, script " + (Time.realtimeSinceStartup - Time.unscaledTime).ToString("0.000") + ", window in front " + UnityEditorInternal.InternalEditorUtility.isApplicationActive + ", memory " + System.GC.CollectionCount(0));
            if (legsOn) legsHigh = Mathf.Max(legsHigh, Camera.main.transform.position.y);
            if (King.Instance != null) { Fights(); EscortProbe.Frame(); MarchJitter.Frame(); HullProbe.Frame(); BirthProbe.Frame(); HitProbe.Frame(Note); RideProbe.Frame(); Hands(); if (FightProbe.Frame() is string fought) { Note(fought); if (FightSeries.Over) { Finish(); return; } } }
            if (GlareProbe.Frame() is string steady) Note(steady);
            if (WaysWalk.Frame() is string led) Note(led);
            if (RealmWalk.Frame() is string walked) { if (walked == "picture") Shoot("me"); else Note(walked); }
            if (now >= nextNote) { nextNote = now + (what4 > 0 ? what4 : 4); Report(); File.WriteAllText("Temp/ptk_play_part.txt", log.ToString()); }
            while (done < steps.Count && now >= steps[done].at) { var (_, what, with) = steps[done++]; Do(what, with); if (steps == null) return; }
        }

        static void Do(string what, string with)
        {
            var arms = Arsenal.Instance;
            var cart = ProtectTheKing.Cart.Instance;
            switch (what)
            {
                case "end": Finish(); return;
                case "coins": Purse.Earn(int.Parse(with)); break;
                case "potions": Purse.Earn(int.Parse(with) * Purse.PotionPrice); for (int i = 0; i < int.Parse(with); i++) Purse.Buy(Brew.Healing); break;
                case "nopotion": while (Purse.Use(Brew.Healing)) { } break;
                case "buy": Note("bought " + with + ": " + Purse.Buy(Goods.Find(with))); break;
                case "wear": Purse.Wear(Goods.Find(with)); break;
                case "purse": Note("coins " + Purse.Coins + ", potions " + Purse.Potions + ", left behind " + Purse.LostMen + ", breaks shown " + Films.Breaks + ", cabin " + (cart != null ? cart.Whole.ToString("0.00") : "none") + ", king " + King.Instance?.GetComponent<Life>().Share.ToString("0.00") + ", fallen " + Guard.Fallen.Count); break;
                case "flames": foreach (var l in CarriedLight.All) Note(l.TellFlame()); break;
                case "lives": foreach (var g in UnityEngine.Object.FindObjectsByType<Guard>(FindObjectsSortMode.None)) Note("life of " + g.name + " " + g.GetComponent<Life>().Share.ToString("0.00")); break;
                case "strengths": Note(Guard.TellStrengths()); break;
                case "scores": Note(Scores.Tell()); break;
                case "mods": Note(cart.TellMods() + "; " + cart.TellEngine()); break; // what is fixed to the carriage, and what it does just now
                case "visit": Game.Visit(Array.FindIndex(Game.Places, one => one.name == with.Replace('_', ' '))); break; // visit Silk_Wood: as the button in the menu
                case "ways": Note(with.StartsWith("touch,") ? TouchPlan(with.Substring(6)) : CastleWays.Test(with)); break; // ways, ways wish,Stables, ways send,Chapel, ways plan, ways touch,Chapel, ways sign,Smithy,9
                case "follow_arrow": WaysWalk.Begin(with); break; // follow_arrow Stables: the commander goes there as the arrow says
                case "danger": Note(CommandScreen.TellDanger()); break; // where the red lines point
                case "potion": Note("potion screen " + (PotionScreen.Now != null)); if (PotionScreen.Now != null) PotionScreen.Now.Test(with); break;
                case "brew": Note(BrewBelt.Test(with)); break; // brew Light: reaches for that potion; brew open: the bottles; brew: how it stands
                case "mission": Note(Missions.Test(with)); break; // how the rule of this errand stands; mission got,2; mission left,0.05
                case "saved": Campaign.Read(with, false); Note("read as " + Campaign.Write(false)); break; // saved mine;2;3;0,4: an errand as an older game wrote it
                case "picks": Note(Picks(int.Parse(with))); break; // the order of so many errands, one after the other
                case "stock": var few = with.Split(','); var sort = (Brew)Enum.Parse(typeof(Brew), few[0]); while (Purse.Use(sort)) { } Purse.Give(sort, int.Parse(few[1])); break; // stock Light,0
                case "purseis": PlayerPrefs.SetString("ptk.purse", with); Purse.Again(); Note(BrewBelt.Test("")); break; // purseis 120|3||: a purse as an older game has saved it
                case "film": Note("film finished: " + TestFilm.Finish(with != "early")); break;
                case "shop": if (with == "close") ShopScreen.Now?.Close(); else if (ShopScreen.Now != null) ShopScreen.Now.Turn(int.Parse(with)); else ShopScreen.Open(null); break;
                case "strike": for (int i = 0; i < int.Parse(with); i++) King.Instance.GetComponent<Life>().TakeHit(60, King.Instance.Position + new Vector3(UnityEngine.Random.Range(-3f, 3f), 0, UnityEngine.Random.Range(-3f, 3f))); break; // at the king, wherever he sits
                case "sting": var eyeNow = Camera.main.transform; eyeNow.GetComponentInParent<Life>().TakeHit(float.Parse(with, CultureInfo.InvariantCulture), eyeNow.position + eyeNow.forward * 1.2f + eyeNow.right * UnityEngine.Random.Range(-1.5f, 1.5f)); break; // the commander is struck
                case "slash": // slash 30: the commander's blade meets the nearest creature, wherever it is
                    var sore = Threat.Nearest(Camera.main.transform.position, 60, true);
                    if (sore != null) { Vector3 to = Walker.Flat(sore.Position - Camera.main.transform.position).normalized; sore.TakeHit(float.Parse(with, CultureInfo.InvariantCulture), sore.Position + Vector3.up * UnityEngine.Random.Range(0.7f, 1.5f) - to * 0.3f, (to + Vector3.Cross(Vector3.up, to) * UnityEngine.Random.Range(-1.5f, 1.5f)).normalized, Weapon.Sword, true); }
                    break;
                case "win": Journey.Instance.Win(); break;
                case "grass": // grass metres,density
                    var lawn = Terrain.activeTerrain; var how = with.Split(',');
                    lawn.detailObjectDistance = float.Parse(how[0], CultureInfo.InvariantCulture); lawn.detailObjectDensity = float.Parse(how[1], CultureInfo.InvariantCulture);
                    if (how.Length > 2) PhoneBuild.ThinGrass(lawn.terrainData, how[2] == "thin"); // only in memory; put "whole" at the end
                    Note("patches of " + lawn.terrainData.size.x / lawn.terrainData.detailPatchCount + " m; " + string.Join(", ", lawn.terrainData.detailPrototypes.Select(p => p.prototype != null ? p.prototype.name + " " + p.prototype.GetComponentInChildren<MeshFilter>().sharedMesh.triangles.Length / 3 : "picture")));
                    break;
                case "draw": // draw what,0 or 1: ground, grass, eye, things
                    var draws = with.Split(','); bool drawn = draws[1] == "1"; var land = Terrain.activeTerrain;
                    if (draws[0] == "ground") land.drawHeightmap = drawn;
                    else if (draws[0] == "grass") land.drawTreesAndFoliage = drawn;
                    else if (draws[0] == "eye") foreach (var c in Camera.allCameras) { Note("camera " + c.name); c.cullingMask = drawn ? ~0 : 0; }
                    else foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude)) r.forceRenderingOff = !drawn;
                    break;
                case "triangles": Note(PlayTriangles.Do()); break;
                case "cost": Note(PlayCost.Do(with == "on")); break;
                case "shot": Shoot(with); return;
                case "spark": GlareProbe.Spark(with != "off"); var lens = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(Camera.main); var glow = UnityEngine.Rendering.VolumeManager.instance.stack.GetComponent<UnityEngine.Rendering.Universal.Bloom>(); Note("post " + lens.renderPostProcessing + ", hdr " + Camera.main.allowHDR + ", glow " + glow.intensity.value + " from " + glow.threshold.value + " to " + glow.clamp.value + ", painter " + UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name); break;
                case "steady": GlareProbe.Watch(float.Parse(with, CultureInfo.InvariantCulture)); break;
                case "glare": Note(GlareProbe.Do(with)); return; // glare name: dots that are no number or too bright, see GlareProbe
                case "take": arms.Take((Weapon)Enum.Parse(typeof(Weapon), with)); break;
                case "use": arms.Use(); break;
                case "press": var held = with.Split(','); Controls.Hold((Act)Enum.Parse(typeof(Act), held[0]), held.Length > 1 ? float.Parse(held[1], CultureInfo.InvariantCulture) : 0.1f); break; // a key or button, for so many seconds
                case "touch": SessionState.SetBool("ptk.touch", with == "on"); Controls.Touch = with == "on"; break; // the buttons appear after the next goto
                case "finger": var tip = with.Split(','); Glass.Fakes[int.Parse(tip[0])] = tip.Length < 3 ? Vector3.zero : new Vector3(float.Parse(tip[1], CultureInfo.InvariantCulture), float.Parse(tip[2], CultureInfo.InvariantCulture), 1); break; // finger 0-2 at x,y (0 to 1), or lifted
                case "ground": foreach (var soil in Terrain.activeTerrains) soil.drawInstanced = with != "plain"; break; // plain: every corner sent on its own, as some phones do it
                case "quality": Painter(with == "0"); NightLights.Most = with == "0" ? 9 : 64; MistField.Share = with == "0" ? 0.45f : 1; if (with == "0") Phone.Mow(1); break; // 0 as on a phone, 1 as on a computer
                case "sit": cart.SitDown(); break;
                case "screen": ScreenCapture.CaptureScreenshot("Temp/ptk_screen_" + with + ".png"); break; // with everything written on it; the Game view has to be in front
                case "earn": Renown.Earn(int.Parse(with), "Clean shot"); break;
                case "push": var push = with.Split(','); PlayerMovement.TestPush = new Vector2(float.Parse(push[0], CultureInfo.InvariantCulture), float.Parse(push[1], CultureInfo.InvariantCulture)); break;
                case "run": PlayerMovement.TestRun = with == "on"; break;
                case "jump": PlayerMovement.TestJump = with == "on"; break;
                case "me": legsFrom = Camera.main.transform.position; legsAt = Time.time; legsHigh = legsFrom.y; legsOn = true; break;
                case "done": legsOn = false; var walked = Camera.main.transform.position - legsFrom; Note("commander: " + (new Vector2(walked.x, walked.z).magnitude / (Time.time - legsAt)).ToString("0.00") + " m/s, highest eye +" + (legsHigh - legsFrom.y).ToString("0.00") + " m, king " + King.Instance.Velocity.magnitude.ToString("0.00") + " m/s"); break;
                case "board": cart.Board(with == "front"); break;
                case "deck": var on = with.Split(','); cart.PlaceOnDeck(float.Parse(on[0], CultureInfo.InvariantCulture), float.Parse(on[1], CultureInfo.InvariantCulture)); break;
                case "reins": cart.TakeReins(); break;
                case "doze": Note(Dozes()); break; // behind which resting place would the king fall asleep, in a long and in a short night?
                case "ladder": cart.TakeLadder(with == "up"); break;
                case "aim": Note(AimProbe.Do(with)); break; // aim off,6: looks so many degrees beside the nearest enemy; aim hand,60: a thumb that turns; aim tell
                case "gear": cart.Shift(int.Parse(with)); break;
                case "beast": Note(CreatureProbe.Do(with)); break;
                case "happen": Note("begins: " + Happenings.Instance.Begin(with)); break;
                case "launch": var part = with.Split(','); Note("attacks: " + Ambushes.Instance.Launch((Kind)Enum.Parse(typeof(Kind), part[0]), int.Parse(part[1]))); break;
                case "sort": var kindOf = with.Split(','); Note("attack: " + Ambushes.Instance.Launch((Ambushes.Sort)Enum.Parse(typeof(Ambushes.Sort), kindOf[0]), float.Parse(kindOf[1], CultureInfo.InvariantCulture))); fightFrom = Time.time; fightOf = with; break;
                case "heal": for (int i = Guard.Fallen.Count - 1; i >= 0; i--) Guard.Fallen[i].Life.Heal(999); foreach (var life in Life.All) life.Heal(999); break;
                case "off": case "on": Switch(with, what == "on"); frames = 0; sum = slowest = 0; nextNote = Time.time - began + 4; break;
                case "speed": rate = Time.timeScale = float.Parse(with, CultureInfo.InvariantCulture); break;
                case "atmost": atMost = Time.realtimeSinceStartup + float.Parse(with, CultureInfo.InvariantCulture); break;
                case "look": var target = with == "enemy" ? Threat.Nearest(King.Instance.Position, 60, true)?.Position ?? King.Instance.Position : King.Instance.Position; Look(target + Vector3.up); break;
                case "goto": // as after a defeat: the world is loaded anew and everybody stands at a resting place
                    typeof(Journey).GetProperty("Began").SetValue(null, int.Parse(with));
                    typeof(Journey).GetMethod("Reload", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
                    break;
                case "lit": // lit 8: what shines within so many metres of the eye, and what stands right before it
                    var sees = Camera.main.transform;
                    foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.enabled && l.type != LightType.Directional && (l.transform.position - sees.position).magnitude < float.Parse(with, CultureInfo.InvariantCulture)))
                        Note("light " + l.name + " in " + l.transform.root.name + "/" + l.transform.parent?.name + ", at " + sees.InverseTransformPoint(l.transform.position).ToString("0.0") + ", " + l.color + " x" + l.intensity.ToString("0.0") + " over " + l.range.ToString("0"));
                    foreach (var h in Physics.SphereCastAll(sees.position - sees.forward, 0.6f, sees.forward, 5)) Note("before him " + h.collider.name + " in " + h.collider.transform.parent?.name + ", " + h.distance.ToString("0.0"));
                    break;
                case "begin": Game.Begin(); break; // as the button "New journey"
                case "now": var runner = UnityEngine.Object.FindFirstObjectByType<PlayerMovement>(); // what is going on at this moment
                    Note("now: " + Campaign.Phase + ", scene " + Story.Plays + ", curtain " + Curtain.Covers + ", runs " + runner.Running + ", steps " + runner.Steps.ToString("0") + ", king " + King.Instance.PathIndex + ", " + (Realms.At(runner.transform.position, out float off)?.Kind.ToString() ?? "jungle") + " " + off.ToString("0") + " m, " + Time.timeSinceLevelLoad.ToString("0.0") + " s after loading"); break;
                case "castle": // an evening at home; with a number: after so many errands
                    Game.Leg = Leg.Out; Campaign.Settle(Phase.Castle); if (with != "") Campaign.Done = int.Parse(with); Journey.StartAt(0, 0); Curtain.Load(Game.World); break;
                case "errand": Note("errand " + with + ": " + Campaign.Pick(with) + ", road " + Campaign.Road + ", points " + RoyalPath.Instance.Count); break; // before "leg" or "ask"
                case "ask": Summons.Instance.Send(); break;
                case "answer": Note("answered: " + Summons.Instance.Answer(with)); break; // yes or no
                case "home": Note(CastleLife.Instance.Test(with)); break; // home raid,Pack   home job,Hen   home at,king,4   home say: see CastleTest
                case "hurry": CastleLife.Instance.Hurry(); break;
                case "gate": Note("gate " + with + ": " + GateLife.Instance.Test(with)); break; // see GateTest.cs
                case "phase": Note("phase " + Campaign.Phase + ", errand " + Campaign.Now.Key + ", road " + Campaign.Road + ", points " + RoyalPath.Instance.Count + ", done " + Campaign.Done + ", asking " + Campaign.Asking + ", raided " + CastleLife.Raided + ", scene " + Story.Plays + ", summons " + Summons.Instance.Tells); break;
                case "leg": // leg Home,1200: that way round, from that point on; negative: counted from the end
                    var legs = with.Split(',');
                    Campaign.Settle(Phase.Road);
                    if (legs[0] == "Home") Campaign.Homeward();
                    typeof(Game).GetProperty("Leg").SetValue(null, Enum.Parse(typeof(Leg), legs[0]));
                    typeof(Journey).GetMethod("StartAt", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { legs.Length > 1 ? int.Parse(legs[1]) + (legs[1][0] == '-' ? RoyalPath.PointsOf(Campaign.Road) : 0) : 0, legs.Length > 2 ? int.Parse(legs[2]) : 0 });
                    typeof(Journey).GetMethod("Reload", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
                    break;
                case "click": // a button of the menu, by the words on it
                    string words = with.Replace('_', ' ');
                    var button = UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude).FirstOrDefault(b => b.IsInteractable() && b.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t => t.text.StartsWith(words, StringComparison.OrdinalIgnoreCase)));
                    if (button == null) Note("no button " + words + " among " + string.Join(" | ", UnityEngine.Object.FindObjectsByType<UnityEngine.UI.Button>(FindObjectsInactive.Exclude).Select(b => b.GetComponentInChildren<UnityEngine.UI.Text>()?.text)));
                    else button.onClick.Invoke();
                    break;
                case "realm": Note(Realms.Tell() + " | " + RealmEvents.Tell() + " | " + RealmPainter.Tell()); break; // where they lie on this road, and what is drawn
                case "place": Note("place " + RealmWalk.Visit(with)); break; // before "leg": place Webs is there and where, place 7: the journey with this number; place back: saves and goes on, as after a pause; place menu
                case "wood": Note("wood " + RealmWalk.Find(with)); break; // wood Birches: where on this road it is thickest
                case "walk": Note(RealmWalk.Begin(with)); break; // walk 180,240,2,15: see RealmWalk
                case "realmevent": Note("event: " + RealmEvents.Test()); break;
                case "calm": Saga.Finale = true; break; // no last fight
                case "piece": // the commander stands before the thing a mission wants him to pick up
                    if (!(Missions.Lies is Vector3 bit)) { Note("no piece lies there"); break; }
                    var hero = GameObject.FindWithTag("Player").transform; var feet = hero.GetComponent<CharacterController>();
                    feet.enabled = false; hero.position = bit + Walker.Flat(King.Instance.Position - bit).normalized * 1.3f + Vector3.up * 1.1f; feet.enabled = true; Look(bit); break;
                case "beside": // the commander stands beside the king
                    var me = GameObject.FindWithTag("Player").transform; var legs2 = me.GetComponent<CharacterController>();
                    legs2.enabled = false; me.position = King.Instance.Position + King.Instance.transform.right * 1.8f + Vector3.up * 1.1f; legs2.enabled = true; Look(King.Instance.Position); break;
                case "lay": var lay = with.Split(','); cart.PutBeside(float.Parse(lay[0], CultureInfo.InvariantCulture), float.Parse(lay[1], CultureInfo.InvariantCulture)); break; // lay 0,-4: at that place of the carriage, facing it
                case "tofallen": // the commander steps up to the first fallen man
                    if (Guard.Fallen.Count == 0) { Note("nobody is down"); break; }
                    var him = GameObject.FindWithTag("Player").transform; var his = him.GetComponent<CharacterController>(); var lies = Guard.Fallen[0];
                    his.enabled = false; him.position = lies.Middle - lies.transform.right * 1.1f + Vector3.up * 1.1f; his.enabled = true; Look(lies.Middle); break;
                case "torment": cart.Torment(); break; // as by claws among the horses, or at the engine
                case "stick": Note("gets stuck: " + cart.Stick()); break;
                case "solid": Note(SolidProbe.Do(with)); break; // solid throw ... solid tell: does a body that falls against a tree end up in it?
                case "hit": Note(HitProbe.Do(with)); break; // hit LegR,run: see HitProbe; then shot struck
                case "birth": Note(BirthProbe.Do(with)); break; // birth begin ... birth tell: where did enemies appear? birth camps: who sits ahead?
                case "hull": Note(HullProbe.Do(with)); break; // hull begin ... hull tell: did anybody walk through the carriage or what pulls it?
                case "bye": Story.Instance.Leave(); break; // from the castle, without waiting for the men: the king takes leave for the errand that was picked
                case "aims": if (with == "clear") Aims.Clear(); else Note(Aims.Report()); break; // whom they came for and whom they struck
                case "spare": if (Ambushes.Kidnapper != null) Ambushes.Kidnapper.Threat.FromGuards = 0; break; // the men cannot stop the one who takes the king: to see how it goes on
                case "out": var robber = Ambushes.Kidnapper; if (robber != null) robber.Threat.TakeHit(float.Parse(with, CultureInfo.InvariantCulture), robber.Position + Vector3.up * 1.2f, -cart.transform.forward, Weapon.Sword, true); Note("kidnapper now: " + (Ambushes.Kidnapper == null ? "none" : "still there") + ", king rides " + King.Instance.Rides); break; // the commander strikes the kidnapper
                case "clock": Note("time runs x" + Time.timeScale.ToString("0.00", CultureInfo.InvariantCulture)); break;
                case "crouch": Note(Creature.Crouchers()); break;
                case "rob": Note("rob: " + Creature.Rob()); break; // one of the robbers goes for the king now
                case "trap": // a soldier and a guard of the castle stand in the middle of the cabin: are they put out?
                    foreach (var who in new Component[] { Guard.All.FirstOrDefault(g => !g.Rides), Sentry.All.FirstOrDefault(x => !x.Down) })
                        if (who != null) Note("trapped " + who.name + ": " + who.GetComponent<Walker>().Stand(cart.transform.TransformPoint(0.4f, 0, -0.2f), 1.5f));
                    break;
                case "ride": Note(RideProbe.Do(with)); break; // ride begin ... ride tell: how smoothly does the carriage drive?
                case "slow": SlowMotion.Turn(); Note("slow motion " + SlowMotion.On); break; // as by its button
                case "work": Note(cart.TellWork()); break; // who pushes, and how far his hands are from the wood
                case "every": what4 = float.Parse(with, CultureInfo.InvariantCulture); break;
                case "march": Note(MarchProbe.Do()); break; // from the second time on: how the men have walked since the last time
                case "jitter": if (with == "tell") Note(MarchJitter.Tell()); else if (with != "") Note(MarchJitter.Place(with)); else MarchJitter.Begin(); break; // jitter far, jitter, jitter tell
                case "fight": Note(FightProbe.Do(with)); break; // fight begin, fight tell: do they care?
                case "pass": Story.Instance.Finish(); break; // over the scene that is being shown
                case "follow": follow = with == "on"; break;
                case "answers": answers = with == "on"; break;
                case "immortal": foreach (var life in Life.All) if (life.Who != Who.Guard) { bool kings = life.Who == Who.King; life.Softens = (d, f) => { if (kings) kingHurt += d; else myHurt += d; return 0; }; } break;
                case "lose": King.Instance.GetComponent<Life>().TakeHit(9999, King.Instance.Position + Vector3.forward); break;
                case "revive": Note("revival " + with + ": " + UnityEngine.Object.FindFirstObjectByType<RevivalScreen>().Test(with)); break; // revive ad, revive restart
                case "again": Note("lost: " + Journey.Over); Journey.Instance.TryAgain(); break;
                case "army": Note(ArmyProbe.Do(with)); break; // army hurt, army tally: see ArmyProbe
                case "mood": UnityEngine.Object.FindFirstObjectByType<NightMoods>().Begin((NightMood)Enum.Parse(typeof(NightMood), with)); break;
                case "slip": Note(MotionShots.Watch(with == "on")); break; // how fast standing feet slide
                case "wound": // wound Outer,0.2: so little is left of the nearest one
                    var mark = with.Split(',');
                    var ailing = Guard.All.Where(g => g.Duty.ToString() == mark[0]).OrderBy(g => (g.Position - Commander.Instance.transform.position).sqrMagnitude).First();
                    float keeps = float.Parse(mark[1], CultureInfo.InvariantCulture) * ailing.Life.Full;
                    for (int i = 0; i < 9 && ailing.Life.Health > keeps + 1; i++) ailing.Life.TakeHit((ailing.Life.Health - keeps) / 1.6f, ailing.Position + ailing.transform.forward);
                    Note(ailing.Title + " has " + ailing.Life.Share.ToString("0.00")); break;
                case "kill": var guard = Guard.All.First(g => g.Duty.ToString() == with); guard.Life.TakeHit(9999, guard.Position + Vector3.forward); break;
                default: Note(EscortProbe.Do(what, with) ?? "unknown word " + what); return;
            }
            Note(what + " " + with);
        }

        static UnityEngine.Rendering.RenderPipelineAsset usualPainter;

        /// Paints the way a phone does. The quality level for phones is not open to a computer, so asking for that level changes nothing.
        static void Painter(bool phone)
        {
            if (phone && usualPainter == null) { usualPainter = QualitySettings.renderPipeline; QualitySettings.renderPipeline = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset"); }
            else if (!phone && usualPainter != null) { QualitySettings.renderPipeline = usualPainter; usualPainter = null; }
        }

        static readonly List<GameObject> hidden = new List<GameObject>();

        /// Takes a part of the game away, to see what it costs.
        static void Switch(string what, bool on)
        {
            if (on) { foreach (var go in hidden) go.SetActive(true); hidden.Clear(); }
            else if (what == "Guards") foreach (var g in Guard.All.ToArray()) { hidden.Add(g.gameObject); g.gameObject.SetActive(false); }
            foreach (var part in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude))
                if (part.GetType().Name == what || (what == "Screen" && part is CommandScreen)) { if (part is CommandScreen) part.gameObject.SetActive(on); else part.enabled = on; }
        }

        static Vector3 legsFrom;
        static float legsAt, legsHigh;
        static bool legsOn;
        static bool follow, answers; // answers: picks a card by itself, the first and the second in turn. Else the game stands nearly still until somebody does
        static float askedAt;
        static int picked;
        static float fightFrom;
        static string fightOf;

        /// How long a fight lasted and what it cost.
        static void Fights()
        {
            if (fightOf == null) return;
            bool over = Time.time > fightFrom + 12 && !Threat.All.Any(t => t.ScaresKing && !t.Hidden) && !Ambushes.Instance.Fighting;
            if (!over) return;
            Note("FIGHT " + fightOf + " took " + (Time.time - fightFrom).ToString("0") + " s, fallen " + Guard.Fallen.Count + ", guards at " + (Guard.All.Average(g => g.Life.Share) * 100).ToString("0") + "%, worst " + (Guard.All.Min(g => g.Life.Share) * 100).ToString("0") + "%, king hit for " + kingHurt.ToString("0") + ", commander for " + myHurt.ToString("0"));
            fightOf = null;
            kingHurt = myHurt = 0;
        }

        static float kingHurt, myHurt;

        static void Look(Vector3 at)
        {
            var player = GameObject.FindWithTag("Player").transform;
            player.rotation = Quaternion.LookRotation(Walker.Flat(at - player.position));
        }

        static string Dozes()
        {
            var doze = typeof(Journey).GetMethod("Doze", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, null, Type.EmptyTypes, null);
            bool was = Game.LongNight;
            string words = "first errand " + Campaign.Opening;
            foreach (bool all in new[] { true, false }) { Game.LongNight = all; words += (all ? ", long night: " : ", short night: ") + doze.Invoke(null, null); }
            Game.LongNight = was;
            return words;
        }

        static float what4; // seconds between two reports, 0 is the usual

        static string TouchPlan(string place) { CastlePlan.TestTouch(place); return "touched " + place + ", wishes " + CastleWays.Wished; }

        static void Report()
        {
            var king = King.Instance;
            var path = RoyalPath.Instance;
            var man = GameObject.FindWithTag("Player");
            if (king == null || path == null || man == null) { Note("scene " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + (Curtain.Covers ? ", curtain" : "") + " | " + (sum / Mathf.Max(1, frames)).ToString("0.0") + " ms, slowest " + slowest.ToString("0")); frames = 0; sum = slowest = 0; return; } // no world here
            var player = man.transform;
            if (follow && king != null && !(ProtectTheKing.Cart.Instance != null && ProtectTheKing.Cart.Instance.Seated) && (player.position - king.Position).sqrMagnitude > 100)
            {
                var body = player.GetComponent<CharacterController>();
                body.enabled = false;
                player.position = path[king.PathIndex - 3] + new Vector3(1.6f, 1.1f, 0);
                body.enabled = true;
                Look(king.Position);
            }
            string doing = string.Join(", ", Guard.All.GroupBy(g => g.Duty + ":" + g.Doing).Select(g => g.Count() + " " + g.Key));
            float far = Guard.All.Count > 0 ? Guard.All.Max(g => Vector3.Distance(g.Position, king.Position)) : 0;
            Note("king at " + king.PathIndex + "/" + path.Count + " " + king.State + " '" + king.Doing + "' moved " + Vector3.Distance(king.Position, kingWas).ToString("0.0") + " m, off the path " + Walker.Flat(king.Position - path[path.Nearest(king.Position)]).magnitude.ToString("0.0")
                + " | " + Guard.Marching + " x" + Guard.MarchPace.ToString("0.00") + " | king's life " + king.GetComponent<Life>().Share.ToString("0.00") + ", enemies " + Threat.All.Count(t => t.ScaresKing) + " | fallen " + Guard.Fallen.Count + ", farthest " + far.ToString("0") + " m | " + (sum / Mathf.Max(1, frames)).ToString("0.0") + " ms, slowest " + slowest.ToString("0") + "\n        " + doing);
            foreach (var g in Guard.All) if (g.Tells != null) Note("  WITH " + g.Tells);
            kingWas = king.Position;
            frames = 0; sum = slowest = 0;
        }

        /// me: what the commander sees. Otherwise from outside: front, side, back or above of the king; enemy.
        static void Shoot(string from)
        {
            const int h = 540;
            int w = from.EndsWith("wide") ? 1200 : 960; // as on a long phone
            var main = Camera.main;
            var target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var wide = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.DefaultHDR); // painted straight into an ordinary picture, all light above white is cut off before the glow
            Vector3 at = main.transform.position;
            var way = main.transform.rotation;
            var king = King.Instance;
            var player = GameObject.FindWithTag("Player") is GameObject body ? body.transform : main.transform /* the menu has no player */;
            var hand = new[] { "Sword", "Arsenal", "Work Hands" }.Select(n => main.transform.Find(n)).Where(t => t != null && t.gameObject.activeSelf).ToArray();
            if (from == "up" || from == "high") // straight up, or half way
            {
                main.transform.rotation = Quaternion.Euler(from == "up" ? -84 : -42, way.eulerAngles.y, 0);
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from == "raid" || from == "cabin") // behind the door of the carriage, and in its front corner looking back at the king
            {
                var hull = Cart.Instance.Hull;
                main.transform.position = hull.TransformPoint(from == "raid" ? new Vector3(1.5f, 2.6f, -6.6f) : new Vector3(0.62f, 2.72f, 1.05f));
                main.transform.LookAt(hull.TransformPoint(from == "raid" ? new Vector3(0, 1.7f, -1.5f) : new Vector3(-0.3f, 1.9f, -0.7f)));
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from.StartsWith("gate,")) { GateLife.Instance.View(from, main.transform); foreach (var t in hand) t.gameObject.SetActive(false); } // gate,x,height,z,yaw,pitch as seen from the gatehouse
            else if (from.StartsWith("wound")) // close to the nearest creature, from where the commander stands
            {
                var foe = Threat.Nearest(at, 60, true);
                if (foe != null) { Vector3 mid = foe.Position + Vector3.up * 1.05f, off = (at - mid); off.y = 0.25f; main.transform.position = mid + off.normalized * 2.1f; main.transform.LookAt(mid); }
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from.StartsWith("does,")) // does,Load or does,Load,2: whoever does this work, from his side; the number only names the picture
            {
                var wanted = (Labour)Enum.Parse(typeof(Labour), from.Split(',')[1]);
                var busy = UnityEngine.Object.FindObjectsByType<Figure>(FindObjectsInactive.Exclude).Where(f => f.Labour == wanted).OrderBy(f => (f.transform.position - at).sqrMagnitude).FirstOrDefault();
                if (busy == null) Note("nobody does " + wanted);
                else
                {
                    var his = busy.transform;
                    float far = wanted == Labour.Fish ? 5.5f : 3.1f;
                    main.transform.position = his.position + (his.right * (wanted == Labour.Support ? -0.5f : 1) + his.forward * (wanted == Labour.Support ? 1 : 0.55f)).normalized * far + Vector3.up * 1.7f;
                    Vector3 eyes = his.position + his.forward * 0.4f + Vector3.up * 0.95f, off = main.transform.position - eyes;
                    for (int i = 0; i < 16 && Physics.Raycast(eyes + off.normalized * 0.7f, off, off.magnitude - 0.5f, ~(1 << 2), QueryTriggerInteraction.Ignore); i++) main.transform.position = eyes + Quaternion.Euler(0, (i % 2 == 0 ? 1 : -1) * (i / 2 + 1) * 22, 0) * off; // nothing before the picture
                    main.transform.LookAt(eyes);
                    Note(wanted + " by " + busy.name + ", " + (Cart.Instance == null ? "" : "seen from the carriage at " + Cart.Instance.transform.InverseTransformPoint(his.position).ToString("0.0")));
                }
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from == "hurt" || from == "duel") // the nearest man who needs help, or who fights
            {
                var him = Guard.Fallen.Concat(Guard.All).Where(g => from == "duel" ? g.Doing == "Fighting" : g.Life.Share < 0.3f || g.Doing == "Drinking" || g.Doing == "Thrown down" || g.Doing == "Fallen").OrderBy(g => (g.Position - at).sqrMagnitude).FirstOrDefault();
                if (him != null)
                {
                    main.transform.position = him.Middle + him.transform.right * (from == "duel" ? 3.6f : 2.2f) + him.transform.forward * 1.3f + Vector3.up * 1.7f;
                    main.transform.LookAt(him.Middle + Vector3.up * 0.8f + (from == "duel" ? him.transform.forward * 0.8f : Vector3.zero));
                }
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from == "horse")
            {
                var horse = UnityEngine.Object.FindObjectsByType<Horse>(FindObjectsInactive.Exclude).OrderBy(h => (h.transform.position - at).sqrMagnitude).First().transform;
                main.transform.position = horse.position + horse.right * 4.6f + Vector3.up * 1.5f;
                main.transform.LookAt(horse.position + Vector3.up * 1.2f);
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from == "fallen" && Guard.Fallen.Count > 0)
            {
                var lying = Guard.Fallen[0];
                main.transform.position = lying.Middle + lying.transform.forward * 2.4f + lying.transform.right * 1.2f + Vector3.up * 1.6f;
                main.transform.LookAt(lying.Middle + Vector3.up * 0.4f);
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from.StartsWith("cart,")) // from which side of the carriage: cart,180 is from behind
            {
                var hull = ProtectTheKing.Cart.Instance.transform;
                float side = float.Parse(from.Substring(5), CultureInfo.InvariantCulture);
                Vector3 middle = hull.TransformPoint(new Vector3(Mathf.Sin(side * Mathf.Deg2Rad) * 1.1f, 1, -2.4f));
                main.transform.position = middle + hull.rotation * Quaternion.Euler(0, side, 0) * Vector3.forward * 3.1f + Vector3.up * 0.7f;
                main.transform.LookAt(middle);
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from.StartsWith("engine,")) // the same for what pulls it: engine,90,6 is from the right, 6 m away
            {
                var parts = from.Split(',');
                var cart = ProtectTheKing.Cart.Instance;
                Vector3 middle = cart.HorsePlace(0) * 0.5f + cart.HorsePlace(1) * 0.5f - cart.transform.forward * 1.2f + Vector3.up * 1.4f;
                main.transform.position = middle + cart.transform.rotation * Quaternion.Euler(0, float.Parse(parts[1], CultureInfo.InvariantCulture), 0) * Vector3.forward * float.Parse(parts[2], CultureInfo.InvariantCulture) + Vector3.up * 0.8f;
                main.transform.LookAt(middle);
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from.StartsWith("man,")) // the first man of a kind: man,Monk or man,Monk,side
            {
                var parts = from.Split(',');
                var one = Guard.All.FirstOrDefault(g => g.Duty.ToString() == parts[1]);
                if (one != null)
                {
                    main.transform.position = one.Position + Quaternion.Euler(0, parts.Length > 2 ? 90 : 35, 0) * one.transform.forward * 4 + Vector3.up * 1.7f;
                    main.transform.LookAt(one.Position + Vector3.up * 1.1f);
                }
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (from == "fire" && Wonders.FireNear(king.Position, 60, out var burns))
            {
                main.transform.position = burns + Quaternion.Euler(0, 65, 0) * (king.Position - burns).normalized * 5 + Vector3.up * 2.4f;
                main.transform.LookAt(burns + Vector3.up * 0.5f);
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            else if (!from.StartsWith("me"))
            {
                Vector3 ahead = king.Heading, right = new Vector3(ahead.z, 0, -ahead.x), middle = king.Position + ahead * 1.2f + Vector3.up * 1.2f;
                var enemy = from == "enemy" ? Threat.Nearest(king.Position, 50, true) : null;
                if (enemy != null) middle = enemy.Position + Vector3.up;
                if (from == "struck") middle = HitProbe.Place + Vector3.up * 0.2f;
                Vector3 off = from == "struck" ? HitProbe.Side * 3 + Vector3.up * 0.7f : from == "front" ? ahead * 8 + right * 3 + Vector3.up * 1.2f : from == "side" ? right * 8 + Vector3.up * 1.2f : from == "above" ? -ahead * 7 + Vector3.up * 8 : from == "enemy" ? (king.Position - middle).normalized * 5 + Vector3.up * 1.2f : -ahead * 8 - right * 2 + Vector3.up * 1.6f;
                main.transform.position = middle + off;
                main.transform.LookAt(middle);
                foreach (var t in hand) t.gameObject.SetActive(false);
            }
            var before = main.targetTexture;
            main.targetTexture = wide;
            var mist = UnityEngine.Object.FindFirstObjectByType<MistField>();
            if (mist != null) mist.DrawFor(main, Time.time); // what was drawn for the frame before is gone
            if (Adventures.Instance != null) Adventures.Instance.Draw();
            Wonders.DrawAgain(); RealmPainter.DrawAgain();
            main.Render();
            main.targetTexture = before;
            Graphics.Blit(wide, target);
            RenderTexture.ReleaseTemporary(wide);
            main.transform.SetPositionAndRotation(at, way);
            foreach (var t in hand) t.gameObject.SetActive(true);
            RenderTexture.active = target;
            var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            string file = "Temp/ptk_play_" + shots++.ToString("00") + "_" + from + ".jpg";
            File.WriteAllBytes(file, picture.EncodeToJPG(88));
            UnityEngine.Object.DestroyImmediate(picture);
            Note("picture " + file + ", fog x" + (RenderSettings.fogDensity / 0.0085f).ToString("0.00"));
        }

        static void Finish()
        {
            Application.logMessageReceived -= OnLog;
            SessionState.SetBool(Running, false);
            SessionState.SetBool(FromStart, false);
            waited = 0;
            Painter(false);
            rate = 1; atMost = 0;
            if (locked) { locked = false; EditorApplication.UnlockReloadAssemblies(); }
            steps = null;
            follow = answers = false;
            EscortProbe.Reset();
            log.AppendLine("errors: " + errors.Values.Sum() + " of " + errors.Count + " kinds");
            foreach (var pair in errors.OrderByDescending(p => p.Value).Take(12)) log.AppendLine("x" + pair.Value + " " + pair.Key);
            Time.timeScale = 1;
            File.WriteAllText(Log, log.ToString());
            EditorApplication.isPlaying = false;
        }
    }
}
