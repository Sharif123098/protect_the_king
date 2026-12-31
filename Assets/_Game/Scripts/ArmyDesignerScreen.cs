using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// The panels of the army designer: on the left a list of all kinds that can be scrolled, on the right the ready-made plans, below the views and where the chosen man stands.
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
            new Kind { Short = "Shield", Words = "Bears the most. Guards the king himself", Colour = new Color(0.36f, 0.6f, 0.95f), Usual = new Vector2(-2.2f, 1) },
            new Kind { Short = "Outer", Words = "Meets danger first. Good against crawlers", Colour = new Color(0.45f, 0.8f, 0.45f), Usual = new Vector2(8, 0) },
            new Kind { Short = "Torch", Words = "Lights the way. His fire burns wraiths", Colour = new Color(1, 0.6f, 0.2f), Usual = new Vector2(0, 11) },
            new Kind { Short = "Scout", Words = "Looks ahead. Strikes fast but lightly", Colour = new Color(0.45f, 0.85f, 0.85f), Usual = new Vector2(0, 22) },
            new Kind { Short = "Banner", Words = "Carries the king's colours before him", Colour = new Color(0.9f, 0.3f, 0.32f), Usual = new Vector2(0, 8.4f) },
            new Kind { Short = "Archer", Words = "Shoots far. Weak against rootfiends", Colour = new Color(0.78f, 0.86f, 0.4f), Usual = new Vector2(0, -7) },
            new Kind { Short = "Musket", Words = "Heavy, slow shot. Best against stalkers", Colour = new Color(0.72f, 0.55f, 0.95f), Usual = new Vector2(2.4f, 4.4f) },
            new Kind { Short = "Axe", Words = "Hits hardest, but slowly. Fells rootfiends", Colour = new Color(0.8f, 0.58f, 0.4f), Usual = new Vector2(-2.6f, -2.4f) },
            new Kind { Short = "Lancer", Words = "Quick on his horse. Rides down the dead", Colour = new Color(0.95f, 0.88f, 0.62f), Usual = new Vector2(0, 16) },
            new Kind { Short = "Crossbow", Words = "His bolt goes through two at once", Colour = new Color(0.62f, 0.7f, 0.3f), Usual = new Vector2(-2.6f, 5) },
            new Kind { Short = "Halberd", Words = "Stops whoever charges, stalkers above all", Colour = new Color(0.55f, 0.72f, 0.95f), Usual = new Vector2(1.6f, 9.4f) },
            new Kind { Short = "Hound", Words = "His dog smells danger early, and bites", Colour = new Color(0.72f, 0.5f, 0.3f), Usual = new Vector2(3.4f, 14) },
            new Kind { Short = "Monk", Words = "Heals the wounded. Banishes the dead", Colour = new Color(1, 0.95f, 0.75f), Usual = new Vector2(-2.4f, -4.6f) },
            new Kind { Short = "Drummer", Words = "Near his drum all men strike faster", Colour = new Color(0.95f, 0.45f, 0.6f), Usual = new Vector2(1.8f, -4.8f) },
            new Kind { Short = "Alchemist", Words = "Throws fire that burns on the ground", Colour = new Color(0.4f, 0.9f, 0.7f), Usual = new Vector2(-3.2f, 7.6f) },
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
            new Ready("Ring of light", "Four torches around the carriage. Nothing comes near unseen, but everything sees you.", () => new[]
            {
                P(Duty.Torch, 0.6f, 13), P(Duty.Torch, 8.6f, 2.2f), P(Duty.Torch, -8.4f, 1.2f), P(Duty.Torch, -0.4f, -10.6f), P(Duty.Shield, -2.2f, 1.4f), P(Duty.Shield, 2.2f, 0.8f),
                P(Duty.Outer, -7.2f, 9.4f), P(Duty.Outer, 7.4f, 10), P(Duty.Outer, -7, -7.4f), P(Duty.Outer, 6.8f, -6.8f), P(Duty.Archer, -2.5f, -2.2f), P(Duty.Gunner, 2.5f, 4.4f), P(Duty.Axeman, -1.7f, 8.8f), P(Duty.Scout, 1.4f, 22), P(Duty.Rider, 1.5f, -14.5f),
                P(Duty.Shield, 0.3f, -4.8f), P(Duty.Archer, 2.4f, -2.6f), P(Duty.Gunner, -2.4f, 4.8f), P(Duty.Axeman, 1.8f, 8.4f), P(Duty.Outer, -11.4f, 3.6f), P(Duty.Outer, 11.6f, 4.4f), P(Duty.Banner, 0, 10.4f), P(Duty.Scout, -3.4f, 19), P(Duty.Rider, -3.2f, 16), P(Duty.Archer, 1.2f, -7.4f)
            }),
            new Ready("Arrowhead", "The strongest ride and walk in front and break through. Few are left to watch the rear.", () => new[]
            {
                P(Duty.Rider, 0, 22.5f), P(Duty.Rider, -2.6f, 19), P(Duty.Rider, 2.7f, 18.6f), P(Duty.Axeman, -4.4f, 15.4f), P(Duty.Axeman, 4.5f, 15), P(Duty.Torch, 0.2f, 14.6f), P(Duty.Torch, 5.8f, 4.6f),
                P(Duty.Shield, -2.2f, 1.6f), P(Duty.Shield, 2.2f, 1.2f), P(Duty.Banner, 0, 9.6f), P(Duty.Outer, -7.8f, 7.6f), P(Duty.Outer, 8, 7.2f), P(Duty.Archer, -2.5f, -2.4f), P(Duty.Archer, 2.4f, -2.8f), P(Duty.Gunner, 1.2f, -8.2f),
                P(Duty.Axeman, -6, 11.8f), P(Duty.Axeman, 6.1f, 11.4f), P(Duty.Outer, -9.4f, 2.8f), P(Duty.Outer, 9.5f, 2.4f), P(Duty.Scout, 0, 18), P(Duty.Gunner, -2.6f, 11.6f), P(Duty.Gunner, 2.7f, 11.4f), P(Duty.Torch, -5.6f, 5.4f), P(Duty.Shield, 0.8f, -4.8f), P(Duty.Outer, -6.4f, -6.2f)
            }),
            new Ready("Wall of shields", "Everybody close to the king, shoulder to shoulder. Safe, but you notice danger late.", () => new[]
            {
                P(Duty.Shield, -2.2f, 3.6f), P(Duty.Shield, 2.2f, 3.4f), P(Duty.Shield, -2.2f, -1.4f), P(Duty.Shield, 2.2f, -1.6f), P(Duty.Torch, 0.2f, 10.6f), P(Duty.Torch, -4.7f, 9.2f), P(Duty.Axeman, -1.4f, 8.2f), P(Duty.Axeman, 1.5f, 8),
                P(Duty.Gunner, -3.7f, 1.2f), P(Duty.Gunner, 3.7f, 1), P(Duty.Archer, -3.6f, 6), P(Duty.Archer, 3.7f, 5.8f), P(Duty.Outer, -6.2f, 2.6f), P(Duty.Outer, 6.3f, 2.2f), P(Duty.Banner, 3.5f, -3.9f),
                P(Duty.Axeman, -1.3f, -5), P(Duty.Axeman, 1.4f, -5.2f), P(Duty.Gunner, 0.1f, -7), P(Duty.Scout, 0.9f, 17), P(Duty.Torch, 5.7f, 4.5f), P(Duty.Archer, -2.6f, -7.2f), P(Duty.Archer, 2.8f, -7.4f), P(Duty.Outer, -5.8f, -1), P(Duty.Outer, 5.6f, 6.8f), P(Duty.Torch, -5.6f, 6.4f)
            }),
            new Ready("Wide net", "Watchers far out on all sides. You hear early what comes, but the king stands nearly alone.", () => new[]
            {
                P(Duty.Outer, -22.4f, 18.4f), P(Duty.Outer, 23.6f, 15.6f), P(Duty.Outer, -25.4f, -3.4f), P(Duty.Outer, 24.2f, -8.8f), P(Duty.Scout, -9, 48.4f), P(Duty.Scout, 10.6f, 44.2f), P(Duty.Rider, -13.6f, 31.6f), P(Duty.Rider, 14.8f, 28.8f),
                P(Duty.Torch, -8.2f, 6.8f), P(Duty.Torch, 9.4f, 4.8f), P(Duty.Torch, 0.6f, 17.4f), P(Duty.Shield, -2.2f, 1.2f), P(Duty.Shield, 2.2f, 0.8f), P(Duty.Archer, -2.4f, -2.8f), P(Duty.Gunner, 2.4f, -3),
                P(Duty.Outer, -16, -22.6f), P(Duty.Outer, 17.3f, -25.2f), P(Duty.Scout, 1.8f, 62.6f), P(Duty.Rider, 0.8f, -34), P(Duty.Torch, 2.8f, 32.4f), P(Duty.Archer, -9.6f, 14.2f), P(Duty.Archer, 9.8f, 13.6f), P(Duty.Gunner, -2.6f, 5), P(Duty.Axeman, 0, 8.4f), P(Duty.Axeman, -5.4f, -6.4f)
            }),
        };

        /// In which order they stand in the list: first those who serve from the beginning.
        static readonly Duty[] shownAs = { Duty.Outer, Duty.Torch, Duty.Shield, Duty.Archer, Duty.Scout, Duty.Axeman, Duty.Gunner, Duty.Banner, Duty.Rider, Duty.Monk, Duty.Crossbow, Duty.Halberd, Duty.Hound, Duty.Drummer, Duty.Alchemist };

        const float RowHigh = 186, RowGap = 8, ListHigh = 472;

        Canvas screen;
        CanvasGroup fade;
        RectTransform left, right;
        ScrollRect list;
        readonly Text[] counts = new Text[ArmyPlan.Kinds];
        readonly MenuButton[] more = new MenuButton[ArmyPlan.Kinds], fewer = new MenuButton[ArmyPlan.Kinds];
        readonly FilmButton[] unlock = new FilmButton[ArmyPlan.Kinds];
        readonly Image[] pictures = new Image[ArmyPlan.Kinds], rows = new Image[ArmyPlan.Kinds];
        readonly GameObject[] locks = new GameObject[ArmyPlan.Kinds];
        readonly Sprite[] heads = new Sprite[ArmyPlan.Kinds];
        MenuButton undo, done, back;
        FilmButton slot;
        Text total, told, rating;
        ScoreTable whole;
        readonly ScoreTable[] worths = new ScoreTable[ArmyPlan.Kinds];
        readonly List<Score10> scores = new List<Score10>(), was = new List<Score10>();
        Sprite bolt;

        static readonly Color Clear = new Color(0.97f, 0.96f, 0.93f), Soft1 = new Color(0.8f, 0.82f, 0.84f), Row = new Color(0.085f, 0.105f, 0.14f, 1), RowShut = new Color(0.05f, 0.06f, 0.08f, 1);

        void Tell(string words)
        {
            if (told == null) return;
            told.text = words.Length > 0 ? words : Controls.Touch ? "Drag a man to move him. Drag the ground to turn the view, use two fingers to move and zoom." : "Drag a man to move him. Drag the ground to turn the view, right button moves it, wheel zooms.";
            told.color = words.Length > 0 ? Clear : Soft1;
        }

        /// Numbers and buttons, whenever the plan has changed.
        void Write()
        {
            var made = plan.ToArray();
            for (int i = 0; i < ArmyPlan.Kinds; i++)
            {
                int n = ArmyPlan.Count(made, (Duty)i);
                bool serves = Unlocks.Open((Duty)i);
                counts[i].text = n + " of " + ArmyPlan.Most[i];
                counts[i].color = n > 0 ? Clear : Soft1;
                more[i].Allow(n < ArmyPlan.Most[i]);
                fewer[i].Allow(n > ArmyPlan.Least[i]);
                counts[i].gameObject.SetActive(serves);
                more[i].gameObject.SetActive(serves);
                fewer[i].gameObject.SetActive(serves);
                rows[i].color = serves ? Row : RowShut;
                pictures[i].color = serves ? Color.white : new Color(0.32f, 0.35f, 0.42f, 1);
                if (unlock[i] == null) continue;
                unlock[i].gameObject.SetActive(!serves);
                locks[i].SetActive(!serves);
            }
            Scores.Of(ArmyPlan.Now, was);
            Scores.Of(plan, scores);
            int by = scores[0].Points - was[0].Points;
            rating.text = scores[0].Points + " / 10" + (by == 0 ? "" : by > 0 ? "  <color=#74d97e>+" + by + "</color>" : "  <color=#f0705f>" + by + "</color>");
            scores.RemoveAt(0); was.RemoveAt(0);
            whole.Set(scores, was);
            int over = made.Length - ArmyPlan.Slots;
            total.text = over > 0 ? over + " too many" : made.Length + " of " + ArmyPlan.Slots + " soldiers";
            total.color = over > 0 ? MenuKit.Red : over < 0 ? MenuKit.Gold : Clear;
            bool helps = Unlocks.SlotHelps;
            slot.Set(!Unlocks.MoreSlots ? "ALL PLACES UNLOCKED" : helps ? "WATCH AD: +1 SOLDIER" : "+1 SOLDIER", !Unlocks.MoreSlots || helps ? ArmyPlan.Slots + " of " + Unlocks.MostSlots + " places unlocked" : "Unlock a new kind of soldier first", helps);
            undo.Allow(before.Count > 0);
            done.Allow(ArmyPlan.Fault(made) == null);
            back.Text = sure ? "Lose the changes?" : changed ? "Back, don't save" : "Back";
        }

        void BuildScreen()
        {
            screen = MenuKit.Layer("Army Designer", 20, transform, out var root);
            fade = screen.gameObject.AddComponent<CanvasGroup>();
            fade.alpha = 0;
            Vector2 topLeft = new Vector2(0, 1), topRight = Vector2.one, low = new Vector2(0.5f, 0);
            bolt = MenuKit.Paint(48, 48, Padlock);
            BuildSigns();

            left = MenuKit.Board("Who Marches", root, topLeft, new Vector2(16, -14), new Vector2(388, 692)).rectTransform;
            MenuKit.Label("Title", left, topLeft, new Vector2(16, -8), new Vector2(200, 42), 27, TextAnchor.MiddleLeft, Clear, "Your escort", true);
            total = MenuKit.Label("Total", left, topRight, new Vector2(-16, -8), new Vector2(200, 42), 21, TextAnchor.MiddleRight, Clear);
            total.fontStyle = FontStyle.Bold;
            var strip = MenuKit.Box("Rating", left, topLeft, new Vector2(8, -52), new Vector2(372, 72), new Color(0.3f, 0.23f, 0.11f, 0.55f)).transform;
            MenuKit.Label("Words", strip, topLeft, new Vector2(10, -3), new Vector2(210, 24), 18, TextAnchor.MiddleLeft, MenuKit.Gold, "Rating of the escort").fontStyle = FontStyle.Bold;
            rating = MenuKit.Label("Points", strip, topRight, new Vector2(-10, -3), new Vector2(150, 24), 20, TextAnchor.MiddleRight, Clear);
            rating.fontStyle = FontStyle.Bold;
            rating.supportRichText = true;
            whole = ScoreTable.Make(strip, new Vector2(10, -27), 358, 2, 4, 76, 14);
            BuildList();
            slot = FilmButton.Make(left, low, new Vector2(0, 8), new Vector2(372, 74), 22, "WATCH AD: +1 SOLDIER", "", "One more soldier for the escort", won => { if (won) Win(Slot); });

            right = MenuKit.Board("Plans", root, topRight, new Vector2(-16, -14), new Vector2(244, 614)).rectTransform;
            MenuKit.Label("Title", right, topLeft, new Vector2(14, -8), new Vector2(230, 40), 24, TextAnchor.MiddleLeft, Clear, "Ready-made plans", true);
            float at = -54;
            MenuButton Next(string words, Action act, float gap = 8, Worth worth = Worth.Usual, Crest sign = Crest.None, float high = 48)
            {
                var button = MenuKit.Button(words, right, topLeft, new Vector2(12, at), new Vector2(220, high), high > 48 ? 26 : 18, act).Dress(worth, sign);
                at -= high + gap;
                return button;
            }
            for (int i = 0; i < plans.Length; i++) { var ready = plans[i]; Next(ready.Name, () => Use(ready), i == plans.Length - 1 ? 20 : 8); }
            Next("Mirror left and right", Mirror, 8, Worth.Small);
            undo = Next("Undo", Undo, 20, Worth.Small);
            done = Next("Done", Done, 10, Worth.Main, Crest.Tick, 66);
            back = Next("Back", Back, 8, Worth.Small);

            BuildViews(root);
            var below = MenuKit.Board("Words", root, Vector2.zero, Vector2.zero, Vector2.zero).rectTransform;
            below.anchorMax = new Vector2(1, 0);
            below.offsetMin = new Vector2(LeftWide, 6);
            below.offsetMax = new Vector2(-RightWide, 52);
            told = MenuKit.Label("Told", below, Vector2.zero, Vector2.zero, Vector2.zero, 17, TextAnchor.MiddleCenter, Clear, "", false, true);
            told.rectTransform.anchorMax = Vector2.one;
            told.rectTransform.offsetMin = new Vector2(10, 0);
            told.rectTransform.offsetMax = new Vector2(-10, 0);
        }

        /// One long list of all kinds. It runs on when it is let go, and a bar shows where one is.
        void BuildList()
        {
            Vector2 topLeft = new Vector2(0, 1), topRight = Vector2.one;
            var window = MenuKit.Box("List", left, topLeft, new Vector2(8, -130), new Vector2(372, ListHigh), new Color(0, 0, 0, 0.01f));
            window.raycastTarget = true; // the gaps can be dragged, too
            window.gameObject.AddComponent<RectMask2D>();
            var content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(window.transform, false);
            content.anchorMin = content.anchorMax = content.pivot = topLeft;
            content.sizeDelta = new Vector2(354, shownAs.Length * (RowHigh + RowGap) - RowGap);
            var track = MenuKit.Box("Bar", window.transform, topRight, Vector2.zero, new Vector2(12, ListHigh), new Color(1, 1, 1, 0.08f));
            track.raycastTarget = true;
            var handle = MenuKit.Box("Handle", track.transform, Vector2.zero, Vector2.zero, Vector2.zero, MenuKit.Gold);
            handle.raycastTarget = true;
            var bar = track.gameObject.AddComponent<Scrollbar>();
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.handleRect = handle.rectTransform;
            bar.targetGraphic = handle;
            bar.navigation = new Navigation { mode = Navigation.Mode.None };
            list = window.gameObject.AddComponent<ScrollRect>();
            list.viewport = window.rectTransform;
            list.content = content;
            list.horizontal = false;
            list.movementType = ScrollRect.MovementType.Elastic;
            list.elasticity = 0.08f;
            list.decelerationRate = 0.1f;
            list.scrollSensitivity = 45;
            list.verticalScrollbar = bar;
            for (int i = 0; i < shownAs.Length; i++) BuildRow(content, (int)shownAs[i], -i * (RowHigh + RowGap));
        }

        void BuildRow(Transform content, int kind, float y)
        {
            var topLeft = new Vector2(0, 1);
            var row = rows[kind] = MenuKit.Box(kinds[kind].Short, content, topLeft, new Vector2(0, y), new Vector2(354, RowHigh), Row);
            row.raycastTarget = true;
            MenuKit.Box("Colour", row.transform, topLeft, Vector2.zero, new Vector2(6, RowHigh), kinds[kind].Colour);
            MenuKit.Box("Behind", row.transform, topLeft, new Vector2(12, -6), new Vector2(88, 122), new Color(0.3f, 0.35f, 0.43f, 1));
            pictures[kind] = MenuKit.Box("Picture", row.transform, topLeft, new Vector2(12, -6), new Vector2(88, 122), Color.white, kind < faces.Length ? faces[kind] : null);
            pictures[kind].enabled = kind < faces.Length;
            const float x = 108, room = 240;
            MenuKit.Label("Kind", row.transform, topLeft, new Vector2(x, -5), new Vector2(room, 30), 23, TextAnchor.MiddleLeft, Clear, ArmyPlan.KindOf((Duty)kind)).fontStyle = FontStyle.Bold;
            MenuKit.Label("What He Does", row.transform, topLeft, new Vector2(x, -35), new Vector2(room, 38), 16, TextAnchor.UpperLeft, Soft1, kinds[kind].Words, false, true);
            fewer[kind] = MenuKit.Button("-", row.transform, topLeft, new Vector2(x, -78), new Vector2(68, 50), 34, () => Fewer(kind), TextAnchor.MiddleCenter);
            counts[kind] = MenuKit.Label("Count", row.transform, topLeft, new Vector2(x + 68, -78), new Vector2(room - 136, 50), 22, TextAnchor.MiddleCenter, Clear);
            counts[kind].fontStyle = FontStyle.Bold;
            more[kind] = MenuKit.Button("+", row.transform, topLeft, new Vector2(x + room - 68, -78), new Vector2(68, 50), 34, () => More(kind), TextAnchor.MiddleCenter);
            worths[kind] = ScoreTable.Make(row.transform, new Vector2(12, -136), 342, 2, 4, 78, 14);
            Scores.Of((Duty)kind, scores);
            worths[kind].Set(scores);
            if ((Duty)kind == Duty.Outer || (Duty)kind == Duty.Torch) return;
            locks[kind] = MenuKit.Box("Lock", row.transform, topLeft, new Vector2(12 + 44 - 25, -38), new Vector2(50, 50), MenuKit.Gold, bolt).gameObject;
            unlock[kind] = FilmButton.Make(row.transform, topLeft, new Vector2(x, -74), new Vector2(room, 54), 17, "WATCH AD - UNLOCK", "", "Unlock: " + ArmyPlan.KindOf((Duty)kind), won => { if (won) Win(kind); });
        }

        /// Badges for the men, and numbers on the field. All below the panels, and on a canvas of their own: they move whenever the view does.
        void BuildSigns()
        {
            var signs = MenuKit.Sheet("Signs", screen.transform, Color.clear);
            signs.enabled = false;
            signs.gameObject.AddComponent<Canvas>();
            signs.transform.SetAsFirstSibling();
            var middle = Vector2.one * 0.5f;
            RectTransform Loose(RectTransform part) { part.pivot = middle; return part; }
            for (int i = 0; i < heads.Length && i < faces.Length; i++)
            {
                if (faces[i] == null) continue;
                Rect all = faces[i].rect;
                float wide = all.width * ((Duty)i == Duty.Rider ? 0.5f : i >= ArmyPlan.FirstMore ? 0.52f : 0.86f), top = all.yMax - all.height * ((Duty)i == Duty.Rider || i >= ArmyPlan.FirstMore ? 0.02f : 0.01f);
                heads[i] = Sprite.Create(faces[i].texture, new Rect(all.center.x - wide / 2, top - wide, wide, wide), middle, 100, 0, SpriteMeshType.FullRect);
            }
            foreach (var mark in pool)
            {
                mark.Stem = MenuKit.Box("Stem", signs.transform, Vector2.zero, Vector2.zero, new Vector2(2, 10), Thin(kinds[(int)mark.Man.Duty].Colour, 0.8f)).rectTransform;
                mark.Stem.pivot = new Vector2(0.5f, 0);
            }
            void Mile(string words, float x, float z, Color colour, float from = 0, float to = 999) => numbers.Add(new Number { Tag = Loose(Shaded(MenuKit.Label("Number", signs.transform, Vector2.zero, Vector2.zero, new Vector2(90, 20), 16, TextAnchor.MiddleCenter, colour, words)).rectTransform), At = new Vector3(x, 0, z), Wide = words.Length * 9, From = from, To = to });
            var pale = new Color(0.93f, 0.92f, 0.87f, 0.95f);
            // The most important first: they get the room.
            foreach (int r in new[] { 10, 20, 50, 100, 30, 40, 60, 70, 80, 90, 5, 15, 25 })
            {
                float to = r % 10 != 0 ? 40 : r % 50 == 0 ? 999 : r == 10 ? 75 : r == 20 ? 150 : 110;
                Mile(r + " m", 0, r, pale, 0, to);
                Mile(r + " m", 0, -r, pale, 0, to);
                if (r <= 30) { Mile(r + " m", r, 0, pale, 0, to); Mile(r + " m", -r, 0, pale, 0, to); }
            }
            foreach (var mark in pool)
            {
                var kind = kinds[(int)mark.Man.Duty];
                var badge = MenuKit.Box("Badge", signs.transform, Vector2.zero, Vector2.zero, Vector2.one * 48, kind.Colour);
                mark.Tag = Loose(badge.rectTransform);
                var plate = MenuKit.Sheet("Plate", badge.transform, Color.Lerp(kind.Colour, new Color(0.16f, 0.19f, 0.24f), 0.72f));
                plate.rectTransform.offsetMin = Vector2.one * 3; plate.rectTransform.offsetMax = -Vector2.one * 3;
                var head = heads[(int)mark.Man.Duty];
                if (head != null) MenuKit.Sheet("Head", plate.transform, Color.white, head);
                var name = MenuKit.Box("Name", badge.transform, new Vector2(0.5f, 0), new Vector2(0, -16), new Vector2(kind.Short.Length * 8 + 12, 18), new Color(0.02f, 0.026f, 0.036f, 0.85f));
                name.rectTransform.pivot = new Vector2(0.5f, 0);
                MenuKit.Label("Words", name.transform, middle, Vector2.zero, new Vector2(80, 18), 14, TextAnchor.MiddleCenter, Color.Lerp(kind.Colour, Color.white, 0.55f), kind.Short).fontStyle = FontStyle.Bold;
                mark.Name = name.gameObject;
            }
        }

        static Text Shaded(Text text) { text.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.9f); return text; }

        static float Padlock(float x, float y)
        {
            float box = Soft(0.62f - Mathf.Abs(x)) * Soft(0.45f - Mathf.Abs(y + 0.4f)), far = new Vector2(x, y - 0.1f).magnitude, bow = y > 0 ? Soft(0.1f - Mathf.Abs(y < 0.1f ? Mathf.Abs(x) - 0.42f : far - 0.42f)) : 0;
            float key = Mathf.Max(Soft(0.14f - new Vector2(x, y + 0.32f).magnitude), Soft(0.06f - Mathf.Abs(x)) * Soft(0.16f - Mathf.Abs(y + 0.5f)));
            return Mathf.Max(box * (1 - key), bow);
        }

        static float Soft(float inside) => Mathf.Clamp01(inside * 18 + 0.5f);
    }
}
