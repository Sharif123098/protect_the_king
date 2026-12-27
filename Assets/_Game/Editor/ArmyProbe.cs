using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ProtectTheKing.EditorTools
{
    /// Pictures of the six kinds of men that are unlocked, and an army of all kinds to try out. What the player has unlocked is put aside first and brought back afterwards.
    static class ArmyProbe
    {
        const float Dt = 1 / 60f;
        static readonly string[] keys = { "ptk.slots", "ptk.kinds" };
        const string Army = "ptk.army", Aside = "ptk.aside.";

        /// A row for each kind: from the front, from the side, from behind, walking, and in the middle of what it does.
        [BridgeCommand("kindshots")]
        public static string Kinds() => FigureShots.Render("Temp/ptk_kinds.png", 36, 34, (i, put, eye, palette) =>
        {
            var duty = Duty.Crossbow + i / 6;
            int k = i % 6;
            var go = put(duty.ToString());
            var figure = go.AddComponent<Figure>();
            figure.Setup(Role.Guard, duty, 20 + i / 6 * 3 + k / 3);
            figure.Build(palette);
            go.transform.rotation = Quaternion.Euler(0, k == 0 ? 165 : k == 1 ? 95 : k == 2 ? 20 : k == 3 ? 130 : 145, 0);
            var dog = duty == Duty.Hound ? Hound.Make(go.transform, k / 3 + 1, palette[0]) : null;
            if (dog != null) dog.transform.localPosition = new Vector3(-0.75f, 0, 0.45f);
            if (k == 5) figure.SetStance(Stance.Wary);
            for (float t = 0; t < 1.6f; t += Dt)
            {
                if (k == 3) go.transform.position += go.transform.forward * (1.5f * Dt);
                if (k == 4 && duty == Duty.Drummer && Mathf.Abs(t - 1.4f) < Dt / 2) figure.Beat();
                if (dog != null) dog.Rehearse(Dt, k == 3 ? 1 : k == 5 ? 5 : k == 2 ? 2 : k == 1 ? 0 : 3);
                figure.Rehearse(Dt);
            }
            if (k > 3)
            {
                var (gesture, until) = Deed(duty, k == 5);
                if (until > 0) figure.Play(gesture);
                for (float t = 0; t < until; t += Dt) { if (dog != null) dog.Rehearse(Dt, k == 5 ? 5 : 3); figure.Rehearse(Dt); }
            }
            FigureShots.Aim(eye, go.transform.position + Vector3.up * 1.08f, 4.3f, 0.35f);
            return null;
        });

        static (Gesture, float) Deed(Duty duty, bool second)
        {
            switch (duty)
            {
                case Duty.Crossbow: return second ? (Gesture.Reload, 1.1f) : (Gesture.Shoot, 0.8f);
                case Duty.Halberd: return second ? (Gesture.Attack, 0.38f) : (Gesture.Attack, 0.2f);
                case Duty.Hound: return second ? (Gesture.Attack, 0.35f) : (Gesture.Point, 0.7f);
                case Duty.Monk: return second ? (Gesture.Attack, 0.35f) : (Gesture.Bless, 0.9f);
                case Duty.Drummer: return second ? (Gesture.Attack, 0.35f) : (Gesture.Point, 0);
                default: return second ? (Gesture.Throw, 0.62f) : (Gesture.Throw, 0.4f);
            }
        }

        /// A picture with everything written on it, also in a Unity without a window: what lies over the screen is hung before the camera for a moment.
        static string Written(string name, int w, int h)
        {
            var eye = Camera.main;
            bool shaped = eye.targetTexture != null; // see "shape"
            var target = shaped ? eye.targetTexture : new RenderTexture(w, h, 24);
            if (shaped) { w = target.width; h = target.height; }
            var hung = new System.Collections.Generic.List<Canvas>();
            var before = eye.targetTexture;
            int mask = eye.cullingMask;
            eye.targetTexture = target;
            eye.cullingMask |= 1 << 5 | 1;
            foreach (var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
            {
                if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = eye;
                canvas.planeDistance = eye.nearClipPlane + 0.02f;
                hung.Add(canvas);
                if (canvas.TryGetComponent<UnityEngine.UI.CanvasScaler>(out var scaler)) { scaler.enabled = false; scaler.enabled = true; }
            }
            var menu = Object.FindFirstObjectByType<MenuScreen>();
            if (menu != null) { menu.Again(); if (menu.Designer.Open) menu.Designer.Hang(); }
            Canvas.ForceUpdateCanvases();
            foreach (var text in Object.FindObjectsByType<UnityEngine.UI.Text>(FindObjectsInactive.Exclude)) { text.cachedTextGenerator.Invalidate(); text.SetAllDirty(); } // sharp for this size
            Canvas.ForceUpdateCanvases();
            eye.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(w, h, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes("Temp/ptk_play_ui_" + name + ".jpg", picture.EncodeToJPG(92));
            foreach (var canvas in hung) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
            eye.targetTexture = before;
            eye.cullingMask = mask;
            if (menu != null) menu.Again();
            Object.Destroy(picture);
            if (!shaped) Object.Destroy(target);
            return hung.Count + " layers";
        }

        internal static string Do(string what)
        {
            var word = what.Split(',');
            float F(int i) => float.Parse(word[i], System.Globalization.CultureInfo.InvariantCulture);
            if (word[0] == "ui") return Written(word[1], word.Length > 2 ? int.Parse(word[2]) : 2400, word.Length > 3 ? int.Parse(word[3]) : 1080); // the shape of a phone
            if (word[0] == "shape") { Camera.main.targetTexture = new RenderTexture(int.Parse(word[1]), int.Parse(word[2]), 24); return "seen as on a screen of that shape"; }
            if (what == "offline" || what == "empty" || what == "failed" || what == "slow" || what == "online") { Films.Fake = what == "online" ? "" : what; return what + ", the film is " + Films.State; }
            if (what == "films") return Films.State + ", " + Films.Trouble + ", asking " + Films.Asking;
            if (what == "closefilm" || what == "breakfilm") return TestFilm.Finish(what == "closefilm") ? (what == "closefilm" ? "film watched and closed: reward" : "film closed too early: no reward") : "no film is running, the state is " + Films.State; // closefilm: with the reward
            if (what == "men") return Guard.All.Count + " men: " + string.Join(", ", Guard.All.GroupBy(g => g.Duty).Select(g => g.Key + " " + g.Count()));
            if (word[0] == "press" || word[0] == "let") // press,Design: as long as a finger or the mouse holds it
            {
                foreach (var button in Object.FindObjectsByType<MenuButton>(FindObjectsInactive.Exclude))
                {
                    if (!button.Words.text.StartsWith(word[1])) continue;
                    var tip = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
                    if (word[0] == "press") button.OnPointerDown(tip); else button.OnPointerUp(tip);
                    return word[0] + " " + button.Words.text;
                }
                return "no such button";
            }
            if (word[0] == "fresh") // the menu of somebody who has never played; his save is back at once
            {
                string kept = PlayerPrefs.GetString("ptk.save", "");
                PlayerPrefs.DeleteKey("ptk.save");
                try { Object.FindFirstObjectByType<MenuScreen>().Rebuild(); } finally { if (kept != "") PlayerPrefs.SetString("ptk.save", kept); }
                return "built as on the first day";
            }
            if (word[0] == "pause") // pause,name or pause,name,1920,1080: a picture of the pause, and on it goes
            {
                Component menu = Controls.Touch ? Object.FindFirstObjectByType<Glass>() : Object.FindFirstObjectByType<PauseMenu>();
                string show = Controls.Touch ? "OpenMenu" : "Show";
                menu.SendMessage(show, true);
                string seen = Written(word[1], word.Length > 2 ? int.Parse(word[2]) : 2400, word.Length > 3 ? int.Parse(word[3]) : 1080);
                menu.SendMessage(show, false);
                return seen;
            }
            if (word[0] == "ask") { Films.Ask("Bring the king back to life", earned => Debug.Log("PTK asked for a film: " + earned)); return "asked"; } // as the end of a journey does
            var designer = Object.FindFirstObjectByType<ArmyDesigner>();
            if (designer != null && word[0] == "hand") // hand man,Outer   hand at,0.5,0.5   hand two,0.4,0.5,0.6,0.5   hand by,0.1,0   hand up   hand off
            {
                var tips = ArmyDesigner.Tips ??= new System.Collections.Generic.List<Vector2>();
                var size = new Vector2(Camera.main.pixelWidth, Camera.main.pixelHeight);
                if (word[1] == "off") { ArmyDesigner.Tips = null; return "hands off"; }
                if (word[1] == "by") { for (int i = 0; i < tips.Count; i++) tips[i] += new Vector2(F(2), F(3)) * size; return designer.Told; }
                tips.Clear();
                if (word[1] == "man") tips.Add(designer.Badge((Duty)System.Enum.Parse(typeof(Duty), word[2])));
                if (word[1] == "at" || word[1] == "two") tips.Add(new Vector2(F(2), F(3)) * size);
                if (word[1] == "two") tips.Add(new Vector2(F(4), F(5)) * size);
                return designer.Told;
            }
            if (designer != null && word[0] == "roll") { designer.Roll(F(1)); return "rolled"; }
            if (what == "hurt") // half of them, and the commander
            {
                int n = 0;
                foreach (var life in Life.All) if (life.Who == Who.Commander || life.Who == Who.Guard && n++ % 3 == 0) { var soft = life.Softens; life.Softens = null; life.TakeHit(life.Full * 0.55f, life.Position + Vector3.forward); life.Softens = soft; }
                return "hurt";
            }
            if (what == "fire") // on the road ahead
            {
                var king = King.Instance;
                Wonders.Throw(king.Position + Vector3.up * 2, king.Position + king.Heading * 11, 16);
                return "fire";
            }
            string lives = "";
            foreach (var dog in Object.FindObjectsByType<Hound>(FindObjectsInactive.Exclude)) lives += " [" + dog + "]";
            foreach (var life in Life.All) if (life.Who == Who.Commander || life.Share < 0.7f) lives += " " + life.name + " " + life.Share.ToString("0.00");
            return Guard.Deeds + "; " + Wonders.Told + "; hurt:" + lives;
        }

        /// Old, broken and strange plans have to become good ones, with little and with everything unlocked.
        [BridgeCommand("armyplans")]
        public static string Plans()
        {
            PutAside();
            var told = new System.Text.StringBuilder();
            string old19 = "0,-2.0,1.1;0,2.0,0.6;0,0.2,-4.6;4,0.4,8.2;2,-1.3,10.2;2,1.4,-5.0;1,-8.5,7.0;1,9.0,4.0;1,-7.5,-6.0;1,8.0,-8.0;3,-2.0,26.0;3,2.6,21.0;5,-1.6,-7.0;5,2.4,-8.0;6,2.3,4.0;6,-2.3,4.6;7,-2.4,-2.2;7,2.5,-2.6;8,-1.8,16.0;",
                noTorch = "0,-2,1;0,2,1;0,2,3;0,-2,3;5,1,-7;5,3,-7;5,-3,-7;6,3,9;6,-3,9;7,5,5;7,-5,5;", few = "9,3,3;10,1,9;";
            string far = "";
            for (int i = 0; i < 25; i++) far += "1," + (i * 9 - 100) + "," + (i * 31 - 300) + ";";
            foreach (bool all in new[] { false, true })
            {
                PlayerPrefs.SetInt(keys[0], all ? 10 : 0);
                PlayerPrefs.SetInt(keys[1], all ? ~0 : 0);
                Unlocks.Again();
                foreach (var (name, words) in new[] { ("nineteen", old19), ("no torch", noTorch), ("few", few), ("far", far), ("nothing", ""), ("rubbish", "a,b;c") })
                {
                    var plan = ArmyPlan.Read(words);
                    told.Append(all ? "all " : "first ").Append(name).Append(": ").Append(plan == null ? "none, so the usual one" : plan.Length + " men, " + (ArmyPlan.Fault(plan) ?? "good") + ", torches " + ArmyPlan.Count(plan, Duty.Torch) + ", outer " + ArmyPlan.Count(plan, Duty.Outer)).Append('\n');
                }
                foreach (int men in new[] { 10, 15, 18, 25 }) { var plan = ArmyPlan.Usual(men); told.Append("usual ").Append(men).Append(": ").Append(plan.Length).Append(", ").Append(ArmyPlan.Fault(plan) ?? "good").Append('\n'); }
                told.Append("could ").Append(ArmyPlan.Could).Append(", one more place helps: ").Append(Unlocks.SlotHelps).Append('\n');
            }
            Back();
            return told.ToString();
        }

        /// Twenty-five men with all six new kinds.
        [BridgeCommand("armyall")]
        public static string All()
        {
            PutAside();
            PlayerPrefs.SetInt(keys[0], Unlocks.MostSlots - Unlocks.FreeSlots);
            PlayerPrefs.SetInt(keys[1], ~0);
            Unlocks.Again();
            var plan = ArmyPlan.Usual(Unlocks.MostSlots);
            var wish = new[] { Duty.Halberd, Duty.Halberd, Duty.Halberd, Duty.Crossbow, Duty.Crossbow, Duty.Monk, Duty.Monk, Duty.Drummer, Duty.Alchemist, Duty.Alchemist, Duty.Hound, Duty.Hound };
            var count = new int[ArmyPlan.Kinds];
            foreach (var one in plan) count[(int)one.duty]++;
            int next = 0;
            for (int i = plan.Length - 1; i >= 0 && next < wish.Length; i--)
            {
                var duty = plan[i].duty;
                if ((int)duty >= ArmyPlan.FirstMore || count[(int)duty] <= Mathf.Max(1, ArmyPlan.Least[(int)duty]) || duty == Duty.Rider) continue;
                count[(int)duty]--;
                plan[i].duty = wish[next++];
            }
            string words = ArmyPlan.Write(plan);
            PlayerPrefs.SetString(Army, words);
            PlayerPrefs.Save();
            return next + " men exchanged, fault: " + (ArmyPlan.Fault(plan) ?? "none") + ", " + words;
        }

        /// As on the first day.
        [BridgeCommand("armynew")]
        public static string New()
        {
            PutAside();
            foreach (var key in keys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.DeleteKey(Army);
            PlayerPrefs.Save();
            return "nothing unlocked, the usual army";
        }

        static void PutAside()
        {
            if (EditorPrefs.GetBool(Aside + "is", false)) return;
            EditorPrefs.SetBool(Aside + "is", true);
            foreach (var key in keys) EditorPrefs.SetInt(Aside + key, PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : -1);
            EditorPrefs.SetString(Aside + Army, PlayerPrefs.GetString(Army, ""));
        }

        /// What was there before the tests.
        [BridgeCommand("armyback")]
        public static string Back()
        {
            if (!EditorPrefs.GetBool(Aside + "is", false)) return "nothing was put aside";
            foreach (var key in keys) { int was = EditorPrefs.GetInt(Aside + key, -1); if (was < 0) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetInt(key, was); EditorPrefs.DeleteKey(Aside + key); }
            string army = EditorPrefs.GetString(Aside + Army, "");
            if (army == "") PlayerPrefs.DeleteKey(Army); else PlayerPrefs.SetString(Army, army);
            EditorPrefs.DeleteKey(Aside + Army);
            EditorPrefs.DeleteKey(Aside + "is");
            PlayerPrefs.Save();
            Unlocks.Again();
            return "as before: " + (army == "" ? "the usual army" : army);
        }
    }
}
