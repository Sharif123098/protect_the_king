using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// Winning a new place or a new kind of man with a short film: the wish, the waiting, the words when there is none, and the welcome.
    /// Only the reward of a film opens anything.
    public sealed partial class ArmyDesigner
    {
        const int Slot = -1; // the wish for one more place; otherwise it is the number of a kind
        enum Asking { Nothing, Waits, Shows, Failed, Broken, Joy }

        Asking asking;
        int wish;
        GameObject card;
        Text cardTitle, cardWords;
        Image cardFace;
        MenuButton yes, no;
        Material joy;
        GameObject halo;
        float joyAt = -10;

        /// Something about a film lies over everything else.
        bool Busy => asking != Asking.Nothing;

        void Wish(int what)
        {
            if (Busy || what == Slot && !Unlocks.MoreSlots || what != Slot && Unlocks.Open((Duty)what)) return;
            wish = what;
            Watch();
        }

        /// Shows the film, as soon as there is one.
        void Watch()
        {
            if (Films.Ready) { Begin(Films.Show); return; }
            Films.Prepare();
            Say(Asking.Waits, "One moment", "The film is on its way.", null, "Not now");
        }

        void Begin(System.Action<System.Action<bool>> show)
        {
            Say(Asking.Shows, "", "", null, null);
            show(rewarded =>
            {
                if (rewarded) Win(); // what he has earned is his, even if the menu is gone meanwhile
                else if (this != null) Ended();
            });
        }

        void Ended()
        {
            if (Films.State == FilmState.None) NoFilm();
            else Say(Asking.Broken, "Not quite to the end", "The film was closed before it was over, so " + (wish == Slot ? "the place stays shut" : "he has not joined yet") + ". You have lost nothing: watch it whenever you like.", "Watch it again", "Not now");
        }

        void NoFilm() => Say(Asking.Failed, "No film just now", "None could be fetched. Is there an internet connection? You can try again at any time, and your men march as before.", "Try again", "Not now");

        /// Films has news.
        void OnFilms()
        {
            if (!open || asking != Asking.Waits) return;
            if (Films.Ready) Watch();
            else if (Films.State == FilmState.None) NoFilm();
        }

        void Win()
        {
            if (wish == Slot) Unlocks.OpenSlot(); else Unlocks.OpenKind((Duty)wish);
            if (this == null || !open) return;
            int kind = wish == Slot ? Next() : wish;
            string whose = "";
            Remember();
            if (plan.Count >= ArmyPlan.Slots) whose = MakeRoom(kind);
            var duty = (Duty)kind;
            plan.Add(new ArmyPlan.Place(duty, 0, 0));
            int i = plan.Count - 1;
            Vector2 at = Free(i, kinds[kind].Usual);
            plan[i] = new ArmyPlan.Place(duty, at.x, at.y);
            Muster(false);
            Pick(i);
            Turn(kind < ArmyPlan.FreeKinds ? 0 : 1);
            string name = ArmyPlan.NameOf(duty, marks[i].Man.Number);
            Say(Asking.Joy, wish == Slot ? "One more man!" : name + " joins you!", wish == Slot ? name + ", " + ArmyPlan.KindOf(duty).ToLowerInvariant() + ", comes out of the dark. " + ArmyPlan.Slots + " men may march now. Put him where you want him, or choose another in his stead." : ArmyPlan.KindOf(duty) + ": " + kinds[kind].Words + "." + whose, "Welcome!", null);
            cardFace.sprite = kind < faces.Length ? faces[kind] : null;
            cardFace.gameObject.SetActive(kind < faces.Length);
            halo.transform.localPosition = new Vector3(at.x, 0.09f, at.y);
            joyAt = Time.unscaledTime;
            Sounds.Play(Noise.Won, 0.55f);
            Sounds.Play(Noise.Chime, 0.8f);
        }

        /// Who comes for a new place: the next one the marshal would call.
        int Next()
        {
            foreach (var place in ArmyPlan.Usual(Unlocks.MostSlots))
            {
                int kind = (int)place.duty, called = 0;
                foreach (var other in ArmyPlan.Usual(Unlocks.MostSlots)) if (other.duty == place.duty) called++;
                if (ArmyPlan.Count(plan, place.duty) < called) return kind;
            }
            for (int i = 0; i < ArmyPlan.Kinds; i++) if (Unlocks.Open((Duty)i) && ArmyPlan.Count(plan, (Duty)i) < ArmyPlan.Most[i]) return i;
            return 0;
        }

        /// Makes room for a new kind when all places are taken: one of the kind that is there most often steps back.
        string MakeRoom(int kind)
        {
            int most = 0, which = 0;
            for (int i = 0; i < ArmyPlan.Kinds; i++)
            {
                int n = ArmyPlan.Count(plan, (Duty)i);
                if (i != kind && n > ArmyPlan.Least[i] && n > most) { most = n; which = i; }
            }
            int last = plan.FindLastIndex(p => (int)p.duty == which);
            string name = ArmyPlan.NameOf((Duty)which, marks[last].Man.Number);
            plan.RemoveAt(last);
            return " " + name + " has made room for him; Undo brings him back.";
        }

        // ---- The card

        void Say(Asking what, string title, string words, string first, string second)
        {
            asking = what;
            card.SetActive(what != Asking.Shows && what != Asking.Nothing);
            cardTitle.text = title;
            cardTitle.color = what == Asking.Joy ? MenuKit.Gold : MenuKit.Bone;
            cardWords.text = words;
            cardFace.gameObject.SetActive(false);
            yes.gameObject.SetActive(first != null);
            no.gameObject.SetActive(second != null);
            if (first != null) yes.Text = first;
            if (second != null) no.Text = second;
            yes.GetComponent<RectTransform>().anchoredPosition = new Vector2(second != null ? -118 : 0, 22);
            no.GetComponent<RectTransform>().anchoredPosition = new Vector2(first != null ? 118 : 0, 22);
        }

        void Yes() { if (asking == Asking.Failed || asking == Asking.Broken) Watch(); else No(); }
        void No() { if (asking == Asking.Joy) joyAt = Time.unscaledTime; /* now he is seen */ if (asking != Asking.Shows) Say(Asking.Nothing, "", "", null, null); }

        /// Keys for the card. A film has its own.
        void Answer()
        {
            if (asking == Asking.Shows) return;
            if (Input.GetKeyDown(KeyCode.Escape)) No();
            else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && yes.gameObject.activeSelf) Yes();
        }

        void BuildFilms()
        {
            var sheet = MenuKit.Sheet("Film Card", screen.transform, new Color(0, 0, 0, 0.45f));
            sheet.raycastTarget = true; // nothing behind it can be touched
            card = sheet.gameObject;
            var middle = Vector2.one * 0.5f;
            var box = MenuKit.Box("Card", sheet.transform, middle, Vector2.zero, new Vector2(520, 270), new Color(0.03f, 0.038f, 0.052f, 0.98f)).transform;
            var top = new Vector2(0.5f, 1);
            MenuKit.Box("Line", box, top, Vector2.zero, new Vector2(520, 3), MenuKit.Gold);
            cardFace = MenuKit.Box("Picture", box, top, new Vector2(0, 150), new Vector2(110, 152), Color.white);
            cardTitle = MenuKit.Label("Title", box, top, new Vector2(0, -22), new Vector2(480, 44), 30, TextAnchor.MiddleCenter, MenuKit.Bone, "", true);
            cardWords = MenuKit.Label("Words", box, top, new Vector2(0, -76), new Vector2(450, 100), 17, TextAnchor.UpperCenter, MenuKit.Bone, "", false, true);
            var low = new Vector2(0.5f, 0);
            yes = MenuKit.Button("Yes", box, low, Vector2.zero, new Vector2(220, 52), 20, Yes, TextAnchor.MiddleCenter);
            yes.Usual = MenuKit.Gold;
            yes.Paint();
            no = MenuKit.Button("No", box, low, Vector2.zero, new Vector2(220, 52), 20, No, TextAnchor.MiddleCenter);
            joy = new Material(lines) { name = "Joy", renderQueue = lines.renderQueue + 1 };
            Color warm = new Color(1, 0.8f, 0.42f);
            halo = Sign("Welcome", new MenuShape().Band(0, 0.82f, Thin(warm, 0.5f), Thin(warm, 0.08f), 48).Band(0.82f, 0.94f, Thin(warm, 0.3f), Thin(warm, 1), 48).Band(0.94f, 1.1f, Thin(warm, 0.8f), Thin(warm, 0), 48).Finish("Welcome"), 0.09f, 5);
            halo.GetComponent<MeshRenderer>().sharedMaterial = joy;
            halo.SetActive(false);
            Say(Asking.Nothing, "", "", null, null);
        }

        /// Rings of light run out from the place of the new man.
        void Rejoice(float dt)
        {
            float t = Time.unscaledTime - joyAt;
            bool on = t < 4.2f;
            if (halo.activeSelf != on) halo.SetActive(on);
            if (!on) return;
            float wave = t % 1.4f / 1.4f;
            halo.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 6.5f, 1 - (1 - wave) * (1 - wave));
            joy.color = new Color(1, 1, 1, (1 - wave) * Mathf.Clamp01(4.2f - t));
        }
    }
}
