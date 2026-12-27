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
        static string Written(string name)
        {
            const int w = 1280, h = 720;
            var eye = Camera.main;
            var target = new RenderTexture(w, h, 24);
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
            Object.Destroy(picture);
            Object.Destroy(target);
            return hung.Count + " layers";
        }

        internal static string Do(string what)
        {
            if (what.StartsWith("ui,")) return Written(what.Substring(3));
            if (what == "offline" || what == "online") { Films.Missing = what == "offline"; return what; }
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
                if ((int)duty >= ArmyPlan.FreeKinds || count[(int)duty] <= Mathf.Max(1, ArmyPlan.Least[(int)duty]) || duty == Duty.Rider) continue;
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
