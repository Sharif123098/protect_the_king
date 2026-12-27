using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The main menu: the escort waits in the night, the camera drifts around the carriage, and the player sets out, goes on, or draws up his men.
    [DefaultExecutionOrder(40)] // after the designer has said what he wants to see, before figures and horses move
    public sealed class MenuScreen : MonoBehaviour
    {
        const float Glide = 1.7f, Aside = 2.5f, Fog = 0.044f, HighFog = 0.0035f, Sunk = 26; // seconds, metres, how thick the fog is around the carriage and in the designer, and how deep the wood sinks there

        /// Where the camera is: turned around a point, so high and so far away.
        struct View
        {
            public float Turn, Lift, Far, Aside, Down, Wide;
            public Vector3 At;
            public static View Between(in View a, in View b, float k) => new View
            {
                Turn = Mathf.Lerp(a.Turn, b.Turn, k), Lift = Mathf.Lerp(a.Lift, b.Lift, k), Far = Mathf.Lerp(a.Far, b.Far, k), Aside = Mathf.Lerp(a.Aside, b.Aside, k), Down = Mathf.Lerp(a.Down, b.Down, k), Wide = Mathf.Lerp(a.Wide, b.Wide, k), At = Vector3.Lerp(a.At, b.At, k)
            };
        }

        [SerializeField] Camera eye;
        [SerializeField] MenuMan[] men;
        [SerializeField] Figure coachman;
        [SerializeField] Light moon;
        [SerializeField] MenuMist mist;
        [SerializeField] Material lines;
        [SerializeField] Sprite[] faces;
        [SerializeField] Transform wood;

        ArmyDesigner designer;
        EventSystem events;
        Canvas screen;
        CanvasGroup fade;
        Sprite shade;
        MenuButton goOn, begin, design, night, sound;
        Text nightWords, speed;
        float glide, lift, lit = -1, litFar = -1, seed;
        bool sure;
        int rateBefore;
        Color sky, side, low;
        float moonlight;
        Quaternion moonStands;

        /// For the builder of the scene. men: the whole pool, kind after kind. faces: a picture of each kind. wood: all that stands around the men and would hide them in the designer.
        public void Assign(Camera eye, MenuMan[] men, Figure coachman, Light moon, MenuMist mist, Material lines, Sprite[] faces, Transform wood) { this.wood = wood; this.faces = faces; this.eye = eye; this.men = men; this.coachman = coachman; this.moon = moon; this.mist = mist; this.lines = lines; }

        void Start()
        {
            Time.timeScale = 1;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            rateBefore = Application.targetFrameRate;
            if (!Application.isMobilePlatform) Application.targetFrameRate = 60; // a menu need not heat the computer
            coachman.Sit(CartBody.CoachSeat, false);
            seed = Random.value * 40;
            sky = RenderSettings.ambientSkyColor; side = RenderSettings.ambientEquatorColor; low = RenderSettings.ambientGroundColor;
            moonlight = moon.intensity;
            moonStands = moon.transform.rotation;
            RenderSettings.fogColor = eye.backgroundColor;
            SoundPlayer.Create(eye.transform); // wind and crickets, and the sounds of the world are ready earlier
            events = MenuKit.Events(transform);
            events.pixelDragThreshold = Mathf.Max(10, Screen.height / 60); // a finger is not still
            designer = gameObject.AddComponent<ArmyDesigner>();
            designer.Setup(eye, men, lines, faces, () => { events.sendNavigationEvents = true; Write(); if (!Controls.Touch) design.Select(); });
            Build();
            Write();
            Look(0);
            if (!Controls.Touch) events.firstSelectedGameObject = (goOn != null ? goOn : begin).gameObject;
        }

        void OnDestroy()
        {
            MenuKit.Drop(shade);
            if (!Application.isMobilePlatform) Application.targetFrameRate = rateBefore;
        }

        void Update()
        {
            bool free = !Curtain.Covers;
            if (events.enabled != free) events.enabled = free;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            glide = Mathf.MoveTowards(glide, designer.Open ? 1 : 0, dt / Glide);
            Look(dt);
            float seen = Mathf.Clamp01(1 - glide * 3.5f);
            if (fade.alpha != seen)
            {
                fade.alpha = seen;
                screen.enabled = seen > 0;
                fade.interactable = fade.blocksRaycasts = seen > 0.9f && !designer.Open;
            }
            designer.Show(Mathf.InverseLerp(0.72f, 1, glide));
        }

        // ---- The camera

        /// For pictures of another shape.
        internal void Again() { lit = -1; Look(0); }
        internal ArmyDesigner Designer => designer;

        void Look(float dt)
        {
            float now = Time.unscaledTime * 0.06f + seed, k = glide * glide * glide * (glide * (glide * 6 - 15) + 10);
            var near = new View { Turn = 44 + 25 * Mathf.Sin(now), Lift = 8.5f + 3 * Mathf.Sin(now * 1.7f + 1), Far = 10.6f + 1.3f * Mathf.Sin(now * 1.3f + 2), Aside = Aside, Wide = 44, At = new Vector3(0, 1.25f, 1.8f) };
            var view = near;
            if (k > 0)
            {
                Vector2 aside = designer.Aside;
                view = View.Between(near, new View { Turn = near.Turn + Mathf.DeltaAngle(near.Turn, designer.Turned + 180), Lift = designer.Tilted, Far = designer.Away, Aside = aside.x, Down = aside.y, Wide = ArmyDesigner.Angle, At = designer.Focus }, k);
            }
            var turned = Quaternion.Euler(view.Lift, view.Turn + 180, 0);
            Vector3 at = view.At - turned * new Vector3(view.Aside, view.Down, view.Far);
            // Whoever stands before the camera is looked over, not through.
            float wants = 0;
            if (k < 0.5f)
                for (int i = 0; i < men.Length; i++)
                {
                    if (!men[i].gameObject.activeSelf) continue;
                    Vector2 off = men[i].At - new Vector2(at.x, at.z);
                    float close = 1 - off.magnitude / 2.6f;
                    if (close > 0) wants = Mathf.Max(wants, close * (3 - 2 * close) * 1.3f);
                }
            lift = Mathf.Lerp(lift, wants, dt > 0 ? 1 - Mathf.Exp(-1.6f * dt) : 1);
            at.y += lift;
            eye.transform.SetPositionAndRotation(at, turned);
            if (at.y < 0.6f) eye.transform.position = new Vector3(at.x, 0.6f, at.z);
            // In the designer the moon looks over the player's shoulder, so that everybody shows his colours.
            if (k > 0) moon.transform.rotation = Quaternion.Slerp(moonStands, Quaternion.Euler(42, view.Turn + 180 + 28, 0), k);
            if (lit == k && Mathf.Abs(litFar - view.Far) < 0.5f) return;
            lit = k;
            litFar = view.Far;
            eye.fieldOfView = view.Wide;
            eye.farClipPlane = Mathf.Lerp(70, view.Far + 190, k);
            eye.nearClipPlane = Mathf.Lerp(0.2f, 1, k);
            // From above the night is a little lighter, so that one sees whom one moves.
            RenderSettings.fogDensity = Mathf.Lerp(Fog, Mathf.Min(HighFog, 0.32f / view.Far), Mathf.Sqrt(k));
            float bright = 1 + 2.4f * k;
            RenderSettings.ambientSkyColor = sky * bright; RenderSettings.ambientEquatorColor = side * bright; RenderSettings.ambientGroundColor = low * bright;
            moon.intensity = moonlight * (1 + 3.4f * k);
            mist.Strength = 1 - Mathf.Clamp01(k * 1.6f);
            if (wood == null) return;
            wood.localPosition = Vector3.down * (Sunk * Mathf.SmoothStep(0, 1, k * 1.5f));
            bool stands = k < 0.66f;
            if (wood.gameObject.activeSelf != stands) wood.gameObject.SetActive(stands);
        }

        // ---- The entries

        void Build()
        {
            screen = MenuKit.Layer("Main Menu", 10, transform, out var root);
            fade = screen.gameObject.AddComponent<CanvasGroup>();
            shade = MenuKit.Paint(64, 1, (x, y) => { float k = Mathf.Clamp01((1 - x) / 2); return k * k * (3 - 2 * k); });
            var dark = MenuKit.Sheet("Shade", screen.transform, new Color(0.01f, 0.013f, 0.02f, 0.92f), shade);
            dark.rectTransform.anchorMax = new Vector2(0.62f, 1);
            dark.transform.SetAsFirstSibling();

            var corner = new Vector2(0, 1);
            const float edge = 70, wide = 500, high = 50;
            MenuKit.Label("Title", root, corner, new Vector2(edge, -58), new Vector2(700, 80), 62, TextAnchor.MiddleLeft, MenuKit.Bone, "Protect the King", true).gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            MenuKit.Label("Under the Title", root, corner, new Vector2(edge + 3, -132), new Vector2(700, 30), 18, TextAnchor.MiddleLeft, MenuKit.Dim, "One road, one night, one carriage to bring home");
            MenuKit.Box("Line", root, corner, new Vector2(edge + 3, -172), new Vector2(230, 2), new Color(MenuKit.Gold.r, MenuKit.Gold.g, MenuKit.Gold.b, 0.6f));

            float at = -200;
            MenuButton Next(string words, System.Action act)
            {
                var button = MenuKit.Button(words, root, corner, new Vector2(edge, at), new Vector2(wide, high), 23, act);
                at -= high + 8;
                return button;
            }
            Text Beside(MenuButton button, string words) => MenuKit.Label("Beside", button.transform, new Vector2(1, 0.5f), new Vector2(-18, 0), new Vector2(320, high), 14, TextAnchor.MiddleRight, MenuKit.Dim, words);

            if (Game.CanContinue) Beside(goOn = Next("Continue", () => Leave(Game.Continue)), Game.ContinueWords);
            begin = Next("New journey", Begin);
            design = Next("Design the escort", Design);
            nightWords = Beside(night = Next("Night", () => { Game.LongNight = !Game.LongNight; Write(); }), "");

            var row = MenuKit.Box("Turning Speed", root, corner, new Vector2(edge, at), new Vector2(wide, high), new Color(0.02f, 0.03f, 0.045f, 0.6f));
            MenuKit.Label("Words", row.transform, Vector2.one * 0.5f, Vector2.zero, new Vector2(wide - 40, high), 23, TextAnchor.MiddleLeft, MenuKit.Bone, "Turning speed", true);
            var end = new Vector2(1, 0.5f);
            MenuKit.Button("-", row.transform, end, new Vector2(-126, 0), new Vector2(46, 40), 24, () => { Phone.Feel(-0.1f); Write(); }, TextAnchor.MiddleCenter);
            speed = MenuKit.Label("Speed", row.transform, end, new Vector2(-64, 0), new Vector2(56, high), 20, TextAnchor.MiddleCenter, MenuKit.Bone);
            MenuKit.Button("+", row.transform, end, new Vector2(-12, 0), new Vector2(46, 40), 24, () => { Phone.Feel(0.1f); Write(); }, TextAnchor.MiddleCenter);
            at -= high + 8;

            sound = Next("Sound", () => { Phone.TurnSound(); Write(); });
            if (!Application.isMobilePlatform) Next("Quit", Quit);
            if (Game.BestScore > 0) MenuKit.Label("Best", root, corner, new Vector2(edge + 3, at - 6), new Vector2(wide, 28), 17, TextAnchor.MiddleLeft, MenuKit.Gold, "Best score  " + Game.BestScore, true);
        }

        void Write()
        {
            sure = false;
            begin.Text = "New journey";
            night.Text = Game.LongNight ? "Night: long" : "Night: short";
            nightWords.text = Game.LongNight ? "every stretch of the road, two and a half hours" : "leaves some stretches out, a good hour";
            speed.text = MenuKit.Number(Phone.Feeling);
            sound.Text = Phone.Sound ? "Sound: on" : "Sound: off";
        }

        void Leave(System.Action how)
        {
            PlayerPrefs.Save();
            how();
        }

        /// The old journey is lost when a new one begins, so ask once.
        void Begin()
        {
            if (Game.CanContinue && !sure) { sure = true; begin.Text = "Really? The old journey ends"; return; }
            Leave(Game.Begin);
        }

        void Design()
        {
            events.sendNavigationEvents = false; // there the arrows move the men
            events.SetSelectedGameObject(null);
            designer.Begin();
        }

        internal static void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
