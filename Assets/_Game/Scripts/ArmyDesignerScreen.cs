using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The panels of the army designer: on the left who marches, on two pages, on the right the ready-made plans, below where the chosen man stands.
    public sealed partial class ArmyDesigner
    {
        sealed class Kind
        {
            public string Short, Words;
            public Color Colour;
            public Vector2 Usual; // where a new one comes to stand if nobody is there
        }

        /// In the order of Duty.
        static readonly Kind[] kinds =
        {
            new Kind { Short = "Shield", Words = "Stays at the king's side and catches blows", Colour = new Color(0.36f, 0.6f, 0.95f), Usual = new Vector2(-2.2f, 1) },
            new Kind { Short = "Outer", Words = "Keeps watch far out, meets danger first", Colour = new Color(0.45f, 0.8f, 0.45f), Usual = new Vector2(8, 0) },
            new Kind { Short = "Torch", Words = "Carries the light the others see by", Colour = new Color(1, 0.6f, 0.2f), Usual = new Vector2(0, 11) },
            new Kind { Short = "Scout", Words = "Goes ahead and looks what lies in wait", Colour = new Color(0.45f, 0.85f, 0.85f), Usual = new Vector2(0, 22) },
            new Kind { Short = "Banner", Words = "Carries the king's colours before him", Colour = new Color(0.9f, 0.3f, 0.32f), Usual = new Vector2(0, 8.4f) },
            new Kind { Short = "Archer", Words = "Shoots far, but needs others before him", Colour = new Color(0.78f, 0.86f, 0.4f), Usual = new Vector2(0, -7) },
            new Kind { Short = "Musket", Words = "A heavy shot, then a long time to load", Colour = new Color(0.72f, 0.55f, 0.95f), Usual = new Vector2(2.4f, 4.4f) },
            new Kind { Short = "Axe", Words = "Hits hardest, frees a stuck carriage", Colour = new Color(0.8f, 0.58f, 0.4f), Usual = new Vector2(-2.6f, -2.4f) },
            new Kind { Short = "Lancer", Words = "On horseback, quick where he is needed", Colour = new Color(0.95f, 0.88f, 0.62f), Usual = new Vector2(0, 16) },
            new Kind { Short = "Crossbow", Words = "His heavy bolt goes through two at once and throws them back", Colour = new Color(0.62f, 0.7f, 0.3f), Usual = new Vector2(-2.6f, 5) },
            new Kind { Short = "Halberd", Words = "Holds the line before the carriage and stops whatever comes running", Colour = new Color(0.55f, 0.72f, 0.95f), Usual = new Vector2(1.6f, 9.4f) },
            new Kind { Short = "Hound", Words = "His dog smells what lies in wait long before a man can see it, and bites", Colour = new Color(0.72f, 0.5f, 0.3f), Usual = new Vector2(3.4f, 14) },
            new Kind { Short = "Monk", Words = "Heals the wounded, you as well, and wraiths shrink from his light", Colour = new Color(1, 0.95f, 0.75f), Usual = new Vector2(-2.4f, -4.6f) },
            new Kind { Short = "Drummer", Words = "Near his drum all strike faster, and small creatures lose heart", Colour = new Color(0.95f, 0.45f, 0.6f), Usual = new Vector2(1.8f, -4.8f) },
            new Kind { Short = "Alchemist", Words = "Throws flasks of fire that burn on the ground for a while", Colour = new Color(0.4f, 0.9f, 0.7f), Usual = new Vector2(-3.2f, 7.6f) },
        };

        sealed class Ready
        {
            public readonly string Name, Words;
            public readonly Func<ArmyPlan.Place[]> Plan;
            public Ready(string name, string words, Func<ArmyPlan.Place[]> plan) { Name = name; Words = words; Plan = plan; }
        }

        static ArmyPlan.Place P(Duty duty, float right, float ahead) => new ArmyPlan.Place(duty, right, ahead);

        static readonly Ready[] plans =
        {
            new Ready("The marshal's order", "As the king's marshal has always done it: something of everything.", () => ArmyPlan.Usual(ArmyPlan.Slots)),
            // The most important ones first: as many of them march as there are places.
            new Ready("Ring of light", "Four torches around the carriage. Nothing comes near unseen, but everything sees you.", () => ArmyPlan.Best(new[]
            {
                P(Duty.Torch, 0.6f, 13), P(Duty.Torch, 8.6f, 2.2f), P(Duty.Torch, -8.4f, 1.2f), P(Duty.Torch, -0.4f, -10.6f), P(Duty.Shield, -2.2f, 1.4f), P(Duty.Shield, 2.2f, 0.8f),
                P(Duty.Outer, -7.2f, 9.4f), P(Duty.Outer, 7.4f, 10), P(Duty.Outer, -7, -7.4f), P(Duty.Outer, 6.8f, -6.8f), P(Duty.Archer, -2.5f, -2.2f), P(Duty.Gunner, 2.5f, 4.4f), P(Duty.Axeman, -1.7f, 8.8f), P(Duty.Scout, 1.4f, 22), P(Duty.Rider, 1.5f, -14.5f),
                P(Duty.Shield, 0.3f, -4.8f), P(Duty.Archer, 2.4f, -2.6f), P(Duty.Gunner, -2.4f, 4.8f), P(Duty.Axeman, 1.8f, 8.4f), P(Duty.Outer, -11.4f, 3.6f), P(Duty.Outer, 11.6f, 4.4f), P(Duty.Banner, 0, 10.4f), P(Duty.Scout, -3.4f, 19), P(Duty.Rider, -3.2f, 16), P(Duty.Archer, 1.2f, -7.4f)
            }, ArmyPlan.Slots)),
            new Ready("Arrowhead", "The strongest ride and walk in front and break through. Few are left to watch the rear.", () => ArmyPlan.Best(new[]
            {
                P(Duty.Rider, 0, 22.5f), P(Duty.Rider, -2.6f, 19), P(Duty.Rider, 2.7f, 18.6f), P(Duty.Axeman, -4.4f, 15.4f), P(Duty.Axeman, 4.5f, 15), P(Duty.Torch, 0.2f, 14.6f), P(Duty.Torch, -0.4f, -5.2f),
                P(Duty.Shield, -2.2f, 1.6f), P(Duty.Shield, 2.2f, 1.2f), P(Duty.Banner, 0, 9.6f), P(Duty.Outer, -7.8f, 7.6f), P(Duty.Outer, 8, 7.2f), P(Duty.Archer, -2.5f, -2.4f), P(Duty.Archer, 2.4f, -2.8f), P(Duty.Gunner, 1.2f, -8.2f),
                P(Duty.Axeman, -6, 11.8f), P(Duty.Axeman, 6.1f, 11.4f), P(Duty.Outer, -9.4f, 2.8f), P(Duty.Outer, 9.5f, 2.4f), P(Duty.Scout, 0, 18), P(Duty.Gunner, -2.6f, 11.6f), P(Duty.Gunner, 2.7f, 11.4f), P(Duty.Torch, -5.6f, 5.4f), P(Duty.Shield, 0.8f, -4.8f), P(Duty.Outer, -6.4f, -6.2f)
            }, ArmyPlan.Slots)),
            new Ready("Wall of shields", "Everybody close to the king, shoulder to shoulder. Safe, but you notice danger late.", () => ArmyPlan.Best(new[]
            {
                P(Duty.Shield, -2.2f, 3.6f), P(Duty.Shield, 2.2f, 3.4f), P(Duty.Shield, -2.2f, -1.4f), P(Duty.Shield, 2.2f, -1.6f), P(Duty.Torch, 0.2f, 10.6f), P(Duty.Torch, -3.5f, -3.8f), P(Duty.Axeman, -1.4f, 8.2f), P(Duty.Axeman, 1.5f, 8),
                P(Duty.Gunner, -3.7f, 1.2f), P(Duty.Gunner, 3.7f, 1), P(Duty.Archer, -3.6f, 6), P(Duty.Archer, 3.7f, 5.8f), P(Duty.Outer, -6.2f, 2.6f), P(Duty.Outer, 6.3f, 2.2f), P(Duty.Banner, 3.5f, -3.9f),
                P(Duty.Axeman, -1.3f, -5), P(Duty.Axeman, 1.4f, -5.2f), P(Duty.Gunner, 0.1f, -7), P(Duty.Scout, 0.9f, 17), P(Duty.Torch, 5.4f, -1.8f), P(Duty.Archer, -2.6f, -7.2f), P(Duty.Archer, 2.8f, -7.4f), P(Duty.Outer, -5.8f, -1), P(Duty.Outer, 5.6f, 6.8f), P(Duty.Torch, -5.6f, 6.4f)
            }, ArmyPlan.Slots)),
            new Ready("Wide net", "Scouts, lancers and outer guards far out. You hear early what comes, but the king stands nearly alone.", () => ArmyPlan.Best(new[]
            {
                P(Duty.Outer, -12.4f, 10.4f), P(Duty.Outer, 12.6f, 9.6f), P(Duty.Outer, -13.4f, 0.4f), P(Duty.Outer, 13.2f, -0.8f), P(Duty.Scout, -5, 26.4f), P(Duty.Scout, 5.6f, 25.2f), P(Duty.Rider, -7.6f, 17.6f), P(Duty.Rider, 7.8f, 16.8f),
                P(Duty.Torch, -6.2f, 4.8f), P(Duty.Torch, 6.4f, 3.8f), P(Duty.Torch, 0, -7.2f), P(Duty.Shield, -2.2f, 1.2f), P(Duty.Shield, 2.2f, 0.8f), P(Duty.Archer, -2.4f, -2.8f), P(Duty.Gunner, 2.4f, -3),
                P(Duty.Outer, -11, -10.6f), P(Duty.Outer, 11.3f, -11.2f), P(Duty.Scout, 0.8f, 28.6f), P(Duty.Rider, 0.8f, -16), P(Duty.Torch, 0.4f, 12), P(Duty.Archer, -9.6f, 14.2f), P(Duty.Archer, 9.8f, 13.6f), P(Duty.Gunner, -2.6f, 5), P(Duty.Axeman, 0, 8.4f), P(Duty.Axeman, -5.4f, -6.4f)
            }, ArmyPlan.Slots)),
        };

        Canvas screen;
        CanvasGroup fade;
        RectTransform left, right;
        readonly Text[] counts = new Text[ArmyPlan.Kinds];
        readonly MenuButton[] more = new MenuButton[ArmyPlan.Kinds], fewer = new MenuButton[ArmyPlan.Kinds];
        MenuButton undo, done, back;
        readonly RectTransform[] pages = new RectTransform[2];
        readonly MenuButton[] tabs = new MenuButton[2], unlock = new MenuButton[ArmyPlan.Kinds];
        readonly Image[] pictures = new Image[ArmyPlan.Kinds];
        readonly GameObject[] locks = new GameObject[ArmyPlan.Kinds];
        MenuButton slot;
        Text total, told, free;
        Sprite film, bolt;

        void Tell(string words)
        {
            if (told == null) return;
            told.text = words.Length > 0 ? words : Controls.Touch ? "Take a man with your finger and put him where you want him. Two fingers draw the field nearer." : "Take a man with the mouse and put him where you want him. The wheel draws the field nearer.";
            told.color = words.Length > 0 ? MenuKit.Bone : MenuKit.Dim;
        }

        /// Numbers and buttons, whenever the plan has changed.
        void Write()
        {
            var made = plan.ToArray();
            for (int i = 0; i < ArmyPlan.Kinds; i++)
            {
                int n = ArmyPlan.Count(made, (Duty)i);
                counts[i].text = n + " of " + ArmyPlan.Most[i];
                counts[i].color = n > 0 ? MenuKit.Bone : MenuKit.Dim;
                more[i].Allow(n < ArmyPlan.Most[i]);
                fewer[i].Allow(n > ArmyPlan.Least[i]);
                if (unlock[i] == null) continue;
                bool serves = Unlocks.Open((Duty)i);
                foreach (var part in new[] { counts[i].gameObject, more[i].gameObject, fewer[i].gameObject }) part.SetActive(serves);
                unlock[i].gameObject.SetActive(!serves);
                locks[i].SetActive(!serves);
                pictures[i].color = serves ? Color.white : Shadowy;
            }
            int over = made.Length - ArmyPlan.Slots;
            total.text = "Room for " + ArmyPlan.Slots + " of " + Unlocks.MostSlots + " men";
            free.text = over == 0 ? "all taken" : over > 0 ? over + " too many" : -over + " free";
            free.color = over == 0 ? MenuKit.Dim : over > 0 ? MenuKit.Red : MenuKit.Gold;
            slot.Allow(Unlocks.MoreSlots);
            slot.Text = Unlocks.MoreSlots ? "+1 man: watch a short film" : "Every place is open";
            undo.Allow(before.Count > 0);
            done.Allow(ArmyPlan.Fault(made) == null);
            back.Text = sure ? "Really lose the changes?" : changed ? "Back without saving" : "Back";
        }

        void BuildScreen()
        {
            screen = MenuKit.Layer("Army Designer", 20, transform, out var root);
            fade = screen.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            Vector2 topLeft = new Vector2(0, 1), topRight = Vector2.one, low = new Vector2(0.5f, 0);

            // Below everything else: the names on the field.
            var names = new GameObject("Names", typeof(RectTransform)).GetComponent<RectTransform>();
            names.SetParent(screen.transform, false);
            names.SetAsFirstSibling();
            names.anchorMin = Vector2.zero; names.anchorMax = Vector2.one;
            names.offsetMin = names.offsetMax = Vector2.zero;
            foreach (var mark in pool) mark.Tag = Tag(names, kinds[(int)mark.Man.Duty].Short, 13, Color.Lerp(kinds[(int)mark.Man.Duty].Colour, Color.white, 0.35f));
            void Mile(string words, float x, float z, Color colour) => numbers.Add(new Number { Tag = Tag(names, words, 14, colour), At = new Vector3(x, 0, z) });
            var pale = new Color(MenuKit.Bone.r, MenuKit.Bone.g, MenuKit.Bone.b, 0.75f);
            for (int r = 10; r < ArmyPlan.Front; r += 5) Mile(r + " m", 0, r, pale);
            for (int r = 10; r < -ArmyPlan.Back; r += 5) Mile(r + " m", 0, -r, pale);
            for (int r = 5; r < ArmyPlan.Wide; r += 5) { Mile(r + " m", r, 0, pale); Mile(r + " m", -r, 0, pale); }
            Mile("Forward", ArmyPlan.Wide + 1.8f, 0.9f, MenuKit.Gold);
            Mile("Forward", -ArmyPlan.Wide - 1.8f, 0.9f, MenuKit.Gold);

            film = MenuKit.Paint(48, 48, Reel);
            bolt = MenuKit.Paint(32, 32, Padlock);
            left = MenuKit.Box("Who Marches", root, topLeft, new Vector2(16, -14), new Vector2(312, 692), new Color(0.012f, 0.016f, 0.024f, 0.8f)).rectTransform;
            for (int i = 0; i < 2; i++)
            {
                int page = i;
                tabs[i] = MenuKit.Button(i == 0 ? "The king's men" : "New companions", left, topLeft, new Vector2(8 + i * 150, -8), new Vector2(146, 40), 17, () => Turn(page), TextAnchor.MiddleCenter);
                pages[i] = new GameObject("Page", typeof(RectTransform)).GetComponent<RectTransform>();
                pages[i].SetParent(left, false);
                pages[i].anchorMin = Vector2.zero; pages[i].anchorMax = Vector2.one;
                pages[i].offsetMin = pages[i].offsetMax = Vector2.zero;
            }
            for (int i = 0; i < ArmyPlan.Kinds; i++)
            {
                int kind = i, k = i - ArmyPlan.FreeKinds;
                bool won = k >= 0;
                var page = pages[won ? 1 : 0];
                float y = won ? -58 - k * 88 : -58 - i * 58, high = won ? 80 : 50, wide = won ? 58 : 36;
                MenuKit.Box("Colour", page, topLeft, new Vector2(8, y), new Vector2(4, high), kinds[i].Colour);
                MenuKit.Box("Behind", page, topLeft, new Vector2(14, y), new Vector2(wide, high), new Color(0.2f, 0.24f, 0.31f, 0.95f));
                pictures[i] = MenuKit.Box("Picture", page, topLeft, new Vector2(14, y), new Vector2(wide, high), Color.white, i < faces.Length ? faces[i] : null);
                pictures[i].enabled = i < faces.Length;
                float x = 14 + wide + 8, room = 304 - x;
                MenuKit.Label("Kind", page, topLeft, new Vector2(x, y), new Vector2(150, 22), 17, TextAnchor.MiddleLeft, MenuKit.Bone, ArmyPlan.KindOf((Duty)i));
                MenuKit.Label("What He Does", page, topLeft, new Vector2(x, y - 22), new Vector2(won ? room : 138, 30), won ? 13 : 12, TextAnchor.UpperLeft, MenuKit.Dim, kinds[i].Words, false, true);
                float down = won ? y - 50 : y - 8, end = 304;
                counts[i] = MenuKit.Label("Count", page, topLeft, new Vector2(won ? x : 176, won ? down : y), new Vector2(won ? 60 : 124, won ? 32 : 18), won ? 15 : 13, won ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter, MenuKit.Bone);
                fewer[i] = MenuKit.Button("-", page, topLeft, new Vector2(end - 86, won ? down : y - 18), new Vector2(40, 32), 22, () => Fewer(kind), TextAnchor.MiddleCenter);
                more[i] = MenuKit.Button("+", page, topLeft, new Vector2(end - 42, won ? down : y - 18), new Vector2(40, 32), 22, () => More(kind), TextAnchor.MiddleCenter);
                if (!won) { counts[i].rectTransform.anchoredPosition = new Vector2(end - 86, y); counts[i].rectTransform.sizeDelta = new Vector2(84, 18); continue; }
                locks[i] = MenuKit.Box("Lock", page, topLeft, new Vector2(14 + wide / 2 - 12, y - high + 30), new Vector2(24, 24), MenuKit.Gold, bolt).gameObject;
                unlock[i] = Filmed("Unlock: watch a short film", page, new Vector2(x, down), new Vector2(room, 32), 13, () => Wish(kind));
            }
            total = MenuKit.Label("Total", left, topLeft, new Vector2(14, -588), new Vector2(200, 34), 18, TextAnchor.MiddleLeft, MenuKit.Bone, "", true);
            free = MenuKit.Label("Free", left, topLeft, new Vector2(204, -588), new Vector2(98, 34), 14, TextAnchor.MiddleRight, MenuKit.Dim);
            slot = Filmed("+1 man: watch a short film", left, new Vector2(8, -628), new Vector2(296, 52), 17, () => Wish(Slot));
            Turn(0);

            right = MenuKit.Box("Plans", root, topRight, new Vector2(-16, -16), new Vector2(262, 560), new Color(0.012f, 0.016f, 0.024f, 0.8f)).rectTransform;
            MenuKit.Label("Title", right, topLeft, new Vector2(16, -10), new Vector2(230, 40), 25, TextAnchor.MiddleLeft, MenuKit.Bone, "Ready-made plans", true);
            float at = -58;
            MenuButton Next(string words, Action act, float gap = 6)
            {
                var button = MenuKit.Button(words, right, topLeft, new Vector2(12, at), new Vector2(238, 44), 18, act);
                at -= 44 + gap;
                return button;
            }
            for (int i = 0; i < plans.Length; i++) { var ready = plans[i]; Next(ready.Name, () => Use(ready), i == plans.Length - 1 ? 24 : 6); }
            Next("Mirror left and right", Mirror);
            undo = Next("Undo", Undo, 24);
            done = Next("Done", Done);
            done.Usual = MenuKit.Gold;
            done.Paint();
            back = Next("Back", Back);

            var toldBack = MenuKit.Box("Words", root, low, new Vector2(160, 6), new Vector2(916, 44), new Color(0.012f, 0.016f, 0.024f, 0.8f)).gameObject;
            told = MenuKit.Label("Told", toldBack.transform, Vector2.one * 0.5f, Vector2.zero, new Vector2(896, 44), 16, TextAnchor.MiddleCenter, MenuKit.Bone, "", false, true);
        }

        static readonly Color Shadowy = new Color(0.02f, 0.026f, 0.036f, 1);

        void Turn(int page)
        {
            for (int i = 0; i < 2; i++)
            {
                pages[i].gameObject.SetActive(i == page);
                tabs[i].Usual = i == page ? MenuKit.Gold : MenuKit.Dim;
                tabs[i].Paint();
            }
        }

        /// A button that costs a film, with a piece of film before its words.
        MenuButton Filmed(string words, Transform parent, Vector2 at, Vector2 size, int height, Action act)
        {
            var button = MenuKit.Button(words, parent, new Vector2(0, 1), at, size, height, act);
            float reel = size.y * 0.56f, left = size.y * 0.3f;
            MenuKit.Box("Film", button.transform, new Vector2(0, 0.5f), new Vector2(left, 0), new Vector2(reel, reel), MenuKit.Gold, film);
            var text = button.Words.rectTransform;
            text.sizeDelta = new Vector2(size.x - reel - left * 2, size.y);
            text.anchoredPosition = new Vector2((reel + left) / 2, 0);
            return button;
        }

        /// A piece of film: holes along both edges, and a sign in the middle that says "play".
        static float Reel(float x, float y)
        {
            float body = Soft(0.92f - Mathf.Abs(x)) * Soft(0.8f - Mathf.Abs(y)), hole = 0;
            for (int i = 0; i < 4; i++) hole = Mathf.Max(hole, Soft(0.12f - Mathf.Abs(Mathf.Abs(x) - 0.74f)) * Soft(0.11f - Mathf.Abs(y + 0.6f - i * 0.4f)));
            float play = Soft(0.42f - (x + 0.3f) * 0.62f - Mathf.Abs(y)) * Soft(x + 0.3f);
            return body * (1 - hole) * (1 - play);
        }

        static float Padlock(float x, float y)
        {
            float box = Soft(0.62f - Mathf.Abs(x)) * Soft(0.45f - Mathf.Abs(y + 0.4f)), far = new Vector2(x, y - 0.1f).magnitude, bow = y > 0 ? Soft(0.1f - Mathf.Abs(y < 0.1f ? Mathf.Abs(x) - 0.42f : far - 0.42f)) : 0;
            float key = Mathf.Max(Soft(0.14f - new Vector2(x, y + 0.32f).magnitude), Soft(0.06f - Mathf.Abs(x)) * Soft(0.16f - Mathf.Abs(y + 0.5f)));
            return Mathf.Max(box * (1 - key), bow);
        }

        static float Soft(float inside) => Mathf.Clamp01(inside * 18 + 0.5f);

        static RectTransform Tag(Transform parent, string words, int height, Color colour)
        {
            var text = MenuKit.Label("Name", parent, Vector2.zero, Vector2.zero, new Vector2(80, 18), height, TextAnchor.MiddleCenter, colour, words);
            text.rectTransform.pivot = Vector2.one * 0.5f;
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
            return text.rectTransform;
        }
    }
}
