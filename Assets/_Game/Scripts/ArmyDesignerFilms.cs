using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What happens when a film has been watched for a new place or a new kind of man: he joins, and is welcomed.
    /// The question, the film and the words when there is none come from Films.Ask. Only the reward of a film opens anything.
    public sealed partial class ArmyDesigner
    {
        const int Slot = -1; // the wish for one more place; otherwise it is the number of a kind

        bool joys; // the welcome is on the screen
        GameObject card;
        Text cardTitle, cardWords;
        Image cardFace;
        Material joy;
        GameObject halo;
        float joyAt = -10;

        /// Something lies over everything else.
        bool Busy => joys || Films.Asking;

        /// The film was watched to the end. What he has earned is his, even if the menu is gone meanwhile.
        void Win(int wish)
        {
            if (wish == Slot) Unlocks.OpenSlot(); else Unlocks.OpenKind((Duty)wish);
            if (this == null || !open) return;
            Sounds.Play(Noise.Won, 0.55f);
            Sounds.Play(Noise.Chime, 0.8f);
            int kind = wish == Slot ? Next() : wish;
            if (kind < 0) { Write(); Welcome("One more place!", ArmyPlan.Slots + " soldiers may march now.", -1); return; }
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
            string name = ArmyPlan.NameOf(duty, marks[i].Man.Number), what = ArmyPlan.KindOf(duty);
            if (wish == Slot) Welcome("One more soldier!", name + ", " + what.ToLowerInvariant() + ", joins you. " + ArmyPlan.Slots + " soldiers may march now. Put him where you want him.", kind);
            else Welcome(what + " unlocked!", name + " joins you. " + kinds[kind].Words + "." + whose, kind);
            halo.transform.localPosition = new Vector3(at.x, 0.09f, at.y);
        }

        /// Who comes for a new place: the next one the marshal would call. -1: nobody is left.
        int Next()
        {
            foreach (var place in ArmyPlan.Usual(Unlocks.MostSlots))
            {
                int kind = (int)place.duty, called = 0;
                foreach (var other in ArmyPlan.Usual(Unlocks.MostSlots)) if (other.duty == place.duty) called++;
                if (ArmyPlan.Count(plan, place.duty) < called) return kind;
            }
            for (int i = 0; i < ArmyPlan.Kinds; i++) if (Unlocks.Open((Duty)i) && ArmyPlan.Count(plan, (Duty)i) < ArmyPlan.Most[i]) return i;
            return -1;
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

        void Welcome(string title, string words, int kind)
        {
            joys = true;
            card.SetActive(true);
            cardTitle.text = title;
            cardWords.text = words;
            bool has = kind >= 0 && kind < faces.Length;
            cardFace.transform.parent.gameObject.SetActive(has);
            if (has) cardFace.sprite = faces[kind];
        }

        void Thank()
        {
            joys = false;
            card.SetActive(false);
            joyAt = Time.unscaledTime; // now he is seen
            if (chosen >= 0) look = Kept(plan[chosen].At);
        }

        void Answer() { if (joys && !Films.Asking && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Thank(); }

        void BuildFilms()
        {
            var sheet = MenuKit.Sheet("Welcome Card", screen.transform, new Color(0, 0, 0, 0.6f));
            sheet.raycastTarget = true; // nothing behind it can be touched
            card = sheet.gameObject;
            var middle = Vector2.one * 0.5f;
            Vector2 top = new Vector2(0.5f, 1), low = new Vector2(0.5f, 0);
            var box = MenuKit.Box("Card", sheet.transform, middle, new Vector2(0, -70), new Vector2(620, 288), new Color(0.045f, 0.056f, 0.075f, 1)).transform;
            MenuKit.Box("Line", box, top, Vector2.zero, new Vector2(620, 4), MenuKit.Gold);
            var frame = MenuKit.Box("Frame", box, top, new Vector2(0, 226), new Vector2(162, 222), new Color(0.3f, 0.35f, 0.43f, 1));
            cardFace = MenuKit.Sheet("Picture", frame.transform, Color.white);
            cardTitle = MenuKit.Label("Title", box, top, new Vector2(0, -20), new Vector2(590, 50), 36, TextAnchor.MiddleCenter, MenuKit.Gold, "", true);
            cardWords = MenuKit.Label("Words", box, top, new Vector2(0, -82), new Vector2(560, 100), 21, TextAnchor.UpperCenter, Clear, "", false, true);
            var thanks = MenuKit.Button("Welcome!", box, low, new Vector2(0, 22), new Vector2(300, 74), 27, Thank, TextAnchor.MiddleCenter);
            thanks.Golden = true;
            thanks.Paint();
            joy = new Material(lines) { name = "Joy", renderQueue = lines.renderQueue + 1 };
            Color warm = new Color(1, 0.8f, 0.42f);
            halo = Sign("Welcome", new MenuShape().Band(0, 0.82f, Thin(warm, 0.5f), Thin(warm, 0.08f), 48).Band(0.82f, 0.94f, Thin(warm, 0.3f), Thin(warm, 1), 48).Band(0.94f, 1.1f, Thin(warm, 0.8f), Thin(warm, 0), 48).Finish("Welcome"), 0.09f, 5);
            halo.GetComponent<MeshRenderer>().sharedMaterial = joy;
            halo.SetActive(false);
            card.SetActive(false);
        }

        /// Rings of light run out from the place of the new man.
        void Rejoice()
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
