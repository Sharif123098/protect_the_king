using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The panels of the army designer: on the left who marches, on the right the ready-made plans, below where the chosen man stands.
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
            new Ready("The marshal's order", "As the king's marshal has always done it: something of everything.", ArmyPlan.Usual),
            new Ready("Ring of light", "Four torches around the carriage. Nothing comes near unseen, but everything sees you.", () => new[]
            {
                P(Duty.Torch, 0.6f, 13), P(Duty.Torch, 8.6f, 2.2f), P(Duty.Torch, -8.4f, 1.2f), P(Duty.Torch, -0.4f, -10.6f),
                P(Duty.Shield, -2.2f, 1.4f), P(Duty.Shield, 2.2f, 0.8f), P(Duty.Shield, 0.3f, -4.8f),
                P(Duty.Outer, -7.2f, 9.4f), P(Duty.Outer, 7.4f, 10), P(Duty.Outer, -7, -7.4f), P(Duty.Outer, 6.8f, -6.8f),
                P(Duty.Archer, -2.5f, -2.2f), P(Duty.Archer, 2.4f, -2.6f), P(Duty.Gunner, -2.4f, 4.8f), P(Duty.Gunner, 2.5f, 4.4f),
                P(Duty.Axeman, -1.7f, 8.8f), P(Duty.Axeman, 1.8f, 8.4f), P(Duty.Scout, 1.4f, 22), P(Duty.Rider, 1.5f, -14.5f)
            }),
            new Ready("Arrowhead", "The strongest ride and walk in front and break through. Few are left to watch the rear.", () => new[]
            {
                P(Duty.Rider, 0, 22.5f), P(Duty.Rider, -2.6f, 19), P(Duty.Rider, 2.7f, 18.6f),
                P(Duty.Axeman, -4.4f, 15.4f), P(Duty.Axeman, 4.5f, 15), P(Duty.Axeman, -6, 11.8f), P(Duty.Axeman, 6.1f, 11.4f),
                P(Duty.Torch, 0.2f, 14.6f), P(Duty.Torch, -0.4f, -5.2f), P(Duty.Banner, 0, 9.6f), P(Duty.Shield, -2.2f, 1.6f), P(Duty.Shield, 2.2f, 1.2f),
                P(Duty.Outer, -7.8f, 7.6f), P(Duty.Outer, 8, 7.2f), P(Duty.Outer, -9.4f, 2.8f), P(Duty.Outer, 9.5f, 2.4f),
                P(Duty.Archer, -2.5f, -2.4f), P(Duty.Archer, 2.4f, -2.8f), P(Duty.Gunner, 1.2f, -8.2f)
            }),
            new Ready("Wall of shields", "Everybody close to the king, shoulder to shoulder. Safe, but you notice danger late.", () => new[]
            {
                P(Duty.Shield, -2.2f, 3.6f), P(Duty.Shield, 2.2f, 3.4f), P(Duty.Shield, -2.2f, -1.4f), P(Duty.Shield, 2.2f, -1.6f),
                P(Duty.Axeman, -1.4f, 8.2f), P(Duty.Axeman, 1.5f, 8), P(Duty.Axeman, -1.3f, -5), P(Duty.Axeman, 1.4f, -5.2f),
                P(Duty.Gunner, -3.7f, 1.2f), P(Duty.Gunner, 3.7f, 1), P(Duty.Gunner, 0.1f, -7), P(Duty.Archer, -3.6f, 6), P(Duty.Archer, 3.7f, 5.8f),
                P(Duty.Torch, 0.2f, 10.6f), P(Duty.Torch, -3.5f, -3.8f), P(Duty.Banner, 3.5f, -3.9f), P(Duty.Outer, -6.2f, 2.6f), P(Duty.Outer, 6.3f, 2.2f), P(Duty.Scout, 0.9f, 17)
            }),
            new Ready("Wide net", "Scouts, lancers and outer guards far out. You hear early what comes, but the king stands nearly alone.", () => new[]
            {
                P(Duty.Outer, -12.4f, 10.4f), P(Duty.Outer, 12.6f, 9.6f), P(Duty.Outer, -13.4f, 0.4f), P(Duty.Outer, 13.2f, -0.8f), P(Duty.Outer, -11, -10.6f), P(Duty.Outer, 11.3f, -11.2f),
                P(Duty.Scout, -5, 26.4f), P(Duty.Scout, 0.8f, 28.6f), P(Duty.Scout, 5.6f, 25.2f), P(Duty.Rider, -7.6f, 17.6f), P(Duty.Rider, 7.8f, 16.8f), P(Duty.Rider, 0.8f, -16),
                P(Duty.Torch, -6.2f, 4.8f), P(Duty.Torch, 6.4f, 3.8f), P(Duty.Torch, 0, -7.2f), P(Duty.Shield, -2.2f, 1.2f), P(Duty.Shield, 2.2f, 0.8f), P(Duty.Archer, -2.4f, -2.8f), P(Duty.Gunner, 2.4f, -3)
            }),
        };

        Canvas screen;
        CanvasGroup fade;
        RectTransform left, right;
        readonly Text[] counts = new Text[ArmyPlan.Kinds];
        readonly MenuButton[] more = new MenuButton[ArmyPlan.Kinds], fewer = new MenuButton[ArmyPlan.Kinds];
        MenuButton undo, done, back;
        Text total, told;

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
            }
            int over = made.Length - ArmyPlan.Men;
            total.text = over == 0 ? "All " + ArmyPlan.Men + " places are taken" : over > 0 ? over + (over == 1 ? " man too many" : " men too many") : -over + (over == -1 ? " place free" : " places free");
            total.color = over == 0 ? MenuKit.Bone : over > 0 ? MenuKit.Red : MenuKit.Gold;
            undo.Allow(before.Count > 0);
            done.Allow(ArmyPlan.Fault(made) == null);
            back.Text = sure ? "Really? The changes are lost" : changed ? "Back without saving" : "Back";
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

            left = MenuKit.Box("Who Marches", root, topLeft, new Vector2(16, -16), new Vector2(312, 640), new Color(0.012f, 0.016f, 0.024f, 0.8f)).rectTransform;
            MenuKit.Label("Title", left, topLeft, new Vector2(16, -10), new Vector2(280, 40), 25, TextAnchor.MiddleLeft, MenuKit.Bone, "Who marches", true);
            for (int i = 0; i < ArmyPlan.Kinds; i++)
            {
                int kind = i;
                float y = -58 - i * 59;
                MenuKit.Box("Colour", left, topLeft, new Vector2(16, y - 5), new Vector2(5, 42), kinds[i].Colour);
                MenuKit.Label("Kind", left, topLeft, new Vector2(30, y - 3), new Vector2(150, 24), 17, TextAnchor.MiddleLeft, MenuKit.Bone, ArmyPlan.KindOf((Duty)i));
                MenuKit.Label("What He Does", left, topLeft, new Vector2(30, y - 27), new Vector2(280, 20), 12, TextAnchor.MiddleLeft, MenuKit.Dim, kinds[i].Words);
                counts[i] = MenuKit.Label("Count", left, topLeft, new Vector2(162, y - 3), new Vector2(50, 24), 15, TextAnchor.MiddleRight, MenuKit.Bone);
                fewer[i] = MenuKit.Button("-", left, topLeft, new Vector2(222, y + 1), new Vector2(36, 30), 22, () => Fewer(kind), TextAnchor.MiddleCenter);
                more[i] = MenuKit.Button("+", left, topLeft, new Vector2(262, y + 1), new Vector2(36, 30), 22, () => More(kind), TextAnchor.MiddleCenter);
            }
            total = MenuKit.Label("Total", left, topLeft, new Vector2(16, -594), new Vector2(280, 34), 18, TextAnchor.MiddleLeft, MenuKit.Bone, "", true);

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

            var toldBack = MenuKit.Box("Words", root, low, new Vector2(20, 6), new Vector2(800, 44), new Color(0.012f, 0.016f, 0.024f, 0.8f)).gameObject;
            told = MenuKit.Label("Told", toldBack.transform, Vector2.one * 0.5f, Vector2.zero, new Vector2(780, 44), 16, TextAnchor.MiddleCenter, MenuKit.Bone, "", false, true);
        }

        static RectTransform Tag(Transform parent, string words, int height, Color colour)
        {
            var text = MenuKit.Label("Name", parent, Vector2.zero, Vector2.zero, new Vector2(80, 18), height, TextAnchor.MiddleCenter, colour, words);
            text.rectTransform.pivot = Vector2.one * 0.5f;
            text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.85f);
            return text.rectTransform;
        }
    }
}
