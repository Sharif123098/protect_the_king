using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace ProtectTheKing
{
    /// What a thing or a man is good for, from 0 to 10.
    readonly struct Score10
    {
        public readonly string Name;
        public readonly float Exact;
        public Score10(string name, float exact) { Name = name; Exact = Mathf.Clamp(exact, 0, 10); }
        /// As it is written.
        public int Points => Mathf.RoundToInt(Exact);
    }

    /// Scores for everything that can be bought and for every kind of soldier. They are worked out from the very numbers the game plays with (Goods, Strength, CarriedLight), so they change when those do.
    static class Scores
    {
        // What a ten is. Nothing in the shop goes far beyond it.
        const float Hardest = 1.75f, Quickest = 1.5f, Longest = 2.8f, HardShot = 2, QuickBow = 2, QuickGun = 1.5f, Thickest = 2.4f, Brightest = 1.4f, TorchFar = 24, LampFar = 20, Scatter = 12, Sharpest = 20, Heals = 0.009f;
        // The same for soldiers: harm in a second, health, metres, metres per second, health in a second, blows more.
        const float ManHits = 16.5f, ManBears = 200, ManFar = 30, ManRuns = 7.2f, ManHeals = 0.03f, ManCheers = 0.4f, ManSmells = 25;

        internal static void Of(Goods w, List<Score10> into)
        {
            into.Clear();
            void Add(string name, float value, float ten) => into.Add(new Score10(name, 10 * value / ten));
            switch (w.Shelf)
            {
                case Shelf.Blades: Add("Power", w.Might, Hardest); Add("Speed", w.Haste, Quickest); Add("Reach", Sword.Reach + w.Reach, Longest); Add("Stagger", w.Reels, 1); break;
                case Shelf.Bows: Add("Power", w.Might * w.Balls, HardShot); Add("Speed", w.Haste, QuickBow); Add("Accuracy", 1, 1 + w.Spread * Scatter); Add("Stagger", w.Reels, 1); break;
                case Shelf.Guns: Add("Power", w.Might * w.Balls * w.Shots, HardShot); Add("Loading", w.Haste, QuickGun); Add("Accuracy", 1, 1 + w.Spread * Scatter); Add("Stagger", w.Reels, 1); break;
                case Shelf.Paint: case Shelf.Coats: Add("Splendour", 2 + w.Tribute, 5); break;
                case Shelf.Walls: Add("Protection", w.Might, Thickest); break;
                case Shelf.Torches:
                    float seen = 0;
                    if (w.Mixed) for (int i = 0; i < Paints.Feasts; i++) seen += CarriedLight.Seen(Paints.Feast(i)) / Paints.Feasts; else seen = CarriedLight.Seen(w.Glow);
                    Add("Brightness", seen * w.Bright, Brightest); Add("Reach", CarriedLight.TorchReach * w.Far, TorchFar); break;
                case Shelf.Lamps: Add("Brightness", w.Bright, Brightest * 1.3f); Add("Reach", Cart.LampReach * w.Far, LampFar); break;
                case Shelf.Front: var lamps = Purse.Worn(Shelf.Lamps); Add("Brightness", lamps.Bright * w.Bright, Brightest * 1.3f); Add("Reach", Cart.LampReach * lamps.Far * w.Far, LampFar); break;
                case Shelf.Wheels: Add("Grip", 1 / (1 - w.Firm), 2.6f); Add("Speed", w.Swift, 1.2f); Add("Comfort", 1, 1 + w.Shakes); break;
                case Shelf.Springs: Add("Comfort", 1, 1 + w.Shakes); Add("Bad roads", 0.5f + 0.5f * w.Even, 1); break;
                case Shelf.Hubs: Add("Harm", w.Bite, Sharpest); Add("Rolling", w.Bite * w.Rolling, Sharpest); break;
                case Shelf.Roof: Add("Courage", w.Heart, 0.16f); Add("Power", w.Bolt / Cart.BoltEvery, 7); Add("Range", w.Bolt > 0 ? Cart.BoltReach : 0, ManFar); break;
                case Shelf.Pull: Add("Hills", 0.4f + 0.6f * w.Climbs, 0.8f); Add("Stamina", w.Lasts, 28); Add("Recovery", 1 / w.Rest, 1 / 20f); Add("Stealth", 1 / w.Loud, 1 / 12f); break;
                case Shelf.Aboard: Add("Healing", w.Mend, Heals); Add("Alarm", w.Rings ? Cart.BellReach : 0, 18); break;
            }
        }

        /// The kinds of soldiers. The last score is what he is there for.
        internal static void Of(Duty duty, List<Score10> into)
        {
            into.Clear();
            void Add(string name, float value, float ten) => into.Add(new Score10(name, 10 * value / ten));
            Add("Strength", Guard.HitsFor(duty), ManHits);
            Add("Toughness", Guard.BearsOf(duty), ManBears);
            Add("Range", Guard.ReachOf(duty), ManFar);
            switch (duty)
            {
                case Duty.Torch: Add("Light", Light, 10); break;
                case Duty.Scout: case Duty.Hound: Add("Watch", Guard.NoseOf(duty), ManSmells); break;
                case Duty.Monk: Add("Healing", Guard.MonkHeals, ManHeals); break;
                case Duty.Drummer: case Duty.Banner: Add("Courage", Guard.CheersOf(duty), ManCheers); break;
                default: Add("Speed", Guard.RunsOf(duty), ManRuns); break;
            }
        }

        static readonly List<Score10> some = new List<Score10>();

        /// How good a light a torchbearer carries, with the torches that are in use.
        static float Light { get { Of(Purse.Worn(Shelf.Torches), some); return (some[0].Exact + some[1].Exact) / 2; } }

        /// A whole escort: what all of them do together, measured by twenty-five good men. The first is the rating of all.
        internal static void Of(IList<ArmyPlan.Place> plan, List<Score10> into)
        {
            float hits = 0, bears = 0, shots = 0, lights = 0;
            foreach (var one in plan)
            {
                float his = Guard.HitsFor(one.duty);
                hits += his;
                bears += Guard.BearsOf(one.duty);
                if (Guard.ReachOf(one.duty) > 10) shots += his;
                if (one.duty == Duty.Torch) lights++;
            }
            lights *= Light;
            Score10 strength = new Score10("Strength", hits / (Unlocks.MostSlots * 11.5f) * 10), tough = new Score10("Toughness", bears / (Unlocks.MostSlots * 120) * 10), range = new Score10("Range", shots / 60 * 10), light = new Score10("Light", lights / 45 * 10);
            into.Clear();
            into.Add(new Score10("Rating", strength.Exact * 0.37f + tough.Exact * 0.37f + range.Exact * 0.13f + light.Exact * 0.13f));
            into.Add(strength); into.Add(tough); into.Add(range); into.Add(light);
        }

        internal static int Rating(IList<ArmyPlan.Place> plan) { var all = new List<Score10>(); Of(plan, all); return all[0].Points; }

        /// For tests: all of them.
        internal static string Tell()
        {
            var words = new StringBuilder();
            var list = new List<Score10>();
            void Line(string name) { words.Append("\n  ").Append(name).Append(':'); foreach (var s in list) words.Append(' ').Append(s.Name).Append(' ').Append(s.Exact.ToString("0.0")); }
            foreach (var ware in Goods.All) { Of(ware, list); Line(Goods.ShelfNames[(int)ware.Shelf] + ", " + ware.Name); }
            for (int i = 0; i < ArmyPlan.Kinds; i++) { Of((Duty)i, list); Line(ArmyPlan.KindOf((Duty)i)); }
            Of(ArmyPlan.Now, list); Line("escort now");
            return words.ToString();
        }
    }

    /// Scores on the screen: name, bar and number, in columns. All bars of one table are a single small mesh, made anew only when a number changes. What would be won against the present choice is green, what would be lost is red.
    sealed class ScoreTable : MaskableGraphic
    {
        internal const float Line = 21;
        static readonly Color Behind = new Color(1, 1, 1, 0.13f), Fill = new Color(0.9f, 0.7f, 0.36f), More = new Color(0.36f, 0.8f, 0.42f), Less = new Color(0.85f, 0.3f, 0.25f);

        Text[] names, numbers;
        float[] now, was;
        int columns;
        float cell, first, number;
        bool outOf;

        /// columns: how many scores stand beside each other. name: how much room the names need.
        internal static ScoreTable Make(Transform parent, Vector2 at, float wide, int columns, int most, float name = 84, int letters = 15, bool outOf = false)
        {
            var corner = new Vector2(0, 1);
            var table = new GameObject("Scores", typeof(CanvasRenderer)).AddComponent<ScoreTable>();
            table.raycastTarget = false;
            var box = table.rectTransform;
            box.SetParent(parent, false);
            box.anchorMin = box.anchorMax = box.pivot = corner;
            box.anchoredPosition = at;
            int lines = (most + columns - 1) / columns;
            box.sizeDelta = new Vector2(wide, lines * Line);
            table.columns = columns;
            table.cell = wide / columns;
            table.first = name;
            table.outOf = outOf;
            float number = table.number = outOf ? 70 : 46;
            table.names = new Text[most]; table.numbers = new Text[most];
            table.now = new float[most]; table.was = new float[most];
            for (int i = 0; i < most; i++)
            {
                var place = new Vector2(i % columns * table.cell, -(i / columns) * Line);
                table.names[i] = MenuKit.Label("Name", box, corner, place, new Vector2(name, Line), letters, TextAnchor.MiddleLeft, new Color(0.8f, 0.82f, 0.84f));
                table.numbers[i] = MenuKit.Label("Points", box, corner, place + new Vector2(table.cell - number, 0), new Vector2(number, Line), letters + 1, TextAnchor.MiddleLeft, MenuKit.Bone);
                table.numbers[i].fontStyle = FontStyle.Bold;
                table.numbers[i].supportRichText = true;
            }
            return table;
        }

        /// than: the same scores of what is in use now, or null when there is nothing to compare.
        internal void Set(List<Score10> scores, List<Score10> than = null)
        {
            for (int i = 0; i < names.Length; i++)
            {
                bool any = i < scores.Count;
                names[i].enabled = numbers[i].enabled = any;
                now[i] = any ? scores[i].Points : -1;
                was[i] = any && than != null && i < than.Count ? than[i].Points : now[i];
                if (!any) continue;
                names[i].text = scores[i].Name;
                int by = Mathf.RoundToInt(now[i] - was[i]);
                string points = scores[i].Points + (outOf ? "/10" : "");
                numbers[i].text = by == 0 ? points : points + (by > 0 ? " <color=#74d97e>+" : " <color=#f0705f>") + by + "</color>";
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (now == null) return;
            Rect all = GetPixelAdjustedRect();
            float wide = cell - first - number - 8;
            for (int i = 0; i < now.Length; i++)
            {
                if (now[i] < 0) continue;
                float left = all.xMin + i % columns * cell + first, high = all.yMax - (i / columns + 0.5f) * Line, one = wide / 10, sure = Mathf.Min(now[i], was[i]);
                Bar(mesh, left, left + wide, high, Behind);
                Bar(mesh, left, left + one * sure, high, Fill);
                if (now[i] != was[i]) Bar(mesh, left + one * sure, left + one * Mathf.Max(now[i], was[i]), high, now[i] > was[i] ? More : Less);
            }
        }

        static void Bar(VertexHelper mesh, float from, float to, float middle, Color32 colour)
        {
            if (to <= from) return;
            int k = mesh.currentVertCount;
            mesh.AddVert(new Vector3(from, middle - 4), colour, Vector2.zero);
            mesh.AddVert(new Vector3(from, middle + 4), colour, Vector2.zero);
            mesh.AddVert(new Vector3(to, middle + 4), colour, Vector2.zero);
            mesh.AddVert(new Vector3(to, middle - 4), colour, Vector2.zero);
            mesh.AddTriangle(k, k + 1, k + 2);
            mesh.AddTriangle(k, k + 2, k + 3);
        }
    }
}
