using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Why the king travels. In the castle he takes leave of the queen, where he is needed he does what only he can do, and at home she waits at the throne. What is said stands in Errands.
    /// The scenes are played by the real figures, before a camera of their own. Any of them can be passed over.
    [DefaultExecutionOrder(400)] // after everybody has moved: the camera has the last word
    public sealed partial class Story : MonoBehaviour
    {
        public static Story Instance { get; private set; }
        /// One of the scenes is being shown: nobody attacks, and the commander only watches.
        public static bool Plays { get; private set; }
        /// The king has not got into his carriage yet.
        public static bool KingWaits => !Campaign.Travels;
        /// The king has done what he came for, and may go home.
        public static bool Healed { get; private set; }

        const float Bars = 74, Near = 3.6f; // height of the black bars, metres to the king

        static readonly Color Bone = new Color(0.93f, 0.91f, 0.85f), Gold = new Color(0.94f, 0.75f, 0.4f);

        King king;
        Cart cart;
        Townsman queen;
        Transform player, eye;
        Camera lens;
        PlayerMovement movement;
        bool told, stays;
        Coroutine scene;
        System.Action ending;
        Light glow;

        // The camera of the scenes
        Vector3 from, to, look, lookTo;
        float wide, wideTo, began, lasts = 1, usual = 65;
        bool hands = true;
        readonly System.Collections.Generic.List<GameObject> away = new System.Collections.Generic.List<GameObject>(2);
        Vector3 eyeAt;
        Quaternion eyeTurn;

        Canvas canvas;
        RectTransform upper, lower;
        Text words, title;
        RectTransform skip;
        CanvasGroup titleFade;
        float shut, titleUntil;

        void Awake()
        {
            Instance = this;
            Plays = Healed = false;
            BuildScreen();
        }

        void OnDestroy() { if (Instance == this) { Instance = null; Plays = false; } }

        void Start()
        {
            king = King.Instance;
            cart = Cart.Instance;
            var found = GameObject.FindWithTag("Player");
            if (found != null)
            {
                player = found.transform;
                movement = found.GetComponent<PlayerMovement>();
                lens = movement != null && movement.playerCamera != null ? movement.playerCamera : Camera.main;
                eye = lens.transform;
                usual = lens.fieldOfView;
            }
            queen = Townsman.Find("Queen");
            if (king == null || cart == null || player == null) return;
            if (queen != null) usualPlace = queen.Position;
            if (Game.Homeward) MeetAtThrone();
        }

        Vector3 usualPlace; // where the queen was put beside the carriage

        // ---- Leave-taking

        /// Everything is ready: the king takes leave and gets in.
        internal void Leave()
        {
            if (Plays || Campaign.Travels || Journey.Over) return;
            if (cart.Seated) cart.StepDown();
            king.Act(true);
            if (queen == null) { EndFarewell(); return; }
            Vector3 stands = cart.transform.position, right = cart.transform.right;
            Vector3 hers = (usualPlace - stands).sqrMagnitude < 144 ? usualPlace : Ground(stands + right * 4.6f + cart.transform.forward);
            Vector3 side = Walker.Flat(stands - hers).normalized;
            queen.Acting = true;
            queen.Warp(hers, side);
            king.Put(Ground(hers + side * 1.45f), -side);
            queen.Face(side);
            Begin(Campaign.Now.Fever ? Farewell() : Bye(), EndFarewell);
        }

        IEnumerator Farewell()
        {
            while (Curtain.Covers) yield return null;
            Vector3 middle = (king.Position + queen.Position) * 0.5f, line = Walker.Flat(king.Position - queen.Position).normalized, off = Free(middle, new Vector3(line.z, 0, -line.x), 6), high = Vector3.up * 1.5f;
            Vector3 hisFace = king.Position + Vector3.up * 1.62f, herFace = queen.Position + Vector3.up * 1.56f;
            king.Figure.LookAt(herFace);
            queen.Figure.LookAt(hisFace);
            Title("The Grey Fever");
            Shot(middle + off * 8.5f + Vector3.up * 3.6f + line * 2, middle + off * 5.5f + Vector3.up * 2.2f, middle + high, middle + high, 6.5f, 50, 44);
            yield return Wait(6);
            Shot(middle + off * 1.9f + line * 1.4f + high, middle + off * 1.7f + line * 1.2f + high, herFace, herFace, 7, 36, 32);
            yield return Speak("Queen: The rider was sure of it. Little Elin will not live to see the morning.");
            Shot(middle + off * 1.9f - line * 1.5f + high, middle + off * 1.7f - line * 1.3f + high, hisFace, hisFace, 8, 36, 32);
            yield return Speak("King: Her mother went out on the ice for me when I was a boy. I will not send a servant.");
            Shot(middle + off * 2.3f + Vector3.up * 1.5f, middle + off * 1.9f + Vector3.up * 1.5f, middle + Vector3.up * 1.4f, middle + Vector3.up * 1.38f, 8, 42, 36);
            queen.Figure.Hold(Held.Bottle);
            king.Put(Ground(queen.Position + line * HandOver.Near), -line); // within each other's reach; the picture changes at the same moment
            yield return Wait(0.5f);
            yield return HandOver.Pass(queen.Figure, king.Figure, Held.Bottle);
            Sounds.Play(Noise.Chime, 0.35f);
            yield return Say("Queen", "Three drops on the tongue, before dawn. It is all there is, and all I could brew.");
            Vector3 captain = player.position + Vector3.up * 0.7f;
            king.Figure.LookAt(captain);
            king.Face(captain - king.Position);
            Vector3 toHim = Walker.Flat(captain - king.Position).normalized;
            Shot(king.Position + toHim * 2.3f + high, king.Position + toHim * 2.1f + high, hisFace, hisFace, 6, 38, 34);
            yield return Speak("King: Captain! Your men, your road, my word. Bring me to her.");
            queen.Figure.Play(Gesture.Bow);
            Vector3 door = Ground(Cart.Outside(cart.transform.position - Walker.Flat(cart.transform.position - queen.Position).normalized * 1.5f, 0.7f));
            king.Figure.LookAhead();
            king.GoTo(door, 1.5f);
            Shot(middle + off * 5 + Vector3.up * 1.9f - line * 2.5f, middle + off * 4.4f + Vector3.up * 1.8f - line * 2.5f, king.Position + high, cart.transform.position + high, 3.4f, 48, 46);
            yield return Wait(3.2f);
        }

        void EndFarewell()
        {
            king.Figure.LookAhead();
            king.Figure.Hold(Held.None);
            AdventureScreen.Aim(""); // the carriage is ready
            Journey.Instance.Depart();
            king.Begin(cart.FirstStop);
            king.Board();
            if (queen == null) return;
            queen.Figure.Hold(Held.None);
            queen.Figure.LookAhead();
            queen.Figure.Play(Gesture.Wave);
            queen.Acting = false;
            Speech.Say("Queen", queen.Position, "Come back to me!", 0.9f);
        }

        // ---- Where he is needed

        /// The carriage has come to the end of the road.
        internal void Arrive()
        {
            if (Plays || Healed) return;
            Missions.Judge();
            Missions.Arrive();
            place = Destination.Of(Campaign.Goal);
            bool sick = Campaign.Now.Fever && Sickbed.Instance != null;
            if (!sick && place == null) { Reward(); Healed = true; Journey.TurnHome(); return; }
            king.Act(true);
            cart.StepDown();
            if (sick) Begin(Medicine(), EndMedicine); else Begin(There(), EndThere);
        }

        IEnumerator Medicine()
        {
            var bed = Sickbed.Instance;
            Townsman mother = Townsman.Find("Mother"), healer = Townsman.Find("Healer"), elder = Townsman.Find("Elder");
            foreach (var one in new[] { mother, healer, elder }) if (one != null) { one.Acting = true; one.Face(bed.Head - one.Position); }
            Vector3 ahead = cart.transform.forward, right = new Vector3(ahead.z, 0, -ahead.x), stands = cart.transform.position, high = Vector3.up * 1.5f, bedside = Walker.Flat(bed.Kneel - bed.Head).normalized;

            Title("The village at the end of the road");
            Vector3 off = Free(stands + ahead * 7, right, 7);
            Shot(stands + ahead * 12 + off * 5 + Vector3.up * 3.2f, stands + ahead * 10 + off * 4 + Vector3.up * 2, stands + ahead * 2 + high, stands + high, 5, 52, 46);
            yield return Wait(4.6f);

            // Out of the carriage he takes the flask.
            king.Alight();
            Vector3 steps = Ground(cart.Steps);
            king.Put(Ground(steps - ahead * 1.6f), ahead);
            king.GoTo(steps, 1.3f);
            off = Free(steps, right, 4);
            Shot(steps + off * 3.4f - ahead * 0.5f + high, steps + off * 2.5f + ahead * 0.1f + high, steps + high * 0.9f - ahead * 0.5f, steps + high * 0.9f, 5, 44, 38);
            yield return Until(() => king.ThereNow, 3);
            king.Face(ahead);
            yield return Wait(0.4f);
            king.Figure.Play(Gesture.Take);
            Sounds.Play(Noise.ChestOpen, steps + Vector3.up, 0.6f);
            yield return Wait(Figure.ImpactTime(Gesture.Take));
            king.Figure.Hold(Held.Bottle);
            Sounds.Play(Noise.Chime, 0.4f);
            king.Face(off * 0.8f + ahead * 0.6f); // he turns to the light with it
            Shot(steps + off * 2.1f + ahead * 0.35f + high, steps + off * 1.6f + ahead * 0.25f + high, steps + Vector3.up * 1.4f, steps + Vector3.up * 1.45f, 5, 38, 34);
            yield return Speak("King: It is still warm. Hold on, little one.");

            // At the bed they have given up hope.
            Vector3 comes = Ground(bed.Kneel + bedside * 2.4f), along = new Vector3(bedside.z, 0, -bedside.x), view = Free(bed.Head, along, 4);
            king.Put(comes, -bedside);
            Shot(bed.Head + view * 3.6f + bedside * 1.6f + Vector3.up * 1.2f, bed.Head + view * 3 + bedside * 1.4f + Vector3.up, bed.Head, bed.Head + Vector3.up * 0.1f, 9, 48, 42);
            if (mother != null) mother.Figure.Play(Gesture.Weep);
            yield return Say("Mother", "Sire... she has not opened her eyes since noon.");
            king.GoTo(bed.Kneel, 1.2f);
            yield return Speak("Healer: I have nothing left that could help her.");
            yield return Until(() => king.ThereNow, 3);
            king.Put(bed.Kneel, bed.Head - bed.Kneel);
            king.Figure.LookAt(bed.Head);
            StartCoroutine(HandOver.Drink(king.Figure, bed, Figure.Length(Gesture.Feed)));
            Vector3 cup = bed.Head + bedside * 0.3f + Vector3.up * 0.25f; // from the other side of the bed: his arms are not in the way
            Shot(bed.Head + view * 2f - bedside * 0.75f + Vector3.up * 0.8f, bed.Head + view * 1.5f - bedside * 0.6f + Vector3.up * 0.65f, cup, cup - Vector3.up * 0.08f, 8, 46, 38);
            yield return Wait(0.9f);
            yield return Say("King", "Drink, child. One... two... three.");
            yield return Wait(Mathf.Max(0.2f, Figure.Length(Gesture.Feed) - 4.5f));
            king.Figure.Hold(Held.None);
            words.text = "";
            Shot(bed.Head + view * 1.5f + Vector3.up * 0.7f, bed.Head + view * 1.2f + Vector3.up * 0.55f, bed.Head, bed.Head, 7, 34, 28);
            yield return Wait(2.6f);
            bed.Show(Sickbed.State.Well);
            Sounds.Play(Noise.Chime, 0.8f);
            yield return Wait(1);
            yield return Say("Elin", "Mother? There was a light on the road. It came nearer and nearer.");
            Town.Mood = Mood.Joyful;
            Reward();
            Shot(bed.Head + view * 4 + bedside * 2 + Vector3.up * 1.4f, bed.Head + view * 6 + bedside * 4 + Vector3.up * 3.2f, bed.Head + Vector3.up * 0.4f, bed.Head + bedside * 1.5f + Vector3.up * 0.6f, 9, 50, 56);
            foreach (var guard in Guard.All) if (Random.value < 0.5f && guard.TryGetComponent<Figure>(out var man)) man.Play(Gesture.Cheer);
            if (mother != null) mother.Figure.Play(Gesture.Pray);
            yield return Say("Mother", "She is cool! The fever is gone! Oh, Sire...");
            yield return Wait(1.5f);
            if (elder == null) yield break;
            king.Figure.LookAt(elder.Position + high);
            king.Face(elder.Position - king.Position);
            elder.Face(king.Position - elder.Position);
            Vector3 between = (elder.Position + king.Position) * 0.5f, line = Walker.Flat(king.Position - elder.Position).normalized;
            off = Free(between, new Vector3(line.z, 0, -line.x), 4);
            float back = Mathf.Max(2.6f, (king.Position - elder.Position).magnitude * 0.9f);
            Shot(between + off * back + high, between + off * (back - 0.3f) + high, between + high, between + high, 12, 46, 42);
            yield return Speak("Elder: Sire, a stranger was here at dusk. He asked by which road you would ride home.");
            yield return Speak("King: Did he? Then we leave before he expects it.");
        }

        void Reward()
        {
            if (told) return;
            told = true;
            var errand = Campaign.Now;
            if (Missions.Bad) Score.Win(errand.Points / 2, errand.Else); else Score.Win(errand.Points, errand.Won);
        }

        void EndMedicine()
        {
            Healed = true;
            Reward();
            if (Town.Mood != Mood.Joyful) Town.Mood = Mood.Joyful;
            Sickbed.Instance.Show(Sickbed.State.Well);
            king.Alight();
            king.Figure.Hold(Held.None);
            king.Figure.LookAhead();
            Vector3 beside = Walker.Flat(Sickbed.Instance.Kneel - Sickbed.Instance.Head).normalized;
            if ((king.Position - Sickbed.Instance.Kneel).sqrMagnitude > 9) king.Put(Ground(Sickbed.Instance.Kneel + beside * 0.6f), -beside);
            king.Act(false);
            foreach (string name in new[] { "Mother", "Healer", "Elder" }) { var one = Townsman.Find(name); if (one != null) one.Acting = false; }
            AdventureScreen.Aim(LeaveHint);
        }

        internal const string LeaveHint = "Look around if you like. Speak to the king when you want to ride home";
        string ask;

        /// The commander decides when they set out for home.
        void MayLeave()
        {
            if (!Healed || Missions.Holds || Plays || Curtain.Covers || Game.Homeward || player == null || (player.position - king.Position).sqrMagnitude > Near * Near) return;
            if (!Prompts.Offer(ask ??= Controls.Tell(Act.Use, "set out for home"), -1, 5) || !Controls.Down(Act.Use)) return;
            Healed = false; // only once
            king.Figure.Play(Gesture.Nod);
            Journey.TurnHome();
        }

        // ---- Home again

        /// On the way home the queen waits where the road ends.
        void MeetAtThrone()
        {
            var path = RoyalPath.Instance;
            if (path == null) return;
            Vector3 way = path.Direction(path.Count - 2), right = new Vector3(way.z, 0, -way.x);
            if (queen != null) queen.Warp(Ground(path[path.Count - 2] + right * 1.7f), -way);
            var lady = Townsman.Find("Lady");
            if (lady != null) lady.Warp(Ground(path[path.Count - 2] + right * 3.4f + way * 0.8f), -way);
        }

        internal void ComeHome()
        {
            if (Plays || Journey.Over) return;
            Missions.Judge();
            if (queen == null) { Journey.Instance.Win(); return; }
            king.Act(true);
            stays = true; // the last picture is the two of them
            Begin(Return(), EndReturn);
        }

        IEnumerator Return()
        {
            queen.Acting = true;
            Vector3 line = Walker.Flat(king.Position - queen.Position).normalized;
            Vector3 meets = Ground(queen.Position + line * HandOver.Near);
            king.GoTo(meets, 1.3f);
            queen.Face(line);
            king.Figure.LookAt(queen.Position + Vector3.up * 1.56f);
            queen.Figure.LookAt(king.Position + Vector3.up * 1.62f);
            Vector3 middle = queen.Position + line * 0.7f, off = Free(middle, new Vector3(line.z, 0, -line.x), 5), high = Vector3.up * 1.5f;
            Shot(middle + off * 5.5f + Vector3.up * 2.4f, middle + off * 3.4f + Vector3.up * 1.7f, middle + high, middle + high, 5, 48, 42);
            yield return Until(() => king.ThereNow, 4);
            king.Face(-line);
            var lines = Missions.Bad && Campaign.Now.HomeElse != null ? Campaign.Now.HomeElse : Campaign.Now.Home;
            for (int i = 0; i < lines.Length; i++)
            {
                if (i == lines.Length - 1) Shot(middle + off * 2.6f + high, middle + off * 4.6f + Vector3.up * 2.2f, middle + high, middle + high, 8, 40, 48);
                else if (i > 0) Close(lines[i], queen);
                yield return Speak(lines[i]);
            }
            yield return HandOver.Clasp(king.Figure, queen.Figure, 2.6f);
        }

        void EndReturn()
        {
            Vector3 line = Walker.Flat(king.Position - queen.Position).normalized, middle = (king.Position + queen.Position) * 0.5f, off = Free(middle, new Vector3(line.z, 0, -line.x), 5);
            eye.position = InTheClear(middle + Vector3.up * 1.5f, middle + off * 4.6f + Vector3.up * 2.2f);
            eye.rotation = Quaternion.LookRotation(middle + Vector3.up * 1.3f - eye.position);
            lens.fieldOfView = 48;
            king.Figure.LookAhead(); Journey.Instance.Win(); }

        // ---- How a scene runs

        void Begin(IEnumerator what, System.Action end)
        {
            Plays = true;
            ending = end;
            if (movement != null) movement.enabled = false;
            Hands(false);
            CommandScreen.Show(false);
            canvas.enabled = true;
            words.text = "";
            if (glow == null)
            {
                // What a painter would do: a little warm light on the faces, only while the scene is shown.
                glow = new GameObject("Scene Light").AddComponent<Light>();
                glow.transform.SetParent(transform, false);
                glow.type = LightType.Point;
                glow.shadows = LightShadows.None;
                glow.color = new Color(1, 0.72f, 0.45f);
                glow.range = 8;
                glow.intensity = 1.5f;
            }
            glow.enabled = true;
            began = Time.time;
            eyeAt = eye.localPosition;
            eyeTurn = eye.localRotation;
            from = to = eye.position;
            look = lookTo = eye.position + eye.forward * 4;
            wide = wideTo = usual;
            scene = StartCoroutine(Run(what));
            Crowd(); // now it is settled who has a part
        }

        IEnumerator Run(IEnumerator what) { yield return what; Finish(); }

        /// Also when the player does not want to see it.
        public void Finish()
        {
            if (!Plays) return;
            if (scene != null) StopCoroutine(scene);
            scene = null;
            Plays = false;
            words.text = "";
            titleUntil = 0;
            glow.enabled = false;
            foreach (var (man, looks) in crowd) if (man != null) Show(looks, true);
            crowd.Clear();
            if (!stays)
            {
                lens.fieldOfView = usual;
                eye.localPosition = eyeAt;
                eye.localRotation = eyeTurn;
                Hands(true);
                if (movement != null) movement.enabled = true;
            }
            CommandScreen.Show(true);
            var end = ending;
            ending = null;
            end?.Invoke();
        }

        /// What he holds in his hands is not in the picture.
        void Hands(bool on)
        {
            if (hands == on) return;
            hands = on;
            if (on) { foreach (var part in away) part.SetActive(true); away.Clear(); return; }
            foreach (string name in new[] { "Sword", "Arsenal" }) { var part = eye.Find(name); if (part != null && part.gameObject.activeSelf) { away.Add(part.gameObject); part.gameObject.SetActive(false); } }
        }

        IEnumerator Wait(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) yield return null; }
        IEnumerator Until(System.Func<bool> done, float most) { for (float t = 0; t < most && (t < 0.2f || !done()); t += Time.deltaTime) yield return null; }

        IEnumerator Say(string who, string line)
        {
            words.text = "<color=#EBB85C>" + who + ":</color>  " + line;
            var speaks = who == "King" ? king.Figure : Townsman.Find(who)?.Figure;
            float talks = 1 + line.Length * 0.062f;
            if (speaks != null) speaks.Speaks(talks); else if (who == "Elin") Sickbed.Instance.Speaks(talks);
            if (speaks != null && who == "King" && Random.value < 0.5f) Sounds.Play(Noise.ManTalk, speaks.transform.position + Vector3.up * 1.6f, 0.5f);
            yield return Wait(1.5f + line.Length * 0.062f);
            words.text = "";
            yield return Wait(0.25f);
        }

        void Title(string what) { title.text = what; titleUntil = Time.time + 4.2f; }

        void Shot(Vector3 from, Vector3 to, Vector3 look, Vector3 lookTo, float seconds, float wide, float wideTo)
        {
            this.from = InTheClear(look, from); this.to = InTheClear(lookTo, to); this.look = look; this.lookTo = lookTo;
            this.wide = wide; this.wideTo = wideTo;
            began = Time.time;
            lasts = Mathf.Max(0.1f, seconds);
            Vector3 aside = Walker.Flat(this.from - look);
            glow.transform.position = look + aside.normalized * Mathf.Min(2, aside.magnitude * 0.5f) + Vector3.up * 1.1f;
        }

        void Update()
        {
            MayLeave();
            shut = Mathf.MoveTowards(shut, Plays ? 1 : 0, Time.unscaledDeltaTime * 2.2f);
            if (canvas.enabled)
            {
                float high = Bars * Mathf.SmoothStep(0, 1, shut);
                upper.sizeDelta = lower.sizeDelta = new Vector2(0, high);
                titleFade.alpha = Mathf.MoveTowards(titleFade.alpha, Time.time < titleUntil ? 1 : 0, Time.unscaledDeltaTime * 1.4f);
                if (skip.gameObject.activeSelf != Skippable) skip.gameObject.SetActive(Skippable);
                // Clear of the camera hole and the round corners of a phone.
                skip.anchoredPosition = new Vector2((Screen.safeArea.xMax - Screen.width) / canvas.scaleFactor - 20, -11);
                if (shut <= 0) canvas.enabled = false;
            }
            if (Skippable && !Controls.Touch && (Controls.Down(Act.Jump) || Controls.Down(Act.Confirm))) Finish();
        }

        bool Skippable => Plays && shut >= 1 && !Curtain.Covers && Time.timeScale > 0;

        /// A new finger at this pixel. Only the button passes a scene over, a touch anywhere else does nothing.
        internal void Tap(Vector2 pixel)
        {
            if (!Skippable) return;
            Vector2 at = skip.InverseTransformPoint(pixel);
            var box = skip.rect;
            if (at.x < box.xMin - 16 || at.x > box.xMax + 20 || at.y < box.yMin - 16 || at.y > box.yMax + 11) return;
            Sounds.Play(Noise.Release, 0.4f);
            Finish();
        }

        void LateUpdate()
        {
            if (!Plays) return;
            float k = Mathf.SmoothStep(0, 1, (Time.time - began) / lasts);
            Vector3 at = Vector3.Lerp(from, to, k), sees = Vector3.Lerp(look, lookTo, k);
            // Held by a hand, not by a machine.
            at += new Vector3(Mathf.PerlinNoise(Time.time * 0.3f, 1) - 0.5f, Mathf.PerlinNoise(Time.time * 0.27f, 5) - 0.5f, 0) * 0.05f;
            eye.SetPositionAndRotation(at, Quaternion.LookRotation(sees - at));
            lens.fieldOfView = Mathf.Lerp(wide, wideTo, k);
            StepAside(at, sees);
        }

        readonly System.Collections.Generic.List<(Transform man, Renderer[] looks)> crowd = new System.Collections.Generic.List<(Transform, Renderer[])>(64);

        /// Everybody who has no part in the scene. Whoever stands right before the camera is not in the picture.
        void Crowd()
        {
            crowd.Clear();
            foreach (var guard in Guard.All) crowd.Add((guard.transform, guard.GetComponentsInChildren<Renderer>()));
            foreach (var one in Townsman.All) if (!one.Acting && (one.Position - king.Position).sqrMagnitude < 900) crowd.Add((one.transform, one.GetComponentsInChildren<Renderer>()));
        }

        void StepAside(Vector3 at, Vector3 sees)
        {
            Vector3 way = Walker.Flat(sees - at);
            float far = way.magnitude, tan = Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad * 0.5f) * lens.aspect;
            if (far > 0.01f) way /= far;
            foreach (var (man, looks) in crowd)
            {
                if (man == null) continue;
                Vector3 off = Walker.Flat(man.position - at);
                float along = Vector3.Dot(off, way), aside = (off - way * along).magnitude;
                Show(looks, !(off.sqrMagnitude < 2.9f || // a torch right beside the camera fills the picture
                     along > 0 && along < far - 0.5f && aside < 0.5f + along * tan * 0.6f && along < 6));
            }
        }

        static void Show(Renderer[] looks, bool on) { foreach (var look in looks) if (look != null && look.forceRenderingOff == on) look.forceRenderingOff = !on; }


        // ---- Room for the camera

        static readonly RaycastHit[] hits = new RaycastHit[16];

        /// How far one sees from a place in a direction, people not counted.
        static float Sees(Vector3 place, Vector3 way, float far)
        {
            int many = Physics.SphereCastNonAlloc(place, 0.18f, way, hits, far, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < many; i++)
            {
                var c = hits[i].collider;
                if (hits[i].distance <= 0 || hits[i].distance >= far || c is CharacterController || c.GetComponentInParent<Figure>() != null) continue;
                far = hits[i].distance;
            }
            return far;
        }

        static Vector3 InTheClear(Vector3 look, Vector3 from)
        {
            Vector3 way = from - look;
            float far = way.magnitude;
            return far < 0.01f ? from : look + way / far * Mathf.Max(0.8f, Sees(look, way / far, far) - (Sees(look, way / far, far) < far ? 0.2f : 0));
        }

        /// The side on which the camera has more room.
        static Vector3 Free(Vector3 place, Vector3 side, float far)
        {
            place += Vector3.up * 1.6f;
            return Sees(place, side, far) >= Sees(place, -side, far) - 0.1f ? side : -side;
        }

        static Vector3 Ground(Vector3 place) => UnityEngine.AI.NavMesh.SamplePosition(place, out var hit, 3, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : place;

        // ---- The screen

        void BuildScreen()
        {
            var layer = new GameObject("Story Screen");
            layer.transform.SetParent(transform, false);
            canvas = layer.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = layer.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.5f;
            upper = Bar(1);
            lower = Bar(0);
            var plain = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var serif = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman", "Noto Serif", "Droid Serif", "Liberation Serif" }, 40);
            if (serif == null) serif = plain;
            words = Label(new Vector2(0.5f, 0), new Vector2(0, Bars + 12), new Vector2(980, 60), 25, Bone, serif);
            words.alignment = TextAnchor.LowerCenter;
            var rim = new GameObject("Skip").AddComponent<Image>();
            rim.color = Gold;
            rim.raycastTarget = false;
            skip = rim.rectTransform;
            skip.SetParent(layer.transform, false);
            skip.anchorMin = skip.anchorMax = skip.pivot = Vector2.one;
            skip.sizeDelta = new Vector2(Controls.Touch ? 140 : 190, 52);
            var inner = new GameObject("Inner").AddComponent<Image>();
            inner.color = new Color(0.07f, 0.075f, 0.09f);
            inner.raycastTarget = false;
            Fill(inner.rectTransform, 2);
            var says = Label(Vector2.zero, Vector2.zero, Vector2.zero, 22, Bone, plain);
            says.text = Controls.Touch ? "Skip  \u00BB" : "Skip  (Space)";
            Fill(says.rectTransform, 0);
            skip.gameObject.SetActive(false);
            title = Label(new Vector2(0.5f, 0.5f), new Vector2(0, 150), new Vector2(1100, 70), 44, Gold, serif);
            titleFade = title.gameObject.AddComponent<CanvasGroup>();
            titleFade.alpha = 0;
            canvas.enabled = false;

            void Fill(RectTransform box, float line)
            {
                box.SetParent(skip, false);
                box.anchorMin = Vector2.zero;
                box.anchorMax = Vector2.one;
                box.offsetMin = Vector2.one * line;
                box.offsetMax = -Vector2.one * line;
            }

            RectTransform Bar(float edge)
            {
                var image = new GameObject("Bar").AddComponent<Image>();
                image.color = Color.black;
                image.raycastTarget = false;
                var box = image.rectTransform;
                box.SetParent(layer.transform, false);
                box.anchorMin = new Vector2(0, edge);
                box.anchorMax = new Vector2(1, edge);
                box.pivot = new Vector2(0.5f, edge);
                box.sizeDelta = Vector2.zero;
                return box;
            }

            Text Label(Vector2 corner, Vector2 at, Vector2 size, int height, Color colour, Font font)
            {
                var text = new GameObject("Words").AddComponent<Text>();
                text.raycastTarget = false;
                var box = text.rectTransform;
                box.SetParent(layer.transform, false);
                box.anchorMin = box.anchorMax = box.pivot = corner;
                box.anchoredPosition = at;
                box.sizeDelta = size;
                text.font = font; text.fontSize = height; text.color = colour; text.alignment = TextAnchor.MiddleCenter;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
                return text;
            }
        }
    }
}
